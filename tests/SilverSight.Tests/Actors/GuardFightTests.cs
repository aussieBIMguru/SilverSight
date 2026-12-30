using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>Guards that shoot (R6 P0 to P2): how often they hit, how they take turns, and what their bullets do.</summary>
public sealed class GuardFightTests
{
    /// <summary>Guards who shoot but stand still, so that nothing but distance decides how well.</summary>
    private static readonly GuardTuning Still = GuardTuning.Default with { FightMoves = false };

    /// <summary>A soldier at x = 5 facing east, and the player so many metres in front, unarmed and lit.</summary>
    private static GameSim Against(float metres, GuardTuning? tuning = null, GuardKind kind = GuardKind.Soldier, uint seed = 1, Difficulty? difficulty = null)
    {
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, new GuardDef(kind)));
        GameSim sim = new(level, new Vector3(5f + metres, 0f, 5f), MathF.PI / 2f, seed: seed, guardTuning: tuning ?? Still, difficulty: difficulty);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Holster }, Step);
        return sim;
    }

    /// <summary>Runs with the player topped up every step, so a long measurement isn't cut short by dying.</summary>
    private static List<SimEvent> Record(GameSim sim, float seconds, bool keepAlive = true, PlayerCommand? command = null)
    {
        List<SimEvent> all = [];
        for (int i = 0; i < (int)(seconds / Step); i++)
        {
            if (keepAlive)
            {
                sim.Vitals.Heal(100f);
            }

            sim.Step(command ?? PlayerCommand.Idle, Step);
            all.AddRange(sim.Events);
            Clear(sim);
        }

        return all;
    }

    [Fact]
    public void TheChanceToHit_IsOneSmoothCurveThroughTheTable()
    {
        Guards guards = Against(10f).Guards;

        Assert.Equal(0.7f, guards.HitChanceAt(3f), 3);
        Assert.Equal(0.45f, guards.HitChanceAt(8f), 3);
        Assert.Equal(0.25f, guards.HitChanceAt(15f), 3);
        Assert.Equal(0.08f, guards.HitChanceAt(30f), 3);
        Assert.InRange(guards.HitChanceAt(11.5f), 0.34f, 0.36f);
        Assert.Equal(0.7f, guards.HitChanceAt(1f));
    }

    [Theory]
    [InlineData(3f, 0.7f)]
    [InlineData(8f, 0.45f)]
    [InlineData(15f, 0.25f)]
    [InlineData(28f, 0.103f)]
    public void StandingStillInTheOpen_YouAreHitAsOftenAsTheTableSays_AndEveryHitIsARealBullet(float metres, float expected)
    {
        int shots = 0, hits = 0, hurts = 0;
        for (uint seed = 1; seed <= 3; seed++)
        {
            GameSim sim = Against(metres, seed: seed);
            List<SimEvent> events = Record(sim, 60f);
            shots += events.Count(e => e.Kind == SimEventKind.GuardFired);
            hits += events.Count(e => e.Kind == SimEventKind.GuardFired && e.Amount > 0f);
            hurts += events.Count(e => e.Kind == SimEventKind.PlayerHurt);
        }

        Assert.True(shots > 200, $"only {shots} shots in three minutes");
        Assert.InRange(hits / (float)shots, expected - 0.06f, expected + 0.06f);

        // Nothing is in the way, so every shot the dice called a hit landed, and no other did.
        Assert.Equal(hits, hurts);
    }

    [Fact]
    public void HeTakesHisReactionTime_ThenHisFirstShotAlwaysMisses()
    {
        for (uint seed = 1; seed <= 12; seed++)
        {
            GameSim sim = Against(3f, seed: seed);
            GuardState guard = sim.Guards.All[0];
            float spotted = RunUntil(sim, () => guard.HasSpotted, 5f);
            Assert.True(spotted > 0f);
            Clear(sim);

            SimEvent? first = null;
            float waited = 0f;
            while (first is null && waited < 3f)
            {
                sim.Step(PlayerCommand.Idle, Step);
                waited += Step;
                first = sim.Events.Cast<SimEvent?>().FirstOrDefault(e => e!.Value.Kind == SimEventKind.GuardFired);
                Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.PlayerHurt);
                Clear(sim);
            }

            Assert.NotNull(first);
            Assert.Equal(0f, first!.Value.Amount);
            Assert.InRange(waited, sim.Guards.Tuning.ReactionSeconds - 0.03f, sim.Guards.Tuning.ReactionSeconds + 0.1f);
        }
    }

    [Fact]
    public void ASoldierFiresBurstsOfTwoToFour_AnOfficerSingleShots_WithAPauseBetween()
    {
        foreach (GuardKind kind in new[] { GuardKind.Soldier, GuardKind.Officer })
        {
            GameSim sim = Against(10f, kind: kind);
            List<float> times = [];
            for (int i = 0; i < 60 * 40; i++)
            {
                sim.Vitals.Heal(100f);
                sim.Step(PlayerCommand.Idle, Step);
                if (sim.Events.Any(e => e.Kind == SimEventKind.GuardFired))
                {
                    times.Add(i * Step);
                }

                Clear(sim);
            }

            // Split into bursts wherever more than a third of a second passes between shots.
            List<int> bursts = [];
            List<float> gaps = [];
            int run = 1;
            for (int i = 1; i < times.Count; i++)
            {
                float gap = times[i] - times[i - 1];
                if (gap > 0.34f)
                {
                    bursts.Add(run);
                    gaps.Add(gap);
                    run = 1;
                }
                else
                {
                    run++;
                }
            }

            Assert.True(bursts.Count > 10);
            if (kind == GuardKind.Officer)
            {
                Assert.All(bursts, shots => Assert.Equal(1, shots));
            }
            else
            {
                Assert.All(bursts, shots => Assert.InRange(shots, 1, 4));
                Assert.Contains(2, bursts);
                Assert.Contains(4, bursts);
            }

            // 0.6 to 1.4 seconds between, or the 2.2 of a reload.
            Assert.All(gaps, gap => Assert.InRange(gap, 0.55f, sim.Guards.Tuning.ReloadSeconds + 1.6f));
        }
    }

    [Fact]
    public void HeReloadsWhenHisMagazineIsEmpty_AndYouCanHearIt()
    {
        GameSim sim = Against(10f, kind: GuardKind.Officer);
        List<SimEvent> events = Record(sim, 40f);

        int fired = events.Count(e => e.Kind == SimEventKind.GuardFired);
        int reloads = events.Count(e => e.Kind == SimEventKind.GuardReloading);
        Assert.True(reloads >= 2, $"{reloads} reloads in {fired} shots");

        // Seven rounds in the pistol: the first reload starts with the seventh shot.
        int firstReload = events.FindIndex(e => e.Kind == SimEventKind.GuardReloading);
        Assert.Equal(7, events.Take(firstReload + 1).Count(e => e.Kind == SimEventKind.GuardFired));
        Assert.Equal(reloads - (sim.Guards.All[0].ReloadLeft > 0f ? 1 : 0), events.Count(e => e.Kind == SimEventKind.GuardReloaded));
    }

    [Theory]
    [InlineData("agent", 14f * 0.6f)]
    [InlineData("secret", 14f)]
    [InlineData("covert", 14f * 1.3f)]
    public void ARifleRound_DoesFourteenToYou_TimesTheDifficulty(string difficulty, float expected)
    {
        GameSim sim = Against(3f, difficulty: Difficulty.Find(difficulty));
        float taken = 0f;
        for (int i = 0; i < 60 * 30 && taken <= 0f; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            foreach (SimEvent hurt in sim.Events.Where(e => e.Kind == SimEventKind.PlayerHurt))
            {
                taken = hurt.Amount;
            }

            Clear(sim);
        }

        // The first hit of all: nothing before it to halve it.
        Assert.Equal(expected, taken, 3);
    }

    [Fact]
    public void WhenYourHealthRunsOut_YouAreDown_NothingYouPressDoesAnything_AndTheyStopShooting()
    {
        GameSim sim = Against(3f);
        List<SimEvent> events = Record(sim, 40f, keepAlive: false);

        Assert.True(sim.PlayerDead);
        Assert.Single(events, e => e.Kind == SimEventKind.PlayerDied);
        Assert.True(sim.DeadSeconds > 0f);

        // Dead men don't walk, and nobody wastes bullets on them.
        Vector3 lay = sim.Player.Position;
        List<SimEvent> after = Record(sim, 6f, keepAlive: false, command: new PlayerCommand(new Vector2(0f, 1f), 0.5f, 0f, CommandButtons.Fire));
        Assert.True(PlanDistance(lay, sim.Player.Position) < 0.05f);
        Assert.DoesNotContain(after, e => e.Kind is SimEventKind.GuardFired or SimEventKind.ShotFired);
        Assert.Equal(0, sim.Guards.FiringNow);
        Assert.Contains(sim.Guards.All[0].Mind, new[] { GuardMind.Post, GuardMind.Patrol });
    }

    [Fact]
    public void NoMoreThanThreeFireAtOnce_AndTheTurnPassesRound()
    {
        Level level = Hall(b =>
        {
            for (int i = 0; i < 5; i++)
            {
                b.Guard($"g{i}", "hall", new Vector3(5f, 0f, 1.5f + i * 1.75f), -90f, Soldier());
            }
        });
        GameSim sim = new(level, new Vector3(17f, 0f, 5f), MathF.PI / 2f, guardTuning: Still);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Holster }, Step);
        HashSet<int> fired = [];
        int most = 0;
        for (int i = 0; i < 60 * 30; i++)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
            most = Math.Max(most, sim.Guards.FiringNow);
            Assert.Equal(sim.Guards.All.Count(guard => guard.Firing), sim.Guards.FiringNow);
            foreach (SimEvent shot in sim.Events.Where(e => e.Kind == SimEventKind.GuardFired))
            {
                fired.Add(shot.Subject);
            }

            Clear(sim);
        }

        Assert.Equal(3, most);
        Assert.Equal(5, fired.Count);
    }

    [Fact]
    public void WithAFriendInTheLane_HeHoldsHisFire()
    {
        // Two in a line with the player: the one behind has his friend's back square in his sights.
        Level level = Hall(b =>
        {
            b.Guard("front", "hall", new Vector3(8f, 0f, 5f), -90f, Soldier());
            b.Guard("behind", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
        });
        GameSim sim = new(level, new Vector3(18f, 0f, 5f), MathF.PI / 2f, guardTuning: Still);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Holster }, Step);

        List<SimEvent> events = Record(sim, 25f);

        int behind = sim.Guards.All[1].Figure, front = sim.Guards.All[0].Figure;
        Assert.True(events.Count(e => e.Kind == SimEventKind.GuardFired && e.Subject == front) > 10);
        Assert.DoesNotContain(events, e => e.Kind == SimEventKind.GuardFired && e.Subject == behind);
        Assert.Equal(Figures.FullHealth, Body(sim, 0).Health);
    }

    [Fact]
    public void LeftToMoveAbout_TheOneBehindStepsOutAndGetsHisShot()
    {
        Level level = Hall(b =>
        {
            b.Guard("front", "hall", new Vector3(8f, 0f, 5f), -90f, Soldier());
            b.Guard("behind", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
        });
        GameSim sim = new(level, new Vector3(18f, 0f, 5f), MathF.PI / 2f);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Holster }, Step);

        List<SimEvent> events = Record(sim, 40f);

        Assert.Contains(events, e => e.Kind == SimEventKind.GuardFired && e.Subject == sim.Guards.All[1].Figure);
    }

    [Fact]
    public void AStrayBullet_HitsAFriendLikeAnyoneElse_AndHeSaysSo()
    {
        Level level = Hall(b =>
        {
            b.Guard("shooter", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
            b.Guard("friend", "hall", new Vector3(9f, 0f, 5f), -90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));
        Vector3 muzzle = sim.Guards.MuzzleOf(0);

        sim.Guards.Shots.Add(new GuardShot(0, muzzle, Vector3.Normalize(new Vector3(9f, 1.2f, 5f) - muzzle), 7f, "kolt_varga_74"));
        sim.Step(PlayerCommand.Idle, Step);

        Assert.True(Body(sim, 1).Health < Figures.FullHealth);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.FigureFlinched && e.Subject == sim.Guards.All[1].Figure);
        Assert.Contains(sim.Guards.Spoken, line => GuardLines.WatchIt.Contains(line.Text));

        // Struck again straight away, nobody says it twice (R56: a field full of men said nothing else).
        sim.Guards.Spoken.Clear();
        sim.Guards.Shots.Add(new GuardShot(0, muzzle, Vector3.Normalize(new Vector3(9f, 1.2f, 5f) - muzzle), 7f, "kolt_varga_74"));
        sim.Step(PlayerCommand.Idle, Step);
        Assert.DoesNotContain(sim.Guards.Spoken, line => GuardLines.WatchIt.Contains(line.Text));

        // Nobody takes it for the enemy: he doesn't go hunting.
        Run(sim, 2f);
        Assert.Contains(sim.Guards.All[1].Mind, new[] { GuardMind.Post, GuardMind.Patrol });
        Assert.False(sim.Guards.All[1].HasSpotted);
    }

    [Fact]
    public void ACrate_StopsABulletMeantForYou()
    {
        Level level = Hall(b =>
        {
            b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
            b.Prop("crate", "hall", new Vector3(9f, 0f, 4f), new Vector3(10f, 2.4f, 6f), "crate_wood");
        });
        GameSim sim = Start(level, new Vector3(13f, 0f, 5f));
        Vector3 muzzle = sim.Guards.MuzzleOf(0);

        // Aimed straight at the player's chest, with the crate between.
        sim.Guards.Shots.Add(new GuardShot(0, muzzle, Vector3.Normalize(new Vector3(13f, 1.1f, 5f) - muzzle), 7f, "kolt_varga_74"));
        sim.Step(PlayerCommand.Idle, Step);

        Assert.Equal(100f, sim.Vitals.Health);
        SimEvent mark = Assert.Single(sim.Events, e => e.Kind == SimEventKind.BulletHit);
        Assert.Equal((int)SurfaceKind.Wood, mark.Detail);

        // The same shot with nothing in the way.
        Clear(sim);
        Vector3 aside = muzzle + new Vector3(0f, 0f, 4f);
        sim.Guards.Shots.Add(new GuardShot(0, aside, Vector3.Normalize(new Vector3(13f, 1.1f, 5f) - aside), 14f, "kolt_varga_74"));
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(86f, sim.Vitals.Health);
    }

    [Fact]
    public void AGuardHitInTheMiddleOfABurst_StopsFiring()
    {
        GameSim sim = Against(8f);
        GuardState guard = sim.Guards.All[0];
        bool midBurst = false;
        for (int i = 0; i < 60 * 20 && !midBurst; i++)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
            midBurst = guard.Firing;
            Clear(sim);
        }

        Assert.True(midBurst);
        sim.Guards.OnStruck(0, sim.Player.Position, sim.Seconds, sim.Events);

        Assert.False(guard.Firing);
        Assert.Equal(0, sim.Guards.FiringNow);
        List<SimEvent> during = Record(sim, 0.5f);
        Assert.DoesNotContain(during, e => e.Kind == SimEventKind.GuardFired);
    }

    [Fact]
    public void InAFight_HeKneels_Sidesteps_Advances_AndNowAndThenRolls_ButNeverTwiceRunning()
    {
        HashSet<FightMove> seen = [];
        List<FightMove> order = [];
        for (uint seed = 1; seed <= 4; seed++)
        {
            GameSim sim = Against(16f, GuardTuning.Default, seed: seed);
            GuardState guard = sim.Guards.All[0];
            FightMove last = FightMove.Stand;
            for (int i = 0; i < 60 * 60; i++)
            {
                sim.Vitals.Heal(100f);
                sim.Step(PlayerCommand.Idle, Step);
                Clear(sim);
                Assert.False(guard.Move == FightMove.Roll && guard.LastMove == FightMove.Roll, "he rolled twice running");
                if (guard.Mind == GuardMind.Spotted && guard.Move != last)
                {
                    last = guard.Move;
                    seen.Add(last);
                    order.Add(last);
                }
            }

            // He started 16 m off and has come in to about six.
            float distance = PlanDistance(Body(sim, 0).Position, sim.Player.Position);
            Assert.InRange(distance, 3f, 9.5f);
        }

        // All five moves turn up over four minutes of fighting, the roll least of all.
        Assert.Equal(5, seen.Count);
        Assert.True(order.Count(move => move == FightMove.Roll) < order.Count(move => move == FightMove.Kneel));
    }

    [Theory]
    [InlineData("agent", 1.2f, 80f)]
    [InlineData("secret", 0.7f, 100f)]
    [InlineData("covert", 0.35f, 125f)]
    public void Difficulty_SetsHowQuickAndHowToughHeIs(string name, float reaction, float health)
    {
        GameSim sim = Against(8f, difficulty: Difficulty.Find(name));

        Assert.Equal(reaction, sim.Guards.Tuning.ReactionSeconds);
        Assert.Equal(health, Body(sim, 0).Health);
        Assert.Equal(sim.Difficulty.Accuracy, sim.Guards.Tuning.AccuracyScale);

        // And how soon he notices: Agent's guards take 1.7 times as long, Covert Agent's half.
        float expected = sim.Guards.NoticeSecondsAt(8f) * sim.Difficulty.NoticeTime;
        Assert.InRange(RunUntil(sim, () => sim.Guards.All[0].HasSpotted, 6f), expected - 0.05f, expected + 0.15f);
    }
}
