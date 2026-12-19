using System.Diagnostics;
using DS4Hub.Models;
using Nefarius.ViGEm.Client;

namespace DS4Hub.Core;

public sealed class ControllerSlot : IDisposable
{
    private readonly Ds4HidTransport _hid = new();
    private readonly VigemOutputManager _vigem;
    private readonly TouchpadMouseController _touchpad = new();
    private readonly ControllerAudioManager _audio;
    private readonly Ds4BluetoothAudioStreamer _btAudio;
    private readonly AppSettings _globalSettings;

    private readonly object _stateLock = new();
    private readonly object _lifecycleLock = new();
    private readonly object _cleanupLock = new();
    private ControllerState _currentState;
    private CancellationTokenSource? _slotCts;
    private Task? _workerTask;

    private volatile bool _isAttached;
    private volatile bool _outputDirty = true;
    private volatile bool _btAudioAllowed;
    private volatile byte _gameSmallRumble;
    private volatile byte _gameLargeRumble;
    private volatile byte _testSmallRumble;
    private volatile byte _testLargeRumble;
    private long _testRumbleEndTicks;

    public int SlotIndex { get; }
    public ControllerSlotConfig Config => _globalSettings.GetSlot(SlotIndex);
    public bool IsAttached => _isAttached;
    public bool IsConnected => _hid.IsConnected;
    public string DevicePath => _hid.DevicePath;
    public string Serial => _hid.Serial;
    public bool IsBluetoothDs4 => _hid.IsConnected && !_hid.IsDualSense && _hid.ConnectionType == Ds4ConnectionType.Bluetooth;
    public bool SupportsNativeUsbAudio => _hid.IsConnected && _hid.ConnectionType == Ds4ConnectionType.Usb && (_hid.IsDualSense || _hid.ProductId != 0x05C4);
    public bool IsAudioFeatureAllowed => SupportsNativeUsbAudio || (_audio.GetCachedSnapshot().VirtualCableFound && (!IsConnected || IsBluetoothDs4));
    public Ds4BluetoothAudioStreamer BluetoothAudio => _btAudio;

    public event Action<int, bool>? MicMuteToggledByController;
    public event Action<int>? ConnectionChanged;

    public ControllerSlot(int slotIndex, AppSettings globalSettings, ViGEmClient? sharedVigemClient, ControllerAudioManager sharedAudio)
    {
        SlotIndex = slotIndex;
        _globalSettings = globalSettings;
        _audio = sharedAudio;
        _vigem = new VigemOutputManager(sharedVigemClient);
        _btAudio = new Ds4BluetoothAudioStreamer(_hid);
        _vigem.RumbleFeedbackReceived += OnGameRumble;
    }

    public ControllerState GetStateSnapshot()
    {
        lock (_stateLock)
        {
            return _currentState;
        }
    }

    public bool TryAttachAndStart(string devicePath, CancellationToken parentToken, IReadOnlySet<string>? claimedSerials = null)
    {
        // Same lock order as CleanupConnection (_cleanupLock -> _lifecycleLock) so a new attach
        // can never overlap an in-progress teardown on the same slot.
        lock (_cleanupLock)
        lock (_lifecycleLock)
        {
            if (_isAttached) return false;
            if (!_hid.TryConnectPath(devicePath)) return false;

            // Reject duplicate physical controller (same MAC/Serial already attached to another slot)
            if (claimedSerials != null &&
                !string.IsNullOrWhiteSpace(_hid.Serial) &&
                _hid.Serial is not ("DS4" or "DS5") &&
                claimedSerials.Contains(_hid.Serial))
            {
                _hid.Disconnect();
                return false;
            }

            _isAttached = true;
            _touchpad.Reset();
            _vigem.PlugIn(Config.OutputMode);
            _outputDirty = true;
            _gameSmallRumble = 0;
            _gameLargeRumble = 0;
            Interlocked.Exchange(ref _testRumbleEndTicks, 0);

            var (r, g, b) = ComputeEffectiveLightbarColor(100, false);
            var ds5Init = BuildDualSenseOptions(init: true);
            var audioInit = BuildAudioOptions(headphonesConnected: false);
            _hid.SendOutputReport(r, g, b, 0, 0, in ds5Init, in audioInit);

            lock (_stateLock)
            {
                _currentState = new ControllerState
                {
                    IsConnected = true,
                    Model = _hid.Model,
                    ProductId = _hid.ProductId,
                    ConnectionType = _hid.ConnectionType,
                    Serial = _hid.Serial,
                    ProductName = _hid.ProductName,
                    DPad = 8
                };
            }

            _slotCts = CancellationTokenSource.CreateLinkedTokenSource(parentToken);
            var ct = _slotCts.Token;
            _workerTask = Task.Run(() => WorkerLoop(ct));
        }

        ConnectionChanged?.Invoke(SlotIndex);
        return true;
    }

