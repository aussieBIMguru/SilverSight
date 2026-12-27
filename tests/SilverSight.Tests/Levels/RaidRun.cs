using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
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
        (6f, 38f), (6f, 32.4f), (6f, 29f), (32f, 11f), (43.3f, 10.3f), (43.3f, 20f), (43.3f, 30.3f), (36f, 30.3f), (12f, 27.7f), (8f, 11f), (-3.3f, 10.3f), (-3.3f, 20f), (-3.3f, 30.3f),
        (4f, 30.3f), (12f, 27.7f), (28.6f, 27.7f), (28.6f, 10f), (28.6f, 6f), (27.4f, 4f), (24f, 4f), (15f, 4f),
    ];

    /// <summary>From the controls into the lift.</summary>
    public static readonly (float X, float Z)[] ControlToCar = [(20f, 4f), (20f, -1.3f)];

    /// <summary>Out of the lift on the tenth floor and round to the stair up.</summary>
    public static readonly (float X, float Z)[] CarToTenStair = [(20f, 4f), (20f, 11f), (33f, 11f), (33f, 7f), (35f, 3f), (39.1f, 4f)];

    /// <summary>Up an east stair from its landing, and back along the gallery to the landing above; and the same for a west one.</summary>
    public static readonly (float X, float Z)[] UpEast = [(39.1f, 5f), (39.1f, 12.6f), (37.3f, 12.6f), (37.3f, 4f)], UpWest = [(0.9f, 5f), (0.9f, 12.6f), (2.7f, 12.6f), (2.7f, 4f)];

    /// <summary>Across the eleventh floor, from the east landing to the west.</summary>
    public static readonly (float X, float Z)[] Eleven = [(37.3f, 3f), (34f, 3f), (31f, 7f), (31f, 11f), (14f, 20.5f), (10f, 20.5f), (7f, 11f), (7f, 7f), (5f, 3f), (1.5f, 3f)];

    /// <summary>The twelfth, from the west landing to the safe.</summary>
    public static readonly (float X, float Z)[] ToTheSafe = [(5f, 3f), (9f, 7f), (9f, 11f), (14f, 20.5f), (18f, 20.5f), (20f, 16.25f), (24f, 16.25f), (33f, 16.25f), (35f, 16.25f)];

    /// <summary>Back from the safe, over the beams' floor, and to the stair the plans open.</summary>
    public static readonly (float X, float Z)[] FromTheSafe = [(33f, 16.25f), (24f, 16.25f), (20f, 16.25f), (19f, 11f), (19f, 6f), (34f, 3f), (37.5f, 3f)];

    /// <summary>The thirteenth, from the east landing to the west.</summary>
    public static readonly (float X, float Z)[] Thirteen = [(34f, 3f), (27.5f, 10f), (27.5f, 14f), (12.5f, 15f), (12.5f, 10f), (5f, 3f), (1.5f, 3f)];

    /// <summary>From the top of the stair to the stage's gate.</summary>
    public static readonly (float X, float Z)[] RoofToGate = [(8f, 12.6f), (39f, 12f)];

    public static Level Build() => Bays.BuildRig(Raid.Bay, RigTime.Night, -1, []);

    public static GameSim NewSim(Difficulty? difficulty = null) => Bays.NewSim(Build(), Raid.Bay, difficulty ?? Difficulty.SecretAgent);
}
