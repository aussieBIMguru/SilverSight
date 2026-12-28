using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>MANSION (R49): that it is one place, and that you can get about in it.</summary>
public sealed class MansionTests
{
    private static readonly LevelDef Def = Mansion.Build(out IReadOnlyList<string> _);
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
        Mansion.Build(out IReadOnlyList<string> problems);
        Assert.Empty(problems);
        Assert.NotNull(World.FindPad(Mansion.StartPad));
        Assert.All(Mansion.Wired.Concat(Mansion.ScentGround), room => Assert.True(World.RoomIndex(room) >= 0, room));
    }

    /// <summary>The whole way in the order it is played. The two climbs are ladders, which only the player uses.</summary>
    [Theory]
    [InlineData(Mansion.Rise, Mansion.GardenSouth)]
    [InlineData(Mansion.GardenSouth, Mansion.GardenNorthWest)]
    [InlineData(Mansion.Ledge, Mansion.Attic)]
    [InlineData(Mansion.Attic, Mansion.UpperNorth)]
    [InlineData(Mansion.UpperNorth, Mansion.Security)]
    [InlineData(Mansion.UpperNorth, Mansion.Master)]
    [InlineData(Mansion.Security, Mansion.Foyer)]
    [InlineData(Mansion.Foyer, Mansion.Study)]
    [InlineData(Mansion.Study, Mansion.Cellar)]
    [InlineData(Mansion.Cellar, Mansion.TableRoom)]
    [InlineData(Mansion.TableRoom, Mansion.WayBelow)]
    public void ThereIsAWayThrough(string from, string to) => Assert.True(CanWalk(from, to), $"no way from {from} to {to}");

    [Fact]
    public void TheClimbsReachFromTheGardenToTheAttic()
    {
        LadderDef trellis = Def.Ladders.Single(ladder => ladder.Id == "trellis"), ivy = Def.Ladders.Single(ladder => ladder.Id == "ivy");
        Assert.Equal((Mansion.GroundY, Mansion.LeadsY), (trellis.BottomY, trellis.TopY));
        Assert.Equal((Mansion.LeadsY, Mansion.AtticY), (ivy.BottomY, ivy.TopY));
    }

    /// <summary>The first thing you do is pick off marksmen: each of their places has to be in plain sight from the rise.</summary>
    [Theory]
    [InlineData(Mansion.RoofWest)]
    [InlineData(Mansion.RoofEast)]
    [InlineData(Mansion.Balcony)]
    [InlineData(Mansion.Leads)]
    [InlineData(Mansion.Folly)]
    [InlineData(Mansion.Hide)]
    public void EveryMarksmansPlace_IsInSightFromTheRise(string post)
    {
        LevelState state = new(World);
        Vector3 head = MiddleOf(post) + Vector3.UnitY * 1.5f;
        int rise = World.RoomIndex(Mansion.Rise);
        bool seen = Enumerable.Range(0, 33).Any(i => World.HasLineOfSight(state, new Vector3(6f + i, Mansion.RiseY + 1.7f, 93f), head, rise));
        Assert.True(seen, $"{post} can't be seen from anywhere along the front of the rise");
    }
}
