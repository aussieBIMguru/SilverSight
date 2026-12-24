using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Tests.World;

public sealed class LightSamplerTests
{
    private static readonly Vector3 White = Vector3.One;
    private static readonly Vector3 Up = Vector3.UnitY;

    private static float Brightness(Vector3 light) => light.X + light.Y + light.Z;

    private static Level DarkRoomWithLamp(Action<LevelBuilder>? extras = null) => TestLevels.OneRoom(
        b =>
        {
            b.Lamp("lamp", "room", new Vector3(5f, 2.8f, 5f), White, 8f);
            extras?.Invoke(b);
        },
        r => r with { Ambient = new Vector3(0.1f, 0.1f, 0.1f) });

    [Fact]
    public void FarFromAnyLamp_OnlyAmbientIsLeft()
    {
        Level level = TestLevels.OneRoom(
            b => b.Lamp("lamp", "room", new Vector3(1f, 2.8f, 1f), White, 3f),
            r => r with { Ambient = new Vector3(0.1f, 0.2f, 0.3f) });

        Assert.Equal(new Vector3(0.1f, 0.2f, 0.3f), LightSampler.At(level, null, new Vector3(9f, 0f, 9f), Up, 0));
    }

    [Fact]
    public void Light_FadesWithDistance_AndNeedsTheSurfaceToFaceIt()
    {
        Level level = DarkRoomWithLamp();

        float under = Brightness(LightSampler.At(level, null, new Vector3(5f, 0f, 5f), Up, 0));
        float along = Brightness(LightSampler.At(level, null, new Vector3(8f, 0f, 5f), Up, 0));
        float facingAway = Brightness(LightSampler.At(level, null, new Vector3(5f, 0.5f, 5f), -Up, 0));

        Assert.True(under > along && along > 0.31f);
        Assert.Equal(0.3f, facingAway, 3);
    }

    [Fact]
    public void Prop_CastsAShadow()
    {
        Level open = DarkRoomWithLamp();
        Level blocked = DarkRoomWithLamp(b => b.Prop("crate", "room", new Vector3(6f, 0f, 4f), new Vector3(7f, 2f, 6f), "crate"));
        Vector3 behind = new(8.5f, 0f, 5f);

        Assert.True(Brightness(LightSampler.At(open, null, behind, Up, 0)) > 0.32f);
        Assert.Equal(0.3f, Brightness(LightSampler.At(blocked, null, behind, Up, 0)), 3);

        // The top of the crate is lit, and so is the side that faces the lamp.
        Assert.True(Brightness(LightSampler.At(blocked, null, new Vector3(6.5f, 2f, 5f), Up, 0)) > 0.5f);
        Assert.True(Brightness(LightSampler.At(blocked, null, new Vector3(6f, 1f, 5f), -Vector3.UnitX, 0)) > 0.5f);
    }

    [Fact]
    public void Light_SpillsThroughAnOpenDoorway_ButNotThroughADoor()
    {
        static Level Build(DoorDef? door)
        {
            LevelBuilder b = new("spill");
            b.Box("bright", -6f, 0f, 0f, 6f, 0f, 3f, TestLevels.Look);
            b.Box("dark", 0.3f, 0f, 6.3f, 6f, 0f, 3f, TestLevels.Look, r => r with { Ambient = Vector3.Zero });
            b.Doorway("bright", "dark", new Vector2(0f, 3f), 1.2f, 2.1f, TestLevels.Look, door);
            b.Lamp("lamp", "bright", new Vector3(-2f, 2f, 3f), White, 10f);
            return TestLevels.Built(b);
        }

        Level open = Build(null);
        int dark = open.RoomIndex("dark");

        // In line with the doorway the dark room's floor is lit; off to the side the wall shades it.
        Assert.True(Brightness(LightSampler.At(open, null, new Vector3(2f, 0f, 3f), Up, dark)) > 0.1f);
        Assert.Equal(0f, Brightness(LightSampler.At(open, null, new Vector3(2f, 0f, 0.5f), Up, dark)));

        // The same spot behind a door gets nothing, even with the door open: baked light never passes one.
        Level doored = Build(new DoorDef(DoorKind.Slide, "door", StartsOpen: true));
        LevelState state = new(doored);
        Assert.Equal(0f, Brightness(LightSampler.At(doored, state, new Vector3(2f, 0f, 3f), Up, doored.RoomIndex("dark"))));
    }

    [Fact]
    public void BrokenLamp_GivesNoLight()
    {
        Level level = DarkRoomWithLamp();
        LevelState state = new(level);
        Vector3 point = new(5f, 0f, 5f);

        float before = Brightness(LightSampler.At(level, state, point, Up, 0));
        state.LampLit[0] = false;
        float after = Brightness(LightSampler.At(level, state, point, Up, 0));

        Assert.True(before > 0.8f);
        Assert.Equal(0.3f, after, 3);
    }

    [Fact]
    public void Corners_AreLit_NotLostToTheirOwnWalls()
    {
        // A vertex in the corner of the floor sits on two walls at once; its shadow ray must still get away.
        Level level = DarkRoomWithLamp();

        Assert.True(Brightness(LightSampler.At(level, null, new Vector3(0f, 0f, 0f), Up, 0)) > 0.3f);
        Assert.True(Brightness(LightSampler.At(level, null, new Vector3(0f, 3f, 5f), Vector3.UnitX, 0)) > 0.3f);
    }

    [Fact]
    public void Character_GetsAColourAndTheDirectionOfTheStrongestLamp()
    {
        Level level = DarkRoomWithLamp();

        Vector3 light = LightSampler.ForCharacter(level, null, new Vector3(8f, 1.2f, 5f), 0, out Vector3 direction);

        Assert.True(Brightness(light) > 0.5f);
        Assert.True(direction.X < -0.5f && direction.Y > 0.2f);
    }
}
