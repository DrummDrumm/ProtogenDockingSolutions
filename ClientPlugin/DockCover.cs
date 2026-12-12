using System;
using Sandbox.Game.Gui;
using Sandbox.Graphics.GUI;

namespace ProtogenDocking;

/// <summary>
/// Whether Docking's HUD (the PiP, the dock camera's overlay, the Docking Control panel) should keep off the screen
/// because something else is on top: the Star Map mod's full-screen map, or any game screen that has the focus (the
/// pause menu, a settings window, the 3D Star Map plugin's full map). Chat, the shared Protogen cursor and Docking's own
/// PiP editor don't count: the HUD stays under those.
/// </summary>
internal static class DockCover
{
    private const string PipEditor = "DockingSolutionsPipEditor";
    private const string SharedCursor = "ProtogenCursor";

    public static bool Covered => StarMapSignal.MapOpen || UnderScreen;

    private static bool UnderScreen
    {
        get
        {
            try
            {
                var focus = MyScreenManager.GetScreenWithFocus();
                if (focus == null || focus is MyGuiScreenGamePlay) return false;
                string name = focus.GetFriendlyName() ?? "";
                // chat by its name, so a plugin's own chat window counts too
                return name != PipEditor && name != SharedCursor && name.IndexOf("chat", StringComparison.OrdinalIgnoreCase) < 0;
            }
            catch { return false; }
        }
    }
}
