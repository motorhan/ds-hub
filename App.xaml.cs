using System.Threading;
using System.Windows;
using DS4Hub.Core;
using DS4Hub.Models;

namespace DS4Hub;

public partial class App : System.Windows.Application
{
    private static Mutex? _singleInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Self-update apply helper mode (`--apply-update "<targetExe>" [parentPid]`)
        if (e.Args.Length >= 2 && e.Args[0].Equals("--apply-update", StringComparison.OrdinalIgnoreCase))
        {
            int code = AppUpdater.RunApplyUpdateHelper(e.Args);
            Shutdown(code);
            return;
        }

        // Elevated one-shot helper mode for unified offline driver bootstrap (ViGEmBus + VB-CABLE)
        if (e.Args.Length >= 3 && e.Args[0].Equals("--install-drivers", StringComparison.OrdinalIgnoreCase))
        {
            int code = DriverBootstrapManager.RunElevatedInstallHelper(e.Args[1], e.Args[2]);
            Shutdown(code);
            return;
        }

        // Elevated one-shot helper mode for in-app VB-CABLE virtual audio driver installation
        if (e.Args.Length >= 2 && e.Args[0].Equals("--install-vbcable", StringComparison.OrdinalIgnoreCase))
        {
            int code = VirtualAudioDriverInstaller.RunElevatedInstallHelper(e.Args[1]);
            Shutdown(code);
            return;
        }

        // Elevated one-shot helper mode for installing DS Hub to C:\DS Hub
        if (e.Args.Length >= 7 && e.Args[0].Equals("--install-worker", StringComparison.OrdinalIgnoreCase))
        {
            int code = AppInstaller.RunElevatedInstallWorker(e.Args);
            Shutdown(code);
            return;
        }

        // Uninstall mode (invoked from Windows Settings -> Installed Apps)
        if (e.Args.Any(a => a.Equals("--uninstall", StringComparison.OrdinalIgnoreCase)))
        {
            AppInstaller.RunUninstall();
            Shutdown(0);
            return;
        }

        bool forceSetup = e.Args.Any(a => a.Equals("--setup", StringComparison.OrdinalIgnoreCase));
        bool forcePortable = e.Args.Any(a => a.Equals("--portable", StringComparison.OrdinalIgnoreCase));
        bool hasMinimizedArg = e.Args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

        var settings = AppSettings.Load();
        AppLocalization.ApplyLanguage(settings.Language);

        // If launched outside C:\DS Hub (single-EXE installer flow), offer 1-click install + language selection
        if (forceSetup || (!AppInstaller.IsRunningFromInstallDir() && !forcePortable && !hasMinimizedArg))
        {
            var installWin = new InstallWindow(settings);
            installWin.ShowDialog();
            if (installWin.Choice != InstallDialogChoice.RunPortable)
            {
                Shutdown(0);
                return;
            }
            AppLocalization.ApplyLanguage(settings.Language);
        }

        _singleInstanceMutex = new Mutex(true, "DSHub_SingleInstance_Mutex", out bool createdNew);
        if (!createdNew)
        {
            System.Windows.MessageBox.Show(
                AppLocalization.T("App_AlreadyRunning"),
                "DS Hub",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
            Shutdown();
            return;
        }

        bool startMinimized = settings.StartMinimized || hasMinimizedArg;

        // First-launch automatic offline driver setup (ViGEmBus + VB-CABLE bundled inside DSHub.exe)
        if (!hasMinimizedArg && !settings.InitialDriverSetupCompleted)
        {
            var drvStatus = DriverBootstrapManager.CheckStatus();
            if (drvStatus.AnyMissing)
            {
                var setupWin = new DriverSetupWindow(drvStatus);
                setupWin.ShowDialog();
            }
            settings.InitialDriverSetupCompleted = true;
            settings.Save();
        }

        var win = new MainWindow(settings);
        MainWindow = win;
        if (!startMinimized)
        {
            win.Show();
        }
    }

    protected override void OnExit(ExitEventArgs e)
    {
        try { _singleInstanceMutex?.ReleaseMutex(); } catch { }
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }
}
