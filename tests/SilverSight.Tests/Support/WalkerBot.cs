using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Support;

/// <summary>
/// A simple test player: turns towards a point and walks at it, using doors it meets. It sends the same
/// plain commands a person would, so it proves a route can really be walked.
/// </summary>
internal sealed class WalkerBot(GameSim sim)
{
    public const float Step = 1f / 60f;
    private const float Arrived = 0.3f;
    private const float MaxTurnPerStep = 0.25f;

    private long _steps;

    /// <summary>
    /// Walks towards a plan point until it arrives or time runs out. Returns true if it arrived.
    /// </summary>
    /// <param name="x">Target X.</param>
    /// <param name="z">Target Z.</param>
    /// <param name="hold">Buttons to hold all the way, such as Crouch.</param>
    /// <param name="hop">Press Jump now and then, to get up onto things.</param>
    /// <param name="seconds">Time allowed.</param>
    public bool WalkTo(float x, float z, CommandButtons hold = CommandButtons.None, bool hop = false, float seconds = 12f)
    {
        Vector2 target = new(x, z);
        for (int i = 0; i < seconds / Step; i++)
        {
            Vector2 to = target - new Vector2(sim.Player.Position.X, sim.Player.Position.Z);
            if (to.Length() < Arrived)
            {
                return true;
            }

            float wanted = MathF.Atan2(-to.X, -to.Y);
            float off = MathF.IEEERemainder(wanted - sim.Player.Yaw, MathF.Tau);
            float turn = Math.Clamp(off, -MaxTurnPerStep, MaxTurnPerStep);
            Vector2 move = MathF.Abs(off) < 0.5f ? new Vector2(0f, 1f) : Vector2.Zero;

            CommandButtons buttons = hold;
            _steps++;
            int door = sim.Doors.FindUsable(sim.Player.Eye, sim.Player.Yaw, sim.Player.Room, sim.Player.Tuning.UseReach, sim.Player.Tuning.UseConeCosine);
            if (door >= 0 && sim.Doors.Phase(door) == DoorPhase.Closed && _steps % 20 == 0)
            {
                buttons |= CommandButtons.Use;
            }

            if (hop && _steps % 45 < 2)
            {
                buttons |= CommandButtons.Jump;
            }

            sim.Step(new PlayerCommand(move, turn, 0f, buttons), Step);
        }

        return false;
    }

    /// <summary>The id of the room the player is in.</summary>
    public string Room => sim.Player.Room >= 0 ? sim.Level.Rooms[sim.Player.Room].Def.Id : "nowhere";
}
