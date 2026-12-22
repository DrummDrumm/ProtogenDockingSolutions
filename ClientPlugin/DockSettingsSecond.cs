using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using VRage.Input;
using VRage.Game;
using VRage.Utils;
using VRageMath;

namespace ProtogenDocking;

/// <summary>
/// The 2nd Screen tab: Docking's own second-screen window (on or off, its monitor, its share, filling its place), and the
/// shared Protogen second screen (<see cref="SecondScreenHub"/>) as a preview of the monitor with every plugin's window as a
/// box (this one in amber, the others in blue). Drag a box to move it, an edge or corner to size it, the wheel to make it
/// bigger or smaller, right-click for its automatic place again: the same as the other plugins' 2nd Screen tabs and the
/// editor on the second screen itself. Under it, each plugin's window shown or hidden and its second screen on or off, so
/// the whole screen can be run from here.
/// </summary>
internal sealed partial class DockSettingsScreen
{
    private float secondTop;
    private readonly SecondScreenHub.Editor layoutEditor = new SecondScreenHub.Editor();
    /// <summary>The area below the row of buttons in the preview, in screen pixels (0 wide: nothing to drag).</summary>
    private RectangleF layoutArea;
    private string layoutHover;
    private static string secondNote;
    /// <summary>The monitor picked for the preview (null: the one Docking's window is on), and those its buttons are for.</summary>
    private static string previewDevice;
    private string previewScreens = "";
    private bool previewScreensChanged;

    private void SecondTab(float top)
    {
        secondTop = top;
        ScreenButtons(top);
        var s = DockConfig.Global;
        Column(-0.44f, -0.27f, 0.2f, top);
        if (!DockSecondScreen.Available)
        {
            Section("SECOND SCREEN");
            Note("The second screen needs Windows (" + DockSecondScreen.Unavailable + ").");
            return;
        }
        Section("DOCKING ASSIST WINDOW");
        Check("On a second screen", "The Docking Assist in a window on another monitor, shared with the other Protogen plugins' windows (/dock screen).",
            s.SecondScreen, v => { DockSecondScreen.Set(v); RecreateControls(false); });
        Check("Hide until needed", "Hidden until a connector you could dock with is in range (Look for docks within, on the Settings tab), then up by itself, and hidden again a few seconds after. " +
            "Its button at the top of the second screen still shows or hides it.", s.SecondScreenAuto, v => DockSecondScreen.SetAuto(v));
        var monitors = SecondScreenHub.Choices();
        string saved = s.SecondScreenMonitor ?? "";
        // the saved one is kept while it's unplugged or has the game on it (it counts as Auto until then)
        if (!monitors.Exists(m => m.Key == saved)) monitors.Add(new KeyValuePair<string, string>(saved, "Not available now"));
        Combo("Monitor", "The monitor it stands on. The one the game is on is never used, so it isn't listed. Auto: with the other plugins' windows.",
            monitors.Select(m => m.Value).ToList(), monitors.FindIndex(m => m.Key == saved), i => { previewDevice = null; DockSecondScreen.SetMonitor(monitors[i].Key); });
        Slider("Share", ToSharePos(s.SecondScreenShare), 0, 1, v => DockSecondScreen.SetShare(ShareAt(v)), v => ShareAt(v) + " %");
        Check("Fill its place", "Without a border, filling its place (off: a normal window you move; double-click the window to switch). " +
            "On a shared screen every window fills its place.", s.SecondScreenFill, v => DockSecondScreen.SetFillSetting(v));
        if (s.SecondScreen && !DockSecondScreen.HasMonitor)
        {
            Note(DockSecondScreen.NeedsMonitor + ": it stays on here and opens by itself");
            Note("once one is connected.");
        }
        else
        {
            Note("Hidden with its button or close button: the bar brings it back,");
            Note("and the next world opens it again.");
        }

        var hub = DockSecondScreen.Hub;
        Section("SHARED SECOND SCREEN");
        Button("Edit on 2nd screen", "Puts the layout editor over the second screen: drag each window to move it, an edge or corner to size it. " +
            "Done (top right) ends it. The Edit layout button in the second screen's row of buttons does the same.", () =>
            {
                if (!DockSecondScreen.HasMonitor) secondNote = DockSecondScreen.NeedsMonitor + ".";
                else if (hub == null || !hub.StartEdit()) secondNote = SecondScreenHub.EditingAny ? "The layout is already being edited on the second screen." : "No second screen is on to edit.";
                else secondNote = "Editing the layout on the second screen: Done (top right) ends it.";
                RecreateControls(false);
            });
        Button("Reset layout", "Every window back to its automatic place: the 3D Star Map takes the rest of the monitor, the others share a column beside it.", () =>
        {
            SecondScreenHub.ResetLayout();
            DockSecondScreen.Relayout();
            secondNote = "Every window is back in its automatic place.";
            RecreateControls(false);
        });

        Section("PLUGINS ON IT");
        var all = hub?.All() ?? new List<SecondScreenHub.Member>();
        if (all.Count == 0) Note("No Protogen plugin with a second screen is loaded.");
        foreach (var m in all)
        {
            var mm = m;
            bool on = mm.Read("On", mm.Wanted);
            string state = !on ? "off" : !mm.Wanted ? "on" : mm.Shown ? "shown" : "hidden";
            PluginRow(Short(mm.Name, 15) + ": " + state, mm.Name + "'s second-screen window.",
                mm.Wanted ? (mm.Shown ? "Hide" : "Show") : null, "Shows or hides its window for now (not saved: the next world opens it again).",
                () => { try { mm.SetShown(!mm.Shown); } catch { } },
                on ? "Turn off" : "Turn on", "Switches " + mm.Name + "'s second screen on or off (saved in its own settings).",
                () => { if (!mm.Write("On", !on)) secondNote = "Switch " + mm.Name + " in its own settings (update it for this)."; });
        }
        if (!string.IsNullOrEmpty(secondNote)) Note(secondNote);
    }

