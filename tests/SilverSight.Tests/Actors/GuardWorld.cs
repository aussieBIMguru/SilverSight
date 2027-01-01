using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using SilverSight.Tests.World;

namespace SilverSight.Tests.Actors;

/// <summary>Small levels and helpers for the tests of what guards sense and decide.</summary>
internal static class GuardWorld
{
    public const float Step = 1f / 60f;
    public static readonly RoomLook Look = new("concrete_wall", "floor_tiles", "ceiling_panels");
    public static readonly Vector3 Lit = new(0.7f, 0.7f, 0.7f);
    public static readonly Vector3 Dark = new(0.02f, 0.02f, 0.02f);

    /// <summary>Guards who notice and decide but never fire: R5's.</summary>
    public static readonly GuardTuning Quiet = GuardTuning.Default with { Shoots = false };

    /// <summary>
    /// A hall 40 m long (x 0..40) and 10 m wide (z 0..10), evenly lit or dark, with whatever a test adds.
    /// Guards are usually put near x = 5 facing east (yaw −90°), with the player further east.
    /// </summary>
    public static Level Hall(Action<LevelBuilder> extras, Vector3? ambient = null)
    {
        LevelBuilder b = new("guard-hall");
        b.Box("hall", 0f, 0f, 40f, 10f, 0f, 4f, Look, r => r with { Ambient = ambient ?? Lit });
        extras(b);
        return TestLevels.Built(b);
    }

    /// <summary>Two lit 12 × 10 m rooms side by side, joined by a doorway at x = 12, with or without a door.</summary>
    public static Level TwoHalls(DoorDef? door, Action<LevelBuilder> extras)
    {
        LevelBuilder b = new("guard-two-halls");
        b.Box("west", 0f, 0f, 12f, 10f, 0f, 3f, Look, r => r with { Ambient = Lit });
        b.Box("east", 12.3f, 0f, 24.3f, 10f, 0f, 3f, Look, r => r with { Ambient = Lit });
        b.Doorway("west", "east", new Vector2(12.15f, 5f), 1.4f, 2.1f, Look, door);
        extras(b);
        return TestLevels.Built(b);
    }

    /// <summary>A sim with the player's gun put away, so nobody is held up by accident, and settled for a moment.</summary>
    /// <remarks>
    /// Unless a test passes its own numbers, these guards don't shoot: they are R5's guards, for tests of
    /// what a guard notices and decides. The fight has its own tests.
    /// </remarks>
    public static GameSim Start(Level level, Vector3 player, float yawDegrees = 90f, bool gunAway = true, GuardTuning? tuning = null, uint seed = 1,
        SilverSight.Sim.Core.Difficulty? difficulty = null)
    {
        GameSim sim = new(level, player, yawDegrees * MathF.PI / 180f, seed: seed, guardTuning: tuning ?? Quiet, difficulty: difficulty);
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        if (gunAway)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Holster }, Step);
        }

        for (int i = 0; i < 60; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Clear(sim);
        sim.Guards.Frozen = false;
        sim.Devices.Paused = false;
        return sim;
    }

    /// <summary>Gives the player a weapon or a tool, and waits until it is up.</summary>
    public static void TakeInHand(GameSim sim, string id)
    {
        sim.TakeWeapon(SilverSight.Sim.Weapons.Arsenal.Find(id)!);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = sim.Weapons.SlotOf(id) + 1 }, Step);
        Run(sim, 1.2f);
        Assert.Equal(id, sim.Weapons.Current!.Definition.Id);
        Clear(sim);
    }

    public static void Clear(GameSim sim)
    {
        sim.Events.Clear();
        sim.Messages.Clear();
        sim.Guards.Spoken.Clear();
    }

    /// <summary>Runs the sim, keeping everything said and done for the test to look at afterwards.</summary>
    public static void Run(GameSim sim, float seconds, PlayerCommand? command = null)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            sim.Step(command ?? PlayerCommand.Idle, Step);
        }
    }

    /// <summary>Runs until something is true, and says how long it took; −1 if it never was.</summary>
    public static float RunUntil(GameSim sim, Func<bool> done, float atMost, PlayerCommand? command = null)
    {
        for (int i = 1; i <= (int)(atMost / Step); i++)
        {
            sim.Step(command ?? PlayerCommand.Idle, Step);
            if (done())
            {
                return i * Step;
            }
        }

        return -1f;
    }

    /// <summary>A player who is nowhere: out of sight, out of earshot, out of reach.</summary>
    public static readonly PlayerSeen Gone = new(new Vector3(-500f, 0f, -500f), new Vector3(-500f, 1.7f, -500f), 1.8f, -1, 0f, false, 0f, Vector3.UnitZ, false);

    /// <summary>A player standing somewhere, as guards would know of them, without having to walk them there.</summary>
    public static PlayerSeen PlayerAt(GameSim sim, Vector3 feet, float yawDegrees = 0f, bool gunUp = false, Vector3? aimAt = null)
    {
        Vector3 eye = feet + Vector3.UnitY * 1.7f;
        float yaw = yawDegrees * MathF.PI / 180f;
        Vector3 aim = aimAt is Vector3 target ? Vector3.Normalize(target - eye) : new Vector3(-MathF.Sin(yaw), 0f, -MathF.Cos(yaw));
        return new PlayerSeen(feet, eye, 1.8f, sim.Level.FindRoom(feet + Vector3.UnitY), 0f, false, yaw, aim, gunUp);
    }

    /// <summary>
    /// Steps the guards alone against a player the test places by hand: the way to make someone vanish, or
    /// stand exactly where a test needs them.
    /// </summary>
    public static void StepGuards(GameSim sim, PlayerSeen player, float seconds)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            _clock += Step;
            sim.Guards.Step(player, Step, sim.Seconds + _clock, sim.Events);
            sim.Figures.Step(Step);
            sim.Doors.Step(Step, [], sim.Events);
        }
    }

    /// <summary>As <see cref="StepGuards"/>, until something is true; the seconds it took, or −1.</summary>
    public static float StepGuardsUntil(GameSim sim, PlayerSeen player, Func<bool> done, float atMost)
    {
        for (int i = 1; i <= (int)(atMost / Step); i++)
        {
            StepGuards(sim, player, Step);
            if (done())
            {
                return i * Step;
            }
        }

        return -1f;
    }

    [ThreadStatic]
    private static double _clock;

    public static FigureState Body(GameSim sim, int guard) => sim.Figures.States[sim.Guards.All[guard].Figure];

    public static float PlanDistance(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));

    public static GuardDef Soldier(params string[] route) => new(GuardKind.Soldier, route);
}
