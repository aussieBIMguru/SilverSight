using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>What guards decide (R5 P5): a test for every arrow between their states, and a way out of each.</summary>
public sealed class GuardMindTests
{
    private static readonly Vector3 Post = new(5f, 0f, 5f);

    /// <summary>One guard at his post at x = 5 facing east, and an alarm button on the west wall behind him.</summary>
    private static Level OneGuard(Action<LevelBuilder>? extras = null, bool alarm = true) => Hall(b =>
    {
        b.Pad("post", "hall", Post, -90f);
        b.Guard("g", "hall", Post, -90f, Soldier("post"));
        if (alarm)
        {
            b.Button("alarm", "hall", new Vector3(0.03f, 1.3f, 8f), ButtonAction.Alarm, "button_hurt");
        }

        extras?.Invoke(b);
    });

    private static bool Said(GameSim sim, string[] lines, bool shout) =>
        sim.Guards.Spoken.Any(line => lines.Contains(line.Text) && line.Shout == shout);

    private static void ShootGunHand(GameSim sim, int guard, Vector3 from)
    {
        FigureState body = Body(sim, guard);
        Vector3 direction = Vector3.Normalize(body.Position - from) with { Y = 0f };
        BodyHit hit = new(BodyPart.HandRight, 6f, new Vector3(0f, -0.05f, 0f), -Vector3.UnitZ);
        int figure = sim.Guards.All[guard].Figure;
        FigureHit result = sim.Figures.ApplyHit(figure, hit, 10f, direction, body.Position + Vector3.UnitY, sim.Seconds, sim.Events);
        sim.Guards.OnShot(figure, result, hit.Part, hit.LocalPoint, direction, from, 10f, sim.Events);
    }

    [Fact]
    public void AsHisNoticeFills_HeStopsAndLooks_ThenComesWithHisGunHalfUp_ThenShouts()
    {
        GameSim sim = Start(OneGuard(), new Vector3(27f, 0f, 5f));
        GuardState guard = sim.Guards.All[0];

        Assert.True(RunUntil(sim, () => guard.Notice >= 0.35f, 5f) > 0f);
        Run(sim, Step * 2f);
        Assert.Equal(GuardMind.Curious, guard.Mind);
        Assert.True(Said(sim, GuardLines.Curious, shout: false));
        Assert.Equal(0f, guard.WishSpeed);

        Assert.True(RunUntil(sim, () => guard.Notice >= 0.7f, 5f) > 0f);
        Run(sim, Step * 2f);
        Assert.Equal(GuardMind.Investigate, guard.Mind);
        Assert.True(Said(sim, GuardLines.Suspicious, shout: false));
        Assert.Equal(sim.Guards.Tuning.WarySpeed, guard.WishSpeed);
        Assert.True(PlanDistance(guard.Path.Goal, sim.Player.Position) < 0.5f, "he walks towards where he saw you");
        Run(sim, 0.25f);
        Assert.True(Body(sim, 0).ArmsWeight > 0.5f, "his gun should be coming up");

        Assert.True(RunUntil(sim, () => guard.HasSpotted, 5f) > 0f);
        Assert.Equal(GuardMind.Spotted, guard.Mind);
        Assert.True(Said(sim, GuardLines.Spotted, shout: true));
        Assert.True(guard.Alert);
    }

    [Fact]
    public void AGlimpseThatComesToNothing_AndHeGoesBackToHisRound()
    {
        Level level = Hall(b =>
        {
            b.Pad("a", "hall", new Vector3(5f, 0f, 5f), -90f);
            b.Pad("b", "hall", new Vector3(12f, 0f, 5f), 90f);
            b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier("a", "b"));
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];
        guard.Notice = 0.45f;
        guard.Interest = new Vector3(9f, 0f, 9f);

        StepGuards(sim, Gone, 0.1f);
        Assert.Equal(GuardMind.Curious, guard.Mind);

        // The notice drains at 0.22 a second; below 0.14 he shrugs it off.
        StepGuards(sim, Gone, 2.5f);
        Assert.Equal(0f, guard.Notice, 2);
        Assert.Contains(guard.Mind, new[] { GuardMind.Post, GuardMind.Patrol });
        Assert.False(guard.Wary);

        // And the patrol carries on to the far pad.
        StepGuards(sim, Gone, 12f);
        Assert.True(PlanDistance(Body(sim, 0).Position, new Vector3(12f, 0f, 5f)) < 0.7f, $"he is at {Body(sim, 0).Position}");
    }

