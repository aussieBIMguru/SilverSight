using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Missions;

/// <summary>Flying the jet off the deck (R66): what gets it away, what drowns it, and how hard that is to do.</summary>
public sealed class JetTests
{
    private const float Step = 1f / 60f;

    private static readonly PlayerCommand Push = PlayerCommand.Idle with { Move = Vector2.UnitY };
    private static readonly PlayerCommand Pull = PlayerCommand.Idle with { Move = -Vector2.UnitY };
    private static readonly PlayerCommand Use = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    public static TheoryData<int> Clearances => [0, 1, 2];

    private static GameSim Begin(int clearance = 1)
    {
        List<string> problems = [];
        Level level = Bays.BuildRig(JetBay.Bay, RigTime.Night, -1, problems);
        Assert.Empty(problems);
        return Bays.NewSim(level, JetBay.Bay, Difficulty.All[clearance]);
    }

    private static void Run(GameSim sim, PlayerCommand command, float seconds)
    {
        for (int i = 0; i < (int)MathF.Round(seconds / Step); i++)
        {
            sim.Step(command, Step);
        }
    }

    private static void RunUntil(GameSim sim, PlayerCommand command, Func<bool> done, float mostSeconds = 30f)
    {
        for (int i = 0; i < mostSeconds / Step && !done(); i++)
        {
            sim.Step(command, Step);
        }

        Assert.True(done(), $"Nothing came of it in {mostSeconds} s: {sim.JetStage}, {sim.JetSpeed:0.0} m/s at {sim.JetAlong:0} m.");
    }

    /// <summary>Walks to the cockpit, climbs in and starts it, by nothing but what a player can press.</summary>
    private static GameSim AtTheThrottle(int clearance = 1)
    {
        GameSim sim = Begin(clearance);
        for (int i = 0; i < 60 * 10 && sim.JetPrompt.Text.Length == 0; i++)
        {
            Vector3 to = sim.JetPoint(GameSim.JetEye) - sim.Player.Position;
            float turn = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - sim.Player.Yaw, MathF.Tau);
            sim.Step(i == 0 ? PlayerCommand.Idle : Push with { LookYaw = turn }, Step);
        }

        Assert.Equal("CLIMB IN", sim.JetPrompt.Text);
        sim.Step(Use, Step);
        Assert.Equal(JetStage.Mounting, sim.JetStage);
        RunUntil(sim, PlayerCommand.Idle, () => sim.JetStage == JetStage.Seated, 3f);
        Assert.True(Vector3.Distance(sim.Player.Eye, sim.JetPoint(GameSim.JetEye)) < 0.05f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("START THE ENGINES", sim.JetPrompt.Text);
        sim.Step(Use, Step);
        RunUntil(sim, PlayerCommand.Idle, () => sim.JetStage == JetStage.Rolling, 4f);
        return sim;
    }

