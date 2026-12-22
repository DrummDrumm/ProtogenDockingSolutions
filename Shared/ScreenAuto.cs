namespace ProtogenDocking;

/// <summary>
/// "Hide until a connector is in range" for the second screen's window: whether it should be up now. It comes up when a
/// dock is in range and goes a few seconds after the last one has gone, so it doesn't blink at the edge of range.
///  - Shown by hand with no dock in range: stays until it's hidden by hand, or until the next dock has come and gone.
///  - Hidden by hand: stays hidden until the next time a dock comes into range.
///  - While the second screen's layout is being edited it's up too, so its box is there to place.
/// </summary>
public sealed class ScreenAuto
{
    /// <summary>Seconds it stays up after the last dock has gone out of range.</summary>
    public const double Hold = 4;

    private bool target, present, editing, forced, dismissed;
    private double lastSeen;

    public bool Up => !dismissed && (present || forced || editing);

    /// <summary>What there is now: a dock in range, the layout being edited.</summary>
    public void Update(double now, bool dockInRange, bool layoutEditing)
    {
        target = dockInRange;
        editing = layoutEditing;
        bool was = present;
        if (target) { lastSeen = now; present = true; }
        else if (present && now - lastSeen >= Hold) present = false;
        if (present && !was) dismissed = false;
        if (!present && was) forced = false;
        if (!present && !editing) dismissed = false;
    }

    /// <summary>Its button: shown or hidden by hand.</summary>
    public void ByHand(bool show)
    {
        dismissed = !show;
        forced = show && !target;
        if (forced) present = false; // the dock that has just gone doesn't take it down again
    }

    public void Reset() { target = present = editing = forced = dismissed = false; }
}
