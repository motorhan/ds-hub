using System.Diagnostics;
using System.IO;
using System.Reflection;
using Nefarius.ViGEm.Client;

namespace DS4Hub.Core;

/// <param name="VigemInstalled">Required: ViGEmBus virtual controller driver (bundled).</param>
/// <param name="VbCableInstalled">Optional: VB-CABLE, only needed for DS4 Bluetooth audio (not bundled).</param>
public sealed record DriverStatusSnapshot(bool VigemInstalled, bool VbCableInstalled)
{
    public bool RequiredMissing => !VigemInstalled;
}

public sealed record DriverBootstrapResult(
    bool VigemInstalled,
    bool NeedsReboot,
    bool UserCancelled,
    string Message);

/// <summary>
/// Offline detection and single-UAC installation of the bundled ViGEmBus v1.22.0 driver
/// (virtual Xbox 360 / DualShock 4), embedded inside DSHub.exe.
/// VB-CABLE is not bundled (see <see cref="VirtualAudioDriverInstaller"/>).
/// </summary>
public static class DriverBootstrapManager
{
    public const string VigemEmbeddedResourceName = "DS4Hub.ViGEmBus_Setup.exe";

    public static bool HasEmbeddedVigemSetup() =>
        Assembly.GetExecutingAssembly().GetManifestResourceInfo(VigemEmbeddedResourceName) != null;

    public static bool IsVigemBusInstalled()
    {
        try
        {
            using var client = new ViGEmClient();
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static bool IsVirtualAudioInstalled()
    {
        try
        {
            using var audio = new ControllerAudioManager();
            return audio.RefreshEndpoints().VirtualCableFound;
        }
        catch
        {
            return false;
        }
    }

    public static DriverStatusSnapshot CheckStatus() =>
        new(IsVigemBusInstalled(), IsVirtualAudioInstalled());

    public static async Task<DriverBootstrapResult> InstallVigemAsync(
        Action<string> reportProgress,
        CancellationToken ct = default)
    {
        if (IsVigemBusInstalled())
            return new DriverBootstrapResult(true, false, false, AppLocalization.T("Drv_MsgAlready"));

        if (!HasEmbeddedVigemSetup())
            return new DriverBootstrapResult(false, false, false, AppLocalization.T("Drv_MsgNoResource"));

        try
        {
            string? selfExe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(selfExe) || !File.Exists(selfExe))
                return new DriverBootstrapResult(false, false, false, AppLocalization.T("Drv_MsgPathError"));

            reportProgress(AppLocalization.T("Drv_MsgWaitingUac"));

            var psi = new ProcessStartInfo
            {
                FileName = selfExe,
                // Only a flag is passed: the elevated helper extracts the embedded installer itself into an
                // admin-only folder, so no user-writable path is ever executed with admin rights.
                Arguments = "--install-drivers 1",
                UseShellExecute = true,
                Verb = "runas"
            };

            Process? proc;
            try
            {
                proc = await Task.Run(() => Process.Start(psi), ct);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return new DriverBootstrapResult(IsVigemBusInstalled(), false, true, AppLocalization.T("Drv_MsgCancelledUac"));
            }

            if (proc == null)
                return new DriverBootstrapResult(IsVigemBusInstalled(), false, false, AppLocalization.T("Drv_MsgHelperFailed"));

            int exitCode;
            using (proc)
            {
                await proc.WaitForExitAsync(ct);
                exitCode = proc.ExitCode;
            }

            reportProgress(AppLocalization.T("Drv_MsgVerifying"));
            bool ok = false;
            for (int attempt = 0; attempt < 8 && !ok; attempt++)
            {
                ok = IsVigemBusInstalled();
                if (!ok) await Task.Delay(500, ct);
            }

            if (ok)
                return new DriverBootstrapResult(true, false, false, AppLocalization.T("Drv_MsgSuccess"));

            if (exitCode is 0 or 3010)
                return new DriverBootstrapResult(false, true, false, AppLocalization.T("Drv_MsgReboot"));

            return new DriverBootstrapResult(false, false, false, AppLocalization.F("Drv_MsgFailedCode", exitCode));
        }
        catch (OperationCanceledException)
        {
            return new DriverBootstrapResult(IsVigemBusInstalled(), false, true, AppLocalization.T("Drv_MsgCancelled"));
        }
        catch (Exception ex)
        {
            return new DriverBootstrapResult(IsVigemBusInstalled(), false, false, AppLocalization.F("Drv_MsgError", ex.Message));
        }
    }

    /// <summary>
    /// Executed inside the single UAC-elevated helper (`--install-drivers 1`).
    /// Extracts the ViGEmBus installer embedded in this executable into an admin-only folder and installs it
    /// silently. Never runs a path supplied on the command line.
    /// </summary>
    public static int RunElevatedInstallHelper(string vigemFlag)
    {
        if (vigemFlag != "1") return 0;
        if (!SecureFileHelper.IsElevated()) return 16;

        string? workDir = null;
        try
        {
            workDir = SecureFileHelper.CreateAdminOnlyTempDirectory("DSHub_Drivers");
            string vigemPath = Path.Combine(workDir, "ViGEmBus_Setup.exe");
            using (var res = Assembly.GetExecutingAssembly().GetManifestResourceStream(VigemEmbeddedResourceName))
            {
                if (res == null) return 10;
                using var dst = File.Create(vigemPath);
                res.CopyTo(dst);
            }

            var psi = new ProcessStartInfo
            {
                FileName = vigemPath,
                Arguments = "/qn /norestart",
                WorkingDirectory = workDir,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            int code = RunAndWait(psi, 90_000, timeoutCode: 12, startFailCode: 11);
            // 0 = success, 3010 = success (reboot required), 1638 = newer/same version already installed
            return code is 0 or 1638 ? 0 : code;
        }
        catch
        {
            return 15;
        }
        finally
        {
            SecureFileHelper.TryDeleteDirectory(workDir);
        }
    }

    /// <summary>Starts an installer, waits for it and kills it if it hangs.</summary>
    internal static int RunAndWait(ProcessStartInfo psi, int timeoutMs, int timeoutCode, int startFailCode)
    {
        using var proc = Process.Start(psi);
        if (proc == null) return startFailCode;
        if (proc.WaitForExit(timeoutMs)) return proc.ExitCode;
        try { proc.Kill(entireProcessTree: true); } catch { }
        return timeoutCode;
    }
}
