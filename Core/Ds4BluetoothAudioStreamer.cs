using System.Diagnostics;
using System.Runtime.InteropServices;
using DS4Hub.Models;

namespace DS4Hub.Core;

public struct BluetoothAudioStatus
{
    public bool IsStreaming;
    public bool RoutingToSpeaker;
    public bool UsingVirtualCable;
    public string SourceDeviceName;
    public long PacketsSent;
    public long WriteFailures;
    public long Underruns;
    public double RingFillMs;
    public double LastBtWriteMs;
    public string StatusMessage;
}

/// <summary>
/// Captures Windows system audio via WASAPI Loopback, resamples to 32 kHz,
/// encodes with SbcEncoder, and streams 16 ms HID 0x17 audio packets to a
/// Bluetooth-connected DualShock 4 (including 1st-gen CUH-ZCT1 / PID 05C4).
/// </summary>
public sealed class Ds4BluetoothAudioStreamer : IDisposable
{
    private const uint ClsCtxAll = 0x17;
    private const uint AudclntStreamflagsLoopback = 0x00020000;
    private const uint AudclntStreamflagsEventCallback = 0x00040000;
    private const uint AudclntStreamflagsAutoConvertPcm = 0x80000000;
    private const uint AudclntStreamflagsSrcDefaultQuality = 0x08000000;
    private const uint AudclntBufferflagsSilent = 0x00000002;
    private const string VirtualAudioDeviceProcessLoopback = @"VAD\Process_Loopback";
    private static readonly Guid IidAudioClient = new("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2");
    private static readonly Guid IidAudioCaptureClient = new("C8ADBD64-E71E-48A0-A4DE-185C395CD317");
    private static readonly Guid IidEndpointVolume = new("5CDF2C82-841E-4546-9722-0CF74078229A");
    private static readonly Guid SubtypeIeeeFloat = new("00000003-0000-0010-8000-00AA00389B71");
    private static readonly PropKey KeyFriendlyName = new(new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 14);
    private static readonly PropKey KeyInterfaceName = new(new Guid("026E516E-B814-414B-83CD-856D6FEF4822"), 2);

    private readonly Ds4HidTransport _hid;
    private readonly SbcEncoder _sbc = new();
    private readonly object _lifecycleLock = new();
    private readonly object _hostMuteLock = new();
    private readonly object _ringLock = new();
    private string? _mutedHostEndpointId;

    private CancellationTokenSource? _cts;
    private Thread? _captureThread;
    private Thread? _senderThread;
    private long _sessionGen;

    private volatile bool _isStreaming;
    private volatile bool _routeToSpeaker;
    private volatile bool _usingVirtualCable;
    private volatile bool _avoidVirtualCableCapture;
    private volatile bool _micArmed;
    private volatile bool _volumeMuted;
    private volatile bool _reopenRequested;
    private int _testChimeFramesRemaining;
    private int _testChimeTotalFrames;
    // Written by the capture thread, read by the UI thread
    private volatile string _sourceName = string.Empty;
    private volatile string _statusMessage = string.Empty;
    private long _packetsSent;
    private long _writeFailures;
    private long _underruns;
    private double _lastBtWriteMs;

    // 32 kHz stereo jitter ring buffer (16384 stereo frames = 512 ms capacity)
    // Sized to absorb Windows Process Loopback's periodic 50-85 ms scheduler/audiosrv stalls with 0 underruns.
    private const int RingCapacityFrames = 16384;
    private const int PrimeThresholdFrames = 2880; // 90 ms initial pre-buffer
    private const int TargetRingFrames = 3520;     // 110 ms steady-state cushion (absorbs up to ~94 ms capture stalls)
    private const int MaxRingFrames = 7040;        // 220 ms emergency overflow ceiling
    private readonly short[] _ring = new short[RingCapacityFrames * 2];
    private int _ringRead;
    private int _ringWrite;
    private int _ringCount;
    private bool _primed;
    private double _emaRingFill = TargetRingFrames;
    private double _rateAdjust;
    private long _unprimedDataStartTicks;
    private short _lastOutL;
    private short _lastOutR;

    // 16-tap Blackman-windowed sinc polyphase anti-aliasing resampler (256 phases)
    private const int ResampleTaps = 16;
    private const int ResampleHalfTaps = ResampleTaps / 2; // 8
    private const int ResamplePhases = 256;
    private float[] _sincTable = Array.Empty<float>();
    private int _sincTableSrcRate;
    private float[] _inBufL = new float[8192];
    private float[] _inBufR = new float[8192];
    private int _inCount;
    private double _resamplePhase;

    // Staging buffer used exclusively on CaptureThread before brief lock push into _ring
    private short[] _stageBuf = new short[2048 * 2];

    public bool IsStreaming => _isStreaming;

    private static readonly List<WeakReference<Ds4BluetoothAudioStreamer>> s_instances = new();

    public Ds4BluetoothAudioStreamer(Ds4HidTransport hid)
    {
        _hid = hid;
        lock (s_instances) s_instances.Add(new WeakReference<Ds4BluetoothAudioStreamer>(this));
    }

    /// <summary>
    /// Crash safety: un-mutes any PC output endpoint that a streamer muted for process loopback.
    /// Called from the global unhandled-exception handlers so a crash never leaves the speakers muted.
    /// </summary>
    public static void EmergencyRestoreAllHostMutes()
    {
        Ds4BluetoothAudioStreamer[] live;
        lock (s_instances)
        {
            live = s_instances
                .Select(w => w.TryGetTarget(out var s) ? s : null)
                .Where(s => s != null)
                .Cast<Ds4BluetoothAudioStreamer>()
                .ToArray();
        }
        foreach (var streamer in live)
        {
            try { streamer.RestoreHostOutputMute(); } catch { }
        }
    }

    public void UpdateTarget(bool routeToSpeaker, int volumePercent)
    {
        _routeToSpeaker = routeToSpeaker;
        // Hardware DAC volume (report 0x11 bytes 21..24) controls actual loudness cleanly;
        // keep full dynamic range into SBC for best SNR and mute PCM only when volume is 0%.
        _volumeMuted = volumePercent <= 0;
    }

    public void TriggerTestChime()
    {
        int total = 32000 * 900 / 1000; // 0.9 s at 32 kHz
        Volatile.Write(ref _testChimeTotalFrames, total);
        Interlocked.Exchange(ref _testChimeFramesRemaining, total);
    }

    public BluetoothAudioStatus GetStatus()
    {
        int ringFrames;
        lock (_ringLock) ringFrames = _ringCount;
        return new BluetoothAudioStatus
        {
            IsStreaming = _isStreaming,
            RoutingToSpeaker = _routeToSpeaker,
            UsingVirtualCable = _usingVirtualCable,
            SourceDeviceName = _sourceName,
            PacketsSent = Interlocked.Read(ref _packetsSent),
            WriteFailures = Interlocked.Read(ref _writeFailures),
            Underruns = Interlocked.Read(ref _underruns),
            RingFillMs = ringFrames / 32.0,
            LastBtWriteMs = Volatile.Read(ref _lastBtWriteMs),
            StatusMessage = _statusMessage
        };
    }

    public void RequestReopenCapture()
    {
        _reopenRequested = true;
    }

    public void SetVirtualCableReservedForMic(bool reserved)
    {
        if (_avoidVirtualCableCapture != reserved)
        {
            _avoidVirtualCableCapture = reserved;
            _reopenRequested = true;
        }
    }

