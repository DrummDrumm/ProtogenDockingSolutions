using System;
using System.Collections.Generic;
using System.Globalization;
using Sandbox.Game.Entities;
using Sandbox.Game.Entities.Cube;
using Sandbox.Game.Gui;
using Sandbox.Game.World;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using Sandbox.ModAPI;
using VRage.Game.GUI.TextPanel;
using VRage.Input;
using VRageMath;

namespace ProtogenDocking;

/// <summary>
/// Docking Control in game: reads your own ship and the dock Docking Solutions picked, feeds DockControl twice a second,
/// and draws its lines in a small panel. Flavour only: it reads what your game already has and sends nothing.
/// </summary>
internal static class DockControlRun
{
    public static readonly DockControl Control = new DockControl { Said = Heard };

    /// <summary>One call for other plugins and mods (the API's ControlCalls): numbered, stamped in UTC.</summary>
    public struct Call
    {
        public int Seq;
        public ControlLine Line;
        public DateTime At;
    }

    /// <summary>The last 40 calls, oldest first, for the API (Virtual Displays' Comms console shows them).</summary>
    public static readonly List<Call> Calls = new List<Call>();
    private static int seq;

    private static void Heard(ControlLine line)
    {
        Calls.Add(new Call { Seq = ++seq, Line = line, At = DateTime.UtcNow });
        if (Calls.Count > 40) Calls.RemoveRange(0, Calls.Count - 40);
        ToChat(line);
    }

    /// <summary>The calls numbered after `since` (0 = all kept), oldest first: Seq, Speaker, Text, Level, Pilot, UTC time.</summary>
    public static List<VRage.MyTuple<int, string, string, int, bool, DateTime>> CallsSince(int since)
    {
        var list = new List<VRage.MyTuple<int, string, string, int, bool, DateTime>>();
        foreach (var c in Calls)
            if (c.Seq > since) list.Add(new VRage.MyTuple<int, string, string, int, bool, DateTime>(c.Seq, c.Line.Speaker, c.Line.Text, c.Line.Level, c.Line.Pilot, c.At));
        return list;
    }
    private static readonly List<MyShipConnector> connected = new List<MyShipConnector>();
    private static readonly SpriteListCanvas canvas = new SpriteListCanvas();
    private static readonly List<MySprite> sprites = new List<MySprite>();
    private static double nextUpdate;
    private static bool wasOn;

    // ------------------------------------------------------------------ reading your ship

    /// <summary>What Control needs this moment, from your seat's ship.</summary>
    public static ControlInput Read()
    {
        var input = new ControlInput();
        var seat = MySession.Static?.ControlledEntity as MyShipController;
        if (seat == null || seat.Closed || !(seat.CubeGrid is MyCubeGrid grid)) return input;
        input.Seated = true;
        input.Ship = grid.DisplayName ?? "";
        var t = DockTrack.For(grid);
        if (t == null) return input;

        // docked: a connector of yours holds one on another grid
        t.ConnectedNow(connected);
        foreach (var c in connected)
        {
            var other = ((IMyShipConnector)c).OtherConnector as MyShipConnector;
            if (other == null || other.Closed || t.Group.Contains(other.CubeGrid.EntityId)) continue;
            input.Docked = true;
            input.DockedStation = other.CubeGrid.DisplayName ?? "";
            input.DockedIsShip = !other.CubeGrid.IsStatic;
            input.DockedPadId = other.EntityId;
            return input;
        }

        // the dock: Docking Solutions' pick while it has one (within its range), else the nearest free one within Control's range
        MyShipConnector mine = null, dock = null;
        if (t.Mine != null && !t.Mine.Connected && t.Target != null && !t.Target.Closed) { mine = t.Mine; dock = t.Target; }
        else if (t.ClosestFree(DockConfig.Current.AtcRange, out var m, out var d, out _)) { mine = m; dock = d; }
        if (mine == null || dock == null) return input;
        input.HasDock = true;
        input.Station = dock.CubeGrid.DisplayName ?? "";
        input.StationIsShip = !dock.CubeGrid.IsStatic;
        input.PadId = dock.EntityId;
        input.Range = Vector3D.Distance(mine.ConstraintPositionWorld(), dock.ConstraintPositionWorld());

        // the docking figures, when that pair is the one Docking Solutions follows
        if (mine == t.Mine && dock == t.Target && t.FrameFor(seat, out var world))
        {
            var r = t.Read(world);
            if (r.HasTarget)
            {
                input.Reading = true;
                input.SpeedLevel = r.SpeedLevel;
                // past the dock's face: your connector is behind the plane the dock faces out of
                input.Overshot = !r.InLockRange && !r.Connectable
                                 && Vector3D.Dot(DockTrack.Axis(dock), mine.ConstraintPositionWorld() - dock.ConstraintPositionWorld()) < -1;
                input.LockReady = r.InLockRange || r.Connectable;
                input.Range = r.Range;
            }
        }
        return input;
    }

