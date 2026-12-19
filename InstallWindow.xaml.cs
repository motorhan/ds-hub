using System.Windows;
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
        SourceInitialized += (_, _) => WindowChrome11.ApplyDarkTitleBar(this);

        SelectLangRadio(_settings.Language);
        _loadingLang = false;
        RefreshDynamicTitles();
        StartupToggle.IsChecked = _settings.RunAtStartup || StartupToggle.IsChecked == true;

        // Closing mid-install would kill the window the elevated worker reports back to
        Closing += (_, args) => { if (_installing) args.Cancel = true; };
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

    private bool _installing;

    private async void InstallBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_installing) return;
        _installing = true;

        bool desktop = DesktopShortcutToggle.IsChecked == true;
        bool startMenu = StartMenuToggle.IsChecked == true;
        bool startup = StartupToggle.IsChecked == true;

        // Persist the choices (incl. "run at startup") before installing
        _settings.RunAtStartup = startup;
        _settings.Save();

        InstallBtn.IsEnabled = false;
        RunPortableBtn.IsEnabled = false;
        SetLangRadiosEnabled(false);
        InstallBtn.Content = AppLocalization.T("Install_Installing");
        StatusText.Visibility = Visibility.Collapsed;

        try
        {
            // Copy, process shutdown and the UAC worker wait can take ~30 s: keep the window responsive
            var (ok, error) = await RunOnStaThread(() =>
            {
                bool success = AppInstaller.InstallToC(desktop, startMenu, startup, out string err);
                return (success, err);
            });

            if (ok)
            {
                AppInstaller.LaunchInstalledApp();
                Choice = InstallDialogChoice.InstalledAndLaunched;
                // Clear _installing BEFORE setting DialogResult, otherwise the Closing guard cancels it
                _installing = false;
                DialogResult = true;
                return;
            }

            StatusText.Text = string.IsNullOrEmpty(error) ? AppLocalization.T("Install_Failed") : error;
        }
        catch (Exception ex)
        {
            StatusText.Text = ex.Message;
        }
        finally
        {
            _installing = false;
        }

        StatusText.Visibility = Visibility.Visible;
        InstallBtn.IsEnabled = true;
        RunPortableBtn.IsEnabled = true;
        SetLangRadiosEnabled(true);
        RefreshDynamicTitles();
    }

    private void SetLangRadiosEnabled(bool enabled)
    {
        LangTrRadio.IsEnabled = enabled;
        LangEnRadio.IsEnabled = enabled;
        LangDeRadio.IsEnabled = enabled;
        LangEsRadio.IsEnabled = enabled;
        LangJaRadio.IsEnabled = enabled;
    }

    /// <summary>Shell link creation (IShellLink COM) needs an STA thread; the UI thread must stay free.</summary>
    private static Task<T> RunOnStaThread<T>(Func<T> work)
    {
        var tcs = new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() =>
        {
            try { tcs.SetResult(work()); }
            catch (Exception ex) { tcs.SetException(ex); }
        })
        { IsBackground = true, Name = "DSHub-Install" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        return tcs.Task;
    }

    private void RunPortableBtn_Click(object sender, RoutedEventArgs e)
    {
        _settings.Save();
        Choice = InstallDialogChoice.RunPortable;
        DialogResult = true;
        Close();
    }

}
