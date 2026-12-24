using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ProtogenDocking;

/// <summary>What Control knows this moment about your own ship and the dock it's heading for (read on your PC only).</summary>
public struct ControlInput
{
    /// <summary>You're in a seat of the ship.</summary>
    public bool Seated;
    /// <summary>Your ship's name.</summary>
    public string Ship;

    /// <summary>A free dock is in range: the station (or ship) it's on, its connector's id, and the range to it (m).</summary>
    public bool HasDock;
    public string Station;
    public bool StationIsShip;
    public long PadId;
    public double Range;

    /// <summary>The docking figures are known (the dock is Docking Solutions' pick, within its range): the speed level
    /// (0 fine, 1 a bit fast, 2 too fast), past the dock's face, close and square enough to lock.</summary>
    public bool Reading;
    public int SpeedLevel;
    public bool Overshot, LockReady;

    /// <summary>A connector of yours is connected to another grid: that grid and its connector's id.</summary>
    public bool Docked;
    public string DockedStation;
    public long DockedPadId;
    public bool DockedIsShip;
}

/// <summary>One radio line in the Control panel.</summary>
public sealed class ControlLine
{
    public string Speaker = "", Text = "";
    /// <summary>Which call it is (ControlPhrases' key: request, approved, slow, cleared, ...).</summary>
    public string Key = "";
    /// <summary>Said in the Belter voice.</summary>
    public bool Belter;
    /// <summary>Said by you (the pilot), not Control.</summary>
    public bool Pilot;
    /// <summary>Your read-back of Control's last call: it adds nothing new, so a one-line display keeps the call up.</summary>
    public bool ReadBack;
    /// <summary>0 normal, 1 good (cleared, docked), 2 warning (reduce speed, go around).</summary>
    public int Level;
    public double Time;
    public override string ToString() => Speaker + ": " + Text;
}

/// <summary>
/// Docking Control: ATC-style radio calls for your own docking. It's flavour only: no queue, no other ships. Every call
/// follows something on your own ship (a request, the dock you're heading for, your speed, the lock).
/// Free of game types, so the tests can run it: feed it ControlInput twice a second with Update.
/// </summary>
public sealed class DockControl
{
    public enum Phase { Idle, Requested, Inbound, Cleared, Docked, DepartRequested }

    /// <summary>Lines kept for the panel (newest last).</summary>
    public const int MaxLines = 8;
    /// <summary>Seconds between a call and its answer, at most; people don't answer on a beat, so it varies a little.</summary>
    public const double ReplyDelay = 1.8, ReplyVary = 0.6;
    /// <summary>A read-back this late (nothing ran meanwhile) isn't said any more.</summary>
    public const double ReadBackLate = 3;
    /// <summary>Asking to leave this soon after docking gets a remark (s).</summary>
    public const double ShortStay = 180;
    /// <summary>Cleared to dock within this many metres of the dock.</summary>
    public const double ClearRange = 40;
    /// <summary>"Go around" when past the dock's face this close, at most once in this many seconds.</summary>
    public const double GoAroundRange = 60, GoAroundEvery = 20;
    /// <summary>The dock out of sight this long while inbound cancels the approach.</summary>
    public const double LostAfter = 8;
    /// <summary>A new berth must stay the pick this long before Control announces it (no flicker between two).</summary>
    public const double PadSettle = 3;
    /// <summary>"Reduce speed" again only after this long at a fine speed.</summary>
    public const double SpeedRearm = 5;

    /// <summary>Ask for docking by yourself when a dock comes within AutoRange (once per way in).</summary>
    public bool Auto;
    public double AutoRange = 2000;

    /// <summary>Who's talking: "auto" (Belter at a Belt station, else standard), "standard" or "belter".</summary>
    public string Voice = "auto";

    /// <summary>Puts the lines together and remembers them, so they don't repeat.</summary>
    public readonly ControlTalk Talk = new ControlTalk();
    /// <summary>What the wordings are picked with; set a seed for tests.</summary>
    public Random Rng { get => Talk.Rng; set => Talk.Rng = value; }

    /// <summary>The voice in use now, for the dock Control is talking about.</summary>
    public bool BelterNow => Voice == "belter" || (Voice == "auto" && ControlPhrases.BeltPlace(station));

