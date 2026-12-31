using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Support;

/// <summary>
/// VIENNA's errands before the shot, for its tests: the dead drop in the yards, the man in the church,
/// the word given at the rail. Done as a player does them, with the same commands; or taken out of the
/// level altogether, for tests that are about what comes after.
/// </summary>
internal static class ViennaErrands
{
    private const float Step = 1f / 60f;

    /// <summary>
    /// The level without the errands: the contact is the first thing to do, as he was before they were
    /// added. For tests of the police, the hides and the door of number 14, which begin at the body.
    /// </summary>
    /// <param name="def">VIENNA as built.</param>
    /// <param name="also">Other objectives to leave out, by id.</param>
    public static LevelDef Without(LevelDef def, params string[] also) => def with
    {
        Mission = def.Mission! with
        {
            Objectives =
            [
                .. def.Mission.Objectives
                    .Where(objective => objective.Id is not ("drop" or "agent" or "word") && !also.Contains(objective.Id))
                    .Select(objective => objective.Id == "meet" ? objective with { After = null } : objective),
            ],
        },
    };

    /// <summary>Walks to a point by the way a guard would find, using doors. Returns true if it arrived.</summary>
    public static bool WalkBy(GameSim sim, WalkerBot bot, RoutePlanner planner, float x, float z, CommandButtons hold = CommandButtons.None, float seconds = 90f)
    {
        Vector3 to = new(x, sim.Player.Position.Y, z);
        int room = sim.Level.FindRoom(to + Vector3.UnitY, -1);
        RoutePath path = new();
        if (room < 0 || !planner.Plan(sim.Player.Position, sim.Player.Room, to, room, path))
        {
            return false;
        }

        float left = seconds;
        for (int i = 0; i < path.Count; i++)
        {
            double before = sim.Seconds;
            bot.WalkTo(path.Point(i).X, path.Point(i).Z, hold, seconds: MathF.Max(1f, left));
            left -= (float)(sim.Seconds - before);
        }

        return bot.WalkTo(x, z, hold, seconds: 3f);
    }

    /// <summary>Turns the player to face a point, standing still.</summary>
    public static void Face(GameSim sim, float x, float z)
    {
        for (int i = 0; i < 120; i++)
        {
            Vector2 to = new(x - sim.Player.Position.X, z - sim.Player.Position.Z);
            float off = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Y) - sim.Player.Yaw, MathF.Tau);
            if (MathF.Abs(off) < 0.02f)
            {
                return;
            }

            sim.Step(new PlayerCommand(Vector2.Zero, Math.Clamp(off, -0.2f, 0.2f), 0f, CommandButtons.None), Step);
        }
    }

    /// <summary>One press of Use, and a moment after it.</summary>
    public static void Use(GameSim sim)
    {
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        sim.Step(PlayerCommand.Idle, Step);
    }

    /// <summary>Stands still for a while.</summary>
    public static void Wait(GameSim sim, float seconds)
    {
        for (int i = 0; i < seconds / Step; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    /// <summary>Stands still until the shot, which waits for the man across the water to come to his mark. False if it never comes.</summary>
    public static bool UntilTheShot(GameSim sim)
    {
        for (int i = 0; i < 60 * 15 && !sim.AmbushFired; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        return sim.AmbushFired;
    }

    /// <summary>From the start: in at the gate, across the first yard, and over the drop at the foot of the well.</summary>
    public static bool ToTheDrop(GameSim sim, WalkerBot bot, RoutePlanner planner) =>
        WalkBy(sim, bot, planner, 45.4f, 34f) && WalkBy(sim, bot, planner, 69.6f, 34.5f);

    /// <summary>From anywhere: to the church, up the aisle, and into the seat beside the agent until he has spoken.</summary>
    public static bool ToTheAgent(GameSim sim, WalkerBot bot, RoutePlanner planner)
    {
        // Back out by the street gate and down the arcade street: the planner knows nothing of locks,
        // and its shortest way is through the inner door that only the dead man's key opens.
        if (!WalkBy(sim, bot, planner, 45.4f, 34f) || !WalkBy(sim, bot, planner, 41f, 50f)
            || !WalkBy(sim, bot, planner, Vienna.WordAisleAt.X, Vienna.WordAisleAt.Z, seconds: 120f))
        {
            return false;
        }

        Face(sim, Vienna.WordSeatAt.X, Vienna.WordSeatAt.Z);
        Use(sim);
        Wait(sim, 3.2f);
        bool given = sim.Devices.Quest.Contains(Vienna.TheWord);
        Use(sim);
        Wait(sim, 0.6f);
        return given;
    }

    /// <summary>From anywhere: to the rail beside the contact, and the word given.</summary>
    public static bool ToTheContact(GameSim sim, WalkerBot bot, RoutePlanner planner)
    {
        if (!WalkBy(sim, bot, planner, Vienna.Meeting.X - 0.2f, Vienna.Meeting.Z + 1.5f, seconds: 150f))
        {
            return false;
        }

        Face(sim, Vienna.Meeting.X, Vienna.Meeting.Z);
        Use(sim);
        return sim.AmbushSpoken;
    }
}
