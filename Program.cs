using System;
using System.IO;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using System.Reflection;
using System.Text.Json;


namespace HalfSwordMouseViz
{
    internal static class Program
    {
        [STAThread]
        static void Main()
{
    ApplicationConfiguration.Initialize();

    Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

    Application.ThreadException += (_, e) => Crash(e.Exception);
    AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        Crash(e.ExceptionObject as Exception ?? new Exception("Unknown fatal error"));

    try
    {
        Application.Run(new TrayAppContext());
    }
    catch (Exception ex)
    {
        Crash(ex);
    }
}

private static void Crash(Exception ex)
{
    try
    {
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "HalfSwordMouseViz-crash.txt"), ex.ToString());
    }
    catch { /* ignore */ }

    MessageBox.Show(ex.ToString(), "HalfSwordMouseViz crashed");
}
    }

    internal enum ScreenPlacement
    {
        BottomCenter,
        BottomRight,
        BottomLeft,
        TopRight,
        TopLeft
    }

internal sealed class TrayAppContext : ApplicationContext
{
    private readonly NotifyIcon _tray;
    private readonly OverlayForm _overlay;
    private ScreenPlacement _placement = ScreenPlacement.BottomCenter;
    private double _maxSegmentSeconds = 2.0;
    // runtime-configurable
    private int _boxSizePx = 400;
    private int _marginPx = 30;
    private double _fadeSeconds = 0.7;
    private double _mouseScale = 0.35;
    public TrayAppContext()
    {
        var cfg = LoadConfig();
        _placement = cfg.Placement;
        _boxSizePx = cfg.BoxSizePx;
        _marginPx = cfg.MarginPx;
        _fadeSeconds = cfg.FadeSeconds;
        _mouseScale = cfg.MouseScale;
        _maxSegmentSeconds = cfg.MaxSegmentSeconds;    
        _overlay = new OverlayForm(_boxSizePx, _marginPx, _placement);
        _overlay.Show();
            
        var menu = new ContextMenuStrip();
        menu.ShowImageMargin = false;
        menu.ShowCheckMargin = true;
        menu.Renderer = new DarkMenuRenderer();
        menu.ForeColor = Color.White;
        menu.BackColor = Color.FromArgb(32, 32, 32);

        var title = new ToolStripMenuItem("HalfSword Mouse Visualiser") { Enabled = false };
        menu.Items.Add(title);
        menu.Items.Add(new ToolStripSeparator());

        var placementMenu = new ToolStripMenuItem("Position");
        placementMenu.DropDownItems.Add(MakePlacementItem("Bottom-centre (default)", ScreenPlacement.BottomCenter));
        placementMenu.DropDownItems.Add(MakePlacementItem("Bottom-right", ScreenPlacement.BottomRight));
        placementMenu.DropDownItems.Add(MakePlacementItem("Bottom-left", ScreenPlacement.BottomLeft));
        placementMenu.DropDownItems.Add(MakePlacementItem("Top-right", ScreenPlacement.TopRight));
        placementMenu.DropDownItems.Add(MakePlacementItem("Top-left", ScreenPlacement.TopLeft));
        menu.Items.Add(placementMenu);

        var sizeMenu = new ToolStripMenuItem("Size");
        sizeMenu.DropDownItems.Add(MakeSizeItem("250", 250));
        sizeMenu.DropDownItems.Add(MakeSizeItem("300", 300));
        sizeMenu.DropDownItems.Add(MakeSizeItem("400 (default)", 400));
        sizeMenu.DropDownItems.Add(MakeSizeItem("500", 500));
        sizeMenu.DropDownItems.Add(MakeSizeItem("600", 600));
        menu.Items.Add(sizeMenu);

        var marginMenu = new ToolStripMenuItem("Margin");
        marginMenu.DropDownItems.Add(MakeMarginItem("10", 10));
        marginMenu.DropDownItems.Add(MakeMarginItem("30 (default)", 30));
        marginMenu.DropDownItems.Add(MakeMarginItem("50", 50));
        marginMenu.DropDownItems.Add(MakeMarginItem("75", 75));
        marginMenu.DropDownItems.Add(MakeMarginItem("100", 100));
        marginMenu.DropDownItems.Add(MakeMarginItem("125", 125));
        menu.Items.Add(marginMenu);

        var scaleMenu = new ToolStripMenuItem("Mouse scale");
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.05", 0.05));
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.08", 0.08));
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.10", 0.10));
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.12", 0.12));
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.15", 0.15));
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.18", 0.18));
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.20", 0.20));
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.25", 0.25));
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.30", 0.30));
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.35 (default)", 0.35));
        scaleMenu.DropDownItems.Add(MakeScaleItem("0.45", 0.45));
        menu.Items.Add(scaleMenu);

        var lifeMenu = new ToolStripMenuItem("Curve Lifetime");
        lifeMenu.DropDownItems.Add(MakeSegmentItem("0.3s", 0.3));
        lifeMenu.DropDownItems.Add(MakeSegmentItem("0.5s", 0.5));
        lifeMenu.DropDownItems.Add(MakeSegmentItem("0.8s", 0.8));
        lifeMenu.DropDownItems.Add(MakeSegmentItem("1.0s", 1.0));
        lifeMenu.DropDownItems.Add(MakeSegmentItem("1.5s", 1.5));
        lifeMenu.DropDownItems.Add(MakeSegmentItem("2.0s (default)", 2.0));
        lifeMenu.DropDownItems.Add(MakeSegmentItem("3.0s", 3.0));
        lifeMenu.DropDownItems.Add(MakeSegmentItem("5.0s", 5.0));
        menu.Items.Add(lifeMenu); 

        var fadeMenu = new ToolStripMenuItem("Curve Fade-out");
        fadeMenu.DropDownItems.Add(MakeFadeItem("0.1s", 0.1));
        fadeMenu.DropDownItems.Add(MakeFadeItem("0.2s", 0.2));
        fadeMenu.DropDownItems.Add(MakeFadeItem("0.3s", 0.3));
        fadeMenu.DropDownItems.Add(MakeFadeItem("0.7s (default)", 0.7));
        fadeMenu.DropDownItems.Add(MakeFadeItem("1.2s", 1.2));
        fadeMenu.DropDownItems.Add(MakeFadeItem("2.0s", 2.0));
        menu.Items.Add(fadeMenu);            

        menu.Items.Add(new ToolStripSeparator());

        var quitItem = new ToolStripMenuItem("Quit");
        quitItem.Click += (_, __) => ExitThread();
        menu.Items.Add(quitItem);

        var asm = Assembly.GetExecutingAssembly();
        using var s = asm.GetManifestResourceStream("HalfSwordMouseViz.Assets.icon.ico");
        Icon trayIcon = s != null ? new Icon(s) : SystemIcons.Application;

        _tray = new NotifyIcon
        {
            Text = "Dietrich's HS Mouse Visualiser",
            Visible = true,
            ContextMenuStrip = menu,
            Icon = trayIcon
        };

        _overlay.SetMouseScale(_mouseScale);
        _overlay.SetFadeSeconds(_fadeSeconds);
        _overlay.SetMaxSegmentSeconds(_maxSegmentSeconds);

        UpdatePlacementChecks();
        UpdateSizeChecks();
        UpdateMarginChecks();
        UpdateScaleChecks();
        UpdateSegmentChecks();
        UpdateFadeChecks();
        SaveConfig();
        Application.ApplicationExit += (_, __) => Cleanup();

        
    }
    private sealed class AppConfig
{
    public ScreenPlacement Placement { get; set; } = ScreenPlacement.BottomCenter;
    public int BoxSizePx { get; set; } = 400;
    public int MarginPx { get; set; } = 30;
    public double FadeSeconds { get; set; } = 0.7;
    public double MouseScale { get; set; } = 0.35;
    public double MaxSegmentSeconds { get; set; } = 2.0;
}

private static string GetConfigDir()
{
    // published single-file: ProcessPath is "...HalfSwordMouseViz.exe"
    // dotnet run: ProcessPath is "...dotnet.exe" (so don't use that)
    var p = Environment.ProcessPath;

    if (!string.IsNullOrWhiteSpace(p) &&
        !p.EndsWith("dotnet.exe", StringComparison.OrdinalIgnoreCase))
    {
        var dir = Path.GetDirectoryName(p);
        if (!string.IsNullOrEmpty(dir))
            return dir;
    }

    return AppContext.BaseDirectory;
}

private static string ConfigPath =>
    Path.Combine(GetConfigDir(), "config.json");

private static AppConfig LoadConfig()
{
    try
    {
        if (!File.Exists(ConfigPath)) return new AppConfig();
        var json = File.ReadAllText(ConfigPath);
        return System.Text.Json.JsonSerializer.Deserialize<AppConfig>(json) ?? new AppConfig();
    }
    catch
    {
        return new AppConfig();
    }
}

private void SaveConfig()
{
    try
    {
        var dir = Path.GetDirectoryName(ConfigPath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);

        var cfg = new AppConfig
        {
            Placement = _placement,
            BoxSizePx = _boxSizePx,
            MarginPx = _marginPx,
            FadeSeconds = _fadeSeconds,
            MouseScale = _mouseScale,
            MaxSegmentSeconds = _maxSegmentSeconds
        };

        var json = System.Text.Json.JsonSerializer.Serialize(cfg, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(ConfigPath, json);
    }
    catch (Exception ex)
    {
        try
        {
            File.WriteAllText(
                Path.Combine(AppContext.BaseDirectory, "config-save-error.txt"),
                ex.ToString()
            );
        }
        catch { /* ignore */ }
    }
    }

    private ToolStripMenuItem MakePlacementItem(string text, ScreenPlacement placement)
{
    var item = new ToolStripMenuItem(text) { Tag = placement };
    item.Click += (_, __) =>
    {
        _placement = placement;
        _overlay.SetPlacement(_placement);
        UpdatePlacementChecks();
        SaveConfig();
    };
    return item;
}

private ToolStripMenuItem MakeSizeItem(string text, int size)
{
    var item = new ToolStripMenuItem(text) { Tag = size };
    item.Click += (_, __) =>
    {
        _boxSizePx = size;
        _overlay.SetWidgetGeometry(_boxSizePx, _marginPx);
        UpdateSizeChecks();
        SaveConfig();
    };
    return item;
}

private ToolStripMenuItem MakeMarginItem(string text, int margin)
{
    var item = new ToolStripMenuItem(text) { Tag = margin };
    item.Click += (_, __) =>
    {
        _marginPx = margin;
        _overlay.SetWidgetGeometry(_boxSizePx, _marginPx);
        UpdateMarginChecks();
        SaveConfig();
    };
    return item;
}

private ToolStripMenuItem MakeScaleItem(string text, double scale)
{
    var item = new ToolStripMenuItem(text) { Tag = scale };
    item.Click += (_, __) =>
    {
        _mouseScale = scale;
        _overlay.SetMouseScale(_mouseScale);
        UpdateScaleChecks();
        SaveConfig();
    };
    return item;
}

private ToolStripMenuItem MakeSegmentItem(string text, double seconds)
{
    var item = new ToolStripMenuItem(text) { Tag = seconds };
    item.Click += (_, __) =>
    {
        _maxSegmentSeconds = seconds;
        _overlay.SetMaxSegmentSeconds(_maxSegmentSeconds);
        UpdateSegmentChecks();
        SaveConfig();
    };
    return item;
}

    private ToolStripMenuItem MakeFadeItem(string text, double seconds)
    {
        var item = new ToolStripMenuItem(text) { Tag = seconds };
        item.Click += (_, __) =>
        {
            _fadeSeconds = seconds;
            _overlay.SetFadeSeconds(_fadeSeconds);
            UpdateFadeChecks();
            SaveConfig();
        };
        return item;
    }

    private void UpdatePlacementChecks()
{
    var cms = _tray.ContextMenuStrip;
    if (cms == null) return;

    foreach (ToolStripItem tsi in cms.Items)
    {
        if (tsi is not ToolStripMenuItem mi) continue;
        if (!string.Equals(mi.Text, "Position", StringComparison.OrdinalIgnoreCase)) continue;

        foreach (ToolStripItem sub in mi.DropDownItems)
        {
            if (sub is not ToolStripMenuItem sm) continue;
            if (sm.Tag is ScreenPlacement p)
                sm.Checked = (p == _placement);
        }
    }
}

private void UpdateSizeChecks()
{
    var cms = _tray.ContextMenuStrip;
    if (cms == null) return;

    foreach (ToolStripItem tsi in cms.Items)
    {
        if (tsi is not ToolStripMenuItem mi) continue;
        if (!string.Equals(mi.Text, "Size", StringComparison.OrdinalIgnoreCase)) continue;

        foreach (ToolStripItem sub in mi.DropDownItems)
        {
            if (sub is not ToolStripMenuItem sm) continue;
            if (sm.Tag is int v)
                sm.Checked = (v == _boxSizePx);
        }
    }
}

private void UpdateMarginChecks()
{
    var cms = _tray.ContextMenuStrip;
    if (cms == null) return;

    foreach (ToolStripItem tsi in cms.Items)
    {
        if (tsi is not ToolStripMenuItem mi) continue;
        if (!string.Equals(mi.Text, "Margin", StringComparison.OrdinalIgnoreCase)) continue;

        foreach (ToolStripItem sub in mi.DropDownItems)
        {
            if (sub is not ToolStripMenuItem sm) continue;
            if (sm.Tag is int v)
                sm.Checked = (v == _marginPx);
        }
    }
}

private void UpdateScaleChecks()
{
    var cms = _tray.ContextMenuStrip;
    if (cms == null) return;

    foreach (ToolStripItem tsi in cms.Items)
    {
        if (tsi is not ToolStripMenuItem mi) continue;
        if (!string.Equals(mi.Text, "Mouse scale", StringComparison.OrdinalIgnoreCase)) continue;

        foreach (ToolStripItem sub in mi.DropDownItems)
        {
            if (sub is not ToolStripMenuItem sm) continue;
            if (sm.Tag is double v)
                sm.Checked = Math.Abs(v - _mouseScale) < 0.0001;
        }
    }
}

private void UpdateSegmentChecks()
{
    var cms = _tray.ContextMenuStrip;
    if (cms == null) return;

    foreach (ToolStripItem tsi in cms.Items)
    {
        if (tsi is not ToolStripMenuItem mi) continue;
        if (!string.Equals(mi.Text, "Curve Lifetime", StringComparison.OrdinalIgnoreCase)) continue;

        foreach (ToolStripItem sub in mi.DropDownItems)
        {
            if (sub is not ToolStripMenuItem sm) continue;
            if (sm.Tag is double v)
                sm.Checked = Math.Abs(v - _maxSegmentSeconds) < 0.0001;
        }
    }
}

private void UpdateFadeChecks()
{
    var cms = _tray.ContextMenuStrip;
    if (cms == null) return;

    foreach (ToolStripItem tsi in cms.Items)
    {
        if (tsi is not ToolStripMenuItem mi) continue;
        if (!string.Equals(mi.Text, "Curve Fade-out", StringComparison.OrdinalIgnoreCase)) continue;

        foreach (ToolStripItem sub in mi.DropDownItems)
        {
            if (sub is not ToolStripMenuItem sm) continue;
            if (sm.Tag is double v)
                sm.Checked = Math.Abs(v - _fadeSeconds) < 0.0001;
        }
    }
}
    
    protected override void ExitThreadCore()
    {
        Cleanup();
        base.ExitThreadCore();
    }

    private void Cleanup()
    {
        _overlay?.Close();
        if (_tray != null)
        {
            _tray.Visible = false;
            _tray.Dispose();
        }
        SaveConfig();
    }
}