    // ------------------------------------------------------------------ every frame (from the game-play draw)

    public static void Update()
    {
        var s = DockConfig.Current;
        if (!s.Atc)
        {
            if (wasOn) { Control.Reset(); wasOn = false; }
            return;
        }
        wasOn = true;
        CheckKey();
        double now = DockClock.Now;
        if (now < nextUpdate) return;
        nextUpdate = now + 0.5;
        Control.Auto = s.AtcAuto;
        Control.AutoRange = s.AtcRange;
        Control.Voice = s.AtcVoice;
        Control.Update(now, Read());
    }

    /// <summary>Request docking, or departure while docked (the key, the toolbar and /dock atc request).</summary>
    public static string Request()
    {
        if (!DockConfig.Current.Atc) return "Docking Control is off. /dock atc on";
        return Control.Request(DockClock.Now, Read());
    }

    private static void ToChat(ControlLine line)
    {
        if (!DockConfig.Current.AtcChat) return;
        try { MyAPIGateway.Utilities?.ShowMessage(line.Speaker, line.Text); } catch { } // shown on this PC only
    }

    // ------------------------------------------------------------------ the request key

    private static string keyFrom;
    private static bool kCtrl, kAlt, kShift;
    private static MyKeys key;

    private static void CheckKey()
    {
        var input = MyInput.Static;
        if (input == null) return;
        string text = DockConfig.Current.AtcKey;
        if (text != keyFrom)
        {
            keyFrom = text;
            key = MyKeys.None;
            if (DockKeys.Parse(text, out kCtrl, out kAlt, out kShift, out string name) && Enum.TryParse(name, true, out MyKeys k)) key = k;
        }
        if (key == MyKeys.None || !input.IsNewKeyPressed(key)) return;
        if (input.IsAnyCtrlKeyPressed() != kCtrl || input.IsAnyAltKeyPressed() != kAlt || input.IsAnyShiftKeyPressed() != kShift) return;
        if (!(MyScreenManager.GetScreenWithFocus() is MyGuiScreenGamePlay)) return;
        if (MyAPIGateway.Gui?.ChatEntryVisible ?? false) return;
        DockCam.Say(Request());
    }

    // ------------------------------------------------------------------ the panel

    /// <summary>When the panel was last drawn (DockClock), for the shared HUD areas' "up now".</summary>
    public static double ShownAt = double.MinValue;
    public static bool Shown => DockClock.Now - ShownAt < 0.5;

    /// <summary>
    /// The Control panel: its own HUD panel, apart from the PiP, in its box (AtcX / AtcY / AtcWidth / AtcHeight). It
    /// grows down to the box's height with the latest lines and fades out AtcSeconds after the last one.
    /// </summary>
    public static void Draw()
    {
        var s = DockConfig.Current;
        if (!s.Atc || Control.Lines.Count == 0 || MyHud.CutsceneHud || !MyHud.IsVisible) return;
        // the full-screen dock camera or Docking Assist is up: the calls show in its header instead (SetRadio)
        if (DockCam.Showing || DockPip.FullAssist) return;
        // a full-screen map, a menu or another window is on top: the panel stays out of its way (the calls still go to
        // chat and the API)
        if (DockCover.Covered) return;
        try
        {
            var full = MyGuiManager.GetFullscreenRectangle();
            float k = full.Height / 1080f;
            sprites.Clear();
            var c = canvas.Begin(sprites, Vector2.Zero, null, DockConfig.Theme);
            // its box, clear of the PiP window's place (below it, else above, else beside it)
            var (x, y, w, h) = ControlLayout.Placed(s, full.Width, full.Height, k);
            if (ControlPanel.Draw(c, Control.Lines, DockConfig.Theme, DockClock.Now, s.AtcSeconds, w, k, h, s.AtcBackground / 100) <= 0) return;
            HudSprites.Draw(sprites, new Vector2(full.Left + x, full.Top + y));
            ShownAt = DockClock.Now;
        }
        catch (Exception e) { Plugin.Log.Throttled("Control panel failed: " + e.Message); }
    }

    /// <summary>
    /// The full-screen views (dock camera, Docking Assist): Control's latest call goes in their header, in place of the
    /// title and the connector names, while it's up (AtcSeconds, then a 2 s fade); none when Control is off.
    /// </summary>
    public static void SetRadio(DockScreen screen)
    {
        screen.Radio = null;
        var s = DockConfig.Current;
        if (!s.Atc || Control.Lines.Count == 0) return;
        var last = Control.Headline; // not your read-back: it would push the instruction out
        if (last == null) return;
        double age = DockClock.Now - last.Time;
        if (age >= s.AtcSeconds + 2) return;
        screen.Radio = last;
        screen.RadioAlpha = age < s.AtcSeconds ? 1f : (float)Math.Max(0, 1 - (age - s.AtcSeconds) / 2);
    }

