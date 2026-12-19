using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using DS4Hub.Core;
using WpfBrush = System.Windows.Media.Brush;
using WpfColor = System.Windows.Media.Color;

namespace DS4Hub;

public partial class DriverSetupWindow : Window
{
    private DriverStatusSnapshot _status;
    private bool _isInstalling;

    public DriverSetupWindow(DriverStatusSnapshot initialStatus)
    {
        InitializeComponent();
        _status = initialStatus;
        SourceInitialized += (_, _) => EnableWindows11DarkTitleBar();
        UpdateBadges(_status, installing: true);
        Loaded += async (_, _) => await RunInstallAsync();
    }

    private async Task RunInstallAsync()
    {
        if (_isInstalling) return;
        _isInstalling = true;
        SkipBtn.IsEnabled = false;
        RetryBtn.Visibility = Visibility.Collapsed;

        _status = DriverBootstrapManager.CheckStatus();
        UpdateBadges(_status, installing: true);

        if (_status.AllInstalled)
        {
            ProgressText.Text = AppLocalization.T("Drv_AllReady");
            ProgressText.Foreground = (WpfBrush)FindResource("SuccessBrush");
            await Task.Delay(450);
            DialogResult = true;
            Close();
            return;
        }

        var result = await DriverBootstrapManager.InstallDriversAsync(
            installVigem: !_status.VigemInstalled,
            installVbCable: !_status.VbCableInstalled,
            reportProgress: msg => Dispatcher.Invoke(() =>
            {
                ProgressText.Text = msg;
                ProgressText.Foreground = (WpfBrush)FindResource("AccentBrush");
            }));

        _status = new DriverStatusSnapshot(result.VigemInstalled, result.VbCableInstalled);
        _isInstalling = false;
        UpdateBadges(_status, installing: false);

        if (result.AllInstalled && !result.NeedsReboot)
        {
            ProgressText.Text = AppLocalization.T("Drv_AllReady");
            ProgressText.Foreground = (WpfBrush)FindResource("SuccessBrush");
            await Task.Delay(750);
            DialogResult = true;
            Close();
            return;
        }

        ProgressText.Text = result.Message;
        ProgressText.Foreground = (WpfBrush)FindResource(result.NeedsReboot ? "WarningBrush" : "DangerBrush");
        SkipBtn.Content = AppLocalization.T(result.NeedsReboot ? "Drv_Continue" : "Drv_Skip");
        SkipBtn.IsEnabled = true;
        RetryBtn.Visibility = result.AllInstalled ? Visibility.Collapsed : Visibility.Visible;
    }

    private void UpdateBadges(DriverStatusSnapshot s, bool installing)
    {
        SetBadge(VigemBadge, VigemBadgeText, s.VigemInstalled, installing);
        SetBadge(VbCableBadge, VbCableBadgeText, s.VbCableInstalled, installing);
    }

    private void SetBadge(System.Windows.Controls.Border badge, System.Windows.Controls.TextBlock text, bool installed, bool installing)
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
        else
        {
            badge.Background = new SolidColorBrush(WpfColor.FromArgb(0x22, 0xF5, 0x9E, 0x0B));
            text.Text = AppLocalization.T("Drv_NotInstalled");
            text.Foreground = (WpfBrush)FindResource("WarningBrush");
        }
    }

    private async void RetryBtn_Click(object sender, RoutedEventArgs e)
    {
        await RunInstallAsync();
    }

    private void SkipBtn_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    private void EnableWindows11DarkTitleBar()
    {
        try
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            int useDark = 1;
            DwmSetWindowAttribute(hwnd, 20, ref useDark, sizeof(int));
            int cornerPref = 2;
            DwmSetWindowAttribute(hwnd, 33, ref cornerPref, sizeof(int));
        }
        catch { }
    }
}
