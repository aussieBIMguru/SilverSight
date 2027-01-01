using System.Numerics;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>Eagle's three favours for CARRIER (R66): radios jammed, alarms silenced, and heads turned.</summary>
public class InterferenceTests
{
    private static readonly PlayerCommand Call = PlayerCommand.Idle with { Buttons = CommandButtons.Favour };

    /// <summary>The player in the west room; "near" in it with them, facing the far wall, and "far" in the east one. Nobody sees the player.</summary>
    private static GameSim Rooms(Favour favour, string? until = null, params ObjectiveDef[] objectives) => Rooms(favour, 8f, until, objectives);

    private static GameSim Rooms(Favour favour, float playerZ, string? until = null, params ObjectiveDef[] objectives)
    {
        Level level = TwoHalls(null, b =>
        {
            b.Guard("near", "west", new Vector3(8f, 0f, 2f), 0f, Soldier());
            b.Guard("far", "east", new Vector3(20f, 0f, 5f), -90f, Soldier());
            b.Button("bell", "west", new Vector3(11.97f, 1.3f, 8f), ButtonAction.Alarm, "button_hurt");
            b.Mission = new MissionDef("TEST") { Favours = new FavoursDef(favour) { Until = until, LandsSeconds = 0.1f }, Objectives = objectives };
        });
        GameSim sim = Start(level, new Vector3(3f, 0f, playerZ), yawDegrees: -90f);
        sim.Guards.Frozen = false;
        return sim;
    }

    private static void Ask(GameSim sim)
    {
        sim.Step(Call, Step);
        sim.Step(Call with { LookPitch = 0.06f }, Step);
        Run(sim, GameSim.FavourTapSeconds + 0.05f, Call);
        Run(sim, 0.2f);
    }

    private static void Shot(GameSim sim) => sim.Guards.OnNoise(new Vector3(6f, 1.4f, 3f), sim.Level.RoomIndex("west"), 40f, gunshot: true);

    [Fact]
    public void WithTheirRadiosJammed_AShotBringsNobodyFromAnotherRoom_AndThenItDoesAgain()
    {
        GameSim sim = Rooms(Favour.Comms);
        Ask(sim);
        Assert.Equal(Favour.Comms, sim.FavourRunning!.Value.Kind);
        Shot(sim);
        Assert.True(sim.Guards.All[0].Alert);
        Assert.False(sim.Guards.All[1].Alert);

        Run(sim, GameSim.CommsJammedSeconds);
        Assert.Null(sim.FavourRunning);
        Shot(sim);
        Assert.True(sim.Guards.All[1].Alert);
    }

    [Fact]
    public void ARingingAlarmStops_AndNoneCanBeRaisedForAWhile()
    {
        GameSim sim = Rooms(Favour.Alarm);
        sim.Guards.RaiseAlarm(0, sim.Events);
        Assert.True(sim.Guards.AlarmOn);
        Ask(sim);
        Assert.False(sim.Guards.AlarmOn);
        sim.Guards.RaiseAlarm(0, sim.Events);
        Assert.False(sim.Guards.AlarmOn);
        Assert.True(sim.Guards.IsAlarmButtonDead(0));

        Run(sim, GameSim.AlarmsQuietSeconds);
        sim.Guards.RaiseAlarm(0, sim.Events);
        Assert.True(sim.Guards.AlarmOn);
    }

    [Fact]
    public void ANoise_TurnsHeads_ButNobodyLeavesHisPost_AndTheyTurnBack()
    {
        // Straight behind him once he has turned.
        GameSim sim = Rooms(Favour.Distraction, playerZ: 2f);
        GuardState near = sim.Guards.All[0];
        Vector3 stood = Body(sim, 0).Position;
        float faced = Body(sim, 0).Yaw;
        Ask(sim);
        Run(sim, 1.5f);

        Vector2 looks = new(-MathF.Sin(Body(sim, 0).Yaw), -MathF.Cos(Body(sim, 0).Yaw));
        Assert.True(looks.X > 0.3f, $"looks {looks}");
        Assert.Equal(GuardMind.Post, near.Mind);
        Run(sim, GameSim.HeadsTurnedSeconds + 1.5f);
        Assert.True(Vector3.Distance(stood, Body(sim, 0).Position) < 0.1f);
        Assert.InRange(MathF.Abs(MathF.IEEERemainder(Body(sim, 0).Yaw - faced, MathF.Tau)), 0f, 0.1f);
        Assert.Equal(2, sim.FavoursLeft);
    }

    [Fact]
    public void SomebodyInTheCornerOfHisEye_IsNotNoticedAtOnce_WhileHeLooksAtIt()
    {
        // As he turns, the player is well to the side of what he looks at, and in plain sight.
        GameSim sim = Rooms(Favour.Distraction, playerZ: 8f);
        Ask(sim);
        Run(sim, 2f);
        Assert.Equal(GuardMind.Post, sim.Guards.All[0].Mind);
    }

    [Fact]
    public void WithNobodyNearToHearIt_NoNoiseIsMade_AndItIsKept()
    {
        GameSim sim = Rooms(Favour.Distraction);
        foreach (int figure in new[] { 0, 1 })
        {
            sim.Figures.KnockOut(figure, sim.Seconds, null);
        }

        Ask(sim);
        Assert.Equal(3, sim.FavoursLeft);
        Assert.Contains(sim.Messages, message => message.StartsWith("RADIO: ", StringComparison.Ordinal));
    }

    [Fact]
    public void OnceThePartnerIsBeside_ThereAreNoMoreToCall()
    {
        GameSim sim = Rooms(Favour.Comms, "meet", new ObjectiveDef("meet", ObjectiveKind.Reach, "Meet") { Targets = ["west"] }, new ObjectiveDef("leave", ObjectiveKind.Reach, "Leave") { Targets = ["east"] });
        Run(sim, 0.2f);
        Assert.Equal(-1, sim.FavoursLeft);
        Run(sim, 0.5f, Call);
        Assert.False(sim.FavourWheelOpen);
    }

    [Fact]
    public void TheyComeInOnTheTuneOfWhoeverDoesThem()
    {
        Assert.Equal(Sounds.EagleComing, SoundDirector.FavourTune(Favour.Lights, "eagle"));
        Assert.Equal(Sounds.SparrowComing, SoundDirector.FavourTune(Favour.Smoke, "sparrow"));
        Assert.Equal(Sounds.SparrowComing, SoundDirector.FavourTune(Favour.Comms));
    }
}
