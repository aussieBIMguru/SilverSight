using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>SIEGE for its tests: the level, and the way through it as points on the floor, a stage at a time.</summary>
internal static class SiegeRun
{
    /// <summary>Roof to the second floor's landing: round the skylight, in at the stair-head's door, down.</summary>
    public static readonly (float X, float Z)[] RoofToSecond = [(10.5f, 1.5f), (10.5f, 14.9f), (8.2f, 14.9f), (1f, 14.9f), (1f, 12.5f)];

    /// <summary>The second floor: reading room, up the first aisle of the card index, round under the windows, and along to the Chief's office.</summary>
    public static readonly (float X, float Z)[] SecondToChief =
    [
        (5f, 12.5f), (5f, 10.3f), (6.6f, 9.2f), (6.6f, 5.5f), (8.8f, 5.5f), (10.8f, 5.5f), (10.8f, 0.9f), (13.3f, 1f), (13.4f, 9f), (15f, 10f), (15f, 12.5f), (25f, 12.5f), (25f, 9.5f),
    ];

    /// <summary>Down from the landing of the second floor to the typing pool's door.</summary>
    public static readonly (float X, float Z)[] SecondToFirst = [(1f, 14.6f), (1f, 17.1f), (8.55f, 17.1f), (8.55f, 12.5f), (5f, 12.5f)];

    /// <summary>The first floor: typing pool, Marsh's room, Hask's old office, and out to the back stair.</summary>
    public static readonly (float X, float Z)[] FirstToBack =
    [
        (5f, 10f), (5.95f, 9.8f), (5.95f, 6.9f), (9f, 6.9f), (9f, 5.5f), (11.4f, 5.5f), (17f, 5.5f), (21f, 5.5f), (23.6f, 5.5f), (23.6f, 9.4f), (25f, 10f), (25f, 12.5f), (20.85f, 12.5f),
    ];

    /// <summary>Down the back stair past the ground floor to the corridor below stairs.</summary>
    public static readonly (float X, float Z)[] BackToBelow = [(20.85f, 17.1f), (28.5f, 17.1f), (28.5f, 14.9f), (21f, 14.9f), (21f, 12.5f)];

    /// <summary>Along to the lobby, down to the stacks' top tier, all round it, down the iron stair and round the floor to the cage.</summary>
    public static readonly (float X, float Z)[] BelowToCage =
    [
        (11.5f, 12.5f), (11.5f, 18.9f), (26.8f, 18.9f), (26.8f, 16.6f), (26.2f, 16f), (26.2f, -0.6f), (3.8f, -0.6f), (3.8f, 16.8f), (1.5f, 17f), (1.5f, 19.2f), (8f, 19.2f), (14.5f, 19.2f),
        (14.5f, 16.5f), (15.5f, 14.4f), (18.8f, 14.4f), (18.9f, 9f), (18.9f, 5.5f), (15f, 5.4f), (15f, 7.8f), (13.4f, 8.3f),
    ];

    /// <summary>Back from the cage the same way to the lift's hatch on the top tier.</summary>
    public static readonly (float X, float Z)[] CageToHatch = [.. BelowToCage.Reverse().Skip(1).Take(14), (26.2f, 2f), (28.9f, 2f)];

    /// <summary>From the post room's hatch through the hall and the public counter to the street.</summary>
    public static readonly (float X, float Z)[] PostToStreet = [(27.6f, 4.4f), (27.6f, 7.4f), (22f, 7.4f), (21.2f, 5.5f), (18.4f, 5.5f), (11f, 5.5f), (8.6f, 5.5f), (8.6f, 2.8f), (5f, 2.4f), (5f, -2f)];

    /// <summary>The level.</summary>
    public static Level Build() => Bays.BuildRig(Siege.Bay, RigTime.Night, -1, []);

    /// <summary>A fresh sim at the start.</summary>
    public static GameSim NewSim(Difficulty? difficulty = null) => Bays.NewSim(Build(), Siege.Bay, difficulty ?? Difficulty.SecretAgent);

    /// <summary>Up the book lift from the stacks' hatch to the post room, crawling in and out of it.</summary>
    public static void UpTheLift(GameSim sim)
    {
        WalkerBot bot = new(sim);
        void To(float x, float z, CommandButtons hold) => Assert.True(bot.WalkTo(x, z, hold, seconds: 15f), $"In the lift, stopped short of ({x}, {z}) at {sim.Player.Position} in {bot.Room}.");
        To(30.9f, 2f, CommandButtons.Crouch);
        To(30.9f, 3.2f, CommandButtons.None);
        To(30.9f, 4.4f, CommandButtons.None);
        To(28.6f, 4.4f, CommandButtons.Crouch);
    }
}
