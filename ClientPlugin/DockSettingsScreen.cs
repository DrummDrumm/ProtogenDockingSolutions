using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Sandbox;
using Sandbox.Game.World;
using Sandbox.Graphics;
using Sandbox.Graphics.GUI;
using Sandbox.ModAPI;
using VRage.Game;
using VRage.Input;
using VRage.Utils;
using VRageMath;

namespace ProtogenDocking;

/// <summary>
/// The settings window: Pulsar's Config button for the plugin, or Ctrl+Alt+D in game. Changes apply at once and are
/// written to DockingSolutions.ini when it closes. The dock camera's spot per connector stays on /dock offset, and
/// the theme's single colours and fonts stay in the file.
/// </summary>
internal sealed partial class DockSettingsScreen : MyGuiScreenBase
{
    private const float RowH = 0.044f, Top = 0.03f;
    /// <summary>The window's background never goes more see-through than this, whatever the game's UI opacity is.</summary>
    private const float MinBackground = 0.95f;
    /// <summary>The dark shade behind the text, over the window's own background.</summary>
    private static readonly Vector4 Shade = new Vector4(0.02f, 0.03f, 0.04f, 0.82f);
    private const float ButtonW = 0.15f, ButtonH = 0.042f;
    private static DockSettingsScreen open;
    private float y, labelX, controlX, controlW;
    /// <summary>The tab showing: 0 Settings, 1 Look, 2 Help (kept while the game runs, so it opens where you left it).</summary>
    private static int tab;
    /// <summary>The Look tab's preview: which made-up approach it shows (DockSample.Names).</summary>
    private static int sample;

    public static bool IsOpen => open != null;

    public static void Open()
    {
        if (open != null) return;
        try
        {
            open = new DockSettingsScreen();
            open.Closed += (s, unloading) => { open = null; DockConfig.Flush(); };
            MyGuiSandbox.AddScreen(open);
        }
        catch (Exception e) { open = null; Plugin.Log.Write("can't open the settings window: " + e.Message); }
    }

    /// <summary>Ctrl+Alt+D: every frame from Plugin.Update. (Ctrl+Alt+/ is the SDX2 System Map's.)</summary>
    public static void CheckHotkey()
    {
        var input = MyInput.Static;
        if (input == null || open != null || !input.IsNewKeyPressed(MyKeys.D)) return;
        if (!input.IsAnyCtrlKeyPressed() || !input.IsAnyAltKeyPressed()) return;
        if (MyAPIGateway.Gui?.ChatEntryVisible ?? false) return;
        Open();
    }

    private DockSettingsScreen() : base(new Vector2(0.5f, 0.5f), MyGuiConstants.SCREEN_BACKGROUND_COLOR, new Vector2(0.94f, 0.94f), false, null,
        Math.Max(MySandboxGame.Config.UIBkOpacity, MinBackground), Math.Max(MySandboxGame.Config.UIOpacity, MinBackground))
    {
        EnabledBackgroundFade = true;
        CloseButtonEnabled = true;
        RecreateControls(true);
    }

    public override string GetFriendlyName() => "ProtogenDockingSettings";

    private static void Set(Action<DockSettings> change) => DockConfig.Change(change, save: false);

