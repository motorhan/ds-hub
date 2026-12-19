using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DS4Hub.Core;

public struct ControllerAudioSnapshot
{
    public bool PlaybackFound;
    public bool PlaybackDisabled;
    public bool PlaybackIsDefault;
    public string PlaybackName;
    public string PlaybackId;
    public int PlaybackVolumePercent;
    public bool PlaybackMuted;

    public bool CaptureFound;
    public bool CaptureDisabled;
    public bool CaptureIsDefault;
    public string CaptureName;
    public string CaptureId;
    public int CaptureVolumePercent;
    public bool CaptureMuted;

    public bool VirtualCableFound;
    public bool VirtualCableDisabled;
    public bool VirtualCableIsDefault;
    public string VirtualCablePlaybackId;
    public string VirtualCablePlaybackName;
    public string VirtualCableCaptureId;
    public string VirtualCableCaptureName;
    public bool VirtualCableCaptureIsDefault;

    public bool HasPreviousPlayback;
    public bool HasPreviousCapture;

    public float MicLevel; // 0.0 .. 1.0
    public bool IsMicMonitorActive;
    public bool IsListenBackEnabled;
}

public sealed class ControllerAudioManager : IDisposable
{
    private const uint StateActive = 0x00000001;
    private const uint StateDisabled = 0x00000002;
    private const uint StgmRead = 0x00000000;
    private const uint StgmReadWrite = 0x00000002;
    private const uint ClsCtxAll = 0x17;

    private static readonly Guid IidEndpointVolume = new("5CDF2C82-841E-4546-9722-0CF74078229A");
    private static readonly PropKey KeyDeviceDesc = new(new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 2);
    private static readonly PropKey KeyFriendlyName = new(new Guid("A45C254E-DF1C-4EFD-8020-67D146A850E0"), 14);
    private static readonly PropKey KeyInterfaceName = new(new Guid("026E516E-B814-414B-83CD-856D6FEF4822"), 2);

    private readonly object _sync = new();
    private string? _savedPlaybackId;
    private string? _savedCaptureId;
    private ControllerAudioSnapshot _cached;

    // Live mic test / optional sidetone via WinMM
    private readonly object _micLock = new();
    private CancellationTokenSource? _micCts;
    private Task? _micTask;
    private volatile bool _listenBack;
    private volatile float _micPeak;
    private int _isPlayingTestTone;
    private Task? _micPrevTask;

    public bool IsListenBackEnabled
    {
        get => _listenBack;
        set => _listenBack = value;
    }

    public ControllerAudioSnapshot RefreshEndpoints()
    {
        var snap = new ControllerAudioSnapshot
        {
            PlaybackName = string.Empty,
            PlaybackId = string.Empty,
            CaptureName = string.Empty,
            CaptureId = string.Empty,
            VirtualCablePlaybackId = string.Empty,
            VirtualCablePlaybackName = string.Empty,
            VirtualCableCaptureId = string.Empty,
            VirtualCableCaptureName = string.Empty,
            MicLevel = _micPeak,
            IsMicMonitorActive = _micTask is { IsCompleted: false },
            IsListenBackEnabled = _listenBack
        };

        try
        {
            var enumerator = (IAudioDeviceEnumerator)new AudioDeviceEnumeratorCoClass();
            try
            {
                string? defRender = GetDefaultEndpointId(enumerator, AudioFlow.Render);
                string? defCapture = GetDefaultEndpointId(enumerator, AudioFlow.Capture);

                FindControllerEndpoint(enumerator, AudioFlow.Render, defRender,
                    out snap.PlaybackFound, out snap.PlaybackDisabled, out snap.PlaybackIsDefault,
                    out snap.PlaybackId, out snap.PlaybackName, out snap.PlaybackVolumePercent, out snap.PlaybackMuted);

                FindControllerEndpoint(enumerator, AudioFlow.Capture, defCapture,
                    out snap.CaptureFound, out snap.CaptureDisabled, out snap.CaptureIsDefault,
                    out snap.CaptureId, out snap.CaptureName, out snap.CaptureVolumePercent, out snap.CaptureMuted);

                FindVirtualCableEndpoints(enumerator, defRender, defCapture,
                    out snap.VirtualCableFound, out snap.VirtualCableDisabled, out snap.VirtualCableIsDefault,
                    out snap.VirtualCablePlaybackId, out snap.VirtualCablePlaybackName,
                    out snap.VirtualCableCaptureId, out snap.VirtualCableCaptureName, out snap.VirtualCableCaptureIsDefault);
            }
            finally
            {
                Marshal.ReleaseComObject(enumerator);
            }
        }
        catch { }

        lock (_sync)
        {
            snap.HasPreviousPlayback = !string.IsNullOrEmpty(_savedPlaybackId);
            snap.HasPreviousCapture = !string.IsNullOrEmpty(_savedCaptureId);
            _cached = snap;
        }
        return snap;
    }

    public ControllerAudioSnapshot GetCachedSnapshot()
    {
        lock (_sync)
        {
            var copy = _cached;
            copy.MicLevel = _micPeak;
            copy.IsMicMonitorActive = _micTask is { IsCompleted: false };
            copy.IsListenBackEnabled = _listenBack;
            return copy;
        }
    }

    public bool EnableControllerEndpoints()
    {
        var snap = RefreshEndpoints();
        bool changed = false;
        if (snap.PlaybackFound && snap.PlaybackDisabled && !string.IsNullOrEmpty(snap.PlaybackId))
            changed |= SetEndpointVisibility(snap.PlaybackId, true);
        if (snap.CaptureFound && snap.CaptureDisabled && !string.IsNullOrEmpty(snap.CaptureId))
            changed |= SetEndpointVisibility(snap.CaptureId, true);
        if (snap.VirtualCableFound && snap.VirtualCableDisabled && !string.IsNullOrEmpty(snap.VirtualCablePlaybackId))
            changed |= SetEndpointVisibility(snap.VirtualCablePlaybackId, true);
        if (!string.IsNullOrEmpty(snap.VirtualCableCaptureId))
            changed |= SetEndpointVisibility(snap.VirtualCableCaptureId, true);
        if (changed) RefreshEndpoints();
        return changed;
    }

