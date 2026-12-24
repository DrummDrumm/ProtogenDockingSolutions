using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Sandbox.Game.World;
#if !LINUX
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;
#endif

namespace ProtogenDocking;

/// <summary>
/// The Docking Assist on a second screen (setting SecondScreen, /dock screen): a window of its own on another monitor,
/// drawn with GDI+ from the same drawing code as the LCDs (no live camera picture). It joins the Protogen second screen
/// (<see cref="SecondScreenHub"/>), shared with the other Protogen plugins: one row of buttons across the top of
/// that screen shows or hides each plugin's window. Hiding it there (or with its close button) isn't saved: the setting
/// stays on, the bar brings it back, and the next world opens it again. With "Hide until needed" (SecondScreenAuto) it's
/// up only while there is a dock to approach (<see cref="ScreenAuto"/>).
/// It never uses the monitor the game is on. With only that one it doesn't activate: no window, no row of buttons. The
/// setting stays as it is, so it opens by itself once a second monitor is there, and closes when that one is unplugged.
/// Windows only: on Linux (Pulsar defines LINUX) there is no WinForms, so it is left out.
/// </summary>
internal static class DockSecondScreen
{
    public const string HubName = "Docking Solutions";
    private static SecondScreenHub hub;
    private static bool hidden;
    private static readonly ScreenAuto auto = new ScreenAuto();
    private static bool Auto => DockConfig.Global.SecondScreenAuto;
    /// <summary>Another plugin's second screen is on too (hub v3: a shown window then always fills its place). Kept from the last layout pass.</summary>
    private static bool sharedNow;

    /// <summary>The shared second screen, for the settings' 2nd Screen tab.</summary>
    public static SecondScreenHub Hub => hub;

    public const string NeedsMonitor = "Needs a second monitor";
    /// <summary>There is a monitor without the game on it, as last looked at (twice a second): without one nothing here activates.</summary>
    public static bool HasMonitor { get; private set; }
    private static double nextCount;

    private static void CountMonitors()
    {
        nextCount = DockClock.Now + 0.5;
        HasMonitor = SecondScreenHub.Available;
    }

    /// <summary>Switched on (the saved setting).</summary>
    private static bool On => DockConfig.Global.SecondScreen;
    /// <summary>Switched on, and there is a second monitor for it.</summary>
    public static bool Wanted => On && HasMonitor;

    public static void Load()
    {
        CountMonitors();
        hub = new SecondScreenHub(HubName, SecondScreenHub.DockingOrder, () => Wanted && MySession.Static != null, () => IsOpen, SetShown,
            () => Math.Max(10, Math.Min(70, DockConfig.Global.SecondScreenShare)), PlaceFromHub, () => IsOpen && (sharedNow || Full), Get, SetKey);
        hub.Load();
    }

    public static void Unload()
    {
        Stop();
        hub?.Unload();
        Close();
    }

    /// <summary>The setting / command: on or off (saved).</summary>
    public static void Set(bool on)
    {
        hidden = false;
        auto.Reset();
        DockConfig.ChangeGlobal(s => s.SecondScreen = on);
        if (!on) Close();
    }

    /// <summary>Hub v2: another plugin's settings page (Virtual Displays) reads this one's second-screen settings.</summary>
    private static object Get(string key)
    {
        var s = DockConfig.Global;
        switch (key)
        {
            case "On": return s.SecondScreen;
            case "Share": return Math.Max(10, Math.Min(70, s.SecondScreenShare));
            case "Fill": return s.SecondScreenFill;
            case "Auto": return s.SecondScreenAuto;
            case "Monitor": return s.SecondScreenMonitor ?? "";
            case "Device": return CurrentDevice();
            default: return null;
        }
    }

    /// <summary>Hub v2: ...and changes them (game thread): saved, and applied at once.</summary>
    private static void SetKey(string key, object value)
    {
        switch (key)
        {
            case "On": if (value is bool on) Set(on); break;
            case "Share": if (value is int pct) SetShare(pct); break;
            case "Fill": if (value is bool fill) SetFillSetting(fill); break;
            case "Auto": if (value is bool hide) SetAuto(hide); break;
            case "Monitor": if (value is string dev) SetMonitor(dev); break;
        }
    }

    /// <summary>Its share beside the 3D Star Map (10-70 %), saved; the next layout uses it.</summary>
    public static void SetShare(int pct) { DockConfig.ChangeGlobal(s => s.SecondScreenShare = Math.Max(10, Math.Min(70, pct))); Relayout(); }

