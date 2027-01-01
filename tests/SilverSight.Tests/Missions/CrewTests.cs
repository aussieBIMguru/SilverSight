using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>CARRIER's three rules (R66): sailors with no guns, something plugged in to hide by, and a crew who stop minding the player.</summary>
public class CrewTests
{
    private const float Seconds = 6f;

    private static readonly GuardDef Sailor = new() { Unarmed = true, RunsForAlarmAfter = 0.5f };

    private static readonly PlugDef Plug = new("port", "hack") { Seconds = [Seconds, Seconds, Seconds], Metres = 8f, Patrol = 3, PatrolAt = 0.5f };

    private static GameSim Hall(Action<LevelBuilder> extras, Vector3 player, float yaw = -90f) => Start(TwoHalls(null, extras), player, yaw);

    private static void AlarmBell(LevelBuilder b) => b.Button("bell", "west", new Vector3(11.97f, 1.3f, 8f), ButtonAction.Alarm, "button_hurt");

    private static GameSim Plugged(params (Vector3 At, float Yaw, GuardDef Def)[] men)
    {
        GameSim sim = Hall(b =>
        {
            b.Device(new DeviceDef { Id = "port", Room = "west", Position = new Vector3(2f, 1f, 0.06f), Kind = DeviceKind.Recorder, UseSeconds = 0.2f, Says = new DeviceWords("PLUG IN", "IN", "") });
            for (int i = 0; i < men.Length; i++)
            {
                b.Guard($"man.{i}", men[i].At.X > 12f ? "east" : "west", men[i].At, men[i].Yaw, men[i].Def);
            }

            b.Mission = new MissionDef("TEST") { Plug = Plug, Objectives = [new ObjectiveDef("hack", ObjectiveKind.Hold, "Plug in")] };
        }, new Vector3(2f, 0f, 0.9f), yaw: 0f);
        sim.Devices.Paused = false;
        PutIn(sim);
        return sim;
    }

    private static void PutIn(GameSim sim) => Run(sim, 0.5f, PlayerCommand.Idle with { Buttons = CommandButtons.Use });

