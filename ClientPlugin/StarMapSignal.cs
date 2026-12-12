using System;
using Sandbox.ModAPI;

namespace ProtogenDocking;

/// <summary>
/// Whether the Protogen Star Map mod has its full-screen map open. The mod says so with a mod message (true on
/// opening and twice a second while open, false on closing); two seconds without one counts as closed, so a world
/// that unloads with the map open does not leave this plugin's panels hidden. Without the mod nothing is ever heard
/// and this is always false.
/// </summary>
internal static class StarMapSignal
{
    private const long Channel = 40718001;
    private static bool listening;
    private static VRage.Game.ModAPI.IMyUtilities utilities; // the one it registered on, to unregister on the same
    private static long openAt;

    public static bool MapOpen
    {
        get
        {
            try
            {
                if (!listening)
                {
                    var u = MyAPIUtilities.Static;
                    if (u == null) return false;
                    u.RegisterMessageHandler(Channel, Heard); // kept for the life of the game, until the plugin's Dispose
                    utilities = u;
                    listening = true;
                }
                return openAt != 0 && DateTime.UtcNow.Ticks - openAt < 2 * TimeSpan.TicksPerSecond;
            }
            catch { return false; }
        }
    }

    /// <summary>The plugin's Dispose: stops listening.</summary>
    public static void Unload()
    {
        try { utilities?.UnregisterMessageHandler(Channel, Heard); } catch { }
        utilities = null;
        listening = false;
        openAt = 0;
    }

    private static void Heard(object message)
    {
        openAt = message is bool open && open ? DateTime.UtcNow.Ticks : 0;
    }
}
