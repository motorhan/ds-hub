using System.Runtime.InteropServices;

namespace DS4Hub.Core;

public struct BluetoothMicStatus
{
    public bool IsActive;
    public bool IsReceiving;
    public bool VirtualCableOutputActive;
    public int SampleRate;
    public long FramesDecoded;
    public float MicLevel;
}

/// <summary>
/// Decodes incoming DualShock 4 Bluetooth headset microphone mSBC/SBC frames (16 kHz mono)
/// from HID input reports (0x11..0x19), computes real-time VU meter levels, optionally plays
/// sidetone ("Kendini Dinle"), and renders the decoded mic audio into VB-CABLE (CABLE Input)
/// so Windows / Discord / Games can record it as a real microphone via CABLE Output.
/// </summary>
public sealed class Ds4BluetoothMicBridge : IDisposable
{
    private const uint ClsCtxAll = 0x17;
    private const uint AudclntStreamflagsAutoConvertPcm = 0x80000000;
    private const uint AudclntStreamflagsSrcDefaultQuality = 0x08000000;
    private static readonly Guid IidAudioClient = new("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2");
    private static readonly Guid IidAudioRenderClient = new("F294ACFC-3146-4483-A7BF-ADDCA7C260E2");

    private readonly SbcDecoder _decoder = new();
    private readonly short[] _decodeBuf = new short[1024];

    private readonly object _lifecycleLock = new();
    private readonly object _ringLock = new();
    private readonly short[] _vcRing = new short[16384];
    private int _vcRead;
    private int _vcWrite;
    private int _vcCount;

    private readonly object _sideLock = new();
    private readonly short[] _sideRing = new short[8192];
    private int _sideRead;
    private int _sideWrite;
    private int _sideCount;

    private CancellationTokenSource? _cts;
    private Thread? _renderThread;

    private volatile bool _isActive;
    private volatile bool _virtualCableActive;
    private volatile int _sampleRate = 16000;
    private volatile int _micVolume = 85;
    private volatile bool _micMuted;
    private volatile bool _listenBack;
    private volatile float _micLevel;
    private long _framesDecoded;
    private long _lastAudioTicks;
    private string _virtualCablePlaybackId = string.Empty;

    public bool IsActive => _isActive;
    public float MicLevel => _micLevel;

    public void UpdateSettings(int volumePercent, bool muted, bool listenBack, string? virtualCablePlaybackId)
    {
        _micVolume = Math.Clamp(volumePercent, 0, 100);
        _micMuted = muted;
        _listenBack = listenBack;
        _virtualCablePlaybackId = virtualCablePlaybackId ?? string.Empty;
    }

    public BluetoothMicStatus GetStatus()
    {
        long last = Interlocked.Read(ref _lastAudioTicks);
        bool receiving = _isActive && last > 0 &&
                         (System.Diagnostics.Stopwatch.GetTimestamp() - last) < System.Diagnostics.Stopwatch.Frequency;
        if (!receiving)
            _micLevel *= 0.7f;

        return new BluetoothMicStatus
        {
            IsActive = _isActive,
            IsReceiving = receiving,
            VirtualCableOutputActive = _virtualCableActive,
            SampleRate = _sampleRate,
            FramesDecoded = Interlocked.Read(ref _framesDecoded),
            MicLevel = _micMuted ? 0f : _micLevel
        };
    }

    public void Start()
    {
        lock (_lifecycleLock)
        {
            if (_isActive) return;
            _isActive = true;
            _decoder.Reset();
            Interlocked.Exchange(ref _framesDecoded, 0);
            Interlocked.Exchange(ref _lastAudioTicks, 0);
            _micLevel = 0f;
            ClearRings();

            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _renderThread = new Thread(() => RenderThread(token))
            {
                IsBackground = true,
                Priority = ThreadPriority.AboveNormal,
                Name = "DSHub-BtMicBridge"
            };
            _renderThread.SetApartmentState(ApartmentState.MTA);
            _renderThread.Start();
        }
    }

    public void Stop()
    {
        CancellationTokenSource? cts;
        Thread? thread;
        lock (_lifecycleLock)
        {
            if (!_isActive && _renderThread == null) return;
            _isActive = false;
            _virtualCableActive = false;
            cts = _cts;
            thread = _renderThread;
            _cts = null;
            _renderThread = null;
        }

        try { cts?.Cancel(); } catch { }
        try { thread?.Join(600); } catch { }
        try { cts?.Dispose(); } catch { }
        _micLevel = 0f;
        ClearRings();
    }