    private static float ToSharePos(int pct) => (Math.Max(10, Math.Min(70, pct)) - 10) / 60f;
    private static int ShareAt(float pos) => (int)Math.Round(10 + Math.Max(0, Math.Min(1, pos)) * 60);

    private static string Short(string s, int n) => s == null || s.Length <= n ? s : s.Substring(0, Math.Max(1, n - 1)) + "\u2026";

    /// <summary>A label and up to two half-width buttons (a null text leaves its place empty).</summary>
    private void PluginRow(string text, string tip, string a, string aTip, Action aClick, string b, string bTip, Action bClick)
    {
        Label(text, tip);
        float bw = controlW / 2, bx = controlX;
        foreach (var (t, tt, click) in new[] { (a, aTip, aClick), (b, bTip, bClick) })
        {
            if (t != null)
            {
                var c = click;
                Controls.Add(new MyGuiControlButton(new Vector2(bx + bw / 2, y), text: new StringBuilder(t), toolTip: tt,
                    originAlign: MyGuiDrawAlignEnum.HORISONTAL_CENTER_AND_VERTICAL_CENTER, onButtonClick: _ => Guard(() => { c(); RecreateControls(false); }))
                    { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(bw - 0.006f, 0.036f) });
            }
            bx += bw;
        }
        y += RowH;
    }

    /// <summary>"Screen 2", "Screen 3" above the preview, when windows stand on several monitors.</summary>
    private void ScreenButtons(float top)
    {
        var all = DockSecondScreen.Hub?.Previews() ?? new List<SecondScreenHub.ScreenPreview>();
        previewScreens = Screens(all);
        previewScreensChanged = false;
        if (all.Count < 2) return;
        var now = Shown(all);
        float w = Math.Min(0.1f, 0.47f / all.Count), x = -0.03f;
        foreach (var p in all)
        {
            string device = p.Mon.Device;
            Controls.Add(new MyGuiControlButton(new Vector2(x, top), text: new StringBuilder(p.Title), toolTip: "Shows this monitor's windows below.",
                originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER, onButtonClick: _ => Guard(() => { previewDevice = device; RecreateControls(false); }))
                { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(w - 0.005f, 0.036f), CanHaveFocus = false, Checked = p == now });
            if (p == now)
                Controls.Add(new MyGuiControlPanel(new Vector2(x, top + 0.018f), new Vector2(w - 0.005f, 0.005f), new Vector4(1f, 0.69f, 0f, 1f),
                    MyGuiConstants.BLANK_TEXTURE, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP));
            x += w;
        }
        secondTop = top + 0.032f;
    }

