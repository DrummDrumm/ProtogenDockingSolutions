using System;
using System.Diagnostics;
using HarmonyLib;
using VRage.Render11.Resources;
using VRageRender;

namespace ProtogenDocking;

/// <summary>
/// Where the Target View plugin's window is on screen, so the PiP can step aside for it. Target View doesn't report
/// itself in the shared HUD areas, so this watches its draw: each frame it draws its window, the viewport it used is
/// kept here (backbuffer pixels). Nothing changes if Target View isn't installed.
/// </summary>
internal static class DockTargetView
{
    private static bool tried;
    private static double nextTry, firstTry = -1;
    private static volatile int x, y, w, h;
    private static long seen;

    /// <summary>From the plugin's Update: hooks Target View once it's loaded (looks once a second for ten minutes).</summary>
    public static void Apply(Harmony harmony)
    {
        if (tried || harmony == null) return;
        double now = DockClock.Now;
        if (firstTry < 0) firstTry = now;
        if (now < nextTry) return;
        nextTry = now + 1;
        if (now - firstTry > 600) { tried = true; Plugin.Log.Write("Target View not found: the PiP steps aside only for windows other plugins report"); return; }
        try
        {
            Type mgr = null;
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                try { if (a.IsDynamic) continue; mgr = a.GetType("TargetView.TargetViewManager", false); } catch { }
                if (mgr != null) break;
            }
            if (mgr == null) return;
            tried = true;
            var draw = AccessTools.Method(mgr, "Draw");
            var p = draw?.GetParameters();
            if (p == null || p.Length != 3 || p[2].Name != "targetViewViewport")
            {
                Plugin.Log.Write("Target View found, but its draw has changed: the PiP won't step aside for its window");
                return;
            }
            // last, so a plugin that takes the picture elsewhere (a Virtual Displays screen) has already cleared it
            harmony.Patch(draw, postfix: new HarmonyMethod(typeof(DockTargetView), nameof(Drawn)) { priority = Priority.Last });
            Plugin.Log.Write("hooked Target View's draw: the PiP steps aside for its window");
        }
        catch (Exception e) { tried = true; Plugin.Log.Write("hooking Target View failed: " + e.Message); }
    }

    private static void Drawn(bool __result, ref IBorrowedRtvTexture targetViewTexture, ref MyViewport targetViewViewport)
    {
        try
        {
            if (!__result || targetViewTexture == null) return;
            x = (int)targetViewViewport.OffsetX; y = (int)targetViewViewport.OffsetY;
            w = (int)targetViewViewport.Width; h = (int)targetViewViewport.Height;
            seen = Stopwatch.GetTimestamp();
        }
        catch { }
    }

    /// <summary>Target View's window if it was drawn in the last quarter second: pixels on the backbuffer.</summary>
    public static bool Window(out int wx, out int wy, out int ww, out int wh)
    {
        wx = x; wy = y; ww = w; wh = h;
        long t = seen;
        return t != 0 && Stopwatch.GetTimestamp() - t < Stopwatch.Frequency / 4 && ww > 0 && wh > 0;
    }
}
