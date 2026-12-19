using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using Nefarius.ViGEm.Client;

namespace DS4Hub.Core;

public sealed record DriverStatusSnapshot(bool VigemInstalled, bool VbCableInstalled)
{
    public bool AllInstalled => VigemInstalled && VbCableInstalled;
    public bool AnyMissing => !AllInstalled;
}

public sealed record DriverBootstrapResult(
    bool AllInstalled,
    bool VigemInstalled,
    bool VbCableInstalled,
    bool NeedsReboot,
    bool UserCancelled,
    string Message);

/// <summary>
/// Manages offline detection and single-UAC installation of the bundled required drivers:
/// - ViGEmBus v1.22.0 (virtual Xbox 360 / DualShock 4 driver)
/// - VB-CABLE Virtual Audio Driver (Bluetooth AUX audio routing)
/// Both installers are embedded directly inside DSHub.exe.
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

    public static async Task<DriverBootstrapResult> InstallDriversAsync(
        bool installVigem,
        bool installVbCable,
        Action<string> reportProgress,
        CancellationToken ct = default)
    {
        if (!installVigem && !installVbCable)
        {
            var cur = CheckStatus();
            return new DriverBootstrapResult(cur.AllInstalled, cur.VigemInstalled, cur.VbCableInstalled, false, false, "Tüm gerekli sürücüler zaten kurulu.");
        }

        string tempRoot = Path.Combine(Path.GetTempPath(), "DS4Hub_Drivers");
        string vigemArg = "-";
        string vbcableArg = "-";

        try
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
            Directory.CreateDirectory(tempRoot);

            var asm = Assembly.GetExecutingAssembly();

            if (installVigem)
            {
                reportProgress("Dahili ViGEmBus kurulumu hazırlanıyor...");
                string vigemPath = Path.Combine(tempRoot, "ViGEmBus_Setup.exe");
                using var res = asm.GetManifestResourceStream(VigemEmbeddedResourceName);
                if (res == null)
                {
                    var cur = CheckStatus();
                    return new DriverBootstrapResult(false, cur.VigemInstalled, cur.VbCableInstalled, false, false,
                        "Dahili ViGEmBus sürücü kaynağı bulunamadı.");
                }

                await using (var dst = File.Create(vigemPath))
                    await res.CopyToAsync(dst, ct);

                vigemArg = vigemPath;
            }

            if (installVbCable)
            {
                reportProgress("Dahili VB-CABLE ses sürücüsü hazırlanıyor...");
                string zipPath = Path.Combine(tempRoot, "vbcable.zip");
                string extractDir = Path.Combine(tempRoot, "vbcable");
                Directory.CreateDirectory(extractDir);

                using var res = asm.GetManifestResourceStream(VirtualAudioDriverInstaller.EmbeddedResourceName);
                if (res == null)
                {
                    var cur = CheckStatus();
                    return new DriverBootstrapResult(false, cur.VigemInstalled, cur.VbCableInstalled, false, false,
                        "Dahili VB-CABLE sürücü kaynağı bulunamadı.");
                }

                await using (var dst = File.Create(zipPath))
                    await res.CopyToAsync(dst, ct);

                ZipFile.ExtractToDirectory(zipPath, extractDir, overwriteFiles: true);
                string? setupExe = Directory.GetFiles(extractDir, "VBCABLE_Setup_x64.exe", SearchOption.AllDirectories)
                    .FirstOrDefault();

                if (string.IsNullOrEmpty(setupExe))
                {
                    var cur = CheckStatus();
                    return new DriverBootstrapResult(false, cur.VigemInstalled, cur.VbCableInstalled, false, false,
                        "Dahili arşiv içinde VBCABLE_Setup_x64.exe bulunamadı.");
                }

                vbcableArg = setupExe;
            }

            string? selfExe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(selfExe) || !File.Exists(selfExe))
            {
                var cur = CheckStatus();
                return new DriverBootstrapResult(false, cur.VigemInstalled, cur.VbCableInstalled, false, false,
                    "Uygulama yolu çözümlenemedi.");
            }

            string installingLabel = (installVigem, installVbCable) switch
            {
                (true, true) => "ViGEmBus ve VB-CABLE sürücüleri kuruluyor...",
                (true, false) => "ViGEmBus sanal denetleyici sürücüsü kuruluyor...",
                _ => "VB-CABLE sanal ses sürücüsü kuruluyor..."
            };
            reportProgress($"Yönetici izni bekleniyor — {installingLabel}");

            var psi = new ProcessStartInfo
            {
                FileName = selfExe,
                Arguments = $"--install-drivers \"{vigemArg}\" \"{vbcableArg}\"",
                UseShellExecute = true,
                Verb = "runas"
            };

            Process? proc;
            try
            {
                proc = Process.Start(psi);
            }
            catch (System.ComponentModel.Win32Exception)
            {
                var cur = CheckStatus();
                return new DriverBootstrapResult(cur.AllInstalled, cur.VigemInstalled, cur.VbCableInstalled, false, true,
                    "Kurulum iptal edildi (yönetici izni verilmedi).");
            }

            if (proc == null)
            {
                var cur = CheckStatus();
                return new DriverBootstrapResult(cur.AllInstalled, cur.VigemInstalled, cur.VbCableInstalled, false, false,
                    "Sürücü kurulum yardımcısı başlatılamadı.");
            }

            await proc.WaitForExitAsync(ct);
            int exitCode = proc.ExitCode;

            reportProgress("Sürücüler doğrulanıyor...");
            bool vigemOk = !installVigem;
            bool vbOk = !installVbCable;

            for (int attempt = 0; attempt < 8; attempt++)
            {
                if (!vigemOk) vigemOk = IsVigemBusInstalled();
                if (!vbOk) vbOk = IsVirtualAudioInstalled();
                if (vigemOk && vbOk) break;
                await Task.Delay(500, ct);
            }

            bool finalVigem = IsVigemBusInstalled();
            bool finalVb = IsVirtualAudioInstalled();
            bool requestedOk = (!installVigem || finalVigem) && (!installVbCable || finalVb);
            bool needsReboot = exitCode == 3010 || (exitCode == 0 && !requestedOk);

            if (requestedOk)
            {
                return new DriverBootstrapResult(
                    finalVigem && finalVb,
                    finalVigem,
                    finalVb,
                    false,
                    false,
                    "Gerekli sürücüler başarıyla kuruldu!");
            }

            if (needsReboot)
            {
                return new DriverBootstrapResult(
                    finalVigem && finalVb,
                    finalVigem,
                    finalVb,
                    true,
                    false,
                    "Sürücüler kuruldu! Etkinleşmesi için bilgisayarınızı yeniden başlatmanız gerekebilir.");
            }

            return new DriverBootstrapResult(
                finalVigem && finalVb,
                finalVigem,
                finalVb,
                false,
                false,
                $"Sürücü kurulumu tamamlanamadı (kod: {exitCode}).");
        }
        catch (OperationCanceledException)
        {
            var cur = CheckStatus();
            return new DriverBootstrapResult(cur.AllInstalled, cur.VigemInstalled, cur.VbCableInstalled, false, true,
                "Kurulum iptal edildi.");
        }
        catch (Exception ex)
        {
            var cur = CheckStatus();
            return new DriverBootstrapResult(cur.AllInstalled, cur.VigemInstalled, cur.VbCableInstalled, false, false,
                $"Kurulum hatası: {ex.Message}");
        }
        finally
        {
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// Executed inside the single UAC-elevated helper (`--install-drivers "<vigem|->" "<vbcable|->"`).
    /// Installs missing bundled drivers silently in one elevated session.
    /// </summary>
    public static int RunElevatedInstallHelper(string vigemArg, string vbcableArg)
    {
        int overallCode = 0;

        try
        {
            if (!string.IsNullOrWhiteSpace(vigemArg) && vigemArg != "-" && File.Exists(vigemArg))
            {
                var psi = new ProcessStartInfo
                {
                    FileName = vigemArg,
                    Arguments = "/qn /norestart",
                    WorkingDirectory = Path.GetDirectoryName(vigemArg) ?? string.Empty,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };

                using var proc = Process.Start(psi);
                if (proc == null)
                {
                    overallCode = 11;
                }
                else
                {
                    proc.WaitForExit(90_000);
                    int code = proc.HasExited ? proc.ExitCode : 12;
                    // 0 = success, 3010 = success (reboot required), 1638 = newer/same version already installed
                    if (code is not (0 or 3010 or 1638))
                        overallCode = code;
                    else if (code == 3010 && overallCode == 0)
                        overallCode = 3010;
                }
            }

            if (!string.IsNullOrWhiteSpace(vbcableArg) && vbcableArg != "-" && File.Exists(vbcableArg))
            {
                int vbCode = VirtualAudioDriverInstaller.RunElevatedInstallHelper(vbcableArg);
                if (vbCode != 0 && overallCode == 0)
                    overallCode = vbCode;
            }
        }
        catch
        {
            return 15;
        }

        return overallCode;
    }
}
