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
    public void CameraOutsideTheLevel_ShowsEverything()
    {
        Level level = TestLevels.TwoRooms();
        PortalView view = new();

        view.Flood(level, null, new Vector3(0f, 50f, 0f), -1, ViewProjection(new Vector3(0f, 50f, 0f), 0f, -1.5f));

        Assert.Equal(level.Rooms.Count, view.Visible.Count);
    }
}
