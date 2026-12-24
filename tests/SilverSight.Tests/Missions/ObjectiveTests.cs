using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Support;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>
/// Objectives (R12 P1, BRIEF §10): each kind is done by the thing it asks for and by nothing else, fails
/// when it should, and is in play only on the difficulties it is set for. The world is changed directly
/// here (a device marked opened, a lamp put out); that each of those can be brought about by playing is
/// what the device, guard and weapon tests are for.
/// </summary>
public sealed class ObjectiveTests
{
    /// <summary>
    /// Two rooms and a door between them. West: the player, a card, a reader, a camera, a lamp, a drum, a
    /// place to plant a bug. East: a guard, a doctor, another lamp, an alarm button.
    /// </summary>
    private static GameSim World(string difficulty, params ObjectiveDef[] objectives)
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b =>
        {
            b.Item("card", "west", new Vector3(8f, 0f, 8f), ItemKind.Card, CardLevel.Blue);
            b.Device(new DeviceDef { Id = "reader", Room = "west", Position = new Vector3(11.97f, 1.3f, 3.9f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue, Door = new Vector2(12.15f, 5f) });
            b.Device(new DeviceDef { Id = "camera", Room = "west", Position = new Vector3(1f, 2.6f, 1f), Kind = DeviceKind.Camera });
            b.Device(new DeviceDef { Id = "spot", Room = "west", Position = new Vector3(6f, 1.2f, 0.05f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Bug });
            b.Lamp("lamp.west", "west", new Vector3(6f, 2.8f, 5f), Vector3.One, 8f);
            b.Lamp("lamp.east", "east", new Vector3(18f, 2.8f, 5f), Vector3.One, 8f);
            b.Drum("drum", "west", new Vector3(2f, 0f, 8f));
            b.Button("alarm", "east", new Vector3(24.2f, 1.3f, 5f), ButtonAction.Alarm, "button_hurt");
            b.Guard("guard", "east", new Vector3(20f, 0f, 2f), 90f, new GuardDef());
            b.Guard("officer", "east", new Vector3(22f, 0f, 8f), 90f, new GuardDef(GuardKind.Officer));
            b.Person("doctor", "east", new Vector3(16f, 0f, 8f), 0f, "coat_woman", FigureRole.Civilian);
            b.Figure("target", "east", new Vector3(23f, 0f, 1f), 0f, "idle", "guard");
            b.Mission = new MissionDef("Test") { Objectives = objectives };
        });
        GameSim sim = new(level, new Vector3(4f, 0f, 5f), 0f, difficulty: Difficulty.Find(difficulty), guardTuning: Quiet);
        sim.Guards.Frozen = true;
        return sim;
    }

    private static ObjectiveDef Objective(string id, ObjectiveKind kind, params string[] targets) => new(id, kind, id) { Targets = targets };

    private static int Device(GameSim sim, string id) => Enumerable.Range(0, sim.Level.Def.Devices.Count).Single(i => sim.Level.Def.Devices[i].Id == id);

