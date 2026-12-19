using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Windows;
using Microsoft.Win32;

namespace DS4Hub.Core;

public static class AppInstaller
{
    public const string AppDisplayName = "DS Hub";
    public const string InstallDir = @"C:\DS Hub";
    public const string InstalledExePath = @"C:\DS Hub\DSHub.exe";
    private const string UninstallRegPath = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\DSHub";

    public static bool IsRunningFromInstallDir()
    {
        try
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(exePath)) return false;
            string currentDir = Path.GetFullPath(Path.GetDirectoryName(exePath) ?? string.Empty)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string targetDir = Path.GetFullPath(InstallDir)
                .TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            return string.Equals(currentDir, targetDir, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool IsInstalled() => File.Exists(InstalledExePath);

    public static bool CreateDesktopShortcutOnly(out string error)
    {
        error = string.Empty;
        try
        {
            string targetExe = IsInstalled() ? InstalledExePath : (Environment.ProcessPath ?? InstalledExePath);
            string workDir = Path.GetDirectoryName(targetExe) ?? InstallDir;
            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string lnkPath = Path.Combine(desktopDir, $"{AppDisplayName}.lnk");
            CreateShortcut(lnkPath, targetExe, workDir, AppLocalization.T("Inst_ShortcutDesc"));
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    public static bool InstallToC(
        bool createDesktopShortcut,
        bool createStartMenuShortcut,
        bool runAtStartup,
        out string error)
    {
        error = string.Empty;
        string? sourceExe = Environment.ProcessPath;
        if (string.IsNullOrEmpty(sourceExe) || !File.Exists(sourceExe))
        {
            error = AppLocalization.T("Inst_NoSource");
            return false;
        }

        string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
        string startMenuDir = Environment.GetFolderPath(Environment.SpecialFolder.Programs);

        try
        {
            PerformInstallCore(sourceExe, createDesktopShortcut, createStartMenuShortcut, runAtStartup, desktopDir, startMenuDir);
            return true;
        }
        catch (UnauthorizedAccessException)
        {
            // Fall back to UAC-elevated worker so C:\DS Hub can always be created cleanly
            try
            {
                // The elevated worker only copies its own executable into C:\DS Hub. It receives no file
                // paths (so it cannot be abused to overwrite/run arbitrary files) and is told our PID so it
                // never kills this waiting InstallWindow process. Shortcuts, startup and the uninstall
                // entry are created afterwards by this non-elevated process under the real user profile.
                var psi = new ProcessStartInfo
                {
                    FileName = sourceExe,
                    Arguments = $"--install-worker {Environment.ProcessId}",
                    UseShellExecute = true,
                    Verb = "runas"
                };

                using var proc = Process.Start(psi);
                if (proc == null)
                {
                    error = AppLocalization.T("Inst_HelperFailed");
                    return false;
                }
                if (!proc.WaitForExit(60_000))
                {
                    error = AppLocalization.T("Inst_Timeout");
                    return false;
                }
                if (proc.ExitCode == 0 && File.Exists(InstalledExePath))
                {
                    TryPostInstallUserRegistration(createDesktopShortcut, createStartMenuShortcut, runAtStartup, desktopDir, startMenuDir);
                    return true;
                }
                error = AppLocalization.F("Inst_FailedCode", proc.ExitCode);
                return false;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                error = AppLocalization.T("Inst_CancelledUac");
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Runs inside the short-lived elevated child process (`--install-worker <parentPid>`).
    /// Copies only this process' own executable into C:\DS Hub; never accepts a source path.
    /// </summary>
    public static int RunElevatedInstallWorker(string[] args)
    {
        if (args.Length < 2 || !int.TryParse(args[1], out int parentPid) || parentPid <= 0) return 2;
        try
        {
            string? selfExe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(selfExe) || !SecureFileHelper.LooksLikeDsHubExecutable(selfExe))
                return 3;

            StopOtherInstances(parentPid);
            CopyExecutableToInstallDir(selfExe);
            return 0;
        }
        catch
        {
            return 5;
        }
    }

    public static void LaunchInstalledApp()
    {
        if (!File.Exists(InstalledExePath)) return;
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = InstalledExePath,
                WorkingDirectory = InstallDir,
                UseShellExecute = true
            });
        }
        catch { }
    }

    /// <returns>True when DS Hub was uninstalled (the caller should exit right away).</returns>
    public static bool RunUninstall()
    {
        var confirm = System.Windows.MessageBox.Show(
            AppLocalization.T("Uninst_Confirm"),
            AppDisplayName,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return false;

        try
        {
            StopOtherInstances();

            string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"{AppDisplayName}.lnk");
            string startMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), $"{AppDisplayName}.lnk");

            TryDeleteFile(desktopLnk);
            TryDeleteFile(startMenuLnk);

            StartupManager.SetEnabled(false);

            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallRegPath, throwOnMissingSubKey: false); } catch { }

            // Show the confirmation BEFORE scheduling folder removal: the delayed rmdir must run after this
            // process (which locks DSHub.exe) has exited, not while a MessageBox keeps it alive.
            System.Windows.MessageBox.Show(
                AppLocalization.T("Uninst_Done"),
                AppDisplayName,
                MessageBoxButton.OK,
                MessageBoxImage.Information);