    public override void RecreateControls(bool constructor)
    {
        base.RecreateControls(constructor);
        capturing = null;
        // a dark shade behind everything, so the text reads over a busy scene
        Controls.Add(new MyGuiControlPanel(Vector2.Zero, m_size.Value - new Vector2(0.012f, 0.012f), Shade, MyGuiConstants.BLANK_TEXTURE));
        var s = DockConfig.Current;
        var caption = AddCaption("Protogen Systems Docking Solutions settings");
        // centred in the space right of the tabs (which end at -0.13), so the tabs don't cover it
        caption.Position = new Vector2((-0.015f + 0.46f) / 2, caption.Position.Y);
        float top = caption.Position.Y + caption.Size.Y / 2 + Top;
        Tab("Settings", -0.44f, caption.Position.Y, 0, "The settings.");
        Tab("Look", -0.335f, caption.Position.Y, 1, "The Docking Assist's styles and colours, with a preview.");
        Tab("Help", -0.23f, caption.Position.Y, 2, "Brief instructions and explanations.");
        Tab("2nd Screen", -0.125f, caption.Position.Y, 3, "The Docking Assist on a second monitor, and the shared second screen with the other Protogen plugins, with a preview.");
        if (tab == 3) { SecondTab(top); Bottom(); return; }
        if (tab == 2) { Help(top); return; }
        if (tab == 1) { Look(top, s); Bottom(); return; }

        // ---- left column
        Column(-0.44f, -0.18f, 0.2f, top);
        // (the full-screen dock camera's row is at the top of the right column, with the PiP: the left one is full)
        var modes = new[] { "cam", "assist" };
        Section("FLYING WHILE DOCKING");
        // Steer from the camera: off, by hand for one view or both (switches off when docking ends), or Auto
        int steer = s.SteerAuto ? (s.SteerAutoPip ? 4 : 5) : s.SteerFull && s.SteerPip ? 3 : s.SteerPip ? 2 : s.SteerFull ? 1 : 0;
        Combo("Steer from the camera", "While docking, W flies the way the dock camera looks and the mouse turns the ship about its axes.\n" +
            "Full screen / PiP / Both: switched on here, with the key or the toolbar, and off by itself when docking ends (connected, view off, or out of range).\n" +
            "Auto: on by itself as soon as a dock is in range with the dock camera or PiP up, off when docking ends. Your controls change without you pressing anything.\n" +
            "Auto, full screen only: the same, but only in the full-screen dock camera; the PiP never steers (/dock steer auto | autofull | manual).",
            new[] { "Off", "Full screen (this dock)", "PiP (this dock)", "Both (this dock)", "Auto while docking", "Auto, full screen only" }, steer, i =>
            {
                Set(x => { x.SteerAuto = i >= 4; if (i >= 4) x.SteerAutoPip = i == 4; x.SteerFull = i == 1 || i == 3; x.SteerPip = i == 2 || i == 3; });
                if ((i >= 4) != (steer >= 4)) RecreateControls(false); // the warning line comes and goes
            });
        if (s.SteerAuto)
        {
            Controls.Add(new MyGuiControlLabel(new Vector2(labelX + 0.01f, y - 0.012f),
                text: "! Warning: your controls change by themselves as soon as a dock is in range.", textScale: 0.65f,
                originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER) { ColorMask = new Vector4(1f, 0.55f, 0.3f, 1) });
            y += RowH * 0.45f;
        }
        KeyRow("Steer on / off key", () => DockConfig.Current.SteerKey, k => Set(x => x.SteerKey = k), "A key that switches steering from the camera for the view that's up (full screen, else the PiP; neither: both); with Auto, off and back on for this dock. " +
            "Click, then press the key with any Ctrl / Alt / Shift. Backspace or Delete = no key, Esc = keep it. The key still does its normal job in the game too, so pick a free one.");
        // all the way left = off; otherwise the speed limit
        // square-root scales, so the small values used for docking are easy to set and the large ones are still there
        Slider("Dampener speed limit", s.Damp ? ToPos(s.DampSpeed, DockSettings.DampSpeedMax) : 0, 0, 1,
            v => { float m = SpeedAt(v); Set(x => { x.Damp = m >= DockSettings.DampSpeedMin; if (x.Damp) x.DampSpeed = m; }); },
            v => { float m = SpeedAt(v); return m < DockSettings.DampSpeedMin ? "Off" : m.ToString("0.#", CultureInfo.InvariantCulture) + " m/s"; });
        Slider("Dampener acceleration", ToPos(s.DampAccel, DockSettings.DampAccelMax), 0, 1, v => Set(x => x.DampAccel = AccelAt(v)),
            v => AccelAt(v).ToString(AccelAt(v) < 10 ? "0.0" : "0", CultureInfo.InvariantCulture) + " m/s\u00b2");
        Check("Dampener auto (slower near the dock)", "The dampener's limits come down as the dock gets closer, to the safe speed the Docking Assist advises " +
            "(10 m/s at 100 m, about 2 m/s at 20 m, 0.5 m/s in the last metres), so you stay clear of its red SLOW DOWN. Never faster than the two limits above (/dock damp auto).",
            s.DampAuto, v => Set(x => { x.DampAuto = v; if (v) x.Damp = true; }));
        // after undocking: off for a while, or until out of range (the last notch), so it only works on the way in
        Slider("Dampener pause after undocking", s.DampUndock < 0 ? DockSettings.DampUndockMax + 5 : s.DampUndock, 0, DockSettings.DampUndockMax + 5,
            v => Set(x => x.DampUndock = v > DockSettings.DampUndockMax + 2.5f ? -1 : (float)Math.Round(v)),
            v => v > DockSettings.DampUndockMax + 2.5f ? "Until out of range" : Math.Round(v) < 0.5 ? "No pause" : Math.Round(v).ToString("0", CultureInfo.InvariantCulture) + " s");

        Section("QUALITY");
        var presets = DockQuality.Presets.Select(p => p.Name).ToList();
        int q = presets.IndexOf(s.Quality);
        var presetNames = DockQuality.Presets.Select(p => Cap(p.Name)).ToList();
        if (q < 0) { presetNames.Add("Custom"); q = presetNames.Count - 1; }
        Combo("Preset", string.Join("\n", DockQuality.Presets.Select(p => Cap(p.Name) + ": " + p.Note)), presetNames, q, i =>
        {
            if (i < DockQuality.Presets.Length) Set(DockQuality.Presets[i].ApplyTo);
        });
        Check("Live camera on LCDs", "Docking Assist LCDs show the live dock camera under the assist (off = the drawn view only, no rendering cost).",
            s.LcdFeed, v => Set(x => x.LcdFeed = v));

        Section("DOCKING CONTROL");
        Combo("Radio calls", "Air-traffic-control style calls for your own docking: you ask for docking, Control approves it and names your connector, " +
            "then reduce speed, go around, cleared to dock, docked and departure cleared. Flavour only: no real traffic, nothing is sent (/dock atc).\n" +
            "Panel + chat: the lines also go into your chat, shown to you only.",
            new[] { "Off", "Panel", "Panel + chat" }, !s.Atc ? 0 : s.AtcChat ? 2 : 1, i => { Set(x => { x.Atc = i > 0; x.AtcChat = i == 2; }); if (i == 0) DockControlRun.Control.Reset(); });
        // all the way left = Control waits for your call; otherwise it asks by itself within that range
        Slider("Ask by itself within", s.AtcAuto ? s.AtcRange : DockSettings.AtcRangeMin - 100, DockSettings.AtcRangeMin - 100, DockSettings.AtcRangeMax,
            v => { float m = AtcRangeAt(v); Set(x => { x.AtcAuto = m >= DockSettings.AtcRangeMin; if (x.AtcAuto) x.AtcRange = m; }); },
            v => AtcRangeAt(v) < DockSettings.AtcRangeMin ? "Off (call it)" : AtcRangeAt(v).ToString("0", CultureInfo.InvariantCulture) + " m");
        Combo("Voice", "Who answers: Auto = Belter creole at a Belt station (Ceres, Tycho, Eros, Pallas, Vesta, the OPA...), standard radio elsewhere; " +
            "or always Standard, or always Belter (/dock atc voice).",
            new[] { "Auto", "Standard", "Belter" }, Math.Max(0, Array.IndexOf(ControlPhrases.Voices, s.AtcVoice)), i => Set(x => x.AtcVoice = ControlPhrases.Voices[i]));
        // how solid the panel's background is: all the way left = none (only its text and edge mark), right = solid
        Slider("Panel background", s.AtcBackground, 0, 100, v => { float p = (float)Math.Round(v / 5) * 5; Set(x => x.AtcBackground = p); },
            v => { float p = (float)Math.Round(v / 5) * 5; return p <= 0 ? "None" : p >= 100 ? "Solid" : p.ToString("0", CultureInfo.InvariantCulture) + "%"; });
        KeyRow("Call Control key", () => DockConfig.Current.AtcKey, k => Set(x => x.AtcKey = k), "A key that calls Control: asks for docking, or departure while docked. " +
            "The toolbar's Docking Control: request docking does the same. Click, then press the key with any Ctrl / Alt / Shift. Backspace or Delete = no key, Esc = keep it.");

        // ---- right column
        Column(0.03f, 0.25f, 0.17f, top);
        Section("DOCK CAMERA AND PIP");
        Combo("Full screen shows", "The full-screen dock camera: the camera view with its guidance, or the Docking Assist with the live picture (/dock mode). " +
            "Styles and colours: the Look tab.",
            new[] { "Camera view", "Docking Assist" }, Math.Max(0, Array.IndexOf(modes, s.CamMode)), i => Set(x => x.CamMode = modes[i]));
        Check("Show the PiP", "A small dock camera window while you fly (/dock pip).", s.PipOn, v => DockPip.Set(v));
        Combo("PiP shows", "The dock camera with its guidance, or the Docking Assist with the live picture in its view box.",
            new[] { "Dock camera", "Docking Assist" }, Math.Max(0, Array.IndexOf(modes, s.PipMode)), i => Set(x => x.PipMode = modes[i]));
        Check("Guidance on top", "The crosshair, brackets and readouts over the PiP picture.", s.PipOverlay, v => Set(x => x.PipOverlay = v));
        Check("Up by itself in 3rd person", "The PiP comes up while the full-screen dock camera is paused in third person.", s.PipAuto, v => Set(x => x.PipAuto = v));
        // all the way left = off; otherwise the range it pops up at
        Slider("Up by itself near a dock", s.PipNear ? Math.Min(DockSettings.NearMax, s.PipNearRange) : 0, 0, DockSettings.NearMax,
            v => { float m = (float)Math.Round(v / 5) * 5; Set(x => { x.PipNear = m >= DockSettings.NearMin; if (m >= DockSettings.NearMin) x.PipNearRange = m; }); },
            v => { float m = (float)Math.Round(v / 5) * 5; return m < DockSettings.NearMin ? "Off" : m.ToString("0", CultureInfo.InvariantCulture) + " m"; });
        // after docking: the dock camera and PiP off after this many seconds, or never (the last notch); LCD feeds stay
        Slider("Views off after docking", s.DockedOff < 0 ? DockSettings.DockedOffMax + 1 : s.DockedOff, 0, DockSettings.DockedOffMax + 1,
            v => Set(x => x.DockedOff = v > DockSettings.DockedOffMax + 0.5f ? -1 : (float)Math.Round(v)),
            v => v > DockSettings.DockedOffMax + 0.5f ? "Never (keep up)" : Math.Round(v) < 0.5 ? "Straight away" : Math.Round(v).ToString("0", CultureInfo.InvariantCulture) + " s");
        var corners = DockPipLayout.Corners;
        Combo("Corner", null, corners.Select(c => Cap(DockPipLayout.CornerName(c))).ToList(), Math.Max(0, Array.IndexOf(corners, s.PipCorner)),
            i => Set(x => x.PipCorner = corners[i]));
        Slider("Size", s.PipSize, DockPipLayout.MinSize, DockPipLayout.MaxSize, v => Set(x => x.PipSize = (float)Math.Round(v)),
            v => Math.Round(v).ToString("0", CultureInfo.InvariantCulture) + "%");
        var aspects = new List<(string, float)> { ("16:9", 16f / 9), ("4:3", 4f / 3), ("1:1", 1f), ("3:2", 1.5f), ("21:9", 21f / 9), ("16:10", 1.6f) };
        int a = aspects.FindIndex(t => Math.Abs(t.Item2 - s.PipAspect) < 0.01f);
        if (a < 0) { aspects.Add((DockPipLayout.AspectText(s.PipAspect), s.PipAspect)); a = aspects.Count - 1; }
        Combo("Shape", "Width : height.", aspects.Select(t => t.Item1).ToList(), a, i => Set(x => x.PipAspect = aspects[i].Item2));
        if (MySession.Static != null)
            Button("Move / resize with the mouse", "Opens the PiP editor over the game (/dock pip mouse).", () => { CloseScreen(); DockPip.Set(true); DockPip.Edit(); });

        Section("CONNECTORS");
        Text("Dock tag", "A connector with this in its name is picked first as yours.", s.DockTag, v => Set(x => x.DockTag = v));
        Text("Ignore tag", "A connector with this in its name is never used.", s.IgnoreTag, v => Set(x => x.IgnoreTag = v));
        Slider("Look for docks within", (float)s.TargetRange, 20, 5000, v => Set(x => x.TargetRange = RoundRange(v)),
            v => RoundRange(v).ToString("0", CultureInfo.InvariantCulture) + " m");

        Bottom();
    }

