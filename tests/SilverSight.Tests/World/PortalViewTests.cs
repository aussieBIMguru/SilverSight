using System.Numerics;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;

namespace SilverSight.Tests.World;

public sealed class PortalViewTests
{
    private const float East = -MathF.PI / 2f;
    private const float West = MathF.PI / 2f;

    private static Matrix4x4 ViewProjection(Vector3 eye, float yaw, float pitch = 0f) =>
        Matrix4x4.CreateLookAt(eye, eye + Spectator.Forward(yaw, pitch), Vector3.UnitY) *
        Matrix4x4.CreatePerspectiveFieldOfView(MathF.PI / 3f, 426f / 240f, 0.05f, 400f);

    private static string[] Seen(Level level, LevelState? state, Vector3 eye, float yaw)
    {
        PortalView view = new();
        view.Flood(level, state, eye, level.FindRoom(eye), ViewProjection(eye, yaw));
        return [.. view.Visible.Select(i => level.Rooms[i].Def.Id).Order()];
    }

    [Fact]
    public void LookingThroughADoorway_ShowsTheRoomBeyond()
    {
        Level level = TestLevels.TwoRooms();

        Assert.Equal(["door.west.east", "east", "west"], Seen(level, null, new Vector3(-3f, 1.6f, 3f), East));
    }

    [Fact]
    public void Smoke_IsLookedThroughFromInsideIt_AndPastIt_ButNotFromItsFarSide()
    {
        Level level = TestLevels.TwoRooms();
        LevelState state = new(level);
        int west = level.RoomIndex("west"), between = level.RoomIndex("door.west.east"), east = level.RoomIndex("east");
        Vector3 eye = new(-3f, 1.6f, 3f);
        PortalView view = new();

        // Stood in it: everything else is seen through it.
        state.Smoke[west] = 20f;
        view.Flood(level, state, eye, west, ViewProjection(eye, East));
        Assert.Equal((0f, 20f, 20f), (view.VeilOver(west), view.VeilOver(between), view.VeilOver(east)));

        // Between: only what is past it is veiled.
        state.Smoke[west] = 0f;
        state.Smoke[between] = 12f;
        view.Flood(level, state, eye, west, ViewProjection(eye, East));
        Assert.Equal((0f, 0f, 12f), (view.VeilOver(west), view.VeilOver(between), view.VeilOver(east)));

        // At the far end: nothing on the way to it, and next time nothing is left over.
        state.Smoke[between] = 0f;
        state.Smoke[east] = 9f;
        view.Flood(level, state, eye, west, ViewProjection(eye, East));
        Assert.Equal((0f, 0f, 0f), (view.VeilOver(west), view.VeilOver(between), view.VeilOver(east)));
    }

    [Fact]
    public void LookingAway_ShowsOnlyTheRoomYouAreIn()
    {
        Level level = TestLevels.TwoRooms();

        Assert.Equal(["west"], Seen(level, null, new Vector3(-3f, 1.6f, 3f), West));
    }

    [Fact]
    public void DoorwayOffToTheSide_IsNotSeen()
    {
        Level level = TestLevels.TwoRooms();

        // Hard against the dividing wall and well along from the doorway, looking straight at the wall.
        Assert.Equal(["west"], Seen(level, null, new Vector3(-0.5f, 1.6f, 0.5f), East));
    }

    [Fact]
    public void ShutDoor_HidesWhatIsBehindIt_UntilItStartsToOpen()
    {
        Level level = TestLevels.TwoRooms(new DoorDef(DoorKind.Slide, "door"));
        LevelState state = new(level);
        Vector3 eye = new(-3f, 1.6f, 3f);

        Assert.Equal(["door.west.east.a", "west"], Seen(level, state, eye, East));

        state.DoorOpen[0] = 0.05f;
        Assert.Contains("east", Seen(level, state, eye, East));
    }

    [Fact]
    public void EyeInsideADoorway_SeesBothWays()
    {
        Level level = TestLevels.TwoRooms();

        string[] seen = Seen(level, null, new Vector3(0.15f, 1.6f, 3f), East);

        Assert.Equal(["door.west.east", "east", "west"], seen);
    }

    [Fact]
    public void OpenGrid_ShowsEachRoomOnce_AndFinishes()
    {
        // A 4 × 4 grid of open-sky rooms: many paths lead to every room.
        LevelBuilder b = new("grid");
        for (int x = 0; x < 4; x++)
        {
            for (int z = 0; z < 4; z++)
            {
                b.Box($"g{x}{z}", x * 8f, z * 8f, x * 8f + 8f, z * 8f + 8f, 0f, 3f, TestLevels.Look, r => r with { OpenSky = true });
                if (x > 0) b.Link($"g{x - 1}{z}", $"g{x}{z}");
                if (z > 0) b.Link($"g{x}{z - 1}", $"g{x}{z}");
            }
        }

        Level level = TestLevels.Built(b);
        PortalView view = new();
        Vector3 eye = new(1f, 1.6f, 1f);

        // Looking along the diagonal, towards +X and +Z.
        view.Flood(level, null, eye, level.FindRoom(eye), ViewProjection(eye, -MathF.PI * 0.75f));

        Assert.Equal(view.Visible.Count, view.Visible.Distinct().Count());
        Assert.True(view.Visible.Count >= 10, $"only {view.Visible.Count} rooms seen");
        Assert.True(view.SeesSky);
        Assert.Contains(level.RoomIndex("g33"), view.Visible);
    }

    [Fact]
    public void AShutDoor_HidesTheRoomBeyond_UnlessItHasAVisionPanel_AndYouLookThroughIt()
    {
        // Play-test, 23 Dec 2026: "glass in doors goes opaque when closed and trans when opening".
        DoorDef plain = new(DoorKind.Slide, "door");
        Level solid = TestLevels.TwoRooms(plain), panelled = TestLevels.TwoRooms(plain with { Window = true });
        Vector3 eye = new(-2f, 1.6f, 3f);

        // Standing in front of it at eye height: nothing through a plain door, the east room through a panel.
        Assert.DoesNotContain("east", Seen(solid, new LevelState(solid), eye, East));
        Assert.Contains("east", Seen(panelled, new LevelState(panelled), eye, East));

        // The panel is at head height. Looking down at the foot of the door, it is out of the picture, and
        // so is the room behind it.
        PortalView view = new();
        view.Flood(panelled, new LevelState(panelled), eye, panelled.FindRoom(eye), ViewProjection(eye, East, -1.1f));
        Assert.DoesNotContain(panelled.RoomIndex("east"), view.Visible);

        // What is seen through it is seen through a window no bigger than the panel.
        view.Flood(panelled, new LevelState(panelled), eye, panelled.FindRoom(eye), ViewProjection(eye, East));
        ScreenRect through = view.WindowOf(panelled.RoomIndex("east"));
        Assert.True(through.MaxX - through.MinX < 0.5f && through.MaxY - through.MinY < 0.8f, through.ToString());
    }

    [Fact]
    public void CameraOutsideTheLevel_ShowsEverything()
    {
        Level level = TestLevels.TwoRooms();
        PortalView view = new();

        view.Flood(level, null, new Vector3(0f, 50f, 0f), -1, ViewProjection(new Vector3(0f, 50f, 0f), 0f, -1.5f));

        Assert.Equal(level.Rooms.Count, view.Visible.Count);
    }
}
