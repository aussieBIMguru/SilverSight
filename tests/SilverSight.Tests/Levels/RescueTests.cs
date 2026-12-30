using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Levels;

/// <summary>RESCUE (R58): that it is one place, that it is ESCAPE's castle, and that you can get through it.</summary>
public sealed class RescueTests
{
    private static readonly LevelDef Def = Rescue.Build(out IReadOnlyList<string> _), Before = Escape.Build(out IReadOnlyList<string> _);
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
        Rescue.Build(out IReadOnlyList<string> problems);
        Assert.Empty(problems);
        Assert.Empty(World.Problems);
        Assert.NotNull(World.FindPad(Rescue.StartPad));
    }

    /// <summary>Nobody stands, waits or lands inside a thing. Those at the table are sat on their chairs, and Eaglet on the snowmobile.</summary>
    [Fact]
    public void NobodyIsPutInsideAThing()
    {
        IEnumerable<(string Id, Vector3 At)> places = [.. Def.Figures.Where(figure => !figure.Clip.StartsWith("sit", StringComparison.Ordinal)).Select(figure => (figure.Id, figure.Position)), .. Def.Pads.Where(pad => pad.Id != Rescue.StartPad).Select(pad => (pad.Id, pad.Position))];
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
    [InlineData(Rescue.Corridor, Rescue.Lobby)]
    [InlineData(Rescue.Lobby, Rescue.Court)]
    [InlineData(Rescue.Court, Rescue.Stables)]
    [InlineData(Rescue.Court, Rescue.Woodshed)]
    [InlineData(Rescue.Court, Rescue.TowerTop)]
    [InlineData(Rescue.TowerTop, Escape.Gantry)]
    [InlineData(Escape.Gantry, Rescue.KeepTurn)]
    [InlineData(Rescue.KeepTurn, Rescue.Nest)]
    [InlineData(Rescue.Nest, Rescue.Landing)]
    [InlineData(Rescue.Landing, Rescue.Trophies)]
    [InlineData(Rescue.Trophies, Rescue.Library)]
    [InlineData(Rescue.Library, Rescue.WestGallery)]
    [InlineData(Rescue.WestGallery, Rescue.Quarters)]
    public void ThereIsAWayThrough(string from, string to) => Assert.True(CanWalk(from, to), $"no way from {from} to {to}");

    /// <summary>The council's door is behind you, the one over the cells takes a pick, and the last two wait for Eaglet and for the witnesses.</summary>
    [Fact]
    public void WhatIsShut_IsShut()
    {
        foreach (Vector2 at in (Vector2[])[Rescue.ChamberDoor, Escape.GantryIn, Rescue.ParapetOut, Rescue.QuartersDoor, .. Escape.CellDoors])
        {
            Portal door = World.Portals.Where(portal => portal.Def.Door is not null).MinBy(portal => Vector2.Distance((portal.Def.A + portal.Def.B) / 2f, at))!;
            Assert.True(Vector2.Distance((door.Def.A + door.Def.B) / 2f, at) < 0.3f, $"no door at {at}");
            Assert.True(door.Def.Door!.Locked, $"the door at {at} is not locked");
        }
    }

    /// <summary>What is only here takes up nobody else's room: every room of ESCAPE's could stand where it does, and so could every one of these.</summary>
    [Fact]
    public void ItsOwnRooms_DoNotOverlapEscapes()
    {
        HashSet<string> shared = [.. Def.Rooms.Select(room => room.Id).Intersect(Before.Rooms.Select(room => room.Id))];
        Assert.Contains(Escape.Gantry, shared);
        Assert.Contains(Escape.WallEast, shared);

        // The air is there to be shot through, and goes nowhere else: it may lie over the walls' own.
        (RoomDef Room, float Top)[] ours = [.. Def.Rooms.Where(room => !shared.Contains(room.Id) && !room.Id.StartsWith("air.", StringComparison.Ordinal) && !room.Id.StartsWith("out.", StringComparison.Ordinal)).Select(room => (room, room.CeilingY))];
        foreach ((RoomDef room, float top) in ours)
        {
            foreach (RoomDef other in Before.Rooms.Where(other => !shared.Contains(other.Id)))
            {
                bool apart = MaxX(room) <= MinX(other) + 0.01f || MaxX(other) <= MinX(room) + 0.01f || MaxZ(room) <= MinZ(other) + 0.01f || MaxZ(other) <= MinZ(room) + 0.01f || top <= other.FloorY + 0.01f || other.CeilingY <= room.FloorY + 0.01f;
                Assert.True(apart, $"{room.Id} is where ESCAPE has {other.Id}");
            }
        }

        static float MinX(RoomDef room) => room.Outline.Min(point => point.X);
        static float MaxX(RoomDef room) => room.Outline.Max(point => point.X);
        static float MinZ(RoomDef room) => room.Outline.Min(point => point.Y);
        static float MaxZ(RoomDef room) => room.Outline.Max(point => point.Y);
    }

    /// <summary>The rooms both missions have are the same rooms, but for how clear the air in them is.</summary>
    [Fact]
    public void TheRoomsTheyShare_AreTheSame()
    {
        foreach (RoomDef room in Def.Rooms)
        {
            if (Before.Rooms.FirstOrDefault(other => other.Id == room.Id) is RoomDef other)
            {
                Assert.Equal(other.Outline, room.Outline);
                Assert.Equal((other.FloorY, other.CeilingY, other.Look), (room.FloorY, room.CeilingY, room.Look));
            }
        }
    }
}