    public Phase State { get; private set; } = Phase.Idle;
    public readonly List<ControlLine> Lines = new List<ControlLine>();
    /// <summary>Called for every new line (to copy it to chat).</summary>
    public Action<ControlLine> Said;

    private ControlInput last;
    private string station = "", pad = "";
    private bool stationIsShip;
    private long padId;
    private long candidateId;
    private double candidateSince;
    private double pendingAt = -1;
    private Action<double> pending;
    private double lostSince = -1;
    private bool speedArmed = true;
    private double calmSince = -1;
    private double goAroundAt = double.MinValue;
    private bool departCleared;
    private bool autoArmed = true;

    // how this approach has gone, and where you've been: what makes the talk fit
    private int slows, goArounds;
    private bool watched;
    private double dockedAt = double.MinValue;
    private readonly Dictionary<string, int> visits = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    private readonly ControlBerths berths = new ControlBerths();
    private string readBack;
    private double readBackAt;

    public string ControlName => Names.Control(station, stationIsShip);
    private string ShipName => Names.Ship(last.Ship);

    /// <summary>Back to idle with the panel cleared (Control switched off, or a new world).</summary>
    public void Reset()
    {
        State = Phase.Idle;
        Lines.Clear();
        pending = null; pendingAt = -1;
        lostSince = -1; speedArmed = true; calmSince = -1; goAroundAt = double.MinValue;
        departCleared = false; autoArmed = true;
        station = pad = ""; padId = candidateId = 0;
        slows = goArounds = 0; watched = false; dockedAt = double.MinValue; readBack = null;
        visits.Clear();
        berths.Clear();
    }

    public void Update(double now, ControlInput input)
    {
        last = input;
        if (!input.Seated)
        {
            // left the seat: a call in progress ends; being docked is remembered
            if (State != Phase.Docked) { State = Phase.Idle; pending = null; pendingAt = -1; }
            readBack = null;
            return;
        }
        if (pending != null && now >= pendingAt)
        {
            var p = pending;
            pending = null; pendingAt = -1;
            p(now);
        }
        if (readBack != null && now >= readBackAt)
        {
            string say = readBack;
            readBack = null;
            if (now - readBackAt < ReadBackLate) Say(now, true, say, 0, isReadBack: true);
        }
        if (!input.HasDock || input.Range > AutoRange * 1.2) autoArmed = true;

        switch (State)
        {
            case Phase.Idle:
                if (input.Docked) { EnterDocked(now, input, false); break; }
                if (Auto && autoArmed && input.HasDock && input.Range <= AutoRange) { autoArmed = false; RequestDocking(now, input); }
                break;

            case Phase.Requested:
                break;

            case Phase.Inbound:
            case Phase.Cleared:
                Approach(now, input);
                break;

            case Phase.Docked:
            case Phase.DepartRequested:
                if (!input.Docked)
                {
                    pending = null; pendingAt = -1;
                    Say(now, false, departCleared ? "clear" : "undocked", 1);
                    State = Phase.Idle;
                    departCleared = false;
                    autoArmed = false; // don't ask again on the way out
                }
                break;
        }
    }

    private void Approach(double now, ControlInput input)
    {
        if (input.Docked)
        {
            EnterDocked(now, input, true);
            return;
        }
        if (!input.HasDock)
        {
            if (lostSince < 0) lostSince = now;
            else if (now - lostSince >= LostAfter) { Say(now, false, "lost", 0); State = Phase.Idle; lostSince = -1; }
            return;
        }
        lostSince = -1;
        if (input.Range > AutoRange * 1.5 + 500) { Say(now, false, "leaving", 0); State = Phase.Idle; return; }

        // Docking Solutions picked another berth: announce it once it stays picked
        if (input.PadId != padId)
        {
            if (candidateId != input.PadId) { candidateId = input.PadId; candidateSince = now; }
            else if (now - candidateSince >= PadSettle)
            {
                bool otherStation = input.Station != station;
                if (otherStation) FreshApproach();
                Take(input);
                Say(now, false, otherStation ? "approved" : "newpad", 0, otherStation && Been ? "back" : null);
                ReadBack(now, otherStation ? "ack:approved" : "ack:newpad");
                if (State == Phase.Cleared) State = Phase.Inbound;
            }
            return;
        }
        candidateId = padId;

        if (!input.Reading) return;
        watched = true;
        if (input.SpeedLevel >= 2)
        {
            calmSince = -1;
            if (speedArmed) { speedArmed = false; Say(now, false, "slow", 2, slows++ > 0 ? "again" : null); ReadBack(now, "ack:slow", 0.6); }
        }
        else if (input.SpeedLevel == 0)
        {
            if (calmSince < 0) calmSince = now;
            else if (!speedArmed && now - calmSince >= SpeedRearm) speedArmed = true;
        }
        if (input.Overshot && input.Range <= GoAroundRange)
        {
            if (now >= goAroundAt) { goAroundAt = now + GoAroundEvery; Say(now, false, "goaround", 2, goArounds++ > 0 ? "again" : null); ReadBack(now, "ack:goaround", 0.8); State = Phase.Inbound; }
            return;
        }
        if (State == Phase.Inbound && input.Range <= ClearRange && input.SpeedLevel < 2 && !input.Overshot)
        {
            State = Phase.Cleared;
            Say(now, false, "cleared", 1, slows + goArounds > 0 ? "fixed" : null);
        }
    }

