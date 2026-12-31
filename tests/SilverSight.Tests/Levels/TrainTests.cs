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
/// TRAIN (R16): the level is sound and is what was agreed with Gavin: fourteen carriages that stand still
/// while the land goes by, three ways along it, a rear that drops away for good, a kettle of steam that
/// refills at a tap, and a limit on the civilians you may kill that tightens with the clearance.
/// </summary>
public sealed class TrainTests(ITestOutputHelper output)
{
    private const float Step = 1f / 60f;

    private static Level Build(out List<string> problems)
    {
        problems = [];
        return Bays.BuildRig(Train.Bay, RigTime.Night, -1, problems);
    }

    private static GameSim Quiet(Level level, string difficulty = "agent")
    {
        GameSim sim = Bays.NewSim(level, Train.Bay, Difficulty.Find(difficulty));
        sim.Guards.Frozen = true;
        sim.Devices.Paused = true;
        return sim;
    }

    [Fact]
    public void TheLevel_BuildsWithNoTrouble_AndTheCheckerFindsItPlayable()
    {
        LevelDef def = Train.Build(out IReadOnlyList<string> builderProblems);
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
        Assert.Empty(SilverSight.Sim.Gear.LockCheck.Problems(level, Train.StartPad));
        Assert.Empty(new Mission(level, Difficulty.CovertAgent).Problems);
    }

    [Fact]
    public void ItIsFourteenCarriages_StandingStillWhileTheLandGoesBy_AndYouStartInYourBerthWithTheDossier()
    {
        Level level = Build(out _);
        Assert.Equal(14, Train.Carriages);
        Assert.True(Train.Carriages * Train.Pitch > 290f);
        Assert.NotNull(level.Def.Passing);
        Assert.True(level.Def.Passing.Speed > 10f);
        Assert.True(level.Def.Props.Count(prop => prop.Passing) > 40);

        GameSim sim = Quiet(level);
        Assert.Equal(Train.Compartment(Train.SleeperTwo, 2), level.Rooms[sim.Player.Room].Def.Id);
        Assert.Equal(["halden_s", "knife", "kettle"], sim.Weapons.Slots.Select(slot => slot.Definition.Id));
        Assert.True(sim.Devices.HasKettle && sim.Devices.KettleFull);
        for (int i = 0; i < 10; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Contains("train.dossier", sim.Devices.Quest);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("dossier"));
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }

    [Fact]
    public void ThreeWaysAlong_TheCorridor_TheRoofs_AndTheFootboard_AllJoinUp()
    {
        Level level = Build(out _);
        RoutePlanner planner = new(level, new BodyShape(0.3f, 1.8f, 0.4f));
        RoutePath path = new();
        (float s2, _) = Train.Span(Train.SleeperTwo);
        (float d2, _) = Train.Span(Train.DayTwo);
        (float mail, _) = Train.Span(Train.Mail);

        // The corridor of your own sleeper to the aisle of the second day coach.
        Vector3 corridor = new(s2 + 10f, 0f, -1.35f), aisle = new(d2 + 10f, 0f, 0f);
        Assert.True(planner.Plan(corridor, level.RoomIndex(Train.Inside(Train.SleeperTwo)), aisle, level.RoomIndex(Train.Inside(Train.DayTwo)), path));

        // Roof to roof, the length of the covered train, by the planks. (A walker won't take a ladder; the planks are level.)
        Vector3 rearRoof = new(d2 + 10f, Train.RoofY, 0f), frontRoof = new(mail + 10f, Train.RoofY, 0f);
        Assert.True(planner.Plan(rearRoof, level.RoomIndex(Train.Roof(Train.DayTwo)), frontRoof, level.RoomIndex(Train.Roof(Train.Mail)), path));

        // The footboard, from the gangway ahead of the first sleeper to the one behind the second day coach.
        Vector3 on = new(s2 + 10f, Train.FootboardY, Train.Out + 0.4f);
        Vector3 off = new(Train.Span(Train.DayTwo).X1 + 0.6f, 0f, 0.5f);
        Assert.True(planner.Plan(on, level.RoomIndex(Train.Footboard(Train.SleeperTwo)), off, level.RoomIndex(Train.GangwaySouth(Train.DayTwo)), path));

        // Every roof has a ladder at each end that reaches it.
        Assert.Equal(21, level.Def.Ladders.Count);
        Assert.All(level.Def.Ladders, ladder => Assert.Equal(Train.RoofY, ladder.TopY));
    }