    /// <summary>The Look tab: the styles and colours on the left, a preview of each place's look on the right (drawn in Draw).</summary>
    private void Look(float top, DockSettings s)
    {
        lookTop = top;
        Column(-0.44f, -0.27f, 0.2f, top);
        Section("STYLE");
        var titles = DockStyles.Names.Select(DockStyles.Title).ToList();
        Combo("Assist style", "The Docking Assist's look everywhere (/dock style).", titles,
            Math.Max(0, Array.IndexOf(DockStyles.Names, DockStyles.Norm(s.AssistStyle) ?? DockStyles.Default)), i => Set(x => x.AssistStyle = DockStyles.Names[i]));
        PlaceStyle("Full screen", "A look for the full-screen dock camera only.", s.FullStyle, v => Set(x => x.FullStyle = v));
        PlaceStyle("PiP", "A look for the picture-in-picture window only.", s.PipStyle, v => Set(x => x.PipStyle = v));
        PlaceStyle("LCDs", "A look for Docking Assist LCDs only (an LCD's Custom Data line DockStyle=<style> beats it).", s.LcdStyle, v => Set(x => x.LcdStyle = v));

        Section("COLOURS");
        var themeKeys = new[] { "auto", "file", "amber", "cyan", "green", "white" };
        var themeNames = new[] { "Auto (from a plugin)", "From the file", "Amber", "Cyan", "Green", "White" };
        Combo("Colours", "auto follows a theme another plugin hands over; a preset replaces the file's colours (/dock theme).",
            themeNames, ThemeIndex(s, themeKeys), i => SetTheme(themeKeys[i]));
        Note("Colours change the Classic style and the dock camera view;");
        Note("the other styles keep their own.");

        Section("PREVIEW");
        Combo("Sample", "The made-up approach the preview shows.", DockSample.Names, Math.Max(0, Math.Min(DockSample.Names.Length - 1, sample)), i => sample = i);
        Note("Turning to face shows the turn cue: the diamond by the");
        Note("crosshair points the way to turn.");

        Section("ON THE HUD");
        Note("The big preview is your whole screen: the PiP and");
        Note("the Docking Control panel show where and how big");
        Note("they'll be when they're up. Drag one to move it,");
        Note("drag its corner square to size it.");
        Note("Blue: other plugins' panels. Grey: the game's HUD.");
        Note("Dashed: only up for a while. Faint: hidden now.");
    }

