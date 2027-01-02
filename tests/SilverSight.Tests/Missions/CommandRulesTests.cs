using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;

namespace SilverSight.Tests.Missions;

/// <summary>The rules COMMAND brought with it (R69), each in two plain rooms: the lecture, hands and knees, alarms cut for good, recruits who give up, and a hack fought over.</summary>
public sealed class CommandRulesTests
{
    private const string Trainer = "trainer";

    private static readonly LectureDef Lecture = new(Trainer, "east", [new LectureLine("One.", 2f), new LectureLine("Be ready for anything.", 3f) { Ironic = true }, new LectureLine("Three.", 2f)]);

    private static Level Rooms(MissionDef mission, Action<LevelBuilder>? extras = null) => GuardWorld.TwoHalls(null, b =>
    {
        b.Guard(Trainer, "east", new Vector3(22f, 0f, 8.5f), -90f, new GuardDef());
        extras?.Invoke(b);
        b.Mission = mission;
    });

    private static Vector3 West => new(3f, 0f, 1.5f);

    private static GameSim Listening() => GuardWorld.Start(Rooms(new MissionDef("TEST") { Lecture = Lecture }), West);

    [Fact]
    public void TheLectureGoesRound_AndIsHeard()
    {
        GameSim sim = Listening();
        GuardWorld.Run(sim, 15f);
        string[] said = [.. sim.Guards.Spoken.Select(line => line.Text)];
        Assert.InRange(said.Count(line => line == "One."), 2, 3);
        Assert.InRange(said.Count(line => line == "Be ready for anything."), 2, 3);
        Assert.False(sim.LectureOver);
    }

    [Fact]
    public void ComingInOnTheRightLine_IsNoted_AndOnAnyOtherIsNot()
    {
        foreach (int line in (int[])[0, 1, 2])
        {
            GameSim sim = Listening();
            Assert.True(GuardWorld.RunUntil(sim, () => sim.LectureAt == line, 10f) > 0f);
            sim.Player.Place(sim.Level, new Vector3(14f, 0f, 1.5f), 0f);
            GuardWorld.Run(sim, 0.1f);
            Assert.True(sim.LectureOver);
            Assert.Equal(line, sim.LectureCutAt);
            Assert.Equal(line == 1, sim.LectureCutIronically);
        }
    }

    [Fact]
    public void ALectureBrokenOffBeforeThePlayerCameIn_IsNobodysTiming()
    {
        GameSim sim = Listening();
        sim.Figures.KnockOut(sim.Guards.All[0].Figure, sim.Seconds, null);
        GuardWorld.Run(sim, 0.2f);
        sim.Player.Place(sim.Level, new Vector3(14f, 0f, 1.5f), 0f);
        GuardWorld.Run(sim, 8f);
        Assert.True(sim.LectureOver);
        Assert.False(sim.LectureCutIronically);
        Assert.Equal(-1, sim.LectureCutAt);
    }

    [Fact]
    public void OnHandsAndKnees_ThereIsNoHandForAGun_AndItComesBackAfterwards()
    {
        GameSim sim = GuardWorld.Start(Rooms(new MissionDef("TEST") { Crawl = new CrawlDef(["west"]) }), new Vector3(14f, 0f, 1.5f), gunAway: false);
        sim.Guards.Frozen = true;
        GuardWorld.TakeInHand(sim, "krieg");
        sim.Player.Place(sim.Level, West, 0f);
        GuardWorld.Run(sim, 1.5f, PlayerCommand.Idle with { Buttons = CommandButtons.Fire });
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);
        Assert.DoesNotContain(sim.Events, one => one.Kind == SimEventKind.ShotFired);
        GuardWorld.Run(sim, 0.5f, PlayerCommand.Idle with { SelectWeapon = 1 });
        Assert.Equal(WeaponPhase.Holstered, sim.Weapons.Phase);

