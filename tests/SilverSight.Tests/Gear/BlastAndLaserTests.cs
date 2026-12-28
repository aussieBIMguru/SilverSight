using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Gear;

/// <summary>Explosions, power circuits and laser beams (R8 P3 and P4).</summary>
public sealed class BlastAndLaserTests
{
    private static readonly PlayerCommand HoldUse = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    [Theory]
    [InlineData(1.5f, 150f)]
    [InlineData(3f, 100f)]
    [InlineData(4.5f, 50f)]
    public void ABlast_HurtsLessTheFurtherOff_AndNotAtAllBeyondItsReach(float metres, float expected)
    {
        // What reaches you is then scaled by the difficulty: these tests run on Secret Agent.
        expected *= Difficulty.SecretAgent.BlastToYou;
        GameSim sim = Start(Hall(_ => { }), new Vector3(20f, 0f, 5f));
        sim.Vitals.AddArmour(100f);

        // Level with the player's chest, so the distance is the one that counts.
        float chest = sim.Player.Height * 0.6f;
        sim.Explode(new Vector3(20f + metres, chest, 5f), 6f, 200f);

        Assert.Equal(200f - expected, sim.Vitals.Health + sim.Vitals.Armour, 1);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.Explosion && e.Amount == 6f);

        GameSim far = Start(Hall(_ => { }), new Vector3(20f, 0f, 5f));
        far.Explode(new Vector3(27f, chest, 5f), 6f, 200f);
        Assert.Equal(100f, far.Vitals.Health);
    }

    [Fact]
    public void AWallOrAShutDoor_StopsABlast()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b => b.Guard("g", "east", new Vector3(13.5f, 0f, 8f), 0f, Soldier()));
        GameSim sim = Start(level, new Vector3(13.4f, 0f, 5f));

        // Two metres away, on the other side of the wall and the shut door.
        sim.Explode(new Vector3(11f, 1f, 5.2f), 6f, 300f);
        sim.Explode(new Vector3(11f, 1f, 8f), 6f, 300f);

        Assert.Equal(100f, sim.Vitals.Health);
        Assert.Equal(Figures.FullHealth, Body(sim, 0).Health);

        // But everyone for a long way hears it.
        Assert.True(sim.Guards.All[0].Alert);
    }

    [Fact]
    public void ABlast_ThrowsTheGuardItKills_KnocksAboutTheOneItDoesNot_AndPutsOutTheLamps()
    {
        Level level = Hall(b =>
        {
            b.Guard("close", "hall", new Vector3(11f, 0f, 5f), 0f, Soldier());
            b.Guard("further", "hall", new Vector3(14.5f, 0f, 5f), 0f, Soldier());
            b.Guard("away", "hall", new Vector3(22f, 0f, 5f), 0f, Soldier());
            b.Lamp("near", "hall", new Vector3(10f, 3.8f, 5f), Vector3.One, 6f);
            b.Lamp("far", "hall", new Vector3(30f, 3.8f, 5f), Vector3.One, 6f);
            b.Glass("pane", "hall", new Vector3(12f, 0f, 7f), new Vector3(12.04f, 2f, 9f));
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));

        sim.Explode(new Vector3(10f, 1f, 5f), 6f, 220f);
        StepGuards(sim, Gone, 0.1f);

        Assert.True(Body(sim, 0).IsDown);
        Assert.Contains(Body(sim, 0).ClipName, new[] { "death_thrown", "death_spin", "death_back" });
        Assert.False(Body(sim, 1).IsDown);
        Assert.StartsWith("react_big", Body(sim, 1).ClipName);
        Assert.Equal(Figures.FullHealth, Body(sim, 2).Health);
        Assert.False(sim.State.LampLit[0]);
        Assert.True(sim.State.LampLit[1]);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.GlassBroken);
    }

    [Fact]
    public void FuelDrums_GoUpOneAfterAnother()
    {
        Level level = Hall(b =>
        {
            b.Drum("one", "hall", new Vector3(10f, 0f, 5f));
            b.Drum("two", "hall", new Vector3(13.5f, 0f, 5f));
            b.Drum("three", "hall", new Vector3(17f, 0f, 5f));
            b.Drum("lonely", "hall", new Vector3(30f, 0f, 5f));
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));

        // A small bang beside the first. Each drum's own blast (five metres) reaches the next, a moment later.
        sim.Explode(new Vector3(9f, 0.5f, 5f), 2f, 50f);
        Assert.Equal(1, sim.Explosions);
        Run(sim, GameSim.ChainSeconds + 0.05f);
        Assert.Equal(2, sim.Explosions);
        Run(sim, 1f);

        Assert.Equal(4, sim.Explosions);
        Assert.Equal([true, true, true, false], sim.State.PropGone);
    }

    [Fact]
    public void ABulletInAFuelDrum_SetsItOff()
    {
        Level level = Hall(b => b.Drum("drum", "hall", new Vector3(12f, 0f, 5f)));
        GameSim sim = Start(level, new Vector3(20f, 0f, 5f), gunAway: false);

        // Aim down at it from eight metres and fire.
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, -0.14f, CommandButtons.None), Step);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);

        Assert.Equal(1, sim.Explosions);
        Assert.True(sim.State.PropGone[0]);
    }

    [Fact]
    public void ADeadGenerator_TakesItsWholeCircuitWithIt_ForGood_AndSaysSoIfItWasNeeded()
    {
        Level level = Hall(b =>
        {
            b.Device(new DeviceDef { Id = "generator", Room = "hall", Position = new Vector3(10f, 1f, 5f), Kind = DeviceKind.Generator, Needed = true, Links = ["camera", "beam", "spot"] });
            b.Device(new DeviceDef { Id = "camera", Room = "hall", Position = new Vector3(39.8f, 3f, 5f), Kind = DeviceKind.Camera, YawDegrees = 90f });
            b.Device(new DeviceDef { Id = "breaker", Room = "hall", Position = new Vector3(30f, 1.3f, 9.97f), Kind = DeviceKind.BreakerBox, Links = ["camera", "beam", "spot"] });
            b.Laser(new LaserDef { Id = "beam", Room = "hall", From = new Vector3(25f, 1f, 0f), To = new Vector3(25f, 1f, 10f) });
            b.MovingLight(new MovingLightDef { Id = "spot", Room = "hall", Position = new Vector3(35f, 3.8f, 5f), Spotlight = true });
        });
        GameSim sim = Start(level, new Vector3(30f, 0f, 8.9f), yawDegrees: 180f);

        sim.Explode(new Vector3(10.5f, 1f, 5f), 4f, 100f);

        Assert.Equal(DeviceState.Broken, sim.Devices.Status[0].State);
        Assert.Equal(DeviceState.Off, sim.Devices.Status[1].State);
        Assert.True(sim.Devices.LaserIsOff(0));
        Assert.True(sim.State.MovingLightOff[0]);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.NeededThingDestroyed);
        Assert.Contains("DESTROYED: THAT WAS NEEDED", sim.Messages);

        // The breaker can't bring back what has no power behind it.
        Run(sim, Devices.BreakerSeconds + 0.1f, HoldUse);
        Run(sim, 0.2f);
        Run(sim, Devices.BreakerSeconds + 0.1f, HoldUse);
        Assert.Equal(DeviceState.Off, sim.Devices.Status[1].State);
        Assert.True(sim.Devices.LaserIsOff(0));
        Assert.True(sim.State.MovingLightOff[0]);
    }

    /// <summary>Runs at a low beam and jumps so far before it. True if it was cleared.</summary>
    private static bool JumpsALowBeam(float before)
    {
        GameSim sim = Start(Hall(b => b.Laser(new LaserDef { Id = "beam", Room = "hall", From = new Vector3(15f, 0.3f, 0f), To = new Vector3(15f, 0.3f, 10f) })), new Vector3(20f, 0f, 5f));
        for (int i = 0; i < 240 && sim.Player.Position.X > 14.5f; i++)
        {
            CommandButtons jump = sim.Player.Position.X <= 15f + before ? CommandButtons.Jump : CommandButtons.None;
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f), Buttons = jump }, Step);
        }

        Assert.True(sim.Player.Position.X <= 14.5f, "Never got there.");
        return sim.Devices.LaserTrips == 0;
    }

    /// <summary>"The low level lasers were hard to jump over" (Gavin on RAID, 28 Dec 2026): a beam touched you when it passed well under your feet, and only 7 of these places would do.</summary>
    [Fact]
    public void ALowBeam_CanBeJumpedAtARun_WithoutTimingItToTheStep()
    {
        int clear = Enumerable.Range(4, 24).Count(i => JumpsALowBeam(i * 0.1f));
        Assert.True(clear >= 12, $"Only from {clear} places in 24, 10 cm apart.");
        Assert.False(JumpsALowBeam(-10f));
    }

    /// <summary>A hall with one beam across it at x = 15, at a given height, and the player to its east facing west.</summary>
    private static GameSim BeforeABeam(float height, LaserPattern pattern = LaserPattern.Hold) => Start(
        Hall(b => b.Laser(new LaserDef
        {
            Id = "beam", Room = "hall", From = new Vector3(15f, height, 0f), To = new Vector3(15f, height, 10f), Pattern = pattern, PeriodSeconds = 4f,
        })),
        new Vector3(17f, 0f, 5f));

    [Theory]
    [InlineData(1f, CommandButtons.Walk, true, "a beam at waist height catches anyone who walks through it")]
    [InlineData(1.5f, CommandButtons.Crouch, false, "a high beam is ducked under")]
    [InlineData(1.5f, CommandButtons.Walk, true, "but not walked under")]
    [InlineData(0.3f, CommandButtons.Walk, false, "a low beam is stepped over at a walk")]
    [InlineData(0.3f, CommandButtons.None, true, "but not at a run")]
    [InlineData(0.3f, CommandButtons.Crouch, true, "nor crawling")]
    public void ABeam_IsPassedByWalkingDuckingOrSteppingOver_NotByJumping(float height, CommandButtons how, bool trips, string why)
    {
        GameSim sim = BeforeABeam(height);

        Run(sim, 2.2f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, how));

        Assert.True(sim.Player.Position.X < 14.4f, "the player should have got to the other side");
        Assert.True(trips == sim.Devices.LaserTrips > 0, why);
        Assert.Equal(trips, sim.Guards.AlarmOn);
        Assert.Equal(100f, sim.Vitals.Health);
        if (trips)
        {
            Assert.Single(sim.Events, e => e.Kind == SimEventKind.LaserTripped);
        }
    }

    [Fact]
    public void ASwitchingBeam_FlickersBeforeItComesOn_AndASweepingOneRidesToAndFro()
    {
        LaserDef switching = new() { Id = "s", Room = "hall", From = Vector3.Zero, To = Vector3.UnitZ, Pattern = LaserPattern.Switch, PeriodSeconds = 4f, OnShare = 0.5f, WarnSeconds = 0.6f };
        Assert.True(Devices.BeamAt(switching, 0.5).On);
        Assert.False(Devices.BeamAt(switching, 2.5).On);
        Assert.False(Devices.BeamAt(switching, 2.5).Warning);
        Assert.True(Devices.BeamAt(switching, 3.7).Warning);
        Assert.False(Devices.BeamAt(switching, 3.7).On);
        Assert.True(Devices.BeamAt(switching, 4.1).On);

        // A second beam half a cycle behind is off whenever the first is on.
        LaserDef other = switching with { Phase = 0.5f };
        for (double t = 0; t < 8; t += 0.1)
        {
            Assert.NotEqual(Devices.BeamAt(switching, t).On, Devices.BeamAt(other, t + 0.01).On);
        }

        LaserDef sweeping = new() { Id = "w", Room = "hall", From = new Vector3(0f, 0.3f, 0f), To = new Vector3(0f, 0.3f, 3f), Pattern = LaserPattern.Sweep, Travel = new Vector3(0f, 1.4f, 0f), PeriodSeconds = 5f };
        Assert.Equal(0.3f, Devices.BeamAt(sweeping, 0.0).From.Y, 3);
        Assert.Equal(1.7f, Devices.BeamAt(sweeping, 2.5).From.Y, 3);
        Assert.Equal(0.3f, Devices.BeamAt(sweeping, 5.0).To.Y, 2);
        Assert.True(Devices.BeamAt(sweeping, 1.0).On);
    }

    [Fact]
    public void ABeamThatIsOff_OrHasNoPower_CanBeWalkedThrough()
    {
        // Off for the second half of each four seconds: cross then.
        GameSim timed = BeforeABeam(1f, LaserPattern.Switch);
        Run(timed, 2.1f);
        Run(timed, 1.6f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None));
        Assert.True(timed.Player.Position.X < 14.4f);
        Assert.Equal(0, timed.Devices.LaserTrips);

        Level level = Hall(b =>
        {
            b.Laser(new LaserDef { Id = "beam", Room = "hall", From = new Vector3(15f, 1f, 0f), To = new Vector3(15f, 1f, 10f) });
            b.Device(new DeviceDef { Id = "breaker", Room = "hall", Position = new Vector3(18f, 1.3f, 9.97f), Kind = DeviceKind.BreakerBox, Links = ["beam"] });
        });
        GameSim unpowered = Start(level, new Vector3(18f, 0f, 8.9f), yawDegrees: 180f);
        Run(unpowered, Devices.BreakerSeconds + 0.1f, HoldUse);
        Assert.True(unpowered.Devices.LaserIsOff(0));
        unpowered.Step(new PlayerCommand(Vector2.Zero, -MathF.PI / 2f, 0f, CommandButtons.None), Step);
        Run(unpowered, 2f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk));
        Assert.True(unpowered.Player.Position.X < 14.4f);
        Assert.Equal(0, unpowered.Devices.LaserTrips);
    }

    [Fact]
    public void TheShortestDistanceBetweenTwoSegments_IsRight()
    {
        Assert.Equal(1f, Devices.SegmentDistance(new Vector3(0, 1, -5), new Vector3(0, 1, 5), new Vector3(1, 0, 0), new Vector3(1, 2, 0)), 4);
        Assert.Equal(0.5f, Devices.SegmentDistance(new Vector3(0, 2.5f, -5), new Vector3(0, 2.5f, 5), new Vector3(0, 0, 0), new Vector3(0, 2, 0)), 4);
        Assert.Equal(0f, Devices.SegmentDistance(new Vector3(-1, 1, 0), new Vector3(1, 1, 0), new Vector3(0, 0, 0), new Vector3(0, 2, 0)), 4);
    }

    /// <summary>
    /// A cautious walker for the rig's laser corridor: it goes on, walking or crouched, only when that takes
    /// it to a spot where it could wait a whole cycle untouched; otherwise it waits where it is.
    /// </summary>
    private static bool CanGetThroughTheCorridor(GameSim sim, float atMostSeconds)
    {
        const float lookAhead = 0.1f, walk = 2.2f, crawl = 1.8f, slop = 0.08f, patience = 5.2f;
        int[] beams = [.. Enumerable.Range(0, sim.Level.Def.Lasers.Count)];
        for (int i = 0; i < (int)(atMostSeconds / Step); i++)
        {
            Vector3 feet = sim.Player.Position;
            if (feet.X < -21.55f)
            {
                return true;
            }

            // Whether nothing touches someone this far on, this much later. A little is allowed either way
            // for not stopping on a sixpence.
            bool Clear(float metresOn, float later, float height, bool steppingOver)
            {
                foreach (int beam in beams)
                {
                    LaserBeam at = Devices.BeamAt(sim.Level.Def.Lasers[beam], sim.Seconds + later);
                    for (float slack = -slop; slack <= slop; slack += slop)
                    {
                        if (Devices.Touches(at, feet + new Vector3(-metresOn + slack, 0f, 0f), height, steppingOver))
                        {
                            return false;
                        }
                    }
                }

                return true;
            }

            // Whether standing still, this far on, is safe from then for a whole cycle of anything here.
            bool SafeToWait(float metresOn, float from, float height, bool steppingOver)
            {
                for (float later = 0f; later <= patience; later += 0.05f)
                {
                    if (!Clear(metresOn, from + later, height, steppingOver))
                    {
                        return false;
                    }
                }

                return true;
            }

            // Whether going on at this speed gets to somewhere safe to wait without touching anything on the way.
            bool WorthGoing(float speed, float height, bool steppingOver)
            {
                for (float time = 0.05f; time <= 1.6f; time += 0.05f)
                {
                    if (!Clear(speed * time, time, height, steppingOver))
                    {
                        return false;
                    }

                    if (time >= lookAhead && SafeToWait(speed * time, time, height, steppingOver))
                    {
                        return true;
                    }
                }

                return false;
            }

            bool crouched = sim.Player.Crouched;
            PlayerCommand command =
                !crouched && WorthGoing(walk, 1.8f, true) ? new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Walk)
                : WorthGoing(crawl, 1.15f, false) ? new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.Crouch)
                : crouched && !SafeToWait(0f, 0f, 1.8f, true) ? PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }
                : PlayerCommand.Idle;
            sim.Step(command, Step);
            sim.Events.Clear();
            if (sim.Devices.LaserTrips > 0)
            {
                return false;
            }
        }

        return false;
    }

    [Fact]
    public void ACarefulWalker_GetsThroughTheRigsLaserCorridor_WithoutTouchingABeam()
    {
        Level level = Level.Build(HalcyonRig.Build(out _, RigGuards.None));
        Assert.Equal(6, level.Def.Lasers.Count);

        // Just inside the corridor's door, facing west down it.
        GameSim sim = new(level, new Vector3(-14.8f, 0f, 7.1f), MathF.PI / 2f, guardTuning: Quiet);
        Run(sim, 0.2f);

        Assert.True(CanGetThroughTheCorridor(sim, 90f), $"stopped at x = {sim.Player.Position.X:0.0} after {sim.Devices.LaserTrips} trips");
        Assert.False(sim.Guards.AlarmOn);
    }

    [Fact]
    public void SomeoneWhoJustRunsDownTheCorridor_SetsOffTheAlarm()
    {
        Level level = Level.Build(HalcyonRig.Build(out _, RigGuards.None));
        GameSim sim = new(level, new Vector3(-14.8f, 0f, 7.1f), MathF.PI / 2f, guardTuning: Quiet);

        Run(sim, 2f, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None));

        Assert.True(sim.Devices.LaserTrips > 0);
        Assert.True(sim.Guards.AlarmOn);
        Assert.Equal(100f, sim.Vitals.Health);
    }
}