    internal sealed class OverlayForm : Form
    {
        
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
        private double _maxSegmentSeconds = 2.0;
        
        public void SetMaxSegmentSeconds(double seconds)
        {
            _maxSegmentSeconds = Math.Clamp(seconds, 0.5, 10.0);
        }
        private const string WidgetTitleText = "HS Mouse Visualizer by Dietrich";
        private const float TrailThickness = 7f;
        private const float DualStrokeSeparationPx = 6.0f; // try 2..4
        private const int VK_LBUTTON = 0x01;
        private const int VK_RBUTTON = 0x02;
        private const int VK_MBUTTON = 0x04;
        private int _size;
        private int _margin;

        private ScreenPlacement _placement;

        private readonly MouseHook _hook;
        private readonly System.Windows.Forms.Timer _renderTimer;

        // overlay behaviour private const float TrailThickness = 9f;
        private float _mouseScale = 0.35f;       // mouse delta -> box scale (shape is preserved)

        public void SetMouseScale(double scale)
        {
            _mouseScale = (float)Math.Clamp(scale, 0.05, 2.0);
        }
        private const double HoldSeconds = 1.0;  // keep full opacity after release
        private double _fadeSeconds = 0.1;  // fade-out duration after hold

        // appearance
        private const double BackgroundOpacity = 0.75; // whole window opacity (WinForms limitation)
        private const float BorderThickness = 1f;
       
