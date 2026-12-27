using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>RAID for its tests: the level, and the way through it as points on the floor, a stage at a time.</summary>
internal static class RaidRun
{
    public const float Step = 1f / 60f;

    /// <summary>From the yard through the dock, down both decks, to the lift's controls.</summary>
    public static readonly (float X, float Z)[] YardToControl =
    [
        (6f, 38f), (6f, 32.4f), (6f, 29.4f), (1.8f, 29.4f), (1.8f, 25f), (5f, 24f), (32f, 11f), (43.3f, 10.3f), (43.3f, 20f), (43.3f, 30.3f), (36f, 30.3f), (12f, 27.7f), (8f, 11f), (-3.3f, 10.3f), (-3.3f, 20f), (-3.3f, 30.3f),
        (4f, 30.3f), (12f, 27.7f), (31.6f, 27.7f), (31.6f, 11f), (28.6f, 10f), (28.6f, 6f), (27.4f, 4f), (24f, 4f), (15f, 4f),
    ];

    /// <summary>From the controls into the lift.</summary>
    public static readonly (float X, float Z)[] ControlToCar = [(20.4f, 4f), (20.4f, -1.5f)];

    /// <summary>Out of the lift on the tenth floor and round to the stair up.</summary>
    public static readonly (float X, float Z)[] CarToTenStair = [(20.4f, 4f), (20f, 11f), (33f, 11f), (33f, 7f), (35f, 3f), (39.1f, 4f)];

    /// <summary>Up an east stair from its landing, and back along the gallery to the landing above; and the same for a west one.</summary>
    public static readonly (float X, float Z)[] UpEast = [(39.1f, 5f), (39.1f, 12.6f), (37.3f, 12.6f), (37.3f, 4f)], UpWest = [(0.9f, 5f), (0.9f, 12.6f), (2.7f, 12.6f), (2.7f, 4f)];

    /// <summary>Across the eleventh floor, from the east landing to the west.</summary>
    public static readonly (float X, float Z)[] Eleven = [(37.3f, 3f), (34f, 3f), (31f, 7f), (31f, 11f), (17f, 11.6f), (14f, 12f), (14f, 20.5f), (10.9f, 20.5f), (10.9f, 12f), (7f, 11f), (7f, 7f), (5f, 3f), (1.5f, 3f)];

    /// <summary>The twelfth, from the west landing to the safe.</summary>
    public static readonly (float X, float Z)[] ToTheSafe = [(5f, 3f), (9f, 7f), (9f, 11f), (9.4f, 20.5f), (18f, 20.5f), (20f, 16.25f), (24f, 16.25f), (33f, 16.25f), (34.8f, 16.25f)];

    /// <summary>Back from the safe, over the beams' floor, and to the stair the plans open.</summary>
    public static readonly (float X, float Z)[] FromTheSafe = [(33f, 16.25f), (24f, 16.25f), (20f, 16.25f), (19f, 11f), (19f, 6.4f), (32f, 6.4f), (34f, 3f), (37.5f, 3f)];

    /// <summary>The thirteenth, from the east landing to the west.</summary>
    public static readonly (float X, float Z)[] Thirteen = [(34f, 3f), (27.5f, 10f), (27.5f, 14f), (12.5f, 15f), (12.5f, 10f), (5f, 3f), (1.5f, 3f)];

    /// <summary>From the top of the stair to the stage's gate.</summary>
    public static readonly (float X, float Z)[] RoofToGate = [(8f, 12.6f), (39f, 12f)];

    /// <summary>
    /// Back out over the live beams from the vault's doorway, a beam at a time: walks over the low ones,
    /// waits for the ones that move or switch, crouches under the high one. False if it was stopped.
    /// </summary>
    public static bool CrossBack(GameSim sim)
    {
        float y = Raid.FloorY(Raid.VaultFloor);
        float[] xs = Raid.BeamXs;
        LaserBeam Beam(int n) => Devices.BeamAt(sim.Level.Def.Lasers.First(laser => laser.Id == Raid.BeamIds[n]), sim.Seconds);
        float Height(int n) => Beam(n).From.Y - y;
        bool Go(float toX, CommandButtons hold = CommandButtons.Walk)
        {
            for (int i = 0; i < 600 && sim.Player.Position.X > toX && !sim.PlayerDead; i++)
            {
                float off = MathF.IEEERemainder(MathF.PI / 2f - sim.Player.Yaw, MathF.Tau);
                Vector2 move = MathF.Abs(off) < 0.2f ? new Vector2(Math.Clamp((16.25f - sim.Player.Position.Z) * -2f, -0.4f, 0.4f), 1f) : Vector2.Zero;
                sim.Step(new PlayerCommand(move, Math.Clamp(off, -0.2f, 0.2f), 0f, hold), Step);
            }

            return sim.Player.Position.X <= toX;
        }

        void Wait(Func<bool> first, Func<bool> then)
        {
            TowerTests.Run(sim, 10f, () => first() || sim.PlayerDead);
            TowerTests.Run(sim, 10f, () => then() || sim.PlayerDead);
        }

        bool Crouch()
        {
            for (int i = 0; i < 40; i++)
            {
                sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
            }

            return true;
        }

        if (!Go(xs[5] - 0.6f))
        {
            return false;
        }

        Wait(() => Beam(4).On, () => !Beam(4).On);
        if (!Go(xs[4] - 0.6f))
        {
            return false;
        }

        Wait(() => Beam(3).On, () => !Beam(3).On);
        if (!Go(xs[3] - 0.6f))
        {
            return false;
        }

        // The one that rides is walked over at the bottom of its travel, as the low ones are.
        Wait(() => Height(2) > 1f, () => Height(2) < Devices.StepOverMetres);
        if (!Go(xs[2] - 0.5f) || !Crouch() || !Go(xs[1] - 0.6f, CommandButtons.Crouch))
        {
            return false;
        }

        TowerTests.Run(sim, 0.7f);
        return Go(xs[0] - 0.6f);
    }

    public static Level Build() => Bays.BuildRig(Raid.Bay, RigTime.Night, -1, []);

    public static GameSim NewSim(Difficulty? difficulty = null) => Bays.NewSim(Build(), Raid.Bay, difficulty ?? Difficulty.SecretAgent);
}
