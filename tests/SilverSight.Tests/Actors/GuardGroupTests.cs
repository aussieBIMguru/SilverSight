using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>
/// R39: guards answer fire as a group. Everybody a shot concerns knows it; a few close in together and stop
/// short; the rest hold; one man kneels over a body and the others search; and a bullet in the head of a man
/// who knows may only stagger him.
/// </summary>
public sealed class GuardGroupTests
{
    private static readonly BodyHit Chest = new(BodyPart.Torso, 8f, new Vector3(0f, 0.3f, 0f), Vector3.UnitZ);
    private static readonly BodyHit Head = new(BodyPart.Head, 8f, Vector3.Zero, Vector3.UnitZ);

    /// <summary>Puts a silent round into a guard: nothing is heard, so only what is seen or close by tells anyone.</summary>
    private static FigureHit Shoot(GameSim sim, int guard, Vector3 from, float damage = 25f, bool head = false, WeaponDefinition? gun = null)
    {
        int figure = sim.Guards.All[guard].Figure;
        Vector3 at = Body(sim, guard).Position + Vector3.UnitY * 1.2f, direction = Vector3.Normalize(at - from);
        BodyHit hit = head ? Head : Chest;
        bool staggers = head && sim.Guards.HeadShotStaggers(figure, gun ?? Arsenal.HaldenS);
        FigureHit result = sim.Figures.ApplyHit(figure, hit, damage, direction, at, sim.Seconds, sim.Events, headStaggers: staggers);
        sim.Guards.OnShot(figure, result, hit.Part, hit.LocalPoint, direction, from, damage, sim.Events);
        return result;
    }

    private static float YawTo(Vector3 from, Vector3 to) => MathF.Atan2(-(to.X - from.X), -(to.Z - from.Z));