    /// <summary>
    /// Called on the HID input read thread whenever an incoming DS4 Bluetooth report
    /// carries an audio payload (mSBC 0xAD or SBC 0x9C frames).
    /// </summary>
    public void PushHidAudioPayload(ReadOnlySpan<byte> audioPayload)
    {
        if (!_isActive || audioPayload.Length < 12) return;

        int decoded = _decoder.DecodePayload(audioPayload, _decodeBuf, out int rate);
        if (decoded <= 0) return;

        _sampleRate = rate;
        Interlocked.Increment(ref _framesDecoded);
        Interlocked.Exchange(ref _lastAudioTicks, System.Diagnostics.Stopwatch.GetTimestamp());

        bool muted = _micMuted || _micVolume <= 0;
        // DS4 headset mics tend to be slightly quiet; scale 0..100% up to 1.8x with soft limiting
        float gain = muted ? 0f : (_micVolume / 100f) * 1.8f;

        double sumSq = 0.0;
        for (int i = 0; i < decoded; i++)
        {
            float sample = (_decodeBuf[i] / 32768f) * gain;
            if (sample > 0.92f) sample = 0.92f + 0.08f * MathF.Tanh((sample - 0.92f) / 0.08f);
            else if (sample < -0.92f) sample = -0.92f + 0.08f * MathF.Tanh((sample + 0.92f) / 0.08f);
            short pcm = muted ? (short)0 : (short)Math.Clamp(MathF.Round(sample * 32767f), -32768f, 32767f);
            _decodeBuf[i] = pcm;
            sumSq += sample * sample;
        }

        float rms = MathF.Sqrt((float)(sumSq / decoded));
        float targetLevel = Math.Clamp(rms * 3.8f, 0f, 1f);
        _micLevel = muted ? 0f : (_micLevel * 0.45f + targetLevel * 0.55f);

        lock (_ringLock)
        {
            for (int i = 0; i < decoded; i++)
            {
                if (_vcCount >= _vcRing.Length)
                {
                    _vcRead = (_vcRead + 1) % _vcRing.Length;
                    _vcCount--;
                }
                _vcRing[_vcWrite] = _decodeBuf[i];
                _vcWrite = (_vcWrite + 1) % _vcRing.Length;
                _vcCount++;
            }
        }

        if (_listenBack && !muted)
        {
            lock (_sideLock)
            {
                for (int i = 0; i < decoded; i++)
                {
                    if (_sideCount >= _sideRing.Length)
                    {
                        _sideRead = (_sideRead + 1) % _sideRing.Length;
                        _sideCount--;
                    }
                    _sideRing[_sideWrite] = _decodeBuf[i];
                    _sideWrite = (_sideWrite + 1) % _sideRing.Length;
                    _sideCount++;
                }
            }
        }
    }

    private void RenderThread(CancellationToken ct)
    {
        short[] pullBuf = new short[1024];

        while (!ct.IsCancellationRequested && _isActive)
        {
            string targetId = _virtualCablePlaybackId;
            int rate = _sampleRate;

            if (string.IsNullOrEmpty(targetId) && !_listenBack)
            {
                _virtualCableActive = false;
                Thread.Sleep(40);
                continue;
            }

            IBtMicAudioClient? vcClient = null;
            IBtMicRenderClient? vcRender = null;
            uint vcBufFrames = 0;

            IBtMicAudioClient? sideClient = null;
            IBtMicRenderClient? sideRender = null;
            uint sideBufFrames = 0;
            bool openedSide = false;

            try
            {
                if (!string.IsNullOrEmpty(targetId))
                {
                    if (OpenWasapiRender(targetId, rate, out vcClient, out vcRender, out vcBufFrames))
                        _virtualCableActive = true;
                    else
                        _virtualCableActive = false;
                }
                else
                {
                    _virtualCableActive = false;
                }

                while (!ct.IsCancellationRequested && _isActive)
                {
                    // Reopen cleanly if sample rate or target VB-CABLE ID changed
                    if (_sampleRate != rate || !string.Equals(_virtualCablePlaybackId, targetId, StringComparison.OrdinalIgnoreCase))
                        break;

                    // Dynamically open/close sidetone render stream when "Kendini Dinle" toggles
                    bool wantSide = _listenBack;
                    if (wantSide && !openedSide)
                    {
                        openedSide = OpenDefaultNonVcRender(targetId, rate, out sideClient, out sideRender, out sideBufFrames);
                    }
                    else if (!wantSide && openedSide)
                    {
                        CloseRender(ref sideClient, ref sideRender);
                        openedSide = false;
                    }

                    if (vcClient != null && vcRender != null)
                    {
                        if (!PumpRenderClient(vcClient, vcRender, vcBufFrames, _ringLock, _vcRing, ref _vcRead, ref _vcCount, pullBuf))
                            break;
                    }
                    else
                    {
                        // Drain ring so it never grows stale when VB-CABLE isn't installed
                        lock (_ringLock) { _vcRead = 0; _vcWrite = 0; _vcCount = 0; }
                    }

                    if (openedSide && sideClient != null && sideRender != null)
                    {
                        if (!PumpRenderClient(sideClient, sideRender, sideBufFrames, _sideLock, _sideRing, ref _sideRead, ref _sideCount, pullBuf))
                        {
                            CloseRender(ref sideClient, ref sideRender);
                            openedSide = false;
                        }
                    }

                    Thread.Sleep(6);
                }
            }
            catch
            {
                _virtualCableActive = false;
                if (!ct.IsCancellationRequested) Thread.Sleep(300);
            }
            finally
            {
                _virtualCableActive = false;
                CloseRender(ref vcClient, ref vcRender);
                CloseRender(ref sideClient, ref sideRender);
            }
        }
    }