    public void SetMicArmed(bool armed)
    {
        _micArmed = armed;
    }

    public void Start()
    {
        lock (_lifecycleLock)
        {
            if (_isStreaming) return;
            long sessionGen = Interlocked.Increment(ref _sessionGen);
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _isStreaming = true;
            Interlocked.Exchange(ref _packetsSent, 0);
            Interlocked.Exchange(ref _writeFailures, 0);
            Interlocked.Exchange(ref _underruns, 0);
            Volatile.Write(ref _lastBtWriteMs, 0.0);
            _statusMessage = AppLocalization.T("BtA_Starting");

            _captureThread = new Thread(() => CaptureThread(token, sessionGen))
            {
                IsBackground = true,
                Priority = ThreadPriority.Highest,
                Name = "DS4Hub-BtAudioCapture"
            };
            _captureThread.SetApartmentState(ApartmentState.MTA);

            _senderThread = new Thread(() => SenderThread(token, sessionGen))
            {
                IsBackground = true,
                Priority = ThreadPriority.Highest,
                Name = "DS4Hub-BtAudioSender"
            };
            _senderThread.SetApartmentState(ApartmentState.MTA);

            _captureThread.Start();
            _senderThread.Start();
        }
    }

    public void Stop()
    {
        CancellationTokenSource? cts;
        Thread? capThread;
        Thread? sendThread;
        lock (_lifecycleLock)
        {
            if (!_isStreaming && _captureThread == null && _senderThread == null) return;
            Interlocked.Increment(ref _sessionGen);
            _isStreaming = false;
            cts = _cts;
            capThread = _captureThread;
            sendThread = _senderThread;
            _cts = null;
            _captureThread = null;
            _senderThread = null;
        }

        try { cts?.Cancel(); } catch { }
        try { capThread?.Join(1500); } catch { }
        try { sendThread?.Join(1500); } catch { }
        try { cts?.Dispose(); } catch { }
        RestoreHostOutputMute();
        _statusMessage = string.Empty;
    }

    /// <summary>
    /// Dedicated event-driven WASAPI capture + resampling thread.
    /// Completely decoupled from blocking Bluetooth HID writes so Windows Process Loopback's
    /// 10 ms (480-frame) internal buffer NEVER overflows or drops packets.
    /// </summary>
    private void CaptureThread(CancellationToken ct, long sessionGen)
    {
        uint mmcssTaskIndex = 0;
        IntPtr mmcssHandle = IntPtr.Zero;
        try { mmcssHandle = AvSetMmThreadCharacteristicsW("Pro Audio", ref mmcssTaskIndex); } catch { }
        try
        {
            while (!ct.IsCancellationRequested && _hid.IsConnected &&
                   !_hid.IsDualSense && _hid.ConnectionType == Ds4ConnectionType.Bluetooth)
            {
                IWasapiClient? audioClient = null;
                IWasapiCaptureClient? captureClient = null;
                AutoResetEvent? captureEvent = null;
                int srcRate = 48000;
                int srcChannels = 2;
                bool srcIsFloat = true;
                int srcBits = 32;

                try
                {
                    _reopenRequested = false;
                    string vcName = string.Empty;
                    bool usedVirtualCable = !_avoidVirtualCableCapture && OpenVirtualCableCapture(
                        out audioClient, out captureClient, out captureEvent,
                        out srcRate, out srcChannels, out srcIsFloat, out srcBits, out vcName);

                    if (usedVirtualCable)
                    {
                        _usingVirtualCable = true;
                        RestoreHostOutputMute(); // Laptop speakers stay completely independent!
                        _sourceName = string.IsNullOrEmpty(vcName) ? AppLocalization.T("BtA_SourceVirtual") : vcName;
                    }
                    else
                    {
                        _usingVirtualCable = false;
                        bool usedProcessLoopback = OpenProcessLoopback(
                            out audioClient, out captureClient, out captureEvent,
                            out srcRate, out srcChannels, out srcIsFloat, out srcBits);

                        if (usedProcessLoopback)
                        {
                            if (ct.IsCancellationRequested) break;
                            bool mutedHost = MuteHostOutputIfNeeded(out string hostName);
                            _sourceName = mutedHost
                                ? (string.IsNullOrEmpty(hostName) ? AppLocalization.T("BtA_SourceSystemMuted") : AppLocalization.F("BtA_SourceMuted", hostName))
                                : (string.IsNullOrEmpty(hostName) ? AppLocalization.T("BtA_SourceSystem") : hostName);
                        }
                        else if (!OpenDefaultLoopback(out audioClient, out captureClient, out srcRate, out srcChannels, out srcIsFloat, out srcBits, out string defaultName))
                        {
                            _statusMessage = AppLocalization.T("BtA_CaptureRetry");
                            Thread.Sleep(500);
                            continue;
                        }
                        else
                        {
                            _sourceName = defaultName;
                        }
                    }

                    EnsureSincTable(srcRate);
                    ResetResamplerState();
                    lock (_ringLock)
                    {
                        ClearRingUnlocked();
                        _primed = false;
                        _emaRingFill = TargetRingFrames;
                        _unprimedDataStartTicks = 0;
                    }
                    Volatile.Write(ref _rateAdjust, 0.0);
                    _statusMessage = AppLocalization.T("BtA_Active");

                    while (!ct.IsCancellationRequested && _hid.IsConnected &&
                           _hid.ConnectionType == Ds4ConnectionType.Bluetooth)
                    {
                        if (captureEvent != null)
                        {
                            // Event-driven wake-up within ~0.05 ms of every 10 ms WASAPI packet
                            captureEvent.WaitOne(20);
                        }
                        else
                        {
                            Thread.Sleep(4);
                        }

                        if (ct.IsCancellationRequested || _reopenRequested) break;

                        if (!DrainLoopback(captureClient!, srcRate, srcChannels, srcIsFloat, srcBits))
                        {
                            // Default audio device changed or invalidated — reopen cleanly
                            break;
                        }
                    }
                }
                catch
                {
                    if (!ct.IsCancellationRequested) Thread.Sleep(400);
                }
                finally
                {
                    if (audioClient != null)
                    {
                        try { audioClient.Stop(); } catch { }
                    }
                    if (captureClient != null)
                    {
                        try { Marshal.ReleaseComObject(captureClient); } catch { }
                    }
                    if (audioClient != null)
                    {
                        try { Marshal.ReleaseComObject(audioClient); } catch { }
                    }
                    try { captureEvent?.Dispose(); } catch { }
                }
            }
        }
        finally
        {
            if (Volatile.Read(ref _sessionGen) == sessionGen)
            {
                _usingVirtualCable = false;
                RestoreHostOutputMute();
            }
            if (mmcssHandle != IntPtr.Zero)
            {
                try { AvRevertMmThreadCharacteristics(mmcssHandle); } catch { }
            }
        }
    }

