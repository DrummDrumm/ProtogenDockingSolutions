using Sandbox.Game.Entities;
using Sandbox.Game.World;

namespace ProtogenDocking;

/// <summary>
/// The ship controller you fly from: a cockpit (or seat) you sit in, or a Remote Control block you're using. Everything
/// the plugin does for "your ship" starts here, so remotely controlled drones and miners get the same dock camera, PiP,
/// guidance, steering and dampener as a ship you sit in.
/// </summary>
internal static class DockSeat
{
    /// <summary>The controller you're flying from now, or null (on foot, a turret, a camera block...).</summary>
    public static MyShipController Current
    {
        get
        {
            var c = MySession.Static?.ControlledEntity;
            return c is MyCockpit || c is MyRemoteControl ? (MyShipController)c : null;
        }
    }

    /// <summary>You're flying through a Remote Control block.</summary>
    public static bool Remote => MySession.Static?.ControlledEntity is MyRemoteControl;

    /// <summary>The words for "be in control of a ship", for messages.</summary>
    public const string Need = "Sit in a cockpit or use a remote control";
}