    // ── Knowing ───────────────────────────────────────────────────────────────────────────────────────

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AManHitCloseBehindAnother_IsKnownToHim_WhetherOrNotHeFalls(bool falls)
    {
        // Both face east; the victim is three metres behind the other, who never sees it.
        Level level = Hall(b =>
        {
            b.Guard("ahead", "hall", new Vector3(8f, 0f, 5f), -90f, Soldier());
            b.Guard("victim", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));
        Vector3 from = new(1f, 1.6f, 2f);

        FigureHit hit = Shoot(sim, 1, from, falls ? 500f : 25f);

        Assert.Equal(falls, hit.WentDown);
        Assert.True(sim.Guards.All[0].UnderFire);
        Assert.Equal(GuardMind.Investigate, sim.Guards.All[0].Mind);
        Assert.True(PlanDistance(sim.Guards.All[0].Interest, from) < 0.1f);
    }

    [Fact]
    public void ARoundPastHisEar_TellsHim_AndOneAcrossTheHall_OrBehindAWall_DoesNot()
    {
        Level level = TwoHalls(null, b =>
        {
            b.Guard("near", "west", new Vector3(8f, 0f, 2f), -90f, Soldier());
            b.Guard("across", "west", new Vector3(8f, 0f, 8.5f), -90f, Soldier());
            b.Guard("next door", "east", new Vector3(13f, 0f, 2f), 90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(23f, 0f, 9f));

        // Down the hall a metre to one side of the first, into the wall beyond.
        sim.Guards.OnRoundPassed(new Vector3(1f, 1.6f, 1f), new Vector3(12f, 1.6f, 1f), struck: -1);

        Assert.True(sim.Guards.All[0].UnderFire);
        Assert.False(sim.Guards.All[1].UnderFire);
        Assert.False(sim.Guards.All[2].UnderFire);
    }

    [Fact]
    public void ASilencedMissBesideHim_FiredForReal_IsNoticed()
    {
        // The player five metres off, too far to hear a silenced gun, fires past a man looking the other way.
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(15f, 0f, 5f), -90f, Soldier()));
        GameSim sim = Start(level, new Vector3(8f, 0f, 4f), yawDegrees: -90f, gunAway: false);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 2 }, Step);
        Run(sim, 1.5f);
        Assert.False(sim.Guards.All[0].Alert);

        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);

        Assert.Equal(100f, Body(sim, 0).Health);
        Assert.True(sim.Guards.All[0].UnderFire);
    }

    [Fact]
    public void AStrikeOrAKnife_CloseBehindAMan_StillTellsHimNothing()
    {
        Level level = Hall(b =>
        {
            b.Guard("ahead", "hall", new Vector3(8f, 0f, 5f), -90f, Soldier());
            b.Guard("struck", "hall", new Vector3(5f, 0f, 4f), -90f, Soldier());
            b.Guard("knifed", "hall", new Vector3(5f, 0f, 6f), -90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));

        sim.Guards.OnStruck(sim.Guards.All[1].Figure, new Vector3(4f, 0f, 4f), sim.Seconds, sim.Events);
        sim.Guards.OnSlashed(sim.Guards.All[2].Figure, new Vector3(4f, 0f, 6f), Arsenal.Knife.Damage, sim.Seconds, sim.Events);
        StepGuards(sim, Gone, 1f);

        Assert.True(Body(sim, 1).IsDown && Body(sim, 2).IsDown);
        Assert.False(sim.Guards.All[0].Alert);
        Assert.False(sim.Guards.All[0].UnderFire);
        Assert.Equal(GuardMind.Post, sim.Guards.All[0].Mind);
    }

    // ── Holding, and closing in ───────────────────────────────────────────────────────────────────────

    /// <summary>Six men in the east room, strung out from the door; the two furthest have a round to walk.</summary>
    private static Level Garrison() => TwoHalls(null, b =>
    {
        b.Pad("a", "east", new Vector3(22f, 0f, 2f), 0f);
        b.Pad("b", "east", new Vector3(22f, 0f, 8f), 0f);
        for (int i = 0; i < 6; i++)
        {
            b.Guard($"g{i}", "east", new Vector3(14f + i * 1.7f, 0f, 2f + (i % 2) * 5f), 0f, i >= 4 ? Soldier("a", "b") : Soldier());
        }
    });

    [Fact]
    public void ThreeGo_NearlyLevel_AndStopShort_WhileEveryoneElseStandsWithHisGunOnThePlace()
    {
        GameSim sim = Start(Garrison(), new Vector3(39f, 0f, 9f));
        Vector3 from = new(1.5f, 0f, 5f);
        int room = sim.Level.RoomIndex("west");
        sim.Guards.OnNoise(from, room, 60f, gunshot: true);

        int[] team = [.. Enumerable.Range(0, 6).Where(i => sim.Guards.All[i].Mind == GuardMind.Investigate)];
        int[] rest = [.. Enumerable.Range(0, 6).Except(team)];
        Assert.Equal(3, team.Length);
        Assert.All(rest, i => Assert.Equal(GuardMind.Cover, sim.Guards.All[i].Mind));

        // Until the first of them starts to search, nobody walks up to the place, and when they stop they are close together.
        StepGuards(sim, Gone, 1f);
        Assert.All(rest, i => Assert.True(MathF.Abs(MathF.IEEERemainder(Body(sim, i).Yaw - YawTo(Body(sim, i).Position, from), MathF.Tau)) < 0.1f, "facing it"));
        float nearest = float.MaxValue;
        float took = StepGuardsUntil(sim, Gone, () =>
        {
            nearest = MathF.Min(nearest, team.Min(i => PlanDistance(Body(sim, i).Position, from)));
            return team.Any(i => sim.Guards.All[i].Mind == GuardMind.Search);
        }, 25f);
        Assert.True(took > 0f, "they never got there");
        Assert.InRange(nearest, sim.Guards.Tuning.CloseInStopMetres - 1f, sim.Guards.Tuning.CloseInStopMetres + 0.5f);
        float spread = team.Max(i => PlanDistance(Body(sim, i).Position, from)) - team.Min(i => PlanDistance(Body(sim, i).Position, from));
        Assert.True(spread < 5.5f, $"strung out over {spread:0.0} m");
        Assert.All(rest, i => Assert.Equal(GuardMind.Cover, sim.Guards.All[i].Mind));

        // And it all ends: everyone goes back to what he was doing, wary.
        StepGuards(sim, Gone, 120f);
        Assert.All(sim.Guards.All, guard => Assert.True(guard.Mind is GuardMind.Post or GuardMind.Patrol, guard.Mind.ToString()));
        Assert.All(sim.Guards.All, guard => Assert.True(guard.Wary));
    }

    [Fact]
    public void WhileAnyOfThemIsUp_NobodyFollowsOneByOne_AndWhenAllAreDown_TheNextComeTogether()
    {
        GameSim sim = Start(Garrison(), new Vector3(39f, 0f, 9f));
        Vector3 from = new(1.5f, 0f, 5f);
        int room = sim.Level.RoomIndex("west");
        sim.Guards.OnNoise(from, room, 60f, gunshot: true);
        int[] team = [.. Enumerable.Range(0, 6).Where(i => sim.Guards.All[i].Mind == GuardMind.Investigate)];
        StepGuards(sim, Gone, sim.Guards.Tuning.TeamFormSeconds + 0.5f);

        // Two of the three go down, and there is more firing: the third is not topped up.
        sim.Figures.Hurt(sim.Guards.All[team[0]].Figure, 500f, sim.Seconds, sim.Events);
        sim.Figures.Hurt(sim.Guards.All[team[1]].Figure, 500f, sim.Seconds, sim.Events);
        StepGuards(sim, Gone, 0.1f);
        sim.Guards.OnNoise(from, room, 60f, gunshot: true);
        Assert.Equal(3, sim.Guards.All.Count(guard => guard.Mind == GuardMind.Cover));

        // The last goes down without a sound. The other three come, all at once.
        sim.Figures.Hurt(sim.Guards.All[team[2]].Figure, 500f, sim.Seconds, sim.Events);
        StepGuards(sim, Gone, sim.Guards.Tuning.NextTeamSeconds - 0.5f);
        Assert.Equal(3, sim.Guards.All.Count(guard => guard.Mind == GuardMind.Cover));
        StepGuards(sim, Gone, 1f);
        Assert.Equal(3, sim.Guards.All.Count(guard => guard.Mind == GuardMind.Investigate));
    }

    // ── Bodies ────────────────────────────────────────────────────────────────────────────────────────

    [Fact]
    public void OneManKneelsOverABody_AndTheRestSearch_WithoutGatheringRoundIt()
    {
        // Four who can all see where a fifth is knocked out without a sound.
        Level level = TwoHalls(null, b =>
        {
            for (int i = 0; i < 4; i++)
            {
                b.Guard($"g{i}", "east", new Vector3(14f, 0f, 1.5f + i * 2.2f), -90f, Soldier());
            }

            b.Guard("victim", "east", new Vector3(21f, 0f, 5f), 90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(1f, 0f, 9f));
        sim.Guards.OnStruck(sim.Guards.All[4].Figure, new Vector3(22f, 0f, 5f), sim.Seconds, sim.Events);
        Clear(sim);

        HashSet<int> knelt = [];
        int mostRound = 0;
        for (int i = 0; i < 60 * 30; i++)
        {
            StepGuards(sim, Gone, Step);
            knelt.UnionWith(Enumerable.Range(0, 4).Where(g => sim.Guards.All[g].Mind == GuardMind.CheckBody));
            mostRound = Math.Max(mostRound, Enumerable.Range(0, 4).Count(g => PlanDistance(Body(sim, g).Position, Body(sim, 4).Position) < 2f));
        }

        Assert.Single(knelt);
        Assert.Single(sim.Guards.Spoken, line => GuardLines.Body.Contains(line.Text));
        Assert.True(mostRound <= 2, $"{mostRound} of them stood round it");
        Assert.All(sim.Guards.All.Take(4), guard => Assert.True(guard.Alert));
    }

    [Fact]
    public void UnderFire_NobodyKneelsOverTheDead()
    {
        Level level = Hall(b =>
        {
            b.Guard("a", "hall", new Vector3(10f, 0f, 3f), -90f, Soldier());
            b.Guard("b", "hall", new Vector3(10f, 0f, 7f), -90f, Soldier());
            b.Guard("victim", "hall", new Vector3(14f, 0f, 5f), -90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));
        Shoot(sim, 2, new Vector3(36f, 1.6f, 5f), 500f);

        bool knelt = false;
        for (int i = 0; i < 60 * 15; i++)
        {
            StepGuards(sim, Gone, Step);
            knelt |= sim.Guards.All.Any(guard => guard.Mind == GuardMind.CheckBody);
        }

        Assert.False(knelt);
        Assert.DoesNotContain(sim.Guards.Spoken, line => GuardLines.Body.Contains(line.Text));
    }

    // ── Head shots ────────────────────────────────────────────────────────────────────────────────────

    /// <summary>The middle setting with only the chance of a stagger changed: a difficulty's numbers are laid over the tuning's.</summary>
    private static Difficulty Staggers(float chance) => Difficulty.SecretAgent with { HeadStaggerChance = chance };

    private static GameSim HeadShotSim(float chance, uint seed = 1) => Start(
        Hall(b => b.Guard("g", "hall", new Vector3(10f, 0f, 5f), -90f, Soldier())), new Vector3(39f, 0f, 9f),
        seed: seed, difficulty: Staggers(chance));

    private static void MakeHimKnow(GameSim sim)
    {
        sim.Guards.OnRoundPassed(new Vector3(36f, 1.6f, 4.5f), new Vector3(0f, 1.6f, 4.5f), struck: -1);
        StepGuards(sim, Gone, 0.5f);
        Assert.True(sim.Guards.KnowsOfAttack(0));
    }

    [Fact]
    public void TheClearancesAre_NeverHalfAndAlways()
    {
        Assert.Equal([0f, 0.5f, 1f], Difficulty.All.Select(difficulty => GuardTuning.Default.For(difficulty).HeadStaggerChance));
    }

    [Fact]
    public void OnCovert_AManWhoKnows_StaggersOnce_AndTheNextKills_AndOneWhoDoesNotKnow_Dies()
    {
        Vector3 from = new(30f, 1.6f, 5f);
        GameSim unaware = HeadShotSim(1f);
        Assert.True(Shoot(unaware, 0, from, head: true).WentDown);

        GameSim sim = HeadShotSim(1f);
        MakeHimKnow(sim);
        FigureHit first = Shoot(sim, 0, from, head: true);
        Assert.True(first.Staggered);
        Assert.False(first.WentDown);
        Assert.True(sim.Guards.All[0].Staggered);

        // For about a second he does nothing whatever.
        Vector3 at = Body(sim, 0).Position;
        Clear(sim);
        StepGuards(sim, PlayerAt(sim, new Vector3(16f, 0f, 5f), 90f), 0.9f);
        Assert.True(sim.Guards.All[0].Staggered);
        Assert.Empty(sim.Guards.Spoken);
        Assert.True(PlanDistance(Body(sim, 0).Position, at) < 0.3f);

        // The second kills, now or long afterwards.
        StepGuards(sim, Gone, 5f);
        Assert.False(sim.Guards.All[0].Staggered);
        Assert.True(Shoot(sim, 0, from, head: true).WentDown);
    }

    [Fact]
    public void OnAgent_ItAlwaysKills_AndOnSecretAgent_AboutHalfTheTime()
    {
        Vector3 from = new(30f, 1.6f, 5f);
        int agent = 0, secret = 0;
        for (uint seed = 1; seed <= 60; seed++)
        {
            GameSim easy = HeadShotSim(0f, seed), middle = HeadShotSim(0.5f, seed);
            MakeHimKnow(easy);
            MakeHimKnow(middle);
            agent += Shoot(easy, 0, from, head: true).WentDown ? 1 : 0;
            secret += Shoot(middle, 0, from, head: true).WentDown ? 1 : 0;
        }

        Assert.Equal(60, agent);
        Assert.InRange(secret, 18, 42);
    }

    [Fact]
    public void BigGunsAlwaysKill_AndTheRestCanStagger()
    {
        Assert.Equal(["kolt_varga_74", "longacre", "longacre_s", "opus_magnum"],
            Arsenal.All.Append(Arsenal.LongacreQuiet).Where(gun => gun.HeadAlwaysKills).Select(gun => gun.Id).Order());

        foreach (WeaponDefinition gun in (WeaponDefinition[])[Arsenal.KoltVarga74, Arsenal.Longacre, Arsenal.LongacreQuiet, Arsenal.OpusMagnum])
        {
            GameSim sim = HeadShotSim(1f);
            MakeHimKnow(sim);
            Assert.True(Shoot(sim, 0, new Vector3(30f, 1.6f, 5f), gun.Damage, head: true, gun).WentDown, gun.Id);
        }

        foreach (WeaponDefinition gun in (WeaponDefinition[])[Arsenal.Wren9, Arsenal.HaldenS, Arsenal.Krieg, Arsenal.KriegQuiet])
        {
            GameSim sim = HeadShotSim(1f);
            MakeHimKnow(sim);
            Assert.True(Shoot(sim, 0, new Vector3(30f, 1.6f, 5f), gun.Damage, head: true, gun).Staggered, gun.Id);
        }
    }

    [Theory]
    [InlineData(0.3f, true)]
    [InlineData(0f, false)]
    public void ALoudShotThatIsTheFirstHeKnowsOfIt_StillKills_FiredForReal(float takesItInAfter, bool dies)
    {
        // He hears the Wren in the same instant it hits him: that doesn't make him a man who knew. (With no
        // time to take it in, he would have been let off: that is what the number is for.)
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(12f, 0f, 5f), -90f, Soldier()));
        GameSim sim = Start(level, new Vector3(5f, 0f, 5f), yawDegrees: -90f, gunAway: false,
            tuning: Quiet with { KnowsAfterSeconds = takesItInAfter }, difficulty: Staggers(1f));
        FigureState body = Body(sim, 0);
        Vector3 to = body.Position + Vector3.UnitY * 1.68f - sim.ViewEye;
        float pitch = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) - sim.Player.Pitch;
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, Step);
        Run(sim, 1f);
        sim.Step(new PlayerCommand(Vector2.Zero, 0f, pitch, CommandButtons.Aim), Step);
        Run(sim, 0.5f, PlayerCommand.Idle with { Buttons = CommandButtons.Aim });

        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Aim | CommandButtons.Fire }, Step);

        Assert.True(sim.Guards.All[0].UnderFire, "the shot was heard");
        Assert.True(body.Health < 100f, "it should have hit him");
        Assert.Equal(dies, body.IsDown);
        Assert.Equal(!dies, sim.Guards.All[0].Staggered);
    }

    [Fact]
    public void AManRunningForTheAlarm_IsStoppedByAStagger()
    {
        Level level = Hall(b =>
        {
            b.Guard("g", "hall", new Vector3(10f, 0f, 5f), -90f, Soldier());
            b.Guard("victim", "hall", new Vector3(13f, 0f, 6f), 0f, Soldier());
            b.Button("alarm", "hall", new Vector3(0.03f, 1.3f, 5f), ButtonAction.Alarm, "button_hurt");
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f), tuning: Quiet with { BodyRaisesAlarm = true }, difficulty: Staggers(1f));
        sim.Guards.OnStruck(sim.Guards.All[1].Figure, new Vector3(13f, 0f, 7f), sim.Seconds, sim.Events);
        Assert.True(StepGuardsUntil(sim, Gone, () => sim.Guards.All[0].Mind == GuardMind.RunForAlarm, 15f) > 0f);
        sim.Guards.OnRoundPassed(new Vector3(36f, 1.6f, 5f), new Vector3(0f, 1.6f, 5f), struck: -1);
        StepGuards(sim, Gone, 0.5f);

        Assert.True(Shoot(sim, 0, new Vector3(30f, 1.6f, 5f), head: true).Staggered);
        Vector3 at = Body(sim, 0).Position;
        StepGuards(sim, Gone, 1f);
        Assert.True(PlanDistance(Body(sim, 0).Position, at) < 1f, "he ran on");
        Assert.False(sim.Guards.AlarmOn);
        Assert.True(Shoot(sim, 0, new Vector3(30f, 1.6f, 5f), head: true).WentDown);
    }
}
