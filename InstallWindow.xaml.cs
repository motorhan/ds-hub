using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using DS4Hub.Core;
using DS4Hub.Models;

namespace DS4Hub;

public enum InstallDialogChoice
{
    Cancel,
    InstalledAndLaunched,
    RunPortable
}

public partial class InstallWindow : Window
{
    private readonly AppSettings _settings;
    private bool _loadingLang = true;

    public InstallDialogChoice Choice { get; private set; } = InstallDialogChoice.Cancel;
    public string SelectedLanguage => _settings.Language;

    public InstallWindow(AppSettings? settings = null)
    {
        _settings = settings ?? AppSettings.Load();
        AppLocalization.ApplyLanguage(_settings.Language);

        InitializeComponent();
        SourceInitialized += (_, _) => EnableWindows11DarkTitleBar();

        SelectLangRadio(_settings.Language);
        _loadingLang = false;
        RefreshDynamicTitles();
    }

    private void SelectLangRadio(string lang)
    {
        string code = AppLocalization.NormalizeLanguage(lang);
        LangTrRadio.IsChecked = code == "tr";
        LangEnRadio.IsChecked = code == "en";
        LangDeRadio.IsChecked = code == "de";
        LangEsRadio.IsChecked = code == "es";
        LangJaRadio.IsChecked = code == "ja";
    }

    private void RefreshDynamicTitles()
    {
        bool installed = AppInstaller.IsInstalled();
        TitleText.Text = AppLocalization.T(installed ? "Install_UpdateTitle" : "Install_Title");
        InstallBtn.Content = AppLocalization.T(installed ? "Install_BtnUpdate" : "Install_BtnInstall");
    }

    private void LangRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (_loadingLang) return;
        if (sender is System.Windows.Controls.RadioButton rb && rb.Tag is string code)
        {
            _settings.Language = AppLocalization.NormalizeLanguage(code);
            AppLocalization.ApplyLanguage(_settings.Language);
            _settings.Save();
            RefreshDynamicTitles();
        }
    }

    private void InstallBtn_Click(object sender, RoutedEventArgs e)
    {
        _settings.Save();

        InstallBtn.IsEnabled = false;
        RunPortableBtn.IsEnabled = false;
        InstallBtn.Content = AppLocalization.T("Install_Installing");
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
            StatusText.Text = string.IsNullOrEmpty(error) ? AppLocalization.T("Install_Failed") : error;
            StatusText.Visibility = Visibility.Visible;
            InstallBtn.IsEnabled = true;
            RunPortableBtn.IsEnabled = true;
            RefreshDynamicTitles();
        }
    }

    private void RunPortableBtn_Click(object sender, RoutedEventArgs e)
    {
        _settings.Save();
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
