using DS4Hub.Models;
using Nefarius.ViGEm.Client;

namespace DS4Hub.Core;

public sealed class Ds4ControllerService : IDisposable
{
    public const int MaxSlots = AppSettings.MaxControllerSlots;

    private readonly AppSettings _settings;
    private readonly ControllerAudioManager _audio = new();
    private readonly ControllerSlot[] _slots;
    private ViGEmClient? _sharedVigemClient;

    private readonly object _serviceLock = new();
    private readonly object _ownershipLock = new();
    private readonly HashSet<string> _rejectedHidPaths = new(StringComparer.OrdinalIgnoreCase);
    private CancellationTokenSource? _cts;
    private Task? _scannerTask;
    private volatile bool _isRunning;
    private volatile int _selectedSlotIndex;

    public bool IsRunning => _isRunning;
    public bool IsDriverAvailable { get; private set; }
    public string DriverStatusMessage { get; private set; } = AppLocalization.T("Vigem_Connecting");
    public ControllerAudioManager Audio => _audio;
    public bool IsAudioDriverInstalled => _audio.GetCachedSnapshot().VirtualCableFound;
    public bool IsAudioAvailableForActiveSlot => ActiveSlot.IsAudioFeatureAllowed;

    public int SelectedSlotIndex
    {
        get => _selectedSlotIndex;
        set
        {
            int clamped = Math.Clamp(value, 0, MaxSlots - 1);
            if (_selectedSlotIndex != clamped)
            {
                _selectedSlotIndex = clamped;
                RefreshBluetoothAudioOwnership();
            }
        }
    }

    public ControllerSlot ActiveSlot => _slots[_selectedSlotIndex];
    public ControllerSlotConfig ActiveConfig => _settings.GetSlot(_selectedSlotIndex);
    public Ds4BluetoothAudioStreamer BluetoothAudio => ActiveSlot.BluetoothAudio;

