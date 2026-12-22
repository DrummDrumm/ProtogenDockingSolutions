using System;

namespace ProtogenDocking;

/// <summary>
/// The turn cue every Docking Assist style and the dock camera overlay draw around the crosshair: a diamond that sits
/// the way you have to turn (pitch and yaw in the dock camera's view) to face the dock square, with the turn written
/// beside it ("RIGHT 12°, UP 3.5°"). Turn towards the diamond and it slides into the crosshair. Off-square by
/// <see cref="FullScale"/> or more, it rides the rim with an arrow; square to within half a degree, it's hidden.
/// </summary>
public static class TurnCue
{
    /// <summary>Degrees off square that put the diamond on the rim.</summary>
    public const double FullScale = 45;

    /// <summary>radius = how far the diamond can go from the crosshair (px); u = the drawing's scale (1 at 1080p); width = the drawing's (the words stay inside it).</summary>
    public static void Draw(ICanvas c, DockTheme t, DockReading r, float cx, float cy, float radius, float u, float width)
    {
        if (r == null || !r.HasTarget || r.Locked || r.Connectable || r.Misalign < 0.5) return;
        if (r.TurnRight == 0 && r.TurnUp == 0) return;
        // square root: a couple of degrees still moves the diamond clear of the crosshair
        double f = Math.Min(1, Math.Sqrt(r.Misalign / FullScale));
        bool rim = r.Misalign >= FullScale;
        float dx = (float)r.TurnRight, dy = (float)-r.TurnUp;
        float mx = cx + dx * (float)f * radius, my = cy + dy * (float)f * radius;
        var col = r.Misalign <= 2 ? t.Good : r.Misalign <= DockGuide.LockAngle ? t.Warn : t.Bad;
        float th = Math.Max(1, 1.5f * u), d = Math.Max(4, 8 * u);

        // dotted line out from the crosshair's gap to the diamond
        float len = (float)Math.Sqrt((mx - cx) * (mx - cx) + (my - cy) * (my - cy));
        float start = 14 * u, dash = Math.Max(2, 4 * u), step = Math.Max(5, 9 * u);
        for (float s = start; s + dash < len - d - 2 * u; s += step)
            DockCamRenderer.Line(c, cx + dx * s, cy + dy * s, cx + dx * (s + dash), cy + dy * (s + dash), th, col.WithAlpha(0.7f));

        // the diamond
        DockCamRenderer.Line(c, mx - d, my, mx, my - d, th, col);
        DockCamRenderer.Line(c, mx, my - d, mx + d, my, th, col);
        DockCamRenderer.Line(c, mx + d, my, mx, my + d, th, col);
        DockCamRenderer.Line(c, mx, my + d, mx - d, my, th, col);
        c.Rect(mx - th, my - th, 2 * th, 2 * th, col);

        // on the rim: an arrow pointing on round
        if (rim)
        {
            float ax = mx + dx * (d + 6 * u), ay = my + dy * (d + 6 * u), w = 5 * u;
            DockCamRenderer.Line(c, ax, ay, ax - dx * w - dy * w, ay - dy * w + dx * w, th, col);
            DockCamRenderer.Line(c, ax, ay, ax - dx * w + dy * w, ay - dy * w - dx * w, th, col);
        }

        // the turn in words, on the far side of the diamond
        string text = DockGuide.Turn(r);
        float px = Math.Max(11, 15 * u);
        bool right = dx >= 0;
        float tx = mx + (right ? d + 5 * u : -d - 5 * u), ty = my - px / 2;
        // a dark backing so it reads over a busy camera picture
        float tw = c.TextWidth(text, px, StyleKit.Mono), pad = 3 * u;
        // no room beside the diamond (a small PiP or LCD): moved in from the edge, and above or below the diamond instead
        float left = right ? tx : tx - tw, inside = Math.Max(2 * pad, Math.Min(left, width - tw - 2 * pad));
        if (rim || inside != left) ty += (dy >= 0 ? 1 : -1) * (d + px * 0.6f);
        tx += inside - left;
        c.Rect((right ? tx : tx - tw) - pad, ty - pad * 0.5f, tw + 2 * pad, px + pad, t.Background.WithAlpha(0.75f));
        c.Text(text, tx, ty, px, col, right ? TextAlign.Left : TextAlign.Right, StyleKit.Mono);
    }

    /// <summary>For a drawing with a view box (s.View*; the whole w x h when it has none): the cue round its centre.</summary>
    public static void DrawInView(ICanvas c, DockTheme t, DockReading r, DockScreen s, float w, float h)
    {
        float vx = s.ViewX, vy = s.ViewY, vw = s.ViewW, vh = s.ViewH;
        if (vw <= 0 || vh <= 0) { vx = 0; vy = 0; vw = w; vh = h; }
        // the reach follows the view box; the size follows the whole drawing, like the readouts' text (a PiP's view box is
        // small, and sizing from it left the cue too small to read)
        Draw(c, t, r, vx + vw / 2, vy + vh / 2, Math.Min(vw, vh) * 0.32f, Math.Max(0.6f, Math.Min(1.6f, Math.Min(w, h) / 450f)), w);
    }
}
