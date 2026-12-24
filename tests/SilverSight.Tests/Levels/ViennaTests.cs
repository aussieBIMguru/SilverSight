using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// VIENNA (R17): the level is sound and is what was agreed with Gavin: a meeting on the quay that ends in
/// a shot from across the water, police who are called out to look and do not know where you are, three
/// ways to the safe house, and a limit on how many police you may kill.
/// </summary>
public sealed class ViennaTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static Level Build() => Bays.BuildRig(Vienna.Bay, RigTime.Night, -1, []);

    [Fact]
    public void TheLevel_BuildsWithNoTrouble_AndTheCheckerFindsItPlayable()
    {
        LevelDef def = Vienna.Build(out IReadOnlyList<string> builderProblems);
        Level level = Level.Build(def);
        List<CheckProblem> found = LevelCheck.Problems(def);
        foreach (string problem in builderProblems.Concat(level.Problems).Concat(found.Select(p => $"{p.Severity}: {p.Text}")))
        {
            output.WriteLine(problem);
        }

        output.WriteLine($"{def.Rooms.Count} rooms, {def.Portals.Count} portals, {def.Figures.Count} figures.");
        Assert.Empty(builderProblems);
        Assert.Empty(level.Problems);
        Assert.DoesNotContain(found, problem => problem.Severity == CheckSeverity.Error);
        Assert.DoesNotContain(found, problem => problem.Text.Contains("stands in the way", StringComparison.Ordinal));
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Vienna.StartPad));
        Assert.Empty(new Mission(level, Difficulty.CovertAgent).Problems);
    }

    [Fact]
    public void BeforeTheMeeting_NobodyIsAgainstYou_AndTheSafeHouseDoesNotEndIt()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.Agent);
        GuardState[] police = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("police", StringComparison.Ordinal))];
        Assert.Equal(11, police.Length);
        Assert.All(police, guard => Assert.True(sim.Figures.States[guard.Figure].Absent));
        for (int i = 0; i < 60 * 5; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.False(sim.AmbushFired);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("meet"));
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.False(sim.Guards.AlarmOn);
    }

    [Fact]
    public void ComingUpToTheContact_HeIsShotFromAcrossTheWater_ItIsNotYourKill_AndThePoliceComeOutInThreeLots()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.SecretAgent);
        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        int contact = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Contact);
        int stranger = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Stranger);
        Assert.True(bot.WalkTo(Vienna.Meeting.X - 2f, Vienna.Meeting.Z + 2f, seconds: 20f), $"Stopped at {sim.Player.Position}.");

        Assert.True(sim.AmbushFired);
        Assert.False(sim.Figures.States[contact].IsAlive);
        Assert.Contains("A SHOT FROM ACROSS THE WATER", sim.Messages);
        for (int i = 0; i < 30; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("meet"));
        Assert.Equal(0, sim.Mission.Stats.CiviliansKilled);
        Assert.Equal(0, sim.Mission.Stats.Kills);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("civilians"));
        Assert.False(sim.Figures.States[stranger].Absent);

        // The man across the water goes; the police come out in turns, and with no alarm.
        int Out() => sim.Guards.All.Count(guard => guard.Id.StartsWith("police", StringComparison.Ordinal) && !sim.Figures.States[guard.Figure].Absent);
        sim.Guards.Frozen = true;
        for (int i = 0; i < 60 * 10; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.Figures.States[stranger].Absent);
        Assert.Equal(5, Out());
        Assert.Contains("WHISTLES: THE POLICE ARE COMING. WALK", sim.Messages);
        for (int i = 0; i < 60 * 20; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(11, Out());
        Assert.False(sim.Guards.AlarmOn);

        // His key and his note are where he fell.
        sim.Guards.Frozen = true;
        Assert.True(bot.WalkTo(Vienna.Meeting.X, Vienna.Meeting.Z + 0.8f, seconds: 10f));
        for (int i = 0; i < 30; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Contains("vienna.key", sim.Devices.Keys);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("key"));
    }

    [Fact]
    public void EveryPoliceman_WalksHisBeat_OnceCalledOut()
    {
        Level level = Build();
        (float x, float z) = (135f, 95f);
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(x, 0f, z), 0f);
        foreach (int call in (int[])[Vienna.FirstCall, Vienna.SecondCall, Vienna.ThirdCall])
        {
            sim.Guards.CallOut(call);
        }

        GuardState[] police = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("police", StringComparison.Ordinal))];
        Vector3[] began = [.. police.Select(guard => sim.Figures.States[guard.Figure].Position)];
        float[] furthest = new float[police.Length];
        for (int i = 0; i < 60 * 60; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
            for (int p = 0; p < police.Length && i % 30 == 0; p++)
            {
                furthest[p] = MathF.Max(furthest[p], Vector3.Distance(began[p], sim.Figures.States[police[p].Figure].Position));
            }
        }

        for (int p = 0; p < police.Length; p++)
        {
            FigureState body = sim.Figures.States[police[p].Figure];
            Assert.True(furthest[p] > 10f, $"'{police[p].Id}' went only {furthest[p]:0.0} m from where he came out: {police[p].Mind} at {body.Position} in {level.Rooms[body.Room].Def.Id}, sees {police[p].SeesPlayer}.");
        }
    }

    [Fact]
    public void TheThreeWays_TheStreets_TheTowpath_AndTheCourtyardsWithTheKey_AllReachNumberFourteen()
    {
        Level level = Build();
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();
        Vector3 quay = new(30f, 0f, 17f), door = new(135f, 0f, 86f), inside = new(135f, 0f, 94f);
        int from = level.FindRoom(quay + Vector3.UnitY, -1), outside = level.FindRoom(door + Vector3.UnitY, -1);
        Assert.True(from >= 0 && outside >= 0);
        Assert.True(planner.Plan(quay, from, door, outside, path));
        Assert.True(planner.Plan(quay, from, inside, level.RoomIndex(Vienna.SafeHouse), path));

        // The towpath end of the quay, the alley, the square, the south road: each is somewhere, and joined up.
        foreach ((float x, float z) in new[] { (140f, 16f), (96.5f, 40f), (60f, 68f), (62f, 100f), (90f, 117f), (3f, 60f), (152f, 100f) })
        {
            Vector3 at = new(x, 0f, z);
            int room = level.FindRoom(at + Vector3.UnitY, -1);
            Assert.True(room >= 0, $"({x}, {z}) is not in a street.");
            Assert.True(planner.Plan(quay, from, at, room, path), $"No way from the quay to ({x}, {z}).");
        }

        // The way over the tiles: two roofs, each with a fire ladder up and another down, joined to the street at both.
        Assert.Equal(4, level.Def.Ladders.Count);
        Assert.All(level.Def.Ladders, ladder => Assert.Equal(Vienna.RoofWalkY, ladder.TopY));
        foreach (string roof in Vienna.Roofs)
        {
            int room = level.RoomIndex(roof);
            Assert.True(room >= 0);
            Assert.Equal(2, level.Rooms[room].Portals.Count);
        }

        // The courtyards are shut to anyone without the key, and a way through for anyone with it.
        Assert.Equal(3, Vienna.Courtyards.Count);
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(44f, 0f, 34f), 0f);
        sim.Guards.Frozen = true;
        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        bot.WalkTo(50f, 34f, seconds: 4f);
        Assert.NotEqual(Vienna.Courtyards[0], bot.Room);
    }

    [Fact]
    public void TheManOutsideNumberFourteen_IsNobodyUntilTheShot_AndYouStartWithYourHandsEmpty()
    {
        // Fails without the rule: he spotted a player at the door in half a second and shot them in three,
        // before the mission had begun (first review, 24 Dec 2026).
        Level level = Build();
        GameSim start = Bays.NewSim(level, Vienna.Bay, Difficulty.Agent);
        Assert.Equal(SilverSight.Sim.Weapons.WeaponPhase.Holstered, start.Weapons.Phase);

        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(136.6f, 0f, 86f), MathF.PI / 2f);
        GuardState watcher = sim.Guards.All.First(guard => guard.Id == "watcher");
        float health = sim.Vitals.Health;
        for (int i = 0; i < 60 * 20; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.False(watcher.HasSpotted);
        Assert.Equal(0f, watcher.Notice);
        Assert.Equal(health, sim.Vitals.Health);
    }

    [Fact]
    public void ShootingTheContactYourself_StillBringsThePolice_AndNobodyFiresFromAcrossTheWater()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.SecretAgent);
        int contact = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Contact);
        int stranger = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Stranger);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.True(sim.Figures.States[stranger].Absent);

        sim.Figures.Hurt(contact, 1000f, sim.Seconds, sim.Events);
        sim.Guards.Frozen = true;
        for (int i = 0; i < 60 * 10; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.AmbushFired);
        Assert.DoesNotContain("A SHOT FROM ACROSS THE WATER", sim.Messages);
        Assert.True(sim.Figures.States[stranger].Absent);
        Assert.Equal(1, sim.Mission.Stats.CiviliansKilled);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("civilians"));
        Assert.Equal(5, sim.Guards.All.Count(guard => guard.Id.StartsWith("police", StringComparison.Ordinal) && !sim.Figures.States[guard.Figure].Absent));
    }

    [Fact]
    public void APoliceman_KeepsWalkingHisBeatLapAfterLap_AndCanBeSentRoundAnAngledCorner()
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(135f, 0f, 92f), 0f);
        int contact = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Contact);
        sim.Mission.NoteGuardHit(contact, sim.Tick + 1);
        sim.Figures.Hurt(contact, 1000f, sim.Seconds, sim.Events);
        foreach (int call in (int[])[Vienna.FirstCall, Vienna.SecondCall, Vienna.ThirdCall])
        {
            sim.Guards.CallOut(call);
        }

        // Eight minutes. In the last of them every one is still going somewhere: the first build's
        // seventh man walked one lap and then stood against a bin for good.
        GuardState[] police = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("police", StringComparison.Ordinal))];
        Vector3[] before = new Vector3[police.Length];
        float[] moved = new float[police.Length];
        for (int i = 0; i < 60 * 480; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
            if (i >= 60 * 400 && i % 60 == 0)
            {
                for (int p = 0; p < police.Length; p++)
                {
                    Vector3 now = sim.Figures.States[police[p].Figure].Position;
                    moved[p] += i == 60 * 400 ? 0f : Vector3.Distance(before[p], now);
                    before[p] = now;
                }
            }
        }

        for (int p = 0; p < police.Length; p++)
        {
            Assert.True(moved[p] > 20f, $"'{police[p].Id}' moved only {moved[p]:0.0} m in the eighth minute; he stands at {sim.Figures.States[police[p].Figure].Position}.");
        }

        // Round the pointed corner of the south block, where the ground comes to a tip a hand wide.
        int eighth = Enumerable.Range(0, sim.Guards.All.Count).First(i => sim.Guards.All[i].Id == "police.8");
        FigureState body = sim.Figures.States[sim.Guards.All[eighth].Figure];
        sim.Figures.Place(sim.Guards.All[eighth].Figure, new Vector3(121.5f, 0f, 104f), 0f, level.FindRoom(new Vector3(121.5f, 1f, 104f), -1));
        Vector3 round = new(108f, 0f, 117.6f);
        Assert.True(sim.Guards.GoTo(eighth, round, 3f));
        for (int i = 0; i < 60 * 25 && Vector3.Distance(body.Position, round) > 1.2f; i++)
        {
            sim.Guards.Frozen = false;
            sim.Guards.GoTo(eighth, round, 3f);
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
        }

        Assert.True(Vector3.Distance(body.Position, round) <= 1.2f, $"He stuck at {body.Position} on the way round the corner.");
    }

    [Theory]
    [InlineData("agent", 5)]
    [InlineData("secret", 3)]
    [InlineData("covert", 0)]
    public void YouMayKillSoManyPolice_AndNoMore_AndKnockingOutIsNotKilling(string difficulty, int allowed)
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        foreach (int call in (int[])[Vienna.FirstCall, Vienna.SecondCall, Vienna.ThirdCall])
        {
            sim.Guards.CallOut(call);
        }

        GuardState[] police = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("police", StringComparison.Ordinal))];
        sim.Figures.KnockOut(police[^1].Figure, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("police"));
        for (int i = 0; i < allowed; i++)
        {
            sim.Figures.Hurt(police[i].Figure, 1000f, sim.Seconds, sim.Events);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("police"));
        sim.Figures.Hurt(police[allowed].Figure, 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("police"));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void InsideNumberFourteen_ItIsOver_AndOnCovert_OnlyIfNobodyFollowedYouIn(bool followed)
    {
        // The key is back at the quay with the body: this is about the door, so the level is taken without that errand.
        LevelDef def = Vienna.Build();
        Level level = Level.Build(def with { Mission = def.Mission! with { Objectives = [.. def.Mission.Objectives.Where(objective => objective.Id != "key")] } });
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.CovertAgent, new Vector3(135f, 0f, 86.4f), MathF.PI);
        int contact = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Contact);
        GuardState watcher = sim.Guards.All.First(guard => guard.Id == "watcher");
        sim.Guards.Frozen = !followed;
        sim.Mission.NoteGuardHit(contact, sim.Tick + 1);
        sim.Figures.Hurt(contact, 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("meet"));

        if (followed)
        {
            // Stand under the lamp in front of the man in the coat until he knows you.
            for (int i = 0; i < 60 * 8 && !watcher.HasSpotted; i++)
            {
                sim.Step(PlayerCommand.Idle, Step);
            }

            Assert.True(watcher.HasSpotted);
        }

        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        bot.WalkTo(135f, 93f, seconds: 12f);
        for (int i = 0; i < 10; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(Vienna.SafeHouse, bot.Room);
        if (!followed)
        {
            Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("unfollowed"));
            return;
        }

        // With him after you, being inside is not arriving. It can still be put right: lose him.
        Assert.NotEqual(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Contains("YOU WERE FOLLOWED: LOSE THEM FIRST", sim.Messages);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("unfollowed"));
        sim.Figures.KnockOut(watcher.Figure, sim.Seconds, sim.Events);

        // Nor is it enough that he has just stopped looking: the room counts only once nobody has seen
        // or sought you for a while. Standing inside until a glance passes is not losing a man.
        for (int i = 0; i < 60 * 3; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.NotEqual(MissionOutcome.Complete, sim.Mission.Outcome);
        for (int i = 0; i < 60 * (int)Mission.UnfollowedSeconds; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    [Fact]
    public void TheLevelCanBeBuiltManyTimesAtOnce_AndEveryBuildIsTheSame()
    {
        // Fails without the fix: a build cleared and refilled static lists of hides and ladder feet, so
        // two test classes building together read each other's half-made ones (third review: the suite
        // failed three runs in five).
        (int Rooms, int Props, int Figures, int Problems, int Hides, int Feet)[] seen = new (int, int, int, int, int, int)[24];
        Parallel.For(0, seen.Length, i =>
        {
            LevelDef def = Vienna.Build(out IReadOnlyList<string> problems);
            seen[i] = (def.Rooms.Count, def.Props.Count, def.Figures.Count, problems.Count, Vienna.Hides.Count, Vienna.LadderFeet.Count);
        });

        Assert.All(seen, one => Assert.Equal(seen[0], one));
        Assert.Equal(0, seen[0].Problems);
        Assert.Equal(4, seen[0].Feet);
        Assert.True(seen[0].Hides >= 18);
    }

    [Fact]
    public void TheWatcherIsNotPolice_ForTheCasualtyRule_AndAPolicemanIs()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.CovertAgent);
        sim.Guards.Frozen = true;
        sim.Guards.CallOut(Vienna.FirstCall);
        GuardState watcher = sim.Guards.All.First(guard => guard.Id == "watcher");
        sim.Figures.Hurt(watcher.Figure, 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(1, sim.Mission.Stats.Kills);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("police"));

        GuardState policeman = sim.Guards.All.First(guard => guard.Id == "police.1");
        sim.Figures.Hurt(policeman.Figure, 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("police"));
    }

    [Fact]
    public void AtTheDoorWithOneThingLeft_YouAreToldWhatItIs()
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.SecretAgent, new Vector3(135f, 0f, 86.4f), MathF.PI);
        int contact = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Contact);
        sim.Guards.Frozen = true;
        sim.Mission.NoteGuardHit(contact, sim.Tick + 1);
        sim.Figures.Hurt(contact, 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        bot.WalkTo(135f, 93f, seconds: 12f);
        Assert.Equal(Vienna.SafeHouse, bot.Room);
        Assert.Contains("NOT YET: RECOVER THE CONTACT'S KEY", sim.Messages);
        Assert.DoesNotContain(sim.Messages, message => message.Contains("STILL TO DO", StringComparison.Ordinal));
    }

    [Fact]
    public void CrouchedWhereNobodySeesYou_IsNotAFaultToBeToldAbout_AndInFrontOfAPolicemanItIs()
    {
        // Fails without the fix: the cover's line read "STAND UP" in red to a player crouched in a hide.
        Level level = Build();
        (string _, Vector2 spot, Vector2 _) = Vienna.Hides.First(hide => hide.Id.StartsWith("hedge.", StringComparison.Ordinal));
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(spot.X, 0f, spot.Y), 0f);
        int contact = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Contact);
        sim.Mission.NoteGuardHit(contact, sim.Tick + 1);
        sim.Figures.Hurt(contact, 1000f, sim.Seconds, sim.Events);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
        }

        Assert.True(sim.Guards.Disguised);
        Assert.Equal(DisguiseFault.Crouching, sim.Guards.Fault);
        Assert.False(sim.Guards.AnyoneSees);

        // Out in the lit street, crouched three metres in front of a man looking at you: seen, and told so.
        GameSim open = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(42f, 0f, 30f), 0f);
        open.Mission.NoteGuardHit(contact, open.Tick + 1);
        open.Figures.Hurt(contact, 1000f, open.Seconds, open.Events);
        open.Guards.CallOut(Vienna.FirstCall);
        GuardState man = open.Guards.All.First(guard => guard.Id == "police.1");
        for (int i = 0; i < 60; i++)
        {
            open.Figures.Place(man.Figure, new Vector3(42f, 0f, 33f), 0f, level.FindRoom(new Vector3(42f, 1f, 33f), -1));
            open.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Crouch }, Step);
        }

        Assert.True(open.Guards.AnyoneSees);
        Assert.Equal(DisguiseFault.Crouching, open.Guards.Fault);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public void ABridgesStepsCannotBeJumpedUp_TheRailingsRoundThemStandOverHeadHeight(int bridge)
    {
        // Fails without the railings: a jumping player went up the flight to the deck and met a wall nobody could see.
        Level level = Build();
        float x = bridge == 0 ? 81f : 118f;
        Assert.Contains(level.Def.Props, prop => prop.Id == $"bridge.rail.{x:0}.side" && prop.Max.Y >= 4f);
        Assert.Contains(level.Def.Props, prop => prop.Id == $"bridge.rail.{x:0}.gate" && prop.Max.Y >= 4f);
        foreach ((float fromX, float fromZ) in new[] { (x + 6f, 15.6f), (x + 4f, 15.6f), (x + 8.4f, 13.4f) })
        {
            GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(fromX, 0f, fromZ), 0f);
            sim.Guards.Frozen = true;
            SilverSight.Tests.Support.WalkerBot bot = new(sim);
            float highest = 0f;
            for (int tries = 0; tries < 6; tries++)
            {
                bot.WalkTo(x + 3.5f, 13.4f, hop: true, seconds: 2f);
                highest = MathF.Max(highest, sim.Player.Position.Y);
            }

            Assert.True(highest < 0.9f, $"Got up to {highest:0.00} m on the steps from ({fromX}, {fromZ}): at {sim.Player.Position}.");
        }
    }
}