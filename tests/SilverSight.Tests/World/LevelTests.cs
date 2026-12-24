using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Tests.World;

public sealed class LevelTests
{
    [Fact]
    public void Doorway_WithoutADoor_MakesOneRoomAndTwoPortals()
    {
        Level level = TestLevels.TwoRooms();

        Assert.Equal(3, level.Rooms.Count);
        Assert.Equal(2, level.Portals.Count);
        Assert.Empty(level.Doors);
    }

    [Fact]
    public void Doorway_WithADoor_PutsItBetweenTwoHalves()
    {
        Level level = TestLevels.TwoRooms(new DoorDef(DoorKind.Slide, "door"));

        Assert.Equal(4, level.Rooms.Count);
        Assert.Equal(3, level.Portals.Count);
        int doorPortal = Assert.Single(level.Doors);
        Portal portal = level.Portals[doorPortal];
        Assert.Equal(0.15f, portal.A.X, 3);
        Assert.Equal(0f, portal.Sill);
        Assert.Equal(2.1f, portal.Head, 3);
    }

    [Fact]
    public void InwardNormals_PointIntoTheRoom_WhicheverWayTheOutlineTurns()
    {
        Vector2[] outline = [new(0, 0), new(4, 0), new(4, 4), new(0, 4)];
        foreach (Vector2[] corners in new[] { outline, [.. outline.Reverse()] })
        {
            LevelBuilder b = new("winding");
            b.Room(new RoomDef { Id = "r", Outline = corners, Look = TestLevels.Look });
            Level level = TestLevels.Built(b);

            Room room = level.Rooms[0];
            Assert.All(room.Edges, edge => Assert.True(Vector2.Dot(room.Centre - edge.A, edge.InwardNormal) > 0f));
            Assert.True(room.ContainsPlan(new Vector2(2, 2)));
            Assert.False(room.ContainsPlan(new Vector2(5, 2)));
        }
    }

    [Fact]
    public void FindRoom_UsesHeight_WhenRoomsSitAboveEachOther()
    {
        LevelBuilder b = new("stacked");
        b.Box("upper", 0f, 0f, 4f, 4f, 0f, 3f, TestLevels.Look);
        b.Box("lower", 0f, 0f, 4f, 4f, -3.4f, -0.4f, TestLevels.Look);
        Level level = TestLevels.Built(b);

        Assert.Equal(level.RoomIndex("upper"), level.FindRoom(new Vector3(2f, 1f, 2f)));
        Assert.Equal(level.RoomIndex("lower"), level.FindRoom(new Vector3(2f, -2f, 2f)));
        Assert.Equal(-1, level.FindRoom(new Vector3(2f, -0.2f, 2f)));
        Assert.Equal(-1, level.FindRoom(new Vector3(9f, 1f, 2f)));
    }

    [Fact]
    public void FindRoom_FollowsTheHintThroughAPortal()
    {
        Level level = TestLevels.TwoRooms();
        int west = level.RoomIndex("west");

        Assert.Equal(level.RoomIndex("door.west.east"), level.FindRoom(new Vector3(0.15f, 1f, 3f), west));
        Assert.Equal(level.RoomIndex("east"), level.FindRoom(new Vector3(3f, 1f, 3f), west));
    }

    [Fact]
    public void Problems_AreListed_NotThrown()
    {
        LevelDef def = new()
        {
            Id = "broken",
            Rooms =
            [
                new RoomDef { Id = "a", Outline = [new(0, 0), new(4, 0), new(4, 4), new(0, 4)], Look = TestLevels.Look },
                new RoomDef { Id = "a", Outline = [new(0, 0), new(4, 0), new(4, 4), new(0, 4)], Look = TestLevels.Look },
                new RoomDef { Id = "dent", Outline = [new(10, 0), new(14, 0), new(12, 1), new(14, 4), new(10, 4)], Look = TestLevels.Look },
            ],
            Portals =
            [
                new PortalDef { Id = "nowhere", RoomA = "a", RoomB = "missing", A = new(4, 1), B = new(4, 2), SillY = 0, HeadY = 2 },
                new PortalDef { Id = "off-edge", RoomA = "a", RoomB = "dent", A = new(6, 1), B = new(6, 2), SillY = 0, HeadY = 2 },
            ],
            Props = [new PropDef("out", "a", new Vector3(3, 0, 3), new Vector3(5, 1, 4), "crate")],
            Pads = [new PadDef("lost", "a", new Vector3(20, 0, 20), 0f)],
        };

        Level level = Level.Build(def);

        Assert.Equal(2, level.Rooms.Count);
        Assert.Empty(level.Portals);
        Assert.Contains(level.Problems, p => p.Contains("Two rooms are called 'a'"));
        Assert.Contains(level.Problems, p => p.Contains("'dent' is not convex"));
        Assert.Contains(level.Problems, p => p.Contains("'nowhere'"));
        Assert.Contains(level.Problems, p => p.Contains("'off-edge'"));
        Assert.Contains(level.Problems, p => p.Contains("'out' sticks out"));
        Assert.Contains(level.Problems, p => p.Contains("'lost'"));
    }

    [Fact]
    public void Link_JoinsRoomsOfDifferentHeights_WithTheSillAtTheHigherFloor()
    {
        LevelBuilder b = new("ledge");
        b.Box("low", 0f, 0f, 4f, 4f, 0f, 3f, TestLevels.Look);
        b.Box("high", 4f, 1f, 8f, 3f, 1.2f, 4f, TestLevels.Look);
        b.Link("low", "high");
        Level level = TestLevels.Built(b);

        Portal portal = Assert.Single(level.Portals);
        Assert.Equal(1.2f, portal.Sill);
        Assert.Equal(3f, portal.Head);
        Assert.Equal(2f, Vector2.Distance(portal.A, portal.B), 3);
    }

    [Fact]
    public void Link_ReportsRoomsThatDoNotTouch()
    {
        LevelBuilder b = new("apart");
        b.Box("a", 0f, 0f, 4f, 4f, 0f, 3f, TestLevels.Look);
        b.Box("b", 5f, 0f, 9f, 4f, 0f, 3f, TestLevels.Look);

        Assert.Equal(0, b.Link("a", "b"));
        Assert.Single(b.Problems);
    }

    [Fact]
    public void Steps_RiseOneAtATime_AndAreLinked()
    {
        LevelBuilder b = new("steps");
        IReadOnlyList<string> steps = b.Steps(
            "s", new Vector2(0, 0), Vector2.UnitY, Vector2.UnitX, width: 2f, count: 4, tread: 0.3f,
            baseY: 0f, rise: 0.2f, ceilingY: 3f, TestLevels.Look);
        Level level = TestLevels.Built(b);

        Assert.Equal(4, steps.Count);
        Assert.Equal(3, level.Portals.Count);
        Assert.Equal(0.8f, level.Rooms[level.RoomIndex("s.4")].Def.FloorY, 4);
        Assert.Equal(0.4f, level.Portals[0].Sill, 4);
    }
}