    public bool SetControllerPlaybackAsDefault()
    {
        var snap = RefreshEndpoints();
        if (snap.PlaybackFound && !string.IsNullOrEmpty(snap.PlaybackId))
        {
            if (snap.PlaybackDisabled) SetEndpointVisibility(snap.PlaybackId, true);
            RememberCurrentDefault(AudioFlow.Render, snap.PlaybackId);
            bool ok = SetDefaultEndpointAllRoles(snap.PlaybackId);
            RefreshEndpoints();
            return ok;
        }
        return SetVirtualCablePlaybackAsDefault();
    }

    public bool SetVirtualCablePlaybackAsDefault()
    {
        var snap = RefreshEndpoints();
        if (!snap.VirtualCableFound || string.IsNullOrEmpty(snap.VirtualCablePlaybackId)) return false;
        if (snap.VirtualCableDisabled) SetEndpointVisibility(snap.VirtualCablePlaybackId, true);
        if (!string.IsNullOrEmpty(snap.VirtualCableCaptureId))
            SetEndpointVisibility(snap.VirtualCableCaptureId, true);

        RememberCurrentDefault(AudioFlow.Render, snap.VirtualCablePlaybackId);
        bool ok = SetDefaultEndpointAllRoles(snap.VirtualCablePlaybackId);
        RefreshEndpoints();
        return ok;
    }

    public bool SetControllerCaptureAsDefault(bool allowVirtualCableFallback = false)
    {
        var snap = RefreshEndpoints();
        if (snap.CaptureFound && !string.IsNullOrEmpty(snap.CaptureId))
        {
            if (snap.CaptureDisabled) SetEndpointVisibility(snap.CaptureId, true);
            RememberCurrentDefault(AudioFlow.Capture, snap.CaptureId);
            bool ok = SetDefaultEndpointAllRoles(snap.CaptureId);
            RefreshEndpoints();
            return ok;
        }
        return allowVirtualCableFallback && SetVirtualCableCaptureAsDefault();
    }

    public bool SetVirtualCableCaptureAsDefault()
    {
        var snap = RefreshEndpoints();
        if (string.IsNullOrEmpty(snap.VirtualCableCaptureId)) return false;
        if (!string.IsNullOrEmpty(snap.VirtualCablePlaybackId))
            SetEndpointVisibility(snap.VirtualCablePlaybackId, true);
        SetEndpointVisibility(snap.VirtualCableCaptureId, true);

        RememberCurrentDefault(AudioFlow.Capture, snap.VirtualCableCaptureId);
        bool ok = SetDefaultEndpointAllRoles(snap.VirtualCableCaptureId);
        RefreshEndpoints();
        return ok;
    }

    public bool SetBothControllerEndpointsAsDefault()
    {
        bool p = SetControllerPlaybackAsDefault();
        bool c = SetControllerCaptureAsDefault();
        return p || c;
    }

    public bool RestorePreviousDefaults()
    {
        string? prevPlay;
        string? prevCap;
        lock (_sync)
        {
            prevPlay = _savedPlaybackId;
            prevCap = _savedCaptureId;
        }

        bool restored = false;
        if (!string.IsNullOrEmpty(prevPlay) && SetDefaultEndpointAllRoles(prevPlay))
        {
            lock (_sync) _savedPlaybackId = null;
            restored = true;
        }
        if (!string.IsNullOrEmpty(prevCap) && SetDefaultEndpointAllRoles(prevCap))
        {
            lock (_sync) _savedCaptureId = null;
            restored = true;
        }
        if (restored) RefreshEndpoints();
        return restored;
    }

    public void SyncPlaybackVolume(int volumePercent, bool unmuteIfAudible = true)
    {
        string id;
        string vcId;
        lock (_sync)
        {
            id = _cached.PlaybackId;
            vcId = _cached.VirtualCablePlaybackId;
        }
        if (string.IsNullOrEmpty(id) && string.IsNullOrEmpty(vcId))
        {
            var snap = RefreshEndpoints();
            id = snap.PlaybackId;
            vcId = snap.VirtualCablePlaybackId;
        }

        float vol = Math.Clamp(volumePercent / 100f, 0f, 1f);
        bool? mute = unmuteIfAudible && volumePercent > 0 ? false : null;
        if (!string.IsNullOrEmpty(id))
            ApplyEndpointVolume(id, vol, setMute: mute);
        else if (!string.IsNullOrEmpty(vcId))
            ApplyEndpointVolume(vcId, vol, setMute: mute);
    }

    public void SyncCaptureVolumeAndMute(int volumePercent, bool muted)
    {
        string id;
        lock (_sync) id = _cached.CaptureId;
        if (string.IsNullOrEmpty(id))
        {
            id = RefreshEndpoints().CaptureId;
            if (string.IsNullOrEmpty(id)) return;
        }

        ApplyEndpointVolume(id, Math.Clamp(volumePercent / 100f, 0f, 1f), setMute: muted);
    }

    public void PlayAuxStereoTestAsync()
    {
        if (Interlocked.Exchange(ref _isPlayingTestTone, 1) != 0) return;

        Task.Run(() =>
        {
            try
            {
                var snap = RefreshEndpoints();
                uint devId = FindWaveOutDeviceId(snap.PlaybackName);
                PlayStereoChime(devId);
            }
            catch { }
            finally
            {
                Interlocked.Exchange(ref _isPlayingTestTone, 0);
            }
        });
    }

