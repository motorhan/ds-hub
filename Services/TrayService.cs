using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using DS4Hub.Models;

namespace DS4Hub.Services;

public sealed class TrayService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _xboxItem;
    private readonly ToolStripMenuItem _ds4Item;
    private readonly ToolStripMenuItem _micMuteItem;
    private readonly ToolStripMenuItem _switchAudioItem;
    private readonly ToolStripMenuItem _toggleRunItem;
    private readonly Icon _connectedIcon;
    private readonly Icon _disconnectedIcon;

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
        _statusItem = new ToolStripMenuItem("DS Hub — Denetleyici Bekleniyor") { Enabled = false };
        var openItem = new ToolStripMenuItem("DS Hub'ı Aç");
        openItem.Click += (_, _) => OpenRequested?.Invoke();

        _xboxItem = new ToolStripMenuItem("Xbox 360 Modu");
        _xboxItem.Click += (_, _) => ModeChanged?.Invoke(VirtualOutputMode.Xbox360);

        _ds4Item = new ToolStripMenuItem("DualShock 4 Modu");
        _ds4Item.Click += (_, _) => ModeChanged?.Invoke(VirtualOutputMode.DualShock4);

        _switchAudioItem = new ToolStripMenuItem("Kontrolcü Sesine Geç (AUX & Mic)");
        _switchAudioItem.Click += (_, _) => SwitchControllerAudioRequested?.Invoke();

        _micMuteItem = new ToolStripMenuItem("Mikrofonu Sustur");
        _micMuteItem.Click += (_, _) => ToggleMicMuteRequested?.Invoke();

        _toggleRunItem = new ToolStripMenuItem("Durdur");
        _toggleRunItem.Click += (_, _) => ToggleServiceRequested?.Invoke();

        var exitItem = new ToolStripMenuItem("Çıkış");
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(_statusItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(openItem);
        menu.Items.Add(_toggleRunItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_xboxItem);
        menu.Items.Add(_ds4Item);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(_switchAudioItem);
        menu.Items.Add(_micMuteItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Icon = _disconnectedIcon,
            Text = "DS Hub",
            Visible = true,
            ContextMenuStrip = menu
        };
        _notifyIcon.DoubleClick += (_, _) => OpenRequested?.Invoke();
    }

    public void UpdateState(in ControllerState state, bool isRunning, VirtualOutputMode mode, bool micMuted = false, int connectedCount = 0, int activeSlotNumber = 1, bool audioDriverInstalled = false)
    {
        _xboxItem.Checked = mode == VirtualOutputMode.Xbox360;
        _ds4Item.Checked = mode == VirtualOutputMode.DualShock4;
        _switchAudioItem.Enabled = audioDriverInstalled;
        _micMuteItem.Enabled = audioDriverInstalled;
        _micMuteItem.Checked = audioDriverInstalled && micMuted;
        _micMuteItem.Text = audioDriverInstalled
            ? (micMuted ? "Mikrofonu Aç (Susturuldu)" : "Mikrofonu Sustur")
            : "Mikrofonu Sustur (Ses Sürücüsü Gerekli)";
        _toggleRunItem.Text = isRunning ? "Hizmeti Durdur" : "Hizmeti Başlat";

        if (connectedCount > 1)
        {
            string text = $"DS Hub • {connectedCount} Kol Bağlı";
            _notifyIcon.Icon = _connectedIcon;
            _notifyIcon.Text = text.Length > 63 ? text[..63] : text;
            _statusItem.Text = $"{connectedCount} Denetleyici Bağlı (Seçili: Kol {activeSlotNumber})";
        }
        else if (state.IsConnected)
        {
            string conn = state.ConnectionType == Ds4ConnectionType.Bluetooth ? "BT" : "USB";
            string model = state.Model is ControllerModel.DualSense or ControllerModel.DualSenseEdge ? "DS5" : "DS4";
            string text = $"DS Hub • {model} {conn} • Pil %{state.BatteryPercent}";
            _notifyIcon.Icon = _connectedIcon;
            _notifyIcon.Text = text.Length > 63 ? text[..63] : text;
            _statusItem.Text = $"{model} Bağlı ({conn}) — Pil %{state.BatteryPercent}";
        }
        else
        {
            _notifyIcon.Icon = _disconnectedIcon;
            _notifyIcon.Text = isRunning ? "DS Hub • Denetleyici Aranıyor" : "DS Hub • Durduruldu";
            _statusItem.Text = isRunning ? "Denetleyici Aranıyor..." : "Hizmet Durduruldu";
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

        return Icon.FromHandle(bmp.GetHicon());
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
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
