using System.Diagnostics;

namespace DS4Hub.Core;

public sealed record VirtualCableInstallResult(bool Success, bool NeedsReboot, string Message);

/// <summary>
/// VB-CABLE (VB-Audio Virtual Cable, donationware) is NOT redistributed with DS Hub: its license does not
/// allow bundling it inside third-party applications. DS Hub opens the official download page and then
/// detects the driver automatically once the user has installed it.
/// </summary>
public static class VirtualAudioDriverInstaller
{
    public const string OfficialPageUrl = "https://vb-audio.com/Cable/";

    public static bool OpenOfficialDownloadPage(out string error)
    {
        error = string.Empty;
        try
        {
            Process.Start(new ProcessStartInfo { FileName = OfficialPageUrl, UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
    }

    /// <summary>
    /// Opens the official VB-CABLE page and waits (polling the Windows audio endpoints) until the user has
    /// installed the driver, the timeout elapses or <paramref name="ct"/> is cancelled.
    /// </summary>
    public static async Task<VirtualCableInstallResult> OpenPageAndWaitForInstallAsync(
        Action<string> reportProgress,
        ControllerAudioManager audioManager,
        TimeSpan timeout,
        CancellationToken ct = default)
    {
        if (audioManager.RefreshEndpoints().VirtualCableFound)
            return new VirtualCableInstallResult(true, false, AppLocalization.T("Vb_AlreadyInstalled"));

        if (!OpenOfficialDownloadPage(out string err))
            return new VirtualCableInstallResult(false, false, AppLocalization.F("Vb_PageOpenFailed", OfficialPageUrl, err));

        reportProgress(AppLocalization.T("Vb_PageOpened"));

        try
        {
            var deadline = DateTime.UtcNow + timeout;
            while (DateTime.UtcNow < deadline)
            {
                await Task.Delay(2000, ct);
                var snap = audioManager.RefreshEndpoints();
                if (snap.VirtualCableFound)
                {
                    return new VirtualCableInstallResult(true, false,
                        AppLocalization.F("Vb_Detected", snap.VirtualCablePlaybackName));
                }
            }
        }
        catch (OperationCanceledException)
        {
            return new VirtualCableInstallResult(false, false, AppLocalization.T("Vb_WaitCancelled"));
        }

        // VB-CABLE asks for a reboot after installation; detection then happens on the next start
        return new VirtualCableInstallResult(false, true, AppLocalization.T("Vb_NotDetectedYet"));
    }
}