    /// <summary>Where the Look tab's previews start (the top of its columns).</summary>
    private float lookTop;
    /// <summary>The Look tab's HUD preview on screen (pixels), for dragging the PiP in it; zero width until drawn.</summary>
    private RectangleF hudBox;
    private bool pipDragging, pipResizing, ctrlDragging, ctrlResizing;
    private Vector2 pipGrab;
    /// <summary>The Docking Control panel's made-up lines for the preview (times just before 0).</summary>
    private static List<ControlLine> ctrlSample;
    private readonly List<VRage.Game.GUI.TextPanel.MySprite> previewSprites = new List<VRage.Game.GUI.TextPanel.MySprite>();
    private readonly SpriteListCanvas previewCanvas = new SpriteListCanvas();

    public override bool Draw()
    {
        if (!base.Draw()) return false;
        if (tab == 1 && State == MyGuiScreenState.OPENED) Guard(DrawPreviews);
        if (tab == 3 && State == MyGuiScreenState.OPENED) Guard(DrawSecond);
        return true;
    }

    /// <summary>
    /// The Look tab's previews, right of the controls: the full-screen dock camera (big, top), the PiP and an LCD
    /// (below), each in the style it would use now, drawing the chosen made-up approach. Redrawn every frame, so a
    /// change shows at once.
    /// </summary>
    private void DrawPreviews()
    {
        float bottom = m_size.Value.Y / 2 - 0.035f;
        var tl = MyGuiManager.GetScreenCoordinateFromNormalizedCoordinate(m_position + new Vector2(-0.03f, lookTop));
        var br = MyGuiManager.GetScreenCoordinateFromNormalizedCoordinate(m_position + new Vector2(0.44f, bottom - ButtonH - 0.07f));
        float ax = tl.X, ay = tl.Y, aw = br.X - tl.X, ah = br.Y - tl.Y;
        if (aw < 100 || ah < 100) return;
        float lh = Math.Max(14, ah * 0.04f), gap = lh * 0.6f;
        // the whole screen on top, at its own shape, with the PiP in it; the full-screen view and a square LCD below
        var full = MyGuiManager.GetFullscreenRectangle();
        float aspect = full.Width > 0 && full.Height > 0 ? (float)full.Width / full.Height : 16 / 9f;
        float fw = aw, fh = fw / aspect;
        if (fh > ah * 0.6f) { fh = ah * 0.6f; fw = fh * aspect; }
        float rowY = ay + lh + fh + gap, rh = ay + ah - rowY - lh;
        float lcd = Math.Max(40, Math.Min(rh, aw * 0.36f));
        float pw = Math.Min(aw - lcd - gap, rh * 16 / 9), ph = pw * 9 / 16;
        var set = DockConfig.Current;
        var r = DockSample.Reading(Math.Max(0, Math.Min(DockSample.Names.Length - 1, sample)));
        double time = Environment.TickCount / 1000.0;
        Hud(set, r, ax + (aw - fw) / 2, ay, fw, fh, lh, time);
        Preview("full", "Full screen", set, r, ax, rowY, pw, ph, lh, time);
        Preview("lcd", "LCD", set, r, ax + aw - lcd, rowY, lcd, lcd, lh, time);
    }

    private static readonly List<RectangleF> pipLabel = new List<RectangleF>();

    /// <summary>The PiP in the HUD preview at (x, y), w x h pixels, and its resize square (the corner away from its anchor).</summary>
    private static (RectangleF Pip, RectangleF Handle) PipInBox(DockSettings set, RectangleF box)
    {
        var full = MyGuiManager.GetFullscreenRectangle();
        var (rx, ry, rw, rh) = DockPipLayout.Rect(set, full.Width, full.Height);
        float k = box.Width / full.Width;
        var pip = new RectangleF(box.X + rx * k, box.Y + ry * k, rw * k, rh * k);
        float hs = Math.Max(8, Math.Min(pip.Width, pip.Height) * 0.14f);
        string c = DockPipLayout.NormCorner(set.PipCorner) ?? "tr";
        float hx = c[1] == 'l' ? pip.Right - hs : pip.X, hy = c[0] == 't' ? pip.Bottom - hs : pip.Y;
        return (pip, new RectangleF(hx, hy, hs, hs));
    }

    /// <summary>The Docking Control panel's box in the HUD preview, and its resize square (bottom right).</summary>
    private static (RectangleF Box, RectangleF Handle) ControlInBox(DockSettings set, RectangleF box)
    {
        var full = MyGuiManager.GetFullscreenRectangle();
        var (rx, ry, rw, rh) = ControlLayout.Placed(set, full.Width, full.Height, full.Height / 1080f);
        float k = box.Width / full.Width;
        var r = new RectangleF(box.X + rx * k, box.Y + ry * k, rw * k, rh * k);
        float hs = Math.Max(8, Math.Min(r.Width, r.Height) * 0.14f);
        return (r, new RectangleF(r.Right - hs, r.Bottom - hs, hs, hs));
    }