    public void StopAndDetach()
    {
        CancellationTokenSource? cts;
        Task? worker;
        lock (_lifecycleLock)
        {
            cts = _slotCts;
            worker = _workerTask;
            _slotCts = null;
            _workerTask = null;
        }

        try { cts?.Cancel(); } catch { }
        try { worker?.Wait(1000); } catch { }
        try { cts?.Dispose(); } catch { }

        CleanupConnection();
    }

    public void ApplyOutputMode(VirtualOutputMode mode)
    {
        Config.OutputMode = mode;
        if (_isAttached && _hid.IsConnected)
        {
            _vigem.PlugIn(mode);
        }
    }

    public void AttachVigemClient(ViGEmClient sharedClient)
    {
        _vigem.AttachSharedClient(sharedClient);
        if (_isAttached && _hid.IsConnected)
        {
            _vigem.PlugIn(Config.OutputMode);
        }
    }

    public void NotifyOutputDirty()
    {
        _outputDirty = true;
    }

    public void SetBluetoothAudioAllowed(bool allowed)
    {
        _btAudioAllowed = allowed;
        var snap = GetStateSnapshot();
        SyncBluetoothAudioStreamer(snap.HeadphonesConnected);
    }

    public void NotifyAudioOptionsChanged(bool syncWindowsEndpoints = false)
    {
        _outputDirty = true;
        var snap = GetStateSnapshot();
        SyncBluetoothAudioStreamer(snap.HeadphonesConnected);
        if (syncWindowsEndpoints && IsAudioFeatureAllowed)
        {
            var cfg = Config;
            int hpVol = cfg.HeadphoneVolume;
            int micVol = cfg.MicVolume;
            bool micMuted = cfg.MicMuted;
            Task.Run(() =>
            {
                _audio.SyncPlaybackVolume(hpVol);
                _audio.SyncCaptureVolumeAndMute(micVol, micMuted);
            });
        }
    }

    public void PlayAuxTestSound()
    {
        if (!IsAudioFeatureAllowed)
            return;

        if (IsBluetoothDs4)
        {
            if (!_btAudioAllowed)
                return;
            var snap = GetStateSnapshot();
            if (!_btAudio.IsStreaming)
            {
                bool toSpeaker = ShouldRouteBtToSpeaker(snap.HeadphonesConnected);
                _btAudio.UpdateTarget(toSpeaker, toSpeaker ? Config.SpeakerVolume : Config.HeadphoneVolume);
                _outputDirty = true;
                _btAudio.Start();
            }
            _btAudio.TriggerTestChime();
            return;
        }
        NotifyAudioOptionsChanged(syncWindowsEndpoints: true);
        _audio.PlayAuxStereoTestAsync();
    }

    public void SetMicMuted(bool muted, bool fromHardwareButton = false)
    {
        if (!IsAudioFeatureAllowed)
            return;

        Config.MicMuted = muted;
        _outputDirty = true;
        int micVol = Config.MicVolume;
        Task.Run(() => _audio.SyncCaptureVolumeAndMute(micVol, muted));
        if (fromHardwareButton)
            MicMuteToggledByController?.Invoke(SlotIndex, muted);
    }

    public void TriggerRumbleTest(bool heavy)
    {
        double scale = Math.Clamp(Config.RumbleStrength / 100.0, 0.0, 1.0);
        if (scale <= 0.01) scale = 0.5;
        byte val = (byte)Math.Clamp(Math.Round(220 * scale), 40, 255);
        _testLargeRumble = heavy ? val : (byte)0;
        _testSmallRumble = heavy ? (byte)0 : val;
        Interlocked.Exchange(ref _testRumbleEndTicks, Stopwatch.GetTimestamp() + (long)(0.55 * Stopwatch.Frequency));
        _outputDirty = true;
    }