    /// <summary>
    /// Dedicated Bluetooth HID 0x14 (270 B) SBC encoder & sender thread:
    /// - 3.5mm AUX (Stereo): 2 frames × 109 B = 218 B every 8.0 ms (bitpool 48)
    /// - Internal Speaker (Mono): 4 frames × 56 B = 224 B every 16.0 ms (bitpool 24, native DS4 speaker profile)
    /// </summary>
    private void SenderThread(CancellationToken ct, long sessionGen)
    {
        timeBeginPeriod(1);
        uint mmcssTaskIndex = 0;
        IntPtr mmcssHandle = IntPtr.Zero;
        try { mmcssHandle = AvSetMmThreadCharacteristicsW("Pro Audio", ref mmcssTaskIndex); } catch { }
        try
        {
            const int auxFramesPerPacket = 2;     // 2 × 128 = 256 samples = 8.0 ms (218 B)
            const int speakerFramesPerPacket = 4; // 4 × 128 = 512 samples = 16.0 ms (224 B)
            const int maxSamplesPerPacket = speakerFramesPerPacket * SbcEncoder.SamplesPerFrame;

            _sbc.Reset();
            ushort frameCounter = 0;
            short[] packetPcm = new short[maxSamplesPerPacket * 2];
            byte[] sbcPayload = new byte[Math.Max(
                auxFramesPerPacket * SbcEncoder.JointStereoFrameBytes,
                speakerFramesPerPacket * SbcEncoder.MonoFrameBytes)];

            long ticksPerAuxPacket = (long)Math.Round(Stopwatch.Frequency * 0.008);     // 8.0 ms
            long ticksPerSpeakerPacket = (long)Math.Round(Stopwatch.Frequency * 0.016); // 16.0 ms
            bool prevToSpeaker = _routeToSpeaker;
            long nextSendTick = Stopwatch.GetTimestamp() + (prevToSpeaker ? ticksPerSpeakerPacket : ticksPerAuxPacket);

            while (!ct.IsCancellationRequested && _hid.IsConnected &&
                   !_hid.IsDualSense && _hid.ConnectionType == Ds4ConnectionType.Bluetooth)
            {
                bool toSpeaker = _routeToSpeaker;
                long ticksPerPacket = toSpeaker ? ticksPerSpeakerPacket : ticksPerAuxPacket;

                long now = Stopwatch.GetTimestamp();
                if (toSpeaker != prevToSpeaker)
                {
                    prevToSpeaker = toSpeaker;
                    _sbc.Reset();
                    nextSendTick = now + ticksPerPacket;
                }

                if (now < nextSendTick)
                {
                    double remainMs = (nextSendTick - now) * 1000.0 / Stopwatch.Frequency;
                    if (remainMs > 1.8)
                        Thread.Sleep((int)Math.Max(1, remainMs - 1.2));
                    else if (remainMs > 0.25)
                        Thread.Sleep(0);
                    else
                        Thread.SpinWait(64);
                    continue;
                }

                // Never burst multiple packets back-to-back into DS4's small hardware FIFO
                if (now - nextSendTick > ticksPerPacket * 2)
                    nextSendTick = now + ticksPerPacket;
                else
                    nextSendTick += ticksPerPacket;

                int framesPerPacket = toSpeaker ? speakerFramesPerPacket : auxFramesPerPacket;
                int samplesPerPacket = framesPerPacket * SbcEncoder.SamplesPerFrame;

                // Pull 256 (AUX) or 512 (Speaker) stereo 32 kHz samples
                FillPacketPcm(packetPcm, samplesPerPacket, now);

                // Encode SBC frames (2 × 109 = 218 B for AUX Headphones, or 4 × 56 = 224 B for Internal Speaker)
                int frameSize = toSpeaker ? SbcEncoder.MonoFrameBytes : SbcEncoder.JointStereoFrameBytes;
                for (int f = 0; f < framesPerPacket; f++)
                {
                    var pcmSlice = packetPcm.AsSpan(f * SbcEncoder.SamplesPerFrame * 2, SbcEncoder.SamplesPerFrame * 2);
                    var outSlice = sbcPayload.AsSpan(f * frameSize, frameSize);
                    _sbc.EncodeFrame(pcmSlice, outSlice, mono: toSpeaker);
                }

                long wStart = Stopwatch.GetTimestamp();
                bool sent = _hid.SendDs4BluetoothAudioReport(
                    sbcPayload.AsSpan(0, framesPerPacket * frameSize), frameCounter, toSpeaker, useCompactReport14: true, micActive: _micArmed);
                long wEnd = Stopwatch.GetTimestamp();
                Volatile.Write(ref _lastBtWriteMs, (wEnd - wStart) * 1000.0 / Stopwatch.Frequency);

                if (sent)
                {
                    Interlocked.Increment(ref _packetsSent);
                    frameCounter = (ushort)(frameCounter + framesPerPacket);
                }
                else
                {
                    Interlocked.Increment(ref _writeFailures);
                }
            }
        }
        finally
        {
            if (mmcssHandle != IntPtr.Zero)
            {
                try { AvRevertMmThreadCharacteristics(mmcssHandle); } catch { }
            }
            timeEndPeriod(1);
            if (Volatile.Read(ref _sessionGen) == sessionGen)
                _isStreaming = false;
        }
    }

    private void ResetResamplerState()
    {
        Array.Clear(_inBufL, 0, ResampleHalfTaps);
        Array.Clear(_inBufR, 0, ResampleHalfTaps);
        _inCount = ResampleHalfTaps;
        _resamplePhase = ResampleHalfTaps - 1;
    }

    private void EnsureSincTable(int srcRate)
    {
        if (_sincTableSrcRate == srcRate && _sincTable.Length == ResamplePhases * ResampleTaps)
            return;

        double baseRatio = srcRate / 32000.0;
        // Cutoff at 90% of target Nyquist (14.4 kHz for 32 kHz output) to eliminate aliasing completely
        double fc = Math.Min(0.45, 0.45 / baseRatio);
        var table = new float[ResamplePhases * ResampleTaps];

        for (int p = 0; p < ResamplePhases; p++)
        {
            double frac = p / (double)ResamplePhases;
            double sum = 0.0;
            int row = p * ResampleTaps;

            for (int k = 0; k < ResampleTaps; k++)
            {
                double d = (k - (ResampleHalfTaps - 1)) - frac; // [-7-frac .. +8-frac]
                double u = (d + ResampleHalfTaps) / ResampleTaps; // [0 .. 1]
                double win = 0.42 - 0.5 * Math.Cos(2.0 * Math.PI * u) + 0.08 * Math.Cos(4.0 * Math.PI * u);
                double x = 2.0 * Math.PI * fc * d;
                double sinc = Math.Abs(x) < 1e-9 ? 1.0 : Math.Sin(x) / x;
                double val = win * sinc;
                table[row + k] = (float)val;
                sum += val;
            }

            if (Math.Abs(sum) > 1e-9)
            {
                float inv = (float)(1.0 / sum);
                for (int k = 0; k < ResampleTaps; k++)
                    table[row + k] *= inv;
            }
        }

        _sincTable = table;
        _sincTableSrcRate = srcRate;
    }

