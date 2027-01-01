using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Lines fired to marked points (GrappleDef; R63). On the way the player looks about and does nothing else, and anybody who
// looks up sees them. Every number is a first guess.
public sealed partial class GameSim
{
    /// <summary>No nearer than this to where it lands is it any use, in metres.</summary>
    public const float GrappleLeastMetres = 2.5f;

    /// <summary>How far above a straight line the way along it rises, in metres: enough to clear the edge it lands over.</summary>
    private const float GrappleRise = 0.5f;

    private GrappleDef? _grapple;
    private Vector3 _grappleFrom;
    private float _grappleFor;

    /// <summary>True while a line is pulling the player along.</summary>
    public bool Grappling => _grapple is not null;

    /// <summary>The point the line is fast to, or null.</summary>
    public Vector3? GrappleHook => _grapple?.Hook;

    /// <summary>What Use would do about the point looked at.</summary>
    public UsePrompt GrapplePrompt { get; private set; } = UsePrompt.None;

    /// <summary>One step of it. Returns true if the press was for a line.</summary>
    private bool StepGrapple(bool pressed, float stepSeconds)
    {
        GrapplePrompt = UsePrompt.None;
        if (_grapple is GrappleDef on)
        {
            PullAlong(on, stepSeconds);
            return false;
        }

        GrappleDef[] defs = Level.Def.Mission?.Grapples ?? [];
        if (defs.Length == 0 || PlayerDead || Carrying >= 0 || Player.OnLadder || !Player.Grounded || Boarded || InScene || Captive)
        {
            return false;
        }

        Vector3 eye = ViewEye, forward = Aim.Direction(Player.Yaw, Player.Pitch), chest = Vector3.UnitY;
        foreach (GrappleDef def in defs)
        {
            if (Vector3.Distance(eye, def.Hook) > def.ReachMetres || Vector3.Distance(Player.Position, def.Land) < GrappleLeastMetres || !InMiddle(eye, forward, def.Hook))
            {
                continue;
            }

            // The point may be in plain sight and the way to it not.
            bool clear = Level.HasLineOfSight(State, Player.Position + chest, def.Land + chest, Player.Room);
            GrapplePrompt = new UsePrompt(clear ? "GRAPPLE" : "NO CLEAR LINE", 0f, clear);
            if (!pressed || !clear)
            {
                return false;
            }

            (_grapple, _grappleFrom, _grappleFor) = (def, Player.Position, 0f);
            GrapplePrompt = UsePrompt.None;
            Events.Add(new SimEvent(SimEventKind.GrappleFired, -1, def.Hook));
            return true;
        }

        return false;
    }

    private void PullAlong(GrappleDef def, float stepSeconds)
    {
        _grappleFor += stepSeconds;
        float whole = MathF.Max(0.3f, Vector3.Distance(_grappleFrom, def.Land) / def.MetresPerSecond), share = MathF.Min(1f, _grappleFor / whole);
        Vector3 at = Vector3.Lerp(_grappleFrom, def.Land, Smooth(share)) + Vector3.UnitY * (GrappleRise * 4f * share * (1f - share));
        if (PlayerDead || !Player.Fly(Level, at - Player.Position, belowFloor: 1f))
        {
            // Shot on the way, or no room there after all: they drop from where they are.
            _grapple = null;
            return;
        }

        if (share >= 1f)
        {
            _grapple = null;
            Player.Land(def.Land.Y);
            Events.Add(new SimEvent(SimEventKind.GrappleLanded, -1, Player.Position));
        }
    }
}
