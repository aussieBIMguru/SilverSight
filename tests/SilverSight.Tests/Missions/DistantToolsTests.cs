using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Missions;

/// <summary>The radio spoofer, the distance microphone and grapples (R63).</summary>
public class DistantToolsTests
{
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
    private static readonly PlayerCommand Use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    private static void LookAt(GameSim sim, Vector3 point)
    {
        Vector3 to = Vector3.Normalize(point - sim.Player.Eye);
        sim.Step(PlayerCommand.Idle with { LookYaw = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau), LookPitch = MathF.Asin(to.Y) - sim.Player.Pitch }, Step);
    }

    private static Vector3 ChestOf(GameSim sim, int guard) => Body(sim, guard).Position + Vector3.UnitY * 1.2f;

    private static void Press(GameSim sim, PlayerCommand command)
    {
        Run(sim, 0.1f, command);
        Run(sim, 0.1f);
    }

    /// <summary>A man in the first of two halls with his back to the player, and a pad in the other.</summary>
    private static GameSim Spoofing(bool pad)
    {
        Level level = TwoHalls(null, b =>
        {
            b.Guard("man", "west", new Vector3(9f, 0f, 5f), -90f, Soldier());
            if (pad)
            {
                b.Pad("elsewhere", "east", new Vector3(21f, 0f, 5f), 0f);
            }
        });
        GameSim sim = Start(level, new Vector3(3f, 0f, 5f), yawDegrees: -90f);
        TakeInHand(sim, "mockingbird");
        LookAt(sim, ChestOf(sim, 0));
        return sim;
    }

    [Fact]
    public void TheSpoofer_SendsAManToTheOtherRoom_AndHeComesBack()
    {
        GameSim sim = Spoofing(pad: true);
        Press(sim, Fire);
        Assert.Contains(sim.Messages, m => m == "HE'S BEEN CALLED AWAY");
        Assert.True(RunUntil(sim, () => Body(sim, 0).Position.X > 19f, 30f) > 0f);
        Assert.False(sim.Guards.AlarmOn);

        // With the player gone from where he would see them on his way in.
        string went = string.Empty;
        Assert.True(StepGuardsUntil(sim, Gone, () =>
        {
            GuardMind mind = sim.Guards.All[0].Mind;
            went += went.Contains(mind.ToString(), StringComparison.Ordinal) ? string.Empty : $" {mind} at {Body(sim, 0).Position.X:0.0}";
            return mind == GuardMind.Post && Body(sim, 0).Position.X < 10f;
        }, 60f) > 0f, $"He ended at {Body(sim, 0).Position.X:0.0}, {sim.Guards.All[0].Mind}, by way of{went}.");
    }

    [Fact]
    public void HeFallsForItOnce()
    {
        GameSim sim = Spoofing(pad: true);
        Assert.Equal(RadioAnswer.Goes, sim.Guards.SendByRadio(0, sim.Player.Position));
        Assert.Equal(RadioAnswer.KnowsBetter, sim.Guards.SendByRadio(0, sim.Player.Position));
    }

    [Fact]
    public void WithNowhereToSendHim_OrNobodyThere_ItIsNotSpent()
    {
        GameSim sim = Spoofing(pad: false);
        Press(sim, Fire);
        Assert.Contains("NOWHERE TO SEND HIM", sim.Messages);
        LookAt(sim, new Vector3(3f, 1.5f, 0f));
        Run(sim, 1f);
        Press(sim, Fire);
        Assert.Contains("NOBODY IN ITS SIGHT", sim.Messages);
        Assert.Equal(1, sim.Weapons.Current!.Magazine);
    }

    /// <summary>Somebody 20 m off behind a pane of glass, with four seconds of talk and an objective to hear it.</summary>
    private static GameSim Ear()
    {
        Level level = GuardWorld.Hall(b =>
        {
            b.Guard("talker", "hall", new Vector3(25f, 0f, 5f), -90f, Soldier());
            b.Glass("pane", "hall", new Vector3(15f, 0f, 0f), new Vector3(15.05f, 4f, 10f));
            b.Mission = new MissionDef("TEST")
            {
                Listening = [new ListenDef("talker", 4f) { Lines = ["FIRST.", "SECOND."] }],
                Objectives = [new ObjectiveDef("hear", ObjectiveKind.Listen, "Hear them out") { Targets = ["talker"] }],
            };
        });
        GameSim sim = Start(level, new Vector3(5f, 0f, 5f), yawDegrees: -90f);
        sim.Guards.Frozen = true;
        TakeInHand(sim, "long_ear");
        LookAt(sim, ChestOf(sim, 0));
        return sim;
    }

    [Fact]
    public void TheMicrophone_HearsThroughGlass_ALineAtATime_AndKeepsWhatItHasHeard()
    {
        GameSim sim = Ear();
        Assert.Equal("HOLD FIRE: LISTEN", sim.ListenPrompt.Text);
        Run(sim, 1.5f, Fire);
        Assert.Contains("HEARD: FIRST.", sim.Messages);
        Assert.DoesNotContain("HEARD: SECOND.", sim.Messages);

        // Lost for a while: nothing more is heard, and nothing is forgotten.
        LookAt(sim, new Vector3(5f, 1.5f, 0f));
        Run(sim, 3f, Fire);
        Assert.False(sim.Listening);
        LookAt(sim, ChestOf(sim, 0));
        Run(sim, 2.7f, Fire);
        Assert.Contains("HEARD: SECOND.", sim.Messages);
        Assert.True(sim.HasHeard("talker"));
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("hear"));
    }

    [Fact]
    public void SomebodyWhoGoesDownUnheard_IsAFailure()
    {
        GameSim sim = Ear();
        sim.Figures.KnockOut(0, sim.Seconds, null);
        Run(sim, 0.1f);
        Assert.Equal(ObjectiveState.Failed, sim.Mission.StateOf("hear"));
    }

    /// <summary>A hall with a ledge 2.5 m up at its far end.</summary>
    private static GameSim Ledge(bool wall)
    {
        Level level = GuardWorld.Hall(b =>
        {
            b.Prop("ledge", "hall", new Vector3(20f, 0f, 2f), new Vector3(24f, 2.2f, 8f), "crate_wood");
            if (wall)
            {
                b.Prop("wall", "hall", new Vector3(12f, 0f, 2f), new Vector3(12.3f, 2.9f, 8f), "crate_wood");
            }

            b.Mission = new MissionDef("TEST") { Grapples = [new GrappleDef("up", new Vector3(23.9f, 3.8f, 5f), new Vector3(22f, 2.2f, 5f))] };
        });
        return Start(level, new Vector3(5f, 0f, 5f), yawDegrees: -90f);
    }

    [Fact]
    public void AGrapple_TakesThePlayerUp_AndStandsThemThere()
    {
        GameSim sim = Ledge(wall: false);
        LookAt(sim, new Vector3(23.9f, 3.8f, 5f));
        Run(sim, Step);
        Assert.Equal("GRAPPLE", sim.GrapplePrompt.Text);
        sim.Step(Use, Step);
        Assert.True(sim.Grappling);
        Assert.True(RunUntil(sim, () => !sim.Grappling, 5f) > 0.5f);
        Run(sim, 0.5f);
        Assert.True(Vector3.Distance(sim.Player.Position, new Vector3(22f, 2.2f, 5f)) < 0.1f, $"Landed at {sim.Player.Position}.");
        Assert.True(sim.Player.Grounded);
        Assert.Equal(1f, sim.Vitals.Health / PlayerVitalsFull(sim));
    }

    private static float PlayerVitalsFull(GameSim sim) => Start(sim.Level, new Vector3(5f, 0f, 5f)).Vitals.Health;

    [Fact]
    public void WithSomethingInTheWay_ItSaysSo_AndStaysPut()
    {
        GameSim sim = Ledge(wall: true);
        LookAt(sim, new Vector3(23.9f, 3.8f, 5f));
        Run(sim, Step);
        if (sim.GrapplePrompt.Text.Length > 0)
        {
            Assert.False(sim.GrapplePrompt.Possible);
        }

        Press(sim, Use);
        Assert.False(sim.Grappling);
        Assert.True(sim.Player.Position.X < 6f);
    }

    [Fact]
    public void LookingElsewhere_UseDoesNothingAboutIt()
    {
        GameSim sim = Ledge(wall: false);
        Press(sim, Use);
        Assert.False(sim.Grappling);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.GrappleFired);
    }
}
