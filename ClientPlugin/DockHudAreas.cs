using System;
using System.Collections.Generic;
using ProtogenDocking.Hud;
using Sandbox.Graphics;
using VRage;
using VRageMath;

namespace ProtogenDocking;

/// <summary>
/// Docking's side of the shared HUD areas (HudAreasApi, "PROTOHUD"): tells the other Protogen Systems plugins where the
/// PiP window and the Docking Control panel sit, and draws their panels as labelled outlines where you place the PiP
/// (the PiP editor) and in the settings window's screen sketch, so you can keep them apart.
/// </summary>
internal static class DockHudAreas
{
    public const string Owner = "Docking Solutions";
    private static HudAreasApi api;
    private static readonly List<MyTuple<string, Vector4, bool>> mine = new List<MyTuple<string, Vector4, bool>>();

    /// <summary>The other plugins' areas, read at most every quarter second (their callbacks aren't free).</summary>
    private static List<MyTuple<string, string, Vector4, bool, string, bool>> others = new List<MyTuple<string, string, Vector4, bool, string, bool>>();
    private static int othersAt;

    /// <summary>Once, in the plugin's Init: the table lives in the AppDomain, so it works in the main menu too.</summary>
    public static void Load()
    {
        try
        {
            if (api != null) return;
            api = new HudAreasApi(Owner, None, "Docking settings (Ctrl+Alt+D): Look tab, or PiP > Move / resize with the mouse", Mine, Move);
            HudAreasVanilla.Load();
            api.Load();
        }
        catch (Exception e) { api = null; Plugin.Log.Write("HUD areas failed to start: " + e.Message); }
    }

    public static void Unload()
    {
        if (savePending) { savePending = false; try { DockConfig.Flush(); } catch { } }
        try { api?.Unload(); } catch { }
        api = null;
        others.Clear();
    }

    /// <summary>Docking's areas now: the PiP window (shown or set up). The full-screen dock camera isn't reported: it covers everything anyway.</summary>
    private static readonly List<MyTuple<string, Vector4, bool>> none = new List<MyTuple<string, Vector4, bool>>();
    /// <summary>Docking has nothing on the HUD all the time: the PiP is temporary.</summary>
    private static List<MyTuple<string, Vector4, bool>> None() => none;

    /// <summary>Docking's temporary areas: the PiP window, at its set place, or where it is while it's up (it may have
    /// stepped aside for another window); visible only while it's up.</summary>
    private static List<MyTuple<string, Vector4, bool>> Mine()
    {
        mine.Clear();
        try
        {
            var full = MyGuiManager.GetFullscreenRectangle();
            if (full.Width <= 0 || full.Height <= 0) return mine;
            bool fullScreen = DockCam.Showing || DockPip.FullAssist;
            var (x, y, w, h) = DockPipLayout.Rect(DockConfig.Current, full.Width, full.Height);
            bool pipUp = !fullScreen && DockPip.Shown.Width > 0;
            // while it's up, where it really is (it may have stepped aside), so the others avoid that place
            if (pipUp) { var r = DockPip.Shown; x = r.X - full.X; y = r.Y - full.Y; w = r.Width; h = r.Height; }
            mine.Add(MyTuple.Create("PiP window", new Vector4(x / full.Width, y / full.Height, w / full.Width, h / full.Height), pipUp));
            // the Docking Control panel: its own box, set up while Control is on, up while it's showing lines
            var s = DockConfig.Current;
            if (s.Atc)
            {
                var (cx, cy, cw, ch) = ControlLayout.Placed(s, full.Width, full.Height, full.Height / 1080f);
                mine.Add(MyTuple.Create(ControlName, new Vector4(cx / full.Width, cy / full.Height, cw / full.Width, ch / full.Height), DockControlRun.Shown));
            }
        }
        catch { }
        return mine;
    }

    public const string PipName = "PiP window", ControlName = "Docking Control";

