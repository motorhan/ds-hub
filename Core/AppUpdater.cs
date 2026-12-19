using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DS4Hub.Core;

public sealed record AppUpdateInfo(
    Version CurrentVersion,
    Version LatestVersion,
    string TagName,
    string ReleaseTitle,
    string ReleaseNotes,
    string HtmlUrl,
    string? DownloadUrl,
    long AssetSizeBytes,
    string? ExpectedSha256 = null,
    string? ChecksumUrl = null);

/// <summary>
/// Checks GitHub Releases (`motorhan/ds-hub`) for newer versions on startup,
/// downloads the updated single-file DSHub.exe with progress reporting,
/// and applies it cleanly in-place for both installed and portable runs.
/// </summary>
public static class AppUpdater
{
    private const string LatestReleaseApiUrl = "https://api.github.com/repos/motorhan/ds-hub/releases/latest";
    public const string ReleasesPageUrl = "https://github.com/motorhan/ds-hub/releases/latest";
    private const string ElevatedFlag = "--elevated";

    /// <summary>Per-user folder that holds the downloaded DSHub_Update.exe (~80 MB).</summary>
    public static string UpdateTempRoot => Path.Combine(Path.GetTempPath(), "DS4Hub_Update");

    public static Version GetCurrentVersion()
    {
        var v = Assembly.GetExecutingAssembly().GetName().Version;
        if (v == null) return new Version(1, 0, 0);
        return NormalizeVersion(v);
    }

    public static string FormatVersion(Version v) =>
        v.Build > 0 ? $"v{v.Major}.{v.Minor}.{v.Build}" : $"v{v.Major}.{v.Minor}";

    /// <summary>
    /// True when the last <see cref="CheckForUpdateAsync"/> reached GitHub and read the release info
    /// (so a null result means "up to date" rather than "check failed").
    /// </summary>
    public static bool LastCheckSucceeded { get; private set; }