    // ------------------------------------------------------------------ /dock atc

    public static string Command(string[] args)
    {
        var s = DockConfig.Current;
        string a = args.Length > 0 ? args[0].ToLowerInvariant() : "";
        switch (a)
        {
            case "":
                return "Docking Control " + (s.Atc ? "on" : "off") + ": asks for docking " + (s.AtcAuto ? "by itself within " + s.AtcRange.ToString("0", CultureInfo.InvariantCulture) + " m" : "when you call (key or toolbar)")
                       + ", chat " + (s.AtcChat ? "on" : "off") + ", voice " + s.AtcVoice + (s.AtcKey.Length > 0 ? ", key " + s.AtcKey : "") + ". /dock atc help";
            case "on": case "off": case "toggle":
            {
                bool on = a == "toggle" ? !s.Atc : a == "on";
                DockConfig.Change(x => x.Atc = on);
                if (!on) Control.Reset();
                return on ? "Docking Control on. Call it with /dock atc request" + (s.AtcKey.Length > 0 ? ", " + s.AtcKey : "") + " or the toolbar's Docking Control: request." : "Docking Control off.";
            }
            case "request": case "call": case "dock": case "depart": return Request();
            case "auto":
            {
                bool on = args.Length < 2 ? !s.AtcAuto : !(args[1].Equals("off", StringComparison.OrdinalIgnoreCase) || args[1] == "0");
                DockConfig.Change(x => x.AtcAuto = on);
                return on ? "Control asks for docking by itself when a dock comes within " + s.AtcRange.ToString("0", CultureInfo.InvariantCulture) + " m." : "Control waits for you to call.";
            }
            case "range":
                if (args.Length < 2 || !float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float r))
                    return "Control answers within " + s.AtcRange.ToString("0", CultureInfo.InvariantCulture) + " m. /dock atc range <300-5000>";
                r = DockPipLayout.Clamp(r, DockSettings.AtcRangeMin, DockSettings.AtcRangeMax);
                DockConfig.Change(x => x.AtcRange = r);
                return "Control answers within " + r.ToString("0", CultureInfo.InvariantCulture) + " m.";
            case "chat":
            {
                bool on = args.Length < 2 ? !s.AtcChat : !(args[1].Equals("off", StringComparison.OrdinalIgnoreCase) || args[1] == "0");
                DockConfig.Change(x => x.AtcChat = on);
                return on ? "Control's lines also go into your chat (only you see them)." : "Control's lines show in its panel only.";
            }
            case "key":
            {
                string k = DockKeys.Norm(string.Join(" ", args, 1, args.Length - 1));
                DockConfig.Change(x => x.AtcKey = k);
                return k.Length > 0 ? "Control's key: " + k + "." : "Control has no key (use the toolbar or /dock atc request). /dock atc key Ctrl+Alt+R";
            }
            case "voice":
            {
                string v = args.Length < 2 ? null : ControlPhrases.NormVoice(args[1]);
                if (v == null) return "Control's voice: " + s.AtcVoice + ". /dock atc voice auto | standard | belter (auto = Belter at a Belt station)";
                DockConfig.Change(x => x.AtcVoice = v);
                return v == "belter" ? "Oye! Control talks Belter now, kopeng." : v == "standard" ? "Control talks standard radio." : "Control talks Belter at Belt stations (Ceres, Tycho, Eros, the OPA...), standard elsewhere.";
            }
            case "clear": Control.Lines.Clear(); return "Control panel cleared.";
            case "help": case "?":
                return "/dock atc on | off (Docking Control: radio calls for your own docking, flavour only)\n" +
                       "/dock atc request (ask for docking; departure while docked)\n" +
                       "/dock atc auto on | off (ask by itself when a dock comes within range)\n" +
                       "/dock atc range <300-5000> (how far Control answers)\n" +
                       "/dock atc chat on | off (also in your chat, shown to you only)\n" +
                       "/dock atc key <keys> (e.g. Ctrl+Alt+R; empty = none)\n" +
                       "/dock atc voice auto | standard | belter (auto = Belter at a Belt station)\n" +
                       "/dock atc clear (empty the panel)\n" +
                       "Move or size the panel: settings window (Ctrl+Alt+D) > Look tab, or /dock pip mouse.";
            default: return "Unknown: /dock atc " + args[0] + ". /dock atc help";
        }
    }
}
