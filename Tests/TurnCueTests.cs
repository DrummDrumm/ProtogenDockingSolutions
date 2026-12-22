using System.Linq;
using ProtogenDocking;

internal static partial class Program
{
    /// <summary>The turn in words stays inside the picture, whichever way you have to turn, in every look and size.</summary>
    private static void TurnCueTests()
    {
        foreach (string style in DockStyles.Names)
        {
            bool ok = true;
            foreach (var (w, h) in new[] { (225f, 145f), (320f, 240f), (512f, 512f), (576f, 324f), (1920f, 1080f) })
                foreach (var (yaw, pitch) in new[] { (-18.0, 6.0), (18, -6), (-60, 20), (60, 20), (-3, 12) })
                {
                    var r = DockSample.Read(new V3(-3.2, 2.1, 55), yaw, pitch, new V3(0, 0, 1.5));
                    r.Mine = "Connector"; r.Target = "Port"; r.TargetGrid = "Yard";
                    var c = new BoxCanvas();
                    DockSample.Draw(c, style, DockTheme.Preset("amber"), r, false, w, h, 0);
                    string turn = DockGuide.Turn(r);
                    var words = c.Items.Where(i => i.Text == turn).ToList();
                    if (words.Count == 0 || words.Any(i => i.X < 0 || i.X + i.W > w)) ok = false;
                }
            Check(ok, style + ": the turn in words stays inside the picture");
        }
    }
}
