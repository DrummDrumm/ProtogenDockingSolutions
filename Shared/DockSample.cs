using System;

namespace ProtogenDocking;

/// <summary>
/// A made-up approach to a dock, for pictures without a game: the settings window's Look tab previews and the tests'
/// preview images. Your connector sits at the origin looking down +Z (right +X, up +Y).
/// </summary>
public static class DockSample
{
    public static readonly DockFrame Me = new DockFrame { Pos = new V3(0, 0, 0), Fwd = new V3(0, 0, 1), Up = new V3(0, 1, 0), Right = new V3(1, 0, 0) };

    /// <summary>The samples the Look tab offers, in order.</summary>
    public static readonly string[] Names = { "Turning to face", "Lining up", "Final metres" };

    /// <summary>One of the samples (0 to Names.Length - 1), with the names filled in.</summary>
    public static DockReading Reading(int sample)
    {
        DockReading r;
        switch (sample)
        {
            case 0: r = Read(new V3(-3.2, 2.1, 55), -18, 6, new V3(0, 0, 1.5)); break;
            case 1: r = Read(new V3(1.6, -0.8, 18), 4, -1.5, new V3(0.1, 0, 1.2)); break;
            default: r = Read(new V3(0.15, 0.05, 2.2), 0, 0, new V3(0, 0, 0.6)); break;
        }
        r.Mine = "Connector Nose [Dock]"; r.Target = "Docking Port 3"; r.TargetGrid = "Tycho Yard";
        return r;
    }

    /// <summary>A dock at tp whose face wants you turned yaw degrees right and pitch degrees up (yaw first, then pitch).</summary>
    public static DockReading Read(V3 tp, double yaw, double pitch, V3 relVel)
    {
        double y = yaw * Math.PI / 180, p = pitch * Math.PI / 180;
        var goal = new V3(Math.Cos(p) * Math.Sin(y), Math.Sin(p), Math.Cos(p) * Math.Cos(y));
        return DockGuide.Read(Me, tp, goal * -1, relVel);
    }

    /// <summary>The dock's outline, face, tunnel and your square on the screen's lens (as DockScreens does in the game).</summary>
    public static void Scene(DockScreen s, DockReading rd, DockFrame me)
    {
        var l = new DockLens(me, s.ViewW, s.ViewH) { OffsetX = s.ViewX, OffsetY = s.ViewY };
        var tp = new V3(me.Pos.X + rd.OffRight, me.Pos.Y + rd.OffUp, rd.Ahead);
        var lo = new V3(tp.X - 15, tp.Y - 10, tp.Z); var hi = new V3(tp.X + 15, tp.Y + 10, tp.Z + 40);
        var c8 = new V3[8];
        for (int i = 0; i < 8; i++) c8[i] = new V3((i & 1) == 0 ? lo.X : hi.X, (i & 2) == 0 ? lo.Y : hi.Y, (i & 4) == 0 ? lo.Z : hi.Z);
        for (int i = 0; i < 8; i++)
            for (int bit = 1; bit < 8; bit <<= 1)
                if ((i & bit) == 0 && l.Segment(c8[i], c8[i | bit], out var e)) s.Edges.Add((e.X1, e.Y1, e.X2, e.Y2, 0));
        double f = 1;
        foreach (var (a, b) in new[] { (new V3(-f, -f, 0), new V3(f, -f, 0)), (new V3(f, -f, 0), new V3(f, f, 0)), (new V3(f, f, 0), new V3(-f, f, 0)), (new V3(-f, f, 0), new V3(-f, -f, 0)) })
            if (l.Segment(tp + a, tp + b, out var e)) s.Edges.Add((e.X1, e.Y1, e.X2, e.Y2, 1));
        V3[] prev = null;
        foreach (double d in DockGuide.CorridorMarks)
        {
            double gh = DockGuide.GateHalf(2.5, d);
            var o = new V3(tp.X, tp.Y, tp.Z - d);
            var q = new[] { o + new V3(gh, gh, 0), o + new V3(gh, -gh, 0), o + new V3(-gh, -gh, 0), o + new V3(-gh, gh, 0) };
            for (int i = 0; i < 4; i++)
            {
                if (l.Segment(q[i], q[(i + 1) % 4], out var e)) s.Tunnel.Add((e.X1, e.Y1, e.X2, e.Y2, d, false));
                if (prev != null && l.Segment(prev[i], q[i], out var e2)) s.Tunnel.Add((e2.X1, e2.Y1, e2.X2, e2.Y2, d, true));
            }
            prev = q;
        }
        double ra = 0.8 * Math.PI / 180, h2 = 0.3;
        var mo = new V3(me.Pos.X, me.Pos.Y, me.Pos.Z + 2);
        var mu = new V3(Math.Cos(ra), Math.Sin(ra), 0); var mv = new V3(-Math.Sin(ra), Math.Cos(ra), 0);
        var mq = new[] { mo + (mu + mv) * h2, mo + (mu - mv) * h2, mo - (mu + mv) * h2, mo - (mu - mv) * h2 };
        for (int i = 0; i < 4; i++) if (l.Segment(mq[i], mq[(i + 1) % 4], out var m3)) s.Edges.Add((m3.X1, m3.Y1, m3.X2, m3.Y2, 3));
        s.Roll = 0.8;
        s.Target = l.Point(tp);
        if (s.Target == null) s.OffScreen = l.Direction(tp);
        foreach (double d in DockGuide.CorridorMarks)
        {
            if (d > rd.Range * 1.5 + 10) break;
            var p = l.Point(new V3(tp.X, tp.Y, tp.Z - d));
            if (p.HasValue) s.Corridor.Add((p.Value.X, p.Value.Y, d));
        }
    }

    /// <summary>The whole picture: layout, scene and the style's drawing, w x h pixels (a synthetic view, no camera feed).</summary>
    public static void Draw(ICanvas c, string style, DockTheme theme, DockReading r, bool full, float w, float h, double time)
    {
        var s = new DockScreen { Time = time, Synthetic = true, Full = full, Style = style, Title = "DOCKING ASSIST" };
        DockStyles.Layout(style, s, w, h);
        Scene(s, r, Me);
        DockStyles.Draw(style, c, DockStyles.Palette(style, theme), r, s, w, h);
    }
}
