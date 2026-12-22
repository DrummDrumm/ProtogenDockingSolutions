using ProtogenDocking;

internal static partial class Program
{
    private static void ScreenAutoTests()
    {
        var a = new ScreenAuto();
        a.Update(0, false, false);
        Check(!a.Up, "screen auto: hidden with no dock in range");
        a.Update(1, true, false);
        Check(a.Up, "screen auto: up when a dock comes into range");
        a.Update(2, false, false); a.Update(4, true, false); a.Update(5, false, false); a.Update(7.9, false, false);
        Check(a.Up, "screen auto: stays up over a blink at the edge of range");
        a.Update(8.1, false, false);
        Check(!a.Up, "screen auto: hidden a few seconds after the dock has gone");

        a.ByHand(true); a.Update(100, false, false);
        Check(a.Up, "screen auto: shown by hand out of range, it stays");
        a.Update(101, true, false); a.Update(102, false, false); a.Update(107, false, false);
        Check(!a.Up, "screen auto: until the next dock has come and gone");
        a.ByHand(true); a.ByHand(false); a.Update(108, false, false);
        Check(!a.Up, "screen auto: or until it's hidden by hand");

        a.Update(110, true, false); a.ByHand(false); a.Update(111, true, false); a.Update(112, false, false); a.Update(113, true, false);
        Check(!a.Up, "screen auto: hidden by hand in range, it stays hidden");
        a.Update(114, false, false); a.Update(120, false, false); a.Update(121, true, false);
        Check(a.Up, "screen auto: and comes up the next time a dock is in range");

        a.Update(122, false, false); a.ByHand(true); a.Update(130, false, false);
        Check(a.Up, "screen auto: shown by hand just after a dock has gone, it stays");

        a.Reset(); a.Update(0, false, true);
        Check(a.Up, "screen auto: up while the layout is being edited");
        a.Update(1, false, false);
        Check(!a.Up, "screen auto: hidden again when the editing ends");

        Check(new DockSettings().SecondScreenAuto && !DockSettings.Parse(new DockSettings { SecondScreenAuto = false }.Write()).SecondScreenAuto,
            "settings: SecondScreenAuto on by default, written and read back");
    }
}
