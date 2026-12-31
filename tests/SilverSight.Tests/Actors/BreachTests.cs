using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>The window ambush (R40): men on ropes who come in through the glass.</summary>
public sealed class BreachTests
{
    private const int Wave = 10;
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
    private static readonly float[] Trigger = [0f, 5f, 16f, 10f];

    private static float WindowX(int i) => 2f + i * 4f;

    /// <summary>
    /// A room 16 m wide and 10 deep with four windows in its north wall (z = 0), and as many men as asked
    /// for on the roof. Walking south of the middle springs it, unless told otherwise.
    /// </summary>
    private static Level Room(int men, Func<BreachDef, BreachDef>? change = null, Action<LevelBuilder>? extras = null)
    {
        LevelBuilder b = new("breach-room");
        b.Box("hall", 0f, 0f, 16f, 10f, 0f, 3.4f, Look, r => r with { Ambient = Lit });
        for (int i = 0; i < 4; i++)
        {
            b.BreachWindow($"pane.{i}", "hall", LevelBuilder.North, WindowX(i) - 0.8f, WindowX(i) + 0.8f, 0.6f, 2.8f, Look, r => r with { Ambient = Lit });
            b.Pad($"land.{i}", "hall", new Vector3(WindowX(i), 0f, 3.2f), 180f);
        }

        b.Pad("land.spare", "hall", new Vector3(14f, 0f, 4.6f), 180f);
        for (int i = 0; i < men; i++)
        {
            b.Guard($"rope.{i}", "hall", new Vector3(1f + i, 0f, 9f), 180f, new GuardDef(GuardKind.Soldier, Wave: Wave, Hidden: true));
        }

        BreachDef breach = new(Wave, [.. Enumerable.Range(0, 4).Select(i => new BreachWay($"pane.{i}", $"land.{i}"))]) { Box = Trigger, Spare = ["land.spare"] };
        b.Mission = new MissionDef("Test") { Breaches = [change is null ? breach : change(breach)] };
        extras?.Invoke(b);
        return TestLevels.Built(b);
    }