    /// <summary>
    /// The whole screen in miniature: the PiP and the Docking Control panel exactly as they look when they're up (their
    /// style, the sample approach, a made-up radio exchange), at their real place and size, each with a resize square;
    /// the other plugins' HUD panels in blue and the game's HUD in grey.
    /// </summary>
    private void Hud(DockSettings set, DockReading r, float x, float y, float w, float h, float lh, double time)
    {
        var full = MyGuiManager.GetFullscreenRectangle();
        if (full.Width <= 0 || full.Height <= 0 || w < 60 || h < 34) { hudBox = default; return; }
        hudBox = new RectangleF(x, y + lh, w, h);
        string style = DockStyles.For(set, "pip", null);
        var (pip, handle) = PipInBox(set, hudBox);
        var (ctrl, ctrlHandle) = ControlInBox(set, hudBox);
        float px = Math.Max(10, h * 0.04f);
        previewSprites.Clear();
        var c = previewCanvas.Begin(previewSprites, Vector2.Zero);
        c.Text("On the HUD  -  PiP: " + DockStyles.Title(style), 0, 0, lh * 0.8f, new HudColor(255, 190, 90), TextAlign.Left, false);
        c.Rect(0, lh, w, h, new HudColor(12, 16, 22));
        pipLabel.Clear();
        pipLabel.Add(new RectangleF(pip.X - x, pip.Y - y, pip.Width, pip.Height));
        pipLabel.Add(new RectangleF(ctrl.X - x, ctrl.Y - y, ctrl.Width, ctrl.Height));
        DockHudAreas.DrawOthers(c, 0, lh, w, h, px, pipLabel);
        HudSprites.Draw(previewSprites, new Vector2(x, y));
        // the PiP's own picture, as it draws on the HUD
        var sub = new List<VRage.Game.GUI.TextPanel.MySprite>();
        var pc = previewCanvas.Begin(sub, Vector2.Zero);
        pc.Rect(0, 0, pip.Width, pip.Height, HudColor.Black);
        DockSample.Draw(pc, style, DockConfig.Theme, r, false, pip.Width, pip.Height, time);
        HudSprites.Draw(sub, new Vector2(pip.X, pip.Y));
        // the Docking Control panel, as it draws on the HUD (dimmer while Control is off)
        sub.Clear();
        var cc = previewCanvas.Begin(sub, Vector2.Zero);
        var fullRect = MyGuiManager.GetFullscreenRectangle();
        float ck = fullRect.Height / 1080f * (hudBox.Width / fullRect.Width);
        ControlPanel.Draw(cc, ctrlSample ?? (ctrlSample = ControlPanel.Sample(0)), DockConfig.Theme, 0, 1000, ctrl.Width, ck, ctrl.Height, DockConfig.Current.AtcBackground / 100);
        if (!set.Atc) for (int i = 0; i < sub.Count; i++) { var sp = sub[i]; if (sp.Color.HasValue) sp.Color = sp.Color.Value * 0.45f; sub[i] = sp; }
        HudSprites.Draw(sub, new Vector2(ctrl.X, ctrl.Y));
        previewSprites.Clear();
        var f = previewCanvas.Begin(previewSprites, Vector2.Zero);
        var edge = new HudColor(90, 90, 90);
        DockHudAreas.Outline(f, x, y + lh, w, h, 1, edge);
        var amber = new HudColor(255, 176, 0);
        bool hot = pipDragging || pipResizing || pip.Contains(MouseAt());
        DockHudAreas.Outline(f, pip.X, pip.Y, pip.Width, pip.Height, hot ? 2 : 1, amber.WithAlpha(hot ? 1f : 0.6f));
        f.Rect(handle.X, handle.Y, handle.Width, handle.Height, amber.WithAlpha(hot ? 1f : 0.7f));
        // the Control panel's box (dashed: it's only up while there are lines), with its resize square
        bool chot = ctrlDragging || ctrlResizing || (!hot && ctrl.Contains(MouseAt()));
        DockHudAreas.Dashed(f, ctrl.X, ctrl.Y, ctrl.Width, ctrl.Height, chot ? 2 : 1, 5, amber.WithAlpha(chot ? 1f : 0.6f));
        f.Rect(ctrlHandle.X, ctrlHandle.Y, ctrlHandle.Width, ctrlHandle.Height, amber.WithAlpha(chot ? 1f : 0.7f));
        if (!set.Atc && ctrl.Height > px + 8)
            f.Text("Docking Control (off)", ctrl.X + 4, ctrl.Bottom - px - 4, px, amber.WithAlpha(0.8f), TextAlign.Left, false);
        HudSprites.Draw(previewSprites, Vector2.Zero);
    }

    private static Vector2 MouseAt() => MyGuiManager.GetScreenCoordinateFromNormalizedCoordinate(MyGuiManager.MouseCursorPosition);

    /// <summary>Dragging the PiP or the Docking Control panel in the Look tab's HUD preview; true while the mouse is busy with it.</summary>
    private bool HudInput()
    {
        var input = MyInput.Static;
        if (tab != 1 || hudBox.Width <= 0 || input == null) { pipDragging = pipResizing = ctrlDragging = ctrlResizing = false; return false; }
        if (ControlInput(input)) return true;
        var full = MyGuiManager.GetFullscreenRectangle();
        if (full.Width <= 0 || full.Height <= 0) return false;
        float k = hudBox.Width / full.Width;
        var mouse = MouseAt();
        var set = DockConfig.Current;
        var (pip, handle) = PipInBox(set, hudBox);
        if (pipDragging || pipResizing)
        {
            if (!input.IsLeftMousePressed()) { pipDragging = pipResizing = false; return true; }
            if (pipDragging)
            {
                var at = mouse - pipGrab;
                Set(s => DockPipLayout.Place(s, (at.X - hudBox.X) / k, (at.Y - hudBox.Y) / k, pip.Width / k, pip.Height / k, full.Width, full.Height));
            }
            else
            {
                // the square on the corner away from the anchor: height follows the mouse, the shape stays
                string c = DockPipLayout.NormCorner(set.PipCorner) ?? "tr";
                float newH = c[0] == 't' ? mouse.Y - pip.Y : pip.Bottom - mouse.Y;
                Set(s => s.PipSize = DockPipLayout.Clamp((float)Math.Round(newH / hudBox.Height * 100, 1), DockPipLayout.MinSize, DockPipLayout.MaxSize));
            }
            return true;
        }
        if (input.IsNewLeftMousePressed() && pip.Contains(mouse) && !ctrlDragging)
        {
            var grow = new RectangleF(handle.X - 3, handle.Y - 3, handle.Width + 6, handle.Height + 6);
            if (grow.Contains(mouse)) pipResizing = true;
            else { pipDragging = true; pipGrab = mouse - new Vector2(pip.X, pip.Y); }
            return true;
        }
        return false;
    }