        sim.Player.Place(sim.Level, new Vector3(14f, 0f, 1.5f), 0f);
        GuardWorld.Run(sim, 1.5f);
        Assert.Equal("krieg", sim.Weapons.Current!.Definition.Id);
        Assert.NotEqual(WeaponPhase.Holstered, sim.Weapons.Phase);
    }

    [Fact]
    public void AlarmsThatAreCut_StayCut_UntilWhatHasAWireOfItsOwn()
    {
        MissionDef mission = new("TEST")
        {
            AlarmsCut = new AlarmsCutDef("cut", "core"),
            Objectives = [new ObjectiveDef("cut", ObjectiveKind.Hold, "Cut them"), new ObjectiveDef("core", ObjectiveKind.Hold, "Copy it"), new ObjectiveDef("out", ObjectiveKind.Reach, "Out") { Targets = ["nowhere"] }],
        };
        GameSim sim = GuardWorld.Start(Rooms(mission, b => b.Button("alarm", "west", new Vector3(0.03f, 1.3f, 5f), ButtonAction.Alarm, "button_hurt")), West);
        Assert.False(sim.Guards.AlarmsQuiet);
        sim.Mission.FinishForPicture("cut");
        GuardWorld.Run(sim, 90f);
        Assert.True(sim.Guards.AlarmsQuiet);
        sim.Mission.FinishForPicture("core");
        GuardWorld.Run(sim, 0.2f);
        Assert.False(sim.Guards.AlarmsQuiet);
    }

    [Fact]
    public void ARecruitWhoHasSeenEnough_ThrowsHisGunDown_ForGood_AndAGuardDoesNot()
    {
        Level level = GuardWorld.Hall(b =>
        {
            b.Guard("green", "hall", new Vector3(5f, 0f, 5f), -90f, new GuardDef { YieldsAfter = 2 });
            b.Guard("hard", "hall", new Vector3(5f, 0f, 7f), -90f, new GuardDef());
            b.Guard("one", "hall", new Vector3(6f, 0f, 2f), 90f, new GuardDef());
            b.Guard("two", "hall", new Vector3(8f, 0f, 2f), 90f, new GuardDef());
        });
        GameSim sim = GuardWorld.Start(level, new Vector3(16f, 0f, 5f));
        Assert.True(GuardWorld.RunUntil(sim, () => sim.Guards.All[0].HasSpotted && sim.Guards.All[1].HasSpotted, 12f) > 0f);
        sim.Figures.KnockOut(sim.Guards.All[2].Figure, sim.Seconds, null);
        GuardWorld.Run(sim, 1f);
        Assert.NotEqual(GuardMind.HandsUp, sim.Guards.All[0].Mind);
        sim.Figures.KnockOut(sim.Guards.All[3].Figure, sim.Seconds, null);
        GuardWorld.Run(sim, 1f);
        Assert.Equal(GuardMind.HandsUp, sim.Guards.All[0].Mind);
        Assert.False(sim.Guards.All[0].Armed);
        Assert.NotEqual(GuardMind.HandsUp, sim.Guards.All[1].Mind);

        // Looked away from, he stays as he is: he has given up, and is not waiting for his chance.
        sim.Player.Place(level, new Vector3(38f, 0f, 9f), -MathF.PI / 2f);
        GuardWorld.Run(sim, 12f);
        Assert.Equal(GuardMind.HandsUp, sim.Guards.All[0].Mind);
    }

    [Theory]
    [InlineData(true, PlugStage.Running)]
    [InlineData(false, PlugStage.Pulled)]
    public void AHackFoughtOver_IsNotPulledOut_ByBeingFound(bool underFire, PlugStage expected)
    {
        MissionDef mission = new("TEST")
        {
            Plug = new PlugDef("core", "hack") { Seconds = [60f, 60f, 60f], UnderFire = underFire, Room = "west" },
            Objectives = [new ObjectiveDef("hack", ObjectiveKind.Hold, "Copy it"), new ObjectiveDef("out", ObjectiveKind.Reach, "Out") { Targets = ["nowhere"] }],
        };
        Level level = Rooms(mission, b =>
        {
            b.Device(new DeviceDef { Id = "core", Room = "west", Position = new Vector3(0.03f, 1.2f, 5f), Kind = DeviceKind.Recorder, Armoured = true, Needed = true });
            b.Guard("finder", "west", new Vector3(10f, 0f, 5f), 90f, new GuardDef());
        });
        GameSim sim = GuardWorld.Start(level, new Vector3(3f, 0f, 5f));
        sim.Devices.Status[0].Opened = true;
        Assert.True(GuardWorld.RunUntil(sim, () => sim.Guards.All[1].HasSpotted && sim.Guards.All[1].SeesPlayer, 12f) > 0f);
        GuardWorld.Run(sim, 0.1f);
        Assert.Equal(expected, sim.PlugStage);

        if (underFire)
        {
            // Out of the room it waits, and what is done is kept.
            float done = sim.PlugProgress;
            sim.Player.Place(level, new Vector3(20f, 0f, 2f), 0f);
            GuardWorld.Run(sim, 2f);
            Assert.Equal(PlugStage.TooFar, sim.PlugStage);
            Assert.Equal(done, sim.PlugProgress, 2);
        }
    }
}
