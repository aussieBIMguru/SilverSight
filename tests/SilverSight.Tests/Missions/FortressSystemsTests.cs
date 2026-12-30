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

/// <summary>What else FORTRESS brought (R55), each in a small level of its own: tanks and their gas, men who keep coming, doors blown in, a lift that comes back.</summary>
public sealed class FortressSystemsTests
{
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };

    private static readonly ObjectiveDef Never = new("never", ObjectiveKind.Collect, "Never done") { Targets = ["nothing"] };

    /// <summary>Pulls the trigger again and again, from a moment after the gun is up.</summary>
    private static void Shoot(GameSim sim, float seconds, Func<bool>? until = null)
    {
        Run(sim, 1f);
        for (int i = 0; i < (int)(seconds / Step) && until?.Invoke() != true; i++)
        {
            sim.Step(i % 30 < 3 ? Fire : PlayerCommand.Idle, Step);
        }
    }

    // ---- Tanks -----------------------------------------------------------------------------------------------------

    private static Level Lab(Action<LevelBuilder>? extras = null, string? shielded = null) => Hall(b =>
    {
        b.Barrier("tank", "hall", new Vector3(19.5f, 0f, 4.5f), new Vector3(20.5f, 2.4f, 5.5f), "glass");
        b.Mission = new MissionDef("Lab")
        {
            Tanks = new TanksDef(["tank"]) { Message = "A TANK HAS BROKEN", ShieldedAfter = shielded, ShieldedAfterSeconds = 1f },
            Objectives = [new ObjectiveDef("tanks", ObjectiveKind.Avoid, "Keep the tanks whole") { Rule = AvoidRule.Tanks }, new ObjectiveDef("in", ObjectiveKind.Reach, "Get in") { Targets = ["hall"] }, Never],
        };
        extras?.Invoke(b);
    });

    /// <summary>Gavin: "if we hit the tubes the room fills with green gas and we lose, reason: TANKS COMPROMISED."</summary>
    [Fact]
    public void ARoundOfYours_BreaksATank_FillsTheRoom_AndLosesIt()
    {
        GameSim sim = new(Lab(), new Vector3(10f, 0f, 5f), -MathF.PI / 2f, loadout: [Arsenal.Crimson8], guardTuning: Quiet);
        Shoot(sim, 3f, () => sim.TankBroken);
        Assert.True(sim.TankBroken);
        Assert.Contains("A TANK HAS BROKEN", sim.Messages);
        Run(sim, 1f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("tanks"));
        Assert.InRange(sim.State.Gas[0], 0.3f, 0.7f);
        Assert.False(sim.PlayerDead);
        Run(sim, 2.5f);
        Assert.True(sim.PlayerDead);
        Assert.Equal("TANKS COMPROMISED", sim.CauseOfDeath);
        Assert.Contains("TANKS COMPROMISED", sim.Messages);
    }

    [Fact]
    public void ABlastOfYours_BreaksOne_AndAWallSavesIt()
    {
        GameSim sim = new(Lab(), new Vector3(5f, 0f, 5f), 0f, guardTuning: Quiet);
        sim.Explode(new Vector3(18f, 1f, 5f), 4f, 100f);
        Assert.True(sim.TankBroken);

        // The same blast, in the room next door.
        LevelBuilder b = new("two");
        b.Box("one", 0f, 0f, 10f, 10f, 0f, 3f, Look, r => r with { Ambient = Lit });
        b.Box("other", 10.3f, 0f, 20f, 10f, 0f, 3f, Look, r => r with { Ambient = Lit });
        b.Doorway("one", "other", new Vector2(10.15f, 1f), 1.2f, 2.1f, Look);
        b.Barrier("tank", "other", new Vector3(11f, 0f, 7f), new Vector3(12f, 2.4f, 8f), "glass");
        b.Mission = new MissionDef("Two") { Tanks = new TanksDef(["tank"]), Objectives = [Never] };
        sim = new GameSim(TestLevels.Built(b), new Vector3(3f, 0f, 2f), 0f, guardTuning: Quiet);
        sim.Explode(new Vector3(9f, 1f, 7.5f), 4f, 100f);
        Assert.Equal((1, false), (sim.Explosions, sim.TankBroken));
        sim.Explode(new Vector3(13.5f, 1f, 7.5f), 4f, 100f);
        Assert.True(sim.TankBroken);
    }

    /// <summary>Nor what their rounds set off: a drum beside a tank goes up on their account, and on the player's when the player does it.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ADrumBesideATank_IsOnWhoeverSetItOff(bool guards)
    {
        Level level = Lab(b =>
        {
            b.Drum("drum", "hall", new Vector3(18.6f, 0f, 5f));
            for (int i = 0; i < 4 && guards; i++)
            {
                b.Guard($"man.{i}", "hall", new Vector3(5f, 0f, 2f + i * 2f), -90f, new GuardDef());
            }
        });
        GameSim sim = new(level, new Vector3(13f, 0f, 5f), guards ? MathF.PI / 2f : -MathF.PI / 2f, loadout: [Arsenal.Crimson8], guardTuning: GuardTuning.Default with { Shoots = guards });
        for (int i = 0; i < 60 * 20 && sim.Explosions == 0 && !sim.PlayerDead; i++)
        {
            // Aimed at the drum, which stands no higher than the waist.
            sim.Player.TurnTowards(guards ? MathF.PI / 2f : -MathF.PI / 2f, guards ? 0f : -0.2f, 10f);
            sim.Step(!guards && i > 60 && i % 30 < 3 ? Fire : PlayerCommand.Idle, Step);
        }

        Assert.Equal((1, false), (sim.Explosions, sim.PlayerDead));
        Run(sim, 0.2f);
        Assert.Equal(!guards, sim.TankBroken);
    }

    /// <summary>To lose for a shot somebody else fired would not be fair: a guard empties his gun at a player stood in front of one.</summary>
    [Fact]
    public void AGuardsRounds_NeverBreakOne()
    {
        Level level = Lab(b =>
        {
            for (int i = 0; i < 4; i++)
            {
                b.Guard($"man.{i}", "hall", new Vector3(8f, 0f, 2f + i * 2f), -90f, new GuardDef());
            }
        });
        GameSim sim = new(level, new Vector3(18.6f, 0f, 5f), MathF.PI / 2f, guardTuning: GuardTuning.Default);
        int struck = 0;
        for (int i = 0; i < 60 * 25; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            struck += sim.Events.Count(one => one.Kind == SimEventKind.BulletHit && one.Subject < 0 && one.Position.X > 19.4f && one.Position.X < 20.6f);
            sim.Events.Clear();
        }

        Assert.True(struck > 0, "nobody hit the tank, so this proved nothing");
        Assert.False(sim.TankBroken);
    }

    /// <summary>Gavin: "Quill activates blast shields around the tanks".</summary>
    [Fact]
    public void BehindTheShields_NothingBreaksOne()
    {
        GameSim sim = new(Lab(shielded: "in"), new Vector3(10f, 0f, 5f), -MathF.PI / 2f, loadout: [Arsenal.Crimson8], guardTuning: Quiet);
        Run(sim, 1.5f);
        Assert.True(sim.TanksShielded);
        Shoot(sim, 3f);
        Assert.True(sim.Events.Count(one => one.Kind == SimEventKind.ShotFired) >= 3);
        sim.Explode(new Vector3(18f, 1f, 5f), 4f, 400f);
        Assert.False(sim.TankBroken);
        Assert.False(sim.State.PropGone[0]);
    }

    // ---- Men who keep coming ---------------------------------------------------------------------------------------

    /// <summary>Two halls and a door between: six men wait in the east one, out of sight.</summary>
    private static GameSim House(ReinforcementsDef def)
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Swing, "door_panel"), b =>
        {
            for (int i = 0; i < 6; i++)
            {
                b.Guard($"late.{i}", "east", new Vector3(20f + i % 3 * 1.5f, 0f, 2f + i / 3 * 6f), 90f, new GuardDef(Wave: 3, Hidden: true));
            }

            b.Mission = new MissionDef("House") { Reinforcements = [def], Objectives = [new ObjectiveDef("in", ObjectiveKind.Reach, "Get in") { Targets = ["west"] }, Never] };
        });
        return new GameSim(level, new Vector3(2f, 0f, 5f), 0f, guardTuning: Quiet);
    }

    private static int Up(GameSim sim) => sim.Figures.States.Count(one => !one.Absent && !one.IsDown);

    [Fact]
    public void TheyComeInPairs_AtIntervals_AndNoMoreWhileEnoughAreUp()
    {
        GameSim sim = House(new ReinforcementsDef("in", [3]) { FirstSeconds = 2f, EverySeconds = 5f, MostUp = 3 });
        Run(sim, 1.8f);
        Assert.Equal(0, Up(sim));
        Run(sim, 0.6f);
        Assert.Equal(2, Up(sim));
        Run(sim, 5f);
        Assert.Equal(4, Up(sim));

        // Four up is over the three allowed: nobody else, however long it is.
        Run(sim, 15f);
        Assert.Equal(4, sim.ReinforcementsSent);
        foreach (GuardState guard in sim.Guards.All.Where(guard => guard.Mind != GuardMind.Reserve).ToArray())
        {
            sim.Figures.Hurt(guard.Figure, 1000f, sim.Seconds, sim.Events);
        }

        Run(sim, 6f);
        Assert.Equal(6, sim.ReinforcementsSent);
    }

    [Fact]
    public void NobodyIsSent_BeforeTheirEyes_NorOnceItIsOver()
    {
        GameSim sim = House(new ReinforcementsDef("in", [3]) { FirstSeconds = 1f, EverySeconds = 2f });
        sim.Player.Place(sim.Level, new Vector3(14f, 0f, 5f), -MathF.PI / 2f);
        Run(sim, 6f);
        Assert.Equal(0, sim.ReinforcementsSent);

        sim = House(new ReinforcementsDef("in", [3]) { FirstSeconds = 1f, EverySeconds = 2f, UntilRooms = ["west"] });
        Run(sim, 8f);
        Assert.Equal(0, sim.ReinforcementsSent);
    }

    // ---- Doors blown in --------------------------------------------------------------------------------------------

    /// <summary>Gavin: "a forward assault team, who use charges and half the team either side to storm the main villa".</summary>
    [Fact]
    public void TheTeamStandsToTheDoors_BlowsThem_AndGoesIn()
    {
        Level level = TwoHalls(null, b =>
        {
            b.Barrier("doors", "west", new Vector3(11.8f, 0f, 4.2f), new Vector3(12f, 2.2f, 5.8f), "door_panel");
            string[] ready = new string[4], inside = new string[4];
            for (int i = 0; i < 4; i++)
            {
                b.Ally($"team.{i}", "west", new Vector3(2f, 0f, 2f + i * 2f), -90f, "commando");
                b.Pad(ready[i] = $"ready.{i}", "west", new Vector3(11.2f, 0f, i < 2 ? 1.5f + i * 1.2f : 7.3f + (i - 2) * 1.2f), -90f);
                b.Pad(inside[i] = $"inside.{i}", "east", new Vector3(17f, 0f, 2f + i * 2f), -90f);
            }

            b.Guard("inside", "east", new Vector3(22f, 0f, 5f), 90f, new GuardDef(Wave: 3, Hidden: true));
            b.Mission = new MissionDef("Doors")
            {
                Allies = new AlliesDef(["team.0", "team.1", "team.2", "team.3"], "in") { Lines = [ready, inside] },
                StormDoors = new StormDoorsDef(["doors"], new Vector3(11.7f, 1.2f, 5f)) { FuseSeconds = 3f, Wave = 3 },
                Objectives = [new ObjectiveDef("in", ObjectiveKind.Reach, "Get in") { Targets = ["west"] }, Never],
            };
        });

        // The player stands closer to the doors than anybody sensible would: the blast is for the doors.
        GameSim sim = new(level, new Vector3(9.5f, 0f, 5f), 0f, guardTuning: Quiet);
        float health = sim.Vitals.Health;
        Assert.True(RunUntil(sim, () => sim.ChargesSet, 13f) > 0f);
        Assert.Contains("CHARGES SET: STAND CLEAR", sim.Messages);
        Assert.False(sim.State.PropGone[0]);
        Assert.InRange(RunUntil(sim, () => sim.DoorsStormed, 5f), 2.9f, 3.1f);
        Assert.True(sim.State.PropGone[0]);
        Assert.Equal(health, sim.Vitals.Health);
        Run(sim, 9f);
        Assert.Equal(4, sim.AlliesStanding);
        Assert.All(Enumerable.Range(0, 4), i => Assert.True(sim.Figures.States[i].Position.X > 13f, $"team.{i} is at {sim.Figures.States[i].Position}"));
    }

    // ---- Light and bells, part of the way through ------------------------------------------------------------------

    /// <summary>Gavin: "emergency lighting kicks in eventually as well as alarms".</summary>
    [Fact]
    public void EmergencyLamps_AreDarkUntilTheirMoment_AndTheBellsRingThemselves()
    {
        Level level = Hall(b =>
        {
            b.Lamp("usual", "hall", new Vector3(5f, 2.8f, 5f), Vector3.One, 6f);
            b.Lamp("red", "hall", new Vector3(15f, 2.8f, 5f), Vector3.UnitX, 6f);
            b.Item("paper", "hall", new Vector3(20f, 0f, 5f), ItemKind.Quest);
            b.Mission = new MissionDef("Dark")
            {
                PowerCuts = [new PowerCutDef("house") { After = "in", AmbientShare = 0.1f, Emergency = new EmergencyDef("paper", ["red"]) { Rooms = ["hall"], AfterSeconds = 1f, Message = "EMERGENCY LIGHTING" } }],
                Bells = [new BellDef("paper", 2f)],
                Objectives = [new ObjectiveDef("in", ObjectiveKind.Reach, "Get in") { Targets = ["hall"] }, new ObjectiveDef("paper", ObjectiveKind.Collect, "Take it") { Targets = ["paper"] }, Never],
            };
        });
        GameSim sim = new(level, new Vector3(5f, 0f, 5f), 0f, guardTuning: Quiet);
        Assert.Equal([true, false], sim.State.LampLit);
        Run(sim, 5f);
        Assert.Equal([false, false], sim.State.LampLit);
        Assert.Equal((0.1f, false, false), (sim.State.AmbientShare[0], sim.EmergencyLit, sim.Guards.AlarmOn));

        sim.Events.Clear();
        sim.Player.Place(sim.Level, new Vector3(20f, 0f, 5f), 0f);
        Run(sim, 1.5f);
        Assert.Equal([false, true], sim.State.LampLit);
        Assert.Equal((0.4f, false), (sim.State.AmbientShare[0], sim.Guards.AlarmOn));
        Assert.Contains(sim.Events, one => one.Kind == SimEventKind.PowerSwitched);
        Assert.Contains("EMERGENCY LIGHTING", sim.Messages);
        Run(sim, 1f);
        Assert.True(sim.Guards.AlarmOn);

        // Shut off, they stay off: each rings once.
        sim.Guards.StopAlarm(sim.Events);
        Run(sim, 2f);
        Assert.False(sim.Guards.AlarmOn);
    }

    /// <summary>Gavin: "the guards are prepared and also have night vision on them".</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheDarkHidesNobody_FromAManWithNightVision(bool goggles)
    {
        Level level = Hall(b => b.Guard("man", "hall", new Vector3(18f, 0f, 5f), 90f, new GuardDef { NightEyes = goggles }), Dark);
        GameSim sim = new(level, new Vector3(4f, 0f, 5f), 0f);
        Run(sim, 1.5f);
        Assert.Equal(goggles, sim.Guards.All[0].Notice >= 1f || sim.Guards.All[0].Alert);
    }

    // ---- A lift that comes back ------------------------------------------------------------------------------------

    private static readonly DoorDef LiftDoor = new(DoorKind.Slide, "door_metal", HoldSeconds: 0f, Locked: true);

    /// <summary>What the lift is about, for a test that has failed.</summary>
    private static string Told(GameSim sim) =>
        $"{sim.Lift} at stop {sim.LiftStop} for {sim.LiftSeconds:0.0} s; called {sim.Devices.Status[0].Opened}; player in room {sim.Player.Room} at {sim.Player.Position}; doors {string.Join(", ", sim.State.DoorOpen)}; "
        + $"men {string.Join(", ", sim.Figures.States.Select(one => $"{one.Room} {one.Position}"))}; said {string.Join(" | ", sim.Messages)}";

    private static GameSim Shaft(params string[] alsoWanted)
    {
        LevelBuilder b = new("shaft");
        foreach ((string name, float y) in new[] { ("top", 0f), ("low", -20f) })
        {
            b.Box(name, 0f, 0f, 10f, 10f, y, y + 3f, Look, r => r with { Ambient = Lit });
            b.Box(name + ".car", 10.3f, 4f, 12.3f, 6f, y, y + 2.4f, Look, r => r with { Ambient = Lit });
            b.Doorway(name, name + ".car", new Vector2(10.15f, 5f), 1.4f, 2.1f, Look, LiftDoor);
        }

        b.Device(new DeviceDef { Id = "call", Room = "top", Position = new Vector3(9.9f, 1.3f, 2f), Kind = DeviceKind.Recorder, UseSeconds = 0.5f, Says = new DeviceWords("CALL", "CALLED", "CALLED") });
        b.Item("thing", "low", new Vector3(2f, -20f, 2f), ItemKind.Quest);
        foreach (string item in alsoWanted)
        {
            b.Item(item, "low", new Vector3(2f, -20f, 5f), ItemKind.Quest);
        }

        // The grounds of the house: lower than the house, and nothing to do with the floor the lift goes to.
        b.Box("grounds", 20f, 0f, 30f, 10f, -5f, -1f, Look, r => r with { Ambient = Lit });
        b.Guard("gardener", "grounds", new Vector3(25f, -5f, 5f), 90f, new GuardDef());
        b.Guard("above", "top", new Vector3(2f, 0f, 8f), 90f, new GuardDef());
        b.Guard("below", "low", new Vector3(2f, -20f, 8f), 90f, new GuardDef());
        b.Mission = new MissionDef("Shaft")
        {
            Lift = new LiftDef("call", [new LiftStop("top.car", new Vector2(10.15f, 5f), 0f), new LiftStop("low.car", new Vector2(10.15f, 5f), -20f)]) { ReturnsAfter = "thing", TravelSeconds = 4f, NotYetMessage = "NOT YET" },
            Objectives = [new ObjectiveDef("thing", ObjectiveKind.Collect, "Take it") { Targets = ["thing"] }, .. alsoWanted.Select(item => new ObjectiveDef(item, ObjectiveKind.Collect, "Take the " + item) { Targets = [item] }), Never],
        };
        GameSim sim = new(TestLevels.Built(b), new Vector3(9.2f, 0f, 2f), -MathF.PI / 2f, guardTuning: Quiet);
        Run(sim, 0.5f);
        Run(sim, 1f, PlayerCommand.Idle with { Buttons = CommandButtons.Use });
        return sim;
    }

    [Fact]
    public void ALift_GoesDown_WaitsForTheJob_AndBringsYouBackUp()
    {
        GameSim sim = Shaft();
        sim.Player.Place(sim.Level, new Vector3(11.5f, 0f, 5f), MathF.PI / 2f);
        Assert.True(RunUntil(sim, () => sim.Lift == LiftStage.Arrived, 20f) > 0f, Told(sim));
        Run(sim, 1f);
        Assert.Equal(-20f, sim.Player.Position.Y, 0.05f);
        Assert.All(sim.Figures.States, body => Assert.False(body.Absent));

        // The doors it left are nobody's to open while it is down here.
        Assert.True(sim.State.DoorBarred[0]);
        Assert.Equal(0f, sim.State.DoorOpen[0]);

        // Stood in it with nothing done, it stays; stepped out of and back into, it says so.
        Run(sim, 4f);
        Assert.Equal(LiftStage.Arrived, sim.Lift);
        Assert.DoesNotContain("NOT YET", sim.Messages);
        sim.Player.Place(sim.Level, new Vector3(8f, -20f, 5f), 0f);
        Run(sim, 0.5f);
        sim.Player.Place(sim.Level, new Vector3(11.5f, -20f, 5f), MathF.PI / 2f);
        Run(sim, 3f);
        Assert.Single(sim.Messages, "NOT YET");
        Assert.Equal(LiftStage.Arrived, sim.Lift);

        sim.Player.Place(sim.Level, new Vector3(2f, -20f, 2f), 0f);
        Run(sim, 0.5f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("thing"));
        sim.Player.Place(sim.Level, new Vector3(11.5f, -20f, 5f), MathF.PI / 2f);
        Assert.True(RunUntil(sim, () => sim.LiftReturning && sim.Lift == LiftStage.Arrived, 20f) > 0f, Told(sim));
        Run(sim, 2f);
        Assert.Equal((0f, 0), (MathF.Round(sim.Player.Position.Y, 1), sim.LiftStop));
        bool Gone(string id) => sim.Figures.States[Enumerable.Range(0, sim.Level.Figures.Count).Single(i => sim.Level.Figures[i].Def.Id == id)].Absent;
        Assert.Equal((true, false, false), (Gone("below"), Gone("above"), Gone("gardener")));

        // Up for good: the doors are open, and it does not go down again.
        Run(sim, 6f);
        Assert.Equal(LiftStage.Arrived, sim.Lift);
        Assert.True(sim.State.DoorOpen[0] > 0.9f);
    }

    /// <summary>It does not come down again, so what is wanted down there has to be done first: left behind, it could be neither done nor failed.</summary>
    [Fact]
    public void ALift_DoesNotGoUp_WhileSomethingIsLeftToDoBelow()
    {
        GameSim sim = Shaft("sample");
        sim.Player.Place(sim.Level, new Vector3(11.5f, 0f, 5f), MathF.PI / 2f);
        Assert.True(RunUntil(sim, () => sim.Lift == LiftStage.Arrived, 20f) > 0f, Told(sim));
        sim.Player.Place(sim.Level, new Vector3(2f, -20f, 2f), 0f);
        Run(sim, 0.5f);
        sim.Player.Place(sim.Level, new Vector3(11.5f, -20f, 5f), MathF.PI / 2f);
        Run(sim, 8f);
        Assert.Equal((LiftStage.Arrived, false), (sim.Lift, sim.LiftReturning));
        Assert.Single(sim.Messages, "NOT YET: TAKE THE SAMPLE");
        sim.Player.Place(sim.Level, new Vector3(2f, -20f, 5f), 0f);
        Run(sim, 0.5f);
        sim.Player.Place(sim.Level, new Vector3(11.5f, -20f, 5f), MathF.PI / 2f);
        Assert.True(RunUntil(sim, () => sim.LiftReturning, 10f) > 0f, Told(sim));
    }

    /// <summary>A man after the player opened the doors of a lift that had gone. Now they are no way at all to him, from the start.</summary>
    [Fact]
    public void NobodyComesThroughTheDoorsOfALift_ThatIsNotThere()
    {
        GameSim sim = Shaft();
        Level level = sim.Level;
        RoutePath path = new();
        bool Way() => sim.Guards.Planner.Plan(new Vector3(5f, 0f, 5f), level.RoomIndex("top"), new Vector3(11.5f, 0f, 5f), level.RoomIndex("top.car"), path);
        Assert.False(Way());
        Assert.True(RunUntil(sim, () => sim.State.DoorOpen[0] > 0.9f, 20f) > 0f, Told(sim));
        Assert.True(Way());
        sim.Player.Place(level, new Vector3(11.5f, 0f, 5f), MathF.PI / 2f);
        Assert.True(RunUntil(sim, () => sim.Lift == LiftStage.Shutting, 20f) > 0f, Told(sim));
        Assert.False(Way());
    }

    // ---- Doors that shut on the player, and one that says nothing --------------------------------------------------

    /// <summary>Gavin: "maybe the lab doors shut briefly before we can escape, quill overrides them eventually".</summary>
    [Fact]
    public void ADoor_ShutsOnThePlayer_StaysShut_AndLetsGo()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal", HoldSeconds: 0f), b =>
        {
            b.Item("worm", "west", new Vector3(3f, 0f, 5f), ItemKind.Quest);
            b.Mission = new MissionDef("Held")
            {
                DoorHolds = [new DoorHoldDef("worm", new Vector2(12.15f, 5f), 0f, 5f) { Message = "IT HAS SHUT", OpensMessage = "IT HAS LET GO" }],
                Objectives = [new ObjectiveDef("worm", ObjectiveKind.Collect, "Take it") { Targets = ["worm"] }, Never],
            };
        });
        PlayerCommand use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
        GameSim sim = new(level, new Vector3(10.9f, 0f, 5f), -MathF.PI / 2f, guardTuning: Quiet);
        Run(sim, 0.2f);
        sim.Step(use, Step);
        Run(sim, 2f);
        Assert.Equal((false, 1f), (sim.ShutIn, sim.State.DoorOpen[0]));

        sim.Player.Place(level, new Vector3(3f, 0f, 5f), 0f);
        Run(sim, 0.2f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("worm"));
        sim.Player.Place(level, new Vector3(10.9f, 0f, 5f), -MathF.PI / 2f);
        Run(sim, 2.5f);
        Assert.Equal((true, 0f), (sim.ShutIn, sim.State.DoorOpen[0]));
        sim.Step(use, Step);
        Run(sim, 1f);
        Assert.Equal(0f, sim.State.DoorOpen[0]);
        Run(sim, 3f);
        Assert.Equal((false, 1f), (sim.ShutIn, sim.State.DoorOpen[0]));
        Assert.Single(sim.Messages, "IT HAS SHUT");
        Assert.Single(sim.Messages, "IT HAS LET GO");

        // Once: it is an ordinary door again.
        sim.Step(use, Step);
        Run(sim, 2f);
        Assert.Equal(0f, sim.State.DoorOpen[0]);
    }

    /// <summary>A man stood at a door the mission holds was let force it, as if somebody had dropped a bar across it; and it was no way to anybody afterwards.</summary>
    [Fact]
    public void AHeldDoor_IsNotBrokenIn_ByWhoeverStandsAtIt()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal", HoldSeconds: 0f), b =>
        {
            b.Guard("man", "east", new Vector3(13.4f, 0f, 5f), 90f, new GuardDef());
            b.Mission = new MissionDef("Held") { DoorHolds = [new DoorHoldDef("in", new Vector2(12.15f, 5f), 0f, GameSim.BarHoldSeconds + 10f)], Objectives = [new ObjectiveDef("in", ObjectiveKind.Reach, "Get in") { Targets = ["west"] }, Never] };
        });
        GameSim sim = new(level, new Vector3(3f, 0f, 5f), 0f, guardTuning: Quiet);
        bool Way() => sim.Guards.Planner.Plan(new Vector3(13.4f, 0f, 5f), level.RoomIndex("east"), new Vector3(3f, 0f, 5f), level.RoomIndex("west"), new RoutePath());
        Run(sim, GameSim.BarHoldSeconds + 8f);
        Assert.Equal((true, 0f, false), (sim.ShutIn, sim.State.DoorOpen[0], Way()));
        Run(sim, 4f);
        Assert.Equal((false, true), (sim.ShutIn, Way()));
    }

    /// <summary>Use at a panel that is a door told the player so: "LOCKED", in the middle of a wall.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ASecretDoor_SaysNothing(bool secret)
    {
        GameSim sim = new(TwoHalls(new DoorDef(DoorKind.Slide, "door_metal", Locked: true) { Secret = secret }, _ => { }), new Vector3(10.9f, 0f, 5f), -MathF.PI / 2f, guardTuning: Quiet);
        Run(sim, 0.2f);
        sim.Events.Clear();
        sim.Messages.Clear();
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Use }, Step);
        Assert.Equal((secret, secret), (sim.Messages.Count == 0, sim.Events.All(one => one.Kind != SimEventKind.Refused)));
    }

    // ---- Goggles where there is light ------------------------------------------------------------------------------

    /// <summary>Gavin: "em lighting should overload your nigt vision, so when it goes u pit encourages us to leave nvision".</summary>
    [Fact]
    public void EmergencyLighting_DrownsTheGoggles_AndOnlyTheGoggles()
    {
        Level level = Hall(b =>
        {
            b.Lamp("red", "hall", new Vector3(15f, 2.8f, 5f), Vector3.UnitX, 6f);
            b.Item("paper", "hall", new Vector3(20f, 0f, 5f), ItemKind.Quest);
            b.Mission = new MissionDef("Dark")
            {
                Goggles = new GogglesDef(),
                PowerCuts = [new PowerCutDef("house") { After = "in", AmbientShare = 0.1f, Emergency = new EmergencyDef("paper", ["red"]) { Rooms = ["hall"], AfterSeconds = 1f } }],
                Objectives = [new ObjectiveDef("in", ObjectiveKind.Reach, "Get in") { Targets = ["hall"] }, new ObjectiveDef("paper", ObjectiveKind.Collect, "Take it") { Targets = ["paper"] }, Never],
            };
        });
        PlayerCommand gadget = PlayerCommand.Idle with { Buttons = CommandButtons.Gadget };
        GameSim sim = new(level, new Vector3(5f, 0f, 5f), 0f, guardTuning: Quiet);
        sim.Step(gadget, Step);
        Run(sim, 3f);
        Assert.Equal((true, 0f), (sim.GogglesOn, sim.WhiteOut));
        sim.Player.Place(level, new Vector3(20f, 0f, 5f), 0f);
        Run(sim, 3f);
        Assert.Equal(GameSim.DrownedShare, sim.WhiteOut, 0.05f);
        Assert.Single(sim.Messages, level.Def.Mission!.Goggles!.TooBrightHint);
        sim.Step(gadget, Step);
        Run(sim, 4f);
        Assert.Equal((false, 0f), (sim.GogglesOn, sim.WhiteOut));
    }

    /// <summary>A team in helmets, among guards who hit where they aim, was down before it reached the doors.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ATeamInHelmets_IsNotStoppedByOneRoundToTheHead(bool helmets)
    {
        Level level = Hall(b =>
        {
            b.Ally("friend", "hall", new Vector3(10f, 0f, 5f), 0f, "commando");
            b.Mission = new MissionDef("Team") { Allies = new AlliesDef(["friend"], "in") { Helmets = helmets }, Objectives = [new ObjectiveDef("in", ObjectiveKind.Reach, "Get in") { Targets = ["hall"] }, Never] };
        });
        GameSim sim = new(level, new Vector3(5f, 0f, 5f), 0f, guardTuning: Quiet);
        Run(sim, 0.5f);
        Assert.Equal(helmets, sim.Figures.States[0].HeadProof);
    }
}
