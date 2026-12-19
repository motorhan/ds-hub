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
            CreateShortcut(lnkPath, targetExe, workDir, "DS Hub — PlayStation Denetleyici Yöneticisi");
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
            error = "Kurulum dosyası yolu bulunamadı.";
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
                var psi = new ProcessStartInfo
                {
                    FileName = sourceExe,
                    Arguments = $"--install-worker \"{sourceExe}\" {(createDesktopShortcut ? 1 : 0)} {(createStartMenuShortcut ? 1 : 0)} {(runAtStartup ? 1 : 0)} \"{desktopDir}\" \"{startMenuDir}\"",
                    UseShellExecute = true,
                    Verb = "runas"
                };

                using var proc = Process.Start(psi);
                if (proc == null)
                {
                    error = "Yönetici kurulum yardımcısı başlatılamadı.";
                    return false;
                }
                proc.WaitForExit(30_000);
                if (proc.ExitCode == 0 && File.Exists(InstalledExePath))
                {
                    // Ensure per-user shortcuts, startup, and uninstall entry exist under the current user profile
                    TryPostInstallUserRegistration(createDesktopShortcut, createStartMenuShortcut, runAtStartup, desktopDir, startMenuDir);
                    return true;
                }
                error = $"Kurulum tamamlanamadı (kod: {proc.ExitCode}).";
                return false;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                error = "Kurulum iptal edildi (yönetici izni verilmedi).";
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
    /// Runs inside the short-lived elevated child process (`--install-worker ...`).
    /// </summary>
    public static int RunElevatedInstallWorker(string[] args)
    {
        if (args.Length < 7) return 2;
        try
        {
            string sourceExe = args[1];
            bool desktop = args[2] == "1";
            bool startMenu = args[3] == "1";
            bool startup = args[4] == "1";
            string desktopDir = args[5];
            string startMenuDir = args[6];

            PerformInstallCore(sourceExe, desktop, startMenu, startup, desktopDir, startMenuDir);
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

    public static void RunUninstall()
    {
        var confirm = System.Windows.MessageBox.Show(
            "DS Hub ve kısayolları bilgisayarınızdan kaldırılsın mı?",
            AppDisplayName,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes) return;

        try
        {
            StopOtherInstances();

            string desktopLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), $"{AppDisplayName}.lnk");
            string startMenuLnk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), $"{AppDisplayName}.lnk");

            TryDeleteFile(desktopLnk);
            TryDeleteFile(startMenuLnk);

            StartupManager.SetEnabled(false);

            try { Registry.CurrentUser.DeleteSubKeyTree(UninstallRegPath, throwOnMissingSubKey: false); } catch { }

            if (Directory.Exists(InstallDir))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = $"/c timeout /t 2 /nobreak >nul & rmdir /s /q \"{InstallDir}\"",
                    CreateNoWindow = true,
                    UseShellExecute = false
                });
            }

            System.Windows.MessageBox.Show(
                "DS Hub başarıyla kaldırıldı.",
                AppDisplayName,
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                $"Kaldırma sırasında hata oluştu: {ex.Message}",
                AppDisplayName,
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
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

        TryPostInstallUserRegistration(createDesktopShortcut, createStartMenuShortcut, runAtStartup, desktopDir, startMenuDir);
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
            CreateShortcut(lnkPath, InstalledExePath, InstallDir, "DS Hub — PlayStation Denetleyici Yöneticisi");
        }

        if (createStartMenuShortcut && Directory.Exists(startMenuDir))
        {
            string lnkPath = Path.Combine(startMenuDir, $"{AppDisplayName}.lnk");
            CreateShortcut(lnkPath, InstalledExePath, InstallDir, "DS Hub — PlayStation Denetleyici Yöneticisi");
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
            key.SetValue("DisplayVersion", "1.0.0");
            key.SetValue("DisplayIcon", $"{InstalledExePath},0");
            key.SetValue("InstallLocation", InstallDir);
            key.SetValue("UninstallString", $"\"{InstalledExePath}\" --uninstall");
            key.SetValue("NoModify", 1, RegistryValueKind.DWord);
            key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        catch { }
    }

    private static void StopOtherInstances()
    {
        int myPid = Environment.ProcessId;
        foreach (string procName in new[] { "DSHub", "DS4Hub" })
        {
            try
            {
                foreach (var p in Process.GetProcessesByName(procName))
                {
                    if (p.Id == myPid) continue;
                    try
                    {
                        p.Kill(entireProcessTree: true);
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