    /// <summary>The player in the south of the room facing the windows, unless told otherwise.</summary>
    private static GameSim Sprung(Level level, float yawDegrees = 0f, Vector3? at = null, WeaponDefinition? weapon = null, GuardTuning? tuning = null, Difficulty? difficulty = null)
    {
        GameSim sim = new(level, at ?? new Vector3(8f, 0f, 8f), yawDegrees * MathF.PI / 180f, loadout: [weapon ?? Arsenal.Longacre], guardTuning: tuning ?? Quiet, difficulty: difficulty);
        sim.Guards.Frozen = true;
        Run(sim, 1.2f);
        Clear(sim);
        sim.Guards.Frozen = false;
        return sim;
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void TheyComeInOneAWindow_AQuarterOfASecondApart_AndLandOnTheirFeet(int men)
    {
        GameSim sim = Sprung(Room(men));
        Assert.All(Enumerable.Range(0, men), i => Assert.True(Body(sim, i).Absent));

        double[] crashed = new double[men];
        for (int i = 0; i < 60 * 4; i++)
        {
            sim.Events.Clear();
            sim.Step(PlayerCommand.Idle, Step);
            foreach (SimEvent crash in sim.Events.Where(e => e.Kind == SimEventKind.WindowCrashed))
            {
                int who = Enumerable.Range(0, men).Single(g => sim.Guards.All[g].Figure == crash.Subject);
                crashed[who] = i * Step;
                Assert.Equal(WindowX(who), crash.Position.X, 1);
            }

            // Nobody is ever outside the walls of the way in, or under the floor.
            Assert.All(Enumerable.Range(0, men), g => Assert.True(Body(sim, g).Position.Y > -0.01f));
        }

        float warn = Difficulty.SecretAgent.BreachWarnSeconds + Guards.BreachSwingSeconds;
        for (int g = 0; g < men; g++)
        {
            Assert.InRange(crashed[g], warn + g * GameSim.BreachGapSeconds - 0.06f, warn + g * GameSim.BreachGapSeconds + 0.06f);
            Assert.True(sim.State.PropGone[sim.Guards.All[g].BreachPath.Pane]);
            Assert.False(Body(sim, g).IsDown);
            Assert.Equal(0f, Body(sim, g).Position.Y, 2);
            Assert.Equal(BreachStage.None, sim.Guards.All[g].Breach);
        }

        Assert.Equal(1, sim.BreachesSprung);
        Assert.Equal(men, sim.Ropes.Count);
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void GlassToFeetTakesNineTenthsOfASecond_AndHeCannotFireForHalfASecondMore()
    {
        GameSim sim = Sprung(Room(1), tuning: GuardTuning.Default, difficulty: Difficulty.CovertAgent);
        Assert.True(RunUntil(sim, () => sim.Events.Any(e => e.Kind == SimEventKind.WindowCrashed), 3f) > 0f);
        float feet = RunUntil(sim, () => sim.Guards.All[0].Breach == BreachStage.Up, 3f);
        Assert.InRange(feet, 0.85f, 0.95f);
        Assert.Equal(3.2f, Body(sim, 0).Position.Z, 1);

        float fired = RunUntil(sim, () => sim.Events.Any(e => e.Kind == SimEventKind.GuardFired), 6f);
        Assert.True(fired >= Guards.BreachUpSeconds, $"{fired}");
    }

    [Fact]
    public void OnTheEasiestClearance_TheWarningIsLonger()
    {
        float Warned(Difficulty difficulty)
        {
            GameSim sim = Sprung(Room(1), difficulty: difficulty);
            Assert.True(RunUntil(sim, () => sim.Events.Any(e => e.Kind == SimEventKind.RopeDown), 1f) > 0f);
            return RunUntil(sim, () => sim.Guards.All[0].Breach == BreachStage.Swing, 3f);
        }

        Assert.Equal(1.2f, Warned(Difficulty.Agent), 1);
        Assert.Equal(0.8f, Warned(Difficulty.SecretAgent), 1);
        Assert.Equal(0.8f, Warned(Difficulty.CovertAgent), 1);
    }

    [Fact]
    public void WithTheWindowsBehindYou_ItWaitsForYouToTurn_AndIsCalledOffIfYouDoNot()
    {
        GameSim turned = Sprung(Room(2), yawDegrees: 180f);
        Run(turned, 2f);
        Assert.Equal(0, turned.BreachesSprung);
        turned.Player.Place(turned.Level, turned.Player.Position, MathF.PI / 2f);
        Run(turned, 0.1f);
        Assert.Equal(1, turned.BreachesSprung);

        GameSim never = Sprung(Room(2), yawDegrees: 180f);
        Run(never, GameSim.BreachWaitSeconds + 0.2f);
        Assert.Equal(1, never.BreachesCalledOff);
        never.Player.Place(never.Level, never.Player.Position, 0f);
        Run(never, 3f);
        Assert.Equal(0, never.BreachesSprung);
        Assert.All(new[] { 0, 1 }, g => Assert.True(Body(never, g).Absent));
    }

    [Fact]
    public void CalledOff_TheSameMenComeAtTheNextTrigger()
    {
        Level level = Room(2, extras: b => b.Mission = b.Mission! with
        {
            Breaches = [b.Mission.Breaches[0], b.Mission.Breaches[0] with { Box = [0f, 4f, 16f, 5f] }],
        });
        GameSim sim = Sprung(level, yawDegrees: 180f);
        Run(sim, GameSim.BreachWaitSeconds + 0.2f);
        Assert.Equal(1, sim.BreachesCalledOff);
        sim.Player.Place(level, new Vector3(8f, 0f, 4.5f), 0f);
        Run(sim, 0.1f);
        Assert.Equal(1, sim.BreachesSprung);
        Assert.False(Body(sim, 0).Absent);
    }

    [Fact]
    public void ShotOnTheRope_ThroughGlassAlreadyGone_HeFallsOutsideAndNeverComesIn()
    {
        GameSim sim = Sprung(Room(1), at: new Vector3(WindowX(0), 0f, 6f));
        sim.State.PropGone[sim.Level.Props.ToList().FindIndex(p => p.Def.Id == "pane.0")] = true;
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Breach == BreachStage.Rope && Body(sim, 0).Position.Y < 1.3f, 3f) > 0f);
        Vector3 aim = Vector3.Normalize(Body(sim, 0).Position + new Vector3(0f, 1.2f, 0.1f) - sim.Player.Eye);
        sim.Step(PlayerCommand.Idle with { LookPitch = MathF.Asin(aim.Y) }, Step);
        sim.Step(Fire, Step);
        Assert.True(Body(sim, 0).IsDown);
        Run(sim, 3f);
        Assert.True(Body(sim, 0).Absent);
        Assert.DoesNotContain(sim.Events, e => e.Kind is SimEventKind.WindowCrashed or SimEventKind.BreachLanded);
    }

