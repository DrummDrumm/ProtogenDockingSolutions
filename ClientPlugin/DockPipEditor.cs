using System;
using System.Collections.Generic;
using System.Text;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using VRage.Game.GUI.TextPanel;
using VRage.Game;
using VRage.Input;
using VRage.Utils;
using VRageMath;

namespace ProtogenDocking;

/// <summary>
/// Moves and resizes the PiP window with the mouse: drag it anywhere (it anchors to the nearest corner), mouse wheel =
/// size, Shift + wheel = shape, right click = next corner, R = back to the default. The window shows live while you
/// edit; Save keeps it, Esc or Cancel puts it back. The other Protogen Systems plugins' HUD panels show as blue outlines.
/// The Docking Control panel is its own box here too, with made-up lines: drag it to move it, its bottom-right square to size it.
/// </summary>
public sealed class DockPipEditor : MyGuiScreenBase
{
    private readonly DockSettings edit;
    private bool dragging, resizing, ctrlDragging, ctrlResizing;
    private List<ControlLine> ctrlSample;
    private Vector2 grab;
    private readonly SpriteListCanvas canvas = new SpriteListCanvas();
    private readonly List<MySprite> sprites = new List<MySprite>();
    private const float Handle = 18;

    public DockPipEditor() : base(new Vector2(0.5f, 0.5f), null, null, false, null, 0f, 0f)
    {
        EnabledBackgroundFade = false;
        CloseButtonEnabled = false;
        DrawMouseCursor = true;
        m_canShareInput = false;
        edit = DockConfig.Current.Copy();
        DockPip.Preview = edit;
        Closed += (s, unloading) => DockPip.Preview = null;
        float y = 0.44f;
        Button(-0.33f, y, "Save", Save);
        Button(-0.17f, y, "Cancel", () => CloseScreen());
        Button(-0.01f, y, "Reset", () => { edit.ResetPipLayout(); ControlLayout.Reset(edit); });
        Button(0.15f, y, "Next corner", NextCorner);
    }

    public override string GetFriendlyName() => "DockingSolutionsPipEditor";

    private void Save()
    {
        DockConfig.Change(s => { s.CopyPipLayout(edit); ControlLayout.Copy(s, edit); });
        DockCam.Say("PiP saved: " + DockPipLayout.CornerName(edit.PipCorner) + ", " + edit.PipSize.ToString("0.#") + "% tall, " + DockPipLayout.AspectText(edit.PipAspect) + ".");
        CloseScreen();
    }

    private void NextCorner()
    {
        edit.PipCorner = DockPipLayout.NextCorner(edit.PipCorner);
    }

    public override void HandleInput(bool receivedFocusInThisUpdate)
    {
        var input = MyInput.Static;
        if (input == null) return;
        if (input.IsNewKeyPressed(MyKeys.Escape)) { CloseScreen(); return; }
        if (input.IsNewKeyPressed(MyKeys.Enter)) { Save(); return; }
        var full = MyGuiManager.GetFullscreenRectangle();
        var mouse = MyGuiManager.GetScreenCoordinateFromNormalizedCoordinate(MyGuiManager.MouseCursorPosition);
        var (x, y, w, h) = DockPipLayout.Rect(edit, full.Width, full.Height);
        var rect = new RectangleF(full.Left + x, full.Top + y, w, h);
        var (cx, cy, cw, ch) = ControlLayout.Placed(edit, full.Width, full.Height, full.Height / 1080f);
        var ctrl = new RectangleF(full.Left + cx, full.Top + cy, cw, ch);

        if (ctrlDragging || ctrlResizing)
        {
            if (!input.IsLeftMousePressed()) { ctrlDragging = ctrlResizing = false; return; }
            if (ctrlDragging)
            {
                var at = mouse - grab;
                ControlLayout.Place(edit, at.X - full.Left, at.Y - full.Top, cw, ch, full.Width, full.Height);
            }
            else ControlLayout.Place(edit, cx, cy, mouse.X - ctrl.X, mouse.Y - ctrl.Y, full.Width, full.Height);
            return;
        }
        if (dragging || resizing)
        {
            if (!input.IsLeftMousePressed()) { dragging = resizing = false; return; }
            if (dragging)
            {
                var at = mouse - grab;
                DockPipLayout.Place(edit, at.X - full.Left, at.Y - full.Top, w, h, full.Width, full.Height);
            }
            else
            {
                // the handle on the corner away from the anchor: height follows the mouse, the shape stays
                string c = DockPipLayout.NormCorner(edit.PipCorner) ?? "tr";
                float newH = c[0] == 't' ? mouse.Y - rect.Y : rect.Bottom - mouse.Y;
                edit.PipSize = DockPipLayout.Clamp(newH / full.Height * 100, DockPipLayout.MinSize, DockPipLayout.MaxSize);
            }
            return;
        }

        bool inTray = MyGuiManager.MouseCursorPosition.Y > 0.9f;
        base.HandleInput(receivedFocusInThisUpdate);
        if (inTray) return;
        if (input.IsNewKeyPressed(MyKeys.R)) { edit.ResetPipLayout(); ControlLayout.Reset(edit); return; }
        if (input.IsNewRightMousePressed()) { NextCorner(); return; }
        int wheel = input.DeltaMouseScrollWheelValue();
        if (wheel != 0)
        {
            if (input.IsAnyShiftKeyPressed()) edit.PipAspect = DockPipLayout.Clamp((float)Math.Round(edit.PipAspect + Math.Sign(wheel) * 0.05f, 2), DockPipLayout.MinAspect, DockPipLayout.MaxAspect);
            else edit.PipSize = DockPipLayout.Clamp(edit.PipSize + Math.Sign(wheel) * 2, DockPipLayout.MinSize, DockPipLayout.MaxSize);
            return;
        }
        if (input.IsNewLeftMousePressed())
        {
            // the Control panel is drawn over the PiP, so it's picked first
            if (CtrlHandle(ctrl).Contains(mouse)) ctrlResizing = true;
            else if (ctrl.Contains(mouse)) { ctrlDragging = true; grab = mouse - ctrl.Position; }
            else if (HandleRect(rect).Contains(mouse)) resizing = true;
            else if (rect.Contains(mouse)) { dragging = true; grab = mouse - rect.Position; }
        }
    }