    public int ConnectedCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < MaxSlots; i++)
                if (_slots[i].IsConnected) count++;
            return count;
        }
    }

    public event Action<int, bool>? MicMuteToggledByController;

    public Ds4ControllerService(AppSettings settings)
    {
        _settings = settings;
        _settings.EnsureSlotsInitialized();
        _audio.RefreshEndpoints();

        try
        {
            _sharedVigemClient = new ViGEmClient();
            IsDriverAvailable = true;
            DriverStatusMessage = AppLocalization.T("Vigem_Ready");
        }
        catch (Exception ex)
        {
            IsDriverAvailable = false;
            DriverStatusMessage = AppLocalization.F("Vigem_Error", ex.Message);
        }

        _slots = new ControllerSlot[MaxSlots];
        for (int i = 0; i < MaxSlots; i++)
        {
            var slot = new ControllerSlot(i, _settings, _sharedVigemClient, _audio);
            slot.MicMuteToggledByController += (idx, muted) => MicMuteToggledByController?.Invoke(idx, muted);
            slot.ConnectionChanged += OnSlotConnectionChanged;
            _slots[i] = slot;
        }
    }

    public ControllerState GetStateSnapshot() => ActiveSlot.GetStateSnapshot();

    public ControllerState GetSlotSnapshot(int index) =>
        _slots[Math.Clamp(index, 0, MaxSlots - 1)].GetStateSnapshot();

    public void Start()
    {
        lock (_serviceLock)
        {
            if (_isRunning) return;
            _isRunning = true;
            _rejectedHidPaths.Clear();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _scannerTask = Task.Run(() => ScannerLoop(token));
        }
    }

    public void Stop()
    {
        CancellationTokenSource? cts;
        Task? scanner;
        lock (_serviceLock)
        {
            if (!_isRunning) return;
            _isRunning = false;
            cts = _cts;
            scanner = _scannerTask;
            _cts = null;
            _scannerTask = null;
        }
        try { cts?.Cancel(); } catch { }
        try { scanner?.Wait(1200); } catch { }
        try { cts?.Dispose(); } catch { }

        for (int i = 0; i < MaxSlots; i++)
            _slots[i].StopAndDetach();

        _audio.StopMicMonitor();
        if (_settings.AutoRestoreAudioOnDisconnect)
            _audio.RestorePreviousDefaults();
    }

    public void ApplyOutputMode(VirtualOutputMode mode) => ActiveSlot.ApplyOutputMode(mode);

    public bool TryReinitializeVigemDriver()
    {
        if (IsDriverAvailable && _sharedVigemClient != null)
            return true;

        try
        {
            var client = new ViGEmClient();
            _sharedVigemClient = client;
            IsDriverAvailable = true;
            DriverStatusMessage = AppLocalization.T("Vigem_Ready");
            for (int i = 0; i < MaxSlots; i++)
                _slots[i].AttachVigemClient(client);
            return true;
        }
        catch (Exception ex)
        {
            IsDriverAvailable = false;
            DriverStatusMessage = AppLocalization.F("Vigem_Error", ex.Message);
            return false;
        }
    }

    public void NotifyLightbarChanged() => ActiveSlot.NotifyOutputDirty();

    public void NotifyDualSenseOptionsChanged() => ActiveSlot.NotifyOutputDirty();

    public void NotifyAudioOptionsChanged(bool syncWindowsEndpoints = false)
    {
        RefreshBluetoothAudioOwnership();
        ActiveSlot.NotifyAudioOptionsChanged(syncWindowsEndpoints);
    }

    public void PlayAuxTestSound()
    {
        RefreshBluetoothAudioOwnership();
        ActiveSlot.PlayAuxTestSound();
    }

    public void SetMicMuted(bool muted, bool fromHardwareButton = false) =>
        ActiveSlot.SetMicMuted(muted, fromHardwareButton);

    public void TriggerRumbleTest(bool heavy) => ActiveSlot.TriggerRumbleTest(heavy);

    public bool DisconnectBluetoothController() => ActiveSlot.DisconnectBluetooth();

    public (byte R, byte G, byte B) ComputeEffectiveLightbarColor(int batteryPct, bool isCharging) =>
        ActiveSlot.ComputeEffectiveLightbarColor(batteryPct, isCharging);

    public (byte R, byte G, byte B) ComputeSlotEffectiveLightbarColor(int slotIndex, int batteryPct, bool isCharging) =>
        _slots[Math.Clamp(slotIndex, 0, MaxSlots - 1)].ComputeEffectiveLightbarColor(batteryPct, isCharging);

    private void OnSlotConnectionChanged(int slotIndex)
    {
        bool anyUsbAudioConnected = false;
        lock (_ownershipLock)
        {
            // If the currently selected slot is disconnected and another slot is connected, follow it automatically
            if (!_slots[_selectedSlotIndex].IsConnected)
            {
                for (int i = 0; i < MaxSlots; i++)
                {
                    if (_slots[i].IsConnected)
                    {
                        _selectedSlotIndex = i;
                        break;
                    }
                }
            }

            for (int i = 0; i < MaxSlots; i++)
            {
                if (_slots[i].SupportsNativeUsbAudio)
                {
                    anyUsbAudioConnected = true;
                    break;
                }
            }
        }

        RefreshBluetoothAudioOwnership();

        // Restore PC audio when no USB audio controller remains connected (even if a non-audio BT controller stays attached)
        if (!anyUsbAudioConnected && _settings.AutoRestoreAudioOnDisconnect && !_slots.Any(s => s.BluetoothAudio.IsStreaming))
            _ = Task.Run(() => _audio.RestorePreviousDefaults());
    }

    private void RefreshBluetoothAudioOwnership()
    {
        lock (_ownershipLock)
        {
            if (!IsAudioDriverInstalled)
            {
                for (int i = 0; i < MaxSlots; i++)
                    _slots[i].SetBluetoothAudioAllowed(false);
                return;
            }

            // Only one Bluetooth DS4 streams PC audio at a time so multiple controllers never saturate the BT radio.
            int audioOwner = -1;
            var sel = _slots[_selectedSlotIndex];
            if (sel.IsBluetoothDs4 && sel.Config.Ds4BluetoothAudioEnabled)
            {
                audioOwner = _selectedSlotIndex;
            }
            else
            {
                for (int i = 0; i < MaxSlots; i++)
                {
                    if (_slots[i].IsBluetoothDs4 && _slots[i].Config.Ds4BluetoothAudioEnabled)
                    {
                        audioOwner = i;
                        break;
                    }
                }
            }

            for (int i = 0; i < MaxSlots; i++)
            {
                _slots[i].SetBluetoothAudioAllowed(i == audioOwner);
            }
        }
    }

    private async Task ScannerLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var claimedPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                var claimedSerials = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                bool hasFreeSlot = false;
                for (int i = 0; i < MaxSlots; i++)
                {
                    if (_slots[i].IsAttached)
                    {
                        if (!string.IsNullOrEmpty(_slots[i].DevicePath))
                            claimedPaths.Add(_slots[i].DevicePath);
                        if (!string.IsNullOrWhiteSpace(_slots[i].Serial) && _slots[i].Serial is not ("DS4" or "DS5"))
                            claimedSerials.Add(_slots[i].Serial);
                    }
                    else
                    {
                        hasFreeSlot = true;
                    }
                }

                if (hasFreeSlot)
                {
                    var candidates = Ds4HidTransport.EnumerateCandidatePaths(claimedPaths);
                    // Prune stale rejected paths for devices that were unplugged
                    _rejectedHidPaths.IntersectWith(candidates);

                    foreach (string path in candidates)
                    {
                        if (ct.IsCancellationRequested) break;
                        if (_rejectedHidPaths.Contains(path)) continue;

                        ControllerSlot? freeSlot = null;
                        for (int i = 0; i < MaxSlots; i++)
                        {
                            if (!_slots[i].IsAttached)
                            {
                                freeSlot = _slots[i];
                                break;
                            }
                        }
                        if (freeSlot == null) break;

                        if (freeSlot.TryAttachAndStart(path, ct, claimedSerials))
                        {
                            claimedPaths.Add(path);
                            if (!string.IsNullOrWhiteSpace(freeSlot.Serial) && freeSlot.Serial is not ("DS4" or "DS5"))
                                claimedSerials.Add(freeSlot.Serial);
                        }
                        else
                        {
                            // Avoid reopening rejected non-gamepad Sony HID sub-collections every 650 ms
                            _rejectedHidPaths.Add(path);
                        }
                    }
                }
            }
            catch { }

            try { await Task.Delay(650, ct); }
            catch (OperationCanceledException) { break; }
        }
    }

    public void Dispose()
    {
        Stop();
        for (int i = 0; i < MaxSlots; i++)
            _slots[i].Dispose();
        _audio.Dispose();
        try { _sharedVigemClient?.Dispose(); } catch { }
        _sharedVigemClient = null;
    }
}
