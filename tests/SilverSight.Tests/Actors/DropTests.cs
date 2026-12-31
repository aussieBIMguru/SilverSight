using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>Men who come down ropes from overhead (R46): out of a vent, or from something that moves.</summary>
public sealed class DropTests
{
    private const int Wave = 5;
    private const float Tall = 16f;

    /// <summary>A tall lit hall, 40 m by 10, ropes at x = 20 (and 26 if two), and a trigger over its east half.</summary>
    private static Level Shaft(int men, int ropes = 1, float top = 5f, bool hunts = true, string? from = null, bool needsNotice = false)
    {
        LevelBuilder b = new("drop-hall");
        b.Box("hall", 0f, 0f, 40f, 10f, 0f, Tall, Look, r => r with { Ambient = Lit });
        b.Passing("hoist", "hall", new Vector3(18.5f, top, 4f), new Vector3(21.5f, top + 0.8f, 6f), "steel");
        for (int i = 0; i < ropes; i++)
        {
            b.Pad($"land.{i}", "hall", new Vector3(20f + i * 6f, 0f, 5f), -90f);
        }

        b.Pad("round.a", "hall", new Vector3(5f, 0f, 2f), 0f);
        b.Pad("round.b", "hall", new Vector3(5f, 0f, 8f), 0f);
        for (int i = 0; i < men; i++)
        {
            b.Guard($"rope.{i}", "hall", new Vector3(1f + i, 0f, 9f), -90f, new GuardDef(GuardKind.Soldier, Route: hunts ? null : ["round.a", "round.b"], Wave: Wave, Hidden: true));
        }

        b.Mission = new MissionDef("Test")
        {
            Drops =
            [
                new DropDef(Wave, [.. Enumerable.Range(0, ropes).Select(i => new DropLine($"land.{i}", top) { From = from })])
                {
                    Box = [30f, 0f, 40f, 10f], Hunts = hunts, NeedsNotice = needsNotice,
                },
            ],
        };
        return TestLevels.Built(b);
    }

    private static GameSim Sprung(Level level, Vector3? at = null, float yaw = 90f, Difficulty? difficulty = null, WeaponDefinition? weapon = null)
    {
        GameSim sim = new(level, at ?? new Vector3(34f, 0f, 5f), yaw * MathF.PI / 180f, loadout: [weapon ?? Arsenal.Longacre], guardTuning: Quiet, difficulty: difficulty);
        sim.Guards.Frozen = true;
        Run(sim, 0.5f);
        Clear(sim);
        sim.Guards.Frozen = false;
        return sim;
    }

    [Theory]
    [InlineData(4f)]
    [InlineData(8f)]
    [InlineData(15f)]
    public void TheClangComesFirst_ThenTheRope_ThenAManDownIt_AndHeLandsOnHisFeet(float top)
    {
        GameSim sim = Sprung(Shaft(1, top: top));
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DropWarning && MathF.Abs(e.Position.Y - top) < 0.01f);
        Assert.Empty(sim.DropRopes);
        Assert.True(Body(sim, 0).Absent);
        float rope = RunUntil(sim, () => sim.DropRopes.Count == 1, 3f);
        float slides = RunUntil(sim, () => !Body(sim, 0).Absent, 3f);
        Assert.InRange(rope + slides, Difficulty.SecretAgent.BreachWarnSeconds - 0.1f, Difficulty.SecretAgent.BreachWarnSeconds + 0.1f);
        Assert.InRange(Body(sim, 0).Position.Y, top - 0.3f, top);

        // Down the rope at a slide, never through the floor, and slow at the bottom.
        float was = Body(sim, 0).Position.Y, last = 0f;
        float down = RunUntil(sim, () =>
        {
            float y = Body(sim, 0).Position.Y;
            Assert.InRange(was - y, -0.001f, Guards.SlideSpeed * Step + 0.001f);
            Assert.True(y >= 0f);
            (last, was) = (y < was ? (was - y) / Step : last, y);
            return sim.Guards.All[0].Drop == DropStage.Down;
        }, 6f);
        Assert.InRange(down, top / Guards.SlideSpeed, top / Guards.SlideSpeed + 0.7f);
        Assert.True(last < 2.5f, $"he touched down at {last:0.0} m/s");
        Assert.Equal(0f, Body(sim, 0).Position.Y, 3);
        Assert.Equal(20f, Body(sim, 0).Position.X, 1);

