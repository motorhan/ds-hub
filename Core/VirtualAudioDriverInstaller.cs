using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Text.RegularExpressions;

namespace DS4Hub.Core;

public sealed record VirtualCableInstallResult(bool Success, bool NeedsReboot, string Message);

/// <summary>
/// Extracts the embedded official Microsoft-signed VB-CABLE virtual audio driver
/// (with an online download fallback if ever absent) and installs it directly from
/// inside DS4Hub with a single UAC prompt, then renames the playback endpoint to
/// "DS4 Bluetooth AUX" so it appears cleanly in Windows' audio output menu.
/// </summary>
public static class VirtualAudioDriverInstaller
{
    public const string EmbeddedResourceName = "DS4Hub.VBCABLE_Driver_Pack.zip";
    private const string CablePageUrl = "https://vb-audio.com/Cable/index.htm";
    private static readonly string[] FallbackZipUrls =
    {
        "https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack45.zip",
        "https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack46.zip",
        "https://download.vb-audio.com/Download_CABLE/VBCABLE_Driver_Pack43.zip"
    };

    public static bool HasEmbeddedDriverPack()
    {
        var asm = Assembly.GetExecutingAssembly();
        return asm.GetManifestResourceInfo(EmbeddedResourceName) != null;
    }

    public static async Task<VirtualCableInstallResult> DownloadAndInstallAsync(
        Action<string> reportProgress,
        ControllerAudioManager audioManager,
        CancellationToken ct = default)
    {
        string tempRoot = Path.Combine(Path.GetTempPath(), "DS4Hub_VBCable");
        string zipPath = Path.Combine(tempRoot, "vbcable.zip");
        string extractDir = Path.Combine(tempRoot, "extracted");

        try
        {
            if (Directory.Exists(tempRoot))
                Directory.Delete(tempRoot, recursive: true);
            Directory.CreateDirectory(extractDir);

            bool haveZip = false;

            // 1. Prefer the bundled offline driver pack embedded directly inside DSHub.exe
            using (var resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(EmbeddedResourceName))
            {
                if (resStream != null)
                {
                    reportProgress("Dahili VB-CABLE sürücü paketi hazırlanıyor...");
                    await using var dst = File.Create(zipPath);
                    await resStream.CopyToAsync(dst, ct);
                    haveZip = new FileInfo(zipPath).Length > 100_000;
                }
            }

            // 2. Fallback to online download only if embedded resource is missing
            if (!haveZip)
            {
                reportProgress("VB-CABLE sürücüsü indiriliyor...");

                using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(45) };
                http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (Windows NT 10.0; Win64; x64) DS4Hub/1.0");

                string? zipUrl = await ResolveDownloadUrlAsync(http, ct);

                var candidates = new List<string>();
                if (!string.IsNullOrEmpty(zipUrl)) candidates.Add(zipUrl);
                candidates.AddRange(FallbackZipUrls);

                foreach (string url in candidates.Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    try
                    {
                        using var resp = await http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
                        if (!resp.IsSuccessStatusCode) continue;

                        await using var src = await resp.Content.ReadAsStreamAsync(ct);
                        await using var dst = File.Create(zipPath);
                        await src.CopyToAsync(dst, ct);

                        if (new FileInfo(zipPath).Length > 100_000)
                        {
                            haveZip = true;
                            break;
                        }
                    }
                    catch when (!ct.IsCancellationRequested)
                    {
                        // Try next mirror/version
                    }
                }
            }

            if (!haveZip)
            {
                return new VirtualCableInstallResult(
                    false,
                    false,
                    "Sürücü paketi hazırlanamadı (internet bağlantınızı kontrol edip tekrar deneyin).");
            }

            reportProgress("Paket açılıyor...");
            ZipFile.ExtractToDirectory(zipPath, extractDir, overwriteFiles: true);

            string? setupExe = Directory.GetFiles(extractDir, "VBCABLE_Setup_x64.exe", SearchOption.AllDirectories)
                .FirstOrDefault();
            if (string.IsNullOrEmpty(setupExe))
            {
                return new VirtualCableInstallResult(false, false, "Arşiv içinde VBCABLE_Setup_x64.exe bulunamadı.");
            }

            reportProgress("Yönetici izni bekleniyor ve sürücü kuruluyor...");

            string? selfExe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(selfExe) || !File.Exists(selfExe))
            {
                return new VirtualCableInstallResult(false, false, "Uygulama yolu çözümlenemedi.");
            }