            ScheduleInstallDirRemoval();
            return true;
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                AppLocalization.F("Uninst_Error", ex.Message),
                AppDisplayName,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }
    }

    private static void PerformInstallCore(
        string sourceExe,
        bool createDesktopShortcut,
        bool createStartMenuShortcut,
        bool runAtStartup,
        string desktopDir,
        string startMenuDir)
    {
        StopOtherInstances();
        CopyExecutableToInstallDir(sourceExe);
        TryPostInstallUserRegistration(createDesktopShortcut, createStartMenuShortcut, runAtStartup, desktopDir, startMenuDir);
    }

    private static void CopyExecutableToInstallDir(string sourceExe)
    {
        Directory.CreateDirectory(InstallDir);

        string srcFull = Path.GetFullPath(sourceExe);
        string dstFull = Path.GetFullPath(InstalledExePath);

        if (!string.Equals(srcFull, dstFull, StringComparison.OrdinalIgnoreCase))
        {
            Exception? lastError = null;
            for (int attempt = 0; attempt < 6; attempt++)
            {
                try
                {
                    File.Copy(srcFull, dstFull, overwrite: true);
                    lastError = null;
                    break;
                }
                catch (IOException ex)
                {
                    lastError = ex;
                    Thread.Sleep(300);
                }
            }
            if (lastError != null) throw lastError;
        }
    }

    private static void ScheduleInstallDirRemoval()
    {
        if (!Directory.Exists(InstallDir)) return;

            // Wait for this process to exit (and release DSHub.exe) before deleting the folder.
            // Use `ping` instead of `timeout` because `timeout` exits immediately with an error when
            // stdin is not a console (CreateNoWindow = true from a WinExe process).
            string args = $"/c ping 127.0.0.1 -n 4 >nul & rmdir /s /q \"{InstallDir}\"";
            if (CanWriteToDirectory(InstallDir))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = args,
                    CreateNoWindow = true,
                    UseShellExecute = false
                })?.Dispose();
                return;
            }

            // C:\DS Hub was created by the elevated installer: removal needs a single UAC prompt.
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = args,
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                })?.Dispose();
            }
            catch (System.ComponentModel.Win32Exception) { }
    }

    private static bool CanWriteToDirectory(string dir)
    {
        try
        {
            string probe = Path.Combine(dir, $".write_probe_{Guid.NewGuid():N}");
            using (File.Create(probe, 1, FileOptions.DeleteOnClose)) { }
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static void TryPostInstallUserRegistration(
        bool createDesktopShortcut,
        bool createStartMenuShortcut,
        bool runAtStartup,
        string desktopDir,
        string startMenuDir)
    {
        if (createDesktopShortcut && Directory.Exists(desktopDir))
        {
            string lnkPath = Path.Combine(desktopDir, $"{AppDisplayName}.lnk");
            CreateShortcut(lnkPath, InstalledExePath, InstallDir, AppLocalization.T("Inst_ShortcutDesc"));
        }

        if (createStartMenuShortcut && Directory.Exists(startMenuDir))
        {
            string lnkPath = Path.Combine(startMenuDir, $"{AppDisplayName}.lnk");
            CreateShortcut(lnkPath, InstalledExePath, InstallDir, AppLocalization.T("Inst_ShortcutDesc"));
        }

        if (runAtStartup)
        {
            StartupManager.SetEnabled(true, InstalledExePath);
        }

        RegisterUninstallEntry();
    }

    private static void RegisterUninstallEntry()
    {
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(UninstallRegPath);
            if (key == null) return;
            key.SetValue("DisplayName", AppDisplayName);
            key.SetValue("Publisher", AppDisplayName);
            key.SetValue("DisplayVersion", AppUpdater.GetCurrentVersion().ToString(3));
            key.SetValue("DisplayIcon", $"{InstalledExePath},0");
            key.SetValue("InstallLocation", InstallDir);
            key.SetValue("UninstallString", $"\"{InstalledExePath}\" --uninstall");
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        catch { }
    }

    /// <param name="excludePid">
    /// PID of the process that launched an elevated worker. It must survive (it is waiting for the worker
    /// and performs the per-user registration afterwards).
    /// </param>
    private static void StopOtherInstances(int excludePid = -1)
    {
        int myPid = Environment.ProcessId;
        foreach (string procName in new[] { "DSHub", "DS4Hub" })
        {
            try
            {
                foreach (var p in Process.GetProcessesByName(procName))
                {
                    if (p.Id == myPid || p.Id == excludePid)
                    {
                        p.Dispose();
                        continue;
                    }
                    try
                    {
                        // Only this instance - never its process tree (the tree may contain our own caller)
                        p.Kill(entireProcessTree: false);
                        p.WaitForExit(2000);
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
            }
            catch { }
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch { }
    }

    private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description)
    {
        var link = (IShellLinkW)new ShellLink();
        try
        {
            link.SetPath(targetPath);
            link.SetWorkingDirectory(workingDir);
            link.SetDescription(description);
            link.SetIconLocation(targetPath, 0);

            var file = (IPersistFile)link;
            file.Save(shortcutPath, false);
        }
        finally
        {
            Marshal.FinalReleaseComObject(link);
        }
    }

    [ComImport]
    [Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink { }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("000214F9-0000-0000-C000-000000000046")]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszFile, int cchMaxPath, IntPtr pfd, uint fFlags);
        void GetIDList(out IntPtr ppidl);
        void SetIDList(IntPtr pidl);
        void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszName, int cchMaxName);
        void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string pszName);
        void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszDir, int cchMaxPath);
        void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string pszDir);
        void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszArgs, int cchMaxPath);
        void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string pszArgs);
        void GetHotkey(out short pwHotkey);
        void SetHotkey(short wHotkey);
        void GetShowCmd(out int piShowCmd);
        void SetShowCmd(int iShowCmd);
        void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder pszIconPath, int cchIconPath, out int piIcon);
        void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string pszIconPath, int iIcon);
        void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string pszPathRel, uint dwReserved);
        void Resolve(IntPtr hwnd, uint fFlags);
        void SetPath([MarshalAs(UnmanagedType.LPWStr)] string pszFile);
    }
}
