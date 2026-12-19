using System.Threading;
using System.Windows;
using DS4Hub.Core;
using DS4Hub.Models;

namespace DS4Hub;

public partial class App : System.Windows.Application
{
    private static Mutex? _singleInstanceMutex;
    private static bool _ownsSingleInstanceMutex;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        InstallGlobalExceptionHandlers();

        // Self-update apply helper mode (`--apply-update "<targetExe>" [parentPid]`)
        if (e.Args.Length >= 2 && e.Args[0].Equals("--apply-update", StringComparison.OrdinalIgnoreCase))
        {
            int code = AppUpdater.RunApplyUpdateHelper(e.Args);
            Shutdown(code);
            return;
        }

        // Elevated one-shot helper mode for unified offline driver bootstrap (ViGEmBus + VB-CABLE)
        if (e.Args.Length >= 2 && e.Args[0].Equals("--install-drivers", StringComparison.OrdinalIgnoreCase))
        {
            int code = DriverBootstrapManager.RunElevatedInstallHelper(e.Args[1]);
            Shutdown(code);
            return;
        }

        // Elevated one-shot helper mode for installing DS Hub to C:\DS Hub
        if (e.Args.Length >= 2 && e.Args[0].Equals("--install-worker", StringComparison.OrdinalIgnoreCase))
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

        // Remove leftover DSHub_Update.exe (~80 MB) from a previous self-update once its helper has exited
        _ = Task.Run(async () =>
        {
            await Task.Delay(10_000);
            AppUpdater.CleanupDownloadedUpdate();
        });

        bool forceSetup = e.Args.Any(a => a.Equals("--setup", StringComparison.OrdinalIgnoreCase));
        bool forcePortable = e.Args.Any(a => a.Equals("--portable", StringComparison.OrdinalIgnoreCase));
        bool hasMinimizedArg = e.Args.Any(a => a.Equals("--minimized", StringComparison.OrdinalIgnoreCase));

        var settings = AppSettings.Load();
        if (settings.IsFirstRun)
        {
            // First launch: follow the Windows display language (falls back to English)
            settings.Language = AppLocalization.DetectSystemLanguage();
        }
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
        _ownsSingleInstanceMutex = createdNew;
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

        // First-launch automatic offline driver setup (ViGEmBus is bundled inside DSHub.exe).
        // Not shown for tray-only starts; only marked complete once ViGEmBus is actually installed,
        // so skipping/cancelling asks again on the next normal launch.
        if (!startMinimized && !settings.InitialDriverSetupCompleted)
        {
            var drvStatus = DriverBootstrapManager.CheckStatus();
            bool ready = !drvStatus.RequiredMissing;
            if (!ready)
            {
                var setupWin = new DriverSetupWindow(drvStatus);
                setupWin.ShowDialog();
                ready = setupWin.VigemReady;
            }
            if (ready)
            {
                settings.InitialDriverSetupCompleted = true;
                settings.Save();
            }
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
        // Only the instance that created (owns) the mutex may release it
        if (_ownsSingleInstanceMutex)
        {
            try { _singleInstanceMutex?.ReleaseMutex(); } catch { }
        }
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }

    private void InstallGlobalExceptionHandlers()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            WriteCrashLog("Dispatcher", args.Exception);
            Ds4BluetoothAudioStreamer.EmergencyRestoreAllHostMutes();
            try
            {
                System.Windows.MessageBox.Show(
                    AppLocalization.F("App_UnexpectedError", args.Exception.Message),
                    "DS Hub",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
            catch { }
            // Keep running: most UI exceptions are recoverable and a crash would leave controllers unplugged
            args.Handled = true;
        };
        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
        {
            WriteCrashLog("AppDomain", args.ExceptionObject as Exception);
            // Process is going down: never leave the PC speakers muted by Bluetooth audio loopback
            Ds4BluetoothAudioStreamer.EmergencyRestoreAllHostMutes();
        };
        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            WriteCrashLog("Task", args.Exception);
            args.SetObserved();
        };
    }

    private static void WriteCrashLog(string source, Exception? ex)
    {
        try
        {
            string dir = System.IO.Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DS Hub");
            System.IO.Directory.CreateDirectory(dir);
            string path = System.IO.Path.Combine(dir, "crash.log");
            var info = new System.IO.FileInfo(path);
            if (info.Exists && info.Length > 512 * 1024) info.Delete();
            System.IO.File.AppendAllText(path,
                $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {source} {AppUpdater.FormatVersion(AppUpdater.GetCurrentVersion())}{Environment.NewLine}{ex}{Environment.NewLine}{Environment.NewLine}");
        }
        catch { }
    }
}
