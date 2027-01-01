using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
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
        Assert.False(sim.Guards.Hunting && sim.Guards.All[0].SeesPlayer);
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