    /// <summary>Dragging the Docking Control panel's box: anywhere inside moves it, the bottom-right square sizes it.</summary>
    private bool ControlInput(IMyInput input)
    {
        var full = MyGuiManager.GetFullscreenRectangle();
        if (full.Width <= 0 || full.Height <= 0) return false;
        float k = hudBox.Width / full.Width;
        var mouse = MouseAt();
        var (box, handle) = ControlInBox(DockConfig.Current, hudBox);
        if (ctrlDragging || ctrlResizing)
        {
            if (!input.IsLeftMousePressed()) { ctrlDragging = ctrlResizing = false; return true; }
            if (ctrlDragging)
            {
                var at = mouse - pipGrab;
                Set(s => ControlLayout.Place(s, (at.X - hudBox.X) / k, (at.Y - hudBox.Y) / k, box.Width / k, box.Height / k, full.Width, full.Height));
            }
            else
                Set(s => ControlLayout.Place(s, (box.X - hudBox.X) / k, (box.Y - hudBox.Y) / k, (mouse.X - box.X) / k, (mouse.Y - box.Y) / k, full.Width, full.Height));
            return true;
        }
        if (pipDragging || pipResizing || !input.IsNewLeftMousePressed() || !box.Contains(mouse)) return false;
        var grow = new RectangleF(handle.X - 3, handle.Y - 3, handle.Width + 6, handle.Height + 6);
        if (grow.Contains(mouse)) ctrlResizing = true;
        else { ctrlDragging = true; pipGrab = mouse - new Vector2(box.X, box.Y); }
        return true;
    }

    private void Preview(string place, string name, DockSettings set, DockReading r, float x, float y, float w, float h, float lh, double time)
    {
        if (w < 20 || h < 20) return;
        string style = DockStyles.For(set, place, null);
        previewSprites.Clear();
        var c = previewCanvas.Begin(previewSprites, Vector2.Zero);
        c.Text(name + "  -  " + DockStyles.Title(style), 0, 0, lh * 0.8f, new HudColor(255, 190, 90), TextAlign.Left, false);
        // the made-up view sits on black, framed, under its label
        c.Rect(0, lh, w, h, HudColor.Black);
        var theme = DockConfig.Theme;
        var sub = new List<VRage.Game.GUI.TextPanel.MySprite>();
        DockSample.Draw(previewCanvas.Begin(sub, Vector2.Zero), style, theme, r, place == "full", w, h, time);
        HudSprites.Draw(previewSprites, new Vector2(x, y));
        HudSprites.Draw(sub, new Vector2(x, y + lh));
        previewSprites.Clear();
        var f = previewCanvas.Begin(previewSprites, Vector2.Zero);
        var edge = new HudColor(90, 90, 90);
        f.Rect(0, 0, w, 1, edge); f.Rect(0, h - 1, w, 1, edge); f.Rect(0, 0, 1, h, edge); f.Rect(w - 1, 0, 1, h, edge);
        HudSprites.Draw(previewSprites, new Vector2(x, y + lh));
    }

    /// <summary>A line of small grey text in the column.</summary>
    private void Note(string text)
    {
        Controls.Add(new MyGuiControlLabel(new Vector2(labelX + 0.01f, y - 0.008f), text: text, textScale: 0.62f,
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER) { ColorMask = new Vector4(0.7f, 0.7f, 0.7f, 1) });
        y += RowH * 0.55f;
    }

    /// <summary>The bottom row: which settings (all ships or this ship), Defaults and Close.</summary>
    private void Bottom()
    {
        float bottom = m_size.Value.Y / 2 - 0.035f;
        string shipName = DockConfig.ShipName;
        var scope = new List<string> { "All ships (global)" };
        if (shipName != null) scope.Add("This ship: " + (shipName.Length > 28 ? shipName.Substring(0, 27) + "\u2026" : shipName));
        var who = new MyGuiControlCombobox(new Vector2(-0.44f, bottom), new Vector2(0.3f, ButtonH),
            toolTip: "Which settings this window changes. This ship: its own settings, used whenever you sit in a ship with this name (the dock camera's spots stay shared). " +
                     "All ships: the global settings; a ship put back on global keeps its own for later (/dock ship save | global).",
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_BOTTOM);
        for (int i = 0; i < scope.Count; i++) who.AddItem(i, scope[i], sort: false);
        who.SelectItemByKey(DockConfig.PerShip ? 1 : 0, sendEvent: false);
        who.ItemSelected += () => Guard(() =>
        {
            bool perShip = who.GetSelectedKey() == 1;
            if (perShip == DockConfig.PerShip) return;
            if (perShip) DockConfig.UseShip(); else DockConfig.UseGlobal();
            RecreateControls(false);
        });
        Controls.Add(new MyGuiControlLabel(new Vector2(-0.44f, bottom - ButtonH - 0.008f), text: "Settings for", textScale: 0.7f,
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_BOTTOM) { ColorMask = new Vector4(1f, 0.75f, 0.35f, 1) });
        Controls.Add(who);
        // Defaults and Close at the bottom right, clear of the Settings for box
        BottomButton("Close", 0.44f, bottom, null, () => CloseScreen());
        BottomButton("Defaults", 0.44f - ButtonW - 0.01f, bottom, "Every setting back to its default (the dock camera's spot per connector is kept).", ResetDefaults);
        BottomButton("Discord", 0.44f - 2 * (ButtonW + 0.01f), bottom, DiscordLink.Tip, DiscordLink.Open);
        Controls.Add(new MyGuiControlLabel(new Vector2(0.44f, bottom - ButtonH - 0.012f), text: "Ctrl+Alt+D opens this window in game. Changes apply at once.",
            textScale: 0.7f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_RIGHT_AND_VERTICAL_BOTTOM) { ColorMask = new Vector4(0.7f, 0.7f, 0.7f, 1) });
    }