        public void SetFadeSeconds(double seconds)
        {
            _fadeSeconds = Math.Clamp(seconds, 0.1, 10.0);
        }
        private static void FillRoundedRect(Graphics g, Brush brush, RectangleF rect, float radius)
{
    using var path = RoundedRectPath(rect, radius);
    g.FillPath(brush, path);
}

private static void DrawRoundedRect(Graphics g, Pen pen, RectangleF rect, float radius)
{
    using var path = RoundedRectPath(rect, radius);
    g.DrawPath(pen, path);
}

private static System.Drawing.Drawing2D.GraphicsPath RoundedRectPath(RectangleF rect, float radius)
{
    var path = new System.Drawing.Drawing2D.GraphicsPath();
    float d = radius * 2f;

    if (radius <= 0.1f)
    {
        path.AddRectangle(rect);
        path.CloseFigure();
        return path;
    }

    path.AddArc(rect.X, rect.Y, d, d, 180, 90);
    path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
    path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
    path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
    path.CloseFigure();
    return path;
}
        
        private void DrawButtonIndicators(Graphics g)
            {
                // top-left anchor
                float x = 10f, y = 10f;

                // overall mouse size
                float w = 44f;
                float h = 62f;

                // colours
                Color outline = Color.FromArgb(140, 255, 255, 255);   // same "grey" vibe as border
                Color inactiveFill = Color.FromArgb(35, 255, 255, 255);

                Color leftFill  = _lDown ? Color.FromArgb(160, Color.Blue)   : inactiveFill;
                Color rightFill = _rDown ? Color.FromArgb(160, Color.Yellow) : inactiveFill;
                Color wheelFill = _mDown ? Color.FromArgb(160, Color.White)  : inactiveFill;

                using var outlinePen = new Pen(outline, 2f);

                // mouse body (rounded capsule)
                var body = new RectangleF(x, y, w, h);
                using (var bodyBrush = new SolidBrush(Color.FromArgb(18, 255, 255, 255)))
                {
                    FillRoundedRect(g, bodyBrush, body, 8f);
                    DrawRoundedRect(g, outlinePen, body, 8f);
                }

                // split line between L/R buttons (top area only)
                float topH = h * 0.60f;
                float splitX = x + w / 2f;
                g.DrawLine(outlinePen, splitX, y + 2f, splitX, y + topH);

                // left/right button areas (more "button-ish": less rounding + inner highlight)
float btnPad = 3f;
float btnR = 6f; // smaller radius = more button-like, less oval

var leftBtn = new RectangleF(x + btnPad, y + btnPad, w / 2f - (btnPad * 1.5f), topH - btnPad);
var rightBtn = new RectangleF(splitX + 1f, y + btnPad, w / 2f - (btnPad * 1.5f), topH - btnPad);

using (var b = new SolidBrush(leftFill))
    FillRoundedRect(g, b, leftBtn, btnR);
using (var b = new SolidBrush(rightFill))
    FillRoundedRect(g, b, rightBtn, btnR);

// thin inner highlight line near top edge (looks like a separate button surface)
Color hi = Color.FromArgb(80, 255, 255, 255);
using var hiPen = new Pen(hi, 1f);

// left highlight
g.DrawLine(
    hiPen,
    leftBtn.X + 4f, leftBtn.Y + 4f,
    leftBtn.Right - 4f, leftBtn.Y + 4f
);

// right highlight
g.DrawLine(
    hiPen,
    rightBtn.X + 4f, rightBtn.Y + 4f,
    rightBtn.Right - 4f, rightBtn.Y + 4f
);

                // wheel (small vertical pill) centred
                float ww = 6f, wh = 14f;
                var wheel = new RectangleF(x + w / 2f - ww / 2f, y + topH / 2f - wh / 2f, ww, wh);
                using (var b = new SolidBrush(wheelFill))
                    FillRoundedRect(g, b, wheel, 3f);
                g.DrawRectangle(outlinePen, wheel.X, wheel.Y, wheel.Width, wheel.Height);

                // subtle bottom hint (to suggest the mouse "tail end")
                g.DrawLine(outlinePen, x + w * 0.25f, y + h - 2f, x + w * 0.75f, y + h - 2f);
            }
        public void SetWidgetGeometry(int size, int margin)
        {
            _size = size;
            _margin = margin;

            Width = _size;
            Height = _size;

            Reposition();
            ClearTrails(); // keeps things sane after resize
        }
        private void EndIfReleased()
        {
            bool lDown = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
            bool rDown = (GetAsyncKeyState(VK_RBUTTON) & 0x8000) != 0;
            bool mDown = (GetAsyncKeyState(VK_MBUTTON) & 0x8000) != 0;

            if (!lDown && _activeLeft != null) { _activeLeft.EndedAtUtc = DateTime.UtcNow; _activeLeft = null; }
            if (!rDown && _activeRight != null) { _activeRight.EndedAtUtc = DateTime.UtcNow; _activeRight = null; }
            if (!mDown && _activeMiddle != null) { _activeMiddle.EndedAtUtc = DateTime.UtcNow; _activeMiddle = null; }
        }
        private sealed class Stroke
        {
            public readonly List<PointF> Points = new();
            public Btn Button;
            public Color BaseColor;
            public DateTime? EndedAtUtc; // null while active