    private void FillPacketPcm(short[] dstStereo, int sampleCount, long nowTicks)
    {
        int chimeInitial = Volatile.Read(ref _testChimeFramesRemaining);
        if (chimeInitial > 0)
        {
            int chimeLeft = chimeInitial;
            int total = Volatile.Read(ref _testChimeTotalFrames);
            for (int i = 0; i < sampleCount; i++)
            {
                if (chimeLeft > 0)
                {
                    int idx = total - chimeLeft;
                    double t = idx / 32000.0;
                    double l = 0.0, r = 0.0;
                    if (t < 0.28)
                    {
                        double env = Math.Sin(Math.PI * t / 0.28);
                        l = Math.Sin(2.0 * Math.PI * 523.25 * t) * env * 0.45;
                    }
                    else if (t >= 0.32 && t < 0.60)
                    {
                        double loc = t - 0.32;
                        double env = Math.Sin(Math.PI * loc / 0.28);
                        r = Math.Sin(2.0 * Math.PI * 659.25 * loc) * env * 0.45;
                    }
                    else if (t >= 0.64 && t < 0.90)
                    {
                        double loc = t - 0.64;
                        double env = Math.Sin(Math.PI * loc / 0.26);
                        double s = Math.Sin(2.0 * Math.PI * 783.99 * loc) * env * 0.40;
                        l = s;
                        r = s;
                    }
                    dstStereo[i * 2] = (short)Math.Clamp(l * 32767.0, -32768, 32767);
                    dstStereo[i * 2 + 1] = (short)Math.Clamp(r * 32767.0, -32768, 32767);
                    chimeLeft--;
                }
                else
                {
                    dstStereo[i * 2] = 0;
                    dstStereo[i * 2 + 1] = 0;
                }
            }
            // Only commit decrement if TriggerTestChime didn't restart a fresh chime concurrently
            Interlocked.CompareExchange(ref _testChimeFramesRemaining, chimeLeft, chimeInitial);
            lock (_ringLock)
            {
                ClearRingUnlocked();
                _primed = false;
            }
            return;
        }

        int take;
        lock (_ringLock)
        {
            // Emergency overflow guard (e.g., after OS sleep/stall): trim back to target
            if (_ringCount > MaxRingFrames)
            {
                int drop = _ringCount - TargetRingFrames;
                _ringRead = (_ringRead + drop) % RingCapacityFrames;
                _ringCount -= drop;
                _emaRingFill = _ringCount;
            }

            // Pre-buffer up to PrimeThresholdFrames (90 ms) on initial start before pulling real audio
            if (!_primed)
            {
                if (_ringCount >= PrimeThresholdFrames)
                {
                    _primed = true;
                    _emaRingFill = _ringCount;
                    _unprimedDataStartTicks = 0;
                }
                else if (_ringCount > 0)
                {
                    if (_unprimedDataStartTicks == 0)
                        _unprimedDataStartTicks = nowTicks;
                    double waitMs = (nowTicks - _unprimedDataStartTicks) * 1000.0 / Stopwatch.Frequency;
                    if (waitMs >= 110.0)
                    {
                        _primed = true;
                        _emaRingFill = TargetRingFrames;
                        _unprimedDataStartTicks = 0;
                    }
                    else
                    {
                        Array.Clear(dstStereo);
                        Volatile.Write(ref _rateAdjust, 0.0);
                        return;
                    }
                }
                else
                {
                    _unprimedDataStartTicks = 0;
                    Array.Clear(dstStereo);
                    Volatile.Write(ref _rateAdjust, 0.0);
                    return;
                }
            }

            _emaRingFill = _emaRingFill * 0.96 + _ringCount * 0.04;
            double fillError = _emaRingFill - TargetRingFrames;
            double rateAdj = Math.Clamp(fillError * 0.000004, -0.005, 0.005);
            Volatile.Write(ref _rateAdjust, rateAdj);

            take = Math.Min(sampleCount, _ringCount);
            for (int i = 0; i < take; i++)
            {
                int rIdx = _ringRead * 2;
                short l = _ring[rIdx];
                short r = _ring[rIdx + 1];
                dstStereo[i * 2] = l;
                dstStereo[i * 2 + 1] = r;
                _lastOutL = l;
                _lastOutR = r;
                _ringRead = (_ringRead + 1) % RingCapacityFrames;
            }
            _ringCount -= take;

            if (take < sampleCount)
            {
                Interlocked.Increment(ref _underruns);
                _emaRingFill = 0;
                Volatile.Write(ref _rateAdjust, -0.005);
            }
        }

        if (take < sampleCount)
        {
            // Smoothly ramp last sample to 0 over up to 64 samples (no click!)
            int fadeLen = Math.Min(64, sampleCount - take);
            for (int i = 0; i < fadeLen; i++)
            {
                float k = 1f - (i + 1f) / fadeLen;
                dstStereo[(take + i) * 2] = (short)Math.Round(_lastOutL * k);
                dstStereo[(take + i) * 2 + 1] = (short)Math.Round(_lastOutR * k);
            }
            int zeroStart = take + fadeLen;
            if (zeroStart < sampleCount)
                Array.Clear(dstStereo, zeroStart * 2, (sampleCount - zeroStart) * 2);

            _lastOutL = 0;
            _lastOutR = 0;
        }
    }

    private bool DrainLoopback(IWasapiCaptureClient capture, int srcRate, int srcChannels, bool srcIsFloat, int srcBits)
    {
        // Guard against a bogus mix format (0 Hz / 0 channels): a zero or negative ratio would make the
        // resampler loop forever on this high-priority "Pro Audio" thread.
        if (srcRate <= 0 || srcChannels <= 0) return false;
        double ratio = (srcRate / 32000.0) * (1.0 + Volatile.Read(ref _rateAdjust));
        if (!(ratio > 0.01) || double.IsNaN(ratio)) return false;
        bool muted = _volumeMuted;

        while (true)
        {
            int hr = capture.GetNextPacketSize(out uint packetFrames);
            if (hr != 0) return false;
            if (packetFrames == 0) return true;

            hr = capture.GetBuffer(out IntPtr dataPtr, out uint numFrames, out uint flags, out _, out _);
            if (hr != 0) return false;

            try
            {
                bool silent = muted || (flags & AudclntBufferflagsSilent) != 0 || dataPtr == IntPtr.Zero;
                int frames = (int)numFrames;
                if (frames > 0)
                {
                    AppendAndResample(dataPtr, frames, srcChannels, srcIsFloat, srcBits, silent, ratio);
                }
            }
            finally
            {
                capture.ReleaseBuffer(numFrames);
            }
        }
    }

    private void AppendAndResample(IntPtr dataPtr, int frames, int channels, bool isFloat, int bits, bool silent, double ratio)
    {
        // Ensure continuous input sliding buffer has space for new frames
        int needed = _inCount + frames;
        if (needed > _inBufL.Length)
        {
            int newSize = Math.Max(needed + 1024, _inBufL.Length * 2);
            Array.Resize(ref _inBufL, newSize);
            Array.Resize(ref _inBufR, newSize);
        }

        if (silent)
        {
            Array.Clear(_inBufL, _inCount, frames);
            Array.Clear(_inBufR, _inCount, frames);
        }
        else
        {
            for (int i = 0; i < frames; i++)
            {
                ReadStereoSample(dataPtr, i, channels, isFloat, bits, out float l, out float r);
                _inBufL[_inCount + i] = l;
                _inBufR[_inCount + i] = r;
            }
        }
        _inCount += frames;

        float[] table = _sincTable;
        double phase = _resamplePhase;
        int limit = _inCount - ResampleHalfTaps;
        int stageFrames = 0;

        while (phase < limit)
        {
            int idx0 = (int)phase;
            double frac = phase - idx0;
            int p = (int)(frac * ResamplePhases);
            if (p >= ResamplePhases) p = ResamplePhases - 1;

            int row = p * ResampleTaps;
            int srcBase = idx0 - (ResampleHalfTaps - 1);
            float sumL = 0f;
            float sumR = 0f;
            for (int k = 0; k < ResampleTaps; k++)
            {
                float h = table[row + k];
                sumL += h * _inBufL[srcBase + k];
                sumR += h * _inBufR[srcBase + k];
            }

            if ((stageFrames + 1) * 2 > _stageBuf.Length)
                Array.Resize(ref _stageBuf, _stageBuf.Length * 2);

            // Gentle headroom + soft-clipping ceiling prevents harsh digital clipping before SBC
            _stageBuf[stageFrames * 2] = FloatToSoftClippedInt16(sumL * 0.92f);
            _stageBuf[stageFrames * 2 + 1] = FloatToSoftClippedInt16(sumR * 0.92f);
            stageFrames++;

            phase += ratio;
        }

        if (stageFrames > 0)
        {
            lock (_ringLock)
            {
                for (int i = 0; i < stageFrames; i++)
                    PushRingSampleUnlocked(_stageBuf[i * 2], _stageBuf[i * 2 + 1]);
            }
        }

        // Compact consumed samples while preserving at least ResampleHalfTaps history for seamless next packet
        int consumed = Math.Min((int)phase - (ResampleHalfTaps - 1), _inCount - ResampleHalfTaps);
        if (consumed > 0)
        {
            int remain = _inCount - consumed;
            Array.Copy(_inBufL, consumed, _inBufL, 0, remain);
            Array.Copy(_inBufR, consumed, _inBufR, 0, remain);
            _inCount = remain;
            phase -= consumed;
        }
        _resamplePhase = phase;
    }

