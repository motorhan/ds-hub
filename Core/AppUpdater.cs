using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;

namespace DS4Hub.Core;

public sealed record AppUpdateInfo(
    Version CurrentVersion,
    Version LatestVersion,
    string TagName,
    string ReleaseTitle,
    string ReleaseNotes,
    string HtmlUrl,
    string? DownloadUrl,
    long AssetSizeBytes);

/// <summary>
/// Checks GitHub Releases (`motorhan/ds-hub`) for newer versions on startup,
/// downloads the updated single-file DSHub.exe with progress reporting,
/// and applies it cleanly in-place for both installed and portable runs.
/// </summary>
public static class AppUpdater
{
    private const string LatestReleaseApiUrl = "https://api.github.com/repos/motorhan/ds-hub/releases/latest";
    public const string ReleasesPageUrl = "https://github.com/motorhan/ds-hub/releases/latest";

    public static Version GetCurrentVersion()
    {
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        if (v == null) return new Version(1, 0, 0);
        return NormalizeVersion(v);
    }

    public static string FormatVersion(Version v) =>
        v.Build > 0 ? $"v{v.Major}.{v.Minor}.{v.Build}" : $"v{v.Major}.{v.Minor}";

    public static async Task<AppUpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default)
    {
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("DSHub-Updater/1.0");
            http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");

            using var resp = await http.GetAsync(LatestReleaseApiUrl, ct);
            if (!resp.IsSuccessStatusCode) return null;

            await using var stream = await resp.Content.ReadAsStreamAsync(ct);
            using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
            var root = doc.RootElement;

            if (root.TryGetProperty("draft", out var draftProp) && draftProp.GetBoolean())
                return null;
            if (root.TryGetProperty("prerelease", out var preProp) && preProp.GetBoolean())
                return null;

            string tag = root.TryGetProperty("tag_name", out var tagProp) ? (tagProp.GetString() ?? string.Empty) : string.Empty;
            if (!TryParseTagVersion(tag, out var latest))
                return null;

            var current = GetCurrentVersion();
            if (latest <= current)
                return null;

            string title = root.TryGetProperty("name", out var nameProp) ? (nameProp.GetString() ?? tag) : tag;
            string body = root.TryGetProperty("body", out var bodyProp) ? (bodyProp.GetString() ?? string.Empty) : string.Empty;
            string htmlUrl = root.TryGetProperty("html_url", out var urlProp) ? (urlProp.GetString() ?? ReleasesPageUrl) : ReleasesPageUrl;

            string? downloadUrl = null;
            long assetSize = 0;

            if (root.TryGetProperty("assets", out var assetsProp) && assetsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assetsProp.EnumerateArray())
                {
                    string assetName = asset.TryGetProperty("name", out var an) ? (an.GetString() ?? string.Empty) : string.Empty;
                    if (assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                    {
                        downloadUrl = asset.TryGetProperty("browser_download_url", out var du) ? du.GetString() : null;
                        assetSize = asset.TryGetProperty("size", out var sz) && sz.TryGetInt64(out long s) ? s : 0;
                        if (assetName.Equals("DSHub.exe", StringComparison.OrdinalIgnoreCase))
                            break;
                    }
                }
            }

            return new AppUpdateInfo(
                current,
                latest,
                tag,
                string.IsNullOrWhiteSpace(title) ? $"DS Hub {FormatVersion(latest)}" : title.Trim(),
                SummarizeNotes(body),
                htmlUrl,
                downloadUrl,
                assetSize);
        }
        catch
        {
            return null;
        }
    }

    public static async Task<(bool Success, string? DownloadedExePath, string Error)> DownloadUpdateAsync(
        AppUpdateInfo info,
        Action<double, long, long> reportProgress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(info.DownloadUrl))
            return (false, null, AppLocalization.T("Upd_NoAssetError"));

        string tempDir = Path.Combine(Path.GetTempPath(), "DS4Hub_Update");
        string exePath = Path.Combine(tempDir, "DSHub_Update.exe");

        try
        {
            Directory.CreateDirectory(tempDir);
            if (File.Exists(exePath))
                File.Delete(exePath);

            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("DSHub-Updater/1.0");

            using var resp = await http.GetAsync(info.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();

            long total = resp.Content.Headers.ContentLength ?? info.AssetSizeBytes;
            long downloaded = 0;

            await using var src = await resp.Content.ReadAsStreamAsync(ct);
            await using (var dst = File.Create(exePath))
            {
                byte[] buf = new byte[65536];
                int read;
                while ((read = await src.ReadAsync(buf, ct)) > 0)
                {
                    await dst.WriteAsync(buf.AsMemory(0, read), ct);
                    downloaded += read;
                    double pct = total > 0 ? Math.Clamp(downloaded * 100.0 / total, 0, 100) : 0;
                    reportProgress(pct, downloaded, total);
                }
            }

            // Basic PE header sanity check ('MZ' + reasonable size)
            var fi = new FileInfo(exePath);
            if (!fi.Exists || fi.Length < 1_000_000)
                return (false, null, AppLocalization.T("Upd_InvalidFileError"));

            using (var fs = File.OpenRead(exePath))
            {
                if (fs.ReadByte() != 'M' || fs.ReadByte() != 'Z')
                    return (false, null, AppLocalization.T("Upd_InvalidFileError"));
            }

            return (true, exePath, string.Empty);
        }
        catch (OperationCanceledException)
        {
            return (false, null, AppLocalization.T("Upd_Cancelled"));
        }
        catch (Exception ex)
        {
            return (false, null, ex.Message);
        }
    }

    public static bool LaunchDownloadedUpdater(string downloadedExePath, out string error)
    {
        error = string.Empty;
        try
        {
            string? currentExe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(currentExe) || !File.Exists(downloadedExePath))
            {
                error = AppLocalization.T("Upd_InvalidFileError");
                return false;
            }

            var psi = new ProcessStartInfo
            {
                FileName = downloadedExePath,
                Arguments = $"--apply-update \"{currentExe}\" {Environment.ProcessId}",
                UseShellExecute = true
            };
            Process.Start(psi);
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Runs inside the newly downloaded DSHub_Update.exe (`--apply-update "<targetExe>" [parentPid]`).
    /// Waits for the older instance to exit, replaces the target exe (elevating via UAC if needed), and relaunches it.
    /// </summary>
    public static int RunApplyUpdateHelper(string[] args)
    {
        if (args.Length < 2) return 2;
        string targetExe = args[1];
        int parentPid = args.Length >= 3 && int.TryParse(args[2], out int pid) ? pid : -1;

        try
        {
            if (parentPid > 0)
            {
                try
                {
                    using var p = Process.GetProcessById(parentPid);
                    p.WaitForExit(8000);
                }
                catch { }
            }

            string? selfExe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(selfExe) || !File.Exists(selfExe))
                return 3;

            try
            {
                CopyWithRetries(selfExe, targetExe);
            }
            catch (UnauthorizedAccessException)
            {
                // Elevate once if targetExe resides in a protected directory (e.g., C:\DS Hub)
                bool isAlreadyElevated = args.Any(a => a.Equals("--elevated", StringComparison.OrdinalIgnoreCase));
                if (isAlreadyElevated) return 4;

                var elev = new ProcessStartInfo
                {
                    FileName = selfExe,
                    Arguments = $"--apply-update \"{targetExe}\" {parentPid} --elevated",
                    UseShellExecute = true,
                    Verb = "runas"
                };
                using var p = Process.Start(elev);
                p?.WaitForExit(30_000);
                return p?.ExitCode ?? 5;
            }

            Process.Start(new ProcessStartInfo
            {
                FileName = targetExe,
                WorkingDirectory = Path.GetDirectoryName(targetExe) ?? string.Empty,
                UseShellExecute = true
            });
            return 0;
        }
        catch
        {
            return 6;
        }
    }

    private static void CopyWithRetries(string src, string dst)
    {
        Exception? last = null;
        for (int i = 0; i < 12; i++)
        {
            try
            {
                File.Copy(src, dst, overwrite: true);
                return;
            }
            catch (IOException ex)
            {
                last = ex;
                Thread.Sleep(250);
            }
        }
        if (last != null) throw last;
    }

    private static bool TryParseTagVersion(string tag, out Version version)
    {
        version = new Version(0, 0, 0);
        if (string.IsNullOrWhiteSpace(tag)) return false;

        string clean = tag.Trim().TrimStart('v', 'V');
        int dash = clean.IndexOf('-');
        if (dash >= 0) clean = clean[..dash];

        string[] parts = clean.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length < 2) return false;

        if (!int.TryParse(parts[0], out int major)) return false;
        if (!int.TryParse(parts[1], out int minor)) return false;
        int build = parts.Length >= 3 && int.TryParse(parts[2], out int b) ? b : 0;

        version = new Version(major, minor, build);
        return true;
    }

    private static Version NormalizeVersion(Version v) =>
        new(Math.Max(0, v.Major), Math.Max(0, v.Minor), Math.Max(0, v.Build));

    private static string SummarizeNotes(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return AppLocalization.T("Upd_DefaultNotes");

        var lines = raw.Replace("\r", "").Split('\n')
            .Select(l => l.Trim())
            .Where(l => !string.IsNullOrEmpty(l) && !l.StartsWith("#"))
            .Take(5)
            .Select(l => l.Replace("**", "").Replace("`", ""));

        string text = string.Join("\n", lines);
        if (text.Length > 280)
            text = text[..277].TrimEnd() + "...";
        return string.IsNullOrWhiteSpace(text) ? AppLocalization.T("Upd_DefaultNotes") : text;
    }
}