            public DateTime StartedAtUtc;
        }

        private readonly List<Stroke> _strokes = new();
        private Stroke? _activeLeft;
        private Stroke? _activeRight;
        private Stroke? _activeMiddle;
        private PointF _cursor;
        private volatile bool _lDown;
        private volatile bool _rDown;
        private volatile bool _mDown;
        // multi-monitor anchor: use the monitor where the cursor is when a stroke starts
        private Screen? _anchorScreen = Screen.PrimaryScreen;

        public OverlayForm(int size, int margin, ScreenPlacement placement)
        {
            
            _size = size;
            _margin = margin;
            _placement = placement;
           

            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;

            Width = _size;
            Height = _size;

            BackColor = Color.Black;
            Opacity = BackgroundOpacity;

            DoubleBuffered = true;

            Reposition();

            _hook = new MouseHook();
            _hook.OnMouseMove += Hook_OnMouseMove;
            _hook.Start();

            _renderTimer = new System.Windows.Forms.Timer { Interval = 16 };
            _renderTimer.Tick += (_, __) =>
                {
                    EndIfReleased();
                    PruneFadedStrokes();

                    if (_strokes.Count > 0 || _lDown || _rDown || _mDown)
                        Invalidate();
                };
            _renderTimer.Start();

            Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (_, __) => Reposition();
            

        }

