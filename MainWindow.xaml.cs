using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using DS4Hub.Core;
using DS4Hub.Models;
using DS4Hub.Services;
using WpfBrush = System.Windows.Media.Brush;
using WpfColor = System.Windows.Media.Color;

namespace DS4Hub;

public partial class MainWindow : Window
{
    private readonly AppSettings _settings;
    private readonly Ds4ControllerService _service;
    private readonly TrayService _tray;
    private readonly DispatcherTimer _uiTimer;
    private bool _isLoadingUi = true;
    private bool _allowClose;
    private DateTime _lastAudioEndpointRefresh = DateTime.MinValue;
    private bool _audioRefreshRunning;
    private bool _vbCableInstalling;
    private string _vbCableInstallStatus = string.Empty;
    private int _lastLoadedSlotIndex = -1;
    private int _lastConnectedSlotsMask = -1;
    private bool _updateCheckStarted;

    private ControllerSlotConfig ActiveConfig => _service.ActiveConfig;

    // HSV color palette state for Lightbar
    private double _paletteHue = 219.0;
    private double _paletteSat = 0.69;
    private double _paletteVal = 1.0;
    private bool _draggingSv;
    private bool _draggingHue;

    private readonly SolidColorBrush _chipIdleBg = new(WpfColor.FromRgb(0x1C, 0x22, 0x30));
    private readonly SolidColorBrush _chipIdleBorder = new(WpfColor.FromRgb(0x23, 0x2A, 0x3B));
    private readonly SolidColorBrush _chipActiveBg = new(WpfColor.FromRgb(0x4F, 0x8C, 0xFF));
    private readonly SolidColorBrush _chipActiveBorder = new(WpfColor.FromRgb(0x93, 0xC5, 0xFD));