    /// <summary>A key row waiting for a key press (null: none), and how to read and set its key.</summary>
    private MyGuiControlButton capturing;
    private Func<string> capturingGet;
    private Action<string> capturingSet;

    private void KeyRow(string text, Func<string> get, Action<string> set, string tip)
    {
        Label(text, tip);
        string now = get();
        MyGuiControlButton b = null;
        b = new MyGuiControlButton(new Vector2(controlX, y), text: new StringBuilder(string.IsNullOrEmpty(now) ? "None" : now), toolTip: tip,
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER, onButtonClick: _ => Guard(() =>
            {
                if (capturing != null && capturing != b) capturing.Text = string.IsNullOrEmpty(capturingGet()) ? "None" : capturingGet();
                capturing = b;
                capturingGet = get;
                capturingSet = set;
                b.Text = "Press a key...";
            }))
            { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(controlW, 0.036f) };
        Controls.Add(b);
        y += RowH;
    }

    public override void HandleInput(bool receivedFocusInThisUpdate)
    {
        if (capturing != null)
        {
            var input = MyInput.Static;
            if (input.IsNewKeyPressed(MyKeys.Escape))
            {
                capturing.Text = string.IsNullOrEmpty(capturingGet()) ? "None" : capturingGet();
                capturing = null;
                return; // Esc keeps the key and doesn't close the window
            }
            string key = input.IsNewKeyPressed(MyKeys.Back) || input.IsNewKeyPressed(MyKeys.Delete) ? "" : DockHotkey.Pressed();
            if (key != null)
            {
                capturingSet(key);
                capturing.Text = key.Length == 0 ? "None" : key;
                capturing = null;
            }
            return;
        }
        try { if (SecondInput()) return; }
        catch (Exception e) { layoutHover = null; Plugin.Log.Throttled("second screen preview failed: " + e.Message); }
        try { if (HudInput()) return; }
        catch (Exception e) { pipDragging = pipResizing = ctrlDragging = ctrlResizing = false; Plugin.Log.Throttled("HUD preview drag failed: " + e.Message); }
        // the game focuses the first control the first time a tab is handled (each RecreateControls), which drew the first
        // dropdown as picked; nothing is focused until it's clicked
        bool first = !FirstUpdateServed;
        base.HandleInput(receivedFocusInThisUpdate);
        if (first && FocusedControl != null && !(FocusedControl is MyGuiControlTextbox)) FocusedControl = null;
    }

    private void Tab(string text, float x, float y, int which, string tip)
    {
        // no tooltip on the open tab: it would cover the page's first heading while the mouse is still there after the click
        var b = new MyGuiControlButton(new Vector2(x, y), text: new StringBuilder(text), toolTip: tab == which ? null : tip,
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER, onButtonClick: _ => Guard(() =>
            {
                if (tab == which) return;
                tab = which;
                RecreateControls(false);
            }))
            {
                VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(0.1f, 0.036f),
                // not focusable: the first tab kept the focus highlight whichever tab was open
                CanHaveFocus = false, Checked = tab == which
            };
        Controls.Add(b);
        // the open tab: checked, and an amber bar under it (the colour mask alone didn't show)
        if (tab == which)
            Controls.Add(new MyGuiControlPanel(new Vector2(x, y + b.Size.Y / 2), new Vector2(b.Size.X, 0.005f), new Vector4(1f, 0.69f, 0f, 1f),
                MyGuiConstants.BLANK_TEXTURE, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP));
    }

    /// <summary>The Help tab: the topics in a scrolling box, Discord and Close.</summary>
    private void Help(float top)
    {
        float bottom = m_size.Value.Y / 2 - 0.035f;
        float h = bottom - ButtonH - 0.02f - top;
        var box = new MyGuiControlMultilineText(new Vector2(-0.44f, top), new Vector2(0.88f, h), textScale: 0.75f,
            textAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP, drawScrollbarV: true, drawScrollbarH: false,
            textBoxAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP);
        box.OriginAlign = MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_TOP;
        var heading = new Vector4(1f, 0.75f, 0.35f, 1);
        var body = new Vector4(0.9f, 0.9f, 0.9f, 1);
        bool first = true;
        foreach (var (title, text) in DockHelp.Topics)
        {
            if (!first) box.AppendLine();
            first = false;
            box.AppendText(title, "White", 0.8f, heading);
            box.AppendLine();
            foreach (var line in text.Split('\n'))
            {
                box.AppendText(line, "Blue", 0.72f, body);
                box.AppendLine();
            }
        }
        Controls.Add(box);
        BottomButton("Close", 0.44f, bottom, null, () => CloseScreen());
        BottomButton("Discord", 0.44f - ButtonW - 0.01f, bottom, DiscordLink.Tip, DiscordLink.Open);
    }

    /// <summary>A bottom-row button, right edge at x.</summary>
    private void BottomButton(string text, float x, float bottom, string tip, Action click)
    {
        Controls.Add(new MyGuiControlButton(new Vector2(x, bottom), text: new StringBuilder(text), toolTip: tip,
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_RIGHT_AND_VERTICAL_BOTTOM, onButtonClick: b => Guard(click))
            { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(ButtonW, ButtonH) });
    }

    private void ResetDefaults()
    {
        bool pipWasOn = DockConfig.Current.PipOn;
        DockConfig.ResetDefaults(save: false);
        if (pipWasOn) DockPip.Set(false);
        RecreateControls(false);
    }

    private static float ToPos(float value, float max) => (float)Math.Sqrt(Math.Max(0, value) / max);

    /// <summary>Speed limit at a slider position: 0.5 m/s steps up to 20, 1 up to 50, 5 above.</summary>
    private static float SpeedAt(float pos)
    {
        float v = pos * pos * DockSettings.DampSpeedMax;
        float step = v < 20 ? 0.5f : v < 50 ? 1 : 5;
        return (float)Math.Round(v / step) * step;
    }