    /// <summary>
    /// Another plugin (Virtual Displays' HUD tab) moved or resized the PiP or the Control panel: rect is x, y, width, height as fractions of the
    /// display. Kept to the PiP's limits and saved a second after the last move.
    /// </summary>
    private static void Move(string name, Vector4 r)
    {
        try
        {
            if ((name != PipName && name != ControlName) || !(r.Z > 0 && r.W > 0)) return;
            var full = MyGuiManager.GetFullscreenRectangle();
            if (full.Width <= 0 || full.Height <= 0) return;
            if (name == ControlName)
                DockConfig.Change(s => ControlLayout.Place(s, r.X * full.Width, r.Y * full.Height, r.Z * full.Width, r.W * full.Height, full.Width, full.Height), save: false);
            else
                DockConfig.Change(s => SetPip(s, r.X * full.Width, r.Y * full.Height, r.Z * full.Width, r.W * full.Height, full.Width, full.Height), save: false);
            saveAt = Environment.TickCount + 1000;
            savePending = true;
        }
        catch (Exception e) { Plugin.Log.Throttled("PiP move from another plugin failed: " + e.Message); }
    }

    /// <summary>The PiP at x, y, w x h pixels on a sw x sh screen: size and shape kept to their limits, anchored to the nearest corner.</summary>
    public static void SetPip(DockSettings s, float x, float y, float w, float h, float sw, float sh)
    {
        s.PipSize = DockPipLayout.Clamp((float)Math.Round(h / sh * 100, 1), DockPipLayout.MinSize, DockPipLayout.MaxSize);
        s.PipAspect = DockPipLayout.Clamp((float)Math.Round(w / h, 2), DockPipLayout.MinAspect, DockPipLayout.MaxAspect);
        var (_, _, pw, ph) = DockPipLayout.Rect(s, sw, sh);
        DockPipLayout.Place(s, x, y, pw, ph, sw, sh);
    }

    private static int saveAt;
    private static bool savePending;

    /// <summary>Every frame: writes a move from another plugin once the dragging has stopped for a second.</summary>
    public static void Tick()
    {
        if (savePending && unchecked(Environment.TickCount - saveAt) >= 0)
        {
            savePending = false;
            try { DockConfig.Flush(); } catch { }
        }
    }

    public static List<MyTuple<string, string, Vector4, bool, string, bool>> Others()
    {
        if (api == null) { others.Clear(); return others; }
        int now = Environment.TickCount;
        if (unchecked(now - othersAt) >= 250 || othersAt == 0)
        {
            othersAt = now;
            try { others = api.Others(); } catch { others = new List<MyTuple<string, string, Vector4, bool, string, bool>>(); }
        }
        return others;
    }

    public static bool Linked => api != null;

    private static readonly HudColor Blue = new HudColor(110, 175, 255);
    private static readonly HudColor Grey = new HudColor(165, 165, 165);

    /// <summary>
    /// The other plugins' panels as outlines on a picture of the screen at (x, y), w x h pixels: bright with "Owner: name"
    /// while they're drawn, faint while they're set up but hidden.
    /// </summary>
    public static void DrawOthers(ICanvas c, float x, float y, float w, float h, float textPx, List<RectangleF> taken = null)
    {
        // labels already placed (and any the caller keeps clear): a label that would land on one tries its box's bottom
        // left instead, and is left out if that's taken too (the outline still shows)
        var placed = labels;
        placed.Clear();
        if (taken != null) placed.AddRange(taken);
        // the labels go on after every outline, so no box's edge runs through one
        texts.Clear();
        foreach (var a in Others())
        {
            var r = a.Item3;
            if (!(r.Z > 0 && r.W > 0) || r.Z * r.W > 0.9f) continue; // full-screen views cover everything anyway
            float rx = x + r.X * w, ry = y + r.Y * h, rw = r.Z * w, rh = r.W * h;
            bool game = a.Item1 == HudAreasVanilla.Owner, temp = a.Item6;
            var hue = game ? Grey : Blue;
            // shown / hidden alphas (of 255): outline, text, fill. Hidden ones stay readable from the main menu.
            bool on = a.Item4;
            float lineA = game ? (on ? 190 : 130) : (on ? 220 : 150), textA = game ? (on ? 230 : 175) : (on ? 240 : 185),
                fillA = game ? (on ? 40 : 20) : (on ? 45 : 22);
            var col = hue.WithAlpha(lineA / 255f);
            float th = on ? 2 : 1;
            if (temp) Dashed(c, rx, ry, rw, rh, th, 6, col);
            else
            {
                c.Rect(rx, ry, rw, rh, hue.WithAlpha(fillA / 255f));
                Outline(c, rx, ry, rw, rh, th, col);
            }
            string label = (game ? "Game" : a.Item1) + ": " + a.Item2 + (on ? "" : " (hidden)");
            float lw = Math.Min(rw - 4, c.TextWidth(label, textPx, false) + 8), lh = textPx + 4;
            if (lw < 20 || rh < lh + 4) continue;
            var at = new RectangleF(rx + 2, ry + 2, lw, lh);
            if (Clashes(placed, at))
            {
                at = new RectangleF(rx + 2, ry + rh - lh - 2, lw, lh);
                if (Clashes(placed, at)) continue;
            }
            placed.Add(at);
            texts.Add((at, Fit(c, label, textPx, lw - 8), hue.WithAlpha(textA / 255f)));
        }
        foreach (var (at, text, col) in texts)
        {
            c.Rect(at.X, at.Y, at.Width, at.Height, new HudColor(0, 0, 0, 215));
            c.Text(text, at.X + 4, at.Y + 2, textPx, col, TextAlign.Left, false);
        }
    }

