using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Tests.World;

public sealed class RayCastTests
{
    private static readonly Vector3 East = Vector3.UnitX;

    [Fact]
    public void Ray_HitsTheFarWall_ThroughAnOpenDoorway()
    {
        Level level = TestLevels.TwoRooms();

        bool found = level.RayCast(null, new Vector3(-3f, 1f, 3f), East, 50f, -1, out RayHit hit);

        Assert.True(found);
        Assert.Equal(RayHitKind.Wall, hit.Kind);
        Assert.Equal(level.RoomIndex("east"), hit.Room);
        Assert.Equal(9.3f, hit.Distance, 3);
        Assert.Equal(-Vector3.UnitX, hit.Normal);
    }

    [Fact]
    public void Ray_HitsTheWallBesideTheDoorway()
    {
        Level level = TestLevels.TwoRooms();

        Assert.True(level.RayCast(null, new Vector3(-3f, 1f, 1f), East, 50f, -1, out RayHit hit));

        Assert.Equal(RayHitKind.Wall, hit.Kind);
        Assert.Equal(level.RoomIndex("west"), hit.Room);
        Assert.Equal(3f, hit.Distance, 3);
    }

    [Fact]
    public void Ray_HitsTheLintelAboveTheDoorway()
    {
        Level level = TestLevels.TwoRooms();

        Assert.True(level.RayCast(null, new Vector3(-3f, 2.5f, 3f), East, 50f, -1, out RayHit hit));

        Assert.Equal(3f, hit.Distance, 3);
        Assert.Equal(level.RoomIndex("west"), hit.Room);
    }

    [Fact]
    public void Ray_StopsAtAShutDoor_AndPassesAnOpenOne()
    {
        Level level = TestLevels.TwoRooms(new DoorDef(DoorKind.Slide, "door"));
        LevelState state = new(level);
        Vector3 origin = new(-3f, 1f, 3f);

        Assert.True(level.RayCast(state, origin, East, 50f, -1, out RayHit shut));
        Assert.Equal(RayHitKind.Door, shut.Kind);
        Assert.Equal(3.15f, shut.Distance, 3);
        Assert.False(level.HasLineOfSight(state, origin, new Vector3(3f, 1f, 3f)));

        state.DoorOpen[0] = 1f;
        Assert.True(level.RayCast(state, origin, East, 50f, -1, out RayHit open));
        Assert.Equal(RayHitKind.Wall, open.Kind);
        Assert.Equal(9.3f, open.Distance, 3);
        Assert.True(level.HasLineOfSight(state, origin, new Vector3(3f, 1f, 3f)));
    }

    [Fact]
    public void Ray_HitsFloorAndCeiling()
    {
        Level level = TestLevels.OneRoom();
        Vector3 origin = new(5f, 1f, 5f);

        Assert.True(level.RayCast(null, origin, -Vector3.UnitY, 50f, -1, out RayHit floor));
        Assert.Equal(RayHitKind.Floor, floor.Kind);
        Assert.Equal(1f, floor.Distance, 4);

        Assert.True(level.RayCast(null, origin, Vector3.UnitY, 50f, -1, out RayHit ceiling));
        Assert.Equal(RayHitKind.Ceiling, ceiling.Kind);
        Assert.Equal(2f, ceiling.Distance, 4);
    }

    [Fact]
    public void Ray_HitsASlopedFloorWhereItReallyIs()
    {
        // Rises 0.5 m per metre going east from x = 0.
        Level level = TestLevels.OneRoom(change: r => r with { FloorGradient = new Vector2(0.5f, 0f), CeilingY = 9f });

        Assert.True(level.RayCast(null, new Vector3(1f, 2f, 5f), East, 50f, -1, out RayHit hit));

        Assert.Equal(RayHitKind.Floor, hit.Kind);
        Assert.Equal(4f, hit.Point.X, 3);
        Assert.Equal(2f, hit.Point.Y, 3);
    }

    [Fact]
    public void Ray_HitsTheNearestProp_NotTheFirstListed()
    {
        Level level = TestLevels.OneRoom(b =>
        {
            b.Prop("far", "room", new Vector3(7f, 0f, 4f), new Vector3(8f, 2f, 6f), "crate");
            b.Prop("near", "room", new Vector3(4f, 0f, 4f), new Vector3(5f, 2f, 6f), "crate");
        });

        Assert.True(level.RayCast(null, new Vector3(1f, 1f, 5f), East, 50f, -1, out RayHit hit));

        Assert.Equal(RayHitKind.Prop, hit.Kind);
        Assert.Equal("near", level.Props[hit.Index].Def.Id);
        Assert.Equal(3f, hit.Distance, 4);
        Assert.Equal(-Vector3.UnitX, hit.Normal);
    }

    [Fact]
    public void Ray_LeavesOverARail_AndIntoOpenSky()
    {
        Level level = TestLevels.OneRoom(change: r => r with { OpenSky = true, RailEdges = [LevelBuilder.East] });
        Vector3 origin = new(5f, 1f, 5f);

        Assert.False(level.RayCast(null, origin, East, 500f, -1, out _));
        Assert.False(level.RayCast(null, origin, Vector3.UnitY, 500f, -1, out _));

        // The west side is a wall 3 m high: hit below its top, missed above it.
        Assert.True(level.RayCast(null, origin, -East, 500f, -1, out _));
        Assert.False(level.RayCast(null, new Vector3(5f, 4f, 5f), -East, 500f, -1, out _));
    }

    [Fact]
    public void Ray_RespectsItsLength()
    {
        Level level = TestLevels.OneRoom();

        Assert.False(level.RayCast(null, new Vector3(1f, 1f, 5f), East, 8.9f, -1, out _));
        Assert.True(level.RayCast(null, new Vector3(1f, 1f, 5f), East, 9.1f, -1, out _));
    }

    [Fact]
    public void Ray_FromOutsideEveryRoom_HitsNothing()
    {
        Level level = TestLevels.OneRoom();

        Assert.False(level.RayCast(null, new Vector3(50f, 1f, 5f), East, 10f, -1, out _));
    }
}