    /// <summary>Acceleration limit at a slider position: 0.1 m/s2 steps up to 5, 0.5 up to 20, 1 above.</summary>
    private static float AccelAt(float pos)
    {
        float v = pos * pos * DockSettings.DampAccelMax;
        float step = v < 5 ? 0.1f : v < 20 ? 0.5f : 1;
        return Math.Max(DockSettings.DampAccelMin, (float)Math.Round(v / step) * step);
    }

    /// <summary>Control's range at a slider position: 100 m steps; below AtcRangeMin = off.</summary>
    private static float AtcRangeAt(float v) => (float)Math.Round(v / 100) * 100;

    private static double RoundRange(float v) => v < 500 ? Math.Round(v / 10) * 10 : Math.Round(v / 50) * 50;

    private static int ThemeIndex(DockSettings s, string[] keys)
    {
        if (s.ThemeSource == "auto") return 0;
        for (int i = 2; i < keys.Length; i++)
        {
            var p = DockTheme.Preset(keys[i]);
            if (p != null && DockTheme.ColorNames.All(n => p.Get(n).Equals(s.Theme.Get(n)))) return i;
        }
        return 1;
    }

    private static void SetTheme(string key)
    {
        if (key == "auto") { Set(x => x.ThemeSource = "auto"); return; }
        if (key == "file") { Set(x => x.ThemeSource = "file"); return; }
        var p = DockTheme.Preset(key);
        if (p != null) Set(x => { var t = p.Copy(); t.Font = x.Theme.Font; t.NumberFont = x.Theme.NumberFont; x.Theme = t; x.ThemeSource = "file"; });
    }

    // ---- rows

    private void Column(float label, float control, float width, float top)
    {
        labelX = label; controlX = control; controlW = width; y = top;
    }

    private static void Guard(Action a)
    {
        try { a(); } catch (Exception e) { Plugin.Log.Throttled("setting failed: " + e.Message); }
    }

    private void Section(string title)
    {
        y += 0.01f;
        Controls.Add(new MyGuiControlLabel(new Vector2(labelX, y), text: title, textScale: 0.75f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER)
            { ColorMask = new Vector4(1f, 0.75f, 0.35f, 1) });
        var sep = new MyGuiControlSeparatorList();
        sep.AddHorizontal(new Vector2(labelX, y + 0.018f), controlX + controlW - labelX);
        Controls.Add(sep);
        y += 0.043f; // clear of the line: a row's box reaches 0.02 above its middle
    }

    private void Label(string text, string tip)
    {
        var l = new MyGuiControlLabel(new Vector2(labelX + 0.01f, y), text: text, textScale: 0.75f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        if (tip != null) l.SetToolTip(tip);
        Controls.Add(l);
    }

    private void Check(string text, string tip, bool value, Action<bool> set)
    {
        Label(text, tip);
        var c = new MyGuiControlCheckbox(new Vector2(controlX, y), toolTip: tip, isChecked: value, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        c.IsCheckedChanged += cb => Guard(() => set(cb.IsChecked));
        Controls.Add(c);
        y += RowH;
    }

    private void Slider(string text, float value, float min, float max, Action<float> set, Func<float, string> show)
    {
        Label(text, null);
        // room for the widest value text it can show (the ends carry the long ones: "Until out of range", "Never (keep up)"),
        // taken from the slider, so the value never runs into the next column
        float textW = Math.Max(TextWidth(show(min)), Math.Max(TextWidth(show(max)), TextWidth(show(value))));
        float w = controlW - Math.Max(0.05f, textW + 0.012f);
        var sl = new MyGuiControlSlider(new Vector2(controlX, y), min, max, w, value, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        sl.Value = value;
        var v = new MyGuiControlLabel(new Vector2(controlX + w + 0.008f, y), text: show(value), textScale: 0.75f, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        sl.ValueChanged += x => { v.Text = show(x.Value); Guard(() => set(x.Value)); };
        Controls.Add(sl); Controls.Add(v);
        y += RowH;
    }

    private static float TextWidth(string text) => new MyGuiControlLabel(text: text, textScale: 0.75f).Size.X;

    private void Combo(string text, string tip, IList<string> items, int selected, Action<int> set)
    {
        Label(text, tip);
        var c = new MyGuiControlCombobox(new Vector2(controlX, y), new Vector2(controlW, 0.04f), toolTip: tip, originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER);
        for (int i = 0; i < items.Count; i++) c.AddItem(i, items[i], sort: false);
        c.SelectItemByKey(selected, sendEvent: false);
        c.ItemSelected += () => Guard(() => set((int)c.GetSelectedKey()));
        Controls.Add(c);
        y += RowH;
    }

    /// <summary>A style for one place: "Same as main", then the styles.</summary>
    private void PlaceStyle(string text, string tip, string value, Action<string> set)
    {
        var items = new List<string> { "Same as main" };
        items.AddRange(DockStyles.Names.Select(DockStyles.Title));
        string n = DockStyles.Norm(value);
        Combo(text, tip, items, n == null ? 0 : Array.IndexOf(DockStyles.Names, n) + 1, i => set(i == 0 ? "" : DockStyles.Names[i - 1]));
    }

    private void Text(string text, string tip, string value, Action<string> set)
    {
        Label(text, tip);
        var t = new MyGuiControlTextbox(new Vector2(controlX, y), value ?? "", maxLength: 64, textScale: 0.75f)
            { OriginAlign = MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER, Size = new Vector2(controlW, 0.04f) };
        if (tip != null) t.SetToolTip(tip);
        t.TextChanged += box => Guard(() => set(box.Text.Trim()));
        Controls.Add(t);
        y += RowH;
    }

    private void Button(string text, string tip, Action click)
    {
        Controls.Add(new MyGuiControlButton(new Vector2(labelX + 0.01f, y), text: new StringBuilder(text), toolTip: tip,
            originAlign: MyGuiDrawAlignEnum.HORISONTAL_LEFT_AND_VERTICAL_CENTER, onButtonClick: b => Guard(click))
            { VisualStyle = MyGuiControlButtonStyleEnum.Rectangular, Size = new Vector2(controlX + controlW - labelX - 0.01f, 0.04f) });
        y += RowH;
    }

    private static string Cap(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);
}