    private static readonly List<RectangleF> labels = new List<RectangleF>();
    private static readonly List<(RectangleF At, string Text, HudColor Color)> texts = new List<(RectangleF, string, HudColor)>();

    private static bool Clashes(List<RectangleF> placed, RectangleF r)
    {
        foreach (var p in placed)
            if (r.X < p.X + p.Width && p.X < r.X + r.Width && r.Y < p.Y + p.Height && p.Y < r.Y + r.Height) return true;
        return false;
    }

    public static void Outline(ICanvas c, float x, float y, float w, float h, float th, HudColor col)
    {
        c.Rect(x, y, w, th, col); c.Rect(x, y + h - th, w, th, col);
        c.Rect(x, y, th, h, col); c.Rect(x + w - th, y, th, h, col);
    }

    /// <summary>A dashed outline (dash and gap both <paramref name="dash"/> px): temporary panels.</summary>
    public static void Dashed(ICanvas c, float x, float y, float w, float h, float th, float dash, HudColor col)
    {
        for (float i = 0; i < w; i += dash * 2)
        {
            float d = Math.Min(dash, w - i);
            c.Rect(x + i, y, d, th, col); c.Rect(x + i, y + h - th, d, th, col);
        }
        for (float i = 0; i < h; i += dash * 2)
        {
            float d = Math.Min(dash, h - i);
            c.Rect(x, y + i, th, d, col); c.Rect(x + w - th, y + i, th, d, col);
        }
    }

    private static string Fit(ICanvas c, string text, float px, float width)
    {
        if (c.TextWidth(text, px, false) <= width) return text;
        while (text.Length > 3 && c.TextWidth(text + "...", px, false) > width) text = text.Substring(0, text.Length - 1);
        return text + "...";
    }
}

/// <summary>
/// The PiP steps aside: while another plugin's window that's up (Target View, a map's destination view...) sits where the
/// PiP is set, the PiP goes to the nearest free spot (a mirrored corner, or just beside another window), preferring
/// one off the game's own HUD too. A choice is kept at least two seconds, so two windows that both step aside settle
/// instead of swapping corners every frame. With nothing in the way it stays where the player put it.
/// </summary>
internal static class DockPipAside
{
    private static bool aside;
    private static float ax, ay;
    private static double heldUntil, checkedAt = -1;
    private static readonly List<RectangleF> plugins = new List<RectangleF>(), game = new List<RectangleF>(), spots = new List<RectangleF>();

    /// <summary>Where the PiP goes now: (x, y) for a w x h window set at (x, y) on a sw x sh screen.</summary>
    public static (float X, float Y) Place(float x, float y, float w, float h, float sw, float sh)
    {
        try
        {
            double now = DockClock.Now;
            if (now >= heldUntil && (now - checkedAt >= 0.25 || now < checkedAt))
            {
                checkedAt = now;
                Gather(sw, sh);
                var set = new RectangleF(x, y, w, h);
                bool was = aside;
                if (!Hits(set, plugins)) aside = false;
                else if (!(aside && Fits(new RectangleF(ax, ay, w, h), sw, sh) && !Hits(new RectangleF(ax, ay, w, h), plugins)))
                {
                    // where it's set is taken and its present spot is gone too: the nearest free spot
                    var best = Free(set, sw, sh);
                    aside = best.HasValue;
                    if (aside) { ax = best.Value.X; ay = best.Value.Y; }
                }
                if (aside != was) heldUntil = now + 2;
            }
            return aside ? (ax, ay) : (x, y);
        }
        catch (Exception e)
        {
            Plugin.Log.Throttled("PiP step-aside failed: " + e.Message);
            return (x, y);
        }
    }