    private static int Figure(GameSim sim, string id) => Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == id);

    private static ObjectiveState After(GameSim sim, string id, float seconds = Step)
    {
        Run(sim, seconds);
        return sim.Mission.StateOf(id);
    }

    [Fact]
    public void ALevelWithNoMission_HasNothingToDo_NeverEnds_AndStillCounts()
    {
        Level level = TwoHalls(null, _ => { });
        GameSim sim = new(level, new Vector3(4f, 0f, 5f), 0f);

        Run(sim, 2f);

        Assert.Empty(sim.Mission.Objectives);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.Equal(2f, sim.Mission.Stats.Seconds, 2);
    }

    [Fact]
    public void Reach_IsDoneByStandingInTheRoom_AndNotBefore()
    {
        GameSim sim = World("agent", Objective("go east", ObjectiveKind.Reach, "east"));
        Assert.Equal(ObjectiveState.Open, After(sim, "go east", 1f));

        Assert.True(new WalkerBot(sim).WalkTo(11f, 5f));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("go east"));
        Assert.True(new WalkerBot(sim).WalkTo(15f, 5f));

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("go east"));
        Assert.Contains("DONE: GO EAST", sim.Messages);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.ObjectiveDone && e.Subject == 0);
    }

    [Fact]
    public void Collect_IsDoneWhenEveryThingIsCarried_WhetherItLayAboutOrWasHandedOver()
    {
        GameSim sim = World("agent", Objective("get both", ObjectiveKind.Collect, "card", "ledger"));

        Assert.True(new WalkerBot(sim).WalkTo(8f, 8f));
        Assert.True(sim.Devices.ItemTaken[0]);
        Assert.Equal(ObjectiveState.Open, After(sim, "get both"));

        sim.Devices.Give(ItemKind.Quest, key: "ledger");
        Assert.Equal(ObjectiveState.Done, After(sim, "get both"));
    }

    [Fact]
    public void Use_IsDoneWhenTheGadgetIsPlanted_StaysDone_AndFailsIfTheSpotIsDestroyedFirst()
    {
        GameSim sim = World("agent", Objective("bug it", ObjectiveKind.Use, "spot"));
        Assert.Equal(ObjectiveState.Open, After(sim, "bug it"));
        sim.Devices.Status[Device(sim, "spot")].Planted = true;
        Assert.Equal(ObjectiveState.Done, After(sim, "bug it"));

        // Taken away again, or even destroyed afterwards: it was done.
        sim.Devices.Status[Device(sim, "spot")].Planted = false;
        sim.Devices.Status[Device(sim, "spot")].State = DeviceState.Broken;
        Assert.Equal(ObjectiveState.Done, After(sim, "bug it"));

        GameSim broken = World("agent", Objective("bug it", ObjectiveKind.Use, "spot"));
        broken.Devices.Status[Device(broken, "spot")].State = DeviceState.Broken;
        Assert.Equal(ObjectiveState.Failed, After(broken, "bug it"));
        Assert.Contains("FAILED: BUG IT", broken.Messages);
        Assert.False(broken.Mission.CanBeCompleted);
    }

    [Fact]
    public void Open_IsDoneByTheCardInTheReader_PlayedForReal()
    {
        GameSim sim = World("agent", Objective("open up", ObjectiveKind.Open, "reader"));
        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(8f, 8f));
        Assert.True(bot.WalkTo(10.7f, 4.1f));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("open up"));

        // Turn to face the reader and hold Use.
        Vector3 toReader = sim.Level.Def.Devices[Device(sim, "reader")].Position - sim.Player.Eye;
        float yaw = MathF.Atan2(-toReader.X, -toReader.Z);
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(yaw - sim.Player.Yaw, MathF.Tau) }, Step);
        Run(sim, Devices.CardSeconds + 0.2f, PlayerCommand.Idle with { Buttons = CommandButtons.Use });

        Assert.True(sim.Devices.Status[Device(sim, "reader")].Opened);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("open up"));
    }

    [Fact]
    public void Disable_NeedsEveryOneOutAtOnce_ByAnyMeans()
    {
        GameSim sim = World("agent", Objective("blind them", ObjectiveKind.Disable, "camera", "lamp.west", "alarm"));
        sim.Devices.Status[Device(sim, "camera")].State = DeviceState.Off;
        Assert.Equal(ObjectiveState.Open, After(sim, "blind them"));

        sim.BreakLamp(0);
        Assert.Equal(ObjectiveState.Open, After(sim, "blind them"));

        // The camera comes back on before the button is dealt with: not done.
        sim.Devices.Status[Device(sim, "camera")].State = DeviceState.Working;
        while (!sim.Guards.IsAlarmButtonBroken(0))
        {
            sim.Guards.HitAlarmButtonNear(new Vector3(24.2f, 1.3f, 5f), sim.Events, out _, out _);
        }

        Assert.Equal(ObjectiveState.Open, After(sim, "blind them"));

        // A jammed camera is only jammed; a broken one is out.
        sim.Devices.Status[Device(sim, "camera")].State = DeviceState.Jammed;
        Assert.Equal(ObjectiveState.Open, After(sim, "blind them"));
        sim.Devices.Status[Device(sim, "camera")].State = DeviceState.Broken;
        Assert.Equal(ObjectiveState.Done, After(sim, "blind them"));
    }

    [Fact]
    public void Destroy_IsDoneWhenTheDrumHasGoneUp_AndTheCameraIsBroken()
    {
        GameSim sim = World("agent", Objective("wreck it", ObjectiveKind.Destroy, "drum", "camera"));
        sim.Devices.Status[Device(sim, "camera")].State = DeviceState.Broken;
        Assert.Equal(ObjectiveState.Open, After(sim, "wreck it"));

        sim.State.PropGone[Enumerable.Range(0, sim.Level.Props.Count).Single(i => sim.Level.Props[i].Def.Id == "drum")] = true;
        Assert.Equal(ObjectiveState.Done, After(sim, "wreck it"));
    }

    [Fact]
    public void Eliminate_WantsHimDead_AndCapture_WantsHimAliveWithHisHandsUpOrOut()
    {
        GameSim sim = World(
            "agent", Objective("kill the officer", ObjectiveKind.Eliminate, "officer"), Objective("take the guard", ObjectiveKind.Capture, "guard"));

        // Knocked out is not dead; and it is a capture.
        sim.Figures.KnockOut(Figure(sim, "officer"), sim.Seconds, sim.Events);
        sim.Figures.KnockOut(Figure(sim, "guard"), sim.Seconds, sim.Events);
        Run(sim, Step);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("kill the officer"));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("take the guard"));

        sim.Figures.ApplyHit(Figure(sim, "officer"), new SilverSight.Sim.Bodies.BodyHit(SilverSight.Sim.Bodies.BodyPart.Head, 1f, default, Vector3.UnitZ), 200f, Vector3.UnitX, default, sim.Seconds, sim.Events);
        Assert.Equal(ObjectiveState.Done, After(sim, "kill the officer"));

        // A guard with his hands up is captured; one shot dead can never be.
        GameSim other = World("agent", Objective("take the guard", ObjectiveKind.Capture, "guard"));
        other.Guards.All[other.Guards.GuardOf(Figure(other, "guard"))].Mind = GuardMind.HandsUp;
        Assert.Equal(ObjectiveState.Done, After(other, "take the guard"));

        GameSim dead = World("agent", Objective("take the guard", ObjectiveKind.Capture, "guard"));
        dead.Figures.Hurt(Figure(dead, "guard"), 1000f, dead.Seconds, dead.Events);
        Assert.Equal(ObjectiveState.Failed, After(dead, "take the guard"));
    }

    [Fact]
    public void Protect_IsKeptWhileTheyLive_FailsWhenTheyDie_AndIsSettledAtTheEnd()
    {
        ObjectiveDef protect = Objective("keep the doctor alive", ObjectiveKind.Protect, "doctor");
        ObjectiveDef leave = Objective("leave", ObjectiveKind.Escape, "west");

        GameSim kept = World("agent", protect, leave);
        Run(kept, 0.5f);
        Assert.Equal(MissionOutcome.Complete, kept.Mission.Outcome);
        Assert.Equal(ObjectiveState.Done, kept.Mission.StateOf("keep the doctor alive"));
        Assert.Equal(0, kept.Mission.Remaining);

        GameSim lost = World("agent", protect, Objective("go east", ObjectiveKind.Reach, "east"), leave);
        lost.Figures.Hurt(Figure(lost, "doctor"), 1000f, lost.Seconds, lost.Events);
        Assert.Equal(ObjectiveState.Failed, After(lost, "keep the doctor alive"));
        Assert.Equal(MissionOutcome.Playing, lost.Mission.Outcome);
    }

    [Theory]
    [InlineData(AvoidRule.Alarm)]
    [InlineData(AvoidRule.Seen)]
    [InlineData(AvoidRule.Kill)]
    [InlineData(AvoidRule.HarmCivilian)]
    [InlineData(AvoidRule.Touch)]
    public void ARule_IsKeptUntilItIsBroken_AndEachIsBrokenByItsOwnThingOnly(AvoidRule rule)
    {
        // Each thing that might break a rule, and the rules it does break.
        (string What, Action<GameSim> Do, AvoidRule[] Breaks)[] deeds =
        [
            ("the alarm", sim => sim.Guards.RaiseAlarmAt(new Vector3(20f, 0f, 5f), sim.Level.RoomIndex("east"), sim.Events), [AvoidRule.Alarm]),
            ("being spotted", sim => sim.Guards.All[0].HasSpotted = true, [AvoidRule.Seen]),
            ("a knock-out", sim => sim.Figures.KnockOut(Figure(sim, "guard"), sim.Seconds, sim.Events), [AvoidRule.Touch]),
            ("a kill", sim => sim.Figures.Hurt(Figure(sim, "guard"), 1000f, sim.Seconds, sim.Events), [AvoidRule.Kill, AvoidRule.Touch]),
            ("hurting the doctor", sim => sim.Figures.Hurt(Figure(sim, "doctor"), 10f, sim.Seconds, sim.Events), [AvoidRule.HarmCivilian]),
            ("shooting a practice target", sim => sim.Figures.Hurt(Figure(sim, "target"), 1000f, sim.Seconds, sim.Events), []),
        ];

        foreach ((string what, Action<GameSim> deed, AvoidRule[] breaks) in deeds)
        {
            GameSim sim = World("agent", new ObjectiveDef("rule", ObjectiveKind.Avoid, "rule") { Rule = rule });
            Assert.Equal(ObjectiveState.Open, After(sim, "rule", 0.5f));

            deed(sim);

            ObjectiveState expected = breaks.Contains(rule) ? ObjectiveState.Failed : ObjectiveState.Open;
            Assert.True(expected == After(sim, "rule"), $"After {what}, the rule against {rule} should be {expected}.");
        }
    }

    [Fact]
    public void AGuardShotByAnotherGuard_IsNotThePlayersKill()
    {
        GameSim sim = World("agent", new ObjectiveDef("rule", ObjectiveKind.Avoid, "rule") { Rule = AvoidRule.Kill });
        int guard = Figure(sim, "guard");

        sim.Mission.NoteGuardHit(guard, sim.Tick + 1);
        sim.Figures.Hurt(guard, 1000f, sim.Seconds, sim.Events);

        Assert.Equal(ObjectiveState.Open, After(sim, "rule"));
        Assert.Equal(0, sim.Mission.Stats.Kills);
    }

    [Fact]
    public void ARule_LiftsWhenTheObjectiveItLastsUntilIsDone_WithAWordFromTheHandler_AndCanThenBeBrokenFreely()
    {
        GameSim sim = World(
            "agent",
            new ObjectiveDef("no killing", ObjectiveKind.Avoid, "Kill nobody") { Rule = AvoidRule.Kill, Until = "go east", Radio = "You are cleared to fire" },
            Objective("go east", ObjectiveKind.Reach, "east"), Objective("leave", ObjectiveKind.Escape, "west"));
        Assert.Equal(ObjectiveState.Open, After(sim, "no killing", 0.5f));

        Assert.True(new WalkerBot(sim).WalkTo(15f, 5f));
        Run(sim, 2 * Step);

        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("no killing"));
        Assert.Contains("RADIO: YOU ARE CLEARED TO FIRE", sim.Messages);

        sim.Figures.Hurt(Figure(sim, "guard"), 1000f, sim.Seconds, sim.Events);
        Assert.Equal(ObjectiveState.Done, After(sim, "no killing"));
        Assert.Equal(1, sim.Mission.Stats.Kills);
    }

    [Fact]
    public void AnObjectiveThatWaitsForAnother_IsNotGivenUntilThatOneIsDone()
    {
        GameSim sim = World(
            "agent",
            Objective("go east", ObjectiveKind.Reach, "east"),
            new ObjectiveDef("come back", ObjectiveKind.Reach, "come back") { Targets = ["west"], After = "go east" });

        // Standing in the west from the start does not do it: it hasn't been given.
        Assert.Equal(ObjectiveState.Waiting, After(sim, "come back", 1f));
        Assert.Equal(1, sim.Mission.Remaining);

        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(15f, 5f));
        Run(sim, 2 * Step);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("come back"));
        Assert.Contains("NEW OBJECTIVE: COME BACK", sim.Messages);

        Assert.True(bot.WalkTo(9f, 5f));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("come back"));
    }

    [Theory]
    [InlineData("agent", 2)]
    [InlineData("secret", 3)]
    [InlineData("covert", 4)]
    public void HarderDifficulties_AddObjectives_AndEasierOnesNeverSeeThem(string difficulty, int expected)
    {
        GameSim sim = World(
            difficulty,
            Objective("go east", ObjectiveKind.Reach, "east"),
            new ObjectiveDef("get the card", ObjectiveKind.Collect, "get the card") { Targets = ["card"], From = "secret" },
            new ObjectiveDef("quietly", ObjectiveKind.Avoid, "quietly") { Rule = AvoidRule.Alarm, From = "covert" },
            Objective("leave", ObjectiveKind.Escape, "west"));

        Assert.Equal(expected, sim.Mission.Objectives.Count);
        Assert.Empty(sim.Mission.Problems);

        // On Agent the alarm breaks nothing, because the rule isn't there to break.
        sim.Guards.RaiseAlarmAt(new Vector3(20f, 0f, 5f), sim.Level.RoomIndex("east"), sim.Events);
        Run(sim, Step);
        Assert.Equal(difficulty != "covert", sim.Mission.CanBeCompleted);
    }

    [Fact]
    public void TheWayOut_SaysWhatIsLeft_ThenEndsTheMissionWhenNothingIs()
    {
        GameSim sim = World("agent", Objective("go east", ObjectiveKind.Reach, "east"), Objective("leave", ObjectiveKind.Escape, "west"));

        // Standing at the exit from the start says nothing: a mission may begin at its own way out (a boat
        // you come back to), and you are only told on coming back with things still to do.
        Run(sim, 1f);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.DoesNotContain(sim.Messages, message => message.StartsWith("NOT YET", StringComparison.Ordinal));

        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(15f, 5f));
        Assert.True(bot.WalkTo(9f, 5f));
        Run(sim, 2 * Step);

        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
        Assert.Contains("MISSION COMPLETE", sim.Messages);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.MissionComplete);
        Assert.Equal(0, sim.Mission.Remaining);

        // The clock has stopped.
        float seconds = sim.Mission.Stats.Seconds;
        Run(sim, 1f);
        Assert.Equal(seconds, sim.Mission.Stats.Seconds);
    }

    [Fact]
    public void AFailedObjective_DoesNotEndTheMission_ButTheWayOutWillNotCompleteIt()
    {
        GameSim sim = World(
            "agent", new ObjectiveDef("quietly", ObjectiveKind.Avoid, "quietly") { Rule = AvoidRule.Alarm },
            Objective("go east", ObjectiveKind.Reach, "east"), Objective("leave", ObjectiveKind.Escape, "west"));
        sim.Guards.RaiseAlarmAt(new Vector3(20f, 0f, 5f), sim.Level.RoomIndex("east"), sim.Events);
        WalkerBot bot = new(sim);
        Assert.True(bot.WalkTo(15f, 5f));
        Clear(sim);
        Assert.True(bot.WalkTo(9f, 5f));
        Run(sim, 2 * Step);

        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.Contains("THE MISSION HAS FAILED", sim.Messages);
        Assert.Equal(1, sim.Mission.Stats.Alarms);
    }

    [Fact]
    public void DataThatPointsAtNothing_IsReported_AndNeverThrown()
    {
        GameSim sim = World(
            "agent", Objective("go nowhere", ObjectiveKind.Reach, "attic"), Objective("break nothing", ObjectiveKind.Destroy, "boiler"),
            new ObjectiveDef("later", ObjectiveKind.Reach, "later") { Targets = ["east"], After = "never" });

        Run(sim, 1f);

        Assert.Equal(3, sim.Mission.Problems.Count);
        Assert.Contains(sim.Mission.Problems, problem => problem.Contains("'attic'", StringComparison.Ordinal));
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("go nowhere"));
    }

    [Fact]
    public void Shots_AreCountedOncePerPull_WithWhereTheyLanded_AndDeathStopsTheMission()
    {
        Level level = Hall(b =>
        {
            b.Guard("guard", "hall", new Vector3(10f, 0f, 5f), 90f, new GuardDef());
            b.Mission = new MissionDef("Test") { Objectives = [Objective("leave", ObjectiveKind.Escape, "nowhere")] };
        });
        GameSim sim = Start(level, new Vector3(5f, 0f, 5f), yawDegrees: -90f, gunAway: false);
        sim.Guards.Frozen = true;
        Run(sim, 1.5f);

        // One shot at the guard's chest, then one at the far wall beside him.
        Run(sim, 2 * Step, PlayerCommand.Idle with { Buttons = CommandButtons.Fire });
        Run(sim, 1f);
        sim.Step(PlayerCommand.Idle with { LookYaw = 0.6f }, Step);
        Run(sim, 2 * Step, PlayerCommand.Idle with { Buttons = CommandButtons.Fire });
        Run(sim, 0.5f);

        MissionStats stats = sim.Mission.Stats;
        Assert.Equal(2, stats.Shots);
        Assert.Equal(1, stats.Hits);
        Assert.Equal(1, stats.HeadHits + stats.BodyHits + stats.LimbHits);
        Assert.Equal(0.5f, stats.Accuracy);

        sim.Vitals.Hurt(1000f, Vector3.UnitX, sim.Player.Position, null);
        Run(sim, Step);
        Assert.Equal(MissionOutcome.Dead, sim.Mission.Outcome);
    }

    [Fact]
    public void SomeoneKnockedOutAndThenKilled_IsOneKill_AndNoKnockOut()
    {
        GameSim sim = World("agent", Objective("leave", ObjectiveKind.Escape, "east"));
        int guard = Figure(sim, "guard"), officer = Figure(sim, "officer");

        sim.Figures.KnockOut(guard, sim.Seconds, sim.Events);
        sim.Figures.KnockOut(officer, sim.Seconds, sim.Events);
        Run(sim, Step);
        Assert.Equal((0, 2), (sim.Mission.Stats.Kills, sim.Mission.Stats.KnockOuts));

        sim.Figures.ApplyHit(guard, new SilverSight.Sim.Bodies.BodyHit(SilverSight.Sim.Bodies.BodyPart.Torso, 1f, default, Vector3.UnitZ), 500f, Vector3.UnitX, default, sim.Seconds, sim.Events);
        Run(sim, Step);
        Assert.Equal((1, 1), (sim.Mission.Stats.Kills, sim.Mission.Stats.KnockOuts));
        Assert.False(sim.Mission.Stats.NoKills);
    }

    [Fact]
    public void WatchingTheMission_CostsTheHeapNothing_InSteadyPlay()
    {
        GameSim sim = World(
            "covert", Objective("go east", ObjectiveKind.Reach, "east"), Objective("get", ObjectiveKind.Collect, "card", "ledger"),
            Objective("blind", ObjectiveKind.Disable, "camera", "lamp.west"), Objective("take", ObjectiveKind.Capture, "guard"),
            new ObjectiveDef("rule", ObjectiveKind.Avoid, "rule") { Rule = AvoidRule.Touch }, Objective("leave", ObjectiveKind.Escape, "east"));
        Run(sim, 2f);
        Clear(sim);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 600; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
