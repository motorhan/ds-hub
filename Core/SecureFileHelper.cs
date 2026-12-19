using System.Diagnostics;
using System.IO;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;

namespace DS4Hub.Core;

/// <summary>
/// Shared hardening helpers for the elevated (UAC) code paths: admin-only working directories,
/// SHA-256 hashing and basic sanity checks on executables we are about to run or overwrite.
/// </summary>
public static class SecureFileHelper
{
    public static bool IsElevated()
    {
        try
        {
            using var id = WindowsIdentity.GetCurrent();
            return new WindowsPrincipal(id).IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    /// <summary>
    /// Creates a fresh, randomly named directory under %WINDIR%\Temp that only SYSTEM and Administrators
    /// can access. Standard users cannot plant, swap or rename files in it (no TOCTOU window between
    /// extraction and elevated execution). Must be called from an elevated process.
    /// </summary>
    public static string CreateAdminOnlyTempDirectory(string prefix)
    {
        string root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
        if (!Directory.Exists(root))
            root = Path.GetTempPath();

        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        var inherit = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
        security.AddAccessRule(new FileSystemAccessRule(
            new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null),
            FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
        security.AddAccessRule(new FileSystemAccessRule(
            new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null),
            FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
        security.SetOwner(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null));

        for (int attempt = 0; attempt < 8; attempt++)
        {
            string dir = Path.Combine(root, $"{prefix}_{Guid.NewGuid():N}");
            if (Directory.Exists(dir) || File.Exists(dir)) continue;
            security.CreateDirectory(dir);
            return dir;
        }

        throw new IOException("Failed to create a secure temporary directory.");
    }

    public static void TryDeleteDirectory(string? dir)
    {
        if (string.IsNullOrEmpty(dir)) return;
        try
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, recursive: true);
        }
        catch { }
    }

    public static string ComputeSha256(Stream stream)
    {
        if (stream.CanSeek) stream.Position = 0;
        byte[] hash = SHA256.HashData(stream);
        return Convert.ToHexString(hash);
    }

    public static string ComputeSha256(string path)
    {
        using var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read);
        return ComputeSha256(fs);
    }

    public static bool HashEquals(string? a, string? b) =>
        !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b) &&
        string.Equals(a.Trim(), b.Trim(), StringComparison.OrdinalIgnoreCase);

    public static bool IsReparsePoint(string path)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            var attrs = File.GetAttributes(path);
            return (attrs & FileAttributes.ReparsePoint) != 0;
        }
        catch
        {
            return false;
        }
    }

    /// <summary>True when the file looks like a DS Hub build (regular PE file + "DS Hub" product metadata).</summary>
    public static bool LooksLikeDsHubExecutable(string path)
    {
        try
        {
            if (!File.Exists(path) || IsReparsePoint(path)) return false;
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (fs.ReadByte() != 'M' || fs.ReadByte() != 'Z') return false;
            }
            var vi = FileVersionInfo.GetVersionInfo(path);
            return string.Equals(vi.ProductName?.Trim(), AppInstaller.AppDisplayName, StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }

    public static bool PathsEqual(string? a, string? b)
    {
        if (string.IsNullOrEmpty(a) || string.IsNullOrEmpty(b)) return false;
        try
        {
            return string.Equals(Path.GetFullPath(a), Path.GetFullPath(b), StringComparison.OrdinalIgnoreCase);
        }
        catch
        {
            return false;
        }
    }
}