        // And then he comes for the player.
        Run(sim, Guards.DropDownSeconds + 1.5f);
        Assert.Equal(DropStage.None, sim.Guards.All[0].Drop);
        Assert.True(Body(sim, 0).Position.X > 21f);
        Assert.Equal(0f, sim.DropRopes[0].BottomY, 0);
    }

    [Fact]
    public void FourMenOnTwoRopes_ComeOneAfterAnother_AndNobodyLandsOnAnybody()
    {
        GameSim sim = Sprung(Shaft(4, ropes: 2, top: 6f));
        double[] landed = new double[4];
        for (int i = 0; i < 60 * 8; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int g = 0; g < 4; g++)
            {
                landed[g] = landed[g] == 0.0 && sim.Guards.All[g].Drop == DropStage.Down ? i * Step : landed[g];
                for (int h = g + 1; h < 4; h++)
                {
                    bool near = PlanDistance(Body(sim, g).Position, Body(sim, h).Position) < 0.4f && MathF.Abs(Body(sim, g).Position.Y - Body(sim, h).Position.Y) < 1.2f;
                    Assert.False(near && !Body(sim, g).Absent && !Body(sim, h).Absent, $"{g} and {h} at {i * Step:0.0} s");
                }
            }
        }

        Assert.All(landed, at => Assert.True(at > 0.0));
        Assert.Equal(1, sim.DropsBegun);
    }

    /// <summary>A clearance with fewer men than there are ropes lets down fewer ropes: some hung there with nobody on them (Gavin, 29 Dec 2026).</summary>
    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 2)]
    [InlineData(5, 3)]
    public void NoRopeComesDownThatNobodyIsComingDown(int men, int ropes)
    {
        GameSim sim = Sprung(Shaft(men, ropes: 3, top: 6f));
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ropes, sim.Events.Count(e => e.Kind == SimEventKind.DropWarning));
        Run(sim, 4f);
        Assert.Equal(ropes, sim.DropRopes.Count);
    }

    [Fact]
    public void WithThePlayerStoodUnderHim_HeStopsShort_AndNeverStopsForGood()
    {
        GameSim sim = Sprung(Shaft(1, top: 6f));
        Run(sim, 0.1f);
        sim.Player.Place(sim.Level, new Vector3(20f, 0f, 5f), 0f);
        Assert.True(RunUntil(sim, () => !Body(sim, 0).Absent && Body(sim, 0).Position.Y <= Guards.SlideHoldMetres + 0.01f, 5f) > 0f);
        Run(sim, 0.3f);
        Assert.Equal(Guards.SlideHoldMetres, Body(sim, 0).Position.Y, 2);

        // Stand aside and he is down; stay there and he comes down all the same before long.
        sim.Player.Place(sim.Level, new Vector3(24f, 0f, 5f), 0f);
        Assert.InRange(RunUntil(sim, () => sim.Guards.All[0].Drop == DropStage.Down, 3f), 0.1f, 1.2f);

        GameSim stays = Sprung(Shaft(1, top: 6f));
        Run(stays, 0.1f);
        stays.Player.Place(stays.Level, new Vector3(20f, 0f, 5f), 0f);
        Assert.True(RunUntil(stays, () => stays.Guards.All[0].Drop == DropStage.Down, 6f) > 0f);
    }

    [Fact]
    public void ShotOnTheRope_HeFallsToTheFloor_AndTheNextManStillComes()
    {
        GameSim sim = Sprung(Shaft(2, top: 10f));
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Drop == DropStage.Sliding && Body(sim, 0).Position.Y < 7f, 4f) > 0f);
        sim.Figures.Hurt(sim.Guards.All[0].Figure, 500f, sim.Seconds, sim.Events);
        Assert.True(Body(sim, 0).Position.Y > 5f);
        Assert.InRange(RunUntil(sim, () => sim.Guards.All[0].Drop == DropStage.None, 3f), 0.5f, 1.5f);
        Assert.Equal(0f, Body(sim, 0).Position.Y, 2);
        Assert.True(Body(sim, 0).IsDown);
        Assert.True(RunUntil(sim, () => sim.Guards.All[1].Drop == DropStage.Down, 5f) > 0f);
    }

    [Fact]
    public void FromSomethingThatMoves_TheRopeGoesWithIt_AndSoDoesTheManOnIt()
    {
        Level level = Shaft(1, top: 12f, from: "hoist");
        GameSim sim = Sprung(level);
        int hoist = Enumerable.Range(0, level.Props.Count).Single(i => level.Props[i].Def.Id == "hoist");
        float drift = 0f;
        RunUntil(sim, () =>
        {
            // Two metres a second to the west, as a helicopter that is not quite holding still.
            drift -= 2f * Step;
            sim.State.PropShift[hoist] = new Vector3(drift, 0f, 0f);
            if (sim.Guards.All[0].Drop == DropStage.Sliding && sim.DropRopes.Count > 0)
            {
                Assert.Equal(sim.DropRopes[0].Top.X, Body(sim, 0).Position.X, 1);
            }

            return sim.Guards.All[0].Drop == DropStage.Down;
        }, 6f);
        Assert.True(drift < -4f);
        Assert.Equal(20f + drift, Body(sim, 0).Position.X, 0);
        Assert.Equal(0f, Body(sim, 0).Position.Y, 2);
    }

    [Fact]
    public void APatrol_LandsAndGoesAboutItsRounds_KnowingNothingOfYou()
    {
        GameSim sim = Sprung(Shaft(1, hunts: false), at: new Vector3(38f, 0f, 9f));
        sim.Guards.Frozen = false;
        Run(sim, 0.1f);

        // The player out of sight once it has begun.
        sim.Player.Place(sim.Level, new Vector3(39.4f, 0f, 9.4f), 0f);
        Run(sim, 9f);
        Assert.Equal(DropStage.None, sim.Guards.All[0].Drop);
        Assert.True(Body(sim, 0).Position.X < 19f, $"{Body(sim, 0).Position}");
    }

    [Fact]
    public void OneThatNeedsNotice_LetsAQuietPlayerPast()
    {
        GameSim sim = Sprung(Shaft(1, needsNotice: true));
        Run(sim, 3f);
        Assert.Equal(0, sim.DropsBegun);
        Assert.True(Body(sim, 0).Absent);
    }

    [Fact]
    public void AfterARestart_NothingHangsThere_AndItCanBeginAgain()
    {
        Level level = Shaft(2);
        GameSim sim = Sprung(level);
        Run(sim, 4f);
        Assert.Single(sim.DropRopes);
        GameSim again = Sprung(level);
        Assert.Empty(again.DropRopes);
        Run(again, 4f);
        Assert.Equal(1, again.DropsBegun);
    }
}
