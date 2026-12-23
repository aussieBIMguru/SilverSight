using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Gear;

/// <summary>Cameras, microphones, spotlights and breaker boxes, and what guards make of what you did to them (R7 P3 and P4).</summary>
public sealed class WatchingEyesTests
{
    private static readonly PlayerCommand HoldUse = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
    private static readonly Vector3 CameraAt = new(0.2f, 3f, 5f);

    /// <summary>A camera high on the hall's west wall looking east, fixed unless a test lets it sweep, and a breaker box that powers it.</summary>
    private static Level Watched(Vector3? ambient = null, float sweep = 0f, Action<LevelBuilder>? extras = null) => Hall(b =>
    {
        b.Device(new DeviceDef { Id = "camera", Room = "hall", Position = CameraAt, Kind = DeviceKind.Camera, YawDegrees = -90f, SweepDegrees = sweep, RangeMetres = 14f });
        b.Device(new DeviceDef { Id = "breaker", Room = "hall", Position = new Vector3(20f, 1.3f, 9.97f), Kind = DeviceKind.BreakerBox, Links = ["camera", "spot"] });
        extras?.Invoke(b);
    }, ambient);

    [Fact]
    public void ACamera_ThatSeesYouForMostOfASecond_RaisesTheAlarm()
    {
        GameSim sim = Start(Watched(), new Vector3(8f, 0f, 5f));

        float seconds = RunUntil(sim, () => sim.Guards.AlarmOn, 5f);

        Assert.InRange(seconds, Devices.CameraSeconds - 0.05f, Devices.CameraSeconds + 0.15f);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.CameraAlarm);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.AlarmRaised);
    }

    [Theory]
    [InlineData(8f, 9.6f, "off to one side of what it sees")]
    [InlineData(16f, 5f, "beyond its range")]
    public void ACamera_DoesNotSeeYou_OutsideItsConeOrItsRange(float x, float z, string why)
    {
        GameSim sim = Start(Watched(), new Vector3(x, 0f, z));

        Run(sim, 4f);

        Assert.False(sim.Guards.AlarmOn, why);
        Assert.Equal(0f, sim.Devices.Status[0].Seen);
    }

    [Fact]
    public void InTheDark_ACameraSeesHalfAsFar()
    {
        GameSim sim = Start(Watched(Dark), new Vector3(10f, 0f, 5f));
        Run(sim, 4f);
        Assert.False(sim.Guards.AlarmOn);

        GameSim close = Start(Watched(Dark), new Vector3(5f, 0f, 5f));
        Assert.True(RunUntil(close, () => close.Guards.AlarmOn, 4f) > 0f);
    }

    [Fact]
    public void AGlimpse_IsForgotten()
    {
        // A tall screen between the camera and the south side of the hall.
        GameSim sim = Start(Watched(extras: b => b.Prop("screen", "hall", new Vector3(2f, 0f, 6.2f), new Vector3(6f, 3.6f, 6.6f), "crate_wood")), new Vector3(8f, 0f, 5f));
        Run(sim, 0.25f);
        Assert.InRange(sim.Devices.Status[0].Seen, 0.2f, 0.35f);

        // Dash south, behind the screen, and wait.
        sim.Step(new PlayerCommand(Vector2.Zero, MathF.PI / 2f, 0f, CommandButtons.None), Step);
        Run(sim, 0.6f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None));
        Assert.True(sim.Player.Position.Z > 6.8f);
        Run(sim, 3f);

        Assert.Equal(0f, sim.Devices.Status[0].Seen);
        Assert.False(sim.Guards.AlarmOn);
    }

    [Fact]
    public void ACamera_SwingsToAndFroAboutItsMiddle()
    {
        DeviceDef camera = new() { Id = "c", Room = "hall", Position = CameraAt, Kind = DeviceKind.Camera, YawDegrees = 30f, SweepDegrees = 80f, PeriodSeconds = 8f };
        float toRadians = MathF.PI / 180f;

        Assert.Equal(30f * toRadians, Devices.CameraYaw(camera, 0.0), 4);
        Assert.Equal(70f * toRadians, Devices.CameraYaw(camera, 2.0), 4);
        Assert.Equal(30f * toRadians, Devices.CameraYaw(camera, 4.0), 3);
        Assert.Equal(-10f * toRadians, Devices.CameraYaw(camera, 6.0), 4);
    }

    [Fact]
    public void TheJammer_BlindsACameraForHalfAMinute_AndNobodyComes()
    {
        Level level = Watched(extras: b => b.Guard("g", "hall", new Vector3(30f, 0f, 2f), -90f, Soldier()));

        // Below the camera and off to one side of what it sees, facing it, near enough for the jammer.
        GameSim sim = Start(level, new Vector3(2.5f, 0f, 8.2f), yawDegrees: 36f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(UsePrompt.None, sim.Devices.Prompt);

        sim.Devices.Give(ItemKind.Jammer);
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, 0.6f, CommandButtons.None), Step);
        Assert.Equal("JAM CAMERA", sim.Devices.Prompt.Text);
        Run(sim, Devices.JamUseSeconds + 0.1f, HoldUse);
        Assert.Equal(DeviceState.Jammed, sim.Devices.Status[0].State);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.CameraJammed);
        Assert.Equal(0, sim.Guards.TraceCount);

        // Out in front of it for twenty seconds: nothing.
        StepJammed(sim, 20f);
        Assert.False(sim.Guards.AlarmOn);

        // After thirty it works again.
        StepJammed(sim, 11f);
        Assert.Equal(DeviceState.Working, sim.Devices.Status[0].State);

        static void StepJammed(GameSim sim, float seconds)
        {
            for (int i = 0; i < (int)(seconds / Step); i++)
            {
                sim.Devices.Step(PlayerAt(sim, new Vector3(8f, 0f, 5f)), false, false, Step, sim.Seconds + i * Step, sim.Events, sim.Messages);
            }
        }
    }

    [Fact]
    public void AShotCamera_IsDeadForGood_AndIsSomethingToFind()
    {
        GameSim sim = Start(Watched(), new Vector3(8f, 0f, 9.6f));

        Assert.True(sim.Devices.OnBulletHit(CameraAt, sim.Events, sim.Messages));
        Assert.Equal(1, sim.Guards.TraceCount);

        // Now stand in front of it for as long as you like.
        for (int i = 0; i < 300; i++)
        {
            sim.Devices.Step(PlayerAt(sim, new Vector3(8f, 0f, 5f)), false, false, Step, sim.Seconds + i * Step, sim.Events, sim.Messages);
        }

        Assert.False(sim.Guards.AlarmOn);
        Assert.Equal(DeviceState.Broken, sim.Devices.Status[0].State);
    }

    [Fact]
    public void ABreakerBox_CutsThePowerToWhatItIsLinkedTo_AndCanBringItBack()
    {
        Level level = Watched(extras: b => b.MovingLight(new MovingLightDef
        {
            Id = "spot", Room = "hall", Position = new Vector3(30f, 3.8f, 5f), Spotlight = true, SweepDegrees = 0f, PitchDegrees = -89f,
        }));

        // At the breaker on the south wall, facing it.
        GameSim sim = Start(level, new Vector3(20f, 0f, 8.9f), yawDegrees: 180f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("CUT POWER", sim.Devices.Prompt.Text);

        Run(sim, Devices.BreakerSeconds + 0.1f, HoldUse);
        Assert.Equal(DeviceState.Off, sim.Devices.Status[0].State);
        Assert.True(sim.State.MovingLightOff[0]);
        Assert.Contains("POWER OFF", sim.Messages);

        // Two things gone dark, for a guard to wonder at, but quietly: nobody searches the place for it.
        Assert.Equal(2, sim.Guards.TraceCount);

        Run(sim, 0.2f);
        Assert.Equal("RESTORE POWER", sim.Devices.Prompt.Text);
        Run(sim, Devices.BreakerSeconds + 0.1f, HoldUse);
        Assert.Equal(DeviceState.Working, sim.Devices.Status[0].State);
        Assert.False(sim.State.MovingLightOff[0]);
    }

    [Fact]
    public void ASpotlight_OnYou_GivesYouAwayAtOnce_ToAnyGuardWhoCanSeeYou()
    {
        Level level = Hall(b =>
        {
            b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
            b.MovingLight(new MovingLightDef
            {
                Id = "spot", Room = "hall", Position = new Vector3(30f, 3.8f, 5f), Spotlight = true, SweepDegrees = 0f, PitchDegrees = -89f, ConeDegrees = 50f, Range = 12f,
            });
        });

        // Twenty-five metres from him: two and a half seconds to be spotted, in the ordinary way.
        GameSim inBeam = Start(level, new Vector3(30f, 0f, 5f));
        Assert.InRange(RunUntil(inBeam, () => inBeam.Guards.All[0].HasSpotted, 3f), 0f, 0.2f);
        Assert.True(inBeam.Devices.InSpotlight);

        GameSim beside = Start(level, new Vector3(30f, 0f, 9.4f));
        Run(beside, 0.5f);
        Assert.False(beside.Devices.InSpotlight);
        Assert.False(beside.Guards.All[0].HasSpotted);

        // With its lamp shot out it gives nobody away, and no breaker brings it back.
        GameSim shot = Start(level, new Vector3(30f, 0f, 9.4f));
        Assert.True(shot.Devices.OnBulletHit(new Vector3(30f, 3.8f, 5f), shot.Events, shot.Messages));
        Assert.Contains(shot.Events, e => e.Kind == SimEventKind.SpotlightBroken);
        Assert.True(shot.State.MovingLightOff[0]);
        for (int i = 0; i < 30; i++)
        {
            shot.Devices.Step(PlayerAt(shot, new Vector3(30f, 0f, 5f)), false, false, Step, shot.Seconds, shot.Events, shot.Messages);
        }

        Assert.False(shot.Devices.InSpotlight);
    }

    [Fact]
    public void AMicrophone_SendsTheNearestGuard_ToWhereItHeardYou_UnlessYouGoQuietlyOrCutItsWire()
    {
        Level level = Hall(b =>
        {
            b.Device(new DeviceDef { Id = "mic", Room = "hall", Position = new Vector3(20f, 2.5f, 0.05f), Kind = DeviceKind.Microphone });
            b.Guard("near", "hall", new Vector3(31f, 0f, 2f), -90f, Soldier());
            b.Guard("far", "hall", new Vector3(2f, 0f, 2f), 90f, Soldier());
        });
        PlayerCommand run = new(new Vector2(1f, 0f), 0f, 0f, CommandButtons.None);

        // Running past under it, well out of earshot of both guards (a run carries 8 m; the nearer is 11 m off).
        GameSim running = Start(level, new Vector3(20f, 0f, 2f), yawDegrees: 180f);
        Vector3 from = running.Player.Position;
        Run(running, 0.6f, run);
        Assert.Equal(GuardMind.Post, running.Guards.All[1].Mind);
        Assert.NotEqual(GuardMind.Post, running.Guards.All[0].Mind);
        Assert.True(PlanDistance(running.Guards.All[0].Interest, from) < 4f);

        GameSim creeping = Start(level, new Vector3(20f, 0f, 2f), yawDegrees: 180f);
        Run(creeping, 2f, run with { Buttons = CommandButtons.Crouch });
        Assert.All(creeping.Guards.All, guard => Assert.Equal(GuardMind.Post, guard.Mind));

        // Cut the wire first (it is on the north wall, in reach), then run.
        GameSim cut = Start(level, new Vector3(20f, 0f, 1.2f), yawDegrees: 0f);
        cut.Step(new PlayerCommand(Vector2.Zero, 0f, 0.5f, CommandButtons.None), Step);
        Assert.Equal("CUT WIRE", cut.Devices.Prompt.Text);
        Run(cut, Devices.CutWireSeconds + 0.1f, HoldUse);
        Assert.Equal(DeviceState.Off, cut.Devices.Status[0].State);
        Run(cut, 0.6f, run);
        Assert.All(cut.Guards.All, guard => Assert.Equal(GuardMind.Post, guard.Mind));
    }

    [Fact]
    public void AboutHalfTheGuardsWhoSeeADeadCamera_GoToCheckIt_AndAJammedOneDrawsNobody()
    {
        Level level = Watched(extras: b => b.Guard("g", "hall", new Vector3(9f, 0f, 5f), 90f, Soldier()));
        int checkedIt = 0;
        const int seeds = 40;
        for (uint seed = 1; seed <= seeds; seed++)
        {
            GameSim sim = Start(level, new Vector3(39f, 0f, 9.6f), seed: seed);
            sim.Devices.OnBulletHit(CameraAt, sim.Events, sim.Messages);
            StepGuards(sim, Gone, 1f);
            checkedIt += sim.Guards.All[0].Mind == GuardMind.Investigate ? 1 : 0;
            if (sim.Guards.All[0].Mind == GuardMind.Investigate)
            {
                // Something was shot: he will search, not just glance.
                Assert.True(sim.Guards.All[0].Searches);
                Assert.True(PlanDistance(sim.Guards.All[0].Interest, CameraAt) < 0.5f);
            }
        }

        Assert.InRange(checkedIt, seeds * 3 / 10, seeds * 7 / 10);

        GameSim jammed = Start(level, new Vector3(39f, 0f, 9.6f));
        jammed.Devices.Give(ItemKind.Jammer);
        jammed.Devices.Status[0].State = DeviceState.Jammed;
        jammed.Devices.Status[0].JamLeft = 30f;
        StepGuards(jammed, Gone, 5f);
        Assert.Equal(GuardMind.Post, jammed.Guards.All[0].Mind);
        Assert.Equal(0, jammed.Guards.TraceCount);
    }
}