    [Theory]
    [MemberData(nameof(Clearances))]
    public void PulledUpInTheGreen_ItIsAway_AndTheMissionIsDone(int clearance)
    {
        GameSim sim = AtTheThrottle(clearance);
        RunUntil(sim, Push, () => sim.JetWillFly);

        // The hand comes off the throttle first, and that is not held against anybody.
        Run(sim, PlayerCommand.Idle, 0.5f);
        Assert.Equal("PULL BACK", sim.JetPrompt.Text);
        sim.Step(Pull, Step);
        Assert.Equal(JetStage.Airborne, sim.JetStage);
        RunUntil(sim, PlayerCommand.Idle, () => sim.JetOver, 10f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.False(sim.PlayerDead);
        Assert.Equal(ObjectiveState.Done, sim.Mission.StateOf("jet"));
        Assert.True(sim.JetFoot.Y > 50f, $"It had only got to {sim.JetFoot.Y:0} m.");

        // It is still going, with the player in it, long after there is any level under it.
        Vector3 before = sim.Player.Position;
        Run(sim, PlayerCommand.Idle, 3f);
        Assert.True(Vector3.Distance(before, sim.Player.Position) > 200f);
        Assert.True(Vector3.Distance(sim.Player.Eye, sim.JetPoint(GameSim.JetEye)) < 0.05f);
    }

    /// <summary>Flat out from the first moment, how long there is from the green to the edge: a good while, and less at each clearance (D-688).</summary>
    [Fact]
    public void TheGreen_IsSecondsLong_AndShorterAtEachClearance()
    {
        float longer = float.MaxValue;
        float[] least = [2.2f, 1.6f, 1.1f];
        for (int clearance = 0; clearance < 3; clearance++)
        {
            GameSim sim = AtTheThrottle(clearance);
            RunUntil(sim, Push, () => sim.JetWillFly);
            float from = (float)sim.Seconds;
            RunUntil(sim, Push, () => sim.JetDeckLeft <= 0f);
            float green = (float)sim.Seconds - from;
            Assert.InRange(green, least[clearance], longer - 0.2f);
            longer = green;
        }
    }

    [Theory]
    [MemberData(nameof(Clearances))]
    public void PulledUpTooSoonOnce_ItDropsBack_AndCanStillBeFlown(int clearance)
    {
        GameSim sim = AtTheThrottle(clearance);

        // The worst moment to do it: as near the green as can be without being in it.
        RunUntil(sim, Push, () => sim.JetSpeed >= sim.JetFliesAt - 0.5f);
        float speed = sim.JetSpeed;
        sim.Step(Pull, Step);
        Assert.Equal(JetStage.Rolling, sim.JetStage);
        Assert.Equal("TOO SOON", sim.JetPrompt.Text);
        Assert.Contains(sim.Events, one => one.Kind == SimEventKind.JetTooSoon);
        Assert.True(sim.JetSpeed < speed);
        RunUntil(sim, Push, () => sim.JetWillFly);
        Assert.True(sim.JetDeckLeft > 0f);
        sim.Step(Pull, Step);
        Assert.Equal(JetStage.Airborne, sim.JetStage);
    }

    [Theory]
    [MemberData(nameof(Clearances))]
    public void JustOverTheEdge_PullingUpStillSavesIt_AndItNeverTouchesTheWater(int clearance)
    {
        GameSim sim = AtTheThrottle(clearance);
        RunUntil(sim, Push, () => sim.JetDeckLeft <= 0f);
        Run(sim, Push, 0.15f);
        Assert.Equal(JetStage.Rolling, sim.JetStage);
        sim.Step(Pull, Step);
        Assert.Equal(JetStage.Airborne, sim.JetStage);
        float lowest = float.MaxValue;
        RunUntil(sim, PlayerCommand.Idle, () =>
        {
            lowest = MathF.Min(lowest, sim.JetFoot.Y);
            return sim.JetOver;
        });
        Assert.InRange(lowest, JetBay.SeaY + 5f, -0.01f);
    }

    [Fact]
    public void NeverPulledUp_ItGoesInTheSea_AndThatIsTheMission()
    {
        GameSim sim = AtTheThrottle();
        RunUntil(sim, Push, () => sim.PlayerDead);
        Assert.Equal(JetStage.Ditched, sim.JetStage);
        Assert.Equal(DeathCauses.MissedTakeoff, sim.CauseOfDeath);
        Assert.NotEqual(ObjectiveState.Done, sim.Mission.StateOf("jet"));
        Vector3 before = sim.Player.Eye;
        Run(sim, Pull, 2f);
        Assert.Equal(JetStage.Ditched, sim.JetStage);
        Assert.True(Vector3.Distance(before, sim.Player.Eye) < 0.1f);
    }

    [Fact]
    public void TooSlowOffTheEdge_NoPullingWillSaveIt()
    {
        GameSim sim = AtTheThrottle();
        RunUntil(sim, Push, () => sim.JetSpeed >= 30f);

        // Kept there by a light hand on the throttle.
        for (int i = 0; i < 60 * 20 && sim.JetDeckLeft > 0f; i++)
        {
            sim.Step(sim.JetSpeed < 30f ? Push : PlayerCommand.Idle, Step);
        }

        RunUntil(sim, Pull, () => sim.PlayerDead, 6f);
        Assert.Equal(DeathCauses.MissedTakeoff, sim.CauseOfDeath);
    }

    [Fact]
    public void WhileItIsSlow_PullingBackIsTheBrake()
    {
        GameSim sim = AtTheThrottle();
        RunUntil(sim, Push, () => sim.JetSpeed >= 12f);
        RunUntil(sim, Pull, () => sim.JetSpeed <= 0f, 4f);
        Assert.Equal(JetStage.Rolling, sim.JetStage);
        Assert.DoesNotContain(sim.Events, one => one.Kind == SimEventKind.JetTooSoon);
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(-1f)]
    public void HardOver_ItStaysOnTheDeck(float way)
    {
        GameSim sim = AtTheThrottle();
        RunUntil(sim, Push with { Move = new Vector2(way, 1f) }, () => sim.JetDeckLeft <= 1f);
        JetDef def = sim.Level.Def.Mission!.Jet!;
        Assert.InRange(sim.JetFoot.X * way, def.SteersMetres - 0.5f, def.SteersMetres + 0.01f);
    }

    [Fact]
    public void FromTheSeat_ThePlayerLooksAbout_ButNotOutOfTheBack()
    {
        GameSim sim = AtTheThrottle();
        Run(sim, PlayerCommand.Idle with { LookYaw = 0.1f }, 2f);
        Assert.InRange(sim.Player.Yaw, 1f, 1.4f);
        Run(sim, PlayerCommand.Idle with { LookYaw = -0.1f }, 2f);
        Assert.InRange(sim.Player.Yaw, -1.4f, -1f);
    }

    [Fact]
    public void Jump_LiftsItToo_AndHeldFromBeforeTheGreenItDoesNot()
    {
        GameSim sim = AtTheThrottle();
        PlayerCommand held = Push with { Buttons = CommandButtons.Jump };
        RunUntil(sim, held, () => sim.JetSpeed >= sim.JetFliesAt + 1f);
        Assert.Equal(JetStage.Rolling, sim.JetStage);
        sim.Step(Push, Step);
        sim.Step(held, Step);
        Assert.Equal(JetStage.Airborne, sim.JetStage);
    }

    /// <summary>Somebody who has already failed can still fly away, and is told at the end of it: nobody is left standing beside it (R66).</summary>
    [Fact]
    public void WithSomethingFailed_ItStillFlies_AndTheMissionIsLost()
    {
        LevelDef built = JetBay.Build(out _);
        MissionDef mission = built.Mission! with { Objectives = [new ObjectiveDef("quiet", ObjectiveKind.Avoid, "Raise no alarm") { Rule = AvoidRule.Alarm }, .. built.Mission!.Objectives] };
        GameSim sim = Bays.NewSimAt(Level.Build(built with { Mission = mission }), JetBay.Bay, Difficulty.SecretAgent, new Vector3(-2.6f, 0f, JetBay.StandsAt + GameSim.JetEye.Z), -MathF.PI / 2f);
        sim.Step(PlayerCommand.Idle, Step);
        sim.Guards.RaiseAlarmAt(sim.Player.Position, sim.Player.Room, sim.Events);
        RunUntil(sim, PlayerCommand.Idle, () => sim.Mission.StateOf("quiet") == ObjectiveState.Failed, 2f);
        sim.Step(Use, Step);
        RunUntil(sim, PlayerCommand.Idle, () => sim.JetStage == JetStage.Seated, 3f);
        sim.Step(PlayerCommand.Idle, Step);
        sim.Step(Use, Step);
        RunUntil(sim, PlayerCommand.Idle, () => sim.JetStage == JetStage.Rolling, 4f);
        RunUntil(sim, Push, () => sim.JetWillFly);
        sim.Step(Pull, Step);
        RunUntil(sim, PlayerCommand.Idle, () => sim.Mission.Outcome != MissionOutcome.Playing, 15f);
        Assert.Equal(MissionOutcome.Failed, sim.Mission.Outcome);
    }

    [Fact]
    public void AmongOtherThingsLeftToDo_ItWaits()
    {
        LevelDef built = JetBay.Build(out _);
        MissionDef mission = built.Mission! with { Objectives = [new ObjectiveDef("first", ObjectiveKind.Reach, "Get to the bow") { Targets = ["nowhere"] }, .. built.Mission!.Objectives] };
        Level level = Level.Build(built with { Mission = mission });
        GameSim sim = Bays.NewSimAt(level, JetBay.Bay, Difficulty.SecretAgent, new Vector3(-2.6f, 0f, JetBay.StandsAt + GameSim.JetEye.Z), -MathF.PI / 2f);
        sim.Step(PlayerCommand.Idle, Step);
        sim.Step(Use, Step);
        Assert.Equal("NOT YET", sim.JetPrompt.Text);
        Assert.Equal(JetStage.Parked, sim.JetStage);
    }
}
