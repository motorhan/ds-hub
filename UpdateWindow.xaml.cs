using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using DS4Hub.Core;
using WpfBrush = System.Windows.Media.Brush;

namespace DS4Hub;

public partial class UpdateWindow : Window
{
    private readonly AppUpdateInfo _info;
    private CancellationTokenSource? _downloadCts;
    private bool _isDownloading;
    private bool _isClosed;

    public bool UpdateLaunched { get; private set; }

    public UpdateWindow(AppUpdateInfo info)
    {
        _info = info;
        InitializeComponent();
        SourceInitialized += (_, _) => WindowChrome11.ApplyDarkTitleBar(this);

        CurrentVerText.Text = AppUpdater.FormatVersion(info.CurrentVersion);
        LatestVerText.Text = AppUpdater.FormatVersion(info.LatestVersion);
        NotesText.Text = info.ReleaseNotes;
        AssetSizeText.Text = info.AssetSizeBytes > 0
            ? $"{info.AssetSizeBytes / (1024.0 * 1024.0):0.0} MB"
            : string.Empty;

        if (string.IsNullOrWhiteSpace(info.DownloadUrl))
            UpdateNowBtn.IsEnabled = false;

        Closing += (_, _) =>
        {
            _isClosed = true;
            try { _downloadCts?.Cancel(); } catch { }
        };
    }

    private void CloseWithResult(bool result)
    {
        if (_isClosed) return;
        _isClosed = true;
        try { DialogResult = result; }
        catch (InvalidOperationException) { }
        Close();
    }

    private async void UpdateNowBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            await RunUpdateAsync();
        }
        catch (Exception ex)
        {
            // async void must never let an exception escape (would crash the app)
            _isDownloading = false;
            if (_isClosed) return;
            StatusText.Foreground = (WpfBrush)FindResource("DangerBrush");
            StatusText.Text = ex.Message;
            UpdateNowBtn.IsEnabled = !string.IsNullOrWhiteSpace(_info.DownloadUrl);
            OpenBrowserBtn.IsEnabled = true;
        }
    }

    private async Task RunUpdateAsync()
    {
        if (_isDownloading || _isClosed) return;
        _isDownloading = true;
        UpdateNowBtn.IsEnabled = false;
        OpenBrowserBtn.IsEnabled = false;
        ProgressPanel.Visibility = Visibility.Visible;
        StatusText.Foreground = (WpfBrush)FindResource("AccentBrush");
        StatusText.Text = AppLocalization.F("Upd_Downloading", 0, 0, _info.AssetSizeBytes / (1024.0 * 1024.0));

        _downloadCts?.Dispose();
        _downloadCts = new CancellationTokenSource();
        var (ok, path, sha, err) = await AppUpdater.DownloadUpdateAsync(
            _info,
            (pct, dl, total) => Dispatcher.BeginInvoke(() =>
            {
                if (_isClosed) return;
                if (ProgressTrack.ActualWidth > 0)
                    ProgressFill.Width = ProgressTrack.ActualWidth * (pct / 100.0);
                double dlMb = dl / (1024.0 * 1024.0);
                double totMb = total > 0 ? total / (1024.0 * 1024.0) : dlMb;
                StatusText.Text = AppLocalization.F("Upd_Downloading", pct, dlMb, totMb);
            }),
            _downloadCts.Token);

        _downloadCts.Dispose();
        _downloadCts = null;

        if (_isClosed)
        {
            // Window was closed mid-download: never launch the updater, just drop the partial/complete file
            AppUpdater.CleanupDownloadedUpdate();
            return;
        }

        if (ok && !string.IsNullOrEmpty(path) && !string.IsNullOrEmpty(sha))
        {
            StatusText.Text = AppLocalization.T("Upd_Applying");
            StatusText.Foreground = (WpfBrush)FindResource("SuccessBrush");
            if (AppUpdater.LaunchDownloadedUpdater(path, sha, out string launchErr))
            {
                UpdateLaunched = true;
                CloseWithResult(true);
                return;
            }
            err = launchErr;
            AppUpdater.CleanupDownloadedUpdate();
        }

        _isDownloading = false;
        StatusText.Foreground = (WpfBrush)FindResource("DangerBrush");
        StatusText.Text = string.IsNullOrEmpty(err) ? AppLocalization.T("Upd_InvalidFileError") : err;
        UpdateNowBtn.IsEnabled = !string.IsNullOrWhiteSpace(_info.DownloadUrl);
        OpenBrowserBtn.IsEnabled = true;
    }

    private void OpenBrowserBtn_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = string.IsNullOrWhiteSpace(_info.HtmlUrl) ? AppUpdater.ReleasesPageUrl : _info.HtmlUrl,
                UseShellExecute = true
            });
        }
        catch { }
    }

    private void LaterBtn_Click(object sender, RoutedEventArgs e)
    {
        try { _downloadCts?.Cancel(); } catch { }
        CloseWithResult(false);
    }

}