    [Fact]
    public void ASailorWithNoGun_RunsForTheAlarm_AndThenKeepsDown()
    {
        GameSim sim = Hall(b =>
        {
            b.Guard("sailor", "west", new Vector3(9f, 0f, 5f), 90f, Sailor);
            AlarmBell(b);
        }, new Vector3(3f, 0f, 5f));
        Assert.False(sim.Guards.All[0].Armed);
        Assert.Null(Body(sim, 0).Gun);
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Mind == GuardMind.RunForAlarm, 6f) > 0f);
        Assert.True(RunUntil(sim, () => sim.Guards.AlarmOn, 6f) > 0f);
        Vector3 rang = Body(sim, 0).Position;
        Run(sim, 4f);
        Assert.True(PlanDistance(rang, Body(sim, 0).Position) < 0.3f);
        Assert.Equal("cower", Body(sim, 0).Clip?.Name);
    }

    /// <summary>With no button to run to they stop where they are. They came right up before, and enough of them walled the player in.</summary>
    [Fact]
    public void ASailorWithNobodyToTell_ComesNoNearer()
    {
        GameSim sim = Hall(b => b.Guard("sailor", "west", new Vector3(10f, 0f, 5f), 90f, Sailor), new Vector3(2f, 0f, 5f));
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].Mind == GuardMind.Spotted, 8f) > 0f);
        Vector3 stood = Body(sim, 0).Position;
        Run(sim, 5f);
        Assert.Equal(GuardMind.Spotted, sim.Guards.All[0].Mind);
        Assert.True(PlanDistance(stood, Body(sim, 0).Position) < 0.5f);
    }

    [Fact]
    public void WhatIsPluggedIn_RunsWhileNobodyFindsThePlayer_AndAPatrolComesThrough()
    {
        // The patrol looks away from the player.
        GameSim sim = Plugged((new Vector3(20f, 0f, 5f), -90f, new GuardDef(Wave: 3, Hidden: true)));
        Assert.Equal(PlugStage.Running, sim.PlugStage);
        Assert.Equal(GuardMind.Reserve, sim.Guards.All[0].Mind);
        Run(sim, Seconds * 0.6f);
        Assert.NotEqual(GuardMind.Reserve, sim.Guards.All[0].Mind);
        Assert.Equal(ObjectiveState.Open, sim.Mission.StateOf("hack"));
        Run(sim, Seconds * 0.5f);
        Assert.Equal(PlugStage.Done, sim.PlugStage);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("hack"));
    }

    [Fact]
    public void TooFarFromIt_ItWaits()
    {
        GameSim sim = Plugged();
        Run(sim, 4f, PlayerCommand.Idle with { Move = new Vector2(1f, 0f) });
        Assert.Equal(PlugStage.TooFar, sim.PlugStage);
        float got = sim.PlugProgress;
        Assert.InRange(got, 0.05f, 0.9f);
        Run(sim, Seconds);
        Assert.Equal(got, sim.PlugProgress);
    }

    [Fact]
    public void FoundByIt_ItIsPulledOut_NothingIsLost_AndItCanBePutBack()
    {
        GameSim sim = Plugged((new Vector3(8f, 0f, 1f), 90f, Soldier()));
        Assert.True(RunUntil(sim, () => sim.PlugStage == PlugStage.Pulled, 5f) > 0f, $"{sim.PlugStage} {sim.PlugProgress}");
        Assert.Equal(1, sim.PlugPulls);
        float got = sim.PlugProgress;
        Run(sim, 2f);
        Assert.Equal(got, sim.PlugProgress);

        sim.Figures.KnockOut(sim.Guards.All[0].Figure, sim.Seconds, null);
        Run(sim, 0.2f);
        PutIn(sim);
        Assert.Equal(PlugStage.Running, sim.PlugStage);
        Run(sim, Seconds + 0.5f);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("hack"));
    }

    /// <summary>A sailor on the floor with his hands over his head still sees the player. He pulled the lead out again and again.</summary>
    [Fact]
    public void ASailorKeepingDown_PullsNothingOut()
    {
        GameSim sim = Plugged((new Vector3(8f, 0f, 1f), 90f, Sailor));
        Assert.True(RunUntil(sim, () => sim.PlugStage == PlugStage.Pulled, 5f) > 0f);
        sim.Guards.RaiseAlarmAt(new Vector3(8f, 0f, 1f), sim.Level.RoomIndex("west"), sim.Events);
        Run(sim, 0.2f);
        PutIn(sim);
        Run(sim, Seconds + 0.5f);
        Assert.Equal(1, sim.PlugPulls);
        Assert.Equal(PlugStage.Done, sim.PlugStage);
    }

    /// <summary>Where a room is named it isn't enough to be near: CARRIER's could be sat out in the duct.</summary>
    [Fact]
    public void OutOfTheRoomItIsIn_ItWaits_HoweverNear()
    {
        GameSim sim = Hall(b =>
        {
            b.Device(new DeviceDef { Id = "port", Room = "west", Position = new Vector3(2f, 1f, 0.06f), Kind = DeviceKind.Recorder, UseSeconds = 0.2f, Says = new DeviceWords("PLUG IN", "IN", "") });
            b.Mission = new MissionDef("TEST") { Plug = Plug with { Patrol = 0, Room = "east" }, Objectives = [new ObjectiveDef("hack", ObjectiveKind.Hold, "Plug in")] };
        }, new Vector3(2f, 0f, 0.9f), yaw: 0f);
        PutIn(sim);
        Run(sim, 1f);
        Assert.Equal(PlugStage.TooFar, sim.PlugStage);
        Assert.Equal(0f, sim.PlugProgress);
    }

    /// <summary>A man on his rounds who was held back for a wave finds the fallen. Men storming a house don't, and a late wave was taken for those.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void APatrolThatComesLate_FindsWhoeverIsDown(bool onRounds)
    {
        GameSim sim = Hall(b =>
        {
            b.Guard("down", "east", new Vector3(19f, 0f, 5f), 90f, Soldier());
            b.Guard("late", "east", new Vector3(15f, 0f, 5f), -90f, Soldier() with { Wave = 3, Hidden = true, OnRounds = onRounds });
        }, new Vector3(2f, 0f, 1f));
        sim.Figures.KnockOut(sim.Guards.All[0].Figure, sim.Seconds, null);
        Run(sim, 2f);
        sim.Guards.PostUnwarned(3);
        bool found = RunUntil(sim, () => sim.Guards.All[1].FoundBody >= 0 || sim.Guards.All[1].Mind == GuardMind.CheckBody, 6f) > 0f;
        Assert.Equal(onRounds, found);
    }

    /// <summary>Somebody behind a searchlight sees what it is on, and nobody in the dark beside it.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SomebodyBehindASearchlight_SeesNothingInTheDark(bool dazzled)
    {
        GameSim sim = Hall(b =>
        {
            b.Guard("lookout", "west", new Vector3(9f, 0f, 5f), 90f, Soldier() with { Dazzled = dazzled });
            b.Mission = new MissionDef("TEST") { Senses = new SensesDef { DarkBelow = 90f, LitAbove = 100f }, Objectives = [new ObjectiveDef("wait", ObjectiveKind.Hold, "Wait")] };
        }, new Vector3(4f, 0f, 5f));
        Assert.Equal(!dazzled, RunUntil(sim, () => sim.Guards.All[0].HasSpotted, 8f) > 0f);
    }

    /// <summary>Those who have stood down hear nothing and answer nothing: counted as out looking, they kept the newcomers from being sent, and the alarm could ring again with nobody to answer it.</summary>
    [Fact]
    public void OnceTheCrewHaveStoodDown_AShotSendsNoneOfThem_AndNoAlarmRings()
    {
        GameSim sim = Hall(b =>
        {
            b.Guard("crew", "west", new Vector3(9f, 0f, 3f), 90f, Soldier());
            b.Guard("other", "west", new Vector3(9f, 0f, 8f), 90f, Soldier());
            b.Guard("enemy", "east", new Vector3(22f, 0f, 5f), -90f, Soldier());
            AlarmBell(b);
            b.Mission = new MissionDef("TEST") { Truce = new TruceDef("meet", ["enemy"]), Objectives = [new ObjectiveDef("meet", ObjectiveKind.Hold, "Meet")] };
        }, new Vector3(3f, 0f, 5f));
        int west = sim.Level.RoomIndex("west");
        sim.Guards.OnNoise(new Vector3(3f, 0f, 9f), west, 60f, gunshot: true);
        sim.BeginTruceForPicture();
        Run(sim, 0.1f);
        sim.Guards.OnNoise(new Vector3(3f, 0f, 9f), west, 60f, gunshot: true);
        Run(sim, 0.5f);
        Assert.False(sim.Guards.All[0].Responding || sim.Guards.All[1].Responding);

        sim.Guards.RaiseAlarmAt(new Vector3(3f, 0f, 5f), west, sim.Events);
        Assert.False(sim.Guards.AlarmOn);
    }

    /// <summary>A pistol that holds one dart, found by somebody who has one, was worth one dart.</summary>
    [Theory]
    [InlineData(0, 1)]
    [InlineData(6, 6)]
    public void AGunLeftWithRounds_GivesThemAll(int left, int got)
    {
        GameSim sim = Hall(b => b.Add(new ItemDef("darts", "west", new Vector3(5f, 0.05f, 5f), ItemKind.Weapon, Weapon: "lullaby") { Count = left }), new Vector3(2f, 0f, 5f));
        sim.TakeWeapon(Arsenal.Find("lullaby")!);
        int slot = sim.Weapons.SlotOf("lullaby"), had = sim.Weapons.Slots[slot].Magazine + sim.Weapons.Slots[slot].Reserve;
        Run(sim, 1f, PlayerCommand.Idle with { Move = Vector2.UnitY });
        Assert.Equal(had + got, sim.Weapons.Slots[slot].Magazine + sim.Weapons.Slots[slot].Reserve);
    }

    [Fact]
    public void OnceSomebodyWorseHasCome_TheCrewForgetThePlayer_AndFireAtThem()
    {
        GameSim sim = Hall(b =>
        {
            b.Guard("crew", "west", new Vector3(9f, 0f, 3f), 90f, Soldier());
            b.Guard("sailor", "west", new Vector3(9f, 0f, 8f), 90f, Sailor);
            b.Guard("enemy", "east", new Vector3(22f, 0f, 5f), -90f, Soldier());
            AlarmBell(b);
            b.Mission = new MissionDef("TEST")
            {
                Truce = new TruceDef("meet", ["enemy"]) { HitChance = 1f },
                Objectives = [new ObjectiveDef("meet", ObjectiveKind.Reach, "Meet") { Targets = ["west"], After = "first" }, new ObjectiveDef("first", ObjectiveKind.Hold, "Wait")],
            };
        }, new Vector3(3f, 0f, 5f));
        sim.Guards.RaiseAlarm(0, sim.Events);
        Assert.True(RunUntil(sim, () => sim.Guards.All[0].HasSpotted, 5f) > 0f);
        Assert.False(sim.Truce);

        sim.BeginTruceForPicture();
        Run(sim, 0.1f);
        Assert.True(sim.Truce);
        Assert.False(sim.Guards.AlarmOn);
        Run(sim, 3f);
        Assert.False(sim.Guards.All[0].HasSpotted || sim.Guards.All[1].HasSpotted);
        Assert.False(sim.Guards.CanFight(0));
        Assert.True(sim.Guards.CanFight(2));
        Assert.Equal("cower", Body(sim, 1).Clip?.Name);

        // In sight of the newcomer, the one with a gun fires at him.
        sim.Figures.Place(sim.Guards.All[2].Figure, new Vector3(6f, 0f, 3f), 0f, sim.Level.RoomIndex("west"));
        float had = Body(sim, 2).Health;
        Run(sim, 4f);
        Assert.True(Body(sim, 2).Health < had);
    }
}
