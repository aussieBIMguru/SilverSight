using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.World;

public sealed class MovingLightsTests
{
    private static readonly MovingLightDef Searchlight = new()
    {
        Id = "s",
        Room = "room",
        Position = new Vector3(5f, 2.9f, 5f),
        Kind = MovingLightKind.Sweep,
        YawDegrees = 0f,
        PitchDegrees = -45f,
        SweepDegrees = 90f,
        ConeDegrees = 30f,
        Range = 12f,
        PeriodSeconds = 8f,
    };

    private static float Brightness(Vector3 light) => light.X + light.Y + light.Z;

    [Fact]
    public void Sweep_SwingsEitherSideOfItsHeading_AndComesBack()
    {
        Vector3 middle = MovingLights.BeamAt(Searchlight, 0.0).Direction;
        Vector3 left = MovingLights.BeamAt(Searchlight, 2.0).Direction;
        Vector3 right = MovingLights.BeamAt(Searchlight, 6.0).Direction;
        Vector3 again = MovingLights.BeamAt(Searchlight, 8.0).Direction;

        // Heading 0 faces −Z; a quarter of the way through it is 45° to the left (towards −X).
        Assert.Equal(0f, middle.X, 4);
        Assert.True(middle.Z < 0f && middle.Y < 0f);
        Assert.Equal(left.X, -right.X, 4);
        Assert.True(left.X < -0.4f);
        Assert.Equal(middle.X, again.X, 3);
        Assert.Equal(1f, left.Length(), 4);
    }

    [Fact]
    public void Spin_GoesAllTheWayRound()
    {
        MovingLightDef beacon = Searchlight with { Kind = MovingLightKind.Spin, PitchDegrees = 0f, PeriodSeconds = 2f };

        Vector3 start = MovingLights.BeamAt(beacon, 0.0).Direction;
        Vector3 half = MovingLights.BeamAt(beacon, 1.0).Direction;
        Vector3 whole = MovingLights.BeamAt(beacon, 2.0).Direction;

        Assert.Equal(-1f, start.Z, 4);
        Assert.Equal(1f, half.Z, 4);
        Assert.Equal(-1f, whole.Z, 3);
    }

    [Fact]
    public void Strength_IsFullInTheMiddle_FadesWithDistance_AndStopsAtTheConesEdge()
    {
        LightBeam beam = new(Vector3.Zero, -Vector3.UnitZ, Vector3.One, Range: 10f, ConeCosine: MathF.Cos(15f * MathF.PI / 180f));

        float near = MovingLights.Strength(beam, new Vector3(0f, 0f, -2f));
        float far = MovingLights.Strength(beam, new Vector3(0f, 0f, -8f));
        float justInside = MovingLights.Strength(beam, new Vector3(MathF.Tan(14f * MathF.PI / 180f) * 2f, 0f, -2f));
        float outside = MovingLights.Strength(beam, new Vector3(MathF.Tan(16f * MathF.PI / 180f) * 2f, 0f, -2f));

        Assert.Equal(0.64f, near, 3);
        Assert.Equal(0.04f, far, 3);
        Assert.InRange(justInside, 0.001f, near * 0.5f);
        Assert.Equal(0f, outside);
        Assert.Equal(0f, MovingLights.Strength(beam, new Vector3(0f, 0f, 2f)));
        Assert.Equal(0f, MovingLights.Strength(beam, new Vector3(0f, 0f, -11f)));
    }

    [Fact]
    public void Beam_LightsWhatItPointsAt_ButNotBehindACrate()
    {
        // At time 0 it points north and 45° down, so it strikes the floor 2.9 m north of the lamp.
        static Level Build(bool withCrate) => TestLevels.OneRoom(b =>
        {
            b.MovingLight(Searchlight);
            if (withCrate)
            {
                b.Prop("crate", "room", new Vector3(4f, 1.2f, 2.8f), new Vector3(6f, 2.2f, 3.8f), "crate");
            }
        });

        Vector3 target = new(5f, 0f, 2.1f);

        Assert.True(Brightness(MovingLights.LightAt(Build(false), 0.0, target, 0)) > 0.5f);
        Assert.Equal(0f, Brightness(MovingLights.LightAt(Build(true), 0.0, target, 0)));

        // A quarter of a sweep later it has swung away.
        Assert.Equal(0f, Brightness(MovingLights.LightAt(Build(false), 2.0, target, 0)));
    }

