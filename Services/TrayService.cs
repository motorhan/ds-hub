using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DS4Hub.Core;
using DS4Hub.Models;

namespace DS4Hub.Services;

public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _openItem;
    private readonly ToolStripMenuItem _xboxItem;
    private readonly ToolStripMenuItem _ds4Item;
    private readonly ToolStripMenuItem _micMuteItem;
    private readonly ToolStripMenuItem _switchAudioItem;
    private readonly ToolStripMenuItem _toggleRunItem;
    private readonly ToolStripMenuItem _exitItem;
    private readonly ContextMenuStrip _menu;
    private readonly Icon _connectedIcon;
    private readonly Icon _disconnectedIcon;
    private string _lastIconText = string.Empty;
    private Icon? _lastIcon;

    public event Action? OpenRequested;
    public event Action<VirtualOutputMode>? ModeChanged;
    public event Action? ToggleMicMuteRequested;
    public event Action? SwitchControllerAudioRequested;
    public event Action? ToggleServiceRequested;
    public event Action? ExitRequested;

    public TrayService()
    {
        _connectedIcon = CreateTrayIcon(connected: true);
        _disconnectedIcon = CreateTrayIcon(connected: false);

        var menu = new ContextMenuStrip();
        _menu = menu;
        _statusItem = new ToolStripMenuItem(AppLocalization.T("Tray_Waiting")) { Enabled = false };
        _openItem = new ToolStripMenuItem(AppLocalization.T("Tray_Open"));
        _openItem.Click += (_, _) => OpenRequested?.Invoke();

        _xboxItem = new ToolStripMenuItem(AppLocalization.T("Tray_Xbox"));
        _xboxItem.Click += (_, _) => ModeChanged?.Invoke(VirtualOutputMode.Xbox360);

        _ds4Item = new ToolStripMenuItem(AppLocalization.T("Tray_Ds4"));
        _ds4Item.Click += (_, _) => ModeChanged?.Invoke(VirtualOutputMode.DualShock4);

        _switchAudioItem = new ToolStripMenuItem(AppLocalization.T("Tray_SwitchAudio"));
        _switchAudioItem.Click += (_, _) => SwitchControllerAudioRequested?.Invoke();

        _micMuteItem = new ToolStripMenuItem(AppLocalization.T("Tray_MuteMic"));
        _micMuteItem.Click += (_, _) => ToggleMicMuteRequested?.Invoke();

        _toggleRunItem = new ToolStripMenuItem(AppLocalization.T("Tray_Stop"));
        _toggleRunItem.Click += (_, _) => ToggleServiceRequested?.Invoke();

        _exitItem = new ToolStripMenuItem(AppLocalization.T("Tray_Exit"));
        _exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(_statusItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_openItem);
        menu.Items.Add(_toggleRunItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_xboxItem);
        menu.Items.Add(_ds4Item);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_switchAudioItem);
        menu.Items.Add(_micMuteItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _disconnectedIcon,
            Text = "DS Hub",
            Visible = true,
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += (_, _) => OpenRequested?.Invoke();
    }

    public void RefreshLocalization()
    {
        _openItem.Text = AppLocalization.T("Tray_Open");
        _xboxItem.Text = AppLocalization.T("Tray_Xbox");
        _ds4Item.Text = AppLocalization.T("Tray_Ds4");
        _switchAudioItem.Text = AppLocalization.T("Tray_SwitchAudio");
        _exitItem.Text = AppLocalization.T("Tray_Exit");
        _toggleRunItem.Text = AppLocalization.T("Tray_Stop");
        _micMuteItem.Text = AppLocalization.T("Tray_MuteMic");
        _statusItem.Text = AppLocalization.T("Tray_Waiting");
        _lastIconText = string.Empty; // force the next UpdateState() to rewrite the tooltip
    }

    /// <summary>Only touch the shell icon/tooltip when they actually change (each set is a Shell_NotifyIcon call).</summary>
    private void SetIcon(Icon icon, string text)
    {
        if (text.Length > 63) text = text[..63];
        if (!ReferenceEquals(icon, _lastIcon))
        {
            _notifyIcon.Icon = icon;
            _lastIcon = icon;
        }
        if (!string.Equals(text, _lastIconText, StringComparison.Ordinal))
        {
            _notifyIcon.Text = text;
            _lastIconText = text;
        }
    }

    public void UpdateState(in ControllerState state, bool isRunning, VirtualOutputMode mode, bool micMuted = false, int connectedCount = 0, int activeSlotNumber = 1, bool audioDriverInstalled = false)
    {
        _xboxItem.Checked = mode == VirtualOutputMode.Xbox360;
        _ds4Item.Checked = mode == VirtualOutputMode.DualShock4;
        _switchAudioItem.Enabled = audioDriverInstalled;
        _micMuteItem.Enabled = audioDriverInstalled;
        _micMuteItem.Checked = audioDriverInstalled && micMuted;
        _micMuteItem.Text = audioDriverInstalled
            ? AppLocalization.T(micMuted ? "Tray_UnmuteMic" : "Tray_MuteMic")
            : AppLocalization.T("Tray_MuteNoDrv");
        _toggleRunItem.Text = AppLocalization.T(isRunning ? "Tray_Stop" : "Tray_Start");

        if (connectedCount > 1)
        {
            SetIcon(_connectedIcon, $"DS Hub • {connectedCount}");
            _statusItem.Text = AppLocalization.F("Status_MultiConnected", connectedCount, AppLocalization.F("Slot_Label", activeSlotNumber), "USB/BT");
        }
        else if (state.IsConnected)
        {
            string conn = state.ConnectionType == Ds4ConnectionType.Bluetooth ? "BT" : "USB";
            string model = state.Model switch
            {
                ControllerModel.DualSenseEdge => "Edge",
                ControllerModel.DualSense => "DS5",
                _ => "DS4"
            };
            string pct = AppLocalization.Pct(state.BatteryPercent);
            SetIcon(_connectedIcon, $"DS Hub • {model} {conn} • {pct}");
            _statusItem.Text = $"{model} ({conn}) — {pct}";
        }
        else
        {
            string status = AppLocalization.T(isRunning ? "Status_Searching" : "Status_Stopped");
            SetIcon(_disconnectedIcon, $"DS Hub • {status}");
            _statusItem.Text = status;
        }
    }

    private static Icon CreateTrayIcon(bool connected)
    {
        using var bmp = new Bitmap(32, 32);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        // Rounded dark badge
        using var bgBrush = new SolidBrush(Color.FromArgb(24, 28, 38));
        using var borderPen = new Pen(connected ? Color.FromArgb(79, 140, 255) : Color.FromArgb(90, 100, 120), 2f);
        g.FillEllipse(bgBrush, 2, 2, 28, 28);
        g.DrawEllipse(borderPen, 2, 2, 28, 28);

        // Minimal gamepad silhouette
        using var padBrush = new SolidBrush(Color.White);
        g.FillRoundedRectangle(padBrush, 8, 12, 16, 9, 4);

        // Status dot
        using var dotBrush = new SolidBrush(connected ? Color.FromArgb(34, 197, 94) : Color.FromArgb(148, 163, 184));
        g.FillEllipse(dotBrush, 21, 21, 9, 9);

        // Icon.FromHandle does not own the HICON: clone into a managed icon and destroy the native handle
        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var tmp = Icon.FromHandle(hIcon);
            return (Icon)tmp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    [System.Runtime.InteropServices.DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _menu.Dispose();
        _connectedIcon.Dispose();
        _disconnectedIcon.Dispose();
    }
}

internal static class GraphicsExtensions
{
    public static void FillRoundedRectangle(this Graphics g, Brush brush, float x, float y, float w, float h, float r)
    {
        using var path = new GraphicsPath();
        float d = r * 2;
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x + w - d, y, d, d, 270, 90);
        path.AddArc(x + w - d, y + h - d, d, d, 0, 90);
        path.AddArc(x, y + h - d, d, d, 90, 90);
        path.CloseFigure();
        g.FillPath(brush, path);
    }
}