        public void SetPlacement(ScreenPlacement placement)
        {
            _placement = placement;
            Reposition();
        }

        public void ClearTrails()
{
            _strokes.Clear();

            _activeLeft = null;
            _activeRight = null;
            _activeMiddle = null;

            _cursor = new PointF(_size / 2f, _size / 2f);
            Invalidate();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            ClearTrails();
        }

        private void Hook_OnMouseMove(int dx, int dy, bool lDown, bool rDown, bool mDown)
            {
                _lDown = lDown;
                _rDown = rDown;
                _mDown = mDown;
                bool anyDown = lDown || rDown || mDown;
                bool anyActive = _activeLeft != null || _activeRight != null || _activeMiddle != null;

                // start of a new "session" (no buttons were active, now at least one is down)
                if (anyDown && !anyActive)
                            {
                // if a previous curve exists, kill it immediately when a new session starts
                if (_strokes.Count > 0)
                    _strokes.Clear();

                _anchorScreen = Screen.FromPoint(Cursor.Position);
                if (IsHandleCreated)
                    BeginInvoke((Action)Reposition);
                else
                    Reposition();

                _cursor = new PointF(_size / 2f, _size / 2f);
            }
                // button transitions: start strokes
                if (lDown && _activeLeft == null)
                {
                    _activeLeft = NewStroke(Btn.Left);
                    _activeLeft.Points.Add(_cursor);
                    _strokes.Add(_activeLeft);
                }

                if (rDown && _activeRight == null)
                {
                    _activeRight = NewStroke(Btn.Right);
                    _activeRight.Points.Add(_cursor);
                    _strokes.Add(_activeRight);
                }

                if (mDown && _activeMiddle == null)
                {
                    _activeMiddle = NewStroke(Btn.Middle);
                    _activeMiddle.Points.Add(_cursor);
                    _strokes.Add(_activeMiddle);
                }

                // apply movement only while at least one button is held
                if (!anyDown)
                    return;

                _cursor = new PointF(_cursor.X + dx * _mouseScale, _cursor.Y + dy * _mouseScale);
                float pad = 6f + (TrailThickness / 2f) + DualStrokeSeparationPx; // keep inside border
                _cursor = new PointF(
                    Math.Clamp(_cursor.X, pad, _size - pad),
                    Math.Clamp(_cursor.Y, pad, _size - pad)
                );
                // append the same point to all currently-held buttons -> "double curve" when both held
                var now = DateTime.UtcNow;

                if (lDown && _activeLeft != null && (now - _activeLeft.StartedAtUtc).TotalSeconds > _maxSegmentSeconds)
                {
                    _activeLeft.EndedAtUtc = now;
                    _activeLeft = NewStroke(Btn.Left);
                    _activeLeft.Points.Add(_cursor);
                    _strokes.Add(_activeLeft);
                }

                if (rDown && _activeRight != null && (now - _activeRight.StartedAtUtc).TotalSeconds > _maxSegmentSeconds)
                {
                    _activeRight.EndedAtUtc = now;
                    _activeRight = NewStroke(Btn.Right);
                    _activeRight.Points.Add(_cursor);
                    _strokes.Add(_activeRight);
                }

                if (mDown && _activeMiddle != null && (now - _activeMiddle.StartedAtUtc).TotalSeconds > _maxSegmentSeconds)
                {
                    _activeMiddle.EndedAtUtc = now;
                    _activeMiddle = NewStroke(Btn.Middle);
                    _activeMiddle.Points.Add(_cursor);
                    _strokes.Add(_activeMiddle);
                }
                
                // append the current point to all held buttons
                if (lDown && _activeLeft != null)
                    AddSmoothedPoint(_activeLeft, _cursor);

                if (rDown && _activeRight != null)
                    AddSmoothedPoint(_activeRight, _cursor);

                if (mDown && _activeMiddle != null)
                    AddSmoothedPoint(_activeMiddle, _cursor);

                // button transitions: end strokes
                if (!lDown && _activeLeft != null)
                {
                    _activeLeft.EndedAtUtc = DateTime.UtcNow;
                    _activeLeft = null;
                }

                if (!rDown && _activeRight != null)
                {
                    _activeRight.EndedAtUtc = DateTime.UtcNow;
                    _activeRight = null;
                }

                if (!mDown && _activeMiddle != null)
                {
                    _activeMiddle.EndedAtUtc = DateTime.UtcNow;
                    _activeMiddle = null;
                }

                if (!IsDisposed && IsHandleCreated)
                    BeginInvoke((Action)Invalidate);
            }