    [Fact]
    public void Beam_ReachesThroughAnOpenDoorway_ButNeverThroughADoor()
    {
        static Level Build(DoorDef? door)
        {
            LevelBuilder b = new("reach");
            b.Box("west", -6f, 0f, 0f, 6f, 0f, 3f, TestLevels.Look);
            b.Box("east", 0.3f, 0f, 6.3f, 6f, 0f, 3f, TestLevels.Look);
            b.Doorway("west", "east", new Vector2(0f, 3f), 1.2f, 2.1f, TestLevels.Look, door);
            b.MovingLight(Searchlight with { Room = "west", Position = new Vector3(-3f, 1.5f, 3f), YawDegrees = -90f, PitchDegrees = 0f, SweepDegrees = 0f });
            return TestLevels.Built(b);
        }

        Level open = Build(null);
        Assert.Contains(open.RoomIndex("east"), open.MovingLights[0].Reaches);
        Assert.True(Brightness(MovingLights.LightAt(open, 0.0, new Vector3(3f, 1.5f, 3f), open.RoomIndex("east"))) > 0.1f);

        Level doored = Build(new DoorDef(DoorKind.Slide, "door", StartsOpen: true));
        Assert.DoesNotContain(doored.RoomIndex("east"), doored.MovingLights[0].Reaches);
        Assert.Equal(0f, Brightness(MovingLights.LightAt(doored, 0.0, new Vector3(3f, 1.5f, 3f), doored.RoomIndex("east"))));
    }

    [Fact]
    public void TheRigsSearchlight_CrossesTheDeck_AndItsBeaconStaysInTheHall()
    {
        Level rig = Level.Build(HalcyonRig.Build());
        MovingLight searchlight = rig.MovingLights.Single(l => l.Def.Id == "deck.searchlight");
        MovingLight beacon = rig.MovingLights.Single(l => l.Def.Id == "light.beacon");

        Assert.Contains(rig.RoomIndex("deck.5"), searchlight.Reaches);
        Assert.DoesNotContain(rig.RoomIndex("corridor"), searchlight.Reaches);
        Assert.Contains(rig.RoomIndex("light.dark"), beacon.Reaches);
        Assert.DoesNotContain(rig.RoomIndex("deck.4"), beacon.Reaches);

        // Somewhere on the open deck is lit at some moment of the sweep, and not at every moment.
        Vector3 spot = new(24.4f, 0.05f, 4.2f);
        int room = rig.FindRoom(spot);
        float brightest = 0f, dimmest = float.MaxValue;
        for (double t = 0; t < 10; t += 0.25)
        {
            float light = Brightness(MovingLights.LightAt(rig, t, spot, room));
            brightest = MathF.Max(brightest, light);
            dimmest = MathF.Min(dimmest, light);
        }

        Assert.True(brightest > 1f, $"brightest was {brightest}");
        Assert.Equal(0f, dimmest);
    }

    [Fact]
    public void BreakLamp_DarkensTheRoom_TellsTheView_AndOnlyWorksOnce()
    {
        Level level = TestLevels.OneRoom(b =>
        {
            b.Lamp("breakable", "room", new Vector3(3f, 2.8f, 5f), Vector3.One, 8f);
            b.Lamp("armoured", "room", new Vector3(7f, 2.8f, 5f), Vector3.One, 8f, breakable: false);
        });
        GameSim sim = new(level, new Vector3(5f, 0f, 5f), 0f);
        Vector3 under = new(3f, 0f, 5f);
        float before = Brightness(LightSampler.At(level, sim.State, under, Vector3.UnitY, 0));

        Assert.Equal(0, sim.NearestLitLamp(new Vector3(2f, 1f, 5f)));
        Assert.True(sim.BreakLamp(0));

        SimEvent broken = Assert.Single(sim.Events);
        Assert.Equal((SimEventKind.LampBroken, 0), (broken.Kind, broken.Subject));
        Assert.True(Brightness(LightSampler.At(level, sim.State, under, Vector3.UnitY, 0)) < before * 0.6f);

        Assert.False(sim.BreakLamp(0));
        Assert.False(sim.BreakLamp(1));
        Assert.False(sim.BreakLamp(99));
        Assert.Equal(-1, sim.NearestLitLamp(under));
        Assert.Single(sim.Events);
    }

    [Fact]
    public void Flash_IsReportedAsAnEvent_AndTheClockCountsSeconds()
    {
        GameSim sim = new(TestLevels.OneRoom(), new Vector3(5f, 0f, 5f), 0f);

        sim.Flash(new Vector3(5f, 1.5f, 4f), 7f);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(default, 1f / 60f);
        }

        SimEvent flash = Assert.Single(sim.Events, e => e.Kind == SimEventKind.Flash);
        Assert.Equal(7f, flash.Amount);
        Assert.Equal(1.5, sim.Seconds, 4);
    }
}