    private static unsafe bool PumpRenderClient(
        IBtMicAudioClient client,
        IBtMicRenderClient render,
        uint bufferFrames,
        object ringLock,
        short[] ring,
        ref int ringRead,
        ref int ringCount,
        short[] pullBuf)
    {
        if (client.GetCurrentPadding(out uint padding) != 0)
            return false;

        int free = (int)bufferFrames - (int)padding;
        if (free <= 0) return true;

        int toWrite;
        lock (ringLock)
        {
            if (ringCount == 0)
            {
                // Keep WASAPI clock fed with quiet silence only when padding drops very low
                if (padding > bufferFrames / 4) return true;
                toWrite = Math.Min(free, 160);
                Array.Clear(pullBuf, 0, toWrite);
            }
            else
            {
                // Trim excess backlog (> 160 ms) to keep voice latency crisp
                if (ringCount > 3200)
                {
                    int drop = ringCount - 800;
                    ringRead = (ringRead + drop) % ring.Length;
                    ringCount -= drop;
                }

                toWrite = Math.Min(free, Math.Min(ringCount, pullBuf.Length));
                for (int i = 0; i < toWrite; i++)
                {
                    pullBuf[i] = ring[ringRead];
                    ringRead = (ringRead + 1) % ring.Length;
                }
                ringCount -= toWrite;
            }
        }

        if (toWrite <= 0) return true;
        if (render.GetBuffer((uint)toWrite, out IntPtr dstPtr) != 0 || dstPtr == IntPtr.Zero)
            return false;

        try
        {
            short* dst = (short*)dstPtr;
            for (int i = 0; i < toWrite; i++)
                dst[i] = pullBuf[i];
        }
        finally
        {
            render.ReleaseBuffer((uint)toWrite, 0);
        }
        return true;
    }

    private static bool OpenWasapiRender(
        string deviceId,
        int sampleRate,
        out IBtMicAudioClient? client,
        out IBtMicRenderClient? render,
        out uint bufferFrames)
    {
        client = null;
        render = null;
        bufferFrames = 0;

        IBtMicEnumerator? enumerator = null;
        IBtMicDevice? device = null;
        try
        {
            enumerator = (IBtMicEnumerator)new BtMicEnumeratorCoClass();
            if (enumerator.GetDevice(deviceId, out device) != 0 || device == null)
                return false;

            return ActivateAndStartRender(device, sampleRate, out client, out render, out bufferFrames);
        }
        catch
        {
            CloseRender(ref client, ref render);
            return false;
        }
        finally
        {
            if (device != null) try { Marshal.ReleaseComObject(device); } catch { }
            if (enumerator != null) try { Marshal.ReleaseComObject(enumerator); } catch { }
        }
    }

    private static bool OpenDefaultNonVcRender(
        string excludedVcId,
        int sampleRate,
        out IBtMicAudioClient? client,
        out IBtMicRenderClient? render,
        out uint bufferFrames)
    {
        client = null;
        render = null;
        bufferFrames = 0;

        IBtMicEnumerator? enumerator = null;
        IBtMicDevice? device = null;
        try
        {
            enumerator = (IBtMicEnumerator)new BtMicEnumeratorCoClass();
            if (enumerator.GetDefaultAudioEndpoint(0, 0, out device) != 0 || device == null)
                return false;

            if (device.GetId(out string defId) == 0 &&
                !string.IsNullOrEmpty(excludedVcId) &&
                string.Equals(defId, excludedVcId, StringComparison.OrdinalIgnoreCase))
            {
                return false; // Never play sidetone back into VB-CABLE input (would echo into mic!)
            }

            return ActivateAndStartRender(device, sampleRate, out client, out render, out bufferFrames);
        }
        catch
        {
            CloseRender(ref client, ref render);
            return false;
        }
        finally
        {
            if (device != null) try { Marshal.ReleaseComObject(device); } catch { }
            if (enumerator != null) try { Marshal.ReleaseComObject(enumerator); } catch { }
        }
    }

