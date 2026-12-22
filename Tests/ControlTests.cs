using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using ProtogenDocking;

internal static partial class Program
{
    private static ControlInput Approaching(double range, int speed = 0, bool reading = true, bool overshot = false, long pad = 7) => new ControlInput
    {
        Seated = true, Ship = "Rocinante", HasDock = true, Station = "Tycho Station", PadId = pad, Range = range,
        Reading = reading, SpeedLevel = speed, Overshot = overshot,
    };

    private static ControlInput DockedAt() => new ControlInput
    {
        Seated = true, Ship = "Rocinante", Docked = true, DockedStation = "Tycho Station", DockedPadId = 7,
    };

    private static void ControlTests(string root)
    {
        // the panel keeps clear of the PiP window
        {
            var av1 = ControlLayout.Avoid(29, 324, 576, 120, 12, 232, 584, 326, 1920, 1080, 8);
            Check(av1.Y == 566 && av1.X == 29, "control panel: over the PiP, it goes just below it (" + av1.X + ", " + av1.Y + ")");
            var av2 = ControlLayout.Avoid(29, 900, 576, 120, 12, 232, 584, 326, 1920, 1080, 8);
            Check(av2.X == 29 && av2.Y == 900, "control panel: clear of the PiP, it stays put");
            var cc = ControlLayout.Avoid(29, 900, 576, 120, 12, 700, 584, 370, 1920, 1080, 8);
            Check(cc.Y == 700 - 8 - 120, "control panel: no room below the PiP, it goes above it (" + cc.Y + ")");
            var d = ControlLayout.Avoid(29, 100, 576, 300, 12, 0, 584, 1080, 1920, 1080, 8);
            Check(d.X == 12 + 584 + 8 && d.Y == 100, "control panel: a PiP the screen's height, it goes beside it (" + d.X + ")");
            var over = new DockSettings { PipCorner = "tl", PipX = 0.6f, PipY = 21, AtcX = 1.5f, AtcY = 30 };
            var (_, oy, _, _) = ControlLayout.Placed(over, 1920, 1080);
            var (_, ppy, _, pph) = DockPipLayout.Rect(over, 1920, 1080);
            Check(oy >= ppy + pph, "control panel: its saved box over the PiP's place, it's placed below the PiP (" + oy + " >= " + (ppy + pph) + ")");
            var dflt = new DockSettings();
            var pr = ControlLayout.Rect(dflt, 1920, 1080);
            float pipW = 1920 * dflt.PipSize / 100, pipB = 1080 * dflt.PipY / 100 + pipW / dflt.PipAspect;
            Check(pr.Y >= pipB, "control panel: by default it starts below the default PiP (" + pr.Y + " >= " + pipB + ")");
        }
        // names
        Check(DockControl.Names.Control("Tycho", false) == "Tycho Control" && DockControl.Names.Control("Large Grid 4821", true) == "Ship Control"
              && DockControl.Names.Control("", false) == "Station Control", "control: names (unnamed grids get Station / Ship Control)");
        Check(DockControl.Names.Clean("Dock B-3 [Dock]") == "Dock B-3" && DockControl.Names.Clean("[Dock]") == "", "control: names lose their tags");
        Check(DockControl.Names.Control("Tycho Station", false) == "Tycho Control" && DockControl.Names.Control("Station", false) == "Station Control", "control: Tycho Station answers as Tycho Control");
        Check(DockControl.Names.Range(1460) == "1.5 km" && DockControl.Names.Range(2000) == "2 km" && DockControl.Names.Range(430) == "450 m" && DockControl.Names.Range(970) == "1 km" && DockControl.Names.Range(63) == "60 m",
              "control: distances as you'd say them");

        PhraseTests(root);
        {
            var b1 = new ControlBerths();
            bool unique = true, steady = true;
            var show = new List<string>();
            foreach (var (place, ship) in new[] { ("Tycho Station", false), ("Ceres", false), ("Ganymede Yard", false), ("Io Relay", false), ("MCRN Hephaestus", false), ("UN Luna Dock", false), ("", false), ("Behemoth", true) })
            {
                var names = Enumerable.Range(1, 30).Select(i => b1.Name(place, ship, 100000L * i + 17)).ToList();
                unique &= names.Distinct().Count() == 30 && names.Select(x => x.Split(' ')[0]).Distinct().Count() == 1;
                steady &= names[0] == new ControlBerths().Name(place, ship, 100017) && names[5] == b1.Name(place, ship, 600017);
                show.Add(place + ": " + string.Join(", ", names.Take(3)));
            }
            Check(unique, "berths: official names, one style per station, none twice (" + string.Join("; ", show) + ")");
            Check(steady, "berths: a connector keeps its name");
        }
        Check(ControlPhrases.BeltPlace("Tycho Station") && ControlPhrases.BeltPlace("Ceres Hub") && ControlPhrases.BeltPlace("OPA Outpost 7")
              && !ControlPhrases.BeltPlace("Luna Yard") && !ControlPhrases.BeltPlace("Station") && !ControlPhrases.BeltPlace(""), "voice: Belt stations are known by name");
        Check(ControlPhrases.NormVoice("Belta") == "belter" && ControlPhrases.NormVoice("lang belta") == "belter" && ControlPhrases.NormVoice("STANDARD") == "standard"
              && ControlPhrases.NormVoice("") == "auto" && ControlPhrases.NormVoice("klingon") == null, "voice: names");
        Check(DockSettings.Parse("AtcVoice=Belta").AtcVoice == "belter" && DockSettings.Parse("AtcVoice=junk").AtcVoice == "auto"
              && DockSettings.Parse(new DockSettings { AtcVoice = "standard" }.Write()).AtcVoice == "standard", "voice: saved and read back");
        {
            // never the same phrase twice running; the voice follows the setting and the station
            var vc = new DockControl { Rng = new Random(7), Voice = "standard" };
            var said = new List<string>();
            for (int i = 0; i < 12; i++) { vc.Request(i * 30, Approaching(1500, reading: false)); said.Add(vc.Lines.Last().Text); vc.Reset(); }
            Check(said.Zip(said.Skip(1), (x, y) => x != y).All(b => b) && said.Distinct().Count() >= 9, "voice: calls vary and never repeat straight away (" + said.Distinct().Count() + " of 12 different)");
            Check(!new DockControl { Voice = "standard" }.BelterNow, "voice: standard is never Belter");
            var bc = new DockControl { Voice = "belter" };
            bc.Request(0, Approaching(1500, reading: false));
            bc.Update(3, Approaching(1460, reading: false));
            Check(bc.Lines.All(l => l.Belter) && bc.Lines.Last().Key == "approved", "voice: belter talks Belter (" + bc.Lines.Last() + ")");
            var ac = new DockControl();
            ac.Request(0, Approaching(1500, reading: false));
            ac.Update(3, Approaching(1460, reading: false));
            Check(ac.BelterNow && ac.Lines.Last().Belter, "voice: auto talks Belter at Tycho Station");
        }

        // request -> approved after the reply delay, naming the pad and the speed
        var c = new DockControl();
        double t = 100;
        c.Update(t, Approaching(1500, reading: false));
        Check(c.State == DockControl.Phase.Idle && c.Lines.Count == 0, "control: quiet until you call (auto off)");
        string note = c.Request(t, Approaching(1500, reading: false));
        Check(note == "" && c.State == DockControl.Phase.Requested && c.Lines.Count == 1 && c.Lines[0].Pilot
              && c.Lines[0].Text.Contains("Tycho Control") && c.Lines[0].Text.Contains("Rocinante"), "control: your request goes out (" + c.Lines.Last() + ")");
        c.Update(t + 1, Approaching(1480, reading: false));
        Check(c.Lines.Count == 1, "control: no answer before the reply delay");
        c.Update(t + 2, Approaching(1460, reading: false));
        Check(c.State == DockControl.Phase.Inbound && c.Lines.Count == 2 && !c.Lines[1].Pilot && c.Lines[1].Text.Contains(new ControlBerths().Name("Tycho Station", false, 7))
              && c.Lines[1].Text.Contains("10 m/s"), "control: approved, with the berth and speed (" + c.Lines.Last() + ")");

        // too fast: one warning, not again until calm for a while
        c.Update(t + 4.5, Approaching(1400, reading: false));
        Check(c.Lines.Count == 3 && c.Lines[2].Pilot && c.Lines[2].ReadBack && c.Headline == c.Lines[1], "control: you read it back, and the header keeps Control's call (" + c.Lines.Last() + ")");
        c.Update(t + 10, Approaching(80, speed: 2));
        c.Update(t + 10.5, Approaching(75, speed: 2));
        Check(c.Lines.Count(l => l.Level == 2) == 1, "control: one 'reduce speed' while too fast");
        c.Update(t + 11, Approaching(70, speed: 0));
        c.Update(t + 13, Approaching(65, speed: 0));
        c.Update(t + 14, Approaching(62, speed: 2));
        Check(c.Lines.Count(l => l.Level == 2) == 1, "control: not again after only a short calm spell");
        c.Update(t + 15, Approaching(60, speed: 0));
        c.Update(t + 21, Approaching(55, speed: 0));
        c.Update(t + 22, Approaching(52, speed: 2));
        Check(c.Lines.Count(l => l.Level == 2) == 2, "control: again after 5 s of fine speed");

        // cleared within 40 m at a sensible speed
        c.Update(t + 23, Approaching(35, speed: 0));
        Check(c.State == DockControl.Phase.Cleared && c.Lines.Last().Level == 1 && c.Lines.Last().Key == "cleared", "control: cleared to dock inside 40 m (" + c.Lines.Last() + ")");

        // overshot: go around, at most every 20 s, then cleared again
        c.Update(t + 24, Approaching(10, overshot: true));
        Check(c.State == DockControl.Phase.Inbound && c.Lines.Last().Key == "goaround", "control: go around when past the dock (" + c.Lines.Last() + ")");
        int n = c.Lines.Count(l => l.Key == "goaround");
        c.Update(t + 25, Approaching(12, overshot: true));
        Check(c.Lines.Count(l => l.Key == "goaround") == n, "control: go around not repeated straight away");
        c.Update(t + 30, Approaching(30, speed: 0));
        Check(c.State == DockControl.Phase.Cleared, "control: cleared again once lined up");

        // docked, then departure
        c.Update(t + 40, DockedAt());
        Check(c.State == DockControl.Phase.Docked && c.Lines.Last().Key == "docked", "control: docked and welcomed (" + c.Lines.Last() + ")");
        c.Request(t + 100, DockedAt());
        Check(c.State == DockControl.Phase.DepartRequested && c.Lines.Last().Pilot && c.Lines.Last().Key == "depart", "control: the same call asks for departure while docked");
        c.Update(t + 102, DockedAt());
        Check(c.State == DockControl.Phase.Docked && c.Lines.Last().Key == "departok", "control: departure cleared (" + c.Lines.Last() + ")");
        c.Update(t + 110, Approaching(5, reading: false));
        Check(c.State == DockControl.Phase.Idle && (c.Lines.Last().Key == "clear" || c.Lines.Last().Key == "undocked"), "control: safe flight on undocking (" + c.Lines.Last() + ")");
        Check(c.Lines.Count <= DockControl.MaxLines, "control: the panel keeps the last " + DockControl.MaxLines + " lines");

        // auto: asks by itself once per way in, never on the way out
        var a = new DockControl { Auto = true, AutoRange = 2000 };
        a.Update(200, Approaching(1800, reading: false));
        Check(a.State == DockControl.Phase.Requested, "control auto: asks when a dock comes within range");
        var b = new DockControl { Auto = true, AutoRange = 2000 };
        b.Update(300, DockedAt());
        b.Update(301, Approaching(3, reading: false));
        b.Update(302, Approaching(50, reading: false));
        Check(b.State == DockControl.Phase.Idle && !b.Lines.Any(l => l.Pilot), "control auto: no request right after undocking");

        // berth change announced only once it settles
        var p = new DockControl();
        p.Request(400, Approaching(500, reading: false, pad: 1));
        p.Update(402, Approaching(480, reading: false, pad: 1));
        Func<int> calls = () => p.Lines.Count(l => !l.ReadBack);
        int before = calls();
        p.Update(403, Approaching(470, reading: false, pad: 2));
        p.Update(404, Approaching(460, reading: false, pad: 1));
        p.Update(405, Approaching(450, reading: false, pad: 2));
        Check(calls() == before, "control: no berth change while the pick flickers");
        p.Update(408.5, Approaching(440, reading: false, pad: 2));
        Check(calls() == before + 1 && p.Lines.Last().Text.Contains(new ControlBerths().Name("Tycho Station", false, 2)), "control: berth change after it settles (" + p.Lines.Last() + ")");

        // lost, nothing in range, not seated
        p.Update(410, new ControlInput { Seated = true, Ship = "Rocinante" });
        p.Update(419, new ControlInput { Seated = true, Ship = "Rocinante" });
        Check(p.State == DockControl.Phase.Idle && p.Lines.Last().Key == "lost", "control: approach cancelled when the dock is gone 8 s");
        Check(new DockControl().Request(0, new ControlInput { Seated = true }).Length > 0, "control: a note (no call) when nothing is in range");
        Check(new DockControl().Request(0, new ControlInput()).StartsWith("Sit"), "control: a note when not in a seat");

        // the panel: a preview picture of a whole exchange (Tests/preview-control-panel.png)
        var demo = new DockControl();
        demo.Request(0, Approaching(1500, reading: false));
        demo.Update(2, Approaching(1450, reading: false));
        demo.Update(20, Approaching(70, speed: 2));
        demo.Update(30, Approaching(35, speed: 0));
        var rec = new RecordingCanvas();
        float ph = ControlPanel.Draw(rec, demo.Lines, new DockTheme(), 31, 60, 576, 1);
        Check(ph > 0 && rec.Texts.Any(x => x.StartsWith("DOCKING CONTROL")) && rec.Texts.Any(x => x.Contains("ROCINANTE:")), "control panel: drawn (" + demo.Lines.Count + " lines)");
        Check(ControlPanel.Draw(new RecordingCanvas(), demo.Lines, new DockTheme(), 31 + 60 + 3, 60, 576, 1) == 0, "control panel: gone after its time");
        var clear = new RecordingCanvas();
        float clearH = ControlPanel.Draw(clear, demo.Lines, new DockTheme(), 31, 60, 576, 1, float.MaxValue, 0);
        Check(clearH == ph && clear.Count == rec.Count - 1 && clear.Texts.Count == rec.Texts.Count, "control panel: background None drops only the backing");
        try
        {
            using var bmp = new Bitmap(640, (int)ph + 40);
            using (var g = Graphics.FromImage(bmp))
            {
                GdiCanvas.Setup(g);
                g.Clear(Color.FromArgb(18, 20, 26));
                g.TranslateTransform(32, 20);
                ControlPanel.Draw(new GdiCanvas { G = g, Theme = new DockTheme() }, demo.Lines, new DockTheme(), 31, 60, 576, 1);
            }
            bmp.Save(Path.Combine(root, "Tests", "preview-control-panel.png"));
        }
        catch (Exception e) { Console.WriteLine("(no preview picture: " + e.Message + ")"); }

        // wrapping
        var wrapped = ControlPhrases.Wrap("one two three four five", 9, s => s.Length);
        Check(string.Join("|", wrapped) == "one two|three|four five", "control: words wrap to the panel's width (" + string.Join("|", wrapped) + ")");

        // settings
        var s0 = new DockSettings();
        Check(!s0.Atc && !s0.AtcAuto && !s0.AtcChat && s0.AtcRange == 2000, "control settings: off by default");
        var s1 = DockSettings.Parse(new DockSettings { Atc = true, AtcAuto = true, AtcChat = true, AtcRange = 1200, AtcKey = "Ctrl+Alt+R", AtcX = 5, AtcY = 40, AtcWidth = 25, AtcSeconds = 20 }.Write());
        Check(s1.Atc && s1.AtcAuto && s1.AtcChat && s1.AtcRange == 1200 && s1.AtcKey == "Ctrl+Alt+R" && s1.AtcX == 5 && s1.AtcY == 40 && s1.AtcWidth == 25 && s1.AtcSeconds == 20,
              "control settings: written and read back");
        Check(DockSettings.Parse(new DockSettings { AtcBackground = 35 }.Write()).AtcBackground == 35 && new DockSettings().AtcBackground == 100
              && DockSettings.Parse("AtcBackground=-5").AtcBackground == 0 && DockSettings.Parse("AtcBackground=300").AtcBackground == 100, "control settings: panel background read back and clamped");
        Check(DockSettings.Parse("AtcRange=99999\nAtcSeconds=0").AtcRange == DockSettings.AtcRangeMax && DockSettings.Parse("AtcSeconds=0").AtcSeconds == 3, "control settings: clamped");
        Check(DockSettings.Parse(new DockSettings { AtcHeight = 35 }.Write()).AtcHeight == 35 && DockSettings.Parse("AtcHeight=500").AtcHeight == ControlLayout.MaxHeight,
              "control settings: the panel's height read back and clamped");

        // the panel's box: its own place on the screen, moved and sized, kept on the screen
        var box = new DockSettings();
        var (bx, by, bw, bh) = ControlLayout.Rect(box, 1920, 1080);
        Check(Math.Abs(bx - 28.8f) < 0.01 && Math.Abs(by - 464.4f) < 0.01 && Math.Abs(bw - 576) < 0.01 && Math.Abs(bh - 237.6f) < 0.01, "control layout: default box (1.5%, 43%, 30% x 22%)");
        ControlLayout.Place(box, 1800, 1000, 600, 300, 1920, 1080);
        var (mx, my, mw, mh) = ControlLayout.Rect(box, 1920, 1080);
        Check(mx + mw <= 1920.5 && my + mh <= 1080.5 && Math.Abs(mw - 600) < 2 && Math.Abs(mh - 300) < 2, "control layout: moved past the edge stays on the screen");
        ControlLayout.Place(box, 0, 0, 10, 10, 1920, 1080);
        Check(box.AtcWidth == ControlLayout.MinWidth && box.AtcHeight == ControlLayout.MinHeight, "control layout: sized below its limits stops at them");
        ControlLayout.Reset(box);
        Check(box.AtcX == 1.5f && box.AtcY == 43 && box.AtcWidth == 30 && box.AtcHeight == 22, "control layout: reset");

        // a short box keeps the newest lines
        var lines = ControlPanel.Sample(0);
        var tall = new RecordingCanvas();
        float full = ControlPanel.Draw(tall, lines, new DockTheme(), 0, 1000, 576, 1);
        var shortC = new RecordingCanvas();
        float cut = ControlPanel.Draw(shortC, lines, new DockTheme(), 0, 1000, 576, 1, full * 0.6f);
        Check(cut > 0 && cut <= full * 0.6f + 0.5f && shortC.Texts.Any(x => lines.Last().Text.StartsWith(x.Split(':').Last().Trim().Split(' ')[0])) && shortC.Texts.Count < tall.Texts.Count,
              "control panel: a short box drops the oldest lines, keeps the newest");
    }