    private static short FloatToSoftClippedInt16(float x)
    {
        if (x > 0.92f)
            x = 0.92f + 0.08f * MathF.Tanh((x - 0.92f) / 0.08f);
        else if (x < -0.92f)
            x = -0.92f + 0.08f * MathF.Tanh((x + 0.92f) / 0.08f);
        return (short)Math.Clamp(MathF.Round(x * 32767f), -32768f, 32767f);
    }

    private static unsafe void ReadStereoSample(IntPtr ptr, int frameIndex, int channels, bool isFloat, int bits, out float left, out float right)
    {
        if (isFloat && bits == 32)
        {
            float* fp = (float*)ptr + frameIndex * channels;
            left = fp[0];
            right = channels >= 2 ? fp[1] : fp[0];
        }
        else if (bits == 16)
        {
            short* sp = (short*)ptr + frameIndex * channels;
            left = sp[0] / 32768f;
            right = (channels >= 2 ? sp[1] : sp[0]) / 32768f;
        }
        else if (bits == 32)
        {
            int* ip = (int*)ptr + frameIndex * channels;
            left = ip[0] / 2147483648f;
            right = (channels >= 2 ? ip[1] : ip[0]) / 2147483648f;
        }
        else if (bits == 24)
        {
            // Packed 24-bit little-endian PCM (3 bytes per sample)
            byte* bp = (byte*)ptr + (long)frameIndex * channels * 3;
            left = Read24(bp);
            right = channels >= 2 ? Read24(bp + 3) : left;
        }
        else
        {
            left = 0f;
            right = 0f;
        }
    }

    private static unsafe float Read24(byte* p)
    {
        int v = p[0] | (p[1] << 8) | (p[2] << 16);
        if ((v & 0x800000) != 0) v |= unchecked((int)0xFF000000); // sign-extend
        return v / 8388608f;
    }

    private void PushRingSampleUnlocked(short l, short r)
    {
        if (_ringCount >= RingCapacityFrames)
        {
            _ringRead = (_ringRead + 1) % RingCapacityFrames;
            _ringCount--;
        }
        int wIdx = _ringWrite * 2;
        _ring[wIdx] = l;
        _ring[wIdx + 1] = r;
        _ringWrite = (_ringWrite + 1) % RingCapacityFrames;
        _ringCount++;
    }

    private void ClearRingUnlocked()
    {
        _ringRead = 0;
        _ringWrite = 0;
        _ringCount = 0;
    }

    /// <summary>
    /// Captures directly from an installed VB-CABLE virtual audio cable (CABLE Output capture
    /// or CABLE Input loopback). This lets Windows treat DS4 Bluetooth AUX as a dedicated
    /// playback output device completely independent of the laptop speakers.
    /// </summary>
    private static bool OpenVirtualCableCapture(
        out IWasapiClient? client,
        out IWasapiCaptureClient? capture,
        out AutoResetEvent? captureEvent,
        out int sampleRate,
        out int channels,
        out bool isFloat,
        out int bits,
        out string deviceName)
    {
        client = null;
        capture = null;
        captureEvent = null;
        sampleRate = 48000;
        channels = 2;
        isFloat = true;
        bits = 32;
        deviceName = string.Empty;

        IWasapiEnumerator? enumerator = null;
        IWasapiDevice? targetDev = null;
        IntPtr fmtPtr = IntPtr.Zero;
        bool useLoopback = false;
        bool ok = false;

        try
        {
            enumerator = (IWasapiEnumerator)new WasapiEnumeratorCoClass();
            // 1. Prefer active VB-CABLE Capture endpoint (CABLE Output) — full buffer, native Windows volume support
            targetDev = FindActiveVirtualCableDevice(enumerator, flow: 1 /* eCapture */, out deviceName);
            if (targetDev == null)
            {
                // 2. Fallback: WASAPI Loopback directly on VB-CABLE Render endpoint (CABLE Input)
                targetDev = FindActiveVirtualCableDevice(enumerator, flow: 0 /* eRender */, out deviceName);
                if (targetDev == null) return false;
                useLoopback = true;
            }
            else
            {
                // Read matching Render endpoint friendly name (e.g. if user renamed it "DS4 Bluetooth AUX")
                var renderDev = FindActiveVirtualCableDevice(enumerator, flow: 0 /* eRender */, out string renderName);
                if (renderDev != null)
                {
                    if (!string.IsNullOrWhiteSpace(renderName)) deviceName = renderName;
                    try { Marshal.ReleaseComObject(renderDev); } catch { }
                }
            }

            Guid iidClient = IidAudioClient;
            if (targetDev.Activate(ref iidClient, ClsCtxAll, IntPtr.Zero, out object clientObj) != 0 || clientObj == null)
                return false;

            client = (IWasapiClient)clientObj;
            if (client.GetMixFormat(out fmtPtr) != 0 || fmtPtr == IntPtr.Zero)
                return false;

            var wfx = Marshal.PtrToStructure<WAVEFORMATEX>(fmtPtr);
            sampleRate = (int)wfx.nSamplesPerSec;
            channels = wfx.nChannels;
            bits = wfx.wBitsPerSample;

            if (wfx.wFormatTag == 3)
            {
                isFloat = true;
            }
            else if (wfx.wFormatTag == 0xFFFE && wfx.cbSize >= 22)
            {
                Guid subFormat = Marshal.PtrToStructure<Guid>(IntPtr.Add(fmtPtr, 24));
                isFloat = subFormat == SubtypeIeeeFloat;
            }
            else
            {
                isFloat = false;
            }

            Guid sessionGuid = Guid.Empty;
            if (!useLoopback)
            {
                int hr = client.Initialize(0 /* SHARED */, AudclntStreamflagsEventCallback, 1_000_000, 0, fmtPtr, ref sessionGuid);
                if (hr == 0)
                {
                    captureEvent = new AutoResetEvent(false);
                    if (client.SetEventHandle(captureEvent.SafeWaitHandle.DangerousGetHandle()) != 0)
                    {
                        captureEvent.Dispose();
                        captureEvent = null;
                        return false;
                    }
                }
                else
                {
                    hr = client.Initialize(0 /* SHARED */, 0, 1_000_000, 0, fmtPtr, ref sessionGuid);
                    if (hr != 0) return false;
                }
            }
            else
            {
                int hr = client.Initialize(0 /* SHARED */, AudclntStreamflagsLoopback, 1_000_000, 0, fmtPtr, ref sessionGuid);
                if (hr != 0) return false;
            }

            Guid iidCap = IidAudioCaptureClient;
            if (client.GetService(ref iidCap, out object capObj) != 0 || capObj == null)
                return false;
            capture = (IWasapiCaptureClient)capObj;

            if (client.Start() != 0)
                return false;

            ok = true;
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            // Release partially-initialized WASAPI objects on every failure path (not only on exceptions)
            if (!ok) ReleaseCaptureObjects(ref client, ref capture, ref captureEvent);
            if (fmtPtr != IntPtr.Zero) Marshal.FreeCoTaskMem(fmtPtr);
            if (targetDev != null) try { Marshal.ReleaseComObject(targetDev); } catch { }
            if (enumerator != null) try { Marshal.ReleaseComObject(enumerator); } catch { }
        }
    }

