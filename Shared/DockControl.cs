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

    /// <summary>A free dock is in range: the station (or ship) it's on, its connector, and the range to it (m).</summary>
    public bool HasDock;
    public string Station, Pad;
    public bool StationIsShip;
    public long PadId;
    public double Range;

    /// <summary>The docking figures are known (the dock is Docking Solutions' pick, within its range): the speed level
    /// (0 fine, 1 a bit fast, 2 too fast), past the dock's face, close and square enough to lock.</summary>
    public bool Reading;
    public int SpeedLevel;
    public bool Overshot, LockReady;

    /// <summary>A connector of yours is connected to another grid: that grid and its connector.</summary>
    public bool Docked;
    public string DockedStation, DockedPad;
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
    public const int MaxLines = 6;
    /// <summary>Seconds between a call and Control's answer.</summary>
    public const double ReplyDelay = 1.8;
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

    /// <summary>Picks among each call's phrases (never the same one twice running); set a seed for tests.</summary>
    public Random Rng = new Random();
    private readonly Dictionary<string, int> lastPick = new Dictionary<string, int>();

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
    }

    public void Update(double now, ControlInput input)
    {
        last = input;
        if (!input.Seated)
        {
            // left the seat: a call in progress ends; being docked is remembered
            if (State != Phase.Docked) { State = Phase.Idle; pending = null; pendingAt = -1; }
            return;
        }
        if (pending != null && now >= pendingAt)
        {
            var p = pending;
            pending = null; pendingAt = -1;
            p(now);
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
                Take(input);
                Say(now, false, otherStation ? "approved" : "newpad", 0);
                if (State == Phase.Cleared) State = Phase.Inbound;
            }
            return;
        }
        candidateId = padId;

        if (!input.Reading) return;
        if (input.SpeedLevel >= 2)
        {
            calmSince = -1;
            if (speedArmed) { speedArmed = false; Say(now, false, "slow", 2); }
        }
        else if (input.SpeedLevel == 0)
        {
            if (calmSince < 0) calmSince = now;
            else if (!speedArmed && now - calmSince >= SpeedRearm) speedArmed = true;
        }
        if (input.Overshot && input.Range <= GoAroundRange)
        {
            if (now >= goAroundAt) { goAroundAt = now + GoAroundEvery; Say(now, false, "goaround", 2); State = Phase.Inbound; }
            return;
        }
        if (State == Phase.Inbound && input.Range <= ClearRange && input.SpeedLevel < 2 && !input.Overshot)
        {
            State = Phase.Cleared;
            Say(now, false, "cleared", 1);
        }
    }

    private void EnterDocked(double now, ControlInput input, bool announce)
    {
        station = input.DockedStation ?? "";
        stationIsShip = input.DockedIsShip;
        pad = input.DockedPad ?? "";
        State = Phase.Docked;
        departCleared = false;
        pending = null; pendingAt = -1;
        if (announce) Say(now, false, "docked", 1);
    }

    private void Take(ControlInput input)
    {
        station = input.Station ?? "";
        stationIsShip = input.StationIsShip;
        pad = input.Pad ?? "";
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
            Say(t, false, "approved", 0);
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
            Say(t, false, "departok", 1);
        });
        return "";
    }

    private void Reply(double now, Action<double> what)
    {
        pending = what;
        pendingAt = now + ReplyDelay;
    }

    /// <summary>A phrase number for this call: random, but not the one it used last time.</summary>
    private int Pick(string key, bool belter)
    {
        int n = ControlPhrases.For(belter).TryGetValue(key, out var list) ? list.Length : 1;
        string id = (belter ? "b:" : "s:") + key;
        int was = lastPick.TryGetValue(id, out var w) ? w : -1;
        int i = n <= 1 ? 0 : was < 0 ? Rng.Next(n) : Rng.Next(n - 1);
        if (n > 1 && was >= 0 && i >= was) i++;
        lastPick[id] = i;
        return i;
    }

    private void Say(double now, bool pilot, string key, int level)
    {
        bool belter = BelterNow;
        var vars = new Dictionary<string, string>
        {
            ["ship"] = ShipName,
            ["control"] = ControlName,
            ["station"] = Names.Station(station, stationIsShip),
            ["pad"] = Names.Pad(pad),
            ["speed"] = Num(DockGuide.SafeSpeed(100)),
            ["final"] = Num(DockGuide.SafeSpeed(ClearRange)),
        };
        var line = new ControlLine
        {
            Pilot = pilot,
            Speaker = pilot ? ShipName : ControlName,
            Text = ControlPhrases.Text(key, Pick(key, belter), vars, belter),
            Key = key,
            Belter = belter,
            Level = level,
            Time = now,
        };
        Lines.Add(line);
        while (Lines.Count > MaxLines) Lines.RemoveAt(0);
        try { Said?.Invoke(line); } catch { }
    }

    private static string Num(double v) => v.ToString("0", CultureInfo.InvariantCulture);

    /// <summary>Names as Control says them.</summary>
    public static class Names
    {
        /// <summary>A name the game made up ("Large Grid 1234", "Static Grid 5678") or none: no proper name.</summary>
        public static bool Unnamed(string name) =>
            string.IsNullOrWhiteSpace(name) || name.IndexOf("Grid", StringComparison.OrdinalIgnoreCase) >= 0;

        public static string Station(string name, bool ship) => Unnamed(name) ? (ship ? "the ship" : "the station") : Clean(name);

        public static string Control(string name, bool ship) => Unnamed(name) ? (ship ? "Ship Control" : "Station Control") : Clean(name) + " Control";

        public static string Ship(string name) => Unnamed(name) ? "Ship" : Clean(name);

        /// <summary>A connector's name without tags like [Dock]; "your berth" when nothing is left.</summary>
        public static string Pad(string name)
        {
            string s = Clean(name);
            return s.Length == 0 ? "your berth" : s;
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

/// <summary>Control's phrases, a few of each so it doesn't sound canned. {ship}, {control}, {station}, {pad}, {speed}, {final} are filled in.</summary>
public static class ControlPhrases
{
    public static readonly Dictionary<string, string[]> All = new Dictionary<string, string[]>
    {
        ["request"] = new[]
        {
            "{control}, {ship}, requesting docking.",
            "{control}, this is {ship}, request permission to dock.",
            "{control}, {ship} inbound, requesting a berth.",
            "{ship} to {control}: requesting clearance to dock.",
            "{control}, {ship}. Looking for a berth, please.",
            "{control}, {ship} on approach. Request docking.",
        },
        ["approved"] = new[]
        {
            "{ship}, {control}, docking approved. Proceed to {pad}. Speed {speed} m/s inside 100 m.",
            "{ship}, {control}, you're cleared to approach. Your berth is {pad}. Keep it under {speed} m/s inside 100 m.",
            "{ship}, {control}. Approved, berth {pad}. Hold {speed} m/s or less inside 100 m.",
            "{ship}, roger. Take {pad}. Speed limit {speed} m/s inside 100 m.",
            "{ship}, {control}, we have you. {pad} is yours. No more than {speed} m/s inside 100 m.",
            "{ship}, approach approved to {pad}. Watch your speed: {speed} m/s inside 100 m.",
        },
        ["continue"] = new[]
        {
            "{ship}, continue approach to {pad}.",
            "{ship}, {pad} is still yours. Continue.",
            "{ship}, no change. Continue to {pad}.",
            "{ship}, we still have you for {pad}. Keep coming.",
        },
        ["newpad"] = new[]
        {
            "{ship}, change of berth. Proceed to {pad}.",
            "{ship}, revised berth: {pad}.",
            "{ship}, correction, you're on {pad} now.",
            "{ship}, berth reassigned. Make for {pad}.",
        },
        ["noberth"] = new[]
        {
            "{ship}, {control}, no free berth for you right now. Stand by.",
            "{ship}, all our berths are taken. Hold position and call again.",
            "{ship}, {control}, nothing free at the moment. Stand off and wait.",
        },
        ["cleared"] = new[]
        {
            "{ship}, on approach to {pad}. Cleared to dock.",
            "{ship}, you're lined up. Cleared to dock at {pad}, {final} m/s or less.",
            "{ship}, looking good. Cleared to dock at {pad}.",
            "{ship}, nice and straight. Cleared to {pad}, {final} m/s on contact.",
            "{ship}, {pad} is ready for you. Cleared to dock.",
        },
        ["slow"] = new[]
        {
            "{ship}, reduce speed.",
            "{ship}, you're coming in hot. Slow down.",
            "{ship}, check your speed.",
            "{ship}, too fast for the approach. Ease off.",
            "{ship}, slow it down, please.",
        },
        ["goaround"] = new[]
        {
            "{ship}, go around. Back out and line up again.",
            "{ship}, you've overshot. Go around and line up again.",
            "{ship}, abort the approach. Go around.",
            "{ship}, you're past the berth. Back off and try again.",
        },
        ["docked"] = new[]
        {
            "{ship}, docked at {pad}. Welcome to {station}.",
            "{ship}, hard seal at {pad}. Welcome aboard {station}.",
            "{ship}, we show you locked at {pad}. Welcome to {station}.",
            "{ship}, good seal on {pad}. Enjoy your stay at {station}.",
            "{ship}, nicely done. You're docked at {pad}.",
        },
        ["depart"] = new[]
        {
            "{control}, {ship}, requesting departure.",
            "{control}, {ship}, ready to depart.",
            "{control}, {ship} at {pad}, request clearance to leave.",
            "{control}, {ship}. All set, requesting departure.",
        },
        ["departok"] = new[]
        {
            "{ship}, departure cleared. Release when ready, {speed} m/s until 100 m out.",
            "{ship}, you're cleared to depart. Undock when ready.",
            "{ship}, cleared to leave {pad}. Keep it under {speed} m/s until 100 m out.",
            "{ship}, the way out is clear. Release when ready.",
        },
        ["clear"] = new[]
        {
            "{ship}, you're clear of the berth. Safe flight.",
            "{ship}, clear of {station}. Good flying.",
            "{ship}, you're clear. Safe travels.",
            "{ship}, departure complete. Fly safe.",
            "{ship}, {control}, we see you clear. Come back soon.",
        },
        ["undocked"] = new[]
        {
            "{ship}, we see you off the berth. Departure noted, safe flight.",
            "{ship}, you left without a call, but we saw you go. Safe flight.",
            "{ship}, unannounced departure noted. Fly safe.",
        },
        ["lost"] = new[]
        {
            "{ship}, {control}, we've lost your approach. Call again when inbound.",
            "{ship}, we don't see you on approach any more. Call again when you're ready.",
            "{ship}, approach cancelled, we've lost you. Call again.",
        },
        ["leaving"] = new[]
        {
            "{ship}, you're leaving our area. Approach cancelled.",
            "{ship}, you're out of our space. Approach cancelled.",
            "{ship}, looks like you're not stopping. Approach cancelled.",
        },
    };

    /// <summary>
    /// The Belter voice (/dock atc voice belter, or auto at a Belt station): the same calls in Belter creole mixed with
    /// English, kept easy to read. The same placeholders as All.
    /// </summary>
    public static readonly Dictionary<string, string[]> Belter = new Dictionary<string, string[]>
    {
        ["request"] = new[]
        {
            "Oye, {control}, {ship} here. Mi want dock, sasa ke?",
            "{control}, {ship}. Request docking, kopeng.",
            "Oye {control}! {ship} coming in, need a berth.",
            "{control}, is {ship}. Mi need berth, ya?",
            "{ship} to {control}: mi ready to dock. Taki.",
        },
        ["approved"] = new[]
        {
            "Oye {ship}, {control}. Dock is gut. You go {pad}, na more than {speed} m/s inside 100 m, sasa ke?",
            "{ship}, taki for calling. {pad} is for you. Keep under {speed} m/s inside 100 m.",
            "Ya, {ship}. Come to {pad}, kopeng. Below {speed} m/s inside 100 m.",
            "{ship}, {control}. Gut, gut. Berth {pad}. {speed} m/s max inside 100 m, or bosmang yell.",
            "Oye {ship}! {pad} open for you. {speed} m/s inside 100 m, sasa ke?",
        },
        ["continue"] = new[]
        {
            "{ship}, {pad} still yours. Keep coming.",
            "Oye {ship}, you still go {pad}, ya.",
            "{ship}, na change. {pad}, kopeng.",
        },
        ["newpad"] = new[]
        {
            "Oye {ship}, change. You go {pad} now, sasa ke?",
            "{ship}, new berth for you: {pad}.",
            "{ship}, na that one. Go {pad}.",
        },
        ["noberth"] = new[]
        {
            "{ship}, {control}. Na berth free now, kopeng. Wait.",
            "Oye {ship}, all full. Wait little, sasa ke?",
        },
        ["cleared"] = new[]
        {
            "{ship}, you lined up gut. Dock at {pad}, {final} m/s or less.",
            "Oye {ship}, clear to dock at {pad}. Easy, {final} m/s.",
            "{ship}, gut line. Come in to {pad}.",
            "Ya, {ship}. {pad} waiting for you. Clear to dock.",
        },
        ["slow"] = new[]
        {
            "Oye {ship}! Too fast, slow down!",
            "{ship}, slow, slow! Na want you in the wall, kopeng.",
            "{ship}, you come in hot like inyalowda. Slow down.",
            "Oye, {ship}! Speed down, sasa ke?",
        },
        ["goaround"] = new[]
        {
            "{ship}, you go past. Go around, line up again.",
            "Oye {ship}, you miss it. Back out, try again, kopeng.",
            "{ship}, na gut. Go around.",
        },
        ["docked"] = new[]
        {
            "{ship}, docked at {pad}. Welcome to {station}, beltalowda.",
            "Oye {ship}, gut seal at {pad}. Welcome to {station}.",
            "{ship}, you docked at {pad}. Taki, kopeng. Welcome.",
            "Welcome to {station}, {ship}. Seal is gut at {pad}.",
        },
        ["depart"] = new[]
        {
            "Oye {control}, {ship} want to go.",
            "{control}, {ship}. Ready to leave, sasa ke?",
            "{control}, {ship} going out. Clear me, kopeng.",
        },
        ["departok"] = new[]
        {
            "{ship}, you clear to go. Release when ready, {speed} m/s until 100 m out.",
            "Ya, {ship}. Go when ready, kopeng. Easy until 100 m.",
            "Oye {ship}, departure gut. Undock when ready.",
        },
        ["clear"] = new[]
        {
            "{ship}, you clear. Gut flying, beltalowda.",
            "Oye {ship}, clear of {station}. Taki, and go safe.",
            "{ship}, you out. Mi pensa we see you again, kopeng.",
        },
        ["undocked"] = new[]
        {
            "{ship}, we see you off the berth. Go safe, kopeng.",
            "Oye {ship}, you leave without asking? Go safe anyway.",
        },
        ["lost"] = new[]
        {
            "{ship}, {control}. Mi na see you now. Call again when coming in.",
            "Oye {ship}, keting? We lose you. Call again.",
        },
        ["leaving"] = new[]
        {
            "{ship}, you leaving our space. Approach cancelled.",
            "Oye {ship}, you going away. Na dock today, ya?",
        },
    };

    /// <summary>The phrases for a voice: Belter, or the standard ones.</summary>
    public static Dictionary<string, string[]> For(bool belter) => belter ? Belter : All;

    /// <summary>Names that make a station Belter for the auto voice: Belt rocks and stations, the OPA.</summary>
    public static readonly string[] BeltNames =
    {
        "Ceres", "Eros", "Tycho", "Pallas", "Vesta", "Hygiea", "Juno", "Medina", "Anderson", "Belt", "OPA", "Rock",
        "Psyche", "Thule", "Hektor", "Trojan",
    };

    /// <summary>A station (or ship) name that sounds Belter: auto uses the Belter voice there.</summary>
    public static bool BeltPlace(string name)
    {
        if (string.IsNullOrEmpty(name)) return false;
        foreach (var w in name.Split(new[] { ' ', '-', '_', '.', ',', '\'', '(', ')', '[', ']' }, StringSplitOptions.RemoveEmptyEntries))
            foreach (var b in BeltNames)
                if (w.Equals(b, StringComparison.OrdinalIgnoreCase) || (b.Length > 3 && w.StartsWith(b, StringComparison.OrdinalIgnoreCase))) return true;
        return false;
    }

    /// <summary>The voices: auto (Belter at a Belt station, else standard), standard, belter.</summary>
    public static readonly string[] Voices = { "auto", "standard", "belter" };

    /// <summary>A voice's name tidied ("Belta" or "lang belta" = belter), or null when it's none.</summary>
    public static string NormVoice(string v)
    {
        v = (v ?? "").Trim().ToLowerInvariant().Replace(" ", "");
        if (v == "auto" || v == "") return "auto";
        if (v == "standard" || v == "std" || v == "english" || v == "inner" || v == "inyalowda") return "standard";
        if (v == "belter" || v == "belta" || v == "langbelta" || v == "creole" || v == "beltalowda") return "belter";
        return null;
    }

    /// <summary>One of a call's phrases, filled in; variant picks which (any int).</summary>
    public static string Text(string key, int variant, IDictionary<string, string> vars, bool belter)
    {
        if (!For(belter).TryGetValue(key, out var list) || list.Length == 0) return Text(key, variant, vars);
        return Fill(list[Math.Abs(variant % list.Length)], vars);
    }

    public static string Text(string key, int variant, IDictionary<string, string> vars)
    {
        if (!All.TryGetValue(key, out var list) || list.Length == 0) return key;
        return Fill(list[Math.Abs(variant % list.Length)], vars);
    }

    public static string Fill(string template, IDictionary<string, string> vars)
    {
        var sb = new StringBuilder(template);
        foreach (var kv in vars) sb.Replace("{" + kv.Key + "}", kv.Value ?? "");
        return sb.ToString();
    }

    /// <summary>Words fitted into lines no wider than max (by the given measure); a word longer than a line gets its own.</summary>
    public static List<string> Wrap(string text, float max, Func<string, float> width)
    {
        var lines = new List<string>();
        var cur = new StringBuilder();
        foreach (var word in (text ?? "").Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries))
        {
            string tryLine = cur.Length == 0 ? word : cur + " " + word;
            if (cur.Length > 0 && width(tryLine) > max) { lines.Add(cur.ToString()); cur.Clear(); cur.Append(word); }
            else { cur.Clear(); cur.Append(tryLine); }
        }
        if (cur.Length > 0) lines.Add(cur.ToString());
        return lines;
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
        var at = new ControlInput { Seated = true, Ship = "Rocinante", HasDock = true, Station = "Tycho Station", Pad = "Dock B-3", PadId = 1, Range = 1500 };
        d.Request(now - 30, at);
        d.Update(now - 28, at);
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
