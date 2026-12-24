using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Support;

// The rig's mission (R12): on the way out, the bot goes by the mess, frees the crew held there, and waits
// for them on the helipad.
internal sealed partial class RigBot
{
    /// <summary>How long the bot holds Use on one hostage before giving them up, and how long it waits on the pad. Seconds.</summary>
    private const float FreeingSeconds = 8f;
    private const float WaitSeconds = 75f;

    /// <summary>True to play the rig's mission as well as its route: free the crew, and wait for them at the end.</summary>
    public bool PlaysTheMission { get; init; }

    /// <summary>Every hostage still held: walk up, face them, hold Use until they are free. A dead one is left.</summary>
    private bool FreeTheCrew()
    {
        for (int i = 0; i < sim.People.All.Count && !Over; i++)
        {
            Person person = sim.People.All[i];
            if (person.State != PersonState.Held)
            {
                continue;
            }

            FigureState body = sim.Figures.States[person.Figure];
            Room room = sim.Level.Rooms[body.Room];
            Vector2 at = new(body.Position.X, body.Position.Z);
            Vector2 inward = room.Centre - at;
            inward = inward.LengthSquared() > 1e-4f ? Vector2.Normalize(inward) : Vector2.UnitX;
            Vector2 stand = at + inward * 1.1f;
            if (!WalkTo(room.Def.Id, new Vector3(stand.X, room.FloorAt(stand), stand.Y)))
            {
                continue;
            }

            float held = 0f;
            while (!Over && person.State == PersonState.Held && body.IsAlive && held < FreeingSeconds)
            {
                if (Fight())
                {
                    continue;
                }

                (float yaw, float pitch, float off) = TurnTo(YawTowards(Plan, at));
                bool hold = off < FacingRadians && _steps % 120 != 0;
                Tick(new PlayerCommand(Vector2.Zero, yaw, pitch, Stance | (hold ? CommandButtons.Use : CommandButtons.None)));
                held += Step;
            }
        }

        // Freeing nobody is not the end of the run: the mission will say what it cost.
        return true;
    }

    /// <summary>On the helipad: stands, fighting whoever comes, until everyone freed has arrived or is past helping.</summary>
    private bool WaitForTheCrew()
    {
        for (float waited = 0f; waited < WaitSeconds && !Over; waited += Step)
        {
            bool anyOnTheWay = false;
            for (int i = 0; i < sim.People.All.Count; i++)
            {
                anyOnTheWay |= sim.People.All[i].State is PersonState.Following or PersonState.Leaving or PersonState.Cowering;
            }

            if (!anyOnTheWay)
            {
                break;
            }

            if (!Fight())
            {
                Tick(PlayerCommand.Idle with { Buttons = Stance });
            }
        }

        // A step more, for the mission to see the last arrival.
        Tick(PlayerCommand.Idle);
        return true;
    }
}
