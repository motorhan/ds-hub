using System.Windows;
using DS4Hub.Core;
using WpfBrush = System.Windows.Media.Brush;

namespace DS4Hub;

public partial class DriverSetupWindow : Window
{
    private DriverStatusSnapshot _status;
    private bool _isInstalling;
    private bool _isClosed;
    private readonly CancellationTokenSource _cts = new();

    /// <summary>True when ViGEmBus (the only required driver) is installed when the window closes.</summary>
    public bool VigemReady => _status.VigemInstalled;

    public DriverSetupWindow(DriverStatusSnapshot initialStatus)
    {
        InitializeComponent();
        _status = initialStatus;
        SourceInitialized += (_, _) => WindowChrome11.ApplyDarkTitleBar(this);
        UpdateBadges(_status, installing: true);
        Loaded += async (_, _) => await SafeRunInstallAsync();
        Closing += (_, _) =>
        {
            _isClosed = true;
            try { _cts.Cancel(); } catch { }
        };
        Closed += (_, _) => _cts.Dispose();
    }

    /// <summary>
    /// async-void entry points (Loaded / Retry) must never let an exception escape, and must not touch
    /// the window after it has been closed with X during installation.
    /// </summary>
    private async Task SafeRunInstallAsync()
    {
        try
        {
            await RunInstallAsync();
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (_isClosed) return;
            _isInstalling = false;
            ProgressText.Text = ex.Message;
            ProgressText.Foreground = (WpfBrush)FindResource("DangerBrush");
            SkipBtn.IsEnabled = true;
            RetryBtn.Visibility = Visibility.Visible;
        }
    }

    private void CloseWithResult(bool result)
    {
        if (_isClosed) return;
        _isClosed = true;
        try { DialogResult = result; }
        catch (InvalidOperationException) { }
        Close();
    }

    private async Task RunInstallAsync()
    {
        if (_isInstalling || _isClosed) return;
        _isInstalling = true;
        SkipBtn.IsEnabled = false;
        RetryBtn.Visibility = Visibility.Collapsed;

        // Driver detection touches ViGEm + WASAPI: keep it off the UI thread
        _status = await Task.Run(DriverBootstrapManager.CheckStatus, _cts.Token);
        if (_isClosed) return;
        UpdateBadges(_status, installing: true);

        if (_status.VigemInstalled)
        {
            _isInstalling = false;
            ShowReadyState();
            return;
        }

        var result = await DriverBootstrapManager.InstallVigemAsync(
            reportProgress: msg => Dispatcher.BeginInvoke(() =>
            {
                if (_isClosed) return;
                ProgressText.Text = msg;
                ProgressText.Foreground = (WpfBrush)FindResource("AccentBrush");
            }),
            ct: _cts.Token);

        _isInstalling = false;
        if (_isClosed) return;

        _status = _status with { VigemInstalled = result.VigemInstalled };
        UpdateBadges(_status, installing: false);

        if (result.VigemInstalled && !result.NeedsReboot)
        {
            ShowReadyState();
            return;
        }

        ProgressText.Text = result.Message;
        ProgressText.Foreground = (WpfBrush)FindResource(result.NeedsReboot ? "WarningBrush" : "DangerBrush");
        SkipBtn.Content = AppLocalization.T(result.NeedsReboot ? "Drv_Continue" : "Drv_Skip");
        SkipBtn.IsEnabled = true;
        RetryBtn.Visibility = result.VigemInstalled ? Visibility.Collapsed : Visibility.Visible;
    }

    /// <summary>
    /// ViGEmBus is ready. If the optional VB-CABLE is missing, stay open so the user can see the hint and
    /// download button; otherwise close automatically.
    /// </summary>
    private async void ShowReadyState()
    {
        try
        {
            UpdateBadges(_status, installing: false);
            ProgressText.Foreground = (WpfBrush)FindResource("SuccessBrush");
            if (_status.VbCableInstalled)
            {
                ProgressText.Text = AppLocalization.T("Drv_AllReady");
                await Task.Delay(650, _cts.Token);
                CloseWithResult(true);
                return;
            }

            ProgressText.Text = AppLocalization.T("Drv_VigemReadyVbOptional");
            SkipBtn.Content = AppLocalization.T("Drv_Continue");
            SkipBtn.IsEnabled = true;
        }
        catch (OperationCanceledException) { }
    }

    private void UpdateBadges(DriverStatusSnapshot s, bool installing)
    {
        SetBadge(VigemBadge, VigemBadgeText, s.VigemInstalled, installing, optional: false);
        SetBadge(VbCableBadge, VbCableBadgeText, s.VbCableInstalled, installing: false, optional: true);
        VbDownloadBtn.Visibility = s.VbCableInstalled ? Visibility.Collapsed : Visibility.Visible;
    }

    private void SetBadge(System.Windows.Controls.Border badge, System.Windows.Controls.TextBlock text, bool installed, bool installing, bool optional)
    {
        if (installed)
        {
            badge.Background = (WpfBrush)FindResource("SuccessSoftBrush");
            text.Text = AppLocalization.T("Drv_Installed");
            text.Foreground = (WpfBrush)FindResource("SuccessBrush");
        }
        else if (installing)
        {
            badge.Background = (WpfBrush)FindResource("AccentSoftBrush");
            text.Text = AppLocalization.T("Drv_Installing");
            text.Foreground = (WpfBrush)FindResource("AccentBrush");
        }
        else if (optional)
        {
            badge.Background = (WpfBrush)FindResource("AccentSoftBrush");
            text.Text = AppLocalization.T("Drv_Optional");
            text.Foreground = (WpfBrush)FindResource("TextSecondary");
        }
        else
        {
            badge.Background = (WpfBrush)FindResource("WarningSoftBrush");
            text.Text = AppLocalization.T("Drv_NotInstalled");
            text.Foreground = (WpfBrush)FindResource("WarningBrush");
        }
    }

    private void VbDownloadBtn_Click(object sender, RoutedEventArgs e)
    {
        if (!VirtualAudioDriverInstaller.OpenOfficialDownloadPage(out string err))
        {
            ProgressText.Text = AppLocalization.F("Vb_PageOpenFailed", VirtualAudioDriverInstaller.OfficialPageUrl, err);
            ProgressText.Foreground = (WpfBrush)FindResource("DangerBrush");
            return;
        }
        ProgressText.Text = AppLocalization.T("Vb_PageOpened");
        ProgressText.Foreground = (WpfBrush)FindResource("AccentBrush");
    }

    private async void RetryBtn_Click(object sender, RoutedEventArgs e)
    {
        await SafeRunInstallAsync();
    }

    private void SkipBtn_Click(object sender, RoutedEventArgs e)
    {
        CloseWithResult(_status.VigemInstalled);
    }
}