    /// <summary>Borderless, filling its place (when it's on its own), saved and applied.</summary>
    public static void SetFillSetting(bool fill) { DockConfig.ChangeGlobal(s => s.SecondScreenFill = fill); SetFill(fill); }

    /// <summary>Hidden until a dock is in range (or always up), saved and applied.</summary>
    public static void SetAuto(bool on)
    {
        hidden = false;
        auto.Reset();
        DockConfig.ChangeGlobal(s => s.SecondScreenAuto = on);
    }

    /// <summary>Its monitor (a DeviceName, "" automatic), saved; it moves at once.</summary>
    public static void SetMonitor(string device) { DockConfig.ChangeGlobal(s => s.SecondScreenMonitor = (device ?? "").Trim()); MonitorChanged(); }

    /// <summary>The hub's button: show or hide the window (not saved).</summary>
    public static void SetShown(bool on)
    {
        hidden = !on;
        auto.ByHand(on);
        if (!on) Close();
    }

    public static string State => !Available ? Unavailable
        : !On ? "off"
        : !HasMonitor ? "on, but inactive. " + NeedsMonitor + "."
        : Auto && !auto.Up && MySession.Static != null ? "on, hidden until a connector is in range (its button at the top of the second screen shows it now)"
        : !Auto && hidden ? "on, hidden (show it with its button at the top of the second screen)"
        : IsOpen ? "on" + (Full ? "" : " (a normal window; double-click it to fill its screen)")
        : "on (opens in a world)";

    /// <summary>/dock screen [on|off|monitor N]</summary>
    public static string Command(string[] args)
    {
        string a = args.Length > 0 ? args[0].ToLowerInvariant() : "";
        if (!Available) return "Second screen: " + Unavailable;
        if (a == "on" || a == "off") { Set(a == "on"); return "Second screen: " + State; }
        if (a == "monitor" || a == "screen")
        {
            // numbered as in "Screen 2"; the game's own monitor isn't among them
            var all = SecondScreenHub.Monitors();
            var pick = args.Length > 1 && int.TryParse(args[1], out int n) ? all.Find(m => m.Number == n) : null;
            bool auto = args.Length > 1 && (args[1] == "0" || args[1].ToLowerInvariant() == "auto");
            if (all.Count == 0) return "Second screen: " + NeedsMonitor + ".";
            if (pick == null && !auto)
                return "Monitors:\n0: Auto (with the others)\n" + string.Join("\n", all.OrderBy(m => m.Number).Select(m => m.Number + ": " + m.Bounds.W + "x" + m.Bounds.H))
                    + "\nUse /dock screen monitor <number>.";
            SetMonitor(auto ? "" : pick.Device);
            return "Second screen monitor: " + (auto ? "Auto" : "Screen " + pick.Number);
        }
        if (a == "") { Set(!On); return "Second screen: " + State; }
        return "/dock screen [on | off | monitor <number>]. Now: " + State;
    }

#if LINUX
    public static readonly bool Available = false;
    public const string Unavailable = "not available on Linux (the window needs Windows)";
    public static bool IsOpen => false;
    private static bool Full => false;
    private static void PlaceFromHub(string d, int x, int y, int w, int h) { }
    private static void Close() { }
    private static void Stop() { }
    private static string CurrentDevice() => "";
    private static void SetFill(bool fill) { }
    private static void MonitorChanged() { }
    public static void Relayout() { }
    public static void Update() { }
#else
    public static readonly bool Available = true;
    public const string Unavailable = "";
    private static DockWindow win;
    private static volatile DockWindow opened; // up on its own thread, not yet taken by the game thread
    private static volatile bool opening, openFailed, unloaded;
    private static double nextPlace, lastFrame, nextLook;
    private static bool dockInRange;
    private static readonly DockScreen screen = new DockScreen();
    private static readonly GdiRecorder recorder = new GdiRecorder();

    public static bool IsOpen => win != null && !win.Gone;
    private static bool Full => IsOpen && win.Full;

    /// <summary>The monitor its window is on now, or the one it would open on.</summary>
    private static string CurrentDevice()
    {
        try
        {
            if (IsOpen) { var d = Screen.FromRectangle(win.Area).DeviceName; if (!string.IsNullOrEmpty(d)) return d; }
            return Monitor()?.Device ?? "";
        }
        catch { return ""; }
    }

    private static void SetFill(bool fill) { fill |= sharedNow; if (IsOpen && win.Full != fill) win.SetFull(fill); Replace(); }