            private static void AddSmoothedPoint(Stroke s, PointF to)
{
    // if this is the first point, just add it
    if (s.Points.Count == 0)
    {
        s.Points.Add(to);
        return;
    }

    var from = s.Points[^1];

    float dx = to.X - from.X;
    float dy = to.Y - from.Y;
    float dist = MathF.Sqrt(dx * dx + dy * dy);

    // smaller step = smoother but more points; 2px is a good compromise
    int steps = (int)(dist / 2f);
    if (steps < 1) steps = 1;

    for (int i = 1; i <= steps; i++)
    {
        float t = i / (float)steps;
        var p = new PointF(from.X + dx * t, from.Y + dy * t);
        s.Points.Add(p);
    }

    if (s.Points.Count > 4000)
        s.Points.RemoveRange(0, 1000);
}

            

        private enum Btn { Left, Right, Middle }

        private Stroke NewStroke(Btn btn)
        {
            return new Stroke
            {
                Button = btn,
                StartedAtUtc = DateTime.UtcNow,
                BaseColor = btn switch
                {
                    Btn.Left => Color.Blue,
                    Btn.Right => Color.Yellow,
                    Btn.Middle => Color.White,
                    _ => Color.White
                }
            };
        }

        private void PruneFadedStrokes()
        {
            var now = DateTime.UtcNow;
            for (int i = _strokes.Count - 1; i >= 0; i--)
            {
                var s = _strokes[i];
                if (s.EndedAtUtc == null) continue;

                var age = (now - s.EndedAtUtc.Value).TotalSeconds;
                if (age > HoldSeconds + _fadeSeconds)
                _strokes.RemoveAt(i);
            }
        }