    [Fact]
    public void Spotted_HeComesToAFewMetresOff_AndKeepsHisGunOnYou()
    {
        GameSim sim = Start(OneGuard(), new Vector3(20f, 0f, 6f));
        GuardState guard = sim.Guards.All[0];

        Assert.True(RunUntil(sim, () => guard.HasSpotted, 5f) > 0f);
        Run(sim, 9f);

        FigureState body = Body(sim, 0);
        Assert.Equal(GuardMind.Spotted, guard.Mind);
        Assert.InRange(PlanDistance(body.Position, sim.Player.Position), 4f, sim.Guards.Tuning.FollowMetres + 0.8f);
        Assert.Equal(0f, guard.Speed);
        Assert.Equal(1f, body.ArmsWeight);
        Vector3 to = sim.Player.Position - body.Position;
        Assert.True(MathF.Abs(MathF.IEEERemainder(body.Yaw - MathF.Atan2(-to.X, -to.Z), MathF.Tau)) < 0.15f, "he should be facing the player");

        // In this round he doesn't shoot.
        Assert.Equal(100f, sim.Vitals.Health);
    }

    [Fact]
    public void LosingYou_HeGoesToWhereHeLastSawYou_Searches_GivesUp_AndIsWarierFromThenOn()
    {
        Level level = TwoHalls(null, b =>
        {
            b.Pad("post", "west", new Vector3(3f, 0f, 5f), -90f);
            b.Guard("g", "west", new Vector3(3f, 0f, 5f), -90f, Soldier("post"));
        });
        GameSim sim = Start(level, new Vector3(23f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];
        Vector3 seenAt = new(9f, 0f, 5f);

        Assert.True(StepGuardsUntil(sim, PlayerAt(sim, seenAt), () => guard.HasSpotted, 5f) > 0f);
        Clear(sim);

        // Gone. Four seconds later he stops following and starts to search.
        Assert.InRange(StepGuardsUntil(sim, Gone, () => guard.Mind == GuardMind.Search, 10f), 3.9f, 4.2f);
        Assert.True(PlanDistance(guard.Interest, seenAt) < 0.1f);

        float searched = StepGuardsUntil(sim, Gone, () => guard.Mind is GuardMind.Post or GuardMind.Patrol, 60f);
        Assert.InRange(searched, 5f, sim.Guards.Tuning.SearchSeconds + 12f);
        Assert.True(Said(sim, GuardLines.Lost, shout: false));
        Assert.False(guard.HasSpotted);
        Assert.True(guard.Wary);
        Assert.Equal(sim.Guards.Tuning.WaryNotice, guard.Notice);

        // Back at his post, gun carried ready, not at his side.
        StepGuards(sim, Gone, 25f);
        Assert.True(PlanDistance(Body(sim, 0).Position, new Vector3(3f, 0f, 5f)) < 0.7f, $"he is at {Body(sim, 0).Position}");
        Assert.Equal(1f, Body(sim, 0).ArmsWeight);

        // And the next time he sees you at fifteen metres it takes a fraction of the 1.4 seconds it did.
        guard.FaceYaw = -MathF.PI / 2f;
        StepGuards(sim, Gone, 1f);
        float again = StepGuardsUntil(sim, PlayerAt(sim, new Vector3(18f, 0f, 5f)), () => guard.HasSpotted, 5f);
        Assert.InRange(again, 0.3f, 0.7f);
    }

    [Fact]
    public void AimAtAGuardWhoHasNotNoticedYou_FromClose_AndHisHandsGoUp()
    {
        GameSim sim = Start(OneGuard(), new Vector3(39f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];
        Vector3 behindHim = new(2f, 0f, 5f);
        PlayerSeen aiming = PlayerAt(sim, behindHim, -90f, gunUp: true, aimAt: Post + Vector3.UnitY * 1.2f);

        // Not yet at 0.4 s; at half a second, yes.
        StepGuards(sim, aiming, 0.4f);
        Assert.Equal(GuardMind.Post, guard.Mind);
        StepGuards(sim, aiming, 0.15f);

        Assert.Equal(GuardMind.HandsUp, guard.Mind);
        Assert.False(guard.Armed);
        Assert.Null(Body(sim, 0).Gun);
        LooseGun gun = Assert.Single(sim.Guards.LooseGuns.ToArray());
        Assert.True(Vector3.Distance(gun.Position, Post) < 0.8f);
        Assert.True(Said(sim, GuardLines.HandsUp, shout: false));

        // His hands are up and he has turned to face you; he stays like that while you watch him.
        StepGuards(sim, aiming, 3f);
        Assert.Equal(GuardMind.HandsUp, guard.Mind);
        Assert.Equal(1f, Body(sim, 0).ArmsWeight);
        Assert.Equal(MathF.PI / 2f, MathF.IEEERemainder(Body(sim, 0).Yaw, MathF.Tau), 1);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.AlarmRaised);
    }

    [Theory]
    [InlineData(7f, true, false)]
    [InlineData(3f, false, false)]
    [InlineData(3f, true, true)]
    public void NoHoldUp_FromTooFar_WithNoGunOut_OrOnceHeHasSpottedYou(float metres, bool gunUp, bool spotted)
    {
        GameSim sim = Start(OneGuard(), new Vector3(39f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];
        guard.HasSpotted = spotted;
        guard.Notice = spotted ? 1f : 0f;
        PlayerSeen aiming = PlayerAt(sim, Post - new Vector3(metres, 0f, 0f), -90f, gunUp, aimAt: Post + Vector3.UnitY * 1.2f);

        StepGuards(sim, aiming, 2f);

        Assert.NotEqual(GuardMind.HandsUp, guard.Mind);
        Assert.True(guard.Armed);
    }

    [Fact]
    public void AManWithHisHandsUp_KnockedOut_IsTheQuietWay()
    {
        GameSim sim = Start(OneGuard(), new Vector3(39f, 0f, 9f));
        Vector3 behindHim = new(2f, 0f, 5f);
        StepGuards(sim, PlayerAt(sim, behindHim, -90f, gunUp: true, aimAt: Post + Vector3.UnitY * 1.2f), 0.6f);
        Assert.Equal(GuardMind.HandsUp, sim.Guards.All[0].Mind);

        Assert.True(sim.Guards.OnStruck(0, behindHim, sim.Seconds, sim.Events));
        StepGuards(sim, PlayerAt(sim, behindHim, -90f, gunUp: true), 3f);

        Assert.True(Body(sim, 0).KnockedOut);
        Assert.Equal(Figures.FullHealth, Body(sim, 0).Health);
        Assert.Equal(GuardMind.Down, sim.Guards.All[0].Mind);
        Assert.False(sim.Guards.AlarmOn);
        Assert.DoesNotContain(sim.Guards.Spoken, line => line.Shout);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void LookAwayFromAPrisoner_OrWalkOff_AndHeRunsForTheAlarm(bool lookAway)
    {
        GameSim sim = Start(OneGuard(), new Vector3(39f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];
        Vector3 behindHim = new(2f, 0f, 5f);
        StepGuards(sim, PlayerAt(sim, behindHim, -90f, gunUp: true, aimAt: Post + Vector3.UnitY * 1.2f), 0.6f);
        Assert.Equal(GuardMind.HandsUp, guard.Mind);

        // Back turned at three metres, or still facing him from twelve.
        PlayerSeen careless = lookAway ? PlayerAt(sim, behindHim, 90f, gunUp: true) : PlayerAt(sim, Post + new Vector3(12f, 0f, 0f), 90f, gunUp: true);
        StepGuards(sim, careless, 3.8f);
        Assert.Equal(GuardMind.HandsUp, guard.Mind);
        StepGuards(sim, careless, 0.4f);
        Assert.Equal(GuardMind.RunForAlarm, guard.Mind);
        Assert.True(guard.Speed > 3f || guard.WishSpeed > 3f, "he runs");

        Assert.True(StepGuardsUntil(sim, careless, () => sim.Guards.AlarmOn, 10f) > 0f, "he should reach the button");
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.AlarmRaised);
        Assert.True(sim.State.AlarmOn);
    }

    [Fact]
    public void WithHisGunShotOutOfHisHand_HeGoesAndPicksItUp()
    {
        GameSim sim = Start(OneGuard(), new Vector3(39f, 0f, 9f), tuning: GuardTuning.Default with { DropGunChance = 1f });
        GuardState guard = sim.Guards.All[0];
        Vector3 shooter = new(25f, 0f, 5f);

        ShootGunHand(sim, 0, shooter);
        Assert.False(guard.Armed);
        Vector3 gunAt = sim.Guards.LooseGuns[0].Position;

        // The reaction plays out, then he goes for it: he is far nearer to it than whoever shot him.
        StepGuards(sim, Gone, 1f);
        Assert.Equal(GuardMind.FetchGun, guard.Mind);
        float fetched = StepGuardsUntil(sim, Gone, () => guard.Armed, 8f);
        Assert.True(fetched > sim.Guards.Tuning.PickUpSeconds, $"picked up after {fetched:0.00} s");
        Assert.Equal("kolt_varga_74", Body(sim, 0).Gun);
        Assert.False(sim.Guards.LooseGuns[0].There);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.GunRetrieved);
        Assert.True(PlanDistance(Body(sim, 0).Position, gunAt) < 1f);

        // Then he comes looking for whoever did it.
        Assert.Equal(GuardMind.Search, guard.Mind);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IfYouAreNearerToHisGun_OrTakeIt_HeRunsForTheAlarmInstead(bool standOnIt)
    {
        GameSim sim = Start(OneGuard(), new Vector3(39f, 0f, 9f), tuning: GuardTuning.Default with { DropGunChance = 1f });
        GuardState guard = sim.Guards.All[0];
        ShootGunHand(sim, 0, new Vector3(25f, 0f, 5f));
        Vector3 gunAt = sim.Guards.LooseGuns[0].Position;

        if (standOnIt)
        {
            StepGuards(sim, PlayerAt(sim, gunAt + new Vector3(0.2f, 0f, 0f), 90f, gunUp: false), 1f);
        }
        else
        {
            StepGuards(sim, Gone, 0.75f);
            Assert.True(sim.Guards.TakeGunNear(gunAt, out _));
            StepGuards(sim, Gone, 0.3f);
        }

        Assert.Equal(GuardMind.RunForAlarm, guard.Mind);
        Assert.False(guard.Armed);
        Assert.True(StepGuardsUntil(sim, Gone, () => sim.Guards.AlarmOn, 10f) > 0f);
    }

    [Fact]
    public void FindingABody_HeShouts_ChecksIt_ThenSearchesLong_AndNobodyRingsTheAlarm()
    {
        // Gavin, 23 Dec 2026: "finding a body shouldn't trigger an alarm, it should force guards to patrol
        // about more, but only alarm if they see you".
        Level level = OneGuard(b =>
        {
            b.Guard("victim", "hall", new Vector3(13f, 0f, 6f), 0f, Soldier());
            b.Guard("far", "hall", new Vector3(36f, 0f, 2f), -90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];
        StepGuards(sim, Gone, 0.5f);
        Assert.True(sim.Guards.OnStruck(1, new Vector3(13f, 0f, 7f), sim.Seconds, sim.Events));
        Clear(sim);

        Assert.InRange(StepGuardsUntil(sim, Gone, () => guard.Mind == GuardMind.CheckBody, 3f), 0f, 1f);
        Assert.True(Said(sim, GuardLines.Body, shout: true));

        // He kneels, then looks for whoever did it; he never goes near the button.
        bool ranForIt = false;
        float searching = -1f;
        for (int i = 0; i < 60 * 40; i++)
        {
            StepGuards(sim, Gone, Step);
            ranForIt |= guard.Mind == GuardMind.RunForAlarm;
            searching = searching < 0f && guard.Mind == GuardMind.Search ? i * Step : searching;
        }

        Assert.False(ranForIt);
        Assert.InRange(searching, sim.Guards.Tuning.CheckBodySeconds, sim.Guards.Tuning.CheckBodySeconds + 6f);
        Assert.False(sim.Guards.AlarmOn);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.AlarmRaised);
        Assert.True(guard.Alert);
    }

    [Fact]
    public void ByTheOldRule_FindingABody_HeRunsForTheAlarm_AndEveryoneIsOnAlert()
    {
        Level level = OneGuard(b =>
        {
            b.Guard("victim", "hall", new Vector3(13f, 0f, 6f), 0f, Soldier());
            b.Guard("far", "hall", new Vector3(36f, 0f, 2f), -90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f), tuning: Quiet with { BodyRaisesAlarm = true });
        GuardState guard = sim.Guards.All[0];
        StepGuards(sim, Gone, 0.5f);

        // The victim is knocked out without a sound, eight metres in front of the first guard.
        Assert.True(sim.Guards.OnStruck(1, new Vector3(13f, 0f, 7f), sim.Seconds, sim.Events));
        Clear(sim);

        Assert.InRange(StepGuardsUntil(sim, Gone, () => guard.Mind == GuardMind.CheckBody, 3f), 0f, 1f);
        Assert.True(Said(sim, GuardLines.Body, shout: true));

        // He runs to him, kneels for two seconds, then runs for the button.
        float toAlarmRun = StepGuardsUntil(sim, Gone, () => guard.Mind == GuardMind.RunForAlarm, 12f);
        Assert.InRange(toAlarmRun, sim.Guards.Tuning.CheckBodySeconds + 1f, sim.Guards.Tuning.CheckBodySeconds + 5f);
        Assert.False(sim.Guards.AlarmOn);

        Assert.True(StepGuardsUntil(sim, Gone, () => sim.Guards.AlarmOn, 12f) > 0f);
        Assert.All(sim.Guards.All.Where(g => g.Mind != GuardMind.Down), g => Assert.True(g.Alert));
        Assert.True(Body(sim, 1).KnockedOut, "a sleeper who is found doesn't wake");

        // He doesn't find the same body twice.
        StepGuards(sim, Gone, 50f);
        Assert.NotEqual(GuardMind.CheckBody, guard.Mind);
        Assert.Single(sim.Events, e => e.Kind == SimEventKind.AlarmRaised);
    }

    [Fact]
    public void DropHimBeforeHeReachesTheButton_AndTheAlarmDoesNotGoOff()
    {
        Level level = OneGuard(b => b.Guard("victim", "hall", new Vector3(13f, 0f, 6f), 0f, Soldier()));
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f), tuning: Quiet with { BodyRaisesAlarm = true });
        GuardState guard = sim.Guards.All[0];
        sim.Guards.OnStruck(1, new Vector3(13f, 0f, 7f), sim.Seconds, sim.Events);
        Assert.True(StepGuardsUntil(sim, Gone, () => guard.Mind == GuardMind.RunForAlarm, 15f) > 0f);

        sim.Figures.Hurt(guard.Figure, 500f, sim.Seconds, sim.Events);
        StepGuards(sim, Gone, 20f);

        Assert.False(sim.Guards.AlarmOn);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.AlarmRaised);
    }

    [Fact]
    public void AManShotDownInFrontOfAnother_SendsHimLooking_OrStraightToSpottedIfHeCanSeeYou()
    {
        Level level = OneGuard(b => b.Guard("victim", "hall", new Vector3(9f, 0f, 5f), -90f, Soldier()));

        // Shot from behind them both: the survivor saw his friend fall but not who did it.
        GameSim unseen = Start(level, new Vector3(39f, 0f, 9f));
        Vector3 shooter = new(1f, 1.6f, 2f);
        Body(unseen, 1).Health = 1f;
        BodyHit hit = new(BodyPart.Torso, 8f, new Vector3(0f, 0.3f, 0f), Vector3.UnitZ);
        FigureHit result = unseen.Figures.ApplyHit(unseen.Guards.All[1].Figure, hit, 26f, Vector3.UnitX, new Vector3(9f, 1.2f, 5f), unseen.Seconds, unseen.Events);
        unseen.Guards.OnShot(unseen.Guards.All[1].Figure, result, hit.Part, hit.LocalPoint, Vector3.UnitX, shooter, 26f, unseen.Events);
        StepGuards(unseen, Gone, 0.2f);
        Assert.Equal(GuardMind.Investigate, unseen.Guards.All[0].Mind);
        Assert.True(unseen.Guards.All[0].Alert);
        Assert.True(PlanDistance(unseen.Guards.All[0].Interest, shooter) < 0.1f);

        // The same, with the player standing in plain view in front of him.
        GameSim seen = Start(level, new Vector3(39f, 0f, 9f));
        PlayerSeen inView = PlayerAt(seen, new Vector3(16f, 0f, 3f), 90f);
        StepGuards(seen, inView, 0.1f);
        Assert.False(seen.Guards.All[0].HasSpotted);
        Body(seen, 1).Health = 1f;
        result = seen.Figures.ApplyHit(seen.Guards.All[1].Figure, hit, 26f, -Vector3.UnitX, new Vector3(9f, 1.2f, 5f), seen.Seconds, seen.Events);
        seen.Guards.OnShot(seen.Guards.All[1].Figure, result, hit.Part, hit.LocalPoint, -Vector3.UnitX, inView.Eye, 26f, seen.Events);
        StepGuards(seen, inView, 0.05f);
        Assert.True(seen.Guards.All[0].HasSpotted);
    }

    [Fact]
    public void TwoGuardsWhoKnowEachOther_StopAndTalk_ALineEachInTurn_ThenGoBackToWork()
    {
        Level level = Hall(b =>
        {
            b.Pad("a", "hall", new Vector3(5f, 0f, 5f), -90f);
            b.Pad("b", "hall", new Vector3(6.6f, 0f, 5f), 90f);
            b.Guard("one", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier("a") with { ChatsWith = "two" });
            b.Guard("two", "hall", new Vector3(6.6f, 0f, 5f), 90f, Soldier("b") with { ChatsWith = "one" });
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));

        StepGuards(sim, Gone, 0.2f);
        Assert.All(sim.Guards.All, guard => Assert.Equal(GuardMind.Chat, guard.Mind));
        StepGuards(sim, Gone, 14f);

        // Four lines from one of the written exchanges, alternating between the two men, none shouted.
        SpokenLine[] said = [.. sim.Guards.Spoken];
        Assert.Equal(4, said.Length);
        Assert.Contains(GuardLines.Chats, chat => chat.SequenceEqual(said.Select(line => line.Text)));
        Assert.Equal([said[0].Guard, said[1].Guard, said[0].Guard, said[1].Guard], said.Select(line => line.Guard));
        Assert.NotEqual(said[0].Guard, said[1].Guard);
        Assert.All(said, line => Assert.False(line.Shout));
        Assert.All(sim.Guards.All, guard => Assert.Equal(GuardMind.Post, guard.Mind));

        // Not again straight away.
        StepGuards(sim, Gone, 20f);
        Assert.Equal(4, sim.Guards.Spoken.Count);

        // Later they do, and it isn't the same exchange.
        StepGuards(sim, Gone, 45f);
        Assert.Equal(8, sim.Guards.Spoken.Count);
        Assert.NotEqual(said[0].Text, sim.Guards.Spoken[4].Text);
    }

    [Fact]
    public void ATalk_BreaksOffWhenOneOfThemNoticesSomething()
    {
        Level level = Hall(b =>
        {
            b.Pad("a", "hall", new Vector3(5f, 0f, 5f), -90f);
            b.Pad("b", "hall", new Vector3(6.6f, 0f, 5f), 90f);
            b.Guard("one", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier("a") with { ChatsWith = "two" });
            b.Guard("two", "hall", new Vector3(6.6f, 0f, 5f), 90f, Soldier("b") with { ChatsWith = "one" });
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));
        StepGuards(sim, Gone, 2f);
        Assert.Equal(GuardMind.Chat, sim.Guards.All[0].Mind);

        sim.Guards.All[1].Notice = 0.5f;
        sim.Guards.All[1].Interest = new Vector3(15f, 0f, 8f);
        StepGuards(sim, Gone, 0.1f);

        Assert.Equal(GuardMind.Curious, sim.Guards.All[1].Mind);
        Assert.Equal(GuardMind.Post, sim.Guards.All[0].Mind);
        int soFar = sim.Guards.Spoken.Count;
        StepGuards(sim, Gone, 6f);
        Assert.True(sim.Guards.Spoken.Count <= soFar + 1, "the talk should have stopped");
    }

    [Fact]
    public void AtHisPost_HeHasSmallHabits_NeverTheSameTwiceRunning_AndNoneOnceHeIsAlert()
    {
        GameSim sim = Start(OneGuard(), new Vector3(39f, 0f, 9f));
        List<string> habits = [];
        string last = string.Empty;
        for (int i = 0; i < 60 * 120; i++)
        {
            StepGuards(sim, Gone, Step);
            string clip = Body(sim, 0).ClipName;
            if (clip != last && clip.StartsWith("habit_", StringComparison.Ordinal))
            {
                habits.Add(clip);
            }

            last = clip;
        }

        // Every 8 to 20 seconds, so between five and a dozen in two minutes.
        Assert.InRange(habits.Count, 5, 13);
        Assert.All(habits.Zip(habits.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
        Assert.True(habits.Distinct().Count() >= 3);

        sim.Guards.All[0].Alert = true;
        habits.Clear();
        for (int i = 0; i < 60 * 60; i++)
        {
            StepGuards(sim, Gone, Step);
            if (Body(sim, 0).ClipName.StartsWith("habit_", StringComparison.Ordinal) && !sim.Guards.All[0].InHabit)
            {
                habits.Add(Body(sim, 0).ClipName);
            }
        }

        Assert.False(sim.Guards.All[0].InHabit);
    }

    [Theory]
    [InlineData(GuardMind.Patrol)]
    [InlineData(GuardMind.Chat)]
    [InlineData(GuardMind.Curious)]
    [InlineData(GuardMind.Investigate)]
    [InlineData(GuardMind.Search)]
    [InlineData(GuardMind.Spotted)]
    [InlineData(GuardMind.CheckBody)]
    [InlineData(GuardMind.RunForAlarm)]
    [InlineData(GuardMind.HandsUp)]
    [InlineData(GuardMind.FetchGun)]
    public void EveryState_HasAWayBackToHisPost(GuardMind mind)
    {
        Level level = OneGuard(b => b.Guard("other", "hall", new Vector3(30f, 0f, 8f), 90f, new GuardDef(GuardKind.Soldier, Dummy: true)), alarm: false);
        GameSim sim = Start(level, new Vector3(39f, 0f, 9f));
        GuardState guard = sim.Guards.All[0];

        // Dropped into the state cold, with nobody about: whatever he was doing must come to an end.
        sim.Figures.KnockOut(sim.Guards.All[1].Figure, sim.Seconds, null);
        guard.Mind = mind;
        guard.Interest = new Vector3(20f, 0f, 3f);
        guard.InterestRoom = 0;
        guard.FoundBody = mind == GuardMind.CheckBody ? sim.Guards.All[1].Figure : -1;
        guard.Notice = mind == GuardMind.Spotted ? 1f : 0f;
        guard.HasSpotted = mind == GuardMind.Spotted;
        Array.Fill(guard.BodiesSeen, true);

        StepGuards(sim, Gone, 150f);

        Assert.Equal(GuardMind.Post, guard.Mind);
        Assert.True(PlanDistance(Body(sim, 0).Position, Post) < 0.7f, $"{mind}: he ended at {Body(sim, 0).Position}");
    }

    [Fact]
    public void TheAlarm_PutsEveryoneOnAlert_AndThePlayerCanShutItOffAtAButton()
    {
        Level level = OneGuard(b => b.Guard("far", "hall", new Vector3(36f, 0f, 2f), 90f, Soldier()));
        GameSim sim = Start(level, new Vector3(0.9f, 0f, 8f), yawDegrees: 90f);

        sim.Guards.RaiseAlarm(0, sim.Events);
        Assert.True(sim.Guards.AlarmOn);
        Assert.All(sim.Guards.All, guard => Assert.True(guard.Alert));
        sim.Guards.RaiseAlarm(0, sim.Events);
        Assert.Single(sim.Events, e => e.Kind == SimEventKind.AlarmRaised);

        // The player is standing at the button, facing it.
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);

        Assert.False(sim.Guards.AlarmOn);
        Assert.False(sim.State.AlarmOn);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.AlarmStopped);
        Assert.Contains("ALARM OFF", sim.Messages);
        Assert.All(sim.Guards.All, guard => Assert.True(guard.Alert));
    }

    [Fact]
    public void ALampShotOut_MakesThoseNearbyLook_AndTheNearestComesToCheck()
    {
        Level level = Hall(b =>
        {
            b.Lamp("lamp", "hall", new Vector3(12f, 3.8f, 5f), Vector3.One, 9f);
            b.Guard("near", "hall", new Vector3(8f, 0f, 5f), 90f, Soldier());
            b.Guard("further", "hall", new Vector3(20f, 0f, 6f), -90f, Soldier());
            b.Guard("faraway", "hall", new Vector3(36f, 0f, 6f), -90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(39f, 0f, 9.5f));
        sim.Guards.Frozen = true;
        sim.Guards.Frozen = false;

        Assert.True(sim.BreakLamp(0));
        StepGuards(sim, Gone, 0.2f);

        Assert.Equal(GuardMind.Investigate, sim.Guards.All[0].Mind);
        Assert.Equal(GuardMind.Curious, sim.Guards.All[1].Mind);
        Assert.Equal(GuardMind.Post, sim.Guards.All[2].Mind);
        Assert.True(PlanDistance(sim.Guards.All[0].Path.Goal, new Vector3(12f, 0f, 5f)) < 0.5f);
    }
}