    public void StartMicMonitor()
    {
        Task? prevTask;
        lock (_micLock)
        {
            if (_micTask is { IsCompleted: false }) return;
            prevTask = _micPrevTask;
        }
        // Wait for any stopping previous monitor to release WinMM handles before opening again
        try { prevTask?.Wait(1000); } catch { }

        lock (_micLock)
        {
            if (_micTask is { IsCompleted: false }) return;
            var snap = RefreshEndpoints();
            if (!snap.CaptureFound || snap.CaptureDisabled) return;

            int waveInId = FindWaveInDeviceId(snap.CaptureName);
            if (waveInId < 0) return;

            _micCts = new CancellationTokenSource();
            var token = _micCts.Token;
            string playbackName = snap.PlaybackName;
            _micTask = Task.Run(() => RunMicMonitorLoop(waveInId, playbackName, token), token);
        }
    }

    public void StopMicMonitor()
    {
        CancellationTokenSource? cts;
        Task? task;
        lock (_micLock)
        {
            cts = _micCts;
            task = _micTask;
            _micCts = null;
            _micTask = null;
            if (task != null) _micPrevTask = task;
        }
        try { cts?.Cancel(); } catch { }
        try { task?.Wait(1200); } catch { }
        try { cts?.Dispose(); } catch { }
        _micPeak = 0f;
    }