    private static RectangleF CtrlHandle(RectangleF r) => new RectangleF(r.Right - Handle, r.Bottom - Handle, Handle, Handle);

    /// <summary>The resize handle: the window's corner facing the screen's middle.</summary>
    private RectangleF HandleRect(RectangleF r)
    {
        string c = DockPipLayout.NormCorner(edit.PipCorner) ?? "tr";
        float hx = c[1] == 'l' ? r.Right - Handle : r.X;
        float hy = c[0] == 't' ? r.Bottom - Handle : r.Y;
        return new RectangleF(hx, hy, Handle, Handle);
    }

    public override bool Draw()
    {
        try
        {
            var full = MyGuiManager.GetFullscreenRectangle();
            var (x, y, w, h) = DockPipLayout.Rect(edit, full.Width, full.Height);
            var theme = DockConfig.Theme;
            sprites.Clear();
            var c = canvas.Begin(sprites, Vector2.Zero, null, theme);
            // the other plugins' HUD panels, so the PiP can go where it covers none of them
            DockHudAreas.DrawOthers(c, 0, 0, full.Width, full.Height, 15);
            // outline and resize handle over the live window
            var r = new RectangleF(x, y, w, h);
            var hr = HandleRect(r);
            var warn = theme.Warn;
            c.Rect(x - 3, y - 3, w + 6, 2, warn); c.Rect(x - 3, y + h + 1, w + 6, 2, warn);
            c.Rect(x - 3, y - 3, 2, h + 6, warn); c.Rect(x + w + 1, y - 3, 2, h + 6, warn);
            c.Rect(hr.X, hr.Y, hr.Width, hr.Height, warn);
            // the Docking Control panel: its box with made-up lines in its real look, a dashed outline and its resize square
            var (cx, cy, cw, ch) = ControlLayout.Placed(edit, full.Width, full.Height, full.Height / 1080f);
            var panel = new List<MySprite>();
            ControlPanel.Draw(canvas.Begin(panel, Vector2.Zero, null, theme), ctrlSample ?? (ctrlSample = ControlPanel.Sample(0)), theme, 0, 1000, cw, full.Height / 1080f, ch, DockConfig.Current.AtcBackground / 100);
            c = canvas.Begin(sprites, Vector2.Zero, null, theme); // back to the frame's list
            DockHudAreas.Dashed(c, cx - 3, cy - 3, cw + 6, ch + 6, 2, 8, warn);
            var ctrlHr = CtrlHandle(new RectangleF(cx, cy, cw, ch));
            c.Rect(ctrlHr.X, ctrlHr.Y, ctrlHr.Width, ctrlHr.Height, warn);
            c.Text("DOCKING CONTROL" + (DockConfig.Current.Atc ? "" : " (OFF)"), cx, cy + ch + 6, 15, warn, TextAlign.Left, true);
            string info = DockPipLayout.CornerName(edit.PipCorner).ToUpperInvariant() + "   " + edit.PipSize.ToString("0.#") + "% TALL   " + DockPipLayout.AspectText(edit.PipAspect);
            // the hint: on a solid panel in the middle of the half of the screen the PiP isn't in, clear of the ship HUD at
            // the top and the toolbar at the bottom
            const string help = "DOCK PIP: drag to move, drag the corner square or wheel to size, Shift + wheel = shape, right click = corner, R = reset";
            const string help2 = "DOCKING CONTROL (dashed box): drag to move, drag its corner square to size";
            string keys = info + "   -   Enter saves, Esc cancels";
            float px = 19, bw = Math.Max(c.TextWidth(help, px, false), c.TextWidth(keys, px, true)) + 40, bh = px * 3 + 44;
            float by = (y + h / 2 < full.Height / 2f ? full.Height * 0.70f : full.Height * 0.30f) - bh / 2;
            float bx = full.Width / 2f - bw / 2;
            c.Rect(bx, by, bw, bh, new HudColor(0, 0, 0, 235));
            c.Rect(bx, by, bw, 2, warn);
            c.Text(help, full.Width / 2f, by + 12, px, theme.Text, TextAlign.Center, false);
            c.Text(help2, full.Width / 2f, by + 20 + px, px, theme.Text, TextAlign.Center, false);
            c.Text(keys, full.Width / 2f, by + 30 + 2 * px, px, theme.Main, TextAlign.Center, true);
            HudSprites.Draw(sprites, new Vector2(full.Left, full.Top));
            HudSprites.Draw(panel, new Vector2(full.Left + cx, full.Top + cy));
        }
        catch (Exception e) { Plugin.Log.Throttled("PiP editor draw failed: " + e.Message); }
        return base.Draw();
    }

    private void Button(float x, float y, string text, Action click)
    {
        var b = new MyGuiControlButton(new Vector2(x, y), MyGuiControlButtonStyleEnum.Default, new Vector2(0.15f, 0.04f), null,
            MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER, null, new StringBuilder(text), 0.7f,
            onButtonClick: _ => { try { click(); } catch (Exception e) { Plugin.Log.Write("PiP editor: " + e); } });
        Controls.Add(b);
    }
}