    private static bool ActivateAndStartRender(
        IBtMicDevice device,
        int sampleRate,
        out IBtMicAudioClient? client,
        out IBtMicRenderClient? render,
        out uint bufferFrames)
    {
        client = null;
        render = null;
        bufferFrames = 0;

        Guid iid = IidAudioClient;
        if (device.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out object obj) != 0 || obj is not IBtMicAudioClient ac)
            return false;

        client = ac;

        var fmt = new WaveFormatEx
        {
            wFormatTag = 1, // WAVE_FORMAT_PCM
            nChannels = 1,
            nSamplesPerSec = (uint)sampleRate,
            wBitsPerSample = 16,
            nBlockAlign = 2,
            nAvgBytesPerSec = (uint)(sampleRate * 2),
            cbSize = 0
        };

        IntPtr fmtPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WaveFormatEx>());
        try
        {
            Marshal.StructureToPtr(fmt, fmtPtr, false);
            int hr = ac.Initialize(
                0, // AUDCLNT_SHAREMODE_SHARED
                AudclntStreamflagsAutoConvertPcm | AudclntStreamflagsSrcDefaultQuality,
                600_000, // 60 ms buffer
                0,
                fmtPtr,
                IntPtr.Zero);
            if (hr != 0)
            {
                CloseRender(ref client, ref render);
                return false;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(fmtPtr);
        }

        if (ac.GetBufferSize(out bufferFrames) != 0)
        {
            CloseRender(ref client, ref render);
            return false;
        }

        Guid riid = IidAudioRenderClient;
        if (ac.GetService(ref riid, out object rObj) != 0 || rObj is not IBtMicRenderClient rc)
        {
            CloseRender(ref client, ref render);
            return false;
        }

        render = rc;
        if (ac.Start() != 0)
        {
            CloseRender(ref client, ref render);
            return false;
        }

        return true;
    }

    private static void CloseRender(ref IBtMicAudioClient? client, ref IBtMicRenderClient? render)
    {
        if (client != null)
        {
            try { client.Stop(); } catch { }
        }
        if (render != null)
        {
            try { Marshal.ReleaseComObject(render); } catch { }
            render = null;
        }
        if (client != null)
        {
            try { Marshal.ReleaseComObject(client); } catch { }
            client = null;
        }
    }

    private void ClearRings()
    {
        lock (_ringLock) { _vcRead = 0; _vcWrite = 0; _vcCount = 0; }
        lock (_sideLock) { _sideRead = 0; _sideWrite = 0; _sideCount = 0; }
    }

    public void Dispose() => Stop();

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct WaveFormatEx
    {
        public ushort wFormatTag;
        public ushort nChannels;
        public uint nSamplesPerSec;
        public uint nAvgBytesPerSec;
        public ushort nBlockAlign;
        public ushort wBitsPerSample;
        public ushort cbSize;
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class BtMicEnumeratorCoClass { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IBtMicEnumerator
    {
        int EnumAudioEndpoints(int dataFlow, uint dwStateMask, out IntPtr ppDevices);
        int GetDefaultAudioEndpoint(int dataFlow, int role, out IBtMicDevice ppEndpoint);
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string pwstrId, out IBtMicDevice ppDevice);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IBtMicDevice
    {
        int Activate(ref Guid iid, uint dwClsCtx, IntPtr pActivationParams, [MarshalAs(UnmanagedType.IUnknown)] out object ppInterface);
        int OpenPropertyStore(uint stgmAccess, out IntPtr ppProperties);
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string ppstrId);
        int GetState(out uint pdwState);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IBtMicAudioClient
    {
        int Initialize(uint shareMode, uint streamFlags, long hnsBufferDuration, long hnsPeriodicity, IntPtr pFormat, IntPtr audioSessionGuid);
        int GetBufferSize(out uint pNumBufferFrames);
        int GetStreamLatency(out long phnsLatency);
        int GetCurrentPadding(out uint pNumPaddingFrames);
        int IsFormatSupported(uint shareMode, IntPtr pFormat, out IntPtr ppClosestMatch);
        int GetMixFormat(out IntPtr ppDeviceFormat);
        int GetDevicePeriod(out long phnsDefaultDevicePeriod, out long phnsMinimumDevicePeriod);
        int Start();
        int Stop();
        int Reset();
        int SetEventHandle(IntPtr eventHandle);
        int GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object ppv);
    }

    [ComImport, Guid("F294ACFC-3146-4483-A7BF-ADDCA7C260E2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IBtMicRenderClient
    {
        int GetBuffer(uint numFramesRequested, out IntPtr ppData);
        int ReleaseBuffer(uint numFramesWritten, uint dwFlags);
    }
}
