using System;
using System.Drawing;
using System.IO;
using ProtogenDocking;

internal static partial class Program
{
    /// <summary>Pictures of each Docking Assist style: full screen, PiP and a square LCD, over a sample camera picture.</summary>
    private static void StyleTests(string root)
    {
        var me = new DockFrame { Pos = new V3(0, 0, 0), Fwd = new V3(0, 0, 1), Up = new V3(0, 1, 0), Right = new V3(1, 0, 0) };
        // a little off square (6.5° left, 2.5° up), so the turn cue shows
        double fy = -6.5 * Math.PI / 180, fp = 2.5 * Math.PI / 180;
        var far = DockGuide.Read(me, new V3(-0.28, 0.19, 42.6), new V3(Math.Cos(fp) * Math.Sin(fy), Math.Sin(fp), Math.Cos(fp) * Math.Cos(fy)) * -1, new V3(0, 0, 1.8));
        var final = DockGuide.Read(me, new V3(0.15, 0.05, 2.2), new V3(0, 0, -1), new V3(0, 0, 0.6));
        string feedFile = Path.Combine(root, "Tests", "feed-sample.jpg");
        using var feed = File.Exists(feedFile) ? Image.FromFile(feedFile) : null;

        foreach (var style in DockStyles.Names)
        {
            if (style == "classic") continue;
            foreach (var (W, H, full, tag, rd) in new[] {
                         (1920, 1080, true, "full", far), (640, 360, false, "pip", far), (512, 512, false, "lcd", far),
                         (512, 512, false, "lcd-final", final), (512, 256, false, "couch-nodock", (DockReading)null) })
            {
                string name = "preview-" + style + "-" + tag + ".png";
                try
                {
                    using var bmp = new Bitmap(W, H);
                    using (var g = Graphics.FromImage(bmp))
                    {
                        GdiCanvas.Setup(g);
                        g.Clear(Color.Black);
                        var s = new DockScreen { Time = 12.3, Synthetic = true, Full = full, Style = style, LiveView = feed != null, Title = "DOCKING ASSIST" };
                        DockStyles.Layout(style, s, W, H);
                        if (feed != null) Cover(g, feed, new RectangleF(s.ViewX, s.ViewY, s.ViewW, s.ViewH));
                        var th = DockStyles.Palette(style, new DockTheme());
                        var gc = new GdiCanvas { G = g, Theme = th };
                        var rr = rd ?? new DockReading { HasTarget = false, Mine = "Connector Nose [Dock]" };
                        if (rd != null) { rd.Mine = "Connector Nose [Dock]"; rd.Target = "Docking Port 3"; rd.TargetGrid = "Tycho Yard"; DockSample.Scene(s, rd, me); }
                        DockStyles.Draw(style, gc, th, rr, s, W, H);
                    }
                    bmp.Save(Path.Combine(root, "Tests", name));
                    Check(true, "style " + style + ": picture -> Tests/" + name);
                }
                catch (Exception x) { Check(false, "style " + style + " " + tag + ": picture failed: " + x.Message); }
            }
        }

        // the settings window's Look tab: each sample in a few styles at the preview's sizes (full, PiP, LCD)
        try
        {
            using var bmp = new Bitmap(1640, 1500);
            using (var g = Graphics.FromImage(bmp))
            {
                GdiCanvas.Setup(g);
                g.Clear(Color.FromArgb(8, 10, 12));
                float y0 = 0;
                for (int k = 0; k < DockSample.Names.Length; k++)
                {
                    var sr = DockSample.Reading(k);
                    foreach (var (st, x0, w, h, full) in new[] { ("classic", 0f, 800f, 450f, true), ("holo", 820f, 480f, 270f, false), ("radial", 1320f, 300f, 300f, false) })
                    {
                        var st0 = g.Save();
                        g.TranslateTransform(x0, y0);
                        g.SetClip(new RectangleF(0, 0, w, h));
                        var th = DockStyles.Palette(st, new DockTheme());
                        DockSample.Draw(new GdiCanvas { G = g, Theme = th }, st, new DockTheme(), sr, full, w, h, 12.3);
                        g.Restore(st0);
                    }
                    y0 += 500;
                }
            }
            bmp.Save(Path.Combine(root, "Tests", "preview-look-tab.png"));
            Check(true, "look tab: samples -> Tests/preview-look-tab.png");
        }
        catch (Exception x) { Check(false, "look tab: picture failed: " + x.Message); }
        var cue = new RecordingCanvas();
        DockSample.Draw(cue, "holo", new DockTheme(), DockSample.Reading(0), false, 640, 360, 1);
        Check(DockGuide.Advice(DockSample.Reading(0)).StartsWith("TURN LEFT 18°"), "look tab: the turning sample says TURN LEFT 18° (" + DockGuide.Advice(DockSample.Reading(0)) + ")");

        var rec = new RecordingCanvas();
        var sn = new DockScreen { Time = 1, Full = true, Style = "holo" };
        DockStyles.Layout("holo", sn, 1920, 1080);
        Check(sn.ViewW > 1920 * 0.7f && sn.ViewH > 1080 * 0.8f, "holo: full-screen picture is most of the screen (" + sn.ViewW + " x " + sn.ViewH + ")");
        DockStyles.Draw("holo", rec, HoloStyle.Palette, new DockReading { HasTarget = false, Mine = "A" }, sn, 1920, 1080);
        Check(rec.Texts.Exists(t => t.Contains("NO DOCK")), "holo: no dock in range says so");
        var sc = new DockScreen { Style = "holo" };
        DockStyles.Layout("holo", sc, 512, 512);
        Check(sc.ViewW == 512 && sc.ViewH == 512, "holo: on screens the picture fills the screen");

        foreach (var st in new[] { "tactical", "bracket", "glass", "radial" })
        {
            var sf = new DockScreen { Time = 1, Full = true, Style = st };
            DockStyles.Layout(st, sf, 1920, 1080);
            Check(sf.ViewW > 1920 * 0.8f && sf.ViewH > 1080 * 0.7f, st + ": full-screen picture is most of the screen (" + sf.ViewW + " x " + sf.ViewH + ")");
            var rc = new RecordingCanvas();
            DockStyles.Draw(st, rc, DockStyles.Palette(st, new DockTheme()), new DockReading { HasTarget = false, Mine = "A" }, sf, 1920, 1080);
            Check(rc.Texts.Exists(x => x.Contains("NO DOCK")), st + ": no dock in range says so");
            var sl = new DockScreen { Style = st };
            DockStyles.Layout(st, sl, 512, 512);
            Check(sl.ViewW == 512 && sl.ViewH == 512, st + ": on screens the picture fills the screen");
            Check(DockStyles.Norm(st) == st, st + ": is a style name");
        }
        // per-place looks: own (Custom Data) > place setting > AssistStyle
        var ps = new DockSettings { AssistStyle = "tactical", PipStyle = "glass", LcdStyle = "radial" };
        Check(DockStyles.For(ps, "full", null) == "tactical" && DockStyles.For(ps, "pip", "") == "glass" && DockStyles.For(ps, "lcd", null) == "radial"
              && DockStyles.For(ps, "lcd", "bracket") == "bracket" && DockStyles.For(ps, "", null) == "tactical" && DockStyles.For(ps, "lcd", "nonsense") == "radial",
            "style: a screen's own look beats its place's, which beats AssistStyle");
        var back = DockSettings.Parse(ps.Write());
        Check(back.AssistStyle == "tactical" && back.FullStyle == "" && back.PipStyle == "glass" && back.LcdStyle == "radial", "style: place looks are saved and read back");
        Check(DockSettings.Parse("PipStyle=junk").PipStyle == "" && DockSettings.Parse("FullStyle=Bracket").FullStyle == "bracket", "style: a place look that's no style follows AssistStyle");
        Check(DockStyles.FromCustomData("[Dock]\nDockStyle=Radial\n") == "radial" && DockStyles.FromCustomData("dock style : glass") == "glass"
              && DockStyles.FromCustomData("Something=1\r\nDock_Style= tac \r\n") == "tactical" && DockStyles.FromCustomData("DockStyle=nope") == null
              && DockStyles.FromCustomData("") == null && DockStyles.FromCustomData("no style here") == null,
            "style: an LCD's Custom Data DockStyle= line is read");
        Check(DockStyles.Next("holo") == "tactical" && DockStyles.Next("classic") == "sleek" && DockStyles.Next("sleek") == "holo" && DockStyles.Norm("slim") == "sleek", "style: next cycles holo > tactical > bracket > glass > radial > classic > sleek");
    }

    private static void Cover(Graphics g, Image img, RectangleF box)
    {
        float s = Math.Max(box.Width / img.Width, box.Height / img.Height);
        float sw = box.Width / s, sh = box.Height / s;
        var src = new RectangleF((img.Width - sw) / 2, (img.Height - sh) / 2, sw, sh);
        g.DrawImage(img, box, src, GraphicsUnit.Pixel);
    }
}