    public static void OpenWindowsSoundSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:sound") { UseShellExecute = true })?.Dispose();
        }
        catch { }
    }

    public bool RenameVirtualCableDeviceDesc(string newDeviceDesc)
    {
        var snap = RefreshEndpoints();
        if (!snap.VirtualCableFound || string.IsNullOrEmpty(snap.VirtualCablePlaybackId))
            return false;

        try
        {
            var enumerator = (IAudioDeviceEnumerator)new AudioDeviceEnumeratorCoClass();
            try
            {
                if (enumerator.GetDevice(snap.VirtualCablePlaybackId, out var dev) != 0 || dev == null)
                    return false;
                try
                {
                    if (dev.OpenPropertyStore(StgmReadWrite, out var store) != 0 || store == null)
                        return false;
                    try
                    {
                        var key = KeyDeviceDesc;
                        IntPtr pStr = Marshal.StringToCoTaskMemUni(newDeviceDesc);
                        var pv = new PropVariant { vt = 31 /* VT_LPWSTR */, ptrVal = pStr };
                        try
                        {
                            int hr = store.SetValue(ref key, ref pv);
                            if (hr == 0)
                                hr = store.Commit();
                            return hr == 0;
                        }
                        finally
                        {
                            Marshal.FreeCoTaskMem(pStr);
                        }
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(store);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(dev);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(enumerator);
            }
        }
        catch
        {
            return false;
        }
    }

    public static void OpenVbCableDownloadPage()
    {
        try
        {
            Process.Start(new ProcessStartInfo("https://vb-audio.com/Cable/") { UseShellExecute = true })?.Dispose();
        }
        catch { }
    }

    public void Dispose()
    {
        StopMicMonitor();
    }

    #region Core Audio Helpers

    private void RememberCurrentDefault(AudioFlow flow, string controllerId)
    {
        try
        {
            var enumerator = (IAudioDeviceEnumerator)new AudioDeviceEnumeratorCoClass();
            try
            {
                string? curId = GetDefaultEndpointId(enumerator, flow);
                if (!string.IsNullOrEmpty(curId) && !curId.Equals(controllerId, StringComparison.OrdinalIgnoreCase))
                {
                    lock (_sync)
                    {
                        // Never overwrite the saved PC endpoint with one of our own controller/virtual-cable endpoints
                        bool isOwnRender = curId.Equals(_cached.PlaybackId, StringComparison.OrdinalIgnoreCase) ||
                                           curId.Equals(_cached.VirtualCablePlaybackId, StringComparison.OrdinalIgnoreCase);
                        bool isOwnCapture = curId.Equals(_cached.CaptureId, StringComparison.OrdinalIgnoreCase) ||
                                            curId.Equals(_cached.VirtualCableCaptureId, StringComparison.OrdinalIgnoreCase);

                        if (flow == AudioFlow.Render && !isOwnRender) _savedPlaybackId = curId;
                        else if (flow == AudioFlow.Capture && !isOwnCapture) _savedCaptureId = curId;
                    }
                }
            }
            finally
            {
                Marshal.ReleaseComObject(enumerator);
            }
        }
        catch { }
    }

    private static string? GetDefaultEndpointId(IAudioDeviceEnumerator enumerator, AudioFlow flow)
    {
        if (enumerator.GetDefaultAudioEndpoint(flow, AudioRole.Console, out var dev) != 0 || dev == null)
            return null;
        try
        {
            return dev.GetId(out string id) == 0 ? id : null;
        }
        finally
        {
            Marshal.ReleaseComObject(dev);
        }
    }

    private static void FindControllerEndpoint(
        IAudioDeviceEnumerator enumerator,
        AudioFlow flow,
        string? defaultId,
        out bool found,
        out bool disabled,
        out bool isDefault,
        out string matchedId,
        out string matchedName,
        out int volumePct,
        out bool muted)
    {
        found = false;
        disabled = false;
        isDefault = false;
        matchedId = string.Empty;
        matchedName = string.Empty;
        volumePct = 0;
        muted = false;

        if (enumerator.EnumAudioEndpoints(flow, StateActive | StateDisabled, out var collection) != 0 || collection == null)
            return;

        try
        {
            collection.GetCount(out uint count);
            for (uint i = 0; i < count; i++)
            {
                if (collection.Item(i, out var dev) != 0 || dev == null) continue;
                try
                {
                    dev.GetId(out string id);
                    dev.GetState(out uint state);
                    GetDeviceDisplayNames(dev, out string friendly, out string ifaceName);

                    if (!IsSonyControllerAudio(friendly, ifaceName)) continue;

                    bool devDisabled = (state & StateDisabled) != 0;
                    // Prefer an active endpoint over a disabled duplicate if multiple exist
                    if (found && !disabled && devDisabled) continue;

                    found = true;
                    disabled = devDisabled;
                    matchedId = id ?? string.Empty;
                    matchedName = !string.IsNullOrWhiteSpace(friendly) ? friendly : ifaceName;
                    isDefault = !devDisabled && !string.IsNullOrEmpty(defaultId) &&
                                matchedId.Equals(defaultId, StringComparison.OrdinalIgnoreCase);

                    if (!devDisabled)
                    {
                        ReadEndpointVolume(dev, out volumePct, out muted);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(dev);
                }
            }
        }
        finally
        {
            Marshal.ReleaseComObject(collection);
        }
    }

    private static void FindVirtualCableEndpoints(
        IAudioDeviceEnumerator enumerator,
        string? defaultRenderId,
        string? defaultCaptureId,
        out bool found,
        out bool disabled,
        out bool isDefault,
        out string playbackId,
        out string playbackName,
        out string captureId,
        out string captureName,
        out bool captureIsDefault)
    {
        found = false;
        disabled = false;
        isDefault = false;
        playbackId = string.Empty;
        playbackName = string.Empty;
        captureId = string.Empty;
        captureName = string.Empty;
        captureIsDefault = false;

        if (enumerator.EnumAudioEndpoints(AudioFlow.Render, StateActive | StateDisabled, out var rCol) == 0 && rCol != null)
        {
            try
            {
                rCol.GetCount(out uint count);
                for (uint i = 0; i < count; i++)
                {
                    if (rCol.Item(i, out var dev) != 0 || dev == null) continue;
                    try
                    {
                        dev.GetId(out string id);
                        dev.GetState(out uint state);
                        GetDeviceDisplayNames(dev, out string friendly, out string ifaceName);
                        if (!IsVirtualAudioCable(friendly, ifaceName)) continue;

                        bool devDisabled = (state & StateDisabled) != 0;
                        if (found && !disabled && devDisabled) continue;

                        found = true;
                        disabled = devDisabled;
                        playbackId = id ?? string.Empty;
                        playbackName = !string.IsNullOrWhiteSpace(friendly) ? friendly : ifaceName;
                        isDefault = !devDisabled && !string.IsNullOrEmpty(defaultRenderId) &&
                                    playbackId.Equals(defaultRenderId, StringComparison.OrdinalIgnoreCase);
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(dev);
                    }
                }
            }
            finally
            {
                Marshal.ReleaseComObject(rCol);
            }
        }

        if (enumerator.EnumAudioEndpoints(AudioFlow.Capture, StateActive | StateDisabled, out var cCol) == 0 && cCol != null)
        {
            try
            {
                cCol.GetCount(out uint count);
                for (uint i = 0; i < count; i++)
                {
                    if (cCol.Item(i, out var dev) != 0 || dev == null) continue;
                    try
                    {
                        dev.GetId(out string id);
                        dev.GetState(out uint state);
                        GetDeviceDisplayNames(dev, out string friendly, out string ifaceName);
                        if (!IsVirtualAudioCable(friendly, ifaceName)) continue;

                        bool devDisabled = (state & StateDisabled) != 0;
                        if (!string.IsNullOrEmpty(captureId) && devDisabled) continue;
                        captureId = id ?? string.Empty;
                        captureName = !string.IsNullOrWhiteSpace(friendly) ? friendly : ifaceName;
                        captureIsDefault = !devDisabled && !string.IsNullOrEmpty(defaultCaptureId) &&
                                           captureId.Equals(defaultCaptureId, StringComparison.OrdinalIgnoreCase);
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(dev);
                    }
                }
            }
            finally
            {
                Marshal.ReleaseComObject(cCol);
            }
        }
    }

    public static bool IsVirtualAudioCable(string friendlyName, string interfaceName)
    {
        string combined = $"{friendlyName} {interfaceName}";
        if (string.IsNullOrWhiteSpace(combined)) return false;

        return combined.Contains("VB-Audio Virtual Cable", StringComparison.OrdinalIgnoreCase)
            || combined.Contains("VB-Audio Cable", StringComparison.OrdinalIgnoreCase)
            || combined.Contains("CABLE Input", StringComparison.OrdinalIgnoreCase)
            || combined.Contains("CABLE Output", StringComparison.OrdinalIgnoreCase)
            || combined.Contains("DS4 Bluetooth AUX", StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsSonyControllerAudio(string friendlyName, string interfaceName)
    {
        string combined = $"{friendlyName} {interfaceName}";
        if (string.IsNullOrWhiteSpace(combined)) return false;
        if (IsVirtualAudioCable(friendlyName, interfaceName)) return false;

        return combined.Contains("DualSense", StringComparison.OrdinalIgnoreCase)
            || combined.Contains("DualShock", StringComparison.OrdinalIgnoreCase)
            || combined.Contains("DUALSHOCK(R)4", StringComparison.OrdinalIgnoreCase)
            || combined.Contains("Wireless Controller", StringComparison.OrdinalIgnoreCase)
            || combined.Contains("PLAYSTATION(R)4", StringComparison.OrdinalIgnoreCase)
            || combined.Contains("PS5 Controller", StringComparison.OrdinalIgnoreCase)
            || combined.Contains("CUH-ZCT2", StringComparison.OrdinalIgnoreCase);
    }

    private static void GetDeviceDisplayNames(IAudioDevice dev, out string friendly, out string ifaceName)
    {
        friendly = string.Empty;
        ifaceName = string.Empty;
        if (dev.OpenPropertyStore(StgmRead, out var store) != 0 || store == null) return;
        try
        {
            friendly = ReadStringProp(store, KeyFriendlyName);
            ifaceName = ReadStringProp(store, KeyInterfaceName);
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    private static string ReadStringProp(IWinPropStore store, PropKey key)
    {
        var k = key;
        if (store.GetValue(ref k, out var pv) != 0) return string.Empty;
        try
        {
            return pv.vt == 31 && pv.ptrVal != IntPtr.Zero
                ? Marshal.PtrToStringUni(pv.ptrVal) ?? string.Empty
                : string.Empty;
        }
        finally
        {
            PropVariantClear(ref pv);
        }
    }

    private static void ReadEndpointVolume(IAudioDevice dev, out int volPct, out bool muted)
    {
        volPct = 0;
        muted = false;
        Guid iid = IidEndpointVolume;
        if (dev.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out object volObj) != 0 || volObj == null)
            return;
        try
        {
            var epVol = (IEndpointVolumeControl)volObj;
            if (epVol.GetMasterVolumeLevelScalar(out float scalar) == 0)
                volPct = (int)Math.Clamp(Math.Round(scalar * 100f), 0, 100);
            epVol.GetMute(out muted);
        }
        finally
        {
            Marshal.ReleaseComObject(volObj);
        }
    }

    private static void ApplyEndpointVolume(string endpointId, float scalar, bool? setMute)
    {
        try
        {
            var enumerator = (IAudioDeviceEnumerator)new AudioDeviceEnumeratorCoClass();
            try
            {
                if (enumerator.GetDevice(endpointId, out var dev) != 0 || dev == null) return;
                try
                {
                    Guid iid = IidEndpointVolume;
                    if (dev.Activate(ref iid, ClsCtxAll, IntPtr.Zero, out object volObj) != 0 || volObj == null)
                        return;
                    try
                    {
                        var epVol = (IEndpointVolumeControl)volObj;
                        Guid ctx = Guid.Empty;
                        epVol.SetMasterVolumeLevelScalar(scalar, ref ctx);
                        if (setMute.HasValue)
                            epVol.SetMute(setMute.Value, ref ctx);
                    }
                    finally
                    {
                        Marshal.ReleaseComObject(volObj);
                    }
                }
                finally
                {
                    Marshal.ReleaseComObject(dev);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(enumerator);
            }
        }
        catch { }
    }

    private static bool SetDefaultEndpointAllRoles(string endpointId)
    {
        try
        {
            var policy = (IAudioPolicySwitch)new AudioPolicyClientCoClass();
            try
            {
                int hr0 = policy.SetDefaultEndpoint(endpointId, AudioRole.Console);
                int hr1 = policy.SetDefaultEndpoint(endpointId, AudioRole.Multimedia);
                int hr2 = policy.SetDefaultEndpoint(endpointId, AudioRole.Communications);
                return hr0 == 0 || hr1 == 0 || hr2 == 0;
            }
            finally
            {
                Marshal.ReleaseComObject(policy);
            }
        }
        catch
        {
            return false;
        }
    }

    private static bool SetEndpointVisibility(string endpointId, bool visible)
    {
        try
        {
            var policy = (IAudioPolicySwitch)new AudioPolicyClientCoClass();
            try
            {
                return policy.SetEndpointVisibility(endpointId, visible ? 1 : 0) == 0;
            }
            finally
            {
                Marshal.ReleaseComObject(policy);
            }
        }
        catch
        {
            return false;
        }
    }

    #endregion

    #region WinMM Stereo Test & Live Mic Monitor

    private static uint FindWaveOutDeviceId(string targetFriendlyName)
    {
        uint count = waveOutGetNumDevs();
        uint prefixLen = (uint)Math.Min(targetFriendlyName.Length, 24);
        string prefix = prefixLen > 0 ? targetFriendlyName[..(int)prefixLen] : string.Empty;

        for (uint i = 0; i < count; i++)
        {
            if (waveOutGetDevCaps(i, out var caps, (uint)Marshal.SizeOf<WAVEOUTCAPSW>()) == 0)
            {
                string name = caps.szPname ?? string.Empty;
                if ((!string.IsNullOrEmpty(prefix) && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    || name.Contains("Wireless Control", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("DualSense", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("DualShock", StringComparison.OrdinalIgnoreCase))
                {
                    return i;
                }
            }
        }
        return 0xFFFFFFFFu; // WAVE_MAPPER
    }

    private static int FindWaveInDeviceId(string targetFriendlyName)
    {
        uint count = waveInGetNumDevs();
        int prefixLen = Math.Min(targetFriendlyName.Length, 24);
        string prefix = prefixLen > 0 ? targetFriendlyName[..prefixLen] : string.Empty;

        for (uint i = 0; i < count; i++)
        {
            if (waveInGetDevCaps(i, out var caps, (uint)Marshal.SizeOf<WAVEINCAPSW>()) == 0)
            {
                string name = caps.szPname ?? string.Empty;
                if ((!string.IsNullOrEmpty(prefix) && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    || name.Contains("Wireless Control", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("DualSense", StringComparison.OrdinalIgnoreCase)
                    || name.Contains("DualShock", StringComparison.OrdinalIgnoreCase))
                {
                    return (int)i;
                }
            }
        }
        return -1;
    }

    private static void PlayStereoChime(uint waveOutDevId)
    {
        const int sampleRate = 48000;
        const int totalMs = 900;
        int frames = sampleRate * totalMs / 1000;
        short[] pcm = new short[frames * 2];

        for (int i = 0; i < frames; i++)
        {
            double t = (double)i / sampleRate;
            double left = 0.0;
            double right = 0.0;

            if (t < 0.28)
            {
                // Left ear chime (523.25 Hz C5)
                double env = Math.Sin(Math.PI * t / 0.28);
                left = Math.Sin(2.0 * Math.PI * 523.25 * t) * env * 0.35;
            }
            else if (t >= 0.32 && t < 0.60)
            {
                // Right ear chime (659.25 Hz E5)
                double local = t - 0.32;
                double env = Math.Sin(Math.PI * local / 0.28);
                right = Math.Sin(2.0 * Math.PI * 659.25 * local) * env * 0.35;
            }
            else if (t >= 0.64)
            {
                // Center chord (783.99 Hz G5)
                double local = t - 0.64;
                double env = Math.Sin(Math.PI * local / 0.26);
                double s = Math.Sin(2.0 * Math.PI * 783.99 * local) * env * 0.30;
                left = s;
                right = s;
            }

            pcm[i * 2] = (short)Math.Clamp(left * 32767.0, -32768, 32767);
            pcm[i * 2 + 1] = (short)Math.Clamp(right * 32767.0, -32768, 32767);
        }

        var fmt = CreatePcmFormat(sampleRate, channels: 2, bitsPerSample: 16);
        if (waveOutOpen(out IntPtr hOut, waveOutDevId, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0)
            return;

        // WinMM keeps the LPWAVEHDR pointer and writes WHDR_DONE asynchronously, so the header must live
        // in unmanaged memory (not on the stack) and the PCM buffer must stay pinned until the device has
        // been reset and the header unprepared.
        const uint WHDR_DONE = 0x00000001;
        int hdrSize = Marshal.SizeOf<WAVEHDR>();
        GCHandle pin = GCHandle.Alloc(pcm, GCHandleType.Pinned);
        IntPtr hdrPtr = Marshal.AllocHGlobal(hdrSize);
        bool prepared = false;
        try
        {
            var hdr = new WAVEHDR
            {
                lpData = pin.AddrOfPinnedObject(),
                dwBufferLength = (uint)(pcm.Length * sizeof(short))
            };
            Marshal.StructureToPtr(hdr, hdrPtr, false);

            if (waveOutPrepareHeaderPtr(hOut, hdrPtr, (uint)hdrSize) == 0)
            {
                prepared = true;
                if (waveOutWritePtr(hOut, hdrPtr, (uint)hdrSize) == 0)
                {
                    var deadline = Environment.TickCount64 + totalMs + 1500;
                    while (Environment.TickCount64 < deadline)
                    {
                        var cur = Marshal.PtrToStructure<WAVEHDR>(hdrPtr);
                        if ((cur.dwFlags & WHDR_DONE) != 0) break;
                        Thread.Sleep(20);
                    }
                }
            }
        }
        finally
        {
            // Stop playback first so WinMM releases the buffer, then unprepare, close and only then free memory.
            try { waveOutReset(hOut); } catch { }
            if (prepared)
            {
                try { waveOutUnprepareHeaderPtr(hOut, hdrPtr, (uint)hdrSize); } catch { }
            }
            try { waveOutClose(hOut); } catch { }
            Marshal.FreeHGlobal(hdrPtr);
            pin.Free();
        }
    }

    private void RunMicMonitorLoop(int waveInDevId, string playbackName, CancellationToken ct)
    {
        const int sampleRate = 16000;
        const int chunkSamples = 400; // 25 ms chunks for snappy VU meter & low-latency sidetone
        const int bufCount = 4;
        const uint WHDR_DONE = 0x00000001;

        var fmt = CreatePcmFormat(sampleRate, channels: 1, bitsPerSample: 16);
        if (waveInOpen(out IntPtr hIn, (uint)waveInDevId, ref fmt, IntPtr.Zero, IntPtr.Zero, 0) != 0)
            return;

        IntPtr hOut = IntPtr.Zero;
        uint outDevId = FindWaveOutDeviceId(playbackName);

        byte[][] inBuffers = new byte[bufCount][];
        GCHandle[] inPins = new GCHandle[bufCount];
        IntPtr[] inHdrPtrs = new IntPtr[bufCount];
        int hdrSize = Marshal.SizeOf<WAVEHDR>();

        // Dedicated playback buffers for optional sidetone listen-back
        byte[][] outBuffers = new byte[bufCount][];
        GCHandle[] outPins = new GCHandle[bufCount];
        IntPtr[] outHdrPtrs = new IntPtr[bufCount];
        int outSlot = 0;

        try
        {
            for (int i = 0; i < bufCount; i++)
            {
                inBuffers[i] = new byte[chunkSamples * 2];
                inPins[i] = GCHandle.Alloc(inBuffers[i], GCHandleType.Pinned);
                inHdrPtrs[i] = Marshal.AllocHGlobal(hdrSize);
                var hdr = new WAVEHDR
                {
                    lpData = inPins[i].AddrOfPinnedObject(),
                    dwBufferLength = (uint)inBuffers[i].Length
                };
                Marshal.StructureToPtr(hdr, inHdrPtrs[i], false);
                if (waveInPrepareHeader(hIn, inHdrPtrs[i], (uint)hdrSize) != 0 ||
                    waveInAddBuffer(hIn, inHdrPtrs[i], (uint)hdrSize) != 0)
                    return;

                outBuffers[i] = new byte[chunkSamples * 2];
                outPins[i] = GCHandle.Alloc(outBuffers[i], GCHandleType.Pinned);
                outHdrPtrs[i] = Marshal.AllocHGlobal(hdrSize);
                var ohdr = new WAVEHDR
                {
                    lpData = outPins[i].AddrOfPinnedObject(),
                    dwBufferLength = (uint)outBuffers[i].Length
                };
                Marshal.StructureToPtr(ohdr, outHdrPtrs[i], false);
            }

            if (waveInStart(hIn) != 0)
                return;

            const uint WHDR_INQUEUE = 0x00000010;
            while (!ct.IsCancellationRequested)
            {
                bool anyReady = false;
                for (int i = 0; i < bufCount; i++)
                {
                    var hdr = Marshal.PtrToStructure<WAVEHDR>(inHdrPtrs[i]);
                    if ((hdr.dwFlags & WHDR_DONE) == 0) continue;
                    anyReady = true;

                    int bytesRecorded = (int)hdr.dwBytesRecorded;
                    if (bytesRecorded >= 2)
                    {
                        float peak = ComputePeakNormalized(inBuffers[i], bytesRecorded);
                        _micPeak = peak > _micPeak ? peak : _micPeak * 0.72f + peak * 0.28f;

                        if (_listenBack)
                        {
                            if (hOut == IntPtr.Zero)
                            {
                                var outFmt = CreatePcmFormat(sampleRate, channels: 1, bitsPerSample: 16);
                                if (waveOutOpen(out hOut, outDevId, ref outFmt, IntPtr.Zero, IntPtr.Zero, 0) == 0)
                                {
                                    for (int j = 0; j < bufCount; j++)
                                        waveOutPrepareHeaderPtr(hOut, outHdrPtrs[j], (uint)hdrSize);
                                }
                            }
                            if (hOut != IntPtr.Zero)
                            {
                                int slot = outSlot++ % bufCount;
                                var ohdr = Marshal.PtrToStructure<WAVEHDR>(outHdrPtrs[slot]);
                                // Never overwrite an output buffer that WinMM is still playing
                                if ((ohdr.dwFlags & WHDR_INQUEUE) == 0)
                                {
                                    Buffer.BlockCopy(inBuffers[i], 0, outBuffers[slot], 0, bytesRecorded);
                                    ohdr.dwBufferLength = (uint)bytesRecorded;
                                    Marshal.StructureToPtr(ohdr, outHdrPtrs[slot], false);
                                    waveOutWritePtr(hOut, outHdrPtrs[slot], (uint)hdrSize);
                                }
                            }
                        }
                        else if (hOut != IntPtr.Zero)
                        {
                            CloseLoopbackOut(ref hOut, outHdrPtrs, hdrSize);
                        }
                    }

                    // Exit cleanly if the USB controller was unplugged while monitoring
                    if (waveInAddBuffer(hIn, inHdrPtrs[i], (uint)hdrSize) != 0)
                        return;
                }

                if (!anyReady) Thread.Sleep(10);
            }
        }
        catch { }
        finally
        {
            _micPeak = 0f;
            if (hOut != IntPtr.Zero)
                CloseLoopbackOut(ref hOut, outHdrPtrs, hdrSize);

            try { waveInStop(hIn); } catch { }
            try { waveInReset(hIn); } catch { }
            for (int i = 0; i < bufCount; i++)
            {
                if (inHdrPtrs[i] != IntPtr.Zero)
                {
                    try { waveInUnprepareHeader(hIn, inHdrPtrs[i], (uint)hdrSize); } catch { }
                    Marshal.FreeHGlobal(inHdrPtrs[i]);
                }
                if (inPins[i].IsAllocated) inPins[i].Free();
                if (outHdrPtrs[i] != IntPtr.Zero) Marshal.FreeHGlobal(outHdrPtrs[i]);
                if (outPins[i].IsAllocated) outPins[i].Free();
            }
            try { waveInClose(hIn); } catch { }
        }
    }

    private static void CloseLoopbackOut(ref IntPtr hOut, IntPtr[] outHdrPtrs, int hdrSize)
    {
        try { waveOutReset(hOut); } catch { }
        for (int j = 0; j < outHdrPtrs.Length; j++)
        {
            if (outHdrPtrs[j] != IntPtr.Zero)
            {
                try { waveOutUnprepareHeaderPtr(hOut, outHdrPtrs[j], (uint)hdrSize); } catch { }
            }
        }
        try { waveOutClose(hOut); } catch { }
        hOut = IntPtr.Zero;
    }

    private static float ComputePeakNormalized(byte[] pcm16, int byteCount)
    {
        int maxSample = 0;
        for (int i = 0; i + 1 < byteCount; i += 2)
        {
            short sample = (short)(pcm16[i] | (pcm16[i + 1] << 8));
            int abs = sample == short.MinValue ? 32767 : Math.Abs(sample);
            if (abs > maxSample) maxSample = abs;
        }
        return Math.Clamp(maxSample / 32767f, 0f, 1f);
    }

    private static WAVEFORMATEX CreatePcmFormat(int sampleRate, short channels, short bitsPerSample)
    {
        short blockAlign = (short)(channels * (bitsPerSample / 8));
        return new WAVEFORMATEX
        {
            wFormatTag = 1, // WAVE_FORMAT_PCM
            nChannels = (ushort)channels,
            nSamplesPerSec = (uint)sampleRate,
            nAvgBytesPerSec = (uint)(sampleRate * blockAlign),
            nBlockAlign = (ushort)blockAlign,
            wBitsPerSample = (ushort)bitsPerSample,
            cbSize = 0
        };
    }

    #endregion

    #region Native COM & WinMM Interop

    private enum AudioFlow { Render = 0, Capture = 1, All = 2 }
    private enum AudioRole { Console = 0, Multimedia = 1, Communications = 2 }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropKey
    {
        public Guid FmtId;
        public uint Pid;
        public PropKey(Guid fmtId, uint pid) { FmtId = fmtId; Pid = pid; }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant
    {
        public ushort vt;
        public ushort r1;
        public ushort r2;
        public ushort r3;
        public IntPtr ptrVal;
        public IntPtr ptrVal2;
    }

    [DllImport("ole32.dll")]
    private static extern int PropVariantClear(ref PropVariant pvar);

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class AudioDeviceEnumeratorCoClass { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioDeviceEnumerator
    {
        [PreserveSig] int EnumAudioEndpoints(AudioFlow flow, uint stateMask, out IAudioDeviceList devices);
        [PreserveSig] int GetDefaultAudioEndpoint(AudioFlow flow, AudioRole role, out IAudioDevice endpoint);
        [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IAudioDevice device);
        [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
        [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioDeviceList
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int Item(uint index, out IAudioDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioDevice
    {
        [PreserveSig] int Activate(ref Guid iid, uint clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        [PreserveSig] int OpenPropertyStore(uint access, out IWinPropStore properties);
        [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
        [PreserveSig] int GetState(out uint state);
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IWinPropStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropKey key);
        [PreserveSig] int GetValue(ref PropKey key, out PropVariant value);
        [PreserveSig] int SetValue(ref PropKey key, ref PropVariant value);
        [PreserveSig] int Commit();
    }

    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IEndpointVolumeControl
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

    [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
    private class AudioPolicyClientCoClass { }

    [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioPolicySwitch
    {
        [PreserveSig] int Unused0([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr p);
        [PreserveSig] int Unused1([MarshalAs(UnmanagedType.LPWStr)] string id, int f, IntPtr p);
        [PreserveSig] int Unused2([MarshalAs(UnmanagedType.LPWStr)] string id);
        [PreserveSig] int Unused3([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr p1, IntPtr p2);
        [PreserveSig] int Unused4([MarshalAs(UnmanagedType.LPWStr)] string id, int f, IntPtr p1, IntPtr p2);
        [PreserveSig] int Unused5([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr p);
        [PreserveSig] int Unused6([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr p);
        [PreserveSig] int Unused7([MarshalAs(UnmanagedType.LPWStr)] string id, IntPtr p);
        [PreserveSig] int Unused8([MarshalAs(UnmanagedType.LPWStr)] string id, int b, IntPtr k, IntPtr v);
        [PreserveSig] int Unused9([MarshalAs(UnmanagedType.LPWStr)] string id, int b, IntPtr k, IntPtr v);
        [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string id, AudioRole role);
        [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string id, int visible);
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

    [StructLayout(LayoutKind.Sequential)]
    private struct WAVEHDR
    {
        public IntPtr lpData;
        public uint dwBufferLength;
        public uint dwBytesRecorded;
        public IntPtr dwUser;
        public uint dwFlags;
        public uint dwLoops;
        public IntPtr lpNext;
        public IntPtr reserved;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WAVEOUTCAPSW
    {
        public ushort wMid;
        public ushort wPid;
        public uint vDriverVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szPname;
        public uint dwFormats;
        public ushort wChannels;
        public ushort wReserved1;
        public uint dwSupport;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct WAVEINCAPSW
    {
        public ushort wMid;
        public ushort wPid;
        public uint vDriverVersion;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szPname;
        public uint dwFormats;
        public ushort wChannels;
        public ushort wReserved1;
    }

    [DllImport("winmm.dll")] private static extern uint waveOutGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern uint waveOutGetDevCaps(uint uDeviceID, out WAVEOUTCAPSW pwoc, uint cbwoc);
    [DllImport("winmm.dll")] private static extern uint waveOutOpen(out IntPtr phwo, uint uDeviceID, ref WAVEFORMATEX pwfx, IntPtr dwCallback, IntPtr dwInstance, uint fdwOpen);
    [DllImport("winmm.dll")] private static extern uint waveOutPrepareHeader(IntPtr hwo, ref WAVEHDR pwh, uint cbwh);
    [DllImport("winmm.dll")] private static extern uint waveOutWrite(IntPtr hwo, ref WAVEHDR pwh, uint cbwh);
    [DllImport("winmm.dll")] private static extern uint waveOutUnprepareHeader(IntPtr hwo, ref WAVEHDR pwh, uint cbwh);
    [DllImport("winmm.dll", EntryPoint = "waveOutPrepareHeader")] private static extern uint waveOutPrepareHeaderPtr(IntPtr hwo, IntPtr pwh, uint cbwh);
    [DllImport("winmm.dll", EntryPoint = "waveOutWrite")] private static extern uint waveOutWritePtr(IntPtr hwo, IntPtr pwh, uint cbwh);
    [DllImport("winmm.dll", EntryPoint = "waveOutUnprepareHeader")] private static extern uint waveOutUnprepareHeaderPtr(IntPtr hwo, IntPtr pwh, uint cbwh);
    [DllImport("winmm.dll")] private static extern uint waveOutReset(IntPtr hwo);
    [DllImport("winmm.dll")] private static extern uint waveOutClose(IntPtr hwo);

    [DllImport("winmm.dll")] private static extern uint waveInGetNumDevs();
    [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern uint waveInGetDevCaps(uint uDeviceID, out WAVEINCAPSW pwic, uint cbwic);
    [DllImport("winmm.dll")] private static extern uint waveInOpen(out IntPtr phwi, uint uDeviceID, ref WAVEFORMATEX pwfx, IntPtr dwCallback, IntPtr dwInstance, uint fdwOpen);
    [DllImport("winmm.dll")] private static extern uint waveInPrepareHeader(IntPtr hwi, IntPtr pwh, uint cbwh);
    [DllImport("winmm.dll")] private static extern uint waveInUnprepareHeader(IntPtr hwi, IntPtr pwh, uint cbwh);
    [DllImport("winmm.dll")] private static extern uint waveInAddBuffer(IntPtr hwi, IntPtr pwh, uint cbwh);
    [DllImport("winmm.dll")] private static extern uint waveInStart(IntPtr hwi);
    [DllImport("winmm.dll")] private static extern uint waveInStop(IntPtr hwi);
    [DllImport("winmm.dll")] private static extern uint waveInReset(IntPtr hwi);
    [DllImport("winmm.dll")] private static extern uint waveInClose(IntPtr hwi);

    #endregion
}
