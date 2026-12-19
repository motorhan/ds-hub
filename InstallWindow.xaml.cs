using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using DS4Hub.Core;

namespace DS4Hub;

public enum InstallDialogChoice
{
    Cancel,
    InstalledAndLaunched,
    RunPortable
}

public partial class InstallWindow : Window
{
    public InstallDialogChoice Choice { get; private set; } = InstallDialogChoice.Cancel;

    public InstallWindow()
    {
        InitializeComponent();
        SourceInitialized += (_, _) => EnableWindows11DarkTitleBar();

        if (AppInstaller.IsInstalled())
        {
            TitleText.Text = "DS Hub Güncelleme";
            InstallBtn.Content = "Güncelle ve Kur";
        }
    }

    private void InstallBtn_Click(object sender, RoutedEventArgs e)
    {
        InstallBtn.IsEnabled = false;
        RunPortableBtn.IsEnabled = false;
        InstallBtn.Content = "Kuruluyor...";
        StatusText.Visibility = Visibility.Collapsed;

        bool desktop = DesktopShortcutToggle.IsChecked == true;
        bool startMenu = StartMenuToggle.IsChecked == true;
        bool startup = StartupToggle.IsChecked == true;

        bool ok = AppInstaller.InstallToC(desktop, startMenu, startup, out string error);
        if (ok)
        {
            AppInstaller.LaunchInstalledApp();
            Choice = InstallDialogChoice.InstalledAndLaunched;
            DialogResult = true;
            Close();
        }
        else
        {
            StatusText.Text = string.IsNullOrEmpty(error) ? "Kurulum tamamlanamadı." : error;
            StatusText.Visibility = Visibility.Visible;
            InstallBtn.IsEnabled = true;
            RunPortableBtn.IsEnabled = true;
            InstallBtn.Content = AppInstaller.IsInstalled() ? "Güncelle ve Kur" : @"C:\DS Hub'a Kur";
        }
    }

    private void RunPortableBtn_Click(object sender, RoutedEventArgs e)
    {
        Choice = InstallDialogChoice.RunPortable;
        DialogResult = true;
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
