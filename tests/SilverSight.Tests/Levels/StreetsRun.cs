using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>STREETS for its tests: the level, and the way through it as points on the floor, a stage at a time.</summary>
internal static class StreetsRun
{
    /// <summary>From the Registry's door along the street to the arcade.</summary>
    public static readonly (float X, float Z)[] Street = [(6f, 13.5f), (30f, 14.4f), (51f, 14.4f), (51f, 17f)];

    /// <summary>Down the arcade, across the market and into the delivery yard, to its gate.</summary>
    public static readonly (float X, float Z)[] Market = [(49.4f, 21f), (49.4f, 42f), (51f, 46f), (52.4f, 50.6f), (52.4f, 55.6f), (64f, 56.2f), (64f, 58f), (68f, 58f), (86f, 60f), (86f, 66.6f)];

    /// <summary>Across the tram square, in at the hardware shop's front and out of its back, to the park's gate.</summary>
    public static readonly (float X, float Z)[] SquareByShop = [(86f, 71f), (76f, 80f), (76f, 95f), (87f, 100f), (87f, 104f), (87.4f, 112f), (85f, 112.4f), (85f, 115f), (95f, 118f), (100f, 118f), (102f, 122f)];

    /// <summary>The other way: straight across the square and round the van.</summary>
    public static readonly (float X, float Z)[] SquareByStreet = [(86f, 71f), (93.6f, 79f), (93.6f, 99.4f), (102f, 104f), (105.3f, 107f), (105.3f, 114f), (102f, 122f)];

    /// <summary>Through the park by the bandstand to the keeper's gate.</summary>
    public static readonly (float X, float Z)[] Park = [(102f, 127f), (102f, 134f), (91f, 141f), (90.4f, 150f), (80f, 152f), (72f, 160f), (58f, 159f)];

    /// <summary>The lanes, all the way round.</summary>
    public static readonly (float X, float Z)[] Lanes = [(54f, 159.4f), (36f, 159.4f), (36f, 139.8f), (12.4f, 139.8f), (13.4f, 128f), (12.2f, 113f)];

    /// <summary>The same, through the café's kitchen.</summary>
    public static readonly (float X, float Z)[] LanesByCafe = [(54f, 159.4f), (41f, 158.6f), (41f, 154f), (45f, 152.6f), (45f, 148.5f), (41.4f, 147.6f), (42f, 142.6f), (42f, 140f), (12.4f, 139.8f), (13.4f, 128f), (12.2f, 113f)];

    /// <summary>In at the fire door, up both stairs and across the office, to the helipad.</summary>
    public static readonly (float X, float Z)[] Building =
    [
        (12.2f, 110f), (6.2f, 102f), (6.2f, 98.3f),
        (5f, 98f), (5f, 93.2f), (7.4f, 93.2f), (7.4f, 98.3f), (5f, 98.3f), (5f, 93.2f), (7.4f, 93.2f), (7.4f, 98.3f), (6.2f, 98.4f),
        (6.2f, 102f), (20.2f, 102f), (20.2f, 98.4f),
        (19f, 98f), (19f, 93.2f), (21.4f, 93.2f), (21.4f, 98.3f), (19f, 98.3f), (19f, 93.2f), (21.4f, 93.2f), (21.4f, 98.3f), (20.2f, 98.4f),
        (20.2f, 103f), (11f, 106f),
    ];

    /// <summary>The level.</summary>
    public static Level Build() => Bays.BuildRig(Streets.Bay, RigTime.Day, -1, []);

    /// <summary>A fresh sim at the start.</summary>
    public static GameSim NewSim(Difficulty? difficulty = null) => Bays.NewSim(Build(), Streets.Bay, difficulty ?? Difficulty.SecretAgent);
}