    private static IWasapiDevice? FindActiveVirtualCableDevice(IWasapiEnumerator enumerator, int flow, out string friendlyName)
    {
        friendlyName = string.Empty;
        if (enumerator.EnumAudioEndpoints(flow, 0x00000001 /* ACTIVE */, out var col) != 0 || col == null)
            return null;
        try
        {
            col.GetCount(out uint count);
            for (uint i = 0; i < count; i++)
            {
                if (col.Item(i, out var dev) != 0 || dev == null) continue;
                ReadDeviceNames(dev, out string friendly, out string ifaceName);
                if (ControllerAudioManager.IsVirtualAudioCable(friendly, ifaceName))
                {
                    friendlyName = !string.IsNullOrWhiteSpace(friendly) ? friendly : ifaceName;
                    return dev;
                }
                Marshal.ReleaseComObject(dev);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(col);
        }
        return null;
    }

    private static void ReadDeviceNames(IWasapiDevice dev, out string friendly, out string ifaceName)
    {
        friendly = string.Empty;
        ifaceName = string.Empty;
        if (dev.OpenPropertyStore(0, out var store) != 0 || store == null) return;
        try
        {
            friendly = ReadPropString(store, KeyFriendlyName);
            ifaceName = ReadPropString(store, KeyInterfaceName);
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    private static string ReadPropString(IWasapiPropStore store, PropKey key)
    {
        var k = key;
        if (store.GetValue(ref k, out var pv) != 0) return string.Empty;
        try
        {
            return pv.vt == 31 && pv.p1 != IntPtr.Zero ? Marshal.PtrToStringUni(pv.p1) ?? string.Empty : string.Empty;
        }
        finally
        {
            PropVariantClear(ref pv);
        }
    }

    /// <summary>
    /// Opens Windows 10 (20348+) / Windows 11 Process Loopback excluding our own PID,
    /// using event-driven callbacks so its 10 ms internal buffer never overflows.
    /// </summary>
    private static bool OpenProcessLoopback(
        out IWasapiClient? client,
        out IWasapiCaptureClient? capture,
        out AutoResetEvent? captureEvent,
        out int sampleRate,
        out int channels,
        out bool isFloat,
        out int bits)
    {
        client = null;
        capture = null;
        captureEvent = null;
        sampleRate = 48000;
        channels = 2;
        isFloat = true;
        bits = 32;

        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 20348))
            return false;

        IntPtr pActParams = IntPtr.Zero;
        IntPtr pPropVar = IntPtr.Zero;
        IntPtr pFmt = IntPtr.Zero;
        IActivateAudioInterfaceAsyncOperation? asyncOp = null;
        bool ok = false;

        try
        {
            var actParams = new AudioClientActivationParams
            {
                ActivationType = 1, // AUDIOCLIENT_ACTIVATION_TYPE_PROCESS_LOOPBACK
                ProcessLoopbackParams = new AudioClientProcessLoopbackParams
                {
                    TargetProcessId = (uint)Environment.ProcessId,
                    ProcessLoopbackMode = 1 // PROCESS_LOOPBACK_MODE_EXCLUDE_TARGET_PROCESS_TREE
                }
            };

            int actSize = Marshal.SizeOf<AudioClientActivationParams>();
            pActParams = Marshal.AllocHGlobal(actSize);
            Marshal.StructureToPtr(actParams, pActParams, false);

            var propVar = new PropVariant
            {
                vt = 65, // VT_BLOB
                p1 = (IntPtr)actSize,
                p2 = pActParams
            };
            pPropVar = Marshal.AllocHGlobal(Marshal.SizeOf<PropVariant>());
            Marshal.StructureToPtr(propVar, pPropVar, false);

            using var handler = new ProcessLoopbackActivationHandler();
            Guid iid = IidAudioClient;
            int hr = ActivateAudioInterfaceAsync(
                VirtualAudioDeviceProcessLoopback,
                ref iid,
                pPropVar,
                handler,
                out asyncOp);
            if (hr != 0) return false;

            if (!handler.Wait(2000) || handler.ActivateHr != 0 || handler.ActivatedClient == null)
            {
                handler.Abandon();
                return false;
            }

            client = handler.ActivatedClient;

            var wfx = new WAVEFORMATEX
            {
                wFormatTag = 3, // WAVE_FORMAT_IEEE_FLOAT
                nChannels = 2,
                nSamplesPerSec = 48000,
                wBitsPerSample = 32,
                nBlockAlign = 8,
                nAvgBytesPerSec = 48000 * 8,
                cbSize = 0
            };
            pFmt = Marshal.AllocHGlobal(Marshal.SizeOf<WAVEFORMATEX>());
            Marshal.StructureToPtr(wfx, pFmt, false);

            Guid sessionGuid = Guid.Empty;
            uint eventLoopbackFlags = AudclntStreamflagsLoopback | AudclntStreamflagsEventCallback;
            hr = client.Initialize(0 /* SHARED */, eventLoopbackFlags, 0, 0, pFmt, ref sessionGuid);
            if (hr == 0)
            {
                captureEvent = new AutoResetEvent(false);
                if (client.SetEventHandle(captureEvent.SafeWaitHandle.DangerousGetHandle()) != 0)
                {
                    captureEvent.Dispose();
                    captureEvent = null;
                    return false;
                }
            }
            else
            {
                // Fallback without event callback
                hr = client.Initialize(0 /* SHARED */, AudclntStreamflagsLoopback, 1_000_000, 0, pFmt, ref sessionGuid);
                if (hr != 0)
                {
                    wfx.wFormatTag = 1; // WAVE_FORMAT_PCM
                    wfx.wBitsPerSample = 16;
                    wfx.nBlockAlign = 4;
                    wfx.nAvgBytesPerSec = 48000 * 4;
                    Marshal.StructureToPtr(wfx, pFmt, false);
                    isFloat = false;
                    bits = 16;
                    hr = client.Initialize(0 /* SHARED */, eventLoopbackFlags, 0, 0, pFmt, ref sessionGuid);
                    if (hr == 0)
                    {
                        captureEvent = new AutoResetEvent(false);
                        if (client.SetEventHandle(captureEvent.SafeWaitHandle.DangerousGetHandle()) != 0)
                        {
                            captureEvent.Dispose();
                            captureEvent = null;
                            return false;
                        }
                    }
                    else
                    {
                        return false;
                    }
                }
            }

            Guid iidCap = IidAudioCaptureClient;
            if (client.GetService(ref iidCap, out object capObj) != 0 || capObj == null)
                return false;
            capture = (IWasapiCaptureClient)capObj;

            if (client.Start() != 0)
                return false;

            ok = true;
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (!ok) ReleaseCaptureObjects(ref client, ref capture, ref captureEvent);
            if (asyncOp != null) try { Marshal.ReleaseComObject(asyncOp); } catch { }
            if (pFmt != IntPtr.Zero) Marshal.FreeHGlobal(pFmt);
            if (pPropVar != IntPtr.Zero) Marshal.FreeHGlobal(pPropVar);
            if (pActParams != IntPtr.Zero) Marshal.FreeHGlobal(pActParams);
        }
    }

    private bool MuteHostOutputIfNeeded(out string friendlyName)
    {
        friendlyName = string.Empty;
        IWasapiEnumerator? enumerator = null;
        IWasapiDevice? dev = null;
        IHostEndpointVolume? vol = null;

        try
        {
            enumerator = (IWasapiEnumerator)new WasapiEnumeratorCoClass();
            if (enumerator.GetDefaultAudioEndpoint(0 /* eRender */, 0 /* eConsole */, out dev) != 0 || dev == null)
                return false;

            friendlyName = ReadDeviceFriendlyName(dev);
            if (dev.GetId(out string devId) != 0 || string.IsNullOrEmpty(devId))
                return false;

            Guid iidVol = IidEndpointVolume;
            if (dev.Activate(ref iidVol, ClsCtxAll, IntPtr.Zero, out object volObj) != 0 || volObj == null)
                return false;

            vol = (IHostEndpointVolume)volObj;
            if (vol.GetMute(out bool alreadyMuted) != 0)
                return false;

            lock (_hostMuteLock)
            {
                if (!alreadyMuted)
                {
                    Guid ctx = Guid.Empty;
                    if (vol.SetMute(true, ref ctx) == 0)
                    {
                        _mutedHostEndpointId = devId;
                        return true;
                    }
                    return false;
                }
                return !string.IsNullOrEmpty(_mutedHostEndpointId)
                       && _mutedHostEndpointId.Equals(devId, StringComparison.OrdinalIgnoreCase);
            }
        }
        catch
        {
            return false;
        }
        finally
        {
            if (vol != null) try { Marshal.ReleaseComObject(vol); } catch { }
            if (dev != null) try { Marshal.ReleaseComObject(dev); } catch { }
            if (enumerator != null) try { Marshal.ReleaseComObject(enumerator); } catch { }
        }
    }

    private void RestoreHostOutputMute()
    {
        string? devId;
        lock (_hostMuteLock)
        {
            devId = _mutedHostEndpointId;
            _mutedHostEndpointId = null;
        }
        if (string.IsNullOrEmpty(devId)) return;

        IWasapiEnumerator? enumerator = null;
        IWasapiDevice? dev = null;
        IHostEndpointVolume? vol = null;
        try
        {
            enumerator = (IWasapiEnumerator)new WasapiEnumeratorCoClass();
            if (enumerator.GetDevice(devId, out dev) != 0 || dev == null) return;

            Guid iidVol = IidEndpointVolume;
            if (dev.Activate(ref iidVol, ClsCtxAll, IntPtr.Zero, out object volObj) != 0 || volObj == null) return;

            vol = (IHostEndpointVolume)volObj;
            Guid ctx = Guid.Empty;
            vol.SetMute(false, ref ctx);
        }
        catch { }
        finally
        {
            if (vol != null) try { Marshal.ReleaseComObject(vol); } catch { }
            if (dev != null) try { Marshal.ReleaseComObject(dev); } catch { }
            if (enumerator != null) try { Marshal.ReleaseComObject(enumerator); } catch { }
        }
    }

    private static bool OpenDefaultLoopback(
        out IWasapiClient? client,
        out IWasapiCaptureClient? capture,
        out int sampleRate,
        out int channels,
        out bool isFloat,
        out int bits,
        out string deviceName)
    {
        client = null;
        capture = null;
        sampleRate = 48000;
        channels = 2;
        isFloat = true;
        bits = 32;
        deviceName = string.Empty;

        IWasapiEnumerator? enumerator = null;
        IWasapiDevice? dev = null;
        IntPtr fmtPtr = IntPtr.Zero;
        bool ok = false;

        try
        {
            enumerator = (IWasapiEnumerator)new WasapiEnumeratorCoClass();
            if (enumerator.GetDefaultAudioEndpoint(0 /* eRender */, 0 /* eConsole */, out dev) != 0 || dev == null)
                return false;

            deviceName = ReadDeviceFriendlyName(dev);

            Guid iidClient = IidAudioClient;
            if (dev.Activate(ref iidClient, ClsCtxAll, IntPtr.Zero, out object clientObj) != 0 || clientObj == null)
                return false;

            client = (IWasapiClient)clientObj;
            if (client.GetMixFormat(out fmtPtr) != 0 || fmtPtr == IntPtr.Zero)
                return false;

            var wfx = Marshal.PtrToStructure<WAVEFORMATEX>(fmtPtr);
            sampleRate = (int)wfx.nSamplesPerSec;
            channels = wfx.nChannels;
            bits = wfx.wBitsPerSample;

            if (wfx.wFormatTag == 3) // WAVE_FORMAT_IEEE_FLOAT
            {
                isFloat = true;
            }
            else if (wfx.wFormatTag == 0xFFFE && wfx.cbSize >= 22) // WAVE_FORMAT_EXTENSIBLE
            {
                Guid subFormat = Marshal.PtrToStructure<Guid>(IntPtr.Add(fmtPtr, 24));
                isFloat = subFormat == SubtypeIeeeFloat;
            }
            else
            {
                isFloat = false;
            }

            // Initialize shared-mode loopback with 100 ms buffer so scheduler/BT stalls never drop frames
            Guid sessionGuid = Guid.Empty;
            int hr = client.Initialize(0 /* SHARED */, AudclntStreamflagsLoopback, 1_000_000, 0, fmtPtr, ref sessionGuid);
            if (hr != 0) return false;

            Guid iidCap = IidAudioCaptureClient;
            if (client.GetService(ref iidCap, out object capObj) != 0 || capObj == null)
                return false;
            capture = (IWasapiCaptureClient)capObj;

            if (client.Start() != 0)
                return false;

            ok = true;
            return true;
        }
        catch
        {
            return false;
        }
        finally
        {
            if (!ok)
            {
                AutoResetEvent? noEvent = null;
                ReleaseCaptureObjects(ref client, ref capture, ref noEvent);
            }
            if (fmtPtr != IntPtr.Zero) Marshal.FreeCoTaskMem(fmtPtr);
            if (dev != null) try { Marshal.ReleaseComObject(dev); } catch { }
            if (enumerator != null) try { Marshal.ReleaseComObject(enumerator); } catch { }
        }
    }

    private static void ReleaseCaptureObjects(
        ref IWasapiClient? client,
        ref IWasapiCaptureClient? capture,
        ref AutoResetEvent? captureEvent)
    {
        try { captureEvent?.Dispose(); } catch { }
        captureEvent = null;
        if (capture != null) { try { Marshal.ReleaseComObject(capture); } catch { } capture = null; }
        if (client != null) { try { Marshal.ReleaseComObject(client); } catch { } client = null; }
    }

    private static string ReadDeviceFriendlyName(IWasapiDevice dev)
    {
        if (dev.OpenPropertyStore(0, out var store) != 0 || store == null) return string.Empty;
        try
        {
            var key = KeyFriendlyName;
            if (store.GetValue(ref key, out var pv) != 0) return string.Empty;
            try
            {
                return pv.vt == 31 && pv.p1 != IntPtr.Zero ? Marshal.PtrToStringUni(pv.p1) ?? string.Empty : string.Empty;
            }
            finally
            {
                PropVariantClear(ref pv);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    public void Dispose() => Stop();

    #region Native WASAPI & Timer Interop

    [DllImport("winmm.dll")] private static extern uint timeBeginPeriod(uint period);
    [DllImport("winmm.dll")] private static extern uint timeEndPeriod(uint period);
    [DllImport("avrt.dll", CharSet = CharSet.Unicode)] private static extern IntPtr AvSetMmThreadCharacteristicsW(string taskName, ref uint taskIndex);
    [DllImport("avrt.dll")] private static extern bool AvRevertMmThreadCharacteristics(IntPtr avrtHandle);
    [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PropVariant pvar);
    [DllImport("mmdevapi.dll", CharSet = CharSet.Unicode)]
    private static extern int ActivateAudioInterfaceAsync(
        [MarshalAs(UnmanagedType.LPWStr)] string deviceInterfacePath,
        ref Guid riid,
        IntPtr activationParams,
        IActivateAudioInterfaceCompletionHandler completionHandler,
        out IActivateAudioInterfaceAsyncOperation activationOperation);

    [StructLayout(LayoutKind.Sequential)]
    private struct AudioClientProcessLoopbackParams
    {
        public uint TargetProcessId;
        public uint ProcessLoopbackMode;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AudioClientActivationParams
    {
        public uint ActivationType;
        public AudioClientProcessLoopbackParams ProcessLoopbackParams;
    }

    private sealed class ProcessLoopbackActivationHandler : IActivateAudioInterfaceCompletionHandler, IAgileObject, IDisposable
    {
        private readonly ManualResetEventSlim _done = new(false);
        private readonly object _sync = new();
        private bool _abandoned;
        public int ActivateHr { get; private set; } = -1;
        public IWasapiClient? ActivatedClient { get; private set; }

        public int ActivateCompleted(IActivateAudioInterfaceAsyncOperation activateOperation)
        {
            object? iface = null;
            try
            {
                int hr = activateOperation.GetActivateResult(out int actHr, out iface);
                lock (_sync)
                {
                    ActivateHr = hr == 0 ? actHr : hr;
                    if (!_abandoned && ActivateHr == 0 && iface != null)
                    {
                        ActivatedClient = (IWasapiClient)iface;
                        iface = null; // ownership transferred to the waiting caller
                    }
                }
            }
            catch
            {
                ActivateHr = -1;
            }
            finally
            {
                // Late completion after the caller gave up (or a failed result): release the COM object here
                if (iface != null && Marshal.IsComObject(iface))
                {
                    try { Marshal.ReleaseComObject(iface); } catch { }
                }
                try { _done.Set(); } catch { }
            }
            return 0;
        }

        public bool Wait(int timeoutMs) => _done.Wait(timeoutMs);

        /// <summary>
        /// Called when the caller stops waiting (timeout/failure). Any client delivered later is released
        /// by <see cref="ActivateCompleted"/> instead of leaking.
        /// </summary>
        public void Abandon()
        {
            IWasapiClient? late;
            lock (_sync)
            {
                _abandoned = true;
                late = ActivatedClient;
                ActivatedClient = null;
            }
            if (late != null)
            {
                try { Marshal.ReleaseComObject(late); } catch { }
            }
        }

        public void Dispose()
        {
            try { _done.Dispose(); } catch { }
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropKey
    {
        public Guid FmtId;
        public uint Pid;
        public PropKey(Guid f, uint p) { FmtId = f; Pid = p; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant
    {
        public ushort vt, r1, r2, r3;
        public IntPtr p1, p2;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct WAVEFORMATEX
    {
        public ushort wFormatTag;
        public ushort nChannels;
        public uint nSamplesPerSec;
        public uint nAvgBytesPerSec;
        public ushort nBlockAlign;
        public ushort wBitsPerSample;
        public ushort cbSize;
    }

    [ComImport, Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAgileObject { }

    [ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IActivateAudioInterfaceCompletionHandler
    {
        [PreserveSig] int ActivateCompleted(IActivateAudioInterfaceAsyncOperation activateOperation);
    }

    [ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IActivateAudioInterfaceAsyncOperation
    {
        [PreserveSig] int GetActivateResult(out int activateResult, [MarshalAs(UnmanagedType.IUnknown)] out object? activatedInterface);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class WasapiEnumeratorCoClass { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWasapiEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(int flow, uint stateMask, out IWasapiDeviceCollection devices);
        [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IWasapiDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IWasapiDevice device);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWasapiDeviceCollection
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index, out IWasapiDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWasapiDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(uint access, out IWasapiPropStore properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IHostEndpointVolume
    {
        [PreserveSig] int RegisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int UnregisterControlChangeNotify(IntPtr notify);
        [PreserveSig] int GetChannelCount(out uint count);
        [PreserveSig] int SetMasterVolumeLevel(float levelDb, ref Guid ctx);
        [PreserveSig] int SetMasterVolumeLevelScalar(float level, ref Guid ctx);
        [PreserveSig] int GetMasterVolumeLevel(out float levelDb);
        [PreserveSig] int GetMasterVolumeLevelScalar(out float level);
        [PreserveSig] int SetChannelVolumeLevel(uint ch, float levelDb, ref Guid ctx);
        [PreserveSig] int SetChannelVolumeLevelScalar(uint ch, float level, ref Guid ctx);
        [PreserveSig] int GetChannelVolumeLevel(uint ch, out float levelDb);
        [PreserveSig] int GetChannelVolumeLevelScalar(uint ch, out float level);
        [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, ref Guid ctx);
        [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWasapiPropStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropKey key);
        [PreserveSig] int GetValue(ref PropKey key, out PropVariant value);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWasapiClient
    {
        [PreserveSig] int Initialize(int shareMode, uint streamFlags, long bufferDuration, long periodicity, IntPtr format, ref Guid audioSessionGuid);
        [PreserveSig] int GetBufferSize(out uint numBufferFrames);
        [PreserveSig] int GetStreamLatency(out long latency);
        [PreserveSig] int GetCurrentPadding(out uint numPaddingFrames);
        [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closestMatch);
        [PreserveSig] int GetMixFormat(out IntPtr deviceFormat);
        [PreserveSig] int GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        [PreserveSig] int Start();
        [PreserveSig] int Stop();
        [PreserveSig] int Reset();
        [PreserveSig] int SetEventHandle(IntPtr eventHandle);
        [PreserveSig] int GetService(ref Guid riid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWasapiCaptureClient
    {
        [PreserveSig] int GetBuffer(out IntPtr data, out uint numFramesToRead, out uint flags, out ulong devicePosition, out ulong qpcPosition);
        [PreserveSig] int ReleaseBuffer(uint numFramesRead);
        [PreserveSig] int GetNextPacketSize(out uint numFramesInNextPacket);
    }

    #endregion
}
