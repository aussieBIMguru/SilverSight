using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>
/// Ways a guard could get stuck that only show once he has a history (R10's review): wary from an earlier
/// search, disarmed, knocked off his path by a grenade, or with colleagues who have gone down. The older
/// "every state has a way back" test starts each guard cold and missed all of these.
/// </summary>
public sealed class GuardWayOutTests
{
    private static readonly Vector3 Post = new(5f, 0f, 5f);
    private static readonly Vector3 ButtonAt = new(0.03f, 1.3f, 8f);

    private static Level OneGuard(bool alarm, Vector3? at = null) => Hall(b =>
    {
        b.Pad("post", "hall", at ?? Post, -90f);
        b.Guard("g", "hall", at ?? Post, -90f, Soldier("post"));
        if (alarm)
        {
            b.Button("alarm", "hall", ButtonAt, ButtonAction.Alarm, "button_hurt");
        }
    });

    /// <summary>The player behind a guard with a gun on him, until his hands go up.</summary>
    private static void HoldUp(GameSim sim, int guard)
    {
        Vector3 his = Body(sim, guard).Position;
        Vector3 behind = his - new Vector3(3f, 0f, 0f);
        StepGuards(sim, PlayerAt(sim, behind, -90f, gunUp: true, aimAt: his + Vector3.UnitY * 1.2f), 0.6f);
        Assert.Equal(GuardMind.HandsUp, sim.Guards.All[guard].Mind);
    }