    public bool DisconnectBluetooth()
    {
        if (!_hid.IsConnected || _hid.ConnectionType != Ds4ConnectionType.Bluetooth)
            return false;

        bool ok = _hid.DisconnectBluetoothRadio();
        if (ok)
        {
            StopAndDetach();
        }
        return ok;
    }

    public (byte R, byte G, byte B) ComputeEffectiveLightbarColor(int batteryPct, bool isCharging)
    {
        var cfg = Config;
        byte r, g, b;
        if (cfg.LightbarBatteryMode)
        {
            // 20% increment battery color tiers (5 levels + charging)
            if (isCharging)           (r, g, b) = (56, 189, 248);  // Şarj: Açık Mavi
            else if (batteryPct > 80) (r, g, b) = (34, 197, 94);   // %81–100: Yeşil
            else if (batteryPct > 60) (r, g, b) = (132, 204, 22);  // %61–80: Açık Yeşil
            else if (batteryPct > 40) (r, g, b) = (234, 179, 8);   // %41–60: Sarı
            else if (batteryPct > 20) (r, g, b) = (249, 115, 22);  // %21–40: Turuncu
            else                      (r, g, b) = (239, 68, 68);   // %0–20: Kırmızı
        }
        else
        {
            r = cfg.LightbarR;
            g = cfg.LightbarG;
            b = cfg.LightbarB;
        }

        double bright = Math.Clamp(cfg.LightbarBrightness / 100.0, 0.0, 1.0);
        return (
            (byte)Math.Round(r * bright),
            (byte)Math.Round(g * bright),
            (byte)Math.Round(b * bright)
        );
    }

    private bool ShouldRouteBtToSpeaker(bool headphonesConnected) =>
        Config.AudioOutputPath == ControllerAudioOutputPath.InternalSpeaker
        || (Config.AudioOutputPath == ControllerAudioOutputPath.Auto && !headphonesConnected);

    private void SyncBluetoothAudioStreamer(bool headphonesConnected)
    {
        // DS4 Bluetooth microphone is not supported over Windows BT HID (0xA1/0xA2 corrupts DS4 HID framing)
        _btAudio.SetVirtualCableReservedForMic(false);
        _btAudio.SetMicArmed(false);

        bool audioDriverInstalled = _audio.GetCachedSnapshot().VirtualCableFound;
        bool shouldStream = audioDriverInstalled && _isAttached && _btAudioAllowed && IsBluetoothDs4 && Config.Ds4BluetoothAudioEnabled;
        if (shouldStream)
        {
            bool toSpeaker = ShouldRouteBtToSpeaker(headphonesConnected);
            _btAudio.UpdateTarget(toSpeaker, toSpeaker ? Config.SpeakerVolume : Config.HeadphoneVolume);
            if (!_btAudio.IsStreaming)
            {
                _outputDirty = true;
                _btAudio.Start();
                _ = Task.Run(() =>
                {
                    var ep = _audio.RefreshEndpoints();
                    if (ep.VirtualCableFound && !ep.VirtualCableIsDefault)
                        _audio.SetVirtualCablePlaybackAsDefault();
                });
            }
        }
        else if (_btAudio.IsStreaming)
        {
            _btAudio.Stop();
            _outputDirty = true;
        }
    }

    private DualSenseOutputOptions BuildDualSenseOptions(bool init = false)
    {
        var cfg = Config;
        return new DualSenseOutputOptions
        {
            LeftTriggerMode = cfg.LeftTriggerMode,
            LeftTriggerStrength = cfg.LeftTriggerStrength,
            RightTriggerMode = cfg.RightTriggerMode,
            RightTriggerStrength = cfg.RightTriggerStrength,
            PlayerLedCount = cfg.PlayerLedCount,
            PlayerLedBrightness = cfg.PlayerLedBrightness,
            MuteLedMode = cfg.MuteLedMode,
            RumbleMode = cfg.DualSenseRumbleMode,
            SendLightbarInit = init
        };
    }

    private ControllerAudioOptions BuildAudioOptions(bool headphonesConnected)
    {
        var cfg = Config;
        bool audioDriverInstalled = _audio.GetCachedSnapshot().VirtualCableFound;
        return new ControllerAudioOptions
        {
            HeadphoneVolume = cfg.HeadphoneVolume,
            SpeakerVolume = cfg.SpeakerVolume,
            MicVolume = cfg.MicVolume,
            MicMuted = cfg.MicMuted,
            OutputPath = cfg.AudioOutputPath,
            MicSource = cfg.MicSource,
            EchoCancel = cfg.MicEchoCancel,
            NoiseCancel = cfg.MicNoiseCancel,
            HeadphonesConnected = headphonesConnected,
            BluetoothAudioActive = audioDriverInstalled && (_btAudio.IsStreaming || (_btAudioAllowed && cfg.Ds4BluetoothAudioEnabled && IsBluetoothDs4)),
            BluetoothMicActive = false
        };
    }