    private static string Screens(List<SecondScreenHub.ScreenPreview> all) => string.Join("|", all.Select(p => p.Mon.Device));

    /// <summary>The monitor the preview shows: the one picked, else the one Docking's window is on, else the leader's.</summary>
    private static SecondScreenHub.ScreenPreview Shown(List<SecondScreenHub.ScreenPreview> all) =>
        all.Find(p => p.Mon.Device == previewDevice) ?? all.Find(p => p.Members.Exists(m => m.Name == DockSecondScreen.HubName)) ?? all.FirstOrDefault();

    /// <summary>The monitor in the preview, right of the controls: the row of buttons, the windows as boxes (amber: this one), their handles.</summary>
    private void DrawSecond()
    {
        float bottom = m_size.Value.Y / 2 - 0.035f;
        var tl = MyGuiManager.GetScreenCoordinateFromNormalizedCoordinate(m_position + new Vector2(-0.03f, secondTop));
        var br = MyGuiManager.GetScreenCoordinateFromNormalizedCoordinate(m_position + new Vector2(0.44f, bottom - ButtonH - 0.07f));
        float bw = br.X - tl.X, bh = br.Y - tl.Y;
        if (bw < 100 || bh < 80) { layoutArea = default; return; }
        float u = Math.Max(0.6f, MyGuiManager.GetFullscreenRectangle().Height / 1080f);
        float lh = Math.Max(14, 20 * u);
        previewSprites.Clear();
        var c = previewCanvas.Begin(previewSprites, Vector2.Zero);
        c.Text("The second screen  -  drag a window to move it, an edge to size it; wheel: size; right-click: automatic", tl.X, tl.Y, lh * 0.8f,
            new HudColor(255, 190, 90), TextAlign.Left, false);
        float py = tl.Y + lh * 1.3f, ph = bh - lh * 1.3f;
        c.Rect(tl.X, py, bw, ph, new HudColor(0, 0, 0, 150));
        var hub = DockSecondScreen.Hub;
        var screens = hub?.Previews() ?? new List<SecondScreenHub.ScreenPreview>();
        if (Screens(screens) != previewScreens) previewScreensChanged = true; // new buttons, from SecondInput
        var screen = Shown(screens);
        if (screen == null)
        {
            layoutArea = default;
            layoutEditor.Set(new List<SecondScreenHub.Editor.Item>());
            c.Text(DockSecondScreen.HasMonitor ? "No second screen is on (the windows open in a world)." : DockSecondScreen.NeedsMonitor + ".", tl.X + bw / 2, py + ph / 2 - 8 * u, 16 * u, new HudColor(200, 200, 200, 200), TextAlign.Center, false);
            HudSprites.Draw(previewSprites, Vector2.Zero);
            return;
        }
        float aspect = screen.Aspect;
        var bar = screen.Bar; var area = screen.Area; var boxes = screen.Boxes;
        float dw = Math.Min(bw - 8, (ph - 8) * aspect), dh = dw / aspect;
        float ox = (float)Math.Round(tl.X + (bw - dw) / 2), oy = (float)Math.Round(py + (ph - dh) / 2);
        c.Rect(ox, oy, dw, dh, new HudColor(10, 12, 16, 230));
        DockHudAreas.Outline(c, ox, oy, dw, dh, 1, new HudColor(255, 255, 255, 60));
        if (bar != null)
        {
            c.Rect(ox + bar.X * dw, oy + bar.Y * dh, bar.W * dw, bar.H * dh, new HudColor(30, 40, 50, 230));
            c.Text("plugin buttons  \u00b7  Edit layout", ox + bar.X * dw + 4 * u, oy + bar.Y * dh + 1 * u, Math.Max(8 * u, Math.Min(12 * u, bar.H * dh * 0.8f)),
                new HudColor(150, 180, 200, 200), TextAlign.Left, false);
        }
        layoutArea = new RectangleF(ox + area.X * dw, oy + area.Y * dh, area.W * dw, area.H * dh);
        layoutEditor.Set(SecondScreenHub.EditorItems(area, boxes));
        var a = layoutArea;
        foreach (var it in layoutEditor.Items)
        {
            float x = (float)Math.Round(a.X + it.Box.X * a.Width), yy = (float)Math.Round(a.Y + it.Box.Y * a.Height);
            float w = (float)Math.Round(it.Box.W * a.Width), h = (float)Math.Round(it.Box.H * a.Height);
            bool mine = it.Name == DockSecondScreen.HubName, hot = it.Name == layoutHover || (layoutEditor.Busy && it.Name == layoutEditor.Picked);
            c.Rect(x, yy, w, h, mine ? new HudColor(40, 28, 8, 210) : new HudColor(30, 80, 140, 90));
            var oc = hot ? new HudColor(255, 210, 140, 255) : mine ? new HudColor(255, 176, 0, 220) : new HudColor(110, 180, 255, 220);
            DockHudAreas.Outline(c, x, yy, w, h, hot ? 2 : 1, oc);
            float px = Math.Max(9 * u, Math.Min(16 * u, h * 0.12f));
            int chars = Math.Max(4, (int)(w / (px * 0.5f)));
            c.Text(Short(it.Name, chars), x + w / 2, yy + h / 2 - px, px, mine ? new HudColor(255, 220, 170) : new HudColor(190, 220, 255), TextAlign.Center, false);
            c.Text(it.Custom ? (int)Math.Round(it.Box.W * 100) + "% x " + (int)Math.Round(it.Box.H * 100) + "%" : "automatic", x + w / 2, yy + h / 2 + px * 0.2f, px * 0.75f,
                new HudColor(170, 190, 210, 200), TextAlign.Center, false);
            float hs = Math.Max(4, 6 * u);
            c.Rect(x + w - hs, yy + h - hs, hs, hs, oc);
        }
        HudSprites.Draw(previewSprites, Vector2.Zero);
    }