    public static async Task<AppUpdateInfo?> CheckForUpdateAsync(CancellationToken ct = default)
    {
        LastCheckSucceeded = false;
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
            LastCheckSucceeded = true;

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
            string? exeAssetName = null;
            string? expectedSha = null;
            long assetSize = 0;
            var checksumAssets = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

            if (root.TryGetProperty("assets", out var assetsProp) && assetsProp.ValueKind == JsonValueKind.Array)
            {
                foreach (var asset in assetsProp.EnumerateArray())
                {
                    string assetName = asset.TryGetProperty("name", out var an) ? (an.GetString() ?? string.Empty) : string.Empty;
                    string? assetUrl = asset.TryGetProperty("browser_download_url", out var du) ? du.GetString() : null;

                    if (!string.IsNullOrEmpty(assetUrl) &&
                        (assetName.EndsWith(".sha256", StringComparison.OrdinalIgnoreCase) ||
                         assetName.EndsWith(".sha256sum", StringComparison.OrdinalIgnoreCase) ||
                         assetName.Equals("SHA256SUMS", StringComparison.OrdinalIgnoreCase) ||
                         assetName.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase)))
                    {
                        checksumAssets[assetName] = assetUrl;
                        continue;
                    }

                    if (assetName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) &&
                        (exeAssetName == null || assetName.Equals("DSHub.exe", StringComparison.OrdinalIgnoreCase)))
                    {
                        downloadUrl = assetUrl;
                        exeAssetName = assetName;
                        assetSize = asset.TryGetProperty("size", out var sz) && sz.TryGetInt64(out long s) ? s : 0;
                        // GitHub publishes "digest": "sha256:<hex>" for every release asset
                        expectedSha = asset.TryGetProperty("digest", out var dg) ? ParseSha256(dg.GetString()) : null;
                    }
                }
            }

            string? checksumUrl = null;
            if (exeAssetName != null && expectedSha == null)
            {
                if (!checksumAssets.TryGetValue(exeAssetName + ".sha256", out checksumUrl) &&
                    !checksumAssets.TryGetValue(exeAssetName + ".sha256sum", out checksumUrl) &&
                    !checksumAssets.TryGetValue("SHA256SUMS", out checksumUrl))
                {
                    checksumAssets.TryGetValue("SHA256SUMS.txt", out checksumUrl);
                }
                // Last resort: a "SHA-256: <hex>" line in the release notes
                if (checksumUrl == null)
                    expectedSha = ParseSha256FromText(body, exeAssetName);
            }

            return new AppUpdateInfo(
                current,
                latest,
                tag,
                string.IsNullOrWhiteSpace(title) ? $"DS Hub {FormatVersion(latest)}" : title.Trim(),
                SummarizeNotes(body),
                htmlUrl,
                downloadUrl,
                assetSize,
                expectedSha,
                checksumUrl);
        }
        catch
        {
            return null;
        }
    }

    public static async Task<(bool Success, string? DownloadedExePath, string? Sha256, string Error)> DownloadUpdateAsync(
        AppUpdateInfo info,
        Action<double, long, long> reportProgress,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(info.DownloadUrl) ||
            !Uri.TryCreate(info.DownloadUrl, UriKind.Absolute, out var downloadUri) ||
            downloadUri.Scheme != Uri.UriSchemeHttps)
            return (false, null, null, AppLocalization.T("Upd_NoAssetError"));

        // Fresh, unpredictable sub-folder per download; stale downloads are removed first
        CleanupDownloadedUpdate();
        string tempDir = Path.Combine(UpdateTempRoot, Guid.NewGuid().ToString("N"));
        string exePath = Path.Combine(tempDir, "DSHub_Update.exe");
        bool success = false;

        try
        {
            Directory.CreateDirectory(tempDir);

            using var http = new HttpClient { Timeout = TimeSpan.FromMinutes(5) };
            http.DefaultRequestHeaders.UserAgent.ParseAdd("DSHub-Updater/1.0");

            string? expectedSha = info.ExpectedSha256;
            if (expectedSha == null &&
                !string.IsNullOrEmpty(info.ChecksumUrl) &&
                Uri.TryCreate(info.ChecksumUrl, UriKind.Absolute, out var checksumUri) &&
                checksumUri.Scheme == Uri.UriSchemeHttps)
            {
                string sums = await http.GetStringAsync(checksumUri, ct);
                expectedSha = ParseSha256FromText(sums, Path.GetFileName(downloadUri.LocalPath));
            }
            if (expectedSha == null)
                return (false, null, null, AppLocalization.T("Upd_ChecksumError"));

            using var resp = await http.GetAsync(downloadUri, HttpCompletionOption.ResponseHeadersRead, ct);
            resp.EnsureSuccessStatusCode();

            long total = resp.Content.Headers.ContentLength ?? info.AssetSizeBytes;
            long downloaded = 0;

            await using var src = await resp.Content.ReadAsStreamAsync(ct);
            await using (var dst = new FileStream(exePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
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

            // Release builds are single-file (~80 MB); also require DS Hub PE metadata
            if (new FileInfo(exePath).Length < 1_000_000 || !SecureFileHelper.LooksLikeDsHubExecutable(exePath))
                return (false, null, null, AppLocalization.T("Upd_InvalidFileError"));

            if (!SecureFileHelper.HashEquals(SecureFileHelper.ComputeSha256(exePath), expectedSha))
                return (false, null, null, AppLocalization.T("Upd_ChecksumError"));

            success = true;
            return (true, exePath, expectedSha, string.Empty);
        }
        catch (OperationCanceledException)
        {
            return (false, null, null, AppLocalization.T("Upd_Cancelled"));
        }
        catch (Exception ex)
        {
            return (false, null, null, ex.Message);
        }
        finally
        {
            if (!success) SecureFileHelper.TryDeleteDirectory(tempDir);
        }
    }

    /// <summary>Removes downloaded update files (best effort; a running helper keeps its own exe locked).</summary>
    public static void CleanupDownloadedUpdate()
    {
        string root = UpdateTempRoot;
        try
        {
            if (!Directory.Exists(root)) return;
            string? self = Environment.ProcessPath;
            foreach (string dir in Directory.GetDirectories(root))
            {
                if (self != null && self.StartsWith(dir + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    continue;
                SecureFileHelper.TryDeleteDirectory(dir);
            }
            foreach (string file in Directory.GetFiles(root))
            {
                if (SecureFileHelper.PathsEqual(file, self)) continue;
                try { File.Delete(file); } catch { }
            }
            if (Directory.GetFileSystemEntries(root).Length == 0)
                Directory.Delete(root);
        }
        catch { }
    }

    public static bool LaunchDownloadedUpdater(string downloadedExePath, string expectedSha256, out string error)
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

            // Hold a no-write/no-delete lock while re-verifying and starting, so the verified file
            // cannot be swapped between the hash check and process creation.
            using (var lockStream = new FileStream(downloadedExePath, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (!SecureFileHelper.HashEquals(SecureFileHelper.ComputeSha256(lockStream), expectedSha256))
                {
                    error = AppLocalization.T("Upd_ChecksumError");
                    return false;
                }

                var psi = new ProcessStartInfo
                {
                    FileName = downloadedExePath,
                    Arguments = $"--apply-update \"{currentExe}\" {Environment.ProcessId} {expectedSha256}",
                    UseShellExecute = true
                };
                Process.Start(psi)?.Dispose();
            }
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Runs inside the newly downloaded DSHub_Update.exe
    /// (`--apply-update "<targetExe>" <parentPid> [sha256] [--elevated]`).
    /// Waits for the older instance to exit and replaces the target exe (elevating via UAC only for the
    /// copy if needed). The updated app is always relaunched by the non-elevated helper, i.e. as the
    /// standard user.
    /// </summary>
    public static int RunApplyUpdateHelper(string[] args)
    {
        if (args.Length < 2) return 2;
        string targetExe = args[1];
        int parentPid = args.Length >= 3 && int.TryParse(args[2], out int pid) ? pid : -1;
        string? expectedSha = args.Length >= 4 ? ParseSha256(args[3]) : null;
        bool isElevated = args.Any(a => a.Equals(ElevatedFlag, StringComparison.OrdinalIgnoreCase));

        try
        {
            string? selfExe = Environment.ProcessPath;
            if (string.IsNullOrEmpty(selfExe) || !File.Exists(selfExe))
                return 3;

            // Only ever overwrite an existing DS Hub executable, never an arbitrary path
            if (!Path.GetExtension(targetExe).Equals(".exe", StringComparison.OrdinalIgnoreCase) ||
                SecureFileHelper.PathsEqual(targetExe, selfExe) ||
                !SecureFileHelper.LooksLikeDsHubExecutable(targetExe) ||
                !SecureFileHelper.LooksLikeDsHubExecutable(selfExe))
                return 7;

            // Require a valid SHA-256 checksum on every apply-update invocation (cannot be bypassed)
            if (expectedSha == null)
                return 8;

            // Lock our own image against rename/replace and verify it before copying or elevating
            using var selfLock = new FileStream(selfExe, FileMode.Open, FileAccess.Read, FileShare.Read);
            if (!SecureFileHelper.HashEquals(SecureFileHelper.ComputeSha256(selfLock), expectedSha))
                return 8;

            if (parentPid > 0 && !isElevated)
            {
                try
                {
                    using var p = Process.GetProcessById(parentPid);
                    p.WaitForExit(8000);
                }
                catch { }
            }

            // Re-verify target right before overwriting (rejects symlink/reparse swaps)
            if (SecureFileHelper.IsReparsePoint(targetExe) ||
                !SecureFileHelper.LooksLikeDsHubExecutable(targetExe))
                return 7;

            try
            {
                CopyWithRetries(selfExe, targetExe);
            }
            catch (UnauthorizedAccessException)
            {
                // Elevate once, only for the copy, if targetExe resides in a protected directory (e.g., C:\DS Hub)
                if (isElevated) return 4;

                var elev = new ProcessStartInfo
                {
                    FileName = selfExe,
                    Arguments = $"--apply-update \"{targetExe}\" {parentPid} {expectedSha} {ElevatedFlag}",
                    UseShellExecute = true,
                    Verb = "runas"
                };

                int elevCode;
                try
                {
                    using var p = Process.Start(elev);
                    if (p == null) return 5;
                    if (!p.WaitForExit(60_000)) return 9;
                    elevCode = p.ExitCode;
                }
                catch (System.ComponentModel.Win32Exception)
                {
                    return 10; // UAC declined
                }

                if (elevCode != 0) return elevCode;
            }

            // The elevated copy-only instance never launches the app (that would run it as Administrator)
            if (isElevated) return 0;

            Process.Start(new ProcessStartInfo
            {
                FileName = targetExe,
                WorkingDirectory = Path.GetDirectoryName(targetExe) ?? string.Empty,
                UseShellExecute = true
            })?.Dispose();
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

    private static readonly Regex Sha256Regex = new(@"\b[0-9a-fA-F]{64}\b", RegexOptions.Compiled);

    private static string? ParseSha256(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;
        string v = value.Trim();
        if (v.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)) v = v[7..];
        return v.Length == 64 && v.All(Uri.IsHexDigit) ? v.ToUpperInvariant() : null;
    }

    /// <summary>
    /// Finds a SHA-256 in a checksum file / release notes. Prefers a line mentioning the asset name,
    /// otherwise accepts the text only if it contains exactly one hash.
    /// </summary>
    private static string? ParseSha256FromText(string? text, string? assetName)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        string[] lines = text.Replace("\r", "").Split('\n');

        if (!string.IsNullOrEmpty(assetName))
        {
            foreach (string line in lines)
            {
                if (!line.Contains(assetName, StringComparison.OrdinalIgnoreCase)) continue;
                var m = Sha256Regex.Match(line);
                if (m.Success) return m.Value.ToUpperInvariant();
            }
        }

        var all = Sha256Regex.Matches(text).Select(m => m.Value.ToUpperInvariant()).Distinct().ToList();
        return all.Count == 1 ? all[0] : null;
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