    private void EnterDocked(double now, ControlInput input, bool announce)
    {
        station = input.DockedStation ?? "";
        stationIsShip = input.DockedIsShip;
        pad = berths.Name(station, stationIsShip, input.DockedPadId);
        State = Phase.Docked;
        departCleared = false;
        pending = null; pendingAt = -1;
        if (announce)
        {
            // a word on how it went, or that you've been here before; most of the time, not always
            string how = slows + goArounds >= 2 && Talk.Chance(0.7) ? "rough"
                : Been && Talk.Chance(0.6) ? "back"
                : watched && slows + goArounds == 0 && Talk.Chance(0.5) ? "clean" : null;
            Say(now, false, "docked", 1, how);
            dockedAt = now;
        }
        else dockedAt = double.MinValue;
        if (!Names.Unnamed(station)) visits[station] = (visits.TryGetValue(station, out int n) ? n : 0) + 1;
        FreshApproach();
    }

    /// <summary>You've docked at this station before (since the world was loaded).</summary>
    private bool Been => visits.ContainsKey(station);

    private void FreshApproach() { slows = goArounds = 0; watched = false; }

    /// <summary>You read Control's call back a moment later (sometimes, for the small ones), unless something else is said first.</summary>
    private void ReadBack(double now, string key, double chance = 1)
    {
        if (!Talk.Chance(chance)) return;
        readBack = key;
        readBackAt = now + 1.2 + Talk.Rng.NextDouble();
    }

    private void Take(ControlInput input)
    {
        station = input.Station ?? "";
        stationIsShip = input.StationIsShip;
        pad = berths.Name(station, stationIsShip, input.PadId);
        padId = candidateId = input.PadId;
    }

    /// <summary>
    /// The request key / toolbar action: docking while free, departure while docked. Returns a short note for the
    /// screen when there's no call to make (nothing in range, not seated), else "".
    /// </summary>
    public string Request(double now, ControlInput input)
    {
        last = input;
        if (!input.Seated) return "Sit in your ship's seat to call Control.";
        return input.Docked || State == Phase.Docked || State == Phase.DepartRequested ? RequestDeparture(now, input) : RequestDocking(now, input);
    }

    public string RequestDocking(double now, ControlInput input)
    {
        last = input;
        if (!input.Seated) return "Sit in your ship's seat to call Control.";
        if (input.Docked) return RequestDeparture(now, input);
        if (!input.HasDock) return "No station or ship with a free connector of your size in range.";
        if (State == Phase.Requested) return "";
        bool again = (State == Phase.Inbound || State == Phase.Cleared) && input.PadId == padId;
        Take(input);
        lostSince = -1; speedArmed = true; calmSince = -1;
        if (!again) FreshApproach();
        Say(now, true, "request", 0);
        if (again)
        {
            Reply(now, t => Say(t, false, "continue", 0));
            return "";
        }
        State = Phase.Requested;
        Reply(now, t =>
        {
            if (State != Phase.Requested) return;
            if (!last.HasDock) { Say(t, false, "noberth", 0); State = Phase.Idle; return; }
            Take(last);
            State = Phase.Inbound;
            Say(t, false, "approved", 0, Been && Talk.Chance(0.7) ? "back" : null);
            ReadBack(t, "ack:approved");
        });
        return "";
    }