        private float StrokeAlpha(Stroke s)
        {
            if (s.EndedAtUtc == null) return 1f;

            var age = (DateTime.UtcNow - s.EndedAtUtc.Value).TotalSeconds;

            if (age <= HoldSeconds) return 1f;

            var t = (age - HoldSeconds) / _fadeSeconds; // 0..1
            t = Math.Clamp(t, 0.0, 1.0);

            // faster fade "feel" (opacity drops quicker at the start)
            const double FadeExponent = 3.0;  // try 2.0..4.0
            var a = Math.Pow(1.0 - t, FadeExponent);

            return (float)a;
        }

        private void Reposition()
        {
            var s = _anchorScreen
        ?? Screen.PrimaryScreen
        ?? (Screen.AllScreens.Length > 0 ? Screen.AllScreens[0] : null);

        if (s == null) return;

        var screen = s.WorkingArea;

            int x = _placement switch
            {
                ScreenPlacement.BottomCenter => screen.Left + (screen.Width - _size) / 2,
                ScreenPlacement.BottomRight or ScreenPlacement.TopRight => screen.Right - _margin - _size,
                ScreenPlacement.BottomLeft  or ScreenPlacement.TopLeft  => screen.Left + _margin,
                _ => screen.Left + (screen.Width - _size) / 2
            };

            int y = _placement switch
            {
                ScreenPlacement.BottomCenter or ScreenPlacement.BottomRight or ScreenPlacement.BottomLeft
                    => screen.Bottom - _margin - _size,

                ScreenPlacement.TopRight or ScreenPlacement.TopLeft
                    => screen.Top + _margin,

                _ => screen.Bottom - _margin - _size
            };

            Location = new Point(x, y);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
           
            var g = e.Graphics;
             g.Clear(Color.Black);
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using var titleBrush = new SolidBrush(Color.FromArgb(140, 255, 255, 255)); // same as border-ish
            using var titleFont = new Font("Segoe UI", 8f, FontStyle.Regular, GraphicsUnit.Point);

            var sz = g.MeasureString(WidgetTitleText, titleFont);
            float tx = (_size - sz.Width) / 2f;
            float ty = _size - sz.Height - 6f; // close to bottom border

            g.DrawString(WidgetTitleText, titleFont, titleBrush, tx, ty);
            // border
            using (var borderPen = new Pen(Color.White, BorderThickness))
                g.DrawRectangle(borderPen, 1, 1, _size - 2, _size - 2);

            // centre marker
            using (var centrePen = new Pen(Color.FromArgb(130, 255, 255, 255), 1f))
            {
                float cx = _size / 2f;
                float cy = _size / 2f;
                g.DrawLine(centrePen, cx - 6, cy, cx + 6, cy);
                g.DrawLine(centrePen, cx, cy - 6, cx, cy + 6);
            }
            DrawButtonIndicators(g);
            // strokes
            foreach (var s in _strokes)
            {
            if (s.Points.Count < 2) continue;

            float alpha = StrokeAlpha(s);
            int a = Math.Clamp((int)(alpha * 255f), 0, 255);

            using var pen = new Pen(Color.FromArgb(a, s.BaseColor), TrailThickness);

            // left/right get opposite sides of the same path; middle stays centred
            float side = s.Button switch
            {
                Btn.Left => -1f,
                Btn.Right => 1f,
                _ => 0f
            };

            // build offset points per-vertex, then draw as one continuous polyline
var pts = s.Points;
int n = pts.Count;

float sideSign = s.Button switch
{
    Btn.Left => -1f,
    Btn.Right => 1f,
    _ => 0f
};

if (n >= 2)
{
    var off = new PointF[n];

    for (int i = 0; i < n; i++)
    {
        var prev = pts[Math.Max(i - 1, 0)];
        var curr = pts[i];
        var next = pts[Math.Min(i + 1, n - 1)];

        // averaged direction (prev -> next)
        float dx = next.X - prev.X;
        float dy = next.Y - prev.Y;

        float len = MathF.Sqrt(dx * dx + dy * dy);

        // fallback if we somehow got a degenerate vector
        if (len < 0.0001f)
        {
            dx = curr.X - prev.X;
            dy = curr.Y - prev.Y;
            len = MathF.Sqrt(dx * dx + dy * dy);
        }
        if (len < 0.0001f)
        {
            dx = next.X - curr.X;
            dy = next.Y - curr.Y;
            len = MathF.Sqrt(dx * dx + dy * dy);
        }

        float ox = 0f, oy = 0f;
        if (len >= 0.0001f && sideSign != 0f)
        {
            // unit normal
            float nx = -dy / len;
            float ny = dx / len;

            ox = nx * DualStrokeSeparationPx * sideSign;
            oy = ny * DualStrokeSeparationPx * sideSign;
        }

        off[i] = new PointF(curr.X + ox, curr.Y + oy);
    }

    // draw as one continuous polyline so joints connect cleanly
    pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
    pen.StartCap = System.Drawing.Drawing2D.LineCap.Round;
    pen.EndCap   = System.Drawing.Drawing2D.LineCap.Round;

    g.DrawLines(pen, off);
}

}



}