    /// <summary>
    /// The mouse on the second screen's preview: drag a window's box to move it, an edge or corner to size it, the wheel to
    /// scale it, right-click for its automatic place. True while the mouse is busy there.
    /// </summary>
    private bool SecondInput()
    {
        var input = MyInput.Static;
        if (tab == 3 && previewScreensChanged && !layoutEditor.Busy) { RecreateControls(false); return false; }
        if (tab != 3 || input == null || layoutArea.Width <= 0 || layoutArea.Height <= 0) { layoutHover = null; return false; }
        var m = MouseAt();
        float fx = (m.X - layoutArea.X) / layoutArea.Width, fy = (m.Y - layoutArea.Y) / layoutArea.Height;
        float hx = 6f / layoutArea.Width, hy = 6f / layoutArea.Height;
        if (layoutEditor.Busy)
        {
            if (input.IsLeftMousePressed()) { layoutEditor.Move(fx, fy); return true; }
            layoutEditor.Up();
            DockSecondScreen.Relayout();
            return true;
        }
        layoutHover = layoutEditor.EdgesAt(fx, fy, hx, hy, out var item) != 0 ? item?.Name : null;
        if (layoutHover == null) return false;
        if (input.IsNewLeftMousePressed()) { layoutEditor.Down(fx, fy, hx, hy); return true; }
        if (input.IsNewRightMousePressed())
        {
            SecondScreenHub.ClearPart(layoutHover);
            DockSecondScreen.Relayout();
            secondNote = layoutHover + " is back in its automatic place.";
            RecreateControls(false);
            return true;
        }
        int wheel = input.DeltaMouseScrollWheelValue();
        if (wheel != 0)
        {
            layoutEditor.Picked = layoutHover;
            if (layoutEditor.Scale(wheel > 0 ? 1.1f : 1 / 1.1f)) DockSecondScreen.Relayout();
            return true;
        }
        return false;
    }
}
