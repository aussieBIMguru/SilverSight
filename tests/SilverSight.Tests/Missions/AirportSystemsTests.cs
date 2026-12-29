using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>What AIRPORT brought (R51), each in a small level of its own: customs, the scanner, a gun in public, arrests, one who runs, a plane that leaves.</summary>
public sealed class AirportSystemsTests
{
    private static readonly PlayerCommand Use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
    private static readonly PlayerCommand Special = PlayerCommand.Idle with { Buttons = CommandButtons.Special };
    private static readonly DoorDef Arch = new(DoorKind.Slide, "door_metal") { Locked = true, HoldSeconds = 0f };

    private static void Turn(GameSim sim, float yawDegrees) => sim.Player.TurnTowards(yawDegrees * MathF.PI / 180f, 0f, 10f);

    private static void Put(GameSim sim, Vector3 at, float yaw) => sim.Player.Place(sim.Level, at, yaw);

    // ---- Customs -------------------------------------------------------------------------------------------------

    private static GameSim Customs(Difficulty? difficulty = null)
    {
        Level level = TwoHalls(Arch, b =>
        {
            b.Staged("tray.bed", "west", new Vector3(10.7f, 0.9f, 7.7f), new Vector3(11.3f, 1f, 8.3f), "metal_panel");
            b.Person("officer", "east", new Vector3(16f, 0f, 9f), 90f, "guest", FigureRole.Civilian, follows: false);
            b.Mission = new MissionDef("Customs")
            {
                Objectives = [new ObjectiveDef("case", ObjectiveKind.Screened, "Get the case through")],
                Screening = new ScreeningDef(["west"], new Vector3(11f, 0.9f, 8f), new Vector3(13.5f, 0.9f, 8f))
                {
                    Arch = new Vector2(12.15f, 5f), FirstSeconds = 4f, BlindSeconds = [6f, 5f, 4f], SeesSeconds = 6f, BeltSeconds = 3f, StoppedSeconds = 1f,
                    Officer = "officer", ThroughLine = "Through you go.", StopLines = ["Not that one."], Greeter = "officer", GreetLine = "Have a pleasant flight.",
                },
            };
        });
        return new GameSim(level, new Vector3(10f, 0f, 8f), -90f * MathF.PI / 180f, loadout: [Arsenal.Suitcase, Arsenal.Scanner], guardTuning: Quiet, difficulty: difficulty);
    }