    /// <summary>Place it again at once (its monitor changed).</summary>
    private static void Replace() { hub?.Replaced(); nextPlace = 0; nextLead = 0; }

    /// <summary>Its Monitor setting has changed: it goes there at once, a normal window too.</summary>
    private static void MonitorChanged()
    {
        hubDevice = null;
        hubPlace = default;
        string want = DockConfig.Global.SecondScreenMonitor;
        if (IsOpen && !win.Full && want.Length > 0 && CurrentDevice() != want && Monitor() is SecondScreenHub.Mon m) win.MoveTo(Rect(m.Bounds));
        Replace();
    }

    /// <summary>Lay the shared screen out again now (a box was moved or sized in the settings).</summary>
    public static void Relayout() => Replace();

    /// <summary>The monitor it goes on: the setting's, else the one the leader last put it on, else the first the second
    /// screen may use. Never the game's; null when there is none.</summary>
    private static SecondScreenHub.Mon Monitor() => SecondScreenHub.Pick(DockConfig.Global.SecondScreenMonitor, hubDevice);

    private static Rectangle Rect(SecondScreenHub.Box b) => new Rectangle(b.X, b.Y, b.W, b.H);

    /// <summary>
    /// Starts the window on its own thread. The game doesn't wait for it (it may come up in the middle of an approach):
    /// Update takes it once it's up.
    /// </summary>
    private static void Open()
    {
        if (opening || openFailed || unloaded) return;
        var on = Monitor();
        if (on == null) return;
        opening = true;
        try
        {
            bool fill = sharedNow || DockConfig.Global.SecondScreenFill;
            // straight to its place on the shared screen when that is known, else the whole monitor until the leader says
            var at = fill && hubPlace.Width > 0 && hubDevice == on.Device ? hubPlace : Rect(on.Bounds);
            var t = new Thread(() =>
            {
                try
                {
                    var made = new DockWindow(fill, at);
                    made.Shown += (s, e) => { if (unloaded) made.Close(); else opened = made; };
                    Application.Run(made);
                }
                catch (Exception e) { openFailed = true; opening = false; Plugin.Log.Throttled("second screen window failed: " + e.Message); }
            }) { IsBackground = true, Name = "Docking Solutions second screen" };
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
        }
        catch (Exception e) { openFailed = true; opening = false; Plugin.Log.Throttled("second screen opening failed: " + e.Message); }
    }

    /// <summary>Whether the window should be up: a dock looked for four times a second while it hides by itself.</summary>
    private static bool ShouldShow()
    {
        if (!Auto) return !hidden;
        double now = DockClock.Now;
        if (now >= nextLook)
        {
            nextLook = now + 0.25;
            // paused (admin mode, AFK): nothing is looked for, it stays as it was
            if (!PlayGuard.Blocked) { var grid = DockSeat.Current?.CubeGrid; dockInRange = grid != null && DockTrack.For(grid)?.Target != null; }
            auto.Update(now, dockInRange, SecondScreenHub.EditingAny);
        }
        return auto.Up;
    }

    /// <summary>The plugin is going: a window still on its way up closes itself.</summary>
    private static void Stop()
    {
        unloaded = true;
        try { opened?.Shut(); } catch { }
    }

    private static void Close()
    {
        var w = win;
        win = null;
        try { w?.Shut(); } catch { }
    }

    /// <summary>Where the leader last said to stand. It doesn't say it again, so it's applied again twice a second.</summary>
    private static Rectangle hubPlace;
    /// <summary>...and the monitor that is on.</summary>
    private static string hubDevice;

    private static void KeepPlace()
    {
        if (IsOpen && (win.Full || sharedNow) && hubPlace.Width > 0) win.Place(hubPlace);
    }

    /// <summary>The leader says where to stand (game thread).</summary>
    private static void PlaceFromHub(string device, int x, int y, int w, int h)
    {
        hubPlace = new Rectangle(x, y, w, h);
        hubDevice = device;
        KeepPlace();
    }