            var psi = new ProcessStartInfo
            {
                FileName = selfExe,
                Arguments = $"--install-vbcable \"{setupExe}\"",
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
                return new VirtualCableInstallResult(false, false, "Kurulum iptal edildi (yönetici izni verilmedi).");
            }

            if (proc == null)
                return new VirtualCableInstallResult(false, false, "Kurulum yardımcısı başlatılamadı.");

            await proc.WaitForExitAsync(ct);
            int exitCode = proc.ExitCode;

            // Give Windows Audio Service a moment to register the new virtual endpoints
            reportProgress("Ses cihazı kontrol ediliyor...");
            for (int i = 0; i < 8; i++)
            {
                var snap = audioManager.RefreshEndpoints();
                if (snap.VirtualCableFound)
                {
                    return new VirtualCableInstallResult(
                        true,
                        false,
                        $"Kuruldu! Windows ses cihazı hazır: {snap.VirtualCablePlaybackName}");
                }
                await Task.Delay(500, ct);
            }

            if (exitCode == 0)
            {
                return new VirtualCableInstallResult(
                    true,
                    true,
                    "Sürücü kuruldu! Windows'un 'DS4 Bluetooth AUX' cihazını etkinleştirmesi için bilgisayarı yeniden başlatın.");
            }

            return new VirtualCableInstallResult(false, false, $"Sürücü kurulumu tamamlanamadı (kod: {exitCode}).");
        }
        catch (OperationCanceledException)
        {
            return new VirtualCableInstallResult(false, false, "Kurulum iptal edildi.");
        }
        catch (Exception ex)
        {
            return new VirtualCableInstallResult(false, false, $"Kurulum hatası: {ex.Message}");
        }
        finally
        {
            try { if (Directory.Exists(tempRoot)) Directory.Delete(tempRoot, recursive: true); } catch { }
        }
    }

    /// <summary>
    /// Executed inside the short-lived elevated child process (`--install-vbcable "<setupExe>"`).
    /// Installs VB-CABLE silently and renames its playback device to "DS4 Bluetooth AUX".
    /// </summary>
    public static int RunElevatedInstallHelper(string setupExePath)
    {
        if (!File.Exists(setupExePath)) return 2;

        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = setupExePath,
                Arguments = "-i -h",
                WorkingDirectory = Path.GetDirectoryName(setupExePath) ?? string.Empty,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var proc = Process.Start(psi);
            if (proc == null) return 3;
            proc.WaitForExit(60_000);
            int code = proc.HasExited ? proc.ExitCode : 4;

            // Wait briefly for Windows Audio Service to expose the new endpoint, then rename to "DS4 Bluetooth AUX"
            var audio = new ControllerAudioManager();
            for (int i = 0; i < 10; i++)
            {
                var snap = audio.RefreshEndpoints();
                if (snap.VirtualCableFound)
                {
                    audio.EnableControllerEndpoints();
                    audio.RenameVirtualCableDeviceDesc("DS4 Bluetooth AUX");
                    break;
                }
                Thread.Sleep(400);
            }

            return code;
        }
        catch
        {
            return 5;
        }
    }

    private static async Task<string?> ResolveDownloadUrlAsync(HttpClient http, CancellationToken ct)
    {
        try
        {
            string html = await http.GetStringAsync(CablePageUrl, ct);
            var m = Regex.Match(
                html,
                @"https?://[^\s""'<>]+VBCABLE_Driver_Pack\d+\.zip",
                RegexOptions.IgnoreCase);
            if (m.Success) return m.Value;
        }
        catch { }
        return null;
    }
}