    public MainWindow(AppSettings settings)
    {
        InitializeComponent();
        _settings = settings;
        _settings.RunAtStartup = StartupManager.IsEnabled();

        _service = new Ds4ControllerService(_settings);
        _service.MicMuteToggledByController += (slotIdx, muted) => Dispatcher.Invoke(() =>
        {
            if (slotIdx == _service.SelectedSlotIndex)
                UpdateMicMuteButtonUi();
            _settings.Save();
        });

        _tray = new TrayService();
        _tray.OpenRequested += () => Dispatcher.Invoke(RestoreFromTray);
        _tray.ModeChanged += mode => Dispatcher.Invoke(() => SwitchOutputMode(mode));
        _tray.SwitchControllerAudioRequested += () =>
        {
            if (!_service.IsAudioAvailableForActiveSlot) return;
            Task.Run(() => _service.Audio.SetBothControllerEndpointsAsDefault());
        };
        _tray.ToggleMicMuteRequested += () => Dispatcher.Invoke(() =>
        {
            if (!_service.IsAudioAvailableForActiveSlot) return;
            _service.SetMicMuted(!ActiveConfig.MicMuted);
            UpdateMicMuteButtonUi();
            _settings.Save();
        });
        _tray.ToggleServiceRequested += () => Dispatcher.Invoke(ToggleRunning);
        _tray.ExitRequested += () => Dispatcher.Invoke(ExitApplication);

        SourceInitialized += (_, _) => EnableWindows11DarkTitleBar();
        Loaded += (_, _) => BeginStartupUpdateCheck();

        LoadSettingsIntoUi();
        var initialState = _service.GetStateSnapshot();
        var initialAudio = _service.Audio.GetCachedSnapshot();
        UpdateControllerCapabilityUi(in initialState);
        UpdateAudioDriverGateUi(in initialState, in initialAudio);
        _isLoadingUi = false;

        _service.Start();
        UpdateServiceButtonUi();

        _uiTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(33) };
        _uiTimer.Tick += UiTimer_Tick;
        _uiTimer.Start();
    }

    private void LoadSettingsIntoUi()
    {
        var cfg = ActiveConfig;
        _lastLoadedSlotIndex = _service.SelectedSlotIndex;
        SelectSlotRadioUi(_service.SelectedSlotIndex);

        ModeXboxRadio.IsChecked = cfg.OutputMode == VirtualOutputMode.Xbox360;
        ModeDs4Radio.IsChecked = cfg.OutputMode == VirtualOutputMode.DualShock4;

        RgbToHsv(cfg.LightbarR, cfg.LightbarG, cfg.LightbarB, out _paletteHue, out _paletteSat, out _paletteVal);
        SliderBrightness.Value = cfg.LightbarBrightness;
        BatteryColorToggle.IsChecked = cfg.LightbarBatteryMode;
        RenderRecentColors();
        UpdateColorPaletteVisuals();
        UpdateLightbarPreview(100, false);

        RumbleSlider.Value = cfg.RumbleStrength;

        TouchpadMouseToggle.IsChecked = cfg.TouchpadMouseEnabled;
        TouchpadTapToggle.IsChecked = cfg.TouchpadTapToClick;
        TouchpadSensSlider.Value = cfg.TouchpadSensitivity;
        TouchpadSensText.Text = $"{cfg.TouchpadSensitivity:0.0}x";

        LeftDzSlider.Value = cfg.LeftDeadzone;
        RightDzSlider.Value = cfg.RightDeadzone;
        UpdateDeadzoneVisuals();

        // DualSense settings
        SelectTriggerRadio(isLeft: true, cfg.LeftTriggerMode);
        SelectTriggerRadio(isLeft: false, cfg.RightTriggerMode);
        L2StrengthSlider.Value = cfg.LeftTriggerStrength;
        R2StrengthSlider.Value = cfg.RightTriggerStrength;
        L2StrengthText.Text = AppLocalization.F("Ds5_Strength", cfg.LeftTriggerStrength);
        R2StrengthText.Text = AppLocalization.F("Ds5_Strength", cfg.RightTriggerStrength);

        SelectPlayerLedRadio(cfg.PlayerLedCount);
        UpdatePlayerLedPreview(cfg.PlayerLedCount);
        LedBrightHigh.IsChecked = cfg.PlayerLedBrightness == DualSenseLedBrightness.High;
        LedBrightMed.IsChecked = cfg.PlayerLedBrightness == DualSenseLedBrightness.Medium;
        LedBrightLow.IsChecked = cfg.PlayerLedBrightness == DualSenseLedBrightness.Low;
        MuteLedAuto.IsChecked = cfg.MuteLedMode == DualSenseMuteLedMode.Auto;
        MuteLedOff.IsChecked = cfg.MuteLedMode == DualSenseMuteLedMode.Off;
        MuteLedSolid.IsChecked = cfg.MuteLedMode == DualSenseMuteLedMode.Solid;
        MuteLedPulse.IsChecked = cfg.MuteLedMode == DualSenseMuteLedMode.Pulse;
        Ds5RumbleAccurate.IsChecked = cfg.DualSenseRumbleMode == DualSenseRumbleMode.Accurate;
        Ds5RumbleLegacy.IsChecked = cfg.DualSenseRumbleMode == DualSenseRumbleMode.Legacy;

        // Controller Audio & Microphone settings
        AuxVolSlider.Value = cfg.HeadphoneVolume;
        AuxVolText.Text = $"%{cfg.HeadphoneVolume}";
        SpeakerVolSlider.Value = cfg.SpeakerVolume;
        SpeakerVolText.Text = $"%{cfg.SpeakerVolume}";
        MicVolSlider.Value = cfg.MicVolume;
        MicVolText.Text = $"%{cfg.MicVolume}";
        UpdateMicMuteButtonUi();

        OutPathAuto.IsChecked = cfg.AudioOutputPath == ControllerAudioOutputPath.Auto;
        OutPathHeadphones.IsChecked = cfg.AudioOutputPath == ControllerAudioOutputPath.Headphones;
        OutPathSpeaker.IsChecked = cfg.AudioOutputPath == ControllerAudioOutputPath.InternalSpeaker;

        MicSrcAuto.IsChecked = cfg.MicSource == ControllerMicSource.Auto;
        MicSrcBuiltIn.IsChecked = cfg.MicSource == ControllerMicSource.BuiltInMic;
        MicSrcHeadset.IsChecked = cfg.MicSource == ControllerMicSource.HeadsetMic;

        MicEchoCancelToggle.IsChecked = cfg.MicEchoCancel;
        MicNoiseCancelToggle.IsChecked = cfg.MicNoiseCancel;
        AutoSwitchConnectToggle.IsChecked = _settings.AutoSwitchAudioOnConnect;
        AutoSwitchJackToggle.IsChecked = _settings.AutoSwitchAudioOnJackInsert;
        AutoRestoreAudioToggle.IsChecked = _settings.AutoRestoreAudioOnDisconnect;
        Ds4BtAudioToggle.IsChecked = cfg.Ds4BluetoothAudioEnabled;
        MicListenBackToggle.IsChecked = false;

        MinimizeToTrayToggle.IsChecked = _settings.MinimizeToTray;
        StartMinimizedToggle.IsChecked = _settings.StartMinimized;
        RunAtStartupToggle.IsChecked = _settings.RunAtStartup;

        DriverStatusText.Text = _service.IsDriverAvailable ? AppLocalization.T("Set_DriverReady") : _service.DriverStatusMessage;
        DriverStatusText.Foreground = _service.IsDriverAvailable
            ? (WpfBrush)FindResource("SuccessBrush")
            : (WpfBrush)FindResource("DangerBrush");
        InstallVigemBtn.Visibility = _service.IsDriverAvailable ? Visibility.Collapsed : Visibility.Visible;

        SelectSettingsLanguageRadio(_settings.Language);
        UpdateInstallStatusUi();
        RenderProfiles();
    }

    private void SelectSettingsLanguageRadio(string lang)
    {
        string code = AppLocalization.NormalizeLanguage(lang);
        if (SetLangTr == null) return;
        SetLangTr.IsChecked = code == "tr";
        SetLangEn.IsChecked = code == "en";
        SetLangDe.IsChecked = code == "de";
        SetLangEs.IsChecked = code == "es";
        SetLangJa.IsChecked = code == "ja";
    }

    private void AppLanguage_Checked(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        if (sender is System.Windows.Controls.RadioButton rb && rb.Tag is string code)
        {
            _settings.Language = AppLocalization.NormalizeLanguage(code);
            AppLocalization.ApplyLanguage(_settings.Language);
            _tray.RefreshLocalization();
            _settings.Save();

            _isLoadingUi = true;
            LoadSettingsIntoUi();
            _isLoadingUi = false;
            UpdateServiceButtonUi();
            _lastConnectedSlotsMask = -1; // refresh slot labels in new language
            var s = _service.GetStateSnapshot();
            var a = _service.Audio.GetCachedSnapshot();
            UpdateAudioDriverGateUi(in s, in a);
        }
    }

    private void SelectSlotRadioUi(int slotIndex)
    {
        if (SlotRadio0 == null) return;
        SlotRadio0.IsChecked = slotIndex == 0;
        SlotRadio1.IsChecked = slotIndex == 1;
        SlotRadio2.IsChecked = slotIndex == 2;
        SlotRadio3.IsChecked = slotIndex == 3;
    }

    private void UpdateSlotBarVisuals()
    {
        var radios = new[] { SlotRadio0, SlotRadio1, SlotRadio2, SlotRadio3 };
        var titles = new[] { SlotTitle0, SlotTitle1, SlotTitle2, SlotTitle3 };
        var dots = new[] { SlotDot0, SlotDot1, SlotDot2, SlotDot3 };
        var metas = new[] { SlotMeta0, SlotMeta1, SlotMeta2, SlotMeta3 };
        var secondaryBrush = (WpfBrush)FindResource("TextSecondary");
        var successBrush = (WpfBrush)FindResource("SuccessBrush");

        int mask = 0;
        var connectedIndices = new List<int>(Ds4ControllerService.MaxSlots);
        var snapshots = new ControllerState[Ds4ControllerService.MaxSlots];

        for (int i = 0; i < Ds4ControllerService.MaxSlots; i++)
        {
            snapshots[i] = _service.GetSlotSnapshot(i);
            if (snapshots[i].IsConnected)
            {
                mask |= (1 << i);
                connectedIndices.Add(i);
            }
        }

        if (mask != _lastConnectedSlotsMask)
        {
            _lastConnectedSlotsMask = mask;
            SlotBarGrid.ColumnDefinitions.Clear();

            if (connectedIndices.Count == 0)
            {
                SlotBarGrid.Visibility = Visibility.Collapsed;
                for (int i = 0; i < Ds4ControllerService.MaxSlots; i++)
                    radios[i].Visibility = Visibility.Collapsed;
            }
            else
            {
                SlotBarGrid.Visibility = Visibility.Visible;
                for (int i = 0; i < Ds4ControllerService.MaxSlots; i++)
                    radios[i].Visibility = Visibility.Collapsed;

                for (int c = 0; c < connectedIndices.Count; c++)
                {
                    if (c > 0)
                        SlotBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
                    SlotBarGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                    int slotIdx = connectedIndices[c];
                    Grid.SetColumn(radios[slotIdx], c * 2);
                    radios[slotIdx].Visibility = Visibility.Visible;
                    titles[slotIdx].Text = AppLocalization.F("Slot_Label", c + 1);
                }
            }
        }

        for (int c = 0; c < connectedIndices.Count; c++)
        {
            int i = connectedIndices[c];
            var snap = snapshots[i];
            var cfg = _settings.GetSlot(i);
            var (er, eg, eb) = _service.ComputeSlotEffectiveLightbarColor(i, snap.BatteryPercent, snap.IsCharging);
            var dotColor = (er == 0 && eg == 0 && eb == 0 && !cfg.LightbarBatteryMode)
                ? successBrush
                : new SolidColorBrush(WpfColor.FromRgb(er, eg, eb));
            dots[i].Fill = dotColor;

            var caps = ControllerCapabilities.FromState(in snap);
            string connShort = snap.ConnectionType == Ds4ConnectionType.Bluetooth ? "BT" : "USB";
            metas[i].Text = snap.IsCharging
                ? $"{caps.ShortSlotModelName} · {connShort} · ⚡%{snap.BatteryPercent}"
                : $"{caps.ShortSlotModelName} · {connShort} · %{snap.BatteryPercent}";
            metas[i].Foreground = secondaryBrush;
        }
    }

    private void UpdateControllerCapabilityUi(in ControllerState s)
    {
        var caps = ControllerCapabilities.FromState(in s);

        // Show DualSense (PS5) tab ONLY when a DualSense / DualSense Edge is connected
        var ds5TabVis = caps.SupportsDualSenseTab ? Visibility.Visible : Visibility.Collapsed;
        if (TabDualSenseRadio.Visibility != ds5TabVis)
        {
            TabDualSenseRadio.Visibility = ds5TabVis;
            if (!caps.SupportsDualSenseTab && TabDualSenseRadio.IsChecked == true)
            {
                TabControlRadio.IsChecked = true;
            }
        }

        // Adapt Live Test button chips to the connected controller model
        ChipShareText.Text = caps.IsDualSense ? "Create" : "Share";
        ChipMute.Visibility = caps.SupportsHardwareMuteButton ? Visibility.Visible : Visibility.Collapsed;

        // Disable rumble motor test buttons when no controller is connected
        TestLightRumbleBtn.IsEnabled = s.IsConnected;
        TestHeavyRumbleBtn.IsEnabled = s.IsConnected;
    }

    private void SlotRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        if (sender is System.Windows.Controls.RadioButton rb && rb.Tag is string tag && int.TryParse(tag, out int idx))
        {
            _service.SelectedSlotIndex = idx;
            _isLoadingUi = true;
            LoadSettingsIntoUi();
            _isLoadingUi = false;
            _lastAudioEndpointRefresh = DateTime.MinValue;
        }
    }

    private void UpdateInstallStatusUi()
    {
        if (AppInstaller.IsRunningFromInstallDir())
        {
            InstallLocationInfo.Text = AppLocalization.F("Set_InstalledTag", AppInstaller.InstallDir);
            InstallLocationInfo.Foreground = (WpfBrush)FindResource("SuccessBrush");
            InstallActionBtn.Content = AppLocalization.T("Set_DesktopShortcut");
        }
        else if (AppInstaller.IsInstalled())
        {
            InstallLocationInfo.Text = AppLocalization.F("Set_PortableExisting", AppInstaller.InstallDir);
            InstallLocationInfo.Foreground = (WpfBrush)FindResource("TextSecondary");
            InstallActionBtn.Content = AppLocalization.T("Set_UpdateInstall");
        }
        else
        {
            InstallLocationInfo.Text = AppLocalization.T("Set_PortableNotInst");
            InstallLocationInfo.Foreground = (WpfBrush)FindResource("TextSecondary");
            InstallActionBtn.Content = AppLocalization.T("Install_BtnInstall");
        }
    }

    private void UiTimer_Tick(object? sender, EventArgs e)
    {
        if (_lastLoadedSlotIndex != _service.SelectedSlotIndex)
        {
            _isLoadingUi = true;
            LoadSettingsIntoUi();
            _isLoadingUi = false;
        }

        var cfg = ActiveConfig;
        var s = _service.GetStateSnapshot();
        var caps = ControllerCapabilities.FromState(in s);
        int connectedCount = _service.ConnectedCount;
        int activeNum = _service.SelectedSlotIndex + 1;
        _tray.UpdateState(in s, _service.IsRunning, cfg.OutputMode, cfg.MicMuted, connectedCount, activeNum, _service.IsAudioAvailableForActiveSlot);

        if (IsVisible)
        {
            UpdateSlotBarVisuals();
            UpdateControllerCapabilityUi(in s);
        }

        if (s.IsConnected)
        {
            string connLabel = s.ConnectionType == Ds4ConnectionType.Bluetooth ? "Bluetooth" : "USB";
            string modelTag = caps.DisplayModelName;
            ConnText.Text = connectedCount > 1
                ? AppLocalization.F("Status_MultiConnected", connectedCount, modelTag, connLabel)
                : $"{modelTag} • {connLabel}";
            ConnText.Foreground = (WpfBrush)FindResource("SuccessBrush");
            ConnDot.Fill = (WpfBrush)FindResource("SuccessBrush");
            ConnBadge.Background = (WpfBrush)FindResource("SuccessSoftBrush");

            string modeLabel = AppLocalization.T(cfg.OutputMode == VirtualOutputMode.Xbox360 ? "Ctrl_XboxShort" : "Ctrl_Ds4Short");
            DeviceSubtitle.Text = connectedCount > 1
                ? AppLocalization.F("Status_MultiSlotSub", activeNum, modelTag, connLabel, modeLabel)
                : AppLocalization.F("Status_VirtualMode", modeLabel);

            bool isDs5 = caps.IsDualSense;
            if (isDs5)
            {
                Ds5Banner.Background = (WpfBrush)FindResource("SuccessSoftBrush");
                Ds5Banner.BorderBrush = (WpfBrush)FindResource("SuccessBrush");
                Ds5BannerDot.Fill = (WpfBrush)FindResource("SuccessBrush");
                Ds5BannerText.Text = AppLocalization.F("Ds5_BannerActive", activeNum, modelTag);
                Ds5BannerText.Foreground = (WpfBrush)FindResource("TextPrimary");
            }
            else
            {
                Ds5Banner.Background = new SolidColorBrush(WpfColor.FromArgb(0x18, 0x4F, 0x8C, 0xFF));
                Ds5Banner.BorderBrush = new SolidColorBrush(WpfColor.FromArgb(0x38, 0x4F, 0x8C, 0xFF));
                Ds5BannerDot.Fill = (WpfBrush)FindResource("AccentBrush");
                Ds5BannerText.Text = AppLocalization.T("Ds5_BannerDefault");
                Ds5BannerText.Foreground = (WpfBrush)FindResource("TextSecondary");
            }

            BatteryPill.Visibility = Visibility.Visible;
            BatteryIcon.Text = s.IsCharging ? "⚡" : (s.BatteryPercent <= 20 ? "🪫" : "🔋");
            BatteryText.Text = s.IsCharging ? AppLocalization.F("Status_Charging", s.BatteryPercent) : $"%{s.BatteryPercent}";
            BatteryText.Foreground = s.BatteryPercent <= 20 && !s.IsCharging
                ? (WpfBrush)FindResource("DangerBrush")
                : (WpfBrush)FindResource("TextPrimary");

            ConnectedDeviceInfo.Text = connectedCount > 1
                ? $"{AppLocalization.F("Slot_Label", activeNum)} • {modelTag} ({connLabel})"
                : $"{modelTag} ({connLabel})";
            DisconnectBtBtn.IsEnabled = s.ConnectionType == Ds4ConnectionType.Bluetooth;

            if (cfg.LightbarBatteryMode)
                UpdateLightbarPreview(s.BatteryPercent, s.IsCharging);
        }
        else
        {
            ConnText.Text = connectedCount > 0
                ? AppLocalization.F("Status_MultiSlotEmpty", connectedCount, activeNum)
                : AppLocalization.T(_service.IsRunning ? "Status_Searching" : "Status_Stopped");
            ConnText.Foreground = connectedCount > 0
                ? (WpfBrush)FindResource("AccentBrush")
                : (WpfBrush)FindResource("TextSecondary");
            ConnDot.Fill = connectedCount > 0
                ? (WpfBrush)FindResource("AccentBrush")
                : (WpfBrush)FindResource("TextMuted");
            ConnBadge.Background = connectedCount > 0
                ? (WpfBrush)FindResource("AccentSoftBrush")
                : new SolidColorBrush(WpfColor.FromArgb(0x24, 0x64, 0x74, 0x8B));
            DeviceSubtitle.Text = connectedCount > 0
                ? AppLocalization.F("Status_PreconfigSub", activeNum)
                : AppLocalization.T(_service.IsRunning ? "Status_WaitingSub" : "Status_StoppedSub");

            Ds5Banner.Background = new SolidColorBrush(WpfColor.FromArgb(0x18, 0x4F, 0x8C, 0xFF));
            Ds5Banner.BorderBrush = new SolidColorBrush(WpfColor.FromArgb(0x38, 0x4F, 0x8C, 0xFF));
            Ds5BannerDot.Fill = (WpfBrush)FindResource("AccentBrush");
            Ds5BannerText.Text = AppLocalization.T("Ds5_BannerDefault");
            Ds5BannerText.Foreground = (WpfBrush)FindResource("TextSecondary");

            BatteryPill.Visibility = Visibility.Collapsed;
            ConnectedDeviceInfo.Text = connectedCount > 0
                ? AppLocalization.F("Status_MultiSlotEmpty", connectedCount, activeNum)
                : AppLocalization.T("Set_NoDevice");
            DisconnectBtBtn.IsEnabled = false;
        }

        // Update Live Test tab only when visible (saves CPU when minimized or on other tab)
        if (IsVisible && PageTest.Visibility == Visibility.Visible)
        {
            UpdateTestTabVisuals(in s);
        }

        // Update Audio & Mic tab (and Audio Quick Switch buttons in Settings) when visible
        bool audioOrSettingsVisible = IsVisible && (PageAudio.Visibility == Visibility.Visible || PageSettings.Visibility == Visibility.Visible);
        if (audioOrSettingsVisible)
        {
            if (!_audioRefreshRunning && (DateTime.UtcNow - _lastAudioEndpointRefresh).TotalMilliseconds >= 1400)
            {
                _audioRefreshRunning = true;
                _lastAudioEndpointRefresh = DateTime.UtcNow;
                bool monitorMic = PageAudio.Visibility == Visibility.Visible;
                Task.Run(() =>
                {
                    try
                    {
                        var ep = _service.Audio.RefreshEndpoints();
                        bool audioAllowed = _service.IsAudioAvailableForActiveSlot;
                        if (!audioAllowed)
                        {
                            _service.Audio.IsListenBackEnabled = false;
                            _service.Audio.StopMicMonitor();
                        }
                        else if (monitorMic && ep.CaptureFound && !ep.CaptureDisabled && !ep.IsMicMonitorActive)
                        {
                            _service.Audio.StartMicMonitor();
                        }
                    }
                    finally
                    {
                        _audioRefreshRunning = false;
                    }
                });
            }
            var audioSnap = _service.Audio.GetCachedSnapshot();
            if (PageAudio.Visibility == Visibility.Visible)
                UpdateAudioTabVisuals(in s, in audioSnap);
            else
                UpdateAudioQuickButtons(in s, in audioSnap);
        }
    }

    private bool UpdateAudioDriverGateUi(in ControllerState s, in ControllerAudioSnapshot a)
    {
        var caps = ControllerCapabilities.FromState(in s);

        // Case 1: DualShock 4 v1 over USB — hardware has no USB audio card
        if (caps.IsDualShock4V1 && caps.IsUsb)
        {
            AudioDriverLockCard.Visibility = Visibility.Visible;
            AudioControlsPanel.Visibility = Visibility.Collapsed;
            AudioControlsPanel.IsEnabled = false;

            AudioDriverLockBadgeText.Text = AppLocalization.T("Audio_Ds4V1Badge");
            AudioDriverLockTitleText.Text = AppLocalization.T("Audio_Ds4V1Title");
            AudioDriverLockDescText.Text = AppLocalization.T("Audio_Ds4V1Desc");

            if (a.VirtualCableFound)
            {
                AudioLockStatusText.Text = AppLocalization.T("Audio_Ds4V1Ready");
                AudioLockStatusText.Foreground = (WpfBrush)FindResource("SuccessBrush");
                AudioLockInstallBtn.Visibility = Visibility.Collapsed;
            }
            else
            {
                AudioLockStatusText.Text = _vbCableInstalling
                    ? (string.IsNullOrEmpty(_vbCableInstallStatus) ? AppLocalization.T("Audio_LockInstalling") : _vbCableInstallStatus)
                    : AppLocalization.T("Audio_Ds4V1NeedVb");
                AudioLockStatusText.Foreground = (WpfBrush)FindResource(_vbCableInstalling ? "AccentBrush" : "TextSecondary");
                AudioLockInstallBtn.Visibility = Visibility.Visible;
                AudioLockInstallBtn.IsEnabled = !_vbCableInstalling;
                AudioLockInstallBtn.Content = AppLocalization.T(_vbCableInstalling ? "Drv_Installing" : "Audio_InstallBtn");
            }
            AudioLockRefreshBtn.IsEnabled = !_vbCableInstalling;

            SettingsAudioLockPill.Visibility = Visibility.Visible;
            SettingsAudioLockPillText.Text = AppLocalization.T("Audio_Ds4V1Badge");
            SettingsAudioControls.IsEnabled = false;
            SettingsAudioControls.Opacity = 0.42;
            return false;
        }

        // Case 2: DualSense / Edge over Bluetooth — Windows BT HID does not transport DualSense audio/mic
        if (caps.IsDualSense && caps.IsBluetooth)
        {
            AudioDriverLockCard.Visibility = Visibility.Visible;
            AudioControlsPanel.Visibility = Visibility.Collapsed;
            AudioControlsPanel.IsEnabled = false;

            AudioDriverLockBadgeText.Text = AppLocalization.T("Audio_Ds5BtBadge");
            AudioDriverLockTitleText.Text = AppLocalization.T("Audio_Ds5BtTitle");
            AudioDriverLockDescText.Text = AppLocalization.T("Audio_Ds5BtDesc");
            AudioLockStatusText.Text = AppLocalization.T("Audio_Ds5BtHint");
            AudioLockStatusText.Foreground = (WpfBrush)FindResource("TextSecondary");
            AudioLockInstallBtn.Visibility = Visibility.Collapsed;
            AudioLockRefreshBtn.IsEnabled = true;

            SettingsAudioLockPill.Visibility = Visibility.Visible;
            SettingsAudioLockPillText.Text = AppLocalization.T("Audio_Ds5BtBadge");
            SettingsAudioControls.IsEnabled = false;
            SettingsAudioControls.Opacity = 0.42;
            return false;
        }

        // Case 3: Native USB Audio (DS4 v2 USB or DualSense/Edge USB) — works directly without VB-CABLE!
        if (caps.SupportsNativeUsbAudio)
        {
            AudioDriverLockCard.Visibility = Visibility.Collapsed;
            AudioControlsPanel.Visibility = Visibility.Visible;
            AudioControlsPanel.IsEnabled = true;

            SettingsAudioLockPill.Visibility = Visibility.Collapsed;
            SettingsAudioControls.IsEnabled = true;
            SettingsAudioControls.Opacity = 1.0;
            ApplyHardwareAudioVisibility(in caps);
            return true;
        }

        // Case 4: DS4 Bluetooth or idle — requires bundled VB-CABLE virtual audio driver
        bool installed = a.VirtualCableFound;
        AudioDriverLockCard.Visibility = installed ? Visibility.Collapsed : Visibility.Visible;
        AudioControlsPanel.Visibility = installed ? Visibility.Visible : Visibility.Collapsed;
        AudioControlsPanel.IsEnabled = installed;

        SettingsAudioLockPill.Visibility = installed ? Visibility.Collapsed : Visibility.Visible;
        SettingsAudioLockPillText.Text = AppLocalization.T("Audio_LockBadge");
        SettingsAudioControls.IsEnabled = installed;
        SettingsAudioControls.Opacity = installed ? 1.0 : 0.42;

        if (!installed)
        {
            AudioDriverLockBadgeText.Text = AppLocalization.T("Audio_LockBadge");
            AudioDriverLockTitleText.Text = AppLocalization.T("Audio_LockTitle");
            AudioDriverLockDescText.Text = AppLocalization.T("Audio_LockDesc");
            AudioLockInstallBtn.Visibility = Visibility.Visible;

            if (_vbCableInstalling)
            {
                AudioLockInstallBtn.IsEnabled = false;
                AudioLockInstallBtn.Content = AppLocalization.T("Drv_Installing");
                AudioLockRefreshBtn.IsEnabled = false;
                AudioLockStatusText.Text = string.IsNullOrEmpty(_vbCableInstallStatus)
                    ? AppLocalization.T("Audio_LockInstalling")
                    : _vbCableInstallStatus;
                AudioLockStatusText.Foreground = (WpfBrush)FindResource("AccentBrush");
            }
            else
            {
                AudioLockInstallBtn.IsEnabled = true;
                AudioLockInstallBtn.Content = AppLocalization.T("Audio_InstallBtn");
                AudioLockRefreshBtn.IsEnabled = true;
                AudioLockStatusText.Text = string.IsNullOrEmpty(_vbCableInstallStatus)
                    ? AppLocalization.T("Audio_LockReady")
                    : _vbCableInstallStatus;
                AudioLockStatusText.Foreground = (WpfBrush)FindResource("TextSecondary");
            }
            return false;
        }

        ApplyHardwareAudioVisibility(in caps);
        return true;
    }

    private void ApplyHardwareAudioVisibility(in ControllerCapabilities caps)
    {
        // DS4 Bluetooth wireless audio & VB-CABLE controls apply ONLY to DS4 Bluetooth (or idle preview)
        bool showDs4BtControls = !caps.IsConnected || caps.SupportsBluetoothWirelessAudio;
        BtAudioToggleBar.Visibility = showDs4BtControls ? Visibility.Visible : Visibility.Collapsed;
        VirtualCableBar.Visibility = showDs4BtControls ? Visibility.Visible : Visibility.Collapsed;

        // Bluetooth mic headset requirement note applies ONLY to DS4 Bluetooth
        BtMicNoteBar.Visibility = caps.SupportsBluetoothWirelessAudio ? Visibility.Visible : Visibility.Collapsed;

        // Built-in mic source selector & Echo/Noise Cancel DSP exist ONLY on DualSense / Edge USB
        MicSourceSection.Visibility = caps.SupportsBuiltInMic ? Visibility.Visible : Visibility.Collapsed;
        MicSrcBuiltIn.Visibility = caps.SupportsBuiltInMic ? Visibility.Visible : Visibility.Collapsed;
        MicDspRow.Visibility = caps.SupportsMicDspControls ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateAudioTabVisuals(in ControllerState s, in ControllerAudioSnapshot a)
    {
        if (!UpdateAudioDriverGateUi(in s, in a))
        {
            if (MicListenBackToggle.IsChecked == true)
                MicListenBackToggle.IsChecked = false;
            return;
        }

        var caps = ControllerCapabilities.FromState(in s);
        bool isDs5 = caps.IsDualSense;
        bool isDs4Bt = caps.SupportsBluetoothWirelessAudio;
        var btAudio = _service.BluetoothAudio.GetStatus();
        bool anyDisabled = (a.PlaybackFound && a.PlaybackDisabled)
                           || (a.CaptureFound && a.CaptureDisabled)
                           || (a.VirtualCableFound && a.VirtualCableDisabled);
        EnableAudioEndpointsBtn.Visibility = anyDisabled ? Visibility.Visible : Visibility.Collapsed;

        // Top Banner
        if (btAudio.IsStreaming)
        {
            AudioBanner.Background = (WpfBrush)FindResource("SuccessSoftBrush");
            AudioBanner.BorderBrush = (WpfBrush)FindResource("SuccessBrush");
            AudioBannerDot.Fill = (WpfBrush)FindResource("SuccessBrush");
            string target = btAudio.RoutingToSpeaker ? AppLocalization.T("Audio_SpkVol") : "3.5mm AUX";
            AudioBannerText.Text = AppLocalization.F("Audio_BannerBtActive", target);
            AudioBannerText.Foreground = (WpfBrush)FindResource("TextPrimary");
        }
        else if (anyDisabled)
        {
            AudioBanner.Background = new SolidColorBrush(WpfColor.FromArgb(0x22, 0xF5, 0x9E, 0x0B));
            AudioBanner.BorderBrush = (WpfBrush)FindResource("WarningBrush");
            AudioBannerDot.Fill = (WpfBrush)FindResource("WarningBrush");
            AudioBannerText.Text = AppLocalization.T("Audio_BannerDisabled");
            AudioBannerText.Foreground = (WpfBrush)FindResource("TextPrimary");
        }
        else if (s.IsConnected && s.ConnectionType == Ds4ConnectionType.Bluetooth && !a.PlaybackFound && !a.CaptureFound)
        {
            AudioBanner.Background = new SolidColorBrush(WpfColor.FromArgb(0x22, 0xF5, 0x9E, 0x0B));
            AudioBanner.BorderBrush = (WpfBrush)FindResource("WarningBrush");
            AudioBannerDot.Fill = (WpfBrush)FindResource("WarningBrush");
            AudioBannerText.Text = AppLocalization.T(isDs5 ? "Audio_Ds5BtHint" : "Audio_BannerDs4Bt");
            AudioBannerText.Foreground = (WpfBrush)FindResource("TextPrimary");
        }
        else if (s.IsConnected && s.ConnectionType == Ds4ConnectionType.Usb && !a.PlaybackFound && !a.CaptureFound)
        {
            AudioBanner.Background = new SolidColorBrush(WpfColor.FromArgb(0x22, 0xF5, 0x9E, 0x0B));
            AudioBanner.BorderBrush = (WpfBrush)FindResource("WarningBrush");
            AudioBannerDot.Fill = (WpfBrush)FindResource("WarningBrush");
            AudioBannerText.Text = AppLocalization.T(s.ProductId == 0x05C4 ? "Audio_Ds4V1Title" : "Audio_BannerUsbMissing");
            AudioBannerText.Foreground = (WpfBrush)FindResource("TextPrimary");
        }
        else if (a.PlaybackFound || a.CaptureFound)
        {
            AudioBanner.Background = (WpfBrush)FindResource("SuccessSoftBrush");
            AudioBanner.BorderBrush = (WpfBrush)FindResource("SuccessBrush");
            AudioBannerDot.Fill = (WpfBrush)FindResource("SuccessBrush");
            AudioBannerText.Text = AppLocalization.T("Audio_BannerUsbReady");
            AudioBannerText.Foreground = (WpfBrush)FindResource("TextPrimary");
        }
        else
        {
            AudioBanner.Background = new SolidColorBrush(WpfColor.FromArgb(0x18, 0x4F, 0x8C, 0xFF));
            AudioBanner.BorderBrush = new SolidColorBrush(WpfColor.FromArgb(0x38, 0x4F, 0x8C, 0xFF));
            AudioBannerDot.Fill = (WpfBrush)FindResource("AccentBrush");
            AudioBannerText.Text = AppLocalization.T("Audio_BannerIdle");
            AudioBannerText.Foreground = (WpfBrush)FindResource("TextSecondary");
        }

        // DS4 Bluetooth Wireless Audio Pill
        if (btAudio.IsStreaming)
        {
            BtAudioStatePill.Background = (WpfBrush)FindResource("SuccessSoftBrush");
            BtAudioStateText.Text = AppLocalization.T("Audio_Live");
            BtAudioStateText.Foreground = (WpfBrush)FindResource("SuccessBrush");
            string routeLabel = btAudio.RoutingToSpeaker ? AppLocalization.T("Audio_SpkVol") : "3.5mm AUX";
            BtAudioSubText.Text = AppLocalization.F("Audio_BannerBtActive", routeLabel);
        }
        else if (isDs4Bt)
        {
            BtAudioStatePill.Background = new SolidColorBrush(WpfColor.FromArgb(0x24, 0x64, 0x74, 0x8B));
            BtAudioStateText.Text = AppLocalization.T("Audio_Off");
            BtAudioStateText.Foreground = (WpfBrush)FindResource("TextSecondary");
            BtAudioSubText.Text = AppLocalization.T("Audio_BtSubDefault");
        }
        else
        {
            BtAudioStatePill.Background = new SolidColorBrush(WpfColor.FromArgb(0x24, 0x64, 0x74, 0x8B));
            BtAudioStateText.Text = AppLocalization.T(ActiveConfig.Ds4BluetoothAudioEnabled ? "Audio_Ready" : "Audio_Off");
            BtAudioStateText.Foreground = (WpfBrush)FindResource("TextSecondary");
            BtAudioSubText.Text = AppLocalization.T("Audio_BtSubDefault");
        }

        // AUX Jack Badge
        if (s.IsConnected && s.HeadphonesConnected)
        {
            AuxJackBadge.Background = (WpfBrush)FindResource("SuccessSoftBrush");
            AuxJackBadgeText.Text = AppLocalization.T("Audio_AuxPlugged");
            AuxJackBadgeText.Foreground = (WpfBrush)FindResource("SuccessBrush");
        }
        else if (s.IsConnected && ActiveConfig.AudioOutputPath == ControllerAudioOutputPath.Headphones)
        {
            AuxJackBadge.Background = new SolidColorBrush(WpfColor.FromArgb(0x22, 0xF5, 0x9E, 0x0B));
            AuxJackBadgeText.Text = AppLocalization.T("Audio_AuxActive");
            AuxJackBadgeText.Foreground = (WpfBrush)FindResource("WarningBrush");
        }
        else
        {
            AuxJackBadge.Background = new SolidColorBrush(WpfColor.FromArgb(0x24, 0x64, 0x74, 0x8B));
            AuxJackBadgeText.Text = AppLocalization.T(s.IsConnected ? "Audio_AuxNone" : "Audio_Waiting");
            AuxJackBadgeText.Foreground = (WpfBrush)FindResource("TextSecondary");
        }

        // Virtual Output Device (VB-CABLE) Status Bar
        if (a.PlaybackFound && !a.PlaybackDisabled && s.IsConnected && s.ConnectionType == Ds4ConnectionType.Usb)
        {
            VirtualCableTitleText.Text = "USB Ses Kartı Aktif";
            VirtualCableTitleText.Foreground = (WpfBrush)FindResource("SuccessBrush");
            VirtualCableSubText.Text = a.PlaybackName;
            InstallVbCableBtn.Visibility = Visibility.Collapsed;
        }
        else if (_vbCableInstalling)
        {
            VirtualCableTitleText.Text = "Sanal Ses Cihazı Kuruluyor...";
            VirtualCableTitleText.Foreground = (WpfBrush)FindResource("AccentBrush");
            VirtualCableSubText.Text = string.IsNullOrEmpty(_vbCableInstallStatus)
                ? "İndiriliyor ve kuruluyor..."
                : _vbCableInstallStatus;
            InstallVbCableBtn.Visibility = Visibility.Visible;
            InstallVbCableBtn.IsEnabled = false;
            InstallVbCableBtn.Content = "Kuruluyor...";
        }
        else if (a.VirtualCableFound)
        {
            VirtualCableTitleText.Text = a.VirtualCableIsDefault
                ? "Windows Çıkış Cihazı Aktif"
                : "Windows Çıkış Cihazı Hazır";
            VirtualCableTitleText.Foreground = a.VirtualCableIsDefault
                ? (WpfBrush)FindResource("SuccessBrush")
                : (WpfBrush)FindResource("TextPrimary");
            VirtualCableSubText.Text = a.VirtualCableDisabled
                ? "Devre dışı — yukarıdan Etkinleştir'e tıklayın"
                : a.VirtualCablePlaybackName;
            InstallVbCableBtn.Visibility = Visibility.Collapsed;
        }
        else
        {
            VirtualCableTitleText.Text = "Windows Çıkış Cihazı (BT AUX)";
            VirtualCableTitleText.Foreground = (WpfBrush)FindResource("TextPrimary");
            VirtualCableSubText.Text = string.IsNullOrEmpty(_vbCableInstallStatus)
                ? "Windows ses menüsüne ayrı çıkış cihazı ekler"
                : _vbCableInstallStatus;
            InstallVbCableBtn.Visibility = Visibility.Visible;
            InstallVbCableBtn.IsEnabled = true;
            InstallVbCableBtn.Content = "Tek Tıkla Kur";
        }

        // Playback Endpoint Info
        if (a.PlaybackFound)
        {
            AuxEndpointNameText.Text = a.PlaybackDisabled
                ? $"{a.PlaybackName} (Devre Dışı)"
                : (a.PlaybackIsDefault ? $"{a.PlaybackName} • Varsayılan" : a.PlaybackName);
            AuxEndpointNameText.Foreground = a.PlaybackIsDefault
                ? (WpfBrush)FindResource("SuccessBrush")
                : (WpfBrush)FindResource("TextSecondary");
        }
        else if (a.VirtualCableFound)
        {
            AuxEndpointNameText.Text = a.VirtualCableDisabled
                ? $"{a.VirtualCablePlaybackName} (Devre Dışı)"
                : (a.VirtualCableIsDefault ? $"{a.VirtualCablePlaybackName} • Varsayılan" : a.VirtualCablePlaybackName);
            AuxEndpointNameText.Foreground = a.VirtualCableIsDefault
                ? (WpfBrush)FindResource("SuccessBrush")
                : (WpfBrush)FindResource("TextSecondary");
        }
        else if (btAudio.IsStreaming)
        {
            AuxEndpointNameText.Text = "Bluetooth Kablosuz Ses Aktif";
            AuxEndpointNameText.Foreground = (WpfBrush)FindResource("SuccessBrush");
        }
        else
        {
            AuxEndpointNameText.Text = isDs4Bt ? "Bluetooth ses hazır" : "Ses çıkışı bekleniyor";
            AuxEndpointNameText.Foreground = (WpfBrush)FindResource("TextMuted");
        }

        bool hasSelectablePlayback = a.PlaybackFound || a.VirtualCableFound;
        bool playbackIsDef = a.PlaybackFound ? a.PlaybackIsDefault : a.VirtualCableIsDefault;
        SetAuxDefaultBtn.IsEnabled = hasSelectablePlayback && !playbackIsDef;
        SetAuxDefaultBtn.Content = AppLocalization.T(playbackIsDef ? "Audio_SetOutDefOk" : "Audio_SetOutDef");
        TestAuxBtn.IsEnabled = (a.PlaybackFound && !a.PlaybackDisabled) || isDs4Bt;

        // Mic Status Badge
        if (ActiveConfig.MicMuted)
        {
            MicStatusBadge.Background = (WpfBrush)FindResource("DangerSoftBrush");
            MicStatusBadgeText.Text = AppLocalization.T("Audio_Muted");
            MicStatusBadgeText.Foreground = (WpfBrush)FindResource("DangerBrush");
        }
        else if (s.IsConnected && s.MicConnected)
        {
            MicStatusBadge.Background = (WpfBrush)FindResource("SuccessSoftBrush");
            MicStatusBadgeText.Text = "AUX Mic";
            MicStatusBadgeText.Foreground = (WpfBrush)FindResource("SuccessBrush");
        }
        else if (s.IsConnected && isDs5)
        {
            MicStatusBadge.Background = (WpfBrush)FindResource("SuccessSoftBrush");
            MicStatusBadgeText.Text = AppLocalization.T("Audio_BuiltIn");
            MicStatusBadgeText.Foreground = (WpfBrush)FindResource("SuccessBrush");
        }
        else
        {
            MicStatusBadge.Background = new SolidColorBrush(WpfColor.FromArgb(0x24, 0x64, 0x74, 0x8B));
            MicStatusBadgeText.Text = AppLocalization.T(a.CaptureFound ? "Audio_Ready" : "Audio_Waiting");
            MicStatusBadgeText.Foreground = (WpfBrush)FindResource("TextSecondary");
        }

        // Capture Endpoint Info
        if (a.CaptureFound)
        {
            MicEndpointNameText.Text = a.CaptureDisabled
                ? $"{a.CaptureName}"
                : (a.CaptureIsDefault ? $"{a.CaptureName} • ✓" : a.CaptureName);
            MicEndpointNameText.Foreground = a.CaptureIsDefault
                ? (WpfBrush)FindResource("SuccessBrush")
                : (WpfBrush)FindResource("TextSecondary");
        }
        else
        {
            MicEndpointNameText.Text = AppLocalization.T(
                s.IsConnected && s.ConnectionType == Ds4ConnectionType.Bluetooth ? "Audio_MicWaitBt" : "Audio_MicWait");
            MicEndpointNameText.Foreground = (WpfBrush)FindResource("TextMuted");
        }

        SetMicDefaultBtn.IsEnabled = a.CaptureFound && !a.CaptureIsDefault;
        SetMicDefaultBtn.Content = AppLocalization.T(a.CaptureIsDefault ? "Audio_SetMicDefOk" : "Audio_SetMicDef");

        UpdateAudioQuickButtons(in s, in a);

        // Live Mic VU Meter
        if (MicMeterTrack.ActualWidth > 0)
        {
            float level = ActiveConfig.MicMuted ? 0f : Math.Clamp(a.MicLevel * 1.45f, 0f, 1f);
            MicMeterFill.Width = MicMeterTrack.ActualWidth * level;
            MicMeterFill.Background = level > 0.85f
                ? (WpfBrush)FindResource("DangerBrush")
                : (level > 0.55f ? (WpfBrush)FindResource("WarningBrush") : (WpfBrush)FindResource("SuccessBrush"));
        }
    }

    private void UpdateAudioQuickButtons(in ControllerState s, in ControllerAudioSnapshot a)
    {
        if (!UpdateAudioDriverGateUi(in s, in a))
        {
            SwitchBothAudioBtn.IsEnabled = false;
            RestorePcAudioBtn.IsEnabled = false;
            return;
        }

        SwitchBothAudioBtn.IsEnabled = (a.PlaybackFound && !a.PlaybackIsDefault)
                                       || (!a.PlaybackFound && a.VirtualCableFound && !a.VirtualCableIsDefault)
                                       || (a.CaptureFound && !a.CaptureIsDefault);
        RestorePcAudioBtn.IsEnabled = a.HasPreviousPlayback || a.HasPreviousCapture;
    }

    private void UpdateMicMuteButtonUi()
    {
        if (ActiveConfig.MicMuted)
        {
            ToggleMicMuteBtn.Content = AppLocalization.T("Audio_Unmute");
            ToggleMicMuteBtn.Foreground = (WpfBrush)FindResource("DangerBrush");
        }
        else
        {
            ToggleMicMuteBtn.Content = AppLocalization.T("Audio_Mute");
            ToggleMicMuteBtn.Foreground = (WpfBrush)FindResource("TextPrimary");
        }
    }

    private void UpdateTestTabVisuals(in ControllerState s)
    {
        const double radius = 58.0;
        const double center = 68.0;

        double rawLx = s.IsConnected ? (s.RawLX - 127.5) / 127.5 : 0;
        double rawLy = s.IsConnected ? (s.RawLY - 127.5) / 127.5 : 0;
        double rawRx = s.IsConnected ? (s.RawRX - 127.5) / 127.5 : 0;
        double rawRy = s.IsConnected ? (s.RawRY - 127.5) / 127.5 : 0;

        Canvas.SetLeft(LeftRawDot, center + rawLx * radius - 4);
        Canvas.SetTop(LeftRawDot, center + rawLy * radius - 4);
        Canvas.SetLeft(LeftOutDot, center + s.NormLX * radius - 7);
        Canvas.SetTop(LeftOutDot, center + s.NormLY * radius - 7);
        LeftStickCoords.Text = $"X: {s.NormLX:0.00}  Y: {-s.NormLY:0.00}";

        Canvas.SetLeft(RightRawDot, center + rawRx * radius - 4);
        Canvas.SetTop(RightRawDot, center + rawRy * radius - 4);
        Canvas.SetLeft(RightOutDot, center + s.NormRX * radius - 7);
        Canvas.SetTop(RightOutDot, center + s.NormRY * radius - 7);
        RightStickCoords.Text = $"X: {s.NormRX:0.00}  Y: {-s.NormRY:0.00}";

        // Trigger bars
        if (L2Bar.Parent is Border l2Container && l2Container.ActualWidth > 0)
            L2Bar.Width = l2Container.ActualWidth * (s.L2 / 255.0);
        if (R2Bar.Parent is Border r2Container && r2Container.ActualWidth > 0)
            R2Bar.Width = r2Container.ActualWidth * (s.R2 / 255.0);
        L2Text.Text = s.L2.ToString();
        R2Text.Text = s.R2.ToString();

        // Button chips
        SetChip(ChipCross, s.Cross);
        SetChip(ChipCircle, s.Circle);
        SetChip(ChipSquare, s.Square);
        SetChip(ChipTriangle, s.Triangle);
        SetChip(ChipUp, s.IsConnected && s.DPad is 0 or 1 or 7);
        SetChip(ChipRight, s.IsConnected && s.DPad is 1 or 2 or 3);
        SetChip(ChipDown, s.IsConnected && s.DPad is 3 or 4 or 5);
        SetChip(ChipLeft, s.IsConnected && s.DPad is 5 or 6 or 7);
        SetChip(ChipL1, s.L1);
        SetChip(ChipR1, s.R1);
        SetChip(ChipL3, s.L3);
        SetChip(ChipR3, s.R3);
        SetChip(ChipShare, s.Share);
        SetChip(ChipOptions, s.Options);
        SetChip(ChipPS, s.PS);
        SetChip(ChipTouch, s.TouchpadClick || s.Touch1Active);
        SetChip(ChipMute, s.Mute);
    }

    private void SetChip(Border chip, bool active)
    {
        chip.Background = active ? _chipActiveBg : _chipIdleBg;
        chip.BorderBrush = active ? _chipActiveBorder : _chipIdleBorder;
    }

    private void UpdateDeadzoneVisuals()
    {
        var cfg = ActiveConfig;
        LeftDzText.Text = $"%{cfg.LeftDeadzone}";
        RightDzText.Text = $"%{cfg.RightDeadzone}";

        double lDiam = Math.Max(4, (cfg.LeftDeadzone / 100.0) * 116.0);
        LeftDeadzoneCircle.Width = lDiam;
        LeftDeadzoneCircle.Height = lDiam;
        Canvas.SetLeft(LeftDeadzoneCircle, 68.0 - lDiam / 2.0);
        Canvas.SetTop(LeftDeadzoneCircle, 68.0 - lDiam / 2.0);

        double rDiam = Math.Max(4, (cfg.RightDeadzone / 100.0) * 116.0);
        RightDeadzoneCircle.Width = rDiam;
        RightDeadzoneCircle.Height = rDiam;
        Canvas.SetLeft(RightDeadzoneCircle, 68.0 - rDiam / 2.0);
        Canvas.SetTop(RightDeadzoneCircle, 68.0 - rDiam / 2.0);
    }

    private void UpdateLightbarPreview(int battPct, bool charging)
    {
        var cfg = ActiveConfig;
        var (r, g, b) = _service.ComputeEffectiveLightbarColor(battPct, charging);
        LightbarPreview.Background = new SolidColorBrush(WpfColor.FromRgb(r, g, b));
        LightbarHexText.Text = cfg.LightbarBatteryMode
            ? AppLocalization.T("Ctrl_Auto")
            : $"#{cfg.LightbarR:X2}{cfg.LightbarG:X2}{cfg.LightbarB:X2}";
        TextBrightness.Text = $"%{cfg.LightbarBrightness}";
        ColorPalettePanel.Opacity = cfg.LightbarBatteryMode ? 0.42 : 1.0;
        ColorPalettePanel.IsEnabled = !cfg.LightbarBatteryMode;
    }

    private void UpdateColorPaletteVisuals()
    {
        HsvToRgb(_paletteHue, 1.0, 1.0, out byte hr, out byte hg, out byte hb);
        var pureHueBrush = new SolidColorBrush(WpfColor.FromRgb(hr, hg, hb));
        ColorSvHueRect.Fill = pureHueBrush;
        ColorHueThumb.Background = pureHueBrush;

        if (ColorSvArea.ActualWidth > 0 && ColorSvArea.ActualHeight > 0)
        {
            double x = Math.Clamp(_paletteSat, 0.0, 1.0) * ColorSvArea.ActualWidth;
            double y = (1.0 - Math.Clamp(_paletteVal, 0.0, 1.0)) * ColorSvArea.ActualHeight;
            Canvas.SetLeft(ColorSvThumb, x - ColorSvThumb.Width / 2.0);
            Canvas.SetTop(ColorSvThumb, y - ColorSvThumb.Height / 2.0);
        }

        if (ColorHueBar.ActualWidth > 0)
        {
            double hx = Math.Clamp(_paletteHue / 360.0, 0.0, 1.0) * Math.Max(0, ColorHueBar.ActualWidth - ColorHueThumb.Width);
            Canvas.SetLeft(ColorHueThumb, hx);
        }
    }

    private void RenderRecentColors()
    {
        RecentColorsPanel.Children.Clear();
        var swatchStyle = (Style)FindResource("ColorSwatchBtn");
        var list = _settings.RecentLightbarColors;
        if (list == null) return;

        foreach (string hex in list.Take(5))
        {
            if (!TryParseHexColor(hex, out byte r, out byte g, out byte b)) continue;
            var btn = new System.Windows.Controls.Button
            {
                Style = swatchStyle,
                Background = new SolidColorBrush(WpfColor.FromRgb(r, g, b)),
                Tag = $"{r},{g},{b}",
                ToolTip = hex.ToUpperInvariant()
            };
            btn.Click += RecentColor_Click;
            RecentColorsPanel.Children.Add(btn);
        }
    }

    private void ApplyPaletteColor(bool commitToRecent)
    {
        HsvToRgb(_paletteHue, _paletteSat, _paletteVal, out byte r, out byte g, out byte b);
        var cfg = ActiveConfig;
        cfg.LightbarR = r;
        cfg.LightbarG = g;
        cfg.LightbarB = b;
        if (cfg.LightbarBrightness == 0)
        {
            cfg.LightbarBrightness = 85;
            _isLoadingUi = true;
            SliderBrightness.Value = 85;
            _isLoadingUi = false;
        }

        if (commitToRecent)
        {
            _settings.AddRecentLightbarColor(r, g, b);
            RenderRecentColors();
            _settings.Save();
        }

        UpdateColorPaletteVisuals();
        var snap = _service.GetStateSnapshot();
        UpdateLightbarPreview(snap.IsConnected ? snap.BatteryPercent : 100, snap.IsCharging);
        _service.NotifyLightbarChanged();
    }

    private static bool TryParseHexColor(string hex, out byte r, out byte g, out byte b)
    {
        r = g = b = 0;
        if (string.IsNullOrWhiteSpace(hex)) return false;
        string s = hex.Trim().TrimStart('#');
        if (s.Length != 6) return false;
        return byte.TryParse(s[0..2], System.Globalization.NumberStyles.HexNumber, null, out r)
            && byte.TryParse(s[2..4], System.Globalization.NumberStyles.HexNumber, null, out g)
            && byte.TryParse(s[4..6], System.Globalization.NumberStyles.HexNumber, null, out b);
    }

    private static void RgbToHsv(byte r, byte g, byte b, out double h, out double s, out double v)
    {
        double rd = r / 255.0, gd = g / 255.0, bd = b / 255.0;
        double max = Math.Max(rd, Math.Max(gd, bd));
        double min = Math.Min(rd, Math.Min(gd, bd));
        double delta = max - min;

        v = max;
        s = max <= 1e-6 ? 0.0 : delta / max;

        if (delta <= 1e-6)
        {
            h = 0.0;
        }
        else if (max == rd)
        {
            h = 60.0 * (((gd - bd) / delta) % 6.0);
        }
        else if (max == gd)
        {
            h = 60.0 * (((bd - rd) / delta) + 2.0);
        }
        else
        {
            h = 60.0 * (((rd - gd) / delta) + 4.0);
        }
        if (h < 0.0) h += 360.0;
    }

    private static void HsvToRgb(double h, double s, double v, out byte r, out byte g, out byte b)
    {
        h = ((h % 360.0) + 360.0) % 360.0;
        s = Math.Clamp(s, 0.0, 1.0);
        v = Math.Clamp(v, 0.0, 1.0);

        double c = v * s;
        double x = c * (1.0 - Math.Abs((h / 60.0) % 2.0 - 1.0));
        double m = v - c;

        double rd, gd, bd;
        if (h < 60) { rd = c; gd = x; bd = 0; }
        else if (h < 120) { rd = x; gd = c; bd = 0; }
        else if (h < 180) { rd = 0; gd = c; bd = x; }
        else if (h < 240) { rd = 0; gd = x; bd = c; }
        else if (h < 300) { rd = x; gd = 0; bd = c; }
        else { rd = c; gd = 0; bd = x; }

        r = (byte)Math.Clamp(Math.Round((rd + m) * 255.0), 0, 255);
        g = (byte)Math.Clamp(Math.Round((gd + m) * 255.0), 0, 255);
        b = (byte)Math.Clamp(Math.Round((bd + m) * 255.0), 0, 255);
    }

    private void UpdateServiceButtonUi()
    {
        StartStopBtn.ClearValue(BackgroundProperty);
        if (_service.IsRunning)
        {
            StartStopBtn.Content = AppLocalization.T("Btn_Stop");
            StartStopBtn.Style = (Style)FindResource("DangerSecondaryButton");
        }
        else
        {
            StartStopBtn.Content = AppLocalization.T("Btn_Start");
            StartStopBtn.Style = (Style)FindResource("PrimaryButton");
        }
        StartStopBtn.Height = 34;
        StartStopBtn.MinWidth = 100;
    }

    private void ToggleRunning()
    {
        if (_service.IsRunning) _service.Stop();
        else _service.Start();
        UpdateServiceButtonUi();
    }

    private void SwitchOutputMode(VirtualOutputMode mode)
    {
        _isLoadingUi = true;
        ModeXboxRadio.IsChecked = mode == VirtualOutputMode.Xbox360;
        ModeDs4Radio.IsChecked = mode == VirtualOutputMode.DualShock4;
        _isLoadingUi = false;

        _service.ApplyOutputMode(mode);
        _settings.Save();
    }

    private void RestoreFromTray()
    {
        Show();
        WindowState = WindowState.Normal;
        Activate();
        _lastAudioEndpointRefresh = DateTime.MinValue;
    }

    private void ExitApplication()
    {
        _allowClose = true;
        _uiTimer.Stop();
        _settings.Save();
        _service.Dispose();
        _tray.Dispose();
        Close();
        System.Windows.Application.Current.Shutdown();
    }

    #region UI Event Handlers

    private void NavTab_Checked(object sender, RoutedEventArgs e)
    {
        if (PageControl == null || PageAudio == null || PageDualSense == null || PageTest == null || PageSettings == null) return;
        bool onAudio = TabAudioRadio.IsChecked == true;
        PageControl.Visibility = TabControlRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageAudio.Visibility = onAudio ? Visibility.Visible : Visibility.Collapsed;
        PageDualSense.Visibility = TabDualSenseRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageTest.Visibility = TabTestRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        PageSettings.Visibility = TabSettingsRadio.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;

        if (onAudio || TabSettingsRadio.IsChecked == true)
        {
            _lastAudioEndpointRefresh = DateTime.MinValue; // Trigger immediate refresh
        }
        if (!onAudio)
        {
            _service.Audio.IsListenBackEnabled = false;
            if (MicListenBackToggle != null) MicListenBackToggle.IsChecked = false;
            _service.Audio.StopMicMonitor();
            if (_service.BluetoothMic.IsActive)
                _service.NotifyAudioOptionsChanged();
        }
    }

    private void EnableAudioEndpointsBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!_service.IsAudioAvailableForActiveSlot) return;
        Task.Run(() =>
        {
            _service.Audio.EnableControllerEndpoints();
            _lastAudioEndpointRefresh = DateTime.MinValue;
        });
    }

    private void SetAuxDefaultBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!_service.IsAudioAvailableForActiveSlot) return;
        int vol = ActiveConfig.HeadphoneVolume;
        Task.Run(() =>
        {
            _service.Audio.SetControllerPlaybackAsDefault();
            _service.Audio.SyncPlaybackVolume(vol);
            _lastAudioEndpointRefresh = DateTime.MinValue;
        });
    }

    private void SetMicDefaultBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!_service.IsAudioAvailableForActiveSlot) return;
        int micVol = ActiveConfig.MicVolume;
        bool micMuted = ActiveConfig.MicMuted;
        Task.Run(() =>
        {
            _service.Audio.SetControllerCaptureAsDefault();
            _service.Audio.SyncCaptureVolumeAndMute(micVol, micMuted);
            _lastAudioEndpointRefresh = DateTime.MinValue;
        });
    }

    private void SwitchBothAudioBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!_service.IsAudioAvailableForActiveSlot) return;
        int hpVol = ActiveConfig.HeadphoneVolume;
        int micVol = ActiveConfig.MicVolume;
        bool micMuted = ActiveConfig.MicMuted;
        Task.Run(() =>
        {
            _service.Audio.SetBothControllerEndpointsAsDefault();
            _service.Audio.SyncPlaybackVolume(hpVol);
            _service.Audio.SyncCaptureVolumeAndMute(micVol, micMuted);
            _lastAudioEndpointRefresh = DateTime.MinValue;
        });
    }

    private void RestorePcAudioBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!_service.IsAudioAvailableForActiveSlot) return;
        Task.Run(() =>
        {
            _service.Audio.RestorePreviousDefaults();
            _lastAudioEndpointRefresh = DateTime.MinValue;
        });
    }

    private void RefreshAudioBtn_Click(object sender, RoutedEventArgs e)
    {
        _lastAudioEndpointRefresh = DateTime.MinValue;
        Task.Run(() =>
        {
            var ep = _service.Audio.RefreshEndpoints();
            if (ep.VirtualCableFound || _service.IsAudioAvailableForActiveSlot)
                _service.NotifyAudioOptionsChanged();
        });
        _service.BluetoothAudio.RequestReopenCapture();
    }

    private async void InstallVbCableBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_vbCableInstalling) return;
        _vbCableInstalling = true;
        _vbCableInstallStatus = "Dahili sürücü paketi hazırlanıyor...";
        InstallVbCableBtn.IsEnabled = false;
        InstallVbCableBtn.Content = "Kuruluyor...";
        AudioLockInstallBtn.IsEnabled = false;
        AudioLockInstallBtn.Content = "Kuruluyor...";
        AudioLockRefreshBtn.IsEnabled = false;

        try
        {
            var result = await VirtualAudioDriverInstaller.DownloadAndInstallAsync(
                msg => Dispatcher.Invoke(() => _vbCableInstallStatus = msg),
                _service.Audio);

            _vbCableInstallStatus = result.Message;
            _lastAudioEndpointRefresh = DateTime.MinValue;

            if (result.Success && !result.NeedsReboot)
            {
                _service.Audio.RefreshEndpoints();
                _service.NotifyAudioOptionsChanged(syncWindowsEndpoints: true);
                _service.BluetoothAudio.RequestReopenCapture();
                var snap = _service.GetStateSnapshot();
                if (snap.IsConnected && snap.ConnectionType == Ds4ConnectionType.Bluetooth && ActiveConfig.Ds4BluetoothAudioEnabled)
                {
                    _ = Task.Run(() => _service.Audio.SetVirtualCablePlaybackAsDefault());
                }
            }

            if (result.NeedsReboot || !result.Success)
            {
                System.Windows.MessageBox.Show(
                    result.Message,
                    "DS Hub",
                    MessageBoxButton.OK,
                    result.Success ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
        }
        finally
        {
            _vbCableInstalling = false;
            _lastAudioEndpointRefresh = DateTime.MinValue;
            var curState = _service.GetStateSnapshot();
            var curAudio = _service.Audio.GetCachedSnapshot();
            UpdateAudioDriverGateUi(in curState, in curAudio);
        }
    }

    private void OpenWinSoundBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!_service.IsAudioAvailableForActiveSlot) return;
        ControllerAudioManager.OpenWindowsSoundSettings();
    }

    private void TestAuxBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!_service.IsAudioAvailableForActiveSlot) return;
        _service.PlayAuxTestSound();
    }

    private void Ds4BtAudioToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi || !_service.IsAudioAvailableForActiveSlot) return;
        ActiveConfig.Ds4BluetoothAudioEnabled = Ds4BtAudioToggle.IsChecked == true;
        _service.NotifyAudioOptionsChanged();
        _settings.Save();
    }

    private void ToggleMicMuteBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!_service.IsAudioAvailableForActiveSlot) return;
        _service.SetMicMuted(!ActiveConfig.MicMuted);
        UpdateMicMuteButtonUi();
        _settings.Save();
    }

    private void MicListenBackToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi || !_service.IsAudioAvailableForActiveSlot) return;
        bool enable = MicListenBackToggle.IsChecked == true;
        _service.Audio.IsListenBackEnabled = enable;
        _service.NotifyAudioOptionsChanged();
        if (enable && !_service.BluetoothMic.IsActive)
            Task.Run(() => _service.Audio.StartMicMonitor());
    }

    private void AudioVolumeSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoadingUi || !_service.IsAudioAvailableForActiveSlot) return;
        var cfg = ActiveConfig;
        cfg.HeadphoneVolume = (int)Math.Round(AuxVolSlider.Value);
        cfg.SpeakerVolume = (int)Math.Round(SpeakerVolSlider.Value);
        cfg.MicVolume = (int)Math.Round(MicVolSlider.Value);
        AuxVolText.Text = $"%{cfg.HeadphoneVolume}";
        SpeakerVolText.Text = $"%{cfg.SpeakerVolume}";
        MicVolText.Text = $"%{cfg.MicVolume}";
        _service.NotifyAudioOptionsChanged(syncWindowsEndpoints: true);
        _settings.Save();
    }

    private void AudioRouting_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi || !_service.IsAudioAvailableForActiveSlot) return;
        if (sender is System.Windows.Controls.RadioButton rb && rb.Tag is string tag)
        {
            if (rb.GroupName == "AudioOutPath" && Enum.TryParse<ControllerAudioOutputPath>(tag, out var path))
                ActiveConfig.AudioOutputPath = path;
            else if (rb.GroupName == "AudioMicSrc" && Enum.TryParse<ControllerMicSource>(tag, out var src))
                ActiveConfig.MicSource = src;

            _service.NotifyAudioOptionsChanged();
            _settings.Save();
        }
    }

    private void AudioDspToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi || !_service.IsAudioAvailableForActiveSlot) return;
        ActiveConfig.MicEchoCancel = MicEchoCancelToggle.IsChecked == true;
        ActiveConfig.MicNoiseCancel = MicNoiseCancelToggle.IsChecked == true;
        _service.NotifyAudioOptionsChanged();
        _settings.Save();
    }

    private void AudioAutoToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi || !_service.IsAudioAvailableForActiveSlot) return;
        _settings.AutoSwitchAudioOnConnect = AutoSwitchConnectToggle.IsChecked == true;
        _settings.AutoSwitchAudioOnJackInsert = AutoSwitchJackToggle.IsChecked == true;
        _settings.AutoRestoreAudioOnDisconnect = AutoRestoreAudioToggle.IsChecked == true;
        _settings.Save();
    }

    private void SelectTriggerRadio(bool isLeft, AdaptiveTriggerMode mode)
    {
        if (isLeft)
        {
            L2Off.IsChecked = mode == AdaptiveTriggerMode.Off;
            L2Resistance.IsChecked = mode == AdaptiveTriggerMode.Resistance;
            L2Weapon.IsChecked = mode == AdaptiveTriggerMode.Weapon;
            L2Vibration.IsChecked = mode == AdaptiveTriggerMode.Vibration;
            L2Bow.IsChecked = mode == AdaptiveTriggerMode.Bow;
        }
        else
        {
            R2Off.IsChecked = mode == AdaptiveTriggerMode.Off;
            R2Resistance.IsChecked = mode == AdaptiveTriggerMode.Resistance;
            R2Weapon.IsChecked = mode == AdaptiveTriggerMode.Weapon;
            R2Vibration.IsChecked = mode == AdaptiveTriggerMode.Vibration;
            R2Bow.IsChecked = mode == AdaptiveTriggerMode.Bow;
        }
    }

    private void SelectPlayerLedRadio(int count)
    {
        PLedCnt0.IsChecked = count <= 0;
        PLedCnt1.IsChecked = count == 1;
        PLedCnt2.IsChecked = count == 2;
        PLedCnt3.IsChecked = count == 3;
        PLedCnt4.IsChecked = count == 4;
        PLedCnt5.IsChecked = count >= 5;
    }

    private void UpdatePlayerLedPreview(int count)
    {
        byte mask = count switch
        {
            1 => 0x04,
            2 => 0x0A,
            3 => 0x15,
            4 => 0x1B,
            >= 5 => 0x1F,
            _ => 0x00
        };
        var onBrush = new SolidColorBrush(WpfColor.FromRgb(0xF8, 0xFA, 0xFC));
        var offBrush = new SolidColorBrush(WpfColor.FromRgb(0x33, 0x41, 0x55));
        PLed0.Fill = (mask & 0x01) != 0 ? onBrush : offBrush;
        PLed1.Fill = (mask & 0x02) != 0 ? onBrush : offBrush;
        PLed2.Fill = (mask & 0x04) != 0 ? onBrush : offBrush;
        PLed3.Fill = (mask & 0x08) != 0 ? onBrush : offBrush;
        PLed4.Fill = (mask & 0x10) != 0 ? onBrush : offBrush;
    }

    private void Ds5TriggerMode_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        if (sender is System.Windows.Controls.RadioButton rb && rb.Tag is string tag &&
            Enum.TryParse<AdaptiveTriggerMode>(tag, out var mode))
        {
            if (rb.GroupName == "L2Mode") ActiveConfig.LeftTriggerMode = mode;
            else if (rb.GroupName == "R2Mode") ActiveConfig.RightTriggerMode = mode;
            _service.NotifyDualSenseOptionsChanged();
            _settings.Save();
        }
    }

    private void Ds5TriggerStrength_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoadingUi) return;
        var cfg = ActiveConfig;
        cfg.LeftTriggerStrength = (int)Math.Round(L2StrengthSlider.Value);
        cfg.RightTriggerStrength = (int)Math.Round(R2StrengthSlider.Value);
        L2StrengthText.Text = AppLocalization.F("Ds5_Strength", cfg.LeftTriggerStrength);
        R2StrengthText.Text = AppLocalization.F("Ds5_Strength", cfg.RightTriggerStrength);
        _service.NotifyDualSenseOptionsChanged();
        _settings.Save();
    }

    private void SyncTriggersBtn_Click(object sender, RoutedEventArgs e)
    {
        _isLoadingUi = true;
        var cfg = ActiveConfig;
        cfg.RightTriggerMode = cfg.LeftTriggerMode;
        cfg.RightTriggerStrength = cfg.LeftTriggerStrength;
        SelectTriggerRadio(isLeft: false, cfg.RightTriggerMode);
        R2StrengthSlider.Value = cfg.RightTriggerStrength;
        R2StrengthText.Text = $"Güç: %{cfg.RightTriggerStrength}";
        _isLoadingUi = false;
        _service.NotifyDualSenseOptionsChanged();
        _settings.Save();
    }

    private void ResetTriggersBtn_Click(object sender, RoutedEventArgs e)
    {
        _isLoadingUi = true;
        ActiveConfig.LeftTriggerMode = AdaptiveTriggerMode.Off;
        ActiveConfig.RightTriggerMode = AdaptiveTriggerMode.Off;
        SelectTriggerRadio(isLeft: true, AdaptiveTriggerMode.Off);
        SelectTriggerRadio(isLeft: false, AdaptiveTriggerMode.Off);
        _isLoadingUi = false;
        _service.NotifyDualSenseOptionsChanged();
        _settings.Save();
    }

    private void Ds5Led_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        if (sender is System.Windows.Controls.RadioButton rb && rb.Tag is string tag)
        {
            if (rb.GroupName == "PLedCount" && int.TryParse(tag, out int cnt))
            {
                ActiveConfig.PlayerLedCount = cnt;
                UpdatePlayerLedPreview(cnt);
            }
            else if (rb.GroupName == "PLedBright" && Enum.TryParse<DualSenseLedBrightness>(tag, out var br))
            {
                ActiveConfig.PlayerLedBrightness = br;
            }
            else if (rb.GroupName == "MuteLed" && Enum.TryParse<DualSenseMuteLedMode>(tag, out var ml))
            {
                ActiveConfig.MuteLedMode = ml;
            }
            _service.NotifyDualSenseOptionsChanged();
            _settings.Save();
        }
    }

    private void Ds5RumbleMode_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        ActiveConfig.DualSenseRumbleMode = Ds5RumbleLegacy.IsChecked == true
            ? DualSenseRumbleMode.Legacy
            : DualSenseRumbleMode.Accurate;
        _service.NotifyDualSenseOptionsChanged();
        _settings.Save();
    }

    private void StartStopBtn_Click(object sender, RoutedEventArgs e) => ToggleRunning();

    private void RenderProfiles()
    {
        if (ProfilesWrapPanel == null) return;
        ProfilesWrapPanel.Children.Clear();
        var pillStyle = (Style)FindResource("PillOptionRadio");
        var all = _settings.GetAllProfiles();
        string activeId = ActiveConfig.ActiveProfileId;
        ControllerProfile? active = all.FirstOrDefault(p => string.Equals(p.Id, activeId, StringComparison.OrdinalIgnoreCase))
                                    ?? all.FirstOrDefault();

        bool prevLoading = _isLoadingUi;
        _isLoadingUi = true;
        foreach (var profile in all)
        {
            bool isSelected = active != null && profile.Id == active.Id;
            var rb = new System.Windows.Controls.RadioButton
            {
                Style = pillStyle,
                GroupName = "ControllerProfiles",
                Content = profile.Name,
                Tag = profile.Id,
                IsChecked = isSelected,
                ToolTip = string.IsNullOrWhiteSpace(profile.Description) ? profile.Name : profile.Description
            };
            rb.Checked += ProfileRadio_Checked;
            ProfilesWrapPanel.Children.Add(rb);
        }
        _isLoadingUi = prevLoading;

        if (active != null)
        {
            ActiveProfileText.Text = active.Name;
            string modeStr = active.OutputMode == VirtualOutputMode.Xbox360 ? "Xbox 360" : "DS4";
            string descPrefix = string.IsNullOrWhiteSpace(active.Description) ? modeStr : active.Description;
            ProfileSummaryText.Text = $"{descPrefix} • Ölü Bölge %{active.LeftDeadzone} • Titreşim %{active.RumbleStrength}";
            DeleteProfileBtn.IsEnabled = !active.IsBuiltIn;
            if (!active.IsBuiltIn)
                ProfileNameBox.Text = active.Name;
        }
        else
        {
            ActiveProfileText.Text = "Özel";
            DeleteProfileBtn.IsEnabled = false;
        }
    }

    private void ProfileRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        if (sender is not System.Windows.Controls.RadioButton rb || rb.Tag is not string profileId) return;

        var profile = _settings.GetAllProfiles().FirstOrDefault(p => p.Id == profileId);
        if (profile == null) return;

        _settings.ApplyProfile(profile, _service.SelectedSlotIndex);
        _settings.Save();

        _isLoadingUi = true;
        LoadSettingsIntoUi();
        _isLoadingUi = false;

        _service.ApplyOutputMode(ActiveConfig.OutputMode);
        _service.NotifyLightbarChanged();
        _service.NotifyDualSenseOptionsChanged();
    }

    private void SaveProfileBtn_Click(object sender, RoutedEventArgs e)
    {
        string rawName = ProfileNameBox.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(rawName))
            rawName = $"Özel {_settings.CustomProfiles.Count + 1}";

        bool clashesBuiltIn = ControllerProfile.CreateBuiltInProfiles()
            .Any(b => string.Equals(b.Name, rawName, StringComparison.OrdinalIgnoreCase));
        if (clashesBuiltIn)
            rawName += " (Özel)";

        var existing = _settings.CustomProfiles.FirstOrDefault(p =>
            string.Equals(p.Name, rawName, StringComparison.OrdinalIgnoreCase));

        int slotIdx = _service.SelectedSlotIndex;
        if (existing != null)
        {
            var updated = _settings.CaptureCurrentAsProfile(existing.Id, rawName, slotIdx);
            int idx = _settings.CustomProfiles.IndexOf(existing);
            _settings.CustomProfiles[idx] = updated;
            ActiveConfig.ActiveProfileId = updated.Id;
        }
        else
        {
            string newId = "custom_" + Guid.NewGuid().ToString("N")[..8];
            var created = _settings.CaptureCurrentAsProfile(newId, rawName, slotIdx);
            _settings.CustomProfiles.Add(created);
            ActiveConfig.ActiveProfileId = created.Id;
        }

        _settings.Save();
        RenderProfiles();
    }

    private void DeleteProfileBtn_Click(object sender, RoutedEventArgs e)
    {
        var existing = _settings.CustomProfiles.FirstOrDefault(p =>
            string.Equals(p.Id, ActiveConfig.ActiveProfileId, StringComparison.OrdinalIgnoreCase));
        if (existing == null) return;

        var confirm = System.Windows.MessageBox.Show(
            AppLocalization.F("Ctrl_DeleteConfirm", existing.Name),
            "DS Hub",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        _settings.CustomProfiles.Remove(existing);
        ActiveConfig.ActiveProfileId = "builtin_default";
        ProfileNameBox.Text = string.Empty;
        _settings.Save();
        RenderProfiles();
    }

    private void OutputMode_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        var mode = ModeDs4Radio.IsChecked == true ? VirtualOutputMode.DualShock4 : VirtualOutputMode.Xbox360;
        _service.ApplyOutputMode(mode);
        _settings.Save();
    }

    private void ColorPalette_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateColorPaletteVisuals();
    }

    private void ColorSvArea_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _draggingSv = true;
        ColorSvArea.CaptureMouse();
        UpdateSvFromPoint(e.GetPosition(ColorSvArea));
    }

    private void ColorSvArea_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_draggingSv) return;
        UpdateSvFromPoint(e.GetPosition(ColorSvArea));
    }

    private void ColorSvArea_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (!_draggingSv) return;
        _draggingSv = false;
        ColorSvArea.ReleaseMouseCapture();
        UpdateSvFromPoint(e.GetPosition(ColorSvArea), commitToRecent: true);
    }

    private void UpdateSvFromPoint(System.Windows.Point pt, bool commitToRecent = false)
    {
        if (ColorSvArea.ActualWidth <= 0 || ColorSvArea.ActualHeight <= 0) return;
        _paletteSat = Math.Clamp(pt.X / ColorSvArea.ActualWidth, 0.0, 1.0);
        _paletteVal = 1.0 - Math.Clamp(pt.Y / ColorSvArea.ActualHeight, 0.0, 1.0);
        ApplyPaletteColor(commitToRecent);
    }

    private void ColorHueBar_MouseDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _draggingHue = true;
        ColorHueBar.CaptureMouse();
        UpdateHueFromPoint(e.GetPosition(ColorHueBar));
    }

    private void ColorHueBar_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_draggingHue) return;
        UpdateHueFromPoint(e.GetPosition(ColorHueBar));
    }

    private void ColorHueBar_MouseUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (!_draggingHue) return;
        _draggingHue = false;
        ColorHueBar.ReleaseMouseCapture();
        UpdateHueFromPoint(e.GetPosition(ColorHueBar), commitToRecent: true);
    }

    private void UpdateHueFromPoint(System.Windows.Point pt, bool commitToRecent = false)
    {
        if (ColorHueBar.ActualWidth <= 0) return;
        _paletteHue = Math.Clamp(pt.X / ColorHueBar.ActualWidth, 0.0, 1.0) * 360.0;
        if (_paletteVal < 0.05) _paletteVal = 1.0;
        if (_paletteSat < 0.05) _paletteSat = 1.0;
        ApplyPaletteColor(commitToRecent);
    }

    private void RecentColor_Click(object sender, RoutedEventArgs e)
    {
        if (sender is System.Windows.Controls.Button btn && btn.Tag is string tag)
        {
            var parts = tag.Split(',');
            if (parts.Length == 3 &&
                byte.TryParse(parts[0], out byte r) &&
                byte.TryParse(parts[1], out byte g) &&
                byte.TryParse(parts[2], out byte b))
            {
                _isLoadingUi = true;
                BatteryColorToggle.IsChecked = false;
                ActiveConfig.LightbarBatteryMode = false;
                _isLoadingUi = false;

                RgbToHsv(r, g, b, out _paletteHue, out _paletteSat, out _paletteVal);
                ActiveConfig.LightbarR = r;
                ActiveConfig.LightbarG = g;
                ActiveConfig.LightbarB = b;
                if (ActiveConfig.LightbarBrightness == 0)
                {
                    ActiveConfig.LightbarBrightness = 85;
                    _isLoadingUi = true;
                    SliderBrightness.Value = 85;
                    _isLoadingUi = false;
                }
                _settings.AddRecentLightbarColor(r, g, b);

                RenderRecentColors();
                UpdateColorPaletteVisuals();
                UpdateLightbarPreview(100, false);
                _service.NotifyLightbarChanged();
                _settings.Save();
            }
        }
    }

    private void LightbarOffBtn_Click(object sender, RoutedEventArgs e)
    {
        _isLoadingUi = true;
        BatteryColorToggle.IsChecked = false;
        ActiveConfig.LightbarBatteryMode = false;
        ActiveConfig.LightbarBrightness = 0;
        SliderBrightness.Value = 0;
        if (ActiveConfig.LightbarR == 0 && ActiveConfig.LightbarG == 0 && ActiveConfig.LightbarB == 0)
        {
            ActiveConfig.LightbarR = 79;
            ActiveConfig.LightbarG = 140;
            ActiveConfig.LightbarB = 255;
            RgbToHsv(79, 140, 255, out _paletteHue, out _paletteSat, out _paletteVal);
        }
        _isLoadingUi = false;

        UpdateColorPaletteVisuals();
        var snap = _service.GetStateSnapshot();
        UpdateLightbarPreview(snap.IsConnected ? snap.BatteryPercent : 100, snap.IsCharging);
        _service.NotifyLightbarChanged();
        _settings.Save();
    }

    private void LightbarBrightness_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoadingUi) return;
        int bright = (int)Math.Round(SliderBrightness.Value);
        ActiveConfig.LightbarBrightness = bright;
        if (bright > 0 && !ActiveConfig.LightbarBatteryMode &&
            ActiveConfig.LightbarR == 0 && ActiveConfig.LightbarG == 0 && ActiveConfig.LightbarB == 0)
        {
            ActiveConfig.LightbarR = 79;
            ActiveConfig.LightbarG = 140;
            ActiveConfig.LightbarB = 255;
            RgbToHsv(79, 140, 255, out _paletteHue, out _paletteSat, out _paletteVal);
            UpdateColorPaletteVisuals();
        }
        var snap = _service.GetStateSnapshot();
        UpdateLightbarPreview(snap.IsConnected ? snap.BatteryPercent : 100, snap.IsCharging);
        _service.NotifyLightbarChanged();
        _settings.Save();
    }

    private void BatteryColorToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        ActiveConfig.LightbarBatteryMode = BatteryColorToggle.IsChecked == true;
        var snap = _service.GetStateSnapshot();
        UpdateLightbarPreview(snap.IsConnected ? snap.BatteryPercent : 100, snap.IsCharging);
        _service.NotifyLightbarChanged();
        _settings.Save();
    }

    private void RumbleSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoadingUi) return;
        ActiveConfig.RumbleStrength = (int)Math.Round(RumbleSlider.Value);
        _settings.Save();
    }

    private void TestLightRumble_Click(object sender, RoutedEventArgs e) => _service.TriggerRumbleTest(heavy: false);
    private void TestHeavyRumble_Click(object sender, RoutedEventArgs e) => _service.TriggerRumbleTest(heavy: true);

    private void TouchpadToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        ActiveConfig.TouchpadMouseEnabled = TouchpadMouseToggle.IsChecked == true;
        ActiveConfig.TouchpadTapToClick = TouchpadTapToggle.IsChecked == true;
        _settings.Save();
    }

    private void TouchpadSens_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoadingUi) return;
        ActiveConfig.TouchpadSensitivity = Math.Round(TouchpadSensSlider.Value, 1);
        TouchpadSensText.Text = $"{ActiveConfig.TouchpadSensitivity:0.0}x";
        _settings.Save();
    }

    private void DeadzoneSlider_Changed(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_isLoadingUi) return;
        ActiveConfig.LeftDeadzone = (int)Math.Round(LeftDzSlider.Value);
        ActiveConfig.RightDeadzone = (int)Math.Round(RightDzSlider.Value);
        UpdateDeadzoneVisuals();
        _settings.Save();
    }

    private void AppSettingToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _settings.MinimizeToTray = MinimizeToTrayToggle.IsChecked == true;
        _settings.StartMinimized = StartMinimizedToggle.IsChecked == true;
        _settings.Save();
    }

    private void StartupToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (_isLoadingUi) return;
        _settings.RunAtStartup = RunAtStartupToggle.IsChecked == true;
        StartupManager.SetEnabled(_settings.RunAtStartup);
        _settings.Save();
    }

    private async void InstallVigemBtn_Click(object sender, RoutedEventArgs e)
    {
        InstallVigemBtn.IsEnabled = false;
        InstallVigemBtn.Content = "Kuruluyor...";
        try
        {
            var res = await DriverBootstrapManager.InstallDriversAsync(
                installVigem: true,
                installVbCable: false,
                reportProgress: msg => Dispatcher.Invoke(() => DriverStatusText.Text = msg));

            if (res.VigemInstalled)
            {
                _service.TryReinitializeVigemDriver();
            }

            DriverStatusText.Text = _service.DriverStatusMessage;
            DriverStatusText.Foreground = _service.IsDriverAvailable
                ? (WpfBrush)FindResource("SuccessBrush")
                : (WpfBrush)FindResource("DangerBrush");
            InstallVigemBtn.Visibility = _service.IsDriverAvailable ? Visibility.Collapsed : Visibility.Visible;

            if (!_service.IsDriverAvailable)
            {
                System.Windows.MessageBox.Show(
                    res.Message,
                    "DS Hub",
                    MessageBoxButton.OK,
                    res.NeedsReboot ? MessageBoxImage.Information : MessageBoxImage.Warning);
            }
        }
        finally
        {
            InstallVigemBtn.IsEnabled = true;
            InstallVigemBtn.Content = "ViGEmBus Kur";
        }
    }

    private void DisconnectBtBtn_Click(object sender, RoutedEventArgs e)
    {
        _service.DisconnectBluetoothController();
    }

    private void InstallActionBtn_Click(object sender, RoutedEventArgs e)
    {
        if (AppInstaller.IsRunningFromInstallDir())
        {
            if (AppInstaller.CreateDesktopShortcutOnly(out string err))
            {
                System.Windows.MessageBox.Show(
                    AppLocalization.T("Set_ShortcutOk"),
                    "DS Hub",
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            else
            {
                System.Windows.MessageBox.Show(
                    AppLocalization.F("Set_ShortcutErr", err),
                    "DS Hub",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
            }
            return;
        }

        var dlg = new InstallWindow(_settings) { Owner = this };
        dlg.ShowDialog();
        if (dlg.Choice == InstallDialogChoice.InstalledAndLaunched)
        {
            ExitApplication();
        }
        else
        {
            UpdateInstallStatusUi();
        }
    }

    private void FullExitBtn_Click(object sender, RoutedEventArgs e) => ExitApplication();

    private void BeginStartupUpdateCheck()
    {
        if (_updateCheckStarted) return;
        _updateCheckStarted = true;

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(1500);
                var update = await AppUpdater.CheckForUpdateAsync();
                if (update == null) return;

                await Dispatcher.InvokeAsync(() =>
                {
                    if (_allowClose || !IsLoaded) return;
                    var dlg = new UpdateWindow(update) { Owner = this };
                    dlg.ShowDialog();
                    if (dlg.UpdateLaunched)
                    {
                        ExitApplication();
                    }
                });
            }
            catch { }
        });
    }

    private void Window_Closing(object? sender, CancelEventArgs e)
    {
        if (!_allowClose && _settings.MinimizeToTray)
        {
            e.Cancel = true;
            _service.Audio.IsListenBackEnabled = false;
            if (MicListenBackToggle != null) MicListenBackToggle.IsChecked = false;
            _service.Audio.StopMicMonitor();
            if (_service.BluetoothMic.IsActive)
                _service.NotifyAudioOptionsChanged();
            Hide();
            return;
        }
        if (!_allowClose)
        {
            ExitApplication();
        }
    }

    #endregion

    #region Windows 11 Dark Title Bar

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private void EnableWindows11DarkTitleBar()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int useDark = 1;
            DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int)); // DWMWA_USE_IMMERSIVE_DARK_MODE
            int cornerPref = 2; // DWMWCP_ROUND
            DwmSetWindowAttribute(hwnd, 33, ref cornerPref, sizeof(int));
        }
        catch { }
    }

    #endregion
}