    public string RequestDeparture(double now, ControlInput input)
    {
        last = input;
        if (!input.Seated) return "Sit in your ship's seat to call Control.";
        if (!input.Docked) return "You're not docked.";
        if (State != Phase.Docked && State != Phase.DepartRequested) EnterDocked(now, input, false);
        if (State == Phase.DepartRequested) return "";
        State = Phase.DepartRequested;
        Say(now, true, "depart", 0);
        Reply(now, t =>
        {
            if (State != Phase.DepartRequested) return;
            departCleared = true;
            State = Phase.Docked;
            Say(t, false, "departok", 1, t - dockedAt < ShortStay && Talk.Chance(0.7) ? "soon" : null);
            ReadBack(t, "ack:departok", 0.8);
        });
        return "";
    }

    private void Reply(double now, Action<double> what)
    {
        pending = what;
        pendingAt = now + ReplyDelay - ReplyVary * Talk.Rng.NextDouble();
    }

    /// <summary>Says a call; situation picks its wordings for how things stand ("again", "rough", ...).</summary>
    private void Say(double now, bool pilot, string key, int level, string situation = null, bool isReadBack = false)
    {
        readBack = null; // whatever is said now comes instead of it
        bool belter = BelterNow;
        var vars = new Dictionary<string, string>
        {
            ["ship"] = ShipName,
            ["control"] = ControlName,
            ["station"] = Names.Unnamed(station) ? "" : Names.Clean(station),
            ["pad"] = pad,
            ["speed"] = Num(DockGuide.SafeSpeed(100)),
            ["final"] = Num(DockGuide.SafeSpeed(ClearRange)),
            ["range"] = Names.Range(last.Range),
        };
        var line = new ControlLine
        {
            Pilot = pilot,
            ReadBack = isReadBack,
            Speaker = pilot ? ShipName : ControlName,
            Text = Talk.Line(situation == null ? key : key + ":" + situation, vars, belter, ControlPhrases.Accent(station)),
            Key = key,
            Belter = belter,
            Level = level,
            Time = now,
        };
        Lines.Add(line);
        while (Lines.Count > MaxLines) Lines.RemoveAt(0);
        try { Said?.Invoke(line); } catch { }
    }

    /// <summary>The line a one-line display shows: the latest one that isn't just a read-back.</summary>
    public ControlLine Headline
    {
        get
        {
            for (int i = Lines.Count - 1; i >= 0; i--) if (!Lines[i].ReadBack) return Lines[i];
            return null;
        }
    }

    private static string Num(double v) => v.ToString("0", CultureInfo.InvariantCulture);

    /// <summary>Names as Control says them.</summary>
    public static class Names
    {
        /// <summary>A name the game made up ("Large Grid 1234", "Static Grid 5678") or none: no proper name.</summary>
        public static bool Unnamed(string name) =>
            string.IsNullOrWhiteSpace(name) || name.IndexOf("Grid", StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>Who answers: "Tycho Station" is Tycho Control on the radio.</summary>
        public static string Control(string name, bool ship)
        {
            if (Unnamed(name)) return ship ? "Ship Control" : "Station Control";
            string s = Clean(name);
            if (s.EndsWith(" Station", StringComparison.OrdinalIgnoreCase)) s = s.Substring(0, s.Length - 8);
            return s.EndsWith(" Control", StringComparison.OrdinalIgnoreCase) ? s : s + " Control";
        }

        public static string Ship(string name) => Unnamed(name) ? "Ship" : Clean(name);

        /// <summary>A distance as you'd say it: "1.5 km", "450 m", "60 m".</summary>
        public static string Range(double m)
        {
            if (m >= 950) return (m / 1000).ToString("0.#", CultureInfo.InvariantCulture) + " km";
            double step = m >= 100 ? 50 : 10;
            return (Math.Max(1, Math.Round(m / step)) * step).ToString("0", CultureInfo.InvariantCulture) + " m";
        }

        /// <summary>Tags in [brackets] taken out, spaces tidied.</summary>
        public static string Clean(string name)
        {
            if (string.IsNullOrEmpty(name)) return "";
            var sb = new StringBuilder();
            int depth = 0;
            foreach (char ch in name)
            {
                if (ch == '[') { depth++; continue; }
                if (ch == ']') { if (depth > 0) depth--; continue; }
                if (depth == 0) sb.Append(ch);
            }
            return string.Join(" ", sb.ToString().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries));
        }
    }
}

