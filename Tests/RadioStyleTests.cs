using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using ProtogenDocking;

internal static partial class Program
{
    /// <summary>
    /// Docking Control's call in the full-screen views' header: every style (and the camera view) shows it in place of the
    /// title and the connector names, clear of the other text, with pictures in Tests/preview-*-full-radio.png.
    /// </summary>
    private static void RadioStyleTests(string root)
    {
        var me = new DockFrame { Pos = new V3(0, 0, 0), Fwd = new V3(0, 0, 1), Up = new V3(0, 1, 0), Right = new V3(1, 0, 0) };
        double fy = -6.5 * Math.PI / 180, fp = 2.5 * Math.PI / 180;
        var call = new ControlLine
        {
            Speaker = "Tycho Station Control", Level = 1, Time = 0,
            Text = "Rocinante, you're lined up. Cleared to dock at Docking Port 3, 4 m/s or less.",
        };
        string feedFile = Path.Combine(root, "Tests", "feed-sample.jpg");
        using var feed = File.Exists(feedFile) ? Image.FromFile(feedFile) : null;

        foreach (var style in DockStyles.Names.Concat(new[] { "cam" }))
        {
            DockReading Reading()
            {
                var r = DockGuide.Read(me, new V3(-0.28, 0.19, 42.6), new V3(Math.Cos(fp) * Math.Sin(fy), Math.Sin(fp), Math.Cos(fp) * Math.Cos(fy)) * -1, new V3(0, 0, 1.8));
                r.Mine = "Connector Nose [Dock]"; r.Target = "Docking Port 3"; r.TargetGrid = "Tycho Yard";
                return r;
            }
            DockScreen Screen(bool radio)
            {
                var s = new DockScreen { Time = 12.3, Synthetic = true, Full = true, Style = style == "cam" ? "" : style, LiveView = feed != null, Title = style == "cam" ? "DOCK CAM" : "DOCKING ASSIST", Radio = radio ? call : null };
                if (style == "cam") s.Scale = 1;
                else DockStyles.Layout(style, s, 1920, 1080);
                DockSample.Scene(s, Reading(), me);
                return s;
            }
            void Draw(ICanvas c, DockScreen s, DockTheme th)
            {
                if (style == "cam") DockCamRenderer.Draw(c, th, Reading(), s, 1920, 1080);
                else DockStyles.Draw(style, c, th, Reading(), s, 1920, 1080);
            }
            var theme = style == "cam" ? new DockTheme() : DockStyles.Palette(style, new DockTheme());

            // the header's text with and without the call
            var plain = new BoxCanvas();
            Draw(plain, Screen(false), theme);
            var with = new BoxCanvas();
            Draw(with, Screen(true), theme);
            var radio = with.Items.Where(i => i.Text.Contains("TYCHO STATION CONTROL") || i.Text.StartsWith("Rocinante")).ToList();
            Check(radio.Count > 0, style + " full screen: the call shows in the header");
            string pairText = "CONNECTOR NOSE [DOCK]";
            bool titleGone = style == "cam" ? !with.Items.Any(i => i.Text == "DOCK CAM") : !with.Items.Any(i => i.Text == "DOCKING ASSIST" || i.Text == "DOCK/ASSIST");
            float headerBottom = radio.Count > 0 ? radio.Max(i => i.Y + i.H) + 2 : 0;
            bool pairGone = !with.Items.Any(i => i.Text.StartsWith(pairText) && i.Y < headerBottom);
            Check(titleGone && pairGone, style + " full screen: the call takes the title's and the connector names' place");
            var others = with.Items.Except(radio).ToList();
            var clash = radio.SelectMany(a => others.Where(b => a.Overlaps(b)).Select(b => "'" + a.Text + "' over '" + b.Text + "'")).ToList();
            Check(clash.Count == 0, style + " full screen: the call covers no other text" + (clash.Count > 0 ? " (" + string.Join("; ", clash.Take(3)) + ")" : ""));
            var phaseItems = plain.Items.Where(i => i.Text == "LINE UP" || i.Text == "TURN" || i.Text == "APPROACH").ToList();
            Check(phaseItems.All(p => with.Items.Any(i => i.Text == p.Text)), style + " full screen: the phase stays up with the call");
            Check(with.Items.Count(i => i.Y > 1080 * 0.25f) == plain.Items.Count(i => i.Y > 1080 * 0.25f), style + " full screen: nothing below the header changes");

            string name = "preview-" + style + "-full-radio.png";
            try
            {
                using var bmp = new Bitmap(1920, 1080);
                using (var g = Graphics.FromImage(bmp))
                {
                    GdiCanvas.Setup(g);
                    g.Clear(Color.Black);
                    var s = Screen(true);
                    if (feed != null) Cover(g, feed, style == "cam" ? new RectangleF(0, 0, 1920, 1080) : new RectangleF(s.ViewX, s.ViewY, s.ViewW, s.ViewH));
                    Draw(new GdiCanvas { G = g, Theme = theme }, s, theme);
                }
                bmp.Save(Path.Combine(root, "Tests", name));
            }
            catch (Exception x) { Check(false, style + " radio picture failed: " + x.Message); }
        }
    }

    /// <summary>Records each text's box (estimated width), to check what overlaps what.</summary>
    private sealed class BoxCanvas : ICanvas
    {
        public sealed class Item
        {
            public string Text; public float X, Y, W, H;
            public bool Overlaps(Item o) => X < o.X + o.W - 1 && o.X < X + W - 1 && Y < o.Y + o.H - 1 && o.Y < Y + H - 1;
        }
        public readonly List<Item> Items = new List<Item>();
        public void Rect(float x, float y, float w, float h, HudColor color, float rotation = 0) { }
        public void Shape(HudShape shape, float x, float y, float w, float h, HudColor color, float rotation = 0) { }
        public void Text(string text, float x, float y, float px, HudColor color, TextAlign align, bool mono)
        {
            if (string.IsNullOrEmpty(text)) return;
            float w = TextWidth(text, px, mono);
            float x0 = align == TextAlign.Left ? x : align == TextAlign.Right ? x - w : x - w / 2;
            Items.Add(new Item { Text = text, X = x0, Y = y, W = w, H = px });
        }
        public float TextWidth(string text, float px, bool mono) => (text ?? "").Length * px * (mono ? 0.6f : 0.52f);
    }
}