        // click-through + don't steal focus
        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                const int WS_EX_TRANSPARENT = 0x00000020;
                const int WS_EX_TOOLWINDOW  = 0x00000080;
                const int WS_EX_NOACTIVATE  = 0x08000000;

                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TRANSPARENT | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _renderTimer?.Stop();
                _renderTimer?.Dispose();
                _hook?.Dispose();
            }
            base.Dispose(disposing);
        }
    }

    internal sealed class MouseHook : IDisposable
    {
        public event Action<int, int, bool, bool, bool>? OnMouseMove;

        private IntPtr _hookId = IntPtr.Zero;
        private LowLevelMouseProc? _proc;

        private int _lastX;
        private int _lastY;
        private bool _haveLast;

        public void Start()
        {
              _proc = HookCallback;
            _hookId = SetHook(_proc);

            if (_hookId == IntPtr.Zero)
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error(), "SetWindowsHookEx failed");
        }
        public void Dispose()
        {
            if (_hookId != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hookId);
                _hookId = IntPtr.Zero;
            }
        }

        private IntPtr SetHook(LowLevelMouseProc proc)
            {
                // For WH_MOUSE_LL this is sufficient and works reliably in single-file published apps.
                IntPtr hMod = GetModuleHandle(null);
                return SetWindowsHookEx(WH_MOUSE_LL, proc, hMod, 0);
            }

        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_MOUSEMOVE)
            {
                var hookStruct = Marshal.PtrToStructure<MSLLHOOKSTRUCT>(lParam);

                int x = hookStruct.pt.x;
                int y = hookStruct.pt.y;

                int dx = 0, dy = 0;
                if (_haveLast)
                {
                    dx = x - _lastX;
                    dy = y - _lastY;
                }
                _lastX = x;
                _lastY = y;
                _haveLast = true;

                bool lDown = (GetAsyncKeyState(VK_LBUTTON) & 0x8000) != 0;
                bool rDown = (GetAsyncKeyState(VK_RBUTTON) & 0x8000) != 0;
                bool mDown = (GetAsyncKeyState(VK_MBUTTON) & 0x8000) != 0;

                OnMouseMove?.Invoke(dx, dy, lDown, rDown, mDown);
            }

            return CallNextHookEx(_hookId, nCode, wParam, lParam);
        }

        private const int WH_MOUSE_LL = 14;
        private const int WM_MOUSEMOVE = 0x0200;

        private const int VK_LBUTTON = 0x01;
        private const int VK_RBUTTON = 0x02;
        private const int VK_MBUTTON = 0x04;

        private delegate IntPtr LowLevelMouseProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int x; public int y; }

        [StructLayout(LayoutKind.Sequential)]
        private struct MSLLHOOKSTRUCT
        {
            public POINT pt;
            public uint mouseData;
            public uint flags;
            public uint time;
            public IntPtr dwExtraInfo;
        }

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelMouseProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        private static extern IntPtr GetModuleHandle(string? lpModuleName);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);
    }

    internal sealed class DarkMenuRenderer : ToolStripRenderer
    {
        private static readonly Color Bg = Color.FromArgb(32, 32, 32);
        private static readonly Color BgHover = Color.FromArgb(55, 55, 55);
        private static readonly Color Sep = Color.FromArgb(80, 80, 80);
        private static readonly Color Text = Color.White;
        private static readonly Color Border = Color.FromArgb(65, 65, 65);

        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
            => e.Graphics.Clear(Bg);

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            using var p = new Pen(Border);
            var r = new Rectangle(0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
            e.Graphics.DrawRectangle(p, r);
        }

        protected override void OnRenderImageMargin(ToolStripRenderEventArgs e)
        {
            // remove the default margin painting entirely
            // (prevents odd light artifacts near separators)
            using var b = new SolidBrush(Bg);
            e.Graphics.FillRectangle(b, e.AffectedBounds);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            var r = new Rectangle(Point.Empty, e.Item.Size);
            using var b = new SolidBrush(e.Item.Selected ? BgHover : Bg);
            e.Graphics.FillRectangle(b, r);
        }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            // one clean line, centred vertically
            int y = e.Item.Height / 2;
            using var p = new Pen(Sep);
            e.Graphics.DrawLine(p, 8, y, e.Item.Width - 8, y);
        }
    }
}
