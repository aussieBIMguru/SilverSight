using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Actors;

/// <summary>What R41 lets a level say about one guard: how much he takes, that he never gives in, and from which clearance he is there; and a storm that is only weather.</summary>
public sealed class EliteTests
{
    private static readonly Vector3 At = new(5f, 0f, 5f);

    private static GameSim With(GuardDef guard, Difficulty? difficulty = null) =>
        Start(Hall(b => b.Guard("g", "hall", At, -90f, guard)), new Vector3(39f, 0f, 9f), difficulty: difficulty);

    [Fact]
    public void AnEliteMan_TakesHalfAsMuchAgain()
    {
        float plain = Body(With(new GuardDef()), 0).Health, elite = Body(With(new GuardDef() with { Health = 1.5f }), 0).Health;
        Assert.Equal(plain * 1.5f, elite, 2);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void WithAGunOnHim_HePutsHisHandsUp_UnlessHeNeverYields(bool neverYields, bool handsUp)
    {
        GameSim sim = With(new GuardDef() with { NeverYields = neverYields });
        StepGuards(sim, PlayerAt(sim, new Vector3(2f, 0f, 5f), -90f, gunUp: true, aimAt: At + Vector3.UnitY * 1.2f), 1f);
        Assert.Equal(handsUp, sim.Guards.All[0].Mind == GuardMind.HandsUp);
        Assert.Equal(!handsUp, sim.Guards.All[0].Armed);
    }

    [Theory]
    [InlineData("agent", "agent", true)]
    [InlineData("secret", "agent", false)]
    [InlineData("secret", "secret", true)]
    [InlineData("secret", "covert", true)]
    [InlineData("covert", "secret", false)]
    [InlineData("covert", "covert", true)]
    public void AManIsThere_FromHisClearanceUp(string from, string playedOn, bool there)
    {
        GameSim sim = With(new GuardDef() with { From = from }, Difficulty.Find(playedOn));
        Assert.Equal(there, !Body(sim, 0).Absent);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AShotHeard_IsSaidOnScreen_OnlyWhereTheStormIsTheMission(bool tells)
    {
        Level level = Level.Build(Hall(b => b.Guard("g", "hall", At, -90f, new GuardDef())).Def with { Storm = new StormDef { TellsOfShots = tells } });
        GameSim sim = new(level, new Vector3(17f, 0f, 8f), 0f, loadout: [Arsenal.Krieg], guardTuning: Quiet);
        Run(sim, 1f);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Run(sim, 0.2f);
        Assert.True(sim.ShotsHeard > 0);
        Assert.Equal(tells, sim.Messages.Contains(GameSim.ShotHeardMessage));
    }
}