    [Fact]
    public void WalkingBack_UncouplingTheRear_DropsItAndEveryoneInIt_ForGood()
    {
        Level level = Build(out _);
        GameSim sim = Quiet(level);
        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        (float s2, float s2End) = Train.Span(Train.SleeperTwo);
        float z = Train.DoorZ;

        void Walk(params (float X, float Z)[] points)
        {
            foreach ((float x, float pz) in points)
            {
                Assert.True(bot.WalkTo(x, pz, seconds: 40f), $"Stopped short of ({x}, {pz}) at {sim.Player.Position} in {bot.Room}.");
            }
        }

        // This is about the joins and the release: the men searching the carriages between are stood down,
        // since a frozen man in a metre of aisle is a wall.
        for (int g = 0; g < sim.Guards.All.Count; g++)
        {
            if (sim.Guards.All[g].Id.StartsWith("search.rear", StringComparison.Ordinal))
            {
                sim.Figures.States[sim.Guards.All[g].Figure].Absent = true;
                sim.Guards.CarryAway(g);
            }
        }

        // Out of the berth, east along the corridor, across the gangways and down the aisles to the release.
        float berth = s2 + Train.BerthMiddle(2);
        Walk((berth, 0.2f), (berth, z), (s2End - 1f, z));
        for (int car = Train.SleeperThree; car <= Train.DayTwo; car++)
        {
            (float x0, float x1) = Train.Span(car);
            // A sleeper's corridor runs down its north side; a day coach's aisle is down the middle, between the benches.
            if (car == Train.SleeperThree)
            {
                Walk((x0 - 0.6f, z), (x0 + 1f, z), (x1 - 1f, z));
            }
            else
            {
                Walk((x0 - 0.6f, z), (x0 + 0.9f, z), (x0 + 1f, 0f), (x1 - 0.9f, 0f), (x1 - 0.9f, z));
            }
        }

        // The release is inside, by the rear door: nobody is stood on what is about to go.
        Assert.Equal(Train.Inside(Train.DayTwo), bot.Room);

        int[] aboard = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Room == Train.Inside(Train.Troop) && level.Figures[i].Def.Guard is { Wave: 0 })];
        Assert.Equal(9, aboard.Length);
        Assert.All(aboard, figure => Assert.False(sim.Figures.States[figure].Absent));

        // Face the lever on the north side and hold Use.
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(0f - sim.Player.Yaw, MathF.Tau) }, Step);
        sim.Devices.Paused = false;
        for (int i = 0; i < 60 * 4 && sim.Mission.StateOf("uncouple") != ObjectiveState.Done; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        }

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("uncouple"));
        Assert.Contains("UNCOUPLED: THE REAR IS GONE", sim.Messages);
        Assert.True(sim.State.RoomGone[level.RoomIndex(Train.Inside(Train.Troop))]);
        Assert.True(sim.State.RoomGone[level.RoomIndex(Train.Roof(Train.Van))]);
        Assert.True(sim.State.RoomGone[level.RoomIndex(Train.GangwayNorth(Train.DayTwo))]);
        Assert.False(sim.State.RoomGone[level.RoomIndex(Train.Roof(Train.DayTwo))]);
        Assert.All(aboard, figure => Assert.True(sim.Figures.States[figure].Absent));

        // For good: they were seen aboard, so they are still drawn riding away; and they are out of it.
        // Fails without the rule: hidden was all they were. They went on thinking, an alarm brought the
        // reserves out solid in rooms that had gone, and they shot from a coach that was not there.
        Assert.All(aboard, figure => Assert.True(sim.Figures.States[figure].CarriedAway));
        GuardState[] behind = [.. sim.Guards.All.Where(guard => sim.State.RoomGone[level.RoomIndex(level.Figures[guard.Figure].Def.Room)])];
        Assert.True(behind.Length >= 12, $"Only {behind.Length} guards were aboard what was dropped.");
        Vector3[] left = [.. behind.Select(guard => sim.Figures.States[guard.Figure].Position)];
        sim.Guards.Frozen = false;
        sim.Guards.RaiseAlarmAt(sim.Player.Position, sim.Player.Room, sim.Events);
        for (int i = 0; i < 60 * 25; i++)
        {
            sim.Vitals.Heal(100f);
            sim.Step(PlayerCommand.Idle, Step);
        }

        for (int i = 0; i < behind.Length; i++)
        {
            FigureState body = sim.Figures.States[behind[i].Figure];
            Assert.True(body.Absent && behind[i].Mind == GuardMind.Down && !behind[i].SeesPlayer && !behind[i].HasSpotted, $"'{behind[i].Id}' is still in play: {behind[i].Mind}.");
            Assert.Equal(left[i], body.Position);
        }

        sim.Guards.Frozen = true;

        // Nothing sees or walks into what has gone, and it is not drawn.
        Vector3 here = sim.Player.Position + Vector3.UnitY * 1.6f;
        Assert.False(level.HasLineOfSight(sim.State, here, new Vector3(Train.Span(Train.Troop).X0 + 5f, 1.6f, z)));
        sim.Step(PlayerCommand.Idle, Step);
        bot.WalkTo(Train.Span(Train.Troop).X0 + 3f, z, seconds: 4f);
        Assert.True(sim.Player.Position.X < Train.Span(Train.DayTwo).X1 + 0.3f, $"The player walked out after the dropped coach: {sim.Player.Position}.");
        PortalView view = new();
        view.Flood(level, sim.State, here, sim.Player.Room, Matrix4x4.CreateLookAt(here, here + Vector3.UnitX, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1f, 1.7f, 0.05f, 400f));
        Assert.False(view.IsVisible(level.RoomIndex(Train.Inside(Train.Troop))));

        // It does not blink out: it falls back along the line, slowly at first, until the dark has it.
        for (int i = 0; i < 60 * 20; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.State.LeftBehindMetres > 100f, $"Only {sim.State.LeftBehindMetres:0} m behind after forty-five seconds.");
    }

    [Fact]
    public void TheKettleInHand_IsWorkedWithTheTrigger_AndShowsWhetherItIsFull()
    {
        Level level = Build(out _);
        GameSim sim = Quiet(level);
        int slot = sim.Weapons.Slots.Select((held, index) => (held, index)).First(pair => pair.held.Definition.Id == "kettle").index;
        sim.Step(PlayerCommand.Idle with { SelectWeapon = slot + 1 }, Step);
        for (int i = 0; i < 90; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal("kettle", sim.Weapons.Current?.Definition.Id);
        Assert.Equal(1, sim.Weapons.Current!.Magazine);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Contains("STEAM", sim.Messages);
        Assert.True(sim.State.Steam[sim.Player.Room] > 0f);
        Assert.False(sim.Devices.KettleFull);
        Assert.Equal(0, sim.Weapons.Current.Magazine);

        // Empty, it stays in the hand and does nothing more.
        sim.Messages.Clear();
        for (int i = 0; i < 120; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i == 90 ? CommandButtons.Fire : CommandButtons.None }, Step);
        }

        Assert.DoesNotContain("STEAM", sim.Messages);
        Assert.Equal("kettle", sim.Weapons.Current?.Definition.Id);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void OnTheRoof_AGantryStrikesWhoeverStandsTall_AndPassesOverWhoeverGetsDown(bool crouched, bool struck)
    {
        Level level = Build(out _);
        (float x0, _) = Train.Span(Train.SleeperTwo);
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(x0 + 10f, Train.RoofY, 0f), 0f);
        sim.Guards.Frozen = true;
        Assert.Equal(Train.Roof(Train.SleeperTwo), level.Rooms[sim.Player.Room].Def.Id);
        Assert.Equal(2, level.Def.Passing!.Bars.Length);
        float before = sim.Vitals.Health;

        // Twenty seconds: both gantries go over. The men posted up here go down on a knee for each.
        GuardState[] up = [.. sim.Guards.All.Where(guard => guard.Id.StartsWith("roof.", StringComparison.Ordinal))];
        Assert.Equal(4, up.Length);
        bool[] ducked = new bool[up.Length];
        sim.Guards.Frozen = false;
        foreach (GuardState guard in sim.Guards.All.Where(guard => !up.Contains(guard)))
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }

        for (int i = 0; i < 60 * 20; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = crouched ? CommandButtons.Crouch : CommandButtons.None }, Step);
            for (int g = 0; g < up.Length; g++)
            {
                ducked[g] |= up[g].KneeLeft > 0f;
            }
        }

        Assert.All(ducked, Assert.True);

        Assert.Contains("GANTRY AHEAD: GET DOWN", sim.Messages);
        Assert.Equal(struck, sim.Messages.Contains("STRUCK BY A GANTRY"));
        Assert.Equal(struck, sim.Vitals.Health < before || sim.PlayerDead);

        // Inside a carriage nothing reaches you.
        GameSim inside = Quiet(level);
        for (int i = 0; i < 60 * 20; i++)
        {
            inside.Step(PlayerCommand.Idle, Step);
        }

        Assert.DoesNotContain("STRUCK BY A GANTRY", inside.Messages);
    }

    [Fact]
    public void HandsEmpty_YouAreAPassenger_AndSatInAFreeSeat_ASoldierWalksByWithoutALook()
    {
        Level level = Build(out _);
        Assert.True(level.Def.Mission!.PassengerCover);
        Assert.Contains(Train.Inside(Train.Troop), level.Def.Mission.Restricted);
        Assert.Contains(Train.Roof(Train.DayOne), level.Def.Mission.Restricted);
        Assert.DoesNotContain(Train.Inside(Train.DayOne), level.Def.Mission.Restricted);
        Assert.True(level.Def.Seats.Count >= 100);

        // In the aisle of the first day coach, beside the second bay on the south side, facing its window seat.
        (float x0, _) = Train.Span(Train.DayOne);
        SeatDef want = level.Def.Seats.First(seat => seat.Id == $"car.{Train.DayOne}.seat.s2.w.aisle");
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(want.Position.X + 0.9f, 0f, 0.3f), 0f);
        GuardState walker = sim.Guards.All.First(guard => guard.Id == "search.rear.2");
        foreach (GuardState guard in sim.Guards.All.Where(guard => guard != walker))
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }

        void Run(int steps, CommandButtons buttons = CommandButtons.None)
        {
            for (int i = 0; i < steps; i++)
            {
                sim.Step(PlayerCommand.Idle with { Buttons = i == 0 ? buttons : CommandButtons.None }, Step);
            }
        }

        if (sim.Weapons.Phase != SilverSight.Sim.Weapons.WeaponPhase.Holstered)
        {
            Run(60, CommandButtons.Holster);
        }

        Run(1);
        Assert.True(sim.Guards.Disguised);
        Vector3 to = want.Position - sim.Player.Position;
        float yaw = MathF.Atan2(-to.X, -to.Z);
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(yaw - sim.Player.Yaw, MathF.Tau) }, Step);
        Run(2);
        Assert.Equal("SIT DOWN", sim.SitPrompt.Text);
        Run(40, CommandButtons.Use);
        Assert.True(sim.PlayerSeated);
        Assert.Equal("STAND UP", sim.SitPrompt.Text);
        Assert.True(Vector3.Distance(sim.ViewEye, want.Position + Vector3.UnitY * GameSim.SitEyeHeight) < 0.05f);

        // He is brought to stand over you, looking straight at you, for longer than a passenger on their
        // feet would get away with: nothing.
        FigureState body = sim.Figures.States[walker.Figure];
        sim.Guards.Frozen = true;
        for (int i = 0; i < 60 * 14; i++)
        {
            Vector3 beside = new(sim.Player.Position.X + 1.2f, 0f, sim.Player.Position.Z);
            sim.Figures.Place(walker.Figure, beside, MathF.PI / 2f, sim.Player.Room);
            sim.Guards.Frozen = false;
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(walker.SeesPlayer);
        Assert.False(walker.HasSpotted);
        Assert.True(sim.PlayerSeated);
        Assert.True(sim.Guards.Doubt < 0.1f);

        // On your feet beside him for as long, he knows you: he is one of the men going through the train
        // checking faces, and anyone standing near him gets looked at. (Nearness to an off-duty soldier
        // gives nobody away; that is the crowd rule. Sitting down is the answer to a searcher.)
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        Run(2);
        Assert.False(sim.PlayerSeated);
        for (int i = 0; i < 60 * 14; i++)
        {
            sim.Figures.Place(walker.Figure, new Vector3(sim.Player.Position.X + 1.2f, 0f, sim.Player.Position.Z), MathF.PI / 2f, sim.Player.Room);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(walker.Def.ChecksFaces);
        Assert.True(walker.HasSpotted);

        // And a pistol in your hand beside any of them is seen at once.
        bool spotted = false;
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, Step);
        for (int i = 0; i < 60 * 14 && !spotted; i++)
        {
            sim.Figures.Place(walker.Figure, new Vector3(sim.Player.Position.X + 1.2f, 0f, sim.Player.Position.Z), MathF.PI / 2f, sim.Player.Room);
            sim.Step(PlayerCommand.Idle, Step);
            spotted = walker.HasSpotted;
        }

        Assert.True(spotted);

        // And nobody sits down once they have been seen for what they are.
        Run(2);
        Assert.Equal(string.Empty, sim.SitPrompt.Text);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void RunningOverARoof_IsHeardInTheCarriageBeneath_AndCreepingOverItIsNot(bool crouched, bool heard)
    {
        Level level = Build(out _);
        (float x0, _) = Train.Span(Train.Saloon);
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(x0 + 4f, Train.RoofY, -0.6f), 0f);
        GuardState below = sim.Guards.All.First(guard => guard.Id == "search.front.2");
        foreach (GuardState guard in sim.Guards.All.Where(guard => guard != below))
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }

        // East along the roof, over the head of the man in the saloon.
        float east = MathF.IEEERemainder(-MathF.PI / 2f - sim.Player.Yaw, MathF.Tau);
        sim.Step(PlayerCommand.Idle with { LookYaw = east }, Step);
        bool noticed = false;
        for (int i = 0; i < 60 * 2; i++)
        {
            sim.Step(PlayerCommand.Idle with { Move = new Vector2(0f, 1f), Buttons = crouched ? CommandButtons.Crouch : CommandButtons.None }, Step);
            noticed |= below.Mind is not (GuardMind.Post or GuardMind.Patrol) || below.Notice > 0f;
        }

        Assert.True(sim.Player.Position.X > x0 + 5f, $"The player did not go east: {sim.Player.Position}.");
        Assert.Equal(heard, noticed);
    }

    /// <summary>The level with some objectives left out, for a test that is about something else.</summary>
    private static Level Without(params string[] objectives)
    {
        LevelDef def = Train.Build();
        return Level.Build(def with { Mission = def.Mission! with { Objectives = [.. def.Mission.Objectives.Where(objective => !objectives.Contains(objective.Id))] } });
    }

    private static GameSim InTheCab(Level level, string difficulty = "agent")
    {
        (float x0, _) = Train.Span(Train.Engine);
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Find(difficulty), new Vector3(x0 + 18.6f, 0f, Train.In - 0.8f), MathF.PI);
        foreach (GuardState guard in sim.Guards.All)
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }

        return sim;
    }

    private static void PullTheBrake(GameSim sim)
    {
        for (int i = 0; i < 60 * 3 && sim.Mission.StateOf("brake") != ObjectiveState.Done; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        }

        for (int i = 0; i < 60 * 9; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }
    }

    [Fact]
    public void TheBrake_StopsTheTrain_ButTheSideDoorStaysShutWhileThereIsWorkLeftAboard()
    {
        // Fails without the rule: the brake unlocked the door at once, and a player who stepped down
        // with the rear still coupled on stood in the snow for good (first review, 24 Dec 2026).
        // (The dossier is back in the berth and this sim starts in the cab: left out, so one thing is left to do.)
        Level level = Without("dossier");
        GameSim sim = InTheCab(level);
        (float x0, _) = Train.Span(Train.Engine);
        int door = SilverSight.Sim.Gear.Devices.DoorNear(level, new Vector2(x0 + 17f, Train.In + 0.15f));
        Assert.True(door >= 0 && sim.State.DoorLocked[door]);
        PullTheBrake(sim);

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("brake"));
        Assert.Equal(0f, sim.State.Speed);
        double stopped = sim.State.LandTravelled;
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(stopped, sim.State.LandTravelled);
        Assert.True(sim.State.DoorLocked[door]);
        Assert.Equal(1, sim.Mission.RemainingBeforeLeaving);
        Assert.Contains("THE DOOR STAYS SHUT: 1 STILL TO DO", sim.Messages);
    }

    [Fact]
    public void WithNothingLeftToDo_TheBrakeOpensTheSideDoor_ThreeStepsGoDownToTheSnow_AndThatEndsIt()
    {
        Level level = Without("uncouple", "dossier");
        GameSim sim = InTheCab(level);
        (float x0, _) = Train.Span(Train.Engine);
        int door = SilverSight.Sim.Gear.Devices.DoorNear(level, new Vector2(x0 + 17f, Train.In + 0.15f));
        sim.Step(PlayerCommand.Idle, Step);
        PullTheBrake(sim);
        Assert.False(sim.State.DoorLocked[door]);
        Assert.Contains("STOPPED: THE SIDE DOOR IS UNLOCKED", sim.Messages);

        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(x0 + 17f, Train.In - 0.6f, seconds: 10f));
        bot.WalkTo(x0 + 17f, Train.Out + 2.5f, seconds: 10f);
        Assert.Equal(Train.Trackside, bot.Room);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);

        // And the steps are steps: from the snow a body walks back up them into the cab.
        GameSim back = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(x0 + 17f, -1.2f, Train.Out + 2.5f), 0f);
        back.Guards.Frozen = true;
        back.State.DoorLocked[door] = false;
        SilverSight.Tests.Support.WalkerBot up = new(back);
        Assert.Equal(Train.Trackside, up.Room);
        up.WalkTo(x0 + 17f, 0.5f, seconds: 12f);
        Assert.Equal(Train.Cab, up.Room);
    }

    [Fact]
    public void EveryRoofGuard_WalksHisWholeBeat_OverThePlanksFromRoofToRoof()
    {
        // Fails without the collider's rule about walls a storey below: each stopped 0.2 m short of
        // the first plank and stood there for good.
        Level level = Build(out _);
        GameSim sim = Bays.NewSim(level, Train.Bay, Difficulty.Agent);
        (string Id, int From, int To)[] beats = [("roof.rear", Train.Troop, Train.Van), ("roof.days", Train.DayOne, Train.DayTwo), ("roof.sleepers", Train.SleeperOne, Train.SleeperThree), ("roof.front", Train.Mail, Train.Dining)];
        GuardState[] up = [.. beats.Select(beat => sim.Guards.All.First(guard => guard.Id == beat.Id))];
        float[] west = [.. up.Select(_ => float.MaxValue)], east = [.. up.Select(_ => float.MinValue)];
        for (int i = 0; i < 60 * 150; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            for (int g = 0; g < up.Length && i % 20 == 0; g++)
            {
                float x = sim.Figures.States[up[g].Figure].Position.X;
                west[g] = MathF.Min(west[g], x);
                east[g] = MathF.Max(east[g], x);
            }
        }

        for (int g = 0; g < up.Length; g++)
        {
            Assert.True(west[g] < Train.Span(beats[g].From).X0 + 6f, $"'{beats[g].Id}' got no further west than {west[g]:0.0}.");
            Assert.True(east[g] > Train.Span(beats[g].To).X0 + 14f, $"'{beats[g].Id}' got no further east than {east[g]:0.0}.");
        }
    }

    [Fact]
    public void AsAPassenger_YouCanPassASoldierInASleepersCorridor_AndRunPastOneInHisSeat()
    {
        // Fails without the wider corridor and the give-way rule (he was a wall, and killed you for
        // standing in front of him), and without the footstep rule (men left their seats to see who ran by).
        // (The man in this corridor is one of the searchers, who since the second review looks hard at
        // anyone on their feet. This is about the width and the giving way, so here he is an ordinary soldier.)
        LevelDef def = Train.Build();
        Level level = Level.Build(def with { Figures = [.. def.Figures.Select(figure => figure.Guard is { ChecksFaces: true } guard ? figure with { Guard = guard with { ChecksFaces = false } } : figure)] });
        (float s1, float s1End) = Train.Span(Train.SleeperOne);
        Assert.True(Train.CorridorZ - -Train.In >= 1.35f);
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(s1End - 2f, 0f, -1.2f), MathF.PI / 2f);
        GuardState searcher = sim.Guards.All.First(guard => guard.Id == "search.front.1");
        foreach (GuardState guard in sim.Guards.All.Where(guard => guard != searcher))
        {
            sim.Figures.States[guard.Figure].Absent = true;
        }

        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.True(sim.Guards.Disguised);
        Assert.True(bot.WalkTo(s1 + 1.5f, -1.2f, seconds: 30f), $"Stopped in the corridor at {sim.Player.Position}; he is at {sim.Figures.States[searcher.Figure].Position}.");
        Assert.False(searcher.HasSpotted);
        Assert.False(sim.PlayerDead);

        // Down the first day coach at a run, hands empty, past the soldier in his seat: he stays in it.
        (float d1, float d1End) = Train.Span(Train.DayOne);
        GameSim coach = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(d1 + 1.5f, 0f, 0f), -MathF.PI / 2f);
        GuardState sitter = coach.Guards.All.First(guard => guard.Id == "seat.day1");
        foreach (GuardState guard in coach.Guards.All.Where(guard => guard != sitter))
        {
            coach.Figures.States[guard.Figure].Absent = true;
        }

        SilverSight.Tests.Support.WalkerBot runner = new(coach);
        Assert.True(runner.WalkTo(d1End - 1.5f, 0f, seconds: 20f));
        Assert.True(sitter.Seated, $"He got up: {sitter.Mind}, notice {sitter.Notice:0.00}.");
        Assert.False(sitter.HasSpotted);
    }

    [Fact]
    public void TheDiningCarsSeatedSoldier_GetsUpOntoClearFloor_NotIntoTheTable()
    {
        Level level = Build(out _);
        GameSim sim = Bays.NewSim(level, Train.Bay, Difficulty.Agent);
        foreach (GuardState man in sim.Guards.All.Where(guard => guard.Def.Seated))
        {
            FigureState body = sim.Figures.States[man.Figure];
            Vector3 sat = body.Position;
            man.Alert = true;
            sim.Step(PlayerCommand.Idle, Step);
            Assert.False(man.Seated);
            Assert.True(Vector3.Distance(sat with { Y = 0f }, body.Position with { Y = 0f }) > 0.5f, $"'{man.Id}' stayed in his seat.");
            foreach (PropDef prop in level.Def.Props.Where(prop => !prop.Passing && !prop.Scenery))
            {
                bool inside = body.Position.X > prop.Min.X && body.Position.X < prop.Max.X && body.Position.Z > prop.Min.Z && body.Position.Z < prop.Max.Z
                    && prop.Min.Y < body.Position.Y + 0.3f && prop.Max.Y > body.Position.Y;
                Assert.False(inside, $"'{man.Id}' ended up inside '{prop.Id}'.");
            }

            // And where he is sent back to stand is floor too.
            PadDef post = level.FindPad(man.Def.Route![0])!;
            Assert.DoesNotContain(level.Def.Props, prop => !prop.Passing && !prop.Scenery && prop.Min.Y < 0.3f && prop.Max.Y > 0f
                && post.Position.X > prop.Min.X - 0.25f && post.Position.X < prop.Max.X + 0.25f && post.Position.Z > prop.Min.Z - 0.25f && post.Position.Z < prop.Max.Z + 0.25f);
        }
    }

    [Fact]
    public void UncoupledOnATrainThatHasStopped_TheRearIsStillThereToBeSeen()
    {
        // Fails without the fix: the distance it had fallen behind stayed 0 on a stopped train, and at
        // 0 it was not drawn, so it blinked out as it had before the first play-test's note.
        Level level = Build(out _);
        GameSim sim = Quiet(level);
        sim.State.Speed = 0f;
        Assert.Equal(0f, sim.State.LeftBehindMetres);
        int lever = Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == Train.Coupling);
        foreach (string room in level.Def.Devices[lever].Links)
        {
            sim.State.RoomGone[level.RoomIndex(room)] = true;
        }

        sim.Devices.NoteUncoupled();
        sim.Step(PlayerCommand.Idle, Step);
        Assert.True(sim.State.LeftBehindMetres > 0f);

        // It rolls back a few metres on the slack and stands there: a gap to be seen, not a coach a
        // centimetre off behind a wall that is not there.
        for (int i = 0; i < 60 * 10; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(GameSim.StandRollMetres, sim.State.LeftBehindMetres, 3);
        for (int i = 0; i < 120; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(GameSim.StandRollMetres, sim.State.LeftBehindMetres, 3);
    }

    [Fact]
    public void PuttingTheGuardToSleep_ForTheTelegramOnHisDesk_IsNoHarm_ButShootingHimIs()
    {
        // Gavin, 31 Dec 2026: "a bit unintuitive having the telegram guy be a civilian as well".
        Level level = Build(out _);
        int guard = Enumerable.Range(0, level.Figures.Count).Single(i => level.Figures[i].Def.Id == "guard");
        foreach (bool shot in new[] { false, true })
        {
            GameSim sim = Bays.NewSim(level, Train.Bay, Difficulty.SecretAgent);
            sim.Step(PlayerCommand.Idle, 1f / 60f);
            if (shot)
            {
                sim.Figures.Hurt(guard, 1000f, sim.Seconds, sim.Events);
            }
            else
            {
                sim.Figures.KnockOut(guard, sim.Seconds, sim.Events);
            }

            sim.Step(PlayerCommand.Idle, 1f / 60f);
            Assert.Equal(shot ? 1 : 0, sim.Mission.Stats.CiviliansHarmed);
        }
    }

    [Fact]
    public void TheTelegramMatters_OnSecret_AndIsLostForGoodWithTheRear_AndPapersAreNamedWhenTaken()
    {
        Level level = Build(out _);
        ObjectiveDef route = level.Def.Mission!.Objectives.First(objective => objective.Id == "route");
        Assert.Equal([Train.PassengerList, Train.Telegram], route.Targets);

        // The list is on the officers' table, the key on the steward's counter: neither on the floor.
        Assert.True(level.Def.Items.First(item => item.Id == Train.PassengerList).Position.Y > 0.7f);
        Assert.True(level.Def.Items.First(item => item.Id == "train.steward_key").Position.Y > 0.8f);

        GameSim sim = Quiet(level, "secret");
        for (int i = 0; i < 10; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Contains("TAKEN: DOSSIER", sim.Messages);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("route"));
        int lever = Enumerable.Range(0, level.Def.Devices.Count).First(i => level.Def.Devices[i].Id == Train.Coupling);
        foreach (string room in level.Def.Devices[lever].Links)
        {
            sim.State.RoomGone[level.RoomIndex(room)] = true;
        }

        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("route"));
        Assert.False(sim.Mission.CanBeCompleted);

        // On Agent it is not asked for, and dropping the rear costs nothing.
        GameSim agent = Quiet(level);
        foreach (string room in level.Def.Devices[lever].Links)
        {
            agent.State.RoomGone[level.RoomIndex(room)] = true;
        }

        agent.Step(PlayerCommand.Idle, Step);
        Assert.True(agent.Mission.CanBeCompleted);
    }

    [Fact]
    public void FromOutside_NothingOfTheInsideShows_AndTheTrainStandsOnWheelsAndRails()
    {
        Level level = Build(out _);
        HashSet<string> drawn = [.. level.Def.Props.Select(prop => prop.Id)];
        for (int car = Train.Mail; car < Train.Carriages; car++)
        {
            Assert.Contains($"car.{car}.skin.n.low", drawn);
            Assert.Contains($"car.{car}.skin.n.high", drawn);
            Assert.Contains($"car.{car}.frame", drawn);
            Assert.Contains($"car.{car}.bogie.w", drawn);

            // The south side is a skin where there is no footboard, and the footboard's own wall where there is.
            bool footboard = car is >= Train.FirstFootboard and <= Train.LastFootboard;
            Assert.Equal(!footboard, drawn.Contains($"car.{car}.skin.s.low"));
            if (footboard)
            {
                // And from the footboard every window on that side is a window: a look goes through it both ways.
                int board = level.RoomIndex(Train.Footboard(car));
                Assert.Equal(Train.WindowsOf(car).Length, level.Rooms[board].Portals.Count(portal => level.Portals[portal].Def.Fence));
            }
        }

        Assert.Contains("van.rear", drawn);
        Assert.Contains("cab.skin.s.west", drawn);
        Assert.Contains("cab.roof", drawn);
        Assert.Contains("rail.n", drawn);
        Assert.Contains("engine.smokebox", drawn);

        // A man on the footboard is seen from the seats now: it used to be a blank wall.
        (float x0, _) = Train.Span(Train.DayOne);
        float middle = x0 + Train.BayMiddle(Train.DayOne, 2);
        Assert.True(level.HasLineOfSight(null, new Vector3(middle, 1.5f, 0f), new Vector3(middle, Train.FootboardY + 1.6f, Train.Out + 0.4f)));
    }
    [Fact]
    public void SomeoneInASeat_CowersWhereTheySit_AndStruckThereSlumpsInIt()
    {
        Level level = Build(out _);
        GameSim sim = Quiet(level);
        int[] seated = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def is { Role: FigureRole.Civilian, Clip: "sit" })];
        Assert.True(seated.Length >= 8);

        sim.People.FrightenAllForPicture();
        sim.Step(PlayerCommand.Idle, Step);
        Assert.All(seated, figure => Assert.Equal("sit_cower", sim.Figures.States[figure].ClipName));

        // Every one of them, knocked out: slumped where they sit. (They used to be slid off the seat
        // and laid flat; between two seats a body's length does not fit, and they lay through the
        // seat behind. TrainBodyTests holds every part of them clear of the furniture.)
        foreach (int figure in seated)
        {
            Vector3 sat = sim.Figures.States[figure].Position;
            sim.Figures.KnockOut(figure, sim.Seconds, sim.Events);
            sim.Step(PlayerCommand.Idle, Step);
            sim.Step(PlayerCommand.Idle, Step);
            Assert.Equal(sat, sim.Figures.States[figure].Position);
            Assert.Equal("sit_slump", sim.Figures.States[figure].ClipName);
        }
    }
    [Fact]
    public void TheKettle_FillsTheCarriageWithSteam_NobodySeesThroughIt_AndATapFillsItAgain()
    {
        Level level = Build(out _);
        GameSim sim = Quiet(level);
        (float s2, _) = Train.Span(Train.SleeperTwo);
        SilverSight.Tests.Support.WalkerBot bot = new(sim);
        float berth = s2 + Train.BerthMiddle(2);
        Assert.True(bot.WalkTo(berth, 0.2f, seconds: 10f));
        Assert.True(bot.WalkTo(berth, Train.DoorZ, seconds: 10f));
        int corridor = level.RoomIndex(Train.Inside(Train.SleeperTwo));
        Assert.Equal(corridor, sim.Player.Room);

        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Gadget }, Step);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Contains("STEAM", sim.Messages);
        Assert.False(sim.Devices.KettleFull);
        Assert.True(sim.State.Steam[corridor] > GameSim.SteamSeconds - 1f);
        Assert.Equal(0f, sim.State.Steam[level.RoomIndex(Train.Inside(Train.DayOne))]);

        // A soldier put at the end of the corridor, looking straight down it at you, sees nothing.
        sim.Guards.Frozen = false;
        GuardState watcher = sim.Guards.All.First(guard => guard.Id == "search.rear.2");
        FigureState body = sim.Figures.States[watcher.Figure];
        for (int i = 0; i < 60 * 3; i++)
        {
            body.Position = new Vector3(s2 + 18f, 0f, Train.DoorZ);
            body.Room = corridor;
            body.Yaw = MathF.PI / 2f;
            sim.Guards.Step(new PlayerSeen(sim.Player.Position, sim.Player.Eye, sim.Player.Height, corridor, 0f, false, sim.Player.Yaw, Vector3.UnitX, true), Step, sim.Seconds, sim.Events);
        }

        Assert.False(watcher.SeesPlayer);
        Assert.False(watcher.HasSpotted);

        // Steam clears; the same man, the same place, now sees you.
        for (int i = 0; i < 60 * 26; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(0f, sim.State.Steam[corridor]);

        // An empty kettle does nothing; the tap at the corridor's east end fills it.
        sim.Messages.Clear();
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Gadget }, Step);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.DoesNotContain("STEAM", sim.Messages);
        sim.Guards.Frozen = true;
        Assert.True(bot.WalkTo(s2 + 18.6f, -1.4f, seconds: 12f));
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(0f - sim.Player.Yaw, MathF.Tau) }, Step);
        sim.Devices.Paused = false;
        for (int i = 0; i < 60 * 3 && !sim.Devices.KettleFull; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        }

        Assert.True(sim.Devices.KettleFull);
    }

    [Fact]
    public void ASeatedSoldier_SitsUntilHeSeesYou_ThenIsOnHisFeetInFrontOfTheSeat_AndStruckInItSlumpsThere()
    {
        Level level = Build(out _);
        (float x0, _) = Train.Span(Train.DayOne);
        GameSim sim = Bays.NewSimAt(level, Train.Bay, Difficulty.Agent, new Vector3(x0 + 1.2f, 0f, 0f), 0f);
        GuardState[] seated = [.. sim.Guards.All.Where(guard => guard.Def.Seated)];
        Assert.True(seated.Length >= 6);
        Assert.All(seated, guard => Assert.True(guard.Seated && sim.Figures.States[guard.Figure].ClipName == "sit"));

        // The one in this coach faces the door you are stood at, a few bays off, under the lamps. A
        // passenger in the doorway is nothing to him; one with a pistol out is.
        GuardState man = seated.First(guard => guard.Id == "seat.day1");
        Vector3 sat = sim.Figures.States[man.Figure].Position;
        for (int i = 0; i < 60 * 4; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = i == 0 && sim.Weapons.Phase != SilverSight.Sim.Weapons.WeaponPhase.Holstered ? CommandButtons.Holster : CommandButtons.None }, Step);
        }

        Assert.True(man.Seated);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, Step);
        for (int i = 0; i < 60 * 10 && man.Seated; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.False(man.Seated);
        Assert.NotEqual("sit", sim.Figures.States[man.Figure].ClipName);
        Assert.InRange(Vector3.Distance(sat, sim.Figures.States[man.Figure].Position), Guards.OffSeatMetres - 0.1f, Guards.OffSeatMetres + 0.1f);

        // One knocked out where he sits slumps in the seat: he is not slid off it and laid through
        // the seat behind. So does one killed in it.
        GuardState other = seated.First(guard => guard.Id == "seat.saloon");
        Vector3 before = sim.Figures.States[other.Figure].Position;
        sim.Figures.KnockOut(other.Figure, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.False(other.Seated);
        Assert.Equal(before, sim.Figures.States[other.Figure].Position);
        Assert.Equal("sit_slump", sim.Figures.States[other.Figure].ClipName);

        GuardState shot = seated.First(guard => guard.Id == "troop.1");
        before = sim.Figures.States[shot.Figure].Position;
        Assert.True(shot.Seated);
        sim.Figures.Hurt(shot.Figure, 500f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(before, sim.Figures.States[shot.Figure].Position);
        Assert.Equal("sit_slump", sim.Figures.States[shot.Figure].ClipName);
    }

    [Theory]
    [InlineData("agent", 5)]
    [InlineData("secret", 3)]
    [InlineData("covert", 0)]
    public void YouMayKillSoManyCivilians_AndNoMore_AndWhatAGuardsBulletDoesIsNotCounted(string difficulty, int allowed)
    {
        Level level = Build(out _);
        GameSim sim = Quiet(level, difficulty);
        int[] passengers = [.. Enumerable.Range(0, level.Figures.Count).Where(i => level.Figures[i].Def.Role == FigureRole.Civilian)];
        Assert.True(passengers.Length >= 12);

        // One shot by a guard: not yours.
        sim.Mission.NoteGuardHit(passengers[^1], sim.Tick + 1);
        sim.Figures.Hurt(passengers[^1], 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(0, sim.Mission.Stats.CiviliansKilled);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("passengers"));

        for (int i = 0; i < allowed; i++)
        {
            sim.Figures.Hurt(passengers[i], 1000f, sim.Seconds, sim.Events);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(allowed, sim.Mission.Stats.CiviliansKilled);
        Assert.NotEqual(ObjectiveState.Failed, sim.Mission.StateOf("passengers"));

        sim.Figures.Hurt(passengers[allowed], 1000f, sim.Seconds, sim.Events);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("passengers"));
    }

    [Fact]
    public void TheWayOffIsTheSnowBesideTheStoppedEngine_AndEveryManOnARouteWalksIt()
    {
        Level level = Build(out _);
        Mission mission = new(level, Difficulty.Agent);
        Assert.Equal([level.RoomIndex(Train.Trackside)], mission.ExitRooms);

        GameSim sim = Bays.NewSim(level, Train.Bay, Difficulty.SecretAgent);
        GuardState[] walkers = [.. sim.Guards.All.Where(guard => guard.Def is { Wave: 0, Route.Length: > 1 })];
        Vector3[] began = [.. walkers.Select(guard => sim.Figures.States[guard.Figure].Position)];
        float[] furthest = new float[walkers.Length];
        for (int i = 0; i < 60 * 60; i++)
        {
            // The player stays shut in the berth: nobody should find them there in a minute.
            sim.Step(PlayerCommand.Idle with { Buttons = i == 0 ? CommandButtons.Holster : CommandButtons.None }, Step);
            for (int w = 0; w < walkers.Length && i % 30 == 0; w++)
            {
                furthest[w] = MathF.Max(furthest[w], Vector3.Distance(began[w], sim.Figures.States[walkers[w].Figure].Position));
            }
        }

        Assert.True(walkers.Length >= 9);
        for (int w = 0; w < walkers.Length; w++)
        {
            Assert.True(furthest[w] > 1.5f, $"'{walkers[w].Id}' never left his post: {furthest[w]:0.0} m.");
        }

        Assert.False(sim.Guards.AlarmOn);
    }
}