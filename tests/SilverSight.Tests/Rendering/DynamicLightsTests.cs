using SilverSight.Engine.Rendering;
using SilverSight.Game.Rendering;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using N = System.Numerics;

namespace SilverSight.Tests.Rendering;

/// <summary>Which live lights are handed to each room, and how a flash burns out.</summary>
public sealed class DynamicLightsTests
{
    private static readonly DoorDef Door = new(DoorKind.Slide, "door");

    [Fact]
    public void Flash_LightsItsRoom_FadesAndGoesOut()
    {
        Level level = TestLevels.OneRoom();
        LevelState state = new(level);
        DynamicLights lights = new();
        ShaderLight[] into = new ShaderLight[4];

        lights.AddFlash(level, state, new N.Vector3(5f, 1.5f, 5f), 7f);
        Assert.Equal(1, lights.Gather(level, 0.0, 0, into));
        float atStart = into[0].Colour.X;
        Assert.Equal(ShaderLight.PointCone, into[0].ConeCosine);
        Assert.Equal(7f, into[0].Range);

        lights.Update(DynamicLights.FlashSeconds / 2f);
        lights.Gather(level, 0.0, 0, into);
        Assert.InRange(into[0].Colour.X, atStart * 0.4f, atStart * 0.6f);

        lights.Update(DynamicLights.FlashSeconds);
        Assert.Equal(0, lights.Gather(level, 0.0, 0, into));
        Assert.Equal(0, lights.FlashCount);
    }

    [Fact]
    public void Flash_ReachesThroughAnOpenDoor_ButNotAShutOne()
    {
        Level level = TestLevels.TwoRooms(Door);
        ShaderLight[] into = new ShaderLight[4];
        int east = level.RoomIndex("east"), west = level.RoomIndex("west");
        N.Vector3 inWest = new(-1f, 1.5f, 3f);

        LevelState shut = new(level);
        DynamicLights behindDoor = new();
        behindDoor.AddFlash(level, shut, inWest, 8f);
        Assert.Equal(1, behindDoor.Gather(level, 0.0, west, into));
        Assert.Equal(0, behindDoor.Gather(level, 0.0, east, into));

        LevelState open = new(level);
        open.DoorOpen[0] = 1f;
        DynamicLights throughDoor = new();
        throughDoor.AddFlash(level, open, inWest, 8f);
        Assert.Equal(1, throughDoor.Gather(level, 0.0, east, into));
    }

    [Fact]
    public void Flash_OutsideTheLevel_IsDropped()
    {
        Level level = TestLevels.OneRoom();
        DynamicLights lights = new();

        lights.AddFlash(level, new LevelState(level), new N.Vector3(50f, 1f, 50f), 7f);

        Assert.Equal(0, lights.FlashCount);
    }

    [Fact]
    public void MovingLight_IsHandedOnlyToTheRoomsItReaches()
    {
        LevelBuilder b = new("two");
        b.Box("west", -6f, 0f, 0f, 6f, 0f, 3f, TestLevels.Look);
        b.Box("east", 0.3f, 0f, 6.3f, 6f, 0f, 3f, TestLevels.Look);
        b.Doorway("west", "east", new N.Vector2(0f, 3f), 1.2f, 2.1f, TestLevels.Look, Door);
        b.MovingLight(new MovingLightDef { Id = "beacon", Room = "west", Position = new N.Vector3(-3f, 2.5f, 3f), Kind = MovingLightKind.Spin });
        Level level = TestLevels.Built(b);
        DynamicLights lights = new();
        ShaderLight[] into = new ShaderLight[4];

        Assert.Equal(1, lights.Gather(level, 0.0, level.RoomIndex("west"), into));
        Assert.Equal(0, lights.Gather(level, 0.0, level.RoomIndex("east"), into));
    }

    [Fact]
    public void Gather_NeverOverfillsTheBuffer_AndFlashesComeFirst()
    {
        Level level = TestLevels.OneRoom(b =>
        {
            for (int i = 0; i < 6; i++)
            {
                b.MovingLight(new MovingLightDef { Id = $"m{i}", Room = "room", Position = new N.Vector3(5f, 2.5f, 5f) });
            }
        });
        DynamicLights lights = new();
        lights.AddFlash(level, new LevelState(level), new N.Vector3(5f, 1.5f, 5f), 7f);
        ShaderLight[] into = new ShaderLight[WorldEffect.MaxLights];

        int count = lights.Gather(level, 0.0, 0, into);

        Assert.Equal(WorldEffect.MaxLights, count);
        Assert.Equal(ShaderLight.PointCone, into[0].ConeCosine);
        Assert.NotEqual(ShaderLight.PointCone, into[1].ConeCosine);
    }
}