    [Fact]
    public void WithThePaneShotOutFirst_ThereIsNoCrash()
    {
        GameSim sim = Sprung(Room(1), at: new Vector3(WindowX(0), 0f, 6f));
        sim.Step(Fire, Step);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.GlassBroken);
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Breach == BreachStage.Up, 4f) > 0f);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.WindowCrashed);
    }

    [Fact]
    public void KilledInTheAir_HeComesDownInTheRoom()
    {
        GameSim sim = Sprung(Room(1));
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Breach == BreachStage.Flight, 4f) > 0f);
        Run(sim, 0.05f);
        Assert.True(Body(sim, 0).Position.Y > 0.1f);
        sim.Figures.Hurt(sim.Guards.All[0].Figure, 500f, sim.Seconds, sim.Events);
        Run(sim, 2f);

        Assert.True(Body(sim, 0).IsDown);
        Assert.False(Body(sim, 0).Absent);
        Assert.Equal(0f, Body(sim, 0).Position.Y, 2);
        Assert.InRange(Body(sim, 0).Position.Z, 0.5f, 3.3f);
        Assert.Equal(sim.Level.FindRoom(new Vector3(8f, 1f, 5f)), Body(sim, 0).Room);
    }

    [Fact]
    public void ShotInTheRoll_HeIsHitWhereHeIsDrawn()
    {
        GameSim sim = Sprung(Room(1), at: new Vector3(WindowX(0), 0f, 7f));
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Breach == BreachStage.Roll, 4f) > 0f);
        Run(sim, 0.25f);

        // At chest height there is nobody: he is a ball on the floor. At his own height there is.
        Vector3 feet = Body(sim, 0).Position, eye = sim.Player.Eye;
        Assert.False(sim.Figures.RayCast(eye with { Y = 1.4f }, -Vector3.UnitZ, 20f, sim.Seconds, out _, out _));
        Vector3 aim = Vector3.Normalize(feet + Vector3.UnitY * 0.35f - eye);
        Assert.True(sim.Figures.RayCast(eye, aim, 20f, sim.Seconds, out int struck, out _));
        Assert.Equal(sim.Guards.All[0].Figure, struck);

        sim.Step(PlayerCommand.Idle with { LookPitch = MathF.Asin(aim.Y) }, Step);
        sim.Step(Fire, Step);
        Run(sim, 1f);
        Assert.True(Body(sim, 0).IsDown);
        Assert.Equal(0f, Body(sim, 0).Position.Y, 2);
    }

    [Fact]
    public void ATripBombAcrossTheLanding_CatchesHim()
    {
        // The beam runs from the west wall across the first window's landing.
        LevelBuilder b = new("breach-trip");
        b.Box("hall", 0f, 0f, 4f, 10f, 0f, 3.4f, Look, r => r with { Ambient = Lit });
        b.BreachWindow("pane", "hall", LevelBuilder.North, 1.2f, 2.8f, 0.6f, 2.8f, Look);
        b.Pad("land", "hall", new Vector3(2f, 0f, 3.2f), 180f);
        b.Guard("rope", "hall", new Vector3(1f, 0f, 9f), 180f, new GuardDef(GuardKind.Soldier, Wave: Wave, Hidden: true));
        b.Mission = new MissionDef("Test") { Breaches = [new BreachDef(Wave, [new BreachWay("pane", "land")]) { Box = [0f, 7f, 4f, 10f] }] };
        Level level = TestLevels.Built(b);
        GameSim sim = new(level, new Vector3(1.2f, 0f, 2.2f), MathF.PI / 2f, loadout: [Arsenal.TripBomb], guardTuning: Quiet);
        Run(sim, 1f);
        sim.Step(Fire, Step);
        Run(sim, 0.1f);
        Assert.Single(sim.TripBombs);
        sim.Player.Place(level, new Vector3(2f, 0f, 6f), 0f);
        Run(sim, GameSim.TripArmSeconds);
        sim.Player.Place(level, new Vector3(2f, 0f, 9f), 0f);
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Breach == BreachStage.Flight, 4f) > 0f);
        Assert.Equal(0, sim.Explosions);
        Assert.True(RunUntil(sim, () => Body(sim, 0).IsDown, 4f) > 0f);
        Assert.Equal(1, sim.Explosions);
        Assert.False(sim.PlayerDead);
    }

    [Fact]
    public void ALandingWithSomebodyOnIt_IsLeftForAFreeOne()
    {
        GameSim sim = Sprung(Room(1), at: new Vector3(WindowX(0), 0f, 5.2f));
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Breach == BreachStage.Swing, 4f) > 0f);
        sim.Player.Place(sim.Level, new Vector3(WindowX(0), 0f, 3.2f), 0f);
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Breach == BreachStage.Up, 4f) > 0f);
        Assert.True(PlanDistance(Body(sim, 0).Position, sim.Player.Position) > 1.5f);
        Assert.Equal(WindowX(1), Body(sim, 0).Position.X, 1);
    }

    [Fact]
    public void ThePlayerCannotClimbOutOfTheWindow_EvenWithTheGlassGone()
    {
        GameSim sim = Sprung(Room(0), at: new Vector3(WindowX(1), 0f, 1.5f));
        for (int i = 0; i < sim.State.PropGone.Length; i++)
        {
            sim.State.PropGone[i] = true;
        }

        Run(sim, 3f, PlayerCommand.Idle with { Move = new Vector2(0f, 1f), Buttons = CommandButtons.Jump });
        Assert.True(sim.Player.Position.Z > 0f);
    }

    [Fact]
    public void AStunGrenadeOnTheLanding_PutsHimDownAsHeStands()
    {
        GameSim sim = Sprung(Room(1));
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Breach == BreachStage.Up, 5f) > 0f);
        Assert.True(sim.Guards.OnStruck(sim.Guards.All[0].Figure, sim.Player.Position, sim.Seconds, sim.Events, certain: true));
        Run(sim, 1f);
        Assert.True(Body(sim, 0).KnockedOut);
        Assert.Equal(BreachStage.None, sim.Guards.All[0].Breach);
    }

    [Fact]
    public void ItsClips_AreFoundByName()
    {
        Assert.Equal(["rope_wait", "rope_swing", "breach_roll", "rope_hit", "long_fall"], BreachClips.All.Select(clip => clip.Name));
        Assert.All(BreachClips.All, clip => Assert.Same(clip, Poses.Find(clip.Name)));
        Assert.Same(ReactionClips.Blinded, Poses.Find("blinded"));
    }
}
