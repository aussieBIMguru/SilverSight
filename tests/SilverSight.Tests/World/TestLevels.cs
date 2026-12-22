using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Tests.World;

/// <summary>Small levels for tests, each built to show one thing.</summary>
internal static class TestLevels
{
    public static readonly RoomLook Look = new("wall", "floor", "ceiling");

    /// <summary>
    /// Two 6 × 6 m rooms, <c>west</c> (x −6..0) and <c>east</c> (x 0.3..6.3), z 0..6, 3 m high, joined by a
    /// 1.2 m wide, 2.1 m high doorway at z = 3 through a 0.3 m wall, with or without a door.
    /// </summary>
    public static Level TwoRooms(DoorDef? door = null)
    {
        LevelBuilder b = new("two-rooms");
        b.Box("west", -6f, 0f, 0f, 6f, 0f, 3f, Look);
        b.Box("east", 0.3f, 0f, 6.3f, 6f, 0f, 3f, Look);
        b.Doorway("west", "east", new Vector2(0f, 3f), 1.2f, 2.1f, Look, door);
        return Built(b);
    }

    /// <summary>One 10 × 10 m room, x and z 0..10, 3 m high, with optional extras.</summary>
    public static Level OneRoom(Action<LevelBuilder>? extras = null, Func<RoomDef, RoomDef>? change = null)
    {
        LevelBuilder b = new("one-room");
        b.Box("room", 0f, 0f, 10f, 10f, 0f, 3f, Look, change);
        extras?.Invoke(b);
        return Built(b);
    }

    /// <summary>Builds the level and fails the test if the builder or the level reports a problem.</summary>
    public static Level Built(LevelBuilder builder)
    {
        Level level = Level.Build(builder.Build());
        Assert.Empty(builder.Problems);
        Assert.Empty(level.Problems);
        return level;
    }
}