    private void OnGameRumble(byte smallMotor, byte largeMotor)
    {
        double scale = Math.Clamp(Config.RumbleStrength / 100.0, 0.0, 1.0);
        byte s = (byte)Math.Round(smallMotor * scale);
        byte l = (byte)Math.Round(largeMotor * scale);
        if (s != _gameSmallRumble || l != _gameLargeRumble)
        {
            _gameSmallRumble = s;
            _gameLargeRumble = l;
            _outputDirty = true;
        }
    }

    private async Task WorkerLoop(CancellationToken ct)
    {
        byte[] buffer = new byte[600];
        bool isUsb = _hid.ConnectionType == Ds4ConnectionType.Usb;

        _ = Task.Run(async () =>
        {
            try
            {
                int[] delays = isUsb ? new[] { 350, 500, 750, 1000 } : new[] { 350 };
                ControllerAudioSnapshot ep = default;
                foreach (int delayMs in delays)
                {
                    await Task.Delay(delayMs, ct);
                    ep = _audio.RefreshEndpoints();
                    if (ep.PlaybackFound || ep.CaptureFound) break;
                }
                if (isUsb && SupportsNativeUsbAudio && (ep.PlaybackFound || ep.CaptureFound))
                {
                    if (_globalSettings.AutoSwitchAudioOnConnect)
                        _audio.SetBothControllerEndpointsAsDefault();
                    _audio.SyncPlaybackVolume(Config.HeadphoneVolume);
                    _audio.SyncCaptureVolumeAndMute(Config.MicVolume, Config.MicMuted);
                }
            }
            catch { }
        }, ct);

        long lastPacketTicks = Stopwatch.GetTimestamp();
        long lastOutputSentTicks = 0;
        double emaLatencyMs = 4.0;
        int lastBatterySent = -1;
        bool lastChargingSent = false;
        bool prevMuteBtn = false;
        bool prevOptionsPsCombo = false;
        bool lastHeadphonesConnected = false;
        bool lastMicConnected = false;
        bool firstAudioStateSeen = false;
        var localState = new ControllerState { DPad = 8 };

        try
        {
            while (!ct.IsCancellationRequested && _hid.IsConnected)
            {
                int bytesRead = await _hid.ReadReportAsync(buffer, ct);
                if (bytesRead <= 0) break;

                long now = Stopwatch.GetTimestamp();
                double deltaMs = (now - lastPacketTicks) * 1000.0 / Stopwatch.Frequency;
                lastPacketTicks = now;
                if (deltaMs is > 0.2 and < 200)
                    emaLatencyMs = emaLatencyMs * 0.90 + deltaMs * 0.10;

                var cfg = Config;
                if (_hid.ParseInputReport(buffer, bytesRead, ref localState, cfg.LeftDeadzone, cfg.RightDeadzone))
                {
                    // Options + PS shortcut: power off / disconnect Bluetooth controller
                    bool optionsPsCombo = localState.Options && localState.PS;
                    if (optionsPsCombo && !prevOptionsPsCombo && _hid.ConnectionType == Ds4ConnectionType.Bluetooth)
                    {
                        prevOptionsPsCombo = true;
                        _btAudio.Stop();
                        if (_hid.DisconnectBluetoothRadio())
                        {
                            break;
                        }
                    }
                    prevOptionsPsCombo = optionsPsCombo;

                    localState.LatencyMs = emaLatencyMs;
                    _vigem.SubmitState(in localState);
                    _touchpad.Update(in localState, cfg.TouchpadMouseEnabled, cfg.TouchpadTapToClick, cfg.TouchpadSensitivity);

                    if (_hid.IsDualSense && localState.Mute && !prevMuteBtn && IsAudioFeatureAllowed)
                    {
                        SetMicMuted(!cfg.MicMuted, fromHardwareButton: true);
                    }
                    prevMuteBtn = localState.Mute;

                    if (!firstAudioStateSeen ||
                        localState.HeadphonesConnected != lastHeadphonesConnected ||
                        localState.MicConnected != lastMicConnected)
                    {
                        bool hpJustPlugged = firstAudioStateSeen && localState.HeadphonesConnected && !lastHeadphonesConnected;
                        bool hpJustUnplugged = firstAudioStateSeen && !localState.HeadphonesConnected && lastHeadphonesConnected;
                        firstAudioStateSeen = true;
                        lastHeadphonesConnected = localState.HeadphonesConnected;
                        lastMicConnected = localState.MicConnected;
                        _outputDirty = true;
                        SyncBluetoothAudioStreamer(localState.HeadphonesConnected);

                        bool audioReady = IsAudioFeatureAllowed;
                        if (audioReady && hpJustPlugged && _globalSettings.AutoSwitchAudioOnJackInsert && SupportsNativeUsbAudio)
                        {
                            bool switchMicToo = localState.MicConnected || _hid.IsDualSense;
                            _ = Task.Run(() =>
                            {
                                _audio.SetControllerPlaybackAsDefault();
                                if (switchMicToo) _audio.SetControllerCaptureAsDefault();
                            });
                        }
                        else if (audioReady && hpJustUnplugged && _globalSettings.AutoSwitchAudioOnJackInsert && _globalSettings.AutoRestoreAudioOnDisconnect)
                        {
                            _ = Task.Run(() => _audio.RestorePreviousDefaults());
                        }
                    }

                    lock (_stateLock)
                    {
                        _currentState = localState;
                    }

                    long testEnd = Interlocked.Read(ref _testRumbleEndTicks);
                    bool testActive = testEnd > 0 && now < testEnd;
                    if (testEnd > 0 && !testActive)
                    {
                        Interlocked.CompareExchange(ref _testRumbleEndTicks, 0, testEnd);
                        _testSmallRumble = 0;
                        _testLargeRumble = 0;
                        _outputDirty = true;
                    }

                    if (cfg.LightbarBatteryMode &&
                        (localState.BatteryPercent != lastBatterySent || localState.IsCharging != lastChargingSent))
                    {
                        lastBatterySent = localState.BatteryPercent;
                        lastChargingSent = localState.IsCharging;
                        _outputDirty = true;
                    }

                    double sinceOutMs = (now - lastOutputSentTicks) * 1000.0 / Stopwatch.Frequency;
                    if (_outputDirty && sinceOutMs >= 16.0)
                    {
                        _outputDirty = false;
                        lastOutputSentTicks = now;
                        var (r, g, b) = ComputeEffectiveLightbarColor(localState.BatteryPercent, localState.IsCharging);
                        byte sRumble = testActive ? _testSmallRumble : _gameSmallRumble;
                        byte lRumble = testActive ? _testLargeRumble : _gameLargeRumble;
                        var ds5Opts = BuildDualSenseOptions();
                        var audioOpts = BuildAudioOptions(localState.HeadphonesConnected);
                        // A dropped packet must be retried, otherwise e.g. a rumble stop (0,0) is lost
                        // and the controller keeps vibrating.
                        if (!_hid.SendOutputReport(r, g, b, sRumble, lRumble, in ds5Opts, in audioOpts))
                            _outputDirty = true;
                    }
                }
            }
        }
        finally
        {
            CleanupConnection();
        }
    }

    private void CleanupConnection()
    {
        bool wasAttached;
        // Serialize teardown: StopAndDetach() (after a worker timeout) and WorkerLoop's finally may both
        // get here; only one of them may disconnect HID / unplug ViGEm / stop BT audio at a time.
        lock (_cleanupLock)
        {
            lock (_lifecycleLock)
            {
                wasAttached = _isAttached;
                _isAttached = false;
            }
            if (!wasAttached && !_hid.IsConnected) return;

            _touchpad.Reset();
            bool wasStreaming = _btAudio.IsStreaming;
            _btAudio.Stop();
            if (wasStreaming && _globalSettings.AutoRestoreAudioOnDisconnect)
                _ = Task.Run(() => _audio.RestorePreviousDefaults());
            _vigem.Unplug();
            _hid.Disconnect();

            lock (_stateLock)
            {
                _currentState = default;
            }
        }

        if (wasAttached)
            ConnectionChanged?.Invoke(SlotIndex);
    }

    public void Dispose()
    {
        StopAndDetach();
        _btAudio.Dispose();
        _vigem.Dispose();
        _hid.Dispose();
    }
}