/// <summary>The Control panel's picture: a title and the latest lines (newest last), fading out after the last one.</summary>
public static class ControlPanel
{
    /// <summary>
    /// Draws the panel w pixels wide at the canvas's origin (k = scale, 1 at 1080p); returns its height, 0 when nothing shows.
    /// backing = how solid its dark background is (AtcBackground / 100): 1 solid, 0 none (only the edge mark and the text).
    /// </summary>
    public static float Draw(ICanvas c, IList<ControlLine> lines, DockTheme theme, double now, double seconds, float w, float k, float maxH = float.MaxValue, float backing = 1)
    {
        if (lines == null || lines.Count == 0) return 0;
        double age = now - lines[lines.Count - 1].Time;
        float fade = age < seconds ? 1f : (float)Math.Max(0, 1 - (age - seconds) / 2);
        if (fade <= 0) return 0;
        float px = 19 * k, pad = 8 * k, gap = 5 * k, lh = px * 1.15f, head = 18 * k;
        var rows = new List<(string Text, HudColor Color, bool First)>();
        foreach (var line in lines)
        {
            if (now - line.Time > seconds + 2) continue;
            var col = line.Pilot ? theme.Dim : line.Level == 2 ? theme.Warn : line.Level == 1 ? theme.Good : theme.Text;
            bool first = true;
            foreach (var part in ControlPhrases.Wrap(line.Speaker.ToUpperInvariant() + ": " + line.Text, w - 2 * pad, t => c.TextWidth(t, px, false)))
            {
                rows.Add((part, col, first));
                first = false;
            }
        }
        if (rows.Count == 0) return 0;
        // too many for the box: the oldest lines go first, whole lines at a time
        while (rows.Count > 1 && Height(rows, pad, head, lh, gap) > maxH)
        {
            int cut = 1;
            while (cut < rows.Count && !rows[cut].First) cut++;
            if (cut >= rows.Count) break;
            rows.RemoveRange(0, cut);
        }
        int starts = 0;
        foreach (var r in rows) if (r.First) starts++;
        float h = 2 * pad + head + rows.Count * lh + Math.Max(0, starts - 1) * gap;
        if (backing > 0.001f) c.Rect(0, 0, w, h, (theme.Background.A > 0 ? theme.Background : HudColor.Black).WithAlpha(0.6f * fade * Math.Min(1, backing)));
        c.Rect(0, 0, 3 * k, h, theme.Main.WithAlpha(fade));
        c.Text("DOCKING CONTROL", pad, pad - 2 * k, 14 * k, theme.Main.WithAlpha(0.9f * fade), TextAlign.Left, true);
        float y = pad + head;
        bool any = false;
        foreach (var r in rows)
        {
            if (r.First && any) y += gap;
            c.Text(r.Text, pad, y, px, r.Color.WithAlpha(fade), TextAlign.Left, false);
            y += lh;
            any = true;
        }
        return h;
    }

    private static float Height(List<(string Text, HudColor Color, bool First)> rows, float pad, float head, float lh, float gap)
    {
        int starts = 0;
        foreach (var r in rows) if (r.First) starts++;
        return 2 * pad + head + rows.Count * lh + Math.Max(0, starts - 1) * gap;
    }

    /// <summary>A made-up exchange for previews (the settings window, the PiP editor), with times just before now.</summary>
    public static List<ControlLine> Sample(double now)
    {
        var d = new DockControl { Voice = "standard", Rng = new Random(1) };
        var at = new ControlInput { Seated = true, Ship = "Rocinante", HasDock = true, Station = "Tycho Station", PadId = 1, Range = 1500 };
        d.Request(now - 30, at);
        d.Update(now - 28, at);
        d.Update(now - 25.5, at); // your read-back
        at.Range = 70; at.Reading = true; at.SpeedLevel = 2;
        d.Update(now - 12, at);
        at.Range = 35; at.SpeedLevel = 0;
        d.Update(now - 2, at);
        return d.Lines;
    }
}

