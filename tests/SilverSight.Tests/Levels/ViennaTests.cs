using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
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
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("drop"));
        Assert.Equal(ObjectiveState.Waiting, sim.Mission.StateOf("agent"));
        Assert.Equal(ObjectiveState.Waiting, sim.Mission.StateOf("meet"));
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
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));

        // The errands first, as they are given: the drop in the yards, then the man in the church, then the rail.
        Assert.True(ViennaErrands.ToTheDrop(sim, bot, planner), $"Stopped at {sim.Player.Position} on the way to the drop.");
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("drop"));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("agent"));
        Assert.True(ViennaErrands.ToTheAgent(sim, bot, planner), $"Stopped at {sim.Player.Position} in {bot.Room} on the way to the pew.");
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("agent"));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("meet"));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("word"));
        Assert.Contains(sim.Messages, message => message.Contains("THE FERRY NO LONGER RUNS ON SUNDAYS", StringComparison.Ordinal));
        Assert.True(ViennaErrands.ToTheContact(sim, bot, planner), $"Stopped at {sim.Player.Position} on the way to the rail.");

        // The word is given and answered; he is alive for a moment more; then the shot.
        Assert.False(sim.AmbushFired);
        Assert.True(sim.Figures.States[contact].IsAlive);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("word"));
        Assert.Contains(Vienna.HisAnswer, sim.Devices.Quest);
        Assert.True(ViennaErrands.UntilTheShot(sim));
        output.WriteLine($"The errands and the word took {sim.Mission.Stats.Seconds:0} s at a run.");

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
    public void WhatTheContactCarries_IsOnHimUntilHeIsShot_AndTheDropNeedsNoKey()
    {
        // Fails without the rule that somebody who is no guard can carry: both lay at his feet from the start (Gavin, 31 Dec 2026).
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.Agent);
        WalkerBot bot = new(sim);
        int key = Enumerable.Range(0, level.Def.Items.Count).Single(i => level.Def.Items[i].Id == "vienna.key");
        int note = Enumerable.Range(0, level.Def.Items.Count).Single(i => level.Def.Items[i].Id == "vienna.note");
        Assert.True(bot.WalkTo(Vienna.Meeting.X - 0.2f, Vienna.Meeting.Z + 0.8f, seconds: 20f));
        Assert.True(sim.Devices.ItemHeld(key) && sim.Devices.ItemHeld(note));
        Assert.DoesNotContain("vienna.key", sim.Devices.Keys);

        // From there to the drop and back through the one open gate, with no key.
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        Assert.True(ViennaErrands.ToTheDrop(sim, bot, planner), $"Stopped at {sim.Player.Position} on the way to the drop.");
        Assert.Contains(Vienna.DeadDrop, sim.Devices.Quest);
        Assert.DoesNotContain("vienna.key", sim.Devices.Keys);

        int contact = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Contact);
        sim.Figures.Hurt(contact, 1000f, sim.Seconds, sim.Events);
        ViennaErrands.Wait(sim, 0.1f);
        Assert.False(sim.Devices.ItemHeld(key) || sim.Devices.ItemHeld(note));
        Assert.True(Vector3.Distance(sim.Devices.ItemPosition(key), Vienna.Meeting) < 1.2f);
        Assert.True(Vector3.Distance(sim.Devices.ItemPosition(note), sim.Devices.ItemPosition(key)) > 0.2f);
    }

    [Theory]
    [InlineData(94.5f, 30f)]
    [InlineData(85f, 45.6f)]
    public void AtALockedDoorOfTheYards_TheScreenSaysWhichWayIsOpen_UntilTheDropIsFound(float x, float z)
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(x, 0f, z), 0f);
        ViennaErrands.Wait(sim, 8f);
        Assert.Contains(sim.Messages, message => message.Contains(Vienna.YardsThisWay, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TheManAcrossTheWater_StrollsWithTheWordGiven_StopsAndFires_TipsHisHat_AndRunsBackToHisDoor()
    {
        Level level = Build();
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(Vienna.Meeting.X - 0.2f, 0f, Vienna.Meeting.Z + 1.5f), 0f);
        int stranger = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Stranger);
        FigureState body = sim.Figures.States[stranger];
        ViennaErrands.Wait(sim, 1f);
        Assert.True(body.Absent);

        // He is out for the air from when the player has the word, and nobody's idea of a guard.
        Assert.True(Outfit.Find(level.Figures[stranger].Def.Outfit).Bowler);
        sim.Devices.HandOver(Vienna.TheWord, sim.Player.Position, sim.Events, sim.Messages);
        ViennaErrands.Wait(sim, 0.1f);
        Assert.False(body.Absent);
        Assert.True(Vector3.Distance(body.Position, Vienna.StrangerDoor) < 1f);
        ViennaErrands.Wait(sim, 40f);
        Assert.Equal(ShooterStage.Strolling, sim.ShooterStage);
        Assert.InRange(body.Position.X, 23f, 36f);
        Assert.Null(body.Gun);

        ViennaErrands.Face(sim, Vienna.Meeting.X, Vienna.Meeting.Z);
        ViennaErrands.Use(sim);
        Assert.True(sim.AmbushSpoken);
        Assert.True(ViennaErrands.UntilTheShot(sim));
        Assert.True(Vector3.Distance(body.Position, Vienna.StrangerMark) < 0.2f);
        Assert.NotNull(body.Gun);

        // The hat, facing the player; then away along the wall, never jumping, and gone only at his door.
        List<ShooterStage> seen = [];
        Vector3 last = body.Position;
        for (int i = 0; i < 60 * 12 && !body.Absent; i++)
        {
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            Assert.True(Vector3.Distance(last, body.Position) < 0.12f);
            last = body.Position;
            if (seen.Count == 0 || seen[^1] != sim.ShooterStage)
            {
                seen.Add(sim.ShooterStage);
            }

            Assert.True(sim.ShooterStage != ShooterStage.Hat || body.ClipName == StoryClips.TipHat.Name);
        }

        Assert.Equal([ShooterStage.Lowering, ShooterStage.Hat, ShooterStage.Running, ShooterStage.Gone], seen);
        Assert.True(Vector3.Distance(last, Vienna.StrangerDoor) < 0.2f);
        Assert.Contains("HE TIPS HIS HAT. HE KNOWS YOU", sim.Messages);
        Assert.Equal(0, sim.Mission.Stats.CiviliansHarmed);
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

        // The gate from the arcade street stands open to anyone: the drop is behind it. The door on from
        // the middle yard is shut to anyone without the key, and from the far side it opens by hand.
        Assert.Equal(3, Vienna.Courtyards.Count);
        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, new Vector3(44f, 0f, 34f), MathF.PI / -2f);
        sim.Guards.Frozen = true;
        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        bot.WalkTo(50f, 34f, seconds: 8f);
        Assert.Equal(Vienna.Courtyards[0], bot.Room);
        int inner = SilverSight.Sim.Gear.Devices.DoorNear(level, new Vector2(77.45f, 38f));
        Assert.True(inner >= 0 && sim.State.DoorLocked[inner]);
        Assert.False(sim.Devices.MayOpen(inner, level.RoomIndex(Vienna.Courtyards[1]), new Vector2(76.6f, 38f), out string why));
        Assert.Equal("LOCKED", why);
        Assert.True(sim.Devices.MayOpen(inner, level.RoomIndex(Vienna.Courtyards[2]), new Vector2(78.3f, 38f), out _));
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

        // And the man you were sent to give the word to is dead before it was given: that is the mission.
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("word"));
        Assert.False(sim.Mission.CanBeCompleted);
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
        Level level = Level.Build(ViennaErrands.Without(def, "key"));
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
        Level level = Level.Build(ViennaErrands.Without(Vienna.Build()));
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

    [Fact]
    public void WithoutTheWord_TheContactIsNobodyToYou_AndNothingHappensAtTheRail()
    {
        // The meeting is not sprung by walking up to him now: he has to be given the word (Gavin, 24 Dec 2026).
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.Agent);
        WalkerBot bot = new(sim);
        int contact = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Contact);
        Assert.True(bot.WalkTo(Vienna.Meeting.X - 0.2f, Vienna.Meeting.Z + 1.5f, seconds: 20f));
        ViennaErrands.Face(sim, Vienna.Meeting.X, Vienna.Meeting.Z);
        Assert.Equal(string.Empty, sim.AmbushPrompt.Text);
        ViennaErrands.Use(sim);
        ViennaErrands.Wait(sim, 6f);

        Assert.False(sim.AmbushSpoken);
        Assert.False(sim.AmbushFired);
        Assert.True(sim.Figures.States[contact].IsAlive);
        Assert.Single(sim.Messages, message => message == "HE LOOKS AT THE WATER. YOU HAVE NO WORD FOR HIM YET");

        // With the word on you, the prompt is there when you face him, and not when you turn your back.
        sim.Devices.HandOver(Vienna.TheWord, sim.Player.Position, sim.Events, sim.Messages);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("GIVE THE WORD", sim.AmbushPrompt.Text);
        ViennaErrands.Face(sim, Vienna.Meeting.X, Vienna.Meeting.Z + 10f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(string.Empty, sim.AmbushPrompt.Text);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void KnockingTheContactOut_BeforeTheWordFailsTheMission_AndAfterItDoesNotSaveHim(bool beforeTheWord)
    {
        // Fails without the fix: the shot did nothing to a man already down, so the meeting was never done and number 14 never opened.
        // And he answered in his sleep. Gavin, 2 Jan 2027: "if you cut corners you should fail the mission but can play on anyway".
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.Agent);
        WalkerBot bot = new(sim);
        int contact = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Contact);
        Assert.True(bot.WalkTo(Vienna.Meeting.X - 0.2f, Vienna.Meeting.Z + 1.5f, seconds: 20f));
        sim.Devices.HandOver(Vienna.DeadDrop, sim.Player.Position, sim.Events, sim.Messages);
        sim.Devices.HandOver(Vienna.TheWord, sim.Player.Position, sim.Events, sim.Messages);

        // Time for the man across the water to come out of his door and be walking up and down, as he is by the time anybody is back from the church.
        ViennaErrands.Wait(sim, 30f);
        ViennaErrands.Face(sim, Vienna.Meeting.X, Vienna.Meeting.Z);
        if (beforeTheWord)
        {
            Assert.True(sim.Figures.KnockOut(contact, sim.Seconds, sim.Events));
            sim.Step(PlayerCommand.Idle, Step);
            Assert.Equal(string.Empty, sim.AmbushPrompt.Text);
            ViennaErrands.Use(sim);
            Assert.False(sim.AmbushSpoken);
            sim.Guards.Frozen = true;
            ViennaErrands.Wait(sim, 20f);

            Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("word"));
            Assert.False(sim.Mission.CanBeCompleted);
            Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
            Assert.DoesNotContain("A SHOT FROM ACROSS THE WATER", sim.Messages);
            Assert.True(sim.Figures.States[contact].IsAlive);
            return;
        }

        ViennaErrands.Use(sim);
        Assert.True(sim.AmbushSpoken);
        Assert.True(sim.Figures.KnockOut(contact, sim.Seconds, sim.Events));
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("meet"));
        Assert.True(ViennaErrands.UntilTheShot(sim));
        ViennaErrands.Wait(sim, 0.5f);

        Assert.False(sim.Figures.States[contact].IsAlive);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("meet"));
        Assert.True(sim.Mission.CanBeCompleted);
        Assert.Equal(0, sim.Mission.Stats.Kills);
    }

    [Fact]
    public void TheSeatBesideTheAgent_GivesTheWordOnce_AfterAMomentSat_AndNoOtherPewDoes()
    {
        Level level = Build();
        SeatDef word = level.Def.Seats.Single(seat => seat.Id == Vienna.WordSeat);
        Assert.Equal(Vienna.TheWord, word.Gives);
        Assert.Equal(15, level.Def.Seats.Count(seat => seat.Room == Vienna.Nave && seat.Gives is null));
        FigureDef agent = level.Def.Figures.Single(figure => figure.Id == Vienna.Agent);
        Assert.InRange(Vector3.Distance(agent.Position, word.Position), 0.5f, 1f);

        GameSim sim = Bays.NewSimAt(level, Vienna.Bay, Difficulty.Agent, Vienna.WordAisleAt, 0f);
        Assert.Equal(Vienna.Nave, level.Rooms[sim.Player.Room].Def.Id);
        ViennaErrands.Face(sim, Vienna.WordSeatAt.X, Vienna.WordSeatAt.Z);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("SIT DOWN", sim.SitPrompt.Text);
        ViennaErrands.Use(sim);
        Assert.True(sim.PlayerSeated);
        ViennaErrands.Wait(sim, 1f);
        Assert.DoesNotContain(Vienna.TheWord, sim.Devices.Quest);
        ViennaErrands.Wait(sim, 6f);
        Assert.Contains(Vienna.TheWord, sim.Devices.Quest);
        Assert.Single(sim.Messages, message => message.Contains("THE FERRY NO LONGER RUNS", StringComparison.Ordinal));

        // The drop comes first on the list, but a player who knew where to go has lost nothing by it.
        Assert.Equal(ObjectiveState.Waiting, sim.Mission.StateOf("agent"));
    }

    [Fact]
    public void IfTheAgentIsDead_BeforeHeHasSpoken_TheMissionCannotBeDone()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.Agent);
        int agent = Enumerable.Range(0, level.Figures.Count).First(i => level.Figures[i].Def.Id == Vienna.Agent);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.True(sim.Mission.CanBeCompleted);
        sim.Figures.Hurt(agent, 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("agent"));
        Assert.False(sim.Mission.CanBeCompleted);
    }

    [Fact]
    public void TheWholeMission_TheDrop_TheChurch_TheWord_TheShot_AndNumberFourteen_CanBeDone()
    {
        Level level = Build();
        GameSim sim = Bays.NewSim(level, Vienna.Bay, Difficulty.Agent);
        WalkerBot bot = new(sim);
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        Assert.True(ViennaErrands.ToTheDrop(sim, bot, planner), $"Stopped at {sim.Player.Position} on the way to the drop.");
        double drop = sim.Seconds;
        Assert.True(ViennaErrands.ToTheAgent(sim, bot, planner), $"Stopped at {sim.Player.Position} in {bot.Room} on the way to the pew.");
        double church = sim.Seconds;
        Assert.True(ViennaErrands.ToTheContact(sim, bot, planner), $"Stopped at {sim.Player.Position} on the way to the rail.");
        double rail = sim.Seconds;
        Assert.True(ViennaErrands.UntilTheShot(sim));

        // The police are held still: this is that the errands and the way home join up, not that a run in a straight line lives.
        sim.Guards.Frozen = true;
        foreach ((float x, float z) in new[] { (41f, 18f), (40.5f, 51f), (39.5f, 84f), (100f, 85f), (133f, 85.6f), (135f, 87f), (135f, 93f) })
        {
            Assert.True(bot.WalkTo(x, z, seconds: 40f), $"Stopped at {sim.Player.Position} on the way to number 14.");
        }

        ViennaErrands.Wait(sim, 0.5f);
        output.WriteLine($"At a run: the drop at {drop:0} s, the word at {church:0} s, the rail at {rail:0} s, number 14 at {sim.Mission.Stats.Seconds:0} s.");
        Assert.Equal(Vienna.SafeHouse, bot.Room);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        foreach (string id in (string[])["drop", "agent", "meet", "word", "safehouse", "police"])
        {
            Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf(id));
        }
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