using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>SUBWAY for its tests: the level, the way through it, and a player who looks before stepping on a line.</summary>
internal static class SubwayRun
{
    public const float Step = 1f / 60f;

    public static readonly (float X, float Z)[] StreetToPlatform = [(-0.6f, 25.4f), (1f, 26f), (4.4f, 25.6f), (11.6f, 25.5f), (15.2f, 25.7f), (18.2f, 25f), (18f, 19f), (18f, 9.8f), (19.4f, 9.4f), (19.4f, 6.4f)];

    public static readonly (float X, float Z)[] PlatformToRamp = [(22f, 5.2f), (30f, 5f), (36.6f, 4.4f), (37f, 1f)];

    public static readonly (float X, float Z)[] NorthRun = [(41.2f, 0.9f), (41.2f, -1.8f), (80.8f, -1.8f), (80.8f, 0.8f), (86f, 0.9f)];

    public static readonly (float X, float Z)[] JunctionToMap = [(87f, 4f), (92f, 4.6f), (92f, 7.8f), (95.4f, 8.6f), (96.4f, 10f), (99.4f, 10f), (100.8f, 10.9f), (103f, 10.75f)];

    public static readonly (float X, float Z)[] MapToSwitch = [(105.4f, 10.4f), (106.6f, 9.2f), (109.4f, 9.2f), (109.6f, 10.8f)];

    public static readonly (float X, float Z)[] MapToSouthRamp = [(103f, 11.6f), (99.6f, 12f), (99.4f, 15.6f), (106f, 16.6f), (120.8f, 17f), (121.4f, 19.2f)];

    public static readonly (float X, float Z)[] SouthRun = [(125.2f, 19.2f), (125.2f, 21.6f), (160.8f, 21.6f), (160.8f, 24.4f), (165.4f, 24.5f)];

    public static readonly (float X, float Z)[] LostToTiles = [(170f, 27.6f), (192f, 28.4f), (195.6f, 30.2f), (203f, 31.2f), (205.9f, 32.1f)];

    public static readonly (float X, float Z)[] TilesToBell = [(205f, 32.2f), (205f, 34.6f), (205f, 44.4f), (202.6f, 45.4f), (200.4f, 50f), (195f, 50f), (190f, 50.2f), (187f, 51.8f), (181.1f, 49.2f)];

    public static readonly (float X, float Z)[] BellToQuill = [(181f, 50f), (177f, 50f), (172f, 50f), (165.2f, 50f)];

    public static Level Build() => Bays.BuildRig(Subway.Bay, RigTime.Night, -1, []);

    public static GameSim NewSim(string clearance = "secret") => Bays.NewSim(Build(), Subway.Bay, Difficulty.Find(clearance));

    public static GameSim NewSimAt(string clearance, Vector3 at, float yaw = 0f) => Bays.NewSimAt(Build(), Subway.Bay, Difficulty.Find(clearance), at, yaw);

    /// <summary>Waits off the line until a train has just gone by the stretch between two Xs and there is time enough to cross it.</summary>
    /// <param name="sim">The game.</param>
    /// <param name="line">Which line: 0 for the north, 1 for the south.</param>
    /// <param name="x0">One end of the stretch.</param>
    /// <param name="x1">Its other.</param>
    /// <param name="needed">Seconds wanted on it.</param>
    public static void WaitForGap(GameSim sim, int line, float x0, float x1, float needed)
    {
        TrainDef train = sim.Level.Def.Trains[line];
        for (int i = 0; i < 90 * 60; i++)
        {
            if (MathF.Min(train.SecondsUntil(x0, sim.Seconds, 1f), train.SecondsUntil(x1, sim.Seconds, 1f)) > needed)
            {
                return;
            }

            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Fail($"No gap of {needed} s on the {train.Id} line between {x0} and {x1}.");
    }

    /// <summary>Climbs the ladder up to the signal cabin, steps off, and goes to its switch.</summary>
    public static void ClimbToCabin(GameSim sim, TowerTests.Player player)
    {
        WalkerBot bot = new(sim);
        bot.WalkTo(106.8f, 10.8f, seconds: 12f);
        Assert.True(sim.Player.Position.Y > 3.4f, $"Not up the ladder: {sim.Player.Position} in {bot.Room}.");
        player.Walk((104f, 10f), (99.2f, 10f));
    }
}