    /// <summary>Every frame, from Plugin.Update (also while the game is paused for AFK or admin mode).</summary>
    public static void Update()
    {
        if (hub == null) return;
        try
        {
            hub.Tick();
            if (DockClock.Now >= nextCount) CountMonitors();
            bool inWorld = MySession.Static != null;
            if (opened != null) { win = opened; opened = null; opening = false; hub.Replaced(); nextPlace = 0; }
            if (!Wanted || !inWorld)
            {
                openFailed = false;
                if (!inWorld) { hidden = dockInRange = false; auto.Reset(); }
                if (win != null) Close();
                Lead();
                return;
            }
            if (win != null && win.Gone)
            {
                // its close button: hidden, the bar brings it back
                win = null;
                SetShown(false);
            }
            bool show = ShouldShow();
            if (!show && win != null) Close();
            if (win == null)
            {
                if (show) Open();
                Lead();
                return;
            }
            // a double-click is kept as the Fill setting, except on a shared screen, where every window fills its place
            if (win.TakeToggled() && !sharedNow && DockConfig.Global.SecondScreenFill != win.Full) { bool f = win.Full; DockConfig.ChangeGlobal(x => x.SecondScreenFill = f); Replace(); }
            Lead();
            double now = DockClock.Now;
            if (!hub.Placed && now >= nextPlace && win.Full && Monitor() is SecondScreenHub.Mon m) { nextPlace = now + 0.5; win.Place(Rect(m.Bounds)); }
            bool busy = !PlayGuard.Blocked && DockSeat.Current != null && DockTrack.For(DockSeat.Current.CubeGrid)?.Target != null;
            if (now - lastFrame < (busy ? 1 / 20.0 : 0.5)) return;
            lastFrame = now;
            Record();
        }
        catch (Exception e) { Plugin.Log.Throttled("second screen failed: " + e.Message); }
    }

    private static double nextLead;

    /// <summary>When this plugin leads the second screen (no map or Damage Control there): lay out every monitor in use twice a second.</summary>
    private static void Lead()
    {
        double now = DockClock.Now;
        if (now < nextLead) return;
        nextLead = now + 0.5;
        sharedNow = hub.Shared;
        if (IsOpen)
        {
            bool fill = sharedNow || DockConfig.Global.SecondScreenFill;
            if (win.Full != fill) win.SetFull(fill);
            if (hub.Placed) KeepPlace();
            // a normal window dragged onto the game's monitor (or the game moved onto its) goes back, once it's let go
            if (!win.Full && !fill && !win.Dragging && !win.Minimised && CurrentDevice() == SecondScreenHub.GameDevice && Monitor() is SecondScreenHub.Mon back)
                win.MoveTo(Rect(back.Bounds));
        }
        if (!hub.Leads()) { hub.EndLead(); return; } // (also with no monitor for it: it isn't wanted then)
        var on = Monitor();
        if (on == null) { hub.EndLead(); return; }
        hub.Lead(on.Device, on.Bounds.X, on.Bounds.Y, on.Bounds.W, on.Bounds.H, "right", false);
    }

    /// <summary>Room for the second screen's frame (SecondScreenHub.DrawFrame) round the picture, px.</summary>
    private const int Inset = 8;

    private static void Record()
    {
        // the picture stands inside the frame; the painting is shifted by Inset, and the background goes under it all
        int w = win.ClientW - 2 * Inset, h = win.ClientH - 2 * Inset;
        if (w < 40 || h < 40) return;
        var c = recorder.Begin();
        var theme = DockConfig.Theme;
        var bg = theme.Background.A > 0 ? theme.Background : new HudColor(0, 0, 0);
        c.Rect(-Inset, -Inset, w + 2 * Inset, h + 2 * Inset, new HudColor(bg.R, bg.G, bg.B));
        var seat = DockSeat.Current;
        if (PlayGuard.Blocked)
            c.Text("Docking Assist paused: " + PlayGuard.Reason, w / 2f, h / 2f - 12, 24, theme.Dim, TextAlign.Center, true);
        else if (seat == null)
            c.Text(DockSeat.Need.ToUpperInvariant(), w / 2f, h / 2f - 12, 24, theme.Dim, TextAlign.Center, true);
        else
        {
            screen.Place = "lcd";
            screen.LiveView = false;
            DockScreens.Layout(screen, w, h);
            DockScreens.Draw(c, seat, w, h, screen, theme);
        }
        win.Show(recorder.Take());
    }

    // ------------------------------------------------------------------ drawing: recorded on the game thread, played on the window's

    private enum OpKind : byte { Rect, Shape, Text }

    private struct Op
    {
        public OpKind Kind; public HudShape Shape; public TextAlign Align; public bool Mono;
        public float X, Y, W, H, Rot; public HudColor Color; public string Text;
    }

    /// <summary>Keeps the Docking Assist's drawing as a list, for the window to paint. Text is measured with GDI+.</summary>
    private sealed class GdiRecorder : ICanvas
    {
        private List<Op> ops = new List<Op>();
        private readonly Bitmap bmp = new Bitmap(1, 1);
        private readonly Graphics measure;

