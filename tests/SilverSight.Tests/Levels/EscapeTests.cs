using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>ESCAPE (R54): that it is one place, and that you can get through it.</summary>
public sealed class EscapeTests
{
    private static readonly LevelDef Def = Escape.Build(out IReadOnlyList<string> _);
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
        Escape.Build(out IReadOnlyList<string> problems);
        Assert.Empty(problems);
        Assert.Empty(World.Problems);
        Assert.NotNull(World.FindPad(Escape.StartPad));
    }

    /// <summary>Nobody stands, waits or lands inside a thing.</summary>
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

    /// <summary>The whole way, in the order it is played.</summary>
    [Theory]
    [InlineData(Escape.Wash, Escape.KitchenYard)]
    [InlineData(Escape.Wash, Escape.WallNorth)]
    [InlineData(Escape.WallNorth, Escape.WallEast)]
    [InlineData(Escape.WallEast, Escape.WallSouth)]
    [InlineData(Escape.WallSouth, Escape.GuardRoom)]
    [InlineData(Escape.GuardRoom, Escape.Hall)]
    [InlineData(Escape.Hall, Escape.MapRoom)]
    [InlineData(Escape.MapRoom, Escape.Chapel)]
    [InlineData(Escape.Chapel, Escape.Drying)]
    [InlineData(Escape.Drying, Escape.Store)]
    [InlineData(Escape.Drying, Escape.Shed)]
    [InlineData(Escape.Forecourt, Escape.Road)]
    public void ThereIsAWayThrough(string from, string to) => Assert.True(CanWalk(from, to), $"no way from {from} to {to}");

    /// <summary>Until the doors are let go nobody gets out of the block, and until the override nobody gets out of the shed.</summary>
    [Fact]
    public void WhatIsShut_IsShut()
    {
        foreach (Vector2 at in (Vector2[])[.. Escape.CellDoors, Escape.GarageDoor])
        {
            Portal door = World.Portals.Where(portal => portal.Def.Door is not null).MinBy(portal => Vector2.Distance((portal.Def.A + portal.Def.B) / 2f, at))!;
            Assert.True(Vector2.Distance((door.Def.A + door.Def.B) / 2f, at) < 0.3f, $"no door at {at}");
            Assert.True(door.Def.Door!.Locked, $"the door at {at} is not locked");
        }
    }
}
