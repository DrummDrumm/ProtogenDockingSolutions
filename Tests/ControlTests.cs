using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using ProtogenDocking;

internal static partial class Program
{
    private static ControlInput Approaching(double range, int speed = 0, bool reading = true, bool overshot = false, long pad = 7, string padName = "Dock B-3 [Dock]") => new ControlInput
    {
        Seated = true, Ship = "Rocinante", HasDock = true, Station = "Tycho Station", Pad = padName, PadId = pad, Range = range,
        Reading = reading, SpeedLevel = speed, Overshot = overshot,
    };

    private static ControlInput DockedAt() => new ControlInput
    {
        Seated = true, Ship = "Rocinante", Docked = true, DockedStation = "Tycho Station", DockedPad = "Dock B-3",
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
        Check(DockControl.Names.Pad("Dock B-3 [Dock]") == "Dock B-3" && DockControl.Names.Pad("[Dock]") == "your berth", "control: pad names lose their tags");

        // the phrases: both voices have every call, several ways, each with the names it needs
        foreach (var belterVoice in new[] { false, true })
        {
            var tab = ControlPhrases.For(belterVoice);
            string vn = belterVoice ? "belter" : "standard";
            Check(ControlPhrases.All.Keys.All(tab.ContainsKey) && tab.Keys.All(ControlPhrases.All.ContainsKey), "phrases " + vn + ": the same calls in both voices");
            var need = new Dictionary<string, string[]>
            {
                ["request"] = new[] { "{control}", "{ship}" }, ["approved"] = new[] { "{pad}", "{speed}", "{ship}" }, ["newpad"] = new[] { "{pad}" },
                ["continue"] = new[] { "{pad}" }, ["depart"] = new[] { "{control}", "{ship}" },
            };
            var missing = new List<string>();
            foreach (var kv in tab)
                foreach (var line in kv.Value)
                {
                    if (!line.Contains("{ship}")) missing.Add(kv.Key + ": " + line);
                    if (need.TryGetValue(kv.Key, out var needs)) foreach (var x in needs) if (!line.Contains(x)) missing.Add(kv.Key + " lacks " + x + ": " + line);
                    if (System.Text.RegularExpressions.Regex.IsMatch(line.Replace("{ship}", "").Replace("{control}", "").Replace("{station}", "").Replace("{pad}", "").Replace("{speed}", "").Replace("{final}", ""), "[{}]"))
                        missing.Add(kv.Key + " has an unknown placeholder: " + line);
                }
            Check(missing.Count == 0, "phrases " + vn + ": every line names the ship and has what its call needs" + (missing.Count > 0 ? " (" + string.Join("; ", missing.Take(3)) + ")" : ""));
            int few = tab.Count(kv => kv.Value.Length < (belterVoice ? 2 : 3));
            Check(few == 0, "phrases " + vn + ": at least " + (belterVoice ? 2 : 3) + " ways to say each call");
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
            Check(said.Zip(said.Skip(1), (x, y) => x != y).All(b => b) && said.Distinct().Count() >= 3, "voice: calls vary and never repeat straight away (" + said.Distinct().Count() + " different)");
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
              && c.Lines[0].Text.Contains("Tycho Station Control") && c.Lines[0].Text.Contains("Rocinante"), "control: your request goes out (" + c.Lines.Last() + ")");
        c.Update(t + 1, Approaching(1480, reading: false));
        Check(c.Lines.Count == 1, "control: no answer before the reply delay");
        c.Update(t + 2, Approaching(1460, reading: false));
        Check(c.State == DockControl.Phase.Inbound && c.Lines.Count == 2 && !c.Lines[1].Pilot && c.Lines[1].Text.Contains("Dock B-3")
              && c.Lines[1].Text.Contains("10 m/s") && !c.Lines[1].Text.Contains("[Dock]"), "control: approved, with the berth and speed (" + c.Lines.Last() + ")");

        // too fast: one warning, not again until calm for a while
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
        int before = p.Lines.Count;
        p.Update(403, Approaching(470, reading: false, pad: 2, padName: "Dock B-4"));
        p.Update(404, Approaching(460, reading: false, pad: 1));
        p.Update(405, Approaching(450, reading: false, pad: 2, padName: "Dock B-4"));
        Check(p.Lines.Count == before, "control: no berth change while the pick flickers");
        p.Update(408.5, Approaching(440, reading: false, pad: 2, padName: "Dock B-4"));
        Check(p.Lines.Count == before + 1 && p.Lines.Last().Text.Contains("Dock B-4"), "control: berth change after it settles (" + p.Lines.Last() + ")");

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
}