/// <summary>Where the Control panel's box sits: AtcX / AtcY / AtcWidth / AtcHeight, in % of the screen.</summary>
public static class ControlLayout
{
    public const float MinWidth = 15, MaxWidth = 80, MinHeight = 8, MaxHeight = 60;

    /// <summary>The box in pixels on a sw x sh screen, kept on it.</summary>
    public static (float X, float Y, float W, float H) Rect(DockSettings s, float sw, float sh)
    {
        float w = sw * DockPipLayout.Clamp(s.AtcWidth, MinWidth, MaxWidth) / 100, h = sh * DockPipLayout.Clamp(s.AtcHeight, MinHeight, MaxHeight) / 100;
        float x = DockPipLayout.Clamp(sw * s.AtcX / 100, 0, Math.Max(0, sw - w)), y = DockPipLayout.Clamp(sh * s.AtcY / 100, 0, Math.Max(0, sh - h));
        return (x, y, w, h);
    }

    /// <summary>The box at x, y, w x h pixels on a sw x sh screen: size kept to its limits, the whole box on the screen.</summary>
    public static void Place(DockSettings s, float x, float y, float w, float h, float sw, float sh)
    {
        if (sw <= 0 || sh <= 0) return;
        s.AtcWidth = (float)Math.Round(DockPipLayout.Clamp(w / sw * 100, MinWidth, MaxWidth), 1);
        s.AtcHeight = (float)Math.Round(DockPipLayout.Clamp(h / sh * 100, MinHeight, MaxHeight), 1);
        s.AtcX = (float)Math.Round(DockPipLayout.Clamp(x / sw * 100, 0, 100 - s.AtcWidth), 1);
        s.AtcY = (float)Math.Round(DockPipLayout.Clamp(y / sh * 100, 0, 100 - s.AtcHeight), 1);
    }

    /// <summary>
    /// Where to draw a panel of w x h (pixels) meant for x, y so it stays clear of another box (the PiP window, when it's
    /// up): unchanged if they don't meet; else just below it, or just above it, or beside it (right, then left), the first
    /// that fits on the sw x sh screen; or below it anyway, kept on the screen, when nothing fits.
    /// </summary>
    public static (float X, float Y) Avoid(float x, float y, float w, float h, float ox, float oy, float ow, float oh, float sw, float sh, float gap)
    {
        if (ow <= 0 || oh <= 0 || x >= ox + ow || ox >= x + w || y >= oy + oh || oy >= y + h) return (x, y);
        float cx = DockPipLayout.Clamp(x, 0, Math.Max(0, sw - w)), cy = DockPipLayout.Clamp(y, 0, Math.Max(0, sh - h));
        if (oy + oh + gap + h <= sh) return (cx, oy + oh + gap);
        if (oy - gap - h >= 0) return (cx, oy - gap - h);
        if (ox + ow + gap + w <= sw) return (ox + ow + gap, cy);
        if (ox - gap - w >= 0) return (ox - gap - w, cy);
        return (cx, DockPipLayout.Clamp(oy + oh + gap, 0, Math.Max(0, sh - h)));
    }

    /// <summary>
    /// Where the panel's box really goes on a sw x sh screen: its own box (Rect), moved clear of the PiP window's set place
    /// (Avoid), whether the PiP is up or not, so the panel never covers it and the shared HUD areas show the same spot.
    /// </summary>
    public static (float X, float Y, float W, float H) Placed(DockSettings s, float sw, float sh, float k = 1)
    {
        var (x, y, w, h) = Rect(s, sw, sh);
        var (px, py, pw, ph) = DockPipLayout.Rect(s, sw, sh);
        var (ax, ay) = Avoid(x, y, w, h, px, py, pw, ph, sw, sh, 8 * k);
        return (ax, ay, w, h);
    }

    public static void Reset(DockSettings s)
    {
        var d = new DockSettings();
        s.AtcX = d.AtcX; s.AtcY = d.AtcY; s.AtcWidth = d.AtcWidth; s.AtcHeight = d.AtcHeight;
    }

    public static void Copy(DockSettings to, DockSettings from)
    {
        to.AtcX = from.AtcX; to.AtcY = from.AtcY; to.AtcWidth = from.AtcWidth; to.AtcHeight = from.AtcHeight;
    }
}