    /// <summary>The free spot nearest where the PiP is set: the mirrored corners, and just beside (right, left, below,
    /// above) each other plugin's window, kept on the screen. Off the game's HUD too if it can be, else only off the
    /// other plugins' windows; null if there's none.</summary>
    private static RectangleF? Free(RectangleF set, float sw, float sh)
    {
        const float gap = 6;
        float x = set.X, y = set.Y, w = set.Width, h = set.Height;
        spots.Clear();
        spots.Add(new RectangleF(sw - x - w, y, w, h));
        spots.Add(new RectangleF(x, sh - y - h, w, h));
        spots.Add(new RectangleF(sw - x - w, sh - y - h, w, h));
        foreach (var o in plugins)
        {
            spots.Add(Clamp(new RectangleF(o.X + o.Width + gap, y, w, h), sw, sh));
            spots.Add(Clamp(new RectangleF(o.X - w - gap, y, w, h), sw, sh));
            spots.Add(Clamp(new RectangleF(x, o.Y + o.Height + gap, w, h), sw, sh));
            spots.Add(Clamp(new RectangleF(x, o.Y - h - gap, w, h), sw, sh));
        }
        for (int pass = 0; pass < 2; pass++)
        {
            RectangleF? best = null;
            float bestD = float.MaxValue;
            foreach (var r in spots)
            {
                if (!Fits(r, sw, sh) || Hits(r, plugins) || (pass == 0 && Hits(r, game))) continue;
                float dx = r.X - x, dy = r.Y - y, d = dx * dx + dy * dy;
                if (d < bestD) { bestD = d; best = r; }
            }
            if (best.HasValue) return best;
        }
        return null;
    }

    private static RectangleF Clamp(RectangleF r, float sw, float sh) =>
        new RectangleF(Math.Max(0, Math.Min(sw - r.Width, r.X)), Math.Max(0, Math.Min(sh - r.Height, r.Y)), r.Width, r.Height);

    private static bool Fits(RectangleF r, float sw, float sh) =>
        r.Width <= sw && r.Height <= sh && r.X >= -0.5f && r.Y >= -0.5f && r.X + r.Width <= sw + 0.5f && r.Y + r.Height <= sh + 0.5f;

    private static void Gather(float sw, float sh)
    {
        plugins.Clear(); game.Clear();
        foreach (var a in DockHudAreas.Others())
        {
            var r = a.Item3;
            if (a.Item1 == DockHudAreas.Owner || !a.Item4 || r.Z <= 0 || r.W <= 0 || r.Z * r.W > 0.9f) continue;
            var px = new RectangleF(r.X * sw, r.Y * sh, r.Z * sw, r.W * sh);
            if (a.Item1 != HudAreasVanilla.Owner) plugins.Add(px);
            else if (a.Item2 != "Chat") game.Add(px); // (the chat's box is mostly empty)
        }
        // Target View's window, seen directly (it doesn't report itself, and Camera Overlays may not be there to)
        if (DockTargetView.Window(out int tx, out int ty, out int tw, out int th))
        {
            var bb = VRageRender.MyRender11.BackBufferResolution;
            float kx = bb.X > 0 ? sw / bb.X : 1, ky = bb.Y > 0 ? sh / bb.Y : 1;
            if (tw * kx * th * ky < 0.9f * sw * sh) plugins.Add(new RectangleF(tx * kx, ty * ky, tw * kx, th * ky));
        }
    }

    private static bool Hits(RectangleF r, List<RectangleF> list)
    {
        foreach (var o in list)
            if (r.X < o.X + o.Width && o.X < r.X + r.Width && r.Y < o.Y + o.Height && o.Y < r.Y + r.Height) return true;
        return false;
    }
}
