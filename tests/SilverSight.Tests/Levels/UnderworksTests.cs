using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;

namespace SilverSight.Tests.Levels;

/// <summary>UNDERWORKS (R50): that it is one place, and that you can get through it.</summary>
public sealed class UnderworksTests
{
    private static readonly LevelDef Def = Underworks.Build(out IReadOnlyList<string> _);
    private static readonly Level World = Level.Build(Def);

    private static Vector3 MiddleOf(string room)
    {
        Room place = World.Rooms[World.RoomIndex(room)];
        return new Vector3(place.Centre.X, place.FloorAt(place.Centre), place.Centre.Y);
    }

    private static bool CanWalk(string from, string to)
    {
        RoutePlanner planner = new(World, new BodyShape(Figures.BodyRadius, GuardTuning.Default.Height, GuardTuning.Default.StepUp));
        return planner.Plan(MiddleOf(from), World.RoomIndex(from), MiddleOf(to), World.RoomIndex(to), new RoutePath());
    }

    [Fact]
    public void NothingWentWrongLayingItOut()
    {
        Underworks.Build(out IReadOnlyList<string> problems);
        Assert.Empty(problems);

        // And everything laid out is where it says it is: a man for the ropes stood outside his room, and never came.
        Assert.Empty(World.Problems);
        Assert.NotNull(World.FindPad(Underworks.StartPad));
        Assert.All(Underworks.Chasms, room => Assert.True(World.RoomIndex(room) >= 0, room));

        // Every room that is very deep is one that kills.
        Assert.Equal(Underworks.Chasms.Order(), Def.Rooms.Where(room => room.FloorY <= Underworks.AbyssY).Select(room => room.Id).Order());
    }

    /// <summary>Nobody stands, waits or lands inside a thing, and no pickup lies in one: a man for the servers' party stood in a crate.</summary>
    [Fact]
    public void NobodyIsPutInsideAThing()
    {
        IEnumerable<(string Id, Vector3 At)> places = [.. Def.Figures.Select(figure => (figure.Id, figure.Position)), .. Def.Pads.Select(pad => (pad.Id, pad.Position))];
        foreach ((string id, Vector3 at) in places)
        {
            foreach (PropDef prop in Def.Props.Where(prop => !prop.Scenery && at.Y + 1.7f > prop.Min.Y && at.Y + 0.35f < prop.Max.Y))
            {
                bool inside = at.X > prop.Min.X - 0.2f && at.X < prop.Max.X + 0.2f && at.Z > prop.Min.Z - 0.2f && at.Z < prop.Max.Z + 0.2f;
                Assert.False(inside, $"{id} at {at} is in {prop.Id}, {prop.Min} to {prop.Max}");
            }
        }
    }

    /// <summary>The whole way, in the order it is played; and back up it, which is how the prisoners go.</summary>
    [Theory]
    [InlineData(Underworks.Landing, Underworks.FirstEast)]
    [InlineData(Underworks.FirstEast, Underworks.FirstShelf)]
    [InlineData(Underworks.FirstEast, Underworks.Growing)]
    [InlineData(Underworks.Growing, Underworks.RavineFar)]
    [InlineData(Underworks.RavineFar, Underworks.Lab)]
    [InlineData(Underworks.Lab, Underworks.Generators)]
    [InlineData(Underworks.Generators, Underworks.GreatFar)]
    [InlineData(Underworks.GreatFar, Underworks.GreatLedge)]
    [InlineData(Underworks.GreatFar, Underworks.Servers)]
    [InlineData(Underworks.Servers, Underworks.ArenaNear)]
    [InlineData(Underworks.ArenaNear, Underworks.Shaft)]
    [InlineData(Underworks.Lab, Underworks.Landing)]
    [InlineData(Underworks.Stores, Underworks.Landing)]
    public void ThereIsAWayThrough(string from, string to) => Assert.True(CanWalk(from, to), $"no way from {from} to {to}");

    [Fact]
    public void NobodyWalksAcrossTheArenasChasm() => Assert.False(CanWalk(Underworks.ArenaNear, Underworks.ArenaFar));

    /// <summary>The first half on foot, doors and all, with nobody in it: from the stair's head to the foot of the slope.</summary>
    [Fact]
    public void APlayerWalksIt()
    {
        GameSim sim = new(World, new Vector3(1.6f, 0f, 2.5f), -MathF.PI / 2f);
        sim.Guards.Frozen = true;
        WalkerBot bot = new(sim);
        (float X, float Z)[] way =
        [
            (5f, 2.5f), (14f, 3f), (28f, 3f), (44f, 8f), (58.3f, 8f), (62.4f, 7f), (71f, 10f), (71f, 14f), (66f, 18f), (58.3f, 18f), (58.3f, 29.5f), (64f, 29.5f), (74f, 27f), (80f, 27f), (97f, 27f), (114f, 27f), (120f, 25.5f),
            (140f, 25.5f), (146f, 29f), (146f, 36f), (146f, 56f), (160f, 66f), (176f, 64.5f), (188f, 62f), (204f, 62f), (204f, 71f), (220f, 71f),
        ];
        foreach ((float x, float z) in way)
        {
            Assert.True(bot.WalkTo(x, z, seconds: 20f), $"stuck in {bot.Room} at {sim.Player.Position} on the way to ({x}, {z})");
        }

        Assert.Equal(Underworks.GreatFar, bot.Room);
        Assert.False(sim.PlayerDead);
    }

    [Fact]
    public void WhoeverStepsOffTheBridge_IsDead()
    {
        GameSim sim = new(World, new Vector3(89f, Underworks.UpperY, 27f), 0f);
        sim.Guards.Frozen = true;
        new WalkerBot(sim).WalkTo(89f, 21f, seconds: 6f);
        for (int i = 0; i < 60 * 6; i++)
        {
            sim.Step(PlayerCommand.Idle, WalkerBot.Step);
        }

        Assert.True(sim.PlayerDead);
        Assert.Contains("IT WAS A LONG WAY DOWN", sim.Messages);
    }
}
