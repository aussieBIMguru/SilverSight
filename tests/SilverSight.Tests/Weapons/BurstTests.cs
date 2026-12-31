using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Weapons;

/// <summary>The flashbang, the stun grenade and the smoke bomb (R40): what each does to guards, bystanders and the player.</summary>
public sealed class BurstTests
{
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };

    private static GameSim With(WeaponDefinition weapon, Level level, Vector3? at = null, GuardTuning? tuning = null, float yaw = MathF.PI / 2f)
    {
        GameSim sim = new(level, at ?? new Vector3(20f, 0f, 5f), yaw, loadout: [weapon], guardTuning: tuning ?? Quiet);
        sim.Guards.Frozen = true;
        Run(sim, 1f);
        Clear(sim);
        sim.Guards.Frozen = false;
        return sim;
    }

    /// <summary>Throws what is in hand, and waits for it to go off. The figure is where it did.</summary>
    private static Vector3 Throw(GameSim sim)
    {
        sim.Step(Fire, Step);
        Assert.True(RunUntil(sim, () => sim.Events.Any(e => e.Kind == SimEventKind.BurstWentOff), 6f) > 0f);
        return sim.Events.First(e => e.Kind == SimEventKind.BurstWentOff).Position;
    }

    [Fact]
    public void AFlash_BlindsAGuardForItsSeconds_AndHeThenGoesLooking()
    {
        GameSim sim = With(Arsenal.Flashbang, Hall(b => b.Guard("g", "hall", new Vector3(8f, 0f, 5f), 90f, Soldier())));
        Throw(sim);
        GuardState guard = sim.Guards.All[0];
        Assert.True(guard.Blind);
        Vector3 stood = Body(sim, 0).Position;

        Run(sim, 2f);
        Assert.False(guard.SeesPlayer);
        Assert.Equal(ReactionClips.Blinded.Name, Body(sim, 0).ClipName);
        Assert.True(PlanDistance(stood, Body(sim, 0).Position) < 0.05f);

        float left = RunUntil(sim, () => !guard.Blind, 10f);
        Assert.InRange(left, GameSim.FlashBlindSeconds - 2.3f, GameSim.FlashBlindSeconds - 1.8f);
        Run(sim, 1f);
        Assert.False(guard.WasBlind);
        Assert.True(guard.Mind is GuardMind.Search or GuardMind.Spotted, guard.Mind.ToString());
        Assert.Equal(Figures.FullHealth, Body(sim, 0).Health);
    }

    [Fact]
    public void ABlindGuard_CannotShootWhatHeCannotSee_AndIsStruckDownLikeAManUnaware()
    {
        GameSim sim = With(Arsenal.Flashbang, Hall(b => b.Guard("g", "hall", new Vector3(8f, 0f, 5f), -90f, Soldier())), tuning: GuardTuning.Default);
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].HasSpotted, 5f) > 0f);
        sim.Guards.Blind(0, 8f, new Vector3(9f, 0f, 5f), 0);
        Clear(sim);

        Run(sim, 5f);
        Assert.InRange(sim.Events.Count(e => e.Kind == SimEventKind.GuardFired), 0, Guards.WildRounds);

        sim.Guards.OnStruck(sim.Guards.All[0].Figure, new Vector3(9f, 0f, 5f), sim.Seconds, sim.Events);
        Assert.True(Body(sim, 0).KnockedOut);
    }

    [Fact]
    public void AManWhoHadThePlayer_MayFireWild_AndSomeDoNot()
    {
        int fired = 0;
        for (uint seed = 1; seed <= 12; seed++)
        {
            GameSim sim = Start(Hall(b => b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier())), new Vector3(20f, 0f, 5f), tuning: GuardTuning.Default, seed: seed);
            Assert.True(RunUntil(sim, () => sim.Guards.All[0].HasSpotted, 5f) > 0f);
            sim.Guards.Blind(0, 8f, new Vector3(9f, 0f, 5f), 0);
            Clear(sim);
            Run(sim, 4f);
            int rounds = sim.Events.Count(e => e.Kind == SimEventKind.GuardFired);
            Assert.True(rounds is 0 or Guards.WildRounds, $"{rounds}");
            fired += rounds > 0 ? 1 : 0;
        }

        Assert.InRange(fired, 2, 11);
    }

    [Fact]
    public void AFlash_DoesNothingThroughAWall()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_steel"), b => b.Guard("g", "west", new Vector3(10f, 0f, 2f), 90f, Soldier()));
        GameSim sim = With(Arsenal.Flashbang, level, new Vector3(20f, 0f, 2f));
        Vector3 at = Throw(sim);
        Assert.True(Vector3.Distance(at, Body(sim, 0).Position) < GameSim.FlashMetres);
        Assert.False(sim.Guards.All[0].Blind);
    }

    [Fact]
    public void YourOwnFlash_WhitensTheView_ByHowNearAndWhichWayYouFace_AndItPasses()
    {
        // Thrown short, at the floor ahead.
        PlayerCommand down = PlayerCommand.Idle with { LookPitch = -0.9f };
        GameSim facing = With(Arsenal.Flashbang, Hall(_ => { }));
        facing.Step(down, Step);
        Vector3 at = Throw(facing);
        Assert.InRange(Vector3.Distance(at, facing.Player.Eye), 2f, GameSim.FlashMetres);
        Assert.True(facing.WhiteOut > 0.5f, $"{facing.WhiteOut}");
        Run(facing, GameSim.FlashWhiteSeconds + 0.1f);
        Assert.Equal(0f, facing.WhiteOut);

        // Back turned before it goes off.
        GameSim away = With(Arsenal.Flashbang, Hall(_ => { }));
        away.Step(down, Step);
        away.Step(Fire, Step);
        Run(away, 0.3f);
        away.Player.Place(away.Level,away.Player.Position, -MathF.PI / 2f);
        RunUntil(away, () => away.Events.Any(e => e.Kind == SimEventKind.BurstWentOff), 4f);
        Assert.Equal(0f, away.WhiteOut);

        // Held to the end: all of it, and no harm done.
        GameSim held = With(Arsenal.Flashbang, Hall(_ => { }));
        RunUntil(held, () => held.Events.Any(e => e.Kind == SimEventKind.BurstWentOff), 4f, Fire);
        Assert.Equal(1f, held.WhiteOut);
        Run(held, 1f);
        Assert.Equal(1f, held.WhiteOut);
        Assert.False(held.PlayerDead);
        Assert.Equal(1, held.Weapons.Current!.Magazine);
    }

    [Fact]
    public void ABystanderInAFlash_Cowers_UntilItPasses_AndIsUnhurt()
    {
        GameSim sim = With(Arsenal.Flashbang, Hall(b => b.Person("clerk", "hall", new Vector3(9f, 0f, 5f), 90f, "guard_cap", FigureRole.Civilian)));
        Throw(sim);
        Run(sim, 0.5f);
        Vector3 stood = sim.Figures.States[0].Position;
        Run(sim, 4f);
        Assert.Equal(PersonState.Cowering, sim.People.All[0].State);
        Assert.True(PlanDistance(stood, sim.Figures.States[0].Position) < 0.05f);
        Assert.Equal(Figures.FullHealth, sim.Figures.States[0].Health);
        Assert.False(sim.Figures.States[0].KnockedOut);
    }

    /// <summary>A hall where a guard and a bystander stand together, and nobody is to be hurt.</summary>
    private static Level StunHall(float x) => Hall(b =>
    {
        b.Guard("g", "hall", new Vector3(x, 0f, 4f), 90f, Soldier());
        b.Person("clerk", "hall", new Vector3(x, 0f, 6f), 90f, "guard_cap", FigureRole.Civilian);
        b.Mission = new MissionDef("Test");
    });

    [Fact]
    public void AStunGrenade_PutsGuardsAndBystandersDown_Unhurt_AndTheBystanderIsNoCasualty()
    {
        Vector3 lands = Throw(With(Arsenal.StunGrenade, Hall(_ => { })));
        GameSim sim = With(Arsenal.StunGrenade, StunHall(lands.X));
        Throw(sim);
        Run(sim, 1f);

        int guard = sim.Guards.All[0].Figure, clerk = sim.People.All[0].Figure;
        Assert.True(sim.Figures.States[guard].KnockedOut);
        Assert.True(sim.Figures.States[clerk].KnockedOut);
        Assert.Equal(Figures.FullHealth, sim.Figures.States[clerk].Health);
        Assert.Equal(0, sim.Mission.Stats.CiviliansHarmed);
        Assert.False(sim.PlayerDead);
    }

    [Fact]
    public void KnockingTheSameBystanderOutByHand_IsStillHarm()
    {
        GameSim sim = With(Arsenal.StunGrenade, StunHall(10f));
        sim.Figures.KnockOut(sim.People.All[0].Figure, sim.Seconds, sim.Events);
        Run(sim, 0.1f);
        Assert.Equal(1, sim.Mission.Stats.CiviliansHarmed);
    }

    [Fact]
    public void AStunGrenade_ReachesNoFurtherThanItSays()
    {
        Vector3 lands = Throw(With(Arsenal.StunGrenade, Hall(_ => { })));
        GameSim sim = With(Arsenal.StunGrenade, Hall(b => b.Guard("g", "hall", new Vector3(lands.X + GameSim.StunGrenadeMetres + 1f, 0f, 3f), 90f, Soldier())));
        sim.Guards.Frozen = true;
        Throw(sim);
        Assert.False(Body(sim, 0).KnockedOut);
    }

    [Fact]
    public void ASmokeBomb_GoesOffWhereItFirstLands_AndHidesTheRoomForEightSeconds_ThenIsGoneInTen()
    {
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier()));
        GameSim sim = With(Arsenal.SmokeBomb, level);
        sim.Guards.Frozen = true;
        sim.Step(Fire, Step);
        float took = RunUntil(sim, () => sim.State.Smoke[0] > 0f, 4f);
        Assert.InRange(took, 0.2f, 2f);
        Assert.Empty(sim.Thrown);

        Vector3 his = Body(sim, 0).Position + Vector3.UnitY * 1.7f;
        Assert.False(sim.Level.HasClearSight(sim.State, his, sim.Player.Eye, 0));
        Assert.True(sim.Level.HasLineOfSight(sim.State, his, sim.Player.Eye, 0));

        sim.Guards.Frozen = false;
        Run(sim, 7.8f);
        Assert.False(sim.Guards.All[0].SeesPlayer);
        Assert.False(sim.Level.HasClearSight(sim.State, his, sim.Player.Eye, 0));

        // Thin enough to see through, and still there; then gone.
        Run(sim, 0.4f);
        Assert.True(sim.State.Smoke[0] > 0f);
        Assert.True(sim.Level.HasClearSight(sim.State, his, sim.Player.Eye, 0));
        Run(sim, 2f);
        Assert.Equal(0f, sim.State.Smoke[0]);
    }

    [Fact]
    public void GuardsInSmoke_StopAndWanderAbout_AndDoNotGatherAtTheBomb()
    {
        for (uint seed = 1; seed <= 4; seed++)
        {
            float z = 1.5f + seed * 0.2f;
            GameSim sim = With(Arsenal.SmokeBomb, Hall(b =>
            {
                for (int i = 0; i < 5; i++)
                {
                    b.Guard($"g{i}", "hall", new Vector3(4f + i * 2.4f, 0f, i % 2 == 0 ? z : 10f - z), 90f, Soldier());
                }
            }));
            Vector3 bomb = Throw(sim);
            Vector3[] from = [.. Enumerable.Range(0, 5).Select(i => Body(sim, i).Position)];
            Run(sim, 0.2f);
            Assert.All(sim.Guards.All, guard => Assert.True(guard.Lost));

            float[] walked = new float[5];
            float fastest = 0f;
            for (float t = 0f; t < 7f; t += Step)
            {
                Vector3[] before = [.. Enumerable.Range(0, 5).Select(i => Body(sim, i).Position)];
                sim.Step(PlayerCommand.Idle, Step);
                for (int i = 0; i < 5; i++)
                {
                    float moved = PlanDistance(before[i], Body(sim, i).Position);
                    walked[i] += moved;
                    fastest = MathF.Max(fastest, moved / Step);
                }
            }

            Assert.All(walked, metres => Assert.True(metres > 0.8f, $"seed {seed}: one stood still ({metres:0.0} m)."));
            Assert.True(fastest < 1.5f, $"seed {seed}: somebody ran ({fastest:0.0} m/s).");
            Assert.True(Enumerable.Range(0, 5).Count(i => PlanDistance(Body(sim, i).Position, bomb) < 2f) <= 2, $"seed {seed}: gathered at the bomb.");

            // It lifts: they look about from where they are, and still don't gather.
            Run(sim, 3f);
            Assert.All(sim.Guards.All, guard => Assert.False(guard.Lost));
            float closest = float.MaxValue;
            for (int i = 0; i < 5; i++)
            {
                for (int k = i + 1; k < 5; k++)
                {
                    closest = MathF.Min(closest, PlanDistance(Body(sim, i).Position, Body(sim, k).Position));
                }
            }

            Assert.True(closest > 0.9f, $"seed {seed}: {closest:0.0} m apart.");
        }
    }

    [Fact]
    public void Smoke_FillsOneRoom_AndDoesNotGoThroughAnOpenDoor_ButHidesWhatIsBeyondIt()
    {
        Level level = TwoHalls(null, _ => { });
        GameSim sim = With(Arsenal.SmokeBomb, level, new Vector3(21f, 0f, 8f));
        Throw(sim);
        int west = level.FindRoom(new Vector3(5f, 1f, 5f)), east = level.FindRoom(new Vector3(18f, 1f, 5f));
        Assert.True(sim.State.Smoke[east] > 0f);
        Assert.Equal(0f, sim.State.Smoke[west]);

        // Within the clear room all is seen; from it into the smoke, and out of the smoke, nothing is.
        Vector3 a = new(2f, 1.6f, 5f), b = new(9f, 1.6f, 5f), c = new(20f, 1.6f, 5f);
        Assert.True(level.HasClearSight(sim.State, a, b, west));
        Assert.False(level.HasClearSight(sim.State, a, c, west));
        Assert.False(level.HasClearSight(sim.State, c, a, east));
        Assert.True(level.HasLineOfSight(sim.State, a, c, west));
    }

    [Fact]
    public void ActOnesGrenade_IsWhatItWas()
    {
        Assert.Equal(BurstKind.Blast, Arsenal.Grenade.Burst);
        GameSim sim = With(Arsenal.Grenade, Hall(_ => { }));
        sim.Step(Fire, Step);
        Assert.True(RunUntil(sim, () => sim.Events.Any(e => e.Kind == SimEventKind.Explosion), 6f) > 0f);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.BurstWentOff);
    }
}