    [Fact]
    public void ACasePutInWhileTheScannerSees_IsHandedBack_AndTheArchStaysShut()
    {
        GameSim sim = Customs();
        Run(sim, 0.5f);
        Assert.Equal(GameSim.SeesLabel, sim.Waiting?.Label);
        Assert.NotEqual(string.Empty, sim.TrayPrompt.Text);

        sim.Step(Use, Step);
        Assert.Equal(ScreeningStage.Stopped, sim.Screening);
        Assert.Empty(sim.Weapons.Slots);
        Run(sim, 2.5f);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "Not that one.");
        Assert.Equal((ScreeningStage.Carried, 2), (sim.Screening, sim.Weapons.Slots.Count));
        Assert.True(sim.State.DoorLocked[0]);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
    }

    [Fact]
    public void ACasePutInWhileItIsBlind_GoesThrough_AndIsPickedUpBeyondTheArch()
    {
        GameSim sim = Customs();
        Assert.True(RunUntil(sim, () => sim.ScannerCount is (true, _), 6f) > 0f);
        Assert.Equal(GameSim.BlindLabel, sim.Waiting?.Label);
        sim.Step(Use, Step);
        Assert.Equal(ScreeningStage.OnBelt, sim.Screening);
        Assert.False(sim.State.DoorLocked[0]);
        Run(sim, 3.2f);
        Assert.Equal(ScreeningStage.Out, sim.Screening);
        Assert.Null(sim.Waiting);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("case"));

        Put(sim, new Vector3(14.6f, 0f, 8f), 90f * MathF.PI / 180f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("TAKE YOUR CASE", sim.TrayPrompt.Text);
        sim.Step(Use, Step);
        Assert.Equal((ScreeningStage.Through, "suitcase"), (sim.Screening, sim.Weapons.Current?.Definition.Id));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("case"));
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "Have a pleasant flight.");
    }

    [Fact]
    public void MissTheWindow_AndAnotherComesRound_ShorterAtAHigherClearance()
    {
        foreach ((Difficulty difficulty, float blind) in new[] { (Difficulty.All[0], 6f), (Difficulty.All[2], 4f) })
        {
            GameSim sim = Customs(difficulty);
            Run(sim, 4f + blind + 1f);
            Assert.False(sim.ScannerCount!.Value.Blind);
            float wait = RunUntil(sim, () => sim.ScannerCount is (true, _), 8f);
            Assert.InRange(wait, 4f, 6f);
            Assert.Equal(blind, RunUntil(sim, () => sim.ScannerCount is (false, _), 8f), 0.1f);
        }
    }

    // ---- The radar, the scanner and the public -------------------------------------------------------------------

    private static Level Terminal(bool runs = false, bool bag = false, DoorDef? door = null)
    {
        LevelBuilder b = new("terminal");
        b.Box("hall", 0f, 0f, 40f, 12f, 0f, 4f, Look, r => r with { Ambient = Lit });
        b.Box("back", 40.3f, 0f, 60f, 12f, 0f, 4f, Look, r => r with { Ambient = Lit });
        b.Doorway("hall", "back", new Vector2(40.15f, 6f), 1.6f, 2.2f, Look, door ?? new DoorDef(DoorKind.Swing, "door_panel") { Locked = true, HoldSeconds = 0f });
        b.Pad("out", "hall", new Vector3(2f, 0f, 10f), 0f);
        b.Pad("away", "hall", new Vector3(38f, 0f, 2f), 0f);
        b.Pad("near", "back", new Vector3(43f, 0f, 6f), 0f);
        b.Pad("far", "back", new Vector3(57f, 0f, 6f), 0f);
        b.Person("one", "hall", new Vector3(14f, 0f, 2f), 180f, "guest", FigureRole.Civilian, follows: false);
        b.Person("two", "hall", new Vector3(30f, 0f, 4f), 90f, "guest", FigureRole.Civilian, follows: false);
        b.Person("nobody", "hall", new Vector3(20f, 0f, 2f), 180f, "guest", FigureRole.Civilian, follows: false);
        b.Person("nobody2", "hall", new Vector3(22f, 0f, 2f), 180f, "guest", FigureRole.Civilian, follows: false);
        b.Person("nobody3", "hall", new Vector3(24f, 0f, 2f), 180f, "guest", FigureRole.Civilian, follows: false);
        b.Person("guard1", "hall", new Vector3(6f, 0f, 6f), -90f, "guard_cap", FigureRole.Civilian, follows: false);
        b.Person("guard2", "hall", new Vector3(6f, 0f, 8f), -90f, "guard_cap", FigureRole.Civilian, follows: false);
        b.Person("guard3", "hall", new Vector3(34f, 0f, 9f), 90f, "guard_cap", FigureRole.Civilian, follows: false);
        b.Person("guard4", "hall", new Vector3(34f, 0f, 10.5f), 90f, "guard_cap", FigureRole.Civilian, follows: false);
        if (bag)
        {
            b.Staged("bag.1", "back", new Vector3(50f, 0f, 2f), new Vector3(50.6f, 0.6f, 2.4f), "luggage");
        }

        List<ObjectiveDef> objectives =
        [
            new ObjectiveDef("couriers", ObjectiveKind.Tag, "Find them") { Targets = ["one", "two"] },
            new ObjectiveDef("public", ObjectiveKind.Avoid, "Stay unseen") { Rule = AvoidRule.Public },
            new ObjectiveDef("clean", ObjectiveKind.Avoid, "Nobody by mistake") { Rule = AvoidRule.WrongFace, From = "covert" },
            new ObjectiveDef("harm", ObjectiveKind.Avoid, "Harm nobody") { Rule = AvoidRule.HarmCivilian },
            new ObjectiveDef("leave", ObjectiveKind.Reach, "Get away") { Targets = ["back"], After = "couriers" },
        ];
        if (bag)
        {
            objectives.Add(new ObjectiveDef("bag", ObjectiveKind.Tag, "The bag") { Targets = ["bag.1"] });
        }

        b.Mission = new MissionDef("Terminal")
        {
            PassengerCover = true,
            FleeTo = ["out"],
            Crowd = new CrowdDef { FrightMetres = 80f, CrouchOneIn = 0 },
            Objectives = [.. objectives],
            Hunt = new HuntDef("scanner",
                [
                    new WantedDef("one", ["guard1", "guard2"], "Come with us please.", "I guess...") { LeaveBy = "away" },
                    new WantedDef("two", ["guard3", "guard4"], "A word, please.", string.Empty),
                ])
            {
                Metal = ["guard1", "guard2", "guard3", "guard4"],
                Bags = bag ? [new WantedBagDef("bag.1")] : [],
                Security = ["guard1", "guard2", "guard3", "guard4"],
                CaughtLine = "You. Over here.",
                Runner = runs ? new RunnerDef("wren9", [new RunnerStopDef("near", "back") { Opens = new Vector2(40.15f, 6f), Shuts = bag, ShutSeconds = 6f, ShutUntil = "bag" }, new RunnerStopDef("far")])
                    { Shout = "Out of my way!", HitRadio = "It is no good." } : null,
            },
        };
        return TestLevels.Built(b);
    }

    private static GameSim Passenger(Level level, float x = 14f, Difficulty? difficulty = null, WeaponDefinition? first = null)
    {
        GameSim sim = new(level, new Vector3(x, 0f, 5.5f), 0f, loadout: [first ?? Arsenal.Scanner, Arsenal.Suitcase], guardTuning: Quiet, difficulty: difficulty);
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 1 }, Step);
        Run(sim, 1.5f);
        return sim;
    }

    private static void ScanAt(GameSim sim, float x, float z, float standZ)
    {
        Put(sim, new Vector3(x, 0f, standZ), z < standZ ? 0f : MathF.PI);
        Run(sim, 0.1f);
        Run(sim, 1.5f, Fire);
        Run(sim, 0.1f);
    }

    [Fact]
    public void TheRadarBeepsFasterNearMetal_AndOnlyWithTheScannerInHand()
    {
        GameSim sim = Passenger(Terminal());
        int Beeps(float x, float z)
        {
            Put(sim, new Vector3(x, 0f, z), 0f);
            sim.Events.Clear();
            Run(sim, 4f);
            return sim.Events.Count(each => each.Kind == SimEventKind.RadarBeep);
        }

        int beside = Beeps(14f, 4f), off = Beeps(21f, 11f);
        Assert.True(beside > off * 1.5f, $"{beside} beside a courier against {off} well away");
        Assert.True(off >= 2);
        Put(sim, new Vector3(14f, 0f, 5f), 0f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.True(sim.RadarFaced);
        Turn(sim, 180f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.False(sim.RadarFaced);

        sim.Step(PlayerCommand.Idle with { SelectWeapon = 2 }, Step);
        Run(sim, 1.2f);
        sim.Events.Clear();
        Run(sim, 3f);
        Assert.DoesNotContain(sim.Events, each => each.Kind == SimEventKind.RadarBeep);
    }

    [Fact]
    public void TheRightFaceIsTagged_AndTheTwoWhoComeSayTheirLine_HearTheAnswer_AndTakeThemAway()
    {
        GameSim sim = Passenger(Terminal());
        Run(sim, 0.2f);
        Assert.Equal("HOLD FIRE: SCAN THEIR FACE", sim.ScanPrompt.Text);
        Run(sim, 1.6f, Fire);
        Assert.Equal(1, sim.WantedKnown);
        Assert.True(sim.IsTagged("one"));
        Assert.Equal(0f, sim.Suspicion);

        Assert.True(RunUntil(sim, () => sim.WantedNow(0) == WantedStage.Spoken, 12f) > 0f);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "Come with us please.");
        Assert.True(RunUntil(sim, () => sim.Guards.Spoken.Any(line => line.Text == "I guess..."), 6f) > 0f);
        Assert.True(RunUntil(sim, () => sim.WantedNow(0) == WantedStage.Gone, 30f) > 0f);
        Assert.True(sim.Figures.States[0].Absent);
        Assert.True(sim.InPublic);
        Assert.Equal(0, sim.Mission.Stats.CiviliansHarmed);
    }

    [Fact]
    public void WrongFacesMakeSecurityWarier_ItFades_AndTooManyIsTheEnd()
    {
        GameSim sim = Passenger(Terminal(), x: 20f, difficulty: Difficulty.All[2]);
        Run(sim, 1.6f, Fire);
        Assert.Equal(1, sim.WrongFaces);
        Assert.InRange(sim.Suspicion, 0.5f, 0.56f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("clean"));

        // The same face again costs nothing more.
        Run(sim, 0.2f);
        Run(sim, 2f, Fire);
        Assert.Equal(1, sim.WrongFaces);
        float before = sim.Suspicion;
        Run(sim, 5f);
        Assert.True(sim.Suspicion < before);

        ScanAt(sim, 22f, 2f, 5.5f);
        Assert.Equal(2, sim.WrongFaces);
        Assert.True(sim.PublicBroken);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "You. Over here.");
        Assert.True(RunUntil(sim, () => sim.Mission.Outcome == MissionOutcome.Failed, 6f) > 0f);
        Assert.Contains("SECURITY", sim.Mission.EndedBy);
    }

    [Fact]
    public void AtTheEasiestClearance_ThreeWrongFacesAreForgiven()
    {
        GameSim sim = Passenger(Terminal(), x: 20f, difficulty: Difficulty.All[0]);
        Run(sim, 1.6f, Fire);
        ScanAt(sim, 22f, 2f, 5.5f);
        ScanAt(sim, 24f, 2f, 5.5f);
        Assert.Equal((3, false), (sim.WrongFaces, sim.PublicBroken));
    }

    [Fact]
    public void ACaseIsNothing_AndAGunIsPanicAndTheEndOfIt()
    {
        GameSim sim = Passenger(Terminal(), first: Arsenal.Suitcase);
        Run(sim, 4f);
        Assert.False(sim.PublicBroken);
        sim.Step(Special, Step);
        Assert.True(RunUntil(sim, () => sim.PublicBroken, 4f) > 0f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("public"));
        Assert.Contains(sim.Events, each => each.Kind == SimEventKind.CrowdPanicked);
        Assert.Contains(sim.People.All, person => person.Fleeing);
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);
        Assert.True(RunUntil(sim, () => sim.Mission.Outcome == MissionOutcome.Failed, 6f) > 0f);
        Assert.Equal("SOMEBODY SAW THE GUN", sim.Mission.EndedBy);
    }

    [Fact]
    public void HurtingSomebodyIsTheEndOfItToo()
    {
        GameSim sim = Passenger(Terminal(), x: 14f);
        sim.Figures.KnockOut(0, sim.Seconds, null);
        Run(sim, 0.1f);
        Assert.True(sim.PublicBroken);
    }

    // ---- The one who runs ----------------------------------------------------------------------------------------

    private static GameSim Broken(Level level)
    {
        GameSim sim = Passenger(level, x: 14f);
        Run(sim, 1.6f, Fire);
        ScanAt(sim, 26.5f, 4f, 4.01f);
        Put(sim, new Vector3(26f, 0f, 4f), -90f * MathF.PI / 180f);
        Run(sim, 0.1f);
        Run(sim, 1.6f, Fire);
        Assert.Equal(2, sim.WantedKnown);
        return sim;
    }

    [Fact]
    public void TheLastOneWaitsForTheOthersToBeTaken_ThenShootsHisWayOut_AndTheRulesGoWithHim()
    {
        GameSim sim = Broken(Terminal(runs: true));
        Assert.Equal(WantedStage.Known, sim.WantedNow(1));
        Assert.True(RunUntil(sim, () => sim.WantedNow(1) == WantedStage.Approached, 60f) > 0f);
        Assert.True(sim.WantedNow(0) is WantedStage.Led or WantedStage.Gone);
        Assert.True(RunUntil(sim, () => sim.RunnerLoose, 40f) > 0f);
        Assert.False(sim.InPublic);
        Assert.Contains(sim.Events, each => each.Kind == SimEventKind.CrowdPanicked);
        Assert.Contains(sim.Guards.Spoken, line => line.Text == "Out of my way!" && line.Shout);
        Assert.True(RunUntil(sim, () => sim.RunnerStop == 0, 5f) > 0f);
        Assert.Equal(2, sim.Figures.States.Count(body => !body.IsAlive));
        Assert.Equal((0, 0), (sim.Mission.Stats.CiviliansHarmed, sim.Mission.Stats.Kills));
        Assert.Equal(MissionOutcome.Playing, sim.Mission.Outcome);

        // Kept to all the way, and over with: what comes next waits for this and not for the last face.
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("public"));

        // A gun in the hand is nothing now.
        sim.Step(PlayerCommand.Idle with { SelectWeapon = 2 }, Step);
        Run(sim, 1f);
        sim.Step(Special, Step);
        Run(sim, 3f);
        Assert.False(sim.PublicBroken);
    }

    [Fact]
    public void HeRunsAheadAPlaceAtATime_ThroughTheDoorThatWasLocked_AndNothingStopsHim()
    {
        GameSim sim = Broken(Terminal(runs: true));
        Assert.True(RunUntil(sim, () => sim.RunnerStop == 0, 90f) > 0f);
        int him = sim.Runner;
        Assert.False(sim.State.DoorLocked[0]);
        Assert.False(sim.Figures.Hurt(him, 500f, sim.Seconds, null));
        Assert.False(sim.Figures.KnockOut(him, sim.Seconds, null));
        Assert.True(sim.Figures.States[him].IsAlive);
        Run(sim, 0.1f);
        Assert.Contains(sim.Messages, message => message.Contains("IT IS NO GOOD."));

        Vector3 near = sim.Level.FindPad("near")!.Position, far = sim.Level.FindPad("far")!.Position;
        Assert.True(RunUntil(sim, () => Vector3.Distance(sim.Figures.States[him].Position, near) < 0.8f, 12f) > 0f);
        Run(sim, 5f);
        Assert.Equal(0, sim.RunnerStop);
        Put(sim, new Vector3(41.5f, 0f, 2f), 0f);
        Assert.True(RunUntil(sim, () => Vector3.Distance(sim.Figures.States[him].Position, far) < 0.8f, 12f) > 0f);
    }

    [Fact]
    public void TheDoorHeShuts_IsHeldUntilWhatItWaitsForIsDone()
    {
        GameSim sim = Broken(Terminal(runs: true, bag: true));
        Assert.True(RunUntil(sim, () => sim.RunnerHoldsADoor, 100f) > 0f);
        Assert.True(sim.State.DoorBarred[0]);
        Run(sim, 12f);
        Assert.True(sim.RunnerHoldsADoor);
        Put(sim, new Vector3(50.3f, 0f, 4.5f), 0f);
        sim.Player.TurnTowards(0f, -0.52f, 10f);
        Run(sim, 0.1f);
        Assert.Equal("HOLD FIRE: SCAN THE BAG", sim.ScanPrompt.Text);
        Run(sim, 1.6f, Fire);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("bag"));
        Assert.False(sim.RunnerHoldsADoor);
        Assert.False(sim.State.DoorBarred[0]);
    }

    // ---- The plane -----------------------------------------------------------------------------------------------

    private static GameSim Field(bool undone = false)
    {
        LevelBuilder b = new("field");
        b.Box("shed", 0f, 0f, 10f, 10f, 0f, 4f, Look);
        b.Box("field", 0f, 10f, 40f, 700f, 0f, 60f, Look, r => r with { OpenSky = true });
        b.Link("shed", "field");
        b.Staged("plane.floor", "field", new Vector3(18f, 31.5f, 40f), new Vector3(22f, 31.6f, 60f), "hold_floor");
        b.Staged("ramp.main", "field", new Vector3(18.2f, 31.5f, 34.8f), new Vector3(21.8f, 31.6f, 40f), "hold_floor");
        b.Mission = new MissionDef("Field")
        {
            Objectives = undone
                ? [new ObjectiveDef("item", ObjectiveKind.Reach, "Back to the shed") { Targets = ["shed"], After = "board" }, new ObjectiveDef("board", ObjectiveKind.Board, "Board it")]
                : [new ObjectiveDef("board", ObjectiveKind.Board, "Board it")],
            Boarding = new BoardingDef(["field"], "plane.", "ramp.", new Vector3(20f, 0f, 35f), new Vector3(20f, 1.6f, 40f)) { GoneSeconds = [24f] },
        };
        return new GameSim(TestLevels.Built(b), new Vector3(5f, 0f, 5f), MathF.PI, loadout: [Arsenal.Scanner], guardTuning: Quiet);
    }

    [Fact]
    public void ThePlaneWaitsForThePlayerToComeOut_AndGoesWithoutThemIfTheyDawdle()
    {
        GameSim sim = Field();
        Run(sim, 5f);
        Assert.False(sim.PlaneRolling);
        Assert.Null(sim.Waiting);
        Put(sim, new Vector3(5f, 0f, 14f), MathF.PI);
        Run(sim, 2f);
        Assert.True(sim.PlaneRolling);
        float left = sim.Waiting!.Value.Seconds;
        float gone = RunUntil(sim, () => sim.PlaneMissed, 60f);
        Assert.Equal(left, gone, 0.5f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("board"));
        Assert.True(RunUntil(sim, () => sim.Mission.Outcome == MissionOutcome.Failed, 6f) > 0f);
        Assert.Contains("WITHOUT YOU", sim.Mission.EndedBy);
    }

    [Fact]
    public void ReachingTheRamp_CarriesThePlayerUp_TurnsThemToLookBack_AndShutsItOnTheGroundFallingAway()
    {
        GameSim sim = Field();
        Put(sim, new Vector3(20f, 0f, 14f), MathF.PI);
        PlayerCommand run = PlayerCommand.Idle with { Move = Vector2.UnitY };
        float caught = RunUntil(sim, () => sim.Boarded, 20f, run);
        Assert.True(caught is > 2f and < 12f, $"{caught} s; player {sim.Player.Position}, foot {sim.RampFootNow}, rolling {sim.PlaneRolling}");
        Assert.Null(sim.Waiting);

        // Nothing pressed does anything from here on.
        Run(sim, 5f, run);
        int floor = sim.Level.Props.ToList().FindIndex(prop => prop.Def.Id == "plane.floor");
        Assert.Equal(1.6f + sim.PlaneOffset.Y, sim.Player.Position.Y, 0.05f);
        Assert.Equal(45f + sim.PlaneOffset.Z, sim.Player.Position.Z, 0.05f);
        Assert.Equal(sim.PlaneOffset - Vector3.UnitY * 30f, sim.State.PropShift[floor]);
        Assert.Equal(0f, MathF.IEEERemainder(sim.Player.Yaw, MathF.Tau), 0.01f);

        Assert.True(RunUntil(sim, () => sim.BoardingOver, 16f, run) > 0f);
        Assert.True(sim.Player.Position.Y > 25f, $"only {sim.Player.Position.Y:0.0} m up at the end");
        int ramp = sim.Level.Props.ToList().FindIndex(prop => prop.Def.Id == "ramp.main");
        Assert.InRange(sim.State.PropTilt[ramp] * 180f / MathF.PI, 60f, 64f);
        Run(sim, 0.1f);
        Assert.Equal(MissionOutcome.Complete, sim.Mission.Outcome);
    }

    [Fact]
    public void TheRampsFootIsOnTheGround_WhileItIsDown()
    {
        GameSim sim = Field();
        Run(sim, 0.1f);
        int ramp = sim.Level.Props.ToList().FindIndex(prop => prop.Def.Id == "ramp.main");
        PropDef box = sim.Level.Props[ramp].Def;
        float angle = sim.State.PropTilt[ramp], half = (box.Max.Z - box.Min.Z) / 2f;
        Vector3 middle = (box.Min + box.Max) / 2f + sim.State.PropShift[ramp];
        Assert.Equal(0f, middle.Y + half * MathF.Sin(angle), 0.15f);
        Assert.Equal(1.55f, middle.Y - half * MathF.Sin(angle), 0.1f);
    }

    [Fact]
    public void AboardWithSomethingUndone_TheMissionEnds_AndDoesNotHangInTheAir()
    {
        GameSim sim = Field(undone: true);
        Put(sim, new Vector3(20f, 0f, 34f), MathF.PI);
        Assert.True(RunUntil(sim, () => sim.Mission.Outcome != MissionOutcome.Playing, 30f) > 0f);
        Assert.Equal(MissionOutcome.Failed, sim.Mission.Outcome);
    }
}