        public GdiRecorder()
        {
            measure = Graphics.FromImage(bmp);
            measure.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        }

        public GdiRecorder Begin() { ops = new List<Op>(ops.Count + 16); return this; }
        public List<Op> Take() => ops;

        public void Rect(float x, float y, float w, float h, HudColor color, float rotation = 0)
        {
            if (color.A > 0) ops.Add(new Op { Kind = OpKind.Rect, X = x, Y = y, W = w, H = h, Color = color, Rot = rotation });
        }

        public void Shape(HudShape shape, float x, float y, float w, float h, HudColor color, float rotation = 0)
        {
            if (color.A > 0) ops.Add(new Op { Kind = OpKind.Shape, Shape = shape, X = x, Y = y, W = w, H = h, Color = color, Rot = rotation });
        }

        public void Text(string text, float x, float y, float px, HudColor color, TextAlign align, bool mono)
        {
            if (color.A > 0 && !string.IsNullOrEmpty(text)) ops.Add(new Op { Kind = OpKind.Text, Text = text, X = x, Y = y, H = px, Color = color, Align = align, Mono = mono });
        }

        public float TextWidth(string text, float px, bool mono)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            using var f = Fonts.Make(px, mono);
            return measure.MeasureString(text, f, PointF.Empty, StringFormat.GenericTypographic).Width;
        }
    }

    private static class Fonts
    {
        public static Font Make(float px, bool mono) => new Font(mono ? "Consolas" : "Segoe UI", Math.Max(1, px * 0.72f), GraphicsUnit.Pixel);
    }

    /// <summary>The window, on its own thread: paints the last list it was given.</summary>
    private sealed class DockWindow : Form
    {
        private volatile List<Op> shown = new List<Op>();
        private volatile int width, height;
        private volatile bool gone, full;
        private Rectangle place;
        private bool placing;

        public int ClientW => width;
        public int ClientH => height;
        public bool Gone => gone;
        public bool Full => full;
        /// <summary>Where it stands (desktop pixels), as last placed or moved.</summary>
        public Rectangle Area => area;
        /// <summary>Double-clicked since the game thread last looked (it saves the new state as SecondScreenFill).</summary>
        public bool TakeToggled() { if (!toggled) return false; toggled = false; return true; }
        private volatile bool toggled;
        /// <summary>The player is moving or sizing it.</summary>
        public bool Dragging => dragging;
        private volatile bool dragging;
        public bool Minimised => area.X <= -30000;

        /// <summary>Any thread: a normal window onto this monitor, its size kept if it fits.</summary>
        public void MoveTo(Rectangle monitor)
        {
            try
            {
                BeginInvoke(new Action(() =>
                {
                    if (full || dragging) return;
                    int w = Math.Min(Width, monitor.Width - 80), h = Math.Min(Height, monitor.Height - 80);
                    Bounds = new Rectangle(monitor.X + (monitor.Width - w) / 2, monitor.Y + (monitor.Height - h) / 2, w, h);
                }));
            }
            catch { }
        }
        private Rectangle area;

        public DockWindow(bool fill, Rectangle monitor)
        {
            Text = "Docking Solutions - Docking Assist";
            BackColor = System.Drawing.Color.Black;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = true;
            full = fill;
            HandleCreated += (s, e) => SecondScreenHub.TouchReady(this);
            MinimumSize = new Size(240, 160);
            if (fill) { FormBorderStyle = FormBorderStyle.None; Bounds = monitor; }
            else { FormBorderStyle = FormBorderStyle.Sizable; Bounds = new Rectangle(monitor.X + 60, monitor.Y + 60, Math.Min(960, monitor.Width - 120), Math.Min(600, monitor.Height - 120)); }
            width = ClientSize.Width; height = ClientSize.Height;
            FormClosed += (s, e) => gone = true;
            Resize += (s, e) => { width = ClientSize.Width; height = ClientSize.Height; area = Bounds; };
            Move += (s, e) => area = Bounds;
            ResizeBegin += (s, e) => dragging = true;
            ResizeEnd += (s, e) => dragging = false;
            area = Bounds;
            DoubleClick += (s, e) => { Toggle(); toggled = true; };
        }

        protected override bool ShowWithoutActivation => true;

        /// <summary>A click here never takes the focus from the game (only a normal window has its own taskbar button).</summary>
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle = SecondScreenHub.Listed(cp.ExStyle, full); return cp; }
        }

        /// <summary>Touches stay here: made into mouse input by Windows, they would steer the ship.</summary>
        protected override void WndProc(ref Message m)
        {
            if (SecondScreenHub.PointerMessage(this, ref m, null)) return;
            base.WndProc(ref m);
        }

        /// <summary>Any thread: fill its place (or not), as the setting says.</summary>
        public void SetFull(bool on)
        {
            try { BeginInvoke(new Action(() => { if (full != on) Toggle(); })); } catch { }
        }

        /// <summary>Double-click: fill its place without a border, or be a normal window the player moves.</summary>
        private void Toggle()
        {
            full = !full;
            if (full) { FormBorderStyle = FormBorderStyle.None; if (place.Width > 0) Bounds = place; }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                var b = Bounds;
                Bounds = new Rectangle(b.X + b.Width / 8, b.Y + b.Height / 8, b.Width * 3 / 4, b.Height * 3 / 4);
            }
            SecondScreenHub.Relist(this);
        }

        /// <summary>Any thread: stand here (desktop pixels) while it fills its place.</summary>
        public void Place(Rectangle r)
        {
            if (placing) return;
            placing = true;
            try
            {
                BeginInvoke(new Action(() =>
                {
                    placing = false;
                    place = r;
                    if (full && Bounds != r) Bounds = r;
                }));
            }
            catch { placing = false; }
        }

        /// <summary>Any thread: paint this list next.</summary>
        public void Show(List<Op> ops)
        {
            shown = ops;
            try { BeginInvoke(new Action(Invalidate)); } catch { }
        }

        public void Shut()
        {
            gone = true;
            try { BeginInvoke(new Action(Close)); } catch { }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            g.TranslateTransform(Inset, Inset);
            foreach (var op in shown)
            {
                try { Paint(g, op); } catch { }
            }
            g.ResetTransform();
            SecondScreenHub.DrawFrame(g, new Rectangle(0, 0, ClientSize.Width, ClientSize.Height));
        }

        private static System.Drawing.Color C(HudColor c) => System.Drawing.Color.FromArgb(c.A, c.R, c.G, c.B);

        private static void Paint(Graphics g, Op op)
        {
            switch (op.Kind)
            {
                case OpKind.Rect:
                    using (var b = new SolidBrush(C(op.Color)))
                    {
                        if (op.Rot == 0) { g.FillRectangle(b, op.X, op.Y, op.W, op.H); break; }
                        var st = g.Save();
                        g.TranslateTransform(op.X + op.W / 2, op.Y + op.H / 2);
                        g.RotateTransform(op.Rot * 180f / (float)Math.PI);
                        g.FillRectangle(b, -op.W / 2, -op.H / 2, op.W, op.H);
                        g.Restore(st);
                    }
                    break;
                case OpKind.Shape:
                {
                    var st = g.Save();
                    g.TranslateTransform(op.X + op.W / 2, op.Y + op.H / 2);
                    g.RotateTransform(op.Rot * 180f / (float)Math.PI);
                    float w = op.W, h = op.H;
                    using (var b = new SolidBrush(C(op.Color)))
                    {
                        switch (op.Shape)
                        {
                            case HudShape.Circle: g.FillEllipse(b, -w / 2, -h / 2, w, h); break;
                            case HudShape.Ring: using (var p = new Pen(C(op.Color), Math.Max(1, w / 16))) g.DrawEllipse(p, -w / 2, -h / 2, w, h); break;
                            case HudShape.Triangle: g.FillPolygon(b, new[] { new PointF(0, -h / 2), new PointF(w / 2, h / 2), new PointF(-w / 2, h / 2) }); break;
                            default: g.FillPolygon(b, new[] { new PointF(-w / 2, -h / 2), new PointF(-w / 2, h / 2), new PointF(w / 2, h / 2) }); break;
                        }
                    }
                    g.Restore(st);
                    break;
                }
                case OpKind.Text:
                    using (var f = Fonts.Make(op.H, op.Mono))
                    using (var b = new SolidBrush(C(op.Color)))
                    {
                        float tw = g.MeasureString(op.Text, f, PointF.Empty, StringFormat.GenericTypographic).Width;
                        float x = op.Align == TextAlign.Left ? op.X : op.Align == TextAlign.Center ? op.X - tw / 2 : op.X - tw;
                        g.DrawString(op.Text, f, b, x, op.Y, StringFormat.GenericTypographic);
                    }
                    break;
            }
        }
    }
#endif
}