    [Fact]
    public void AWaryGuardWhoGlimpsesSomething_LosesInterestLikeAnyoneElse()
    {
        GameSim sim = Start(OneGuard(alarm: false), new Vector3(39f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];

        // He lost someone earlier in the mission: his notice never rests below a wary man's.
        guard.Wary = true;
        guard.Notice = 0.45f;
        guard.Interest = new Vector3(9f, 0f, 9f);
        guard.InterestRoom = 0;
        StepGuards(sim, Gone, 0.1f);
        Assert.Equal(GuardMind.Curious, guard.Mind);

        StepGuards(sim, Gone, 5f);

        Assert.Equal(GuardMind.Post, guard.Mind);
        Assert.Equal(sim.Guards.Tuning.WaryNotice, guard.Notice, 3);
    }

    [Fact]
    public void WhenThoseWhoCameToAShotAreDown_TheNextShotStillBringsSomeone()
    {
        Level level = Hall(b =>
        {
            for (int i = 0; i < 6; i++)
            {
                b.Guard($"g{i}", "hall", new Vector3(6f + i * 4f, 0f, 5f), -90f, Soldier());
            }
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));
        Vector3 shot = new(38f, 1.5f, 5f);

        sim.Guards.OnNoise(shot, 0, 80f, gunshot: true);
        GuardState[] came = [.. sim.Guards.All.Where(guard => guard.Responding)];
        Assert.Equal(sim.Guards.Tuning.MaxResponders, came.Length);

        foreach (GuardState guard in came)
        {
            sim.Figures.Hurt(guard.Figure, 500f, sim.Seconds, sim.Events);
        }

        StepGuards(sim, Gone, 0.2f);
        Assert.All(came, guard => Assert.Equal(GuardMind.Down, guard.Mind));

        sim.Guards.OnNoise(shot, 0, 80f, gunshot: true);

        // Some of those left have seen the bodies and are busy with them; of the rest, someone goes.
        int afresh = sim.Guards.All.Count(guard => guard.Responding && guard.Mind != GuardMind.Down);
        Assert.InRange(afresh, 1, sim.Guards.Tuning.MaxResponders);
    }

    [Fact]
    public void TakeAPrisonersGun_AndWalkAway_AndHeStillComesToAnEnd()
    {
        GameSim sim = Start(OneGuard(alarm: false), new Vector3(39f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];
        HoldUp(sim, 0);
        Assert.True(guard.DroppedGun >= 0);

        // The player picks his gun up off the floor, and goes.
        Vector3 gun = sim.Guards.LooseGuns[guard.DroppedGun].Position;
        Assert.True(sim.Guards.TakeGunNear(gun, out _));
        Assert.Equal(-1, guard.DroppedGun);

        // Unwatched, he takes his chance; with no alarm to raise he searches; and then he gives up.
        StepGuards(sim, Gone, 120f);

        Assert.Equal(GuardMind.Post, guard.Mind);
        Assert.False(guard.Armed);
        Assert.True(PlanDistance(Body(sim, 0).Position, Post) < 0.7f, $"he ended at {Body(sim, 0).Position}");
    }

    [Fact]
    public void AGuardWhoseGunYouStandOver_DecidesOnce_AndThenSearchesProperly()
    {
        // No alarm to run for, and the player stands nearer his gun than he does: he has nothing to do but
        // search, and a search that is restarted every step never ends.
        GameSim sim = Start(OneGuard(alarm: false), new Vector3(39f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];
        HoldUp(sim, 0);
        Vector3 gun = sim.Guards.LooseGuns[guard.DroppedGun].Position;
        Vector3 away = gun - Body(sim, 0).Position;
        float backTurned = MathF.Atan2(-away.X, -away.Z) * 180f / MathF.PI;
        PlayerSeen onTheGun = PlayerAt(sim, gun, backTurned) with { Room = 0 };

        // Back turned to him, standing on his gun, until he takes his chance.
        StepGuards(sim, onTheGun, sim.Guards.Tuning.UnwatchedSeconds + 0.5f);
        Assert.NotEqual(GuardMind.HandsUp, guard.Mind);

        // Then gone. However it went, he is not still deciding about that gun two minutes later.
        StepGuards(sim, Gone, 120f);
        Assert.Equal(GuardMind.Post, guard.Mind);
    }

    [Fact]
    public void AGrenadeInHisWay_DoesNotLetHimRaiseTheAlarmFromWhereHeStops()
    {
        GameSim sim = Start(OneGuard(alarm: true, at: new Vector3(30f, 0f, 6f)), new Vector3(39f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];
        HoldUp(sim, 0);
        StepGuards(sim, Gone, sim.Guards.Tuning.UnwatchedSeconds + 0.3f);
        Assert.Equal(GuardMind.RunForAlarm, guard.Mind);

        // A second into his run, something lands just ahead of him. He runs from it, the other way.
        StepGuards(sim, Gone, 1f);
        Vector3 ahead = Body(sim, 0).Position + new Vector3(-2.5f, 0f, 0f);
        sim.Guards.OnGrenade(ahead, 0, sim.Events);
        Assert.True(guard.FleeLeft > 0f);

        Assert.True(StepGuardsUntil(sim, Gone, () => sim.Guards.AlarmOn, 30f) > 0f, "he should still get there and raise it");

        // And when it rings he is standing at the button, not where his flight ended.
        Vector3 stand = new(ButtonAt.X + 0.6f, 0f, ButtonAt.Z);
        Assert.True(PlanDistance(Body(sim, 0).Position, stand) < 1f, $"he raised it from {Body(sim, 0).Position}");
    }

    [Fact]
    public void AnOfficerWhoCantReachAnyButton_StaysAndFights()
    {
        // The only alarm button is in a room with no way in.
        Level level = Hall(b =>
        {
            b.Guard("officer", "hall", new Vector3(4f, 0f, 6f), -90f, new GuardDef(GuardKind.Officer));
            b.Box("cell", 0f, 12f, 6f, 16f, 0f, 3f, Look);
            b.Button("alarm", "cell", new Vector3(0.03f, 1.3f, 14f), ButtonAction.Alarm, "button_hurt");
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f), tuning: GuardTuning.Default);
        GuardState officer = sim.Guards.All[0];
        PlayerSeen inView = PlayerAt(sim, new Vector3(24f, 0f, 6f), 90f);

        Assert.True(StepGuardsUntil(sim, inView, () => officer.HasSpotted, 8f) > 0f);
        Clear(sim);
        StepGuards(sim, inView, 4f);

        Assert.Equal(GuardMind.Spotted, officer.Mind);

        // One shout on spotting you, not one every step; and he gets round to firing.
        Assert.DoesNotContain(sim.Guards.Spoken, line => GuardLines.Spotted.Contains(line.Text));
        Assert.True(sim.Guards.Shots.Count > 0 || sim.Events.Any(e => e.Kind == SimEventKind.GuardFired), "he never fired");
    }

    [Fact]
    public void RoundACorner_HeKeepsHisSpeed()
    {
        // A crate between him and where he is sent: his path bends round its corners.
        Level level = Hall(b =>
        {
            b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
            b.Prop("crate", "hall", new Vector3(11f, 0f, 3.5f), new Vector3(13f, 1.2f, 6.5f), "crate_wood");
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9.5f));
        GuardState guard = sim.Guards.All[0];
        float run = sim.Guards.Tuning.RunSpeed;
        Assert.True(sim.Guards.GoTo(0, new Vector3(20f, 0f, 5f), run));
        Assert.True(guard.Path.Count >= 3, "the way should go round the crate");

        // Up to speed, then watch it all the way: he never drops to a standstill at a point of his path.
        StepGuards(sim, Gone, 0.8f);
        float slowest = float.MaxValue;
        while (!guard.Path.Done && guard.Path.Next < guard.Path.Count - 1)
        {
            StepGuards(sim, Gone, Step);
            slowest = MathF.Min(slowest, guard.Speed);
        }

        Assert.True(slowest > run * 0.5f, $"he slowed to {slowest:0.00} m/s on the way round");
    }
}