    /// <summary>Every template and part can be filled in whatever has a name; then many made-up dockings, read through.</summary>
    private static void PhraseTests(string root)
    {
        string[] fields = { "ship", "control", "station", "pad", "speed", "final", "range" };
        Func<bool, Dictionary<string, string>> names = named => new Dictionary<string, string>
        {
            ["ship"] = "Rocinante", ["control"] = "Tycho Control", ["station"] = named ? "Tycho Station" : "", ["pad"] = "Dock B-3",
            ["speed"] = "10", ["final"] = "4", ["range"] = "1.5 km",
        };
        var bad = new List<string>();
        foreach (var (table, parts, name) in new[]
                 {
                     (ControlPhrases.Standard, ControlPhrases.StandardParts, "standard"), (ControlPhrases.Belter, ControlPhrases.BelterParts, "belter"),
                     (ControlPhrases.Mars, ControlPhrases.StandardParts, "mars"), (ControlPhrases.Earth, ControlPhrases.StandardParts, "earth"),
                 })
        {
            foreach (var kv in table.Concat(parts))
            {
                foreach (var line in kv.Value)
                {
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(line, "<([^>]*)>"))
                        if (!parts.ContainsKey(m.Groups[1].Value.TrimEnd('?').ToLowerInvariant())) bad.Add(name + " " + kv.Key + ": unknown part " + m.Value);
                    foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(line, "{([^}]*)}"))
                        if (!fields.Contains(m.Groups[1].Value)) bad.Add(name + " " + kv.Key + ": unknown name " + m.Value);
                }
                foreach (bool named in new[] { true, false }) // the station
                    if (kv.Value.Count(l => ControlTalk.Usable(l, names(named))) < (table.ContainsKey(kv.Key) ? 2 : 3) && !(kv.Key == "transponder")) bad.Add(name + " " + kv.Key + ": too few wordings " + (named ? "with" : "without") + " a named station");
            }
        }
        foreach (var k in ControlPhrases.Mars.Keys.Concat(ControlPhrases.Earth.Keys)) if (!ControlPhrases.Standard.ContainsKey(k)) bad.Add("accent key " + k);
        Check(ControlPhrases.Standard.Keys.OrderBy(x => x).SequenceEqual(ControlPhrases.Belter.Keys.OrderBy(x => x)), "phrases: the same calls in both voices");
        Check(bad.Count == 0, "phrases: parts and names are known, and each call works at an unnamed station" + (bad.Count > 0 ? " (" + string.Join("; ", bad.Take(6)) + ")" : ""));

        // thousands of each call, checked for what it must say and for broken text
        var talk = new ControlTalk { Rng = new Random(3) };
        var wrong = new List<string>();
        int longest = 0; string longestLine = "";
        var variety = new Dictionary<string, HashSet<string>>();
        foreach (var (belter, accent, set) in new[] { (false, (Dictionary<string, string[]>)null, "standard"), (true, null, "belter"), (false, ControlPhrases.Mars, "mars"), (false, ControlPhrases.Earth, "earth") })
            foreach (bool named in new[] { true, false }) // the station
                foreach (var key in ControlPhrases.Standard.Keys)
                {
                    string before = null;
                    var seen = variety[set + (named ? " " : " unnamed ") + key] = new HashSet<string>();
                    for (int i = 0; i < 400; i++)
                    {
                        string s = talk.Line(key, names(named), belter, accent);
                        seen.Add(s);
                        if (s == before) wrong.Add("twice running: " + s);
                        before = s;
                        if (s.IndexOfAny(new[] { '<', '>', '{', '}' }) >= 0 || s.Contains("  ") || s.Contains(" .") || s.Contains(" ,") || s.Contains(",.") || s.Contains("?,") || s.Contains(".,")
                            || s.Contains(",,") || s.Contains(". .") || !".!?".Contains(s[s.Length - 1])) wrong.Add("broken: " + s);
                        foreach (var after in System.Text.RegularExpressions.Regex.Matches(s, "[.!?] ([a-z])").Cast<System.Text.RegularExpressions.Match>()) wrong.Add("small letter: " + s);
                        if ((key.StartsWith("approved") || key == "newpad" || key == "continue") && !s.Contains("Dock B-3")) wrong.Add("no berth: " + s);
                        if (key.StartsWith("approved") && !s.Contains("10 m/s")) wrong.Add("no speed: " + s);
                        if (key == "request" && (!s.Contains("Rocinante") || !s.Contains("Tycho Control"))) wrong.Add("who: " + s);
                        if (s.Length > longest) { longest = s.Length; longestLine = s; }
                    }
                }
        Check(wrong.Count == 0, "phrases: made-up calls all read right" + (wrong.Count > 0 ? " (" + wrong.Count + ": " + string.Join(" | ", wrong.Distinct().Take(12)) + ")" : ""));
        Check(longest <= 135, "phrases: short enough for the header (" + longest + ": " + longestLine + ")");
        Check(variety["standard approved"].Count > 120 && variety["belter approved"].Count > 120 && variety["standard request"].Count >= 20, "phrases: many ways to say a call (approved "
              + variety["standard approved"].Count + " / " + variety["belter approved"].Count + ", request " + variety["standard request"].Count + " / " + variety["belter request"].Count + ")");
        Check(ControlPhrases.Accent("MCRN Donnager") == ControlPhrases.Mars && ControlPhrases.Accent("UN Luna Yard") == ControlPhrases.Earth && ControlPhrases.Accent("Marshall's Rest") == null
              && ControlPhrases.Accent("Union Hub") == null, "phrases: Mars and Earth stations are known by whole words");

        // how it goes shapes the talk
        var d = new DockControl { Rng = new Random(5), Voice = "standard" };
        Func<string, ControlLine> last = key => d.Lines.Last(l => l.Key == key);
        d.Request(0, Approaching(1500, reading: false));
        d.Update(2, Approaching(1400, reading: false));
        d.Update(20, Approaching(90, speed: 2));
        d.Update(24, Approaching(80, speed: 0));
        d.Update(30, Approaching(70, speed: 0));
        d.Update(31, Approaching(60, speed: 2));
        Check(d.Lines.Count(l => l.Key == "slow") == 2, "talk: a second speed warning is its own call (" + last("slow").Text + ")");
        d.Update(200, Approaching(35, speed: 0));
        Check(!d.Lines.Any(l => l.ReadBack && l.Time >= 199), "talk: a read-back that's long past isn't said");

        // whole conversations to read (Tests/preview-control-talk.txt)
        var sb = new System.Text.StringBuilder();
        int seed = 1;
        foreach (var place in new[] { "Tycho Station", "Ganymede Yard", "MCRN Hephaestus", "UN Luna Dock" })
        {
            var t = new DockControl { Rng = new Random(seed++), Said = l => sb.AppendLine("  " + l) };
            double now = 0;
            for (int visit = 0; visit < 4; visit++)
            {
                sb.AppendLine(place + ", visit " + (visit + 1));
                Func<double, int, bool, ControlInput> at = (range, speed, over) => { var x = Approaching(range, speed, range < 200, over); x.Station = place; return x; };
                Action<double, ControlInput> run = (secs, x) => { for (double e = now + secs; now < e; now += 0.5) t.Update(now, x); };
                t.Request(now, at(1500, 0, false)); run(10, at(1450, 0, false));
                if (visit == 1 || visit == 3) { run(5, at(90, 2, false)); run(8, at(60, 0, false)); }
                if (visit == 3) { run(5, at(55, 2, false)); run(5, at(20, 0, true)); run(8, at(50, 0, false)); }
                run(8, at(30, 0, false));
                var docked = DockedAt(); docked.DockedStation = place;
                run(visit == 2 ? 60 : 400, docked);
                t.Request(now, docked); run(8, docked);
                run(5, at(20, 0, false));
                now += 60;
            }
        }
        File.WriteAllText(Path.Combine(root, "Tests", "preview-control-talk.txt"), sb.ToString());
    }
}
