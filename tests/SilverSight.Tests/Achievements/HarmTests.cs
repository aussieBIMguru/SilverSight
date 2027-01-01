using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Achievements;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Achievements;

/// <summary>What put somebody down is known and kept (R68), for everything the player can do it with, and is nobody's where it was not the player.</summary>
public sealed class HarmTests
{
    private const string Pistol = "halden_s";

    /// <summary>One man with his back to the player, this far in front of them.</summary>
    private static GameSim Behind(float metres, string weapon)
    {
        Level level = Hall(b => b.Guard("man", "hall", new Vector3(20f, 0f, 5f), -90f, Soldier()));
        GameSim sim = Start(level, new Vector3(20f - metres, 0f, 5f), yawDegrees: -90f, gunAway: false);
        sim.Guards.Frozen = true;
        TakeInHand(sim, weapon);
        return sim;
    }

    private static Harm After(GameSim sim, CommandButtons press, float seconds = 1.5f)
    {
        sim.Step(PlayerCommand.Idle with { Buttons = press }, Step);
        Assert.True(RunUntil(sim, () => Body(sim, 0).IsDown, seconds) >= 0f, "he is still up");
        return sim.Figures.DownBy(0);
    }

    [Fact]
    public void ARound_IsTheGuns()
    {
        GameSim sim = Behind(4f, Pistol);
        Harm harm = default;
        for (int i = 0; i < 12 && !Body(sim, 0).IsDown; i++)
        {
            sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
            Run(sim, 0.5f);
            harm = sim.Figures.DownBy(0);
        }

        Assert.Equal(new Harm(HarmKind.Gun, Pistol), harm);
        Assert.True(harm.ByPlayer);
    }

    [Fact]
    public void ABlow_IsABlow_AndABladeIsABlade()
    {
        Assert.Equal(HarmKind.Blow, After(Behind(1f, Pistol),CommandButtons.Melee).Kind);
        Harm blade = After(Behind(1f, "knife"), CommandButtons.Melee);
        Assert.True(blade is { Kind: HarmKind.Slash, ByBlade: true, ByPlayer: true }, blade.ToString());
    }

    [Fact]
    public void AThrownBlade_IsKnownFromOneInTheHand()
    {
        GameSim sim = Behind(4f, "knife");
        Run(sim, 0.4f, PlayerCommand.Idle with { Buttons = CommandButtons.Aim });
        Harm harm = After(sim, CommandButtons.Aim | CommandButtons.Fire);
        Assert.True(harm is { Kind: HarmKind.ThrownBlade, With: "knife", ByBlade: true }, harm.ToString());
    }

    [Fact]
    public void WhoeverADartPutsToSleep_IsThePlayersDoing_ThoughItComesLater()
    {
        GameSim sim = Behind(4f, "lullaby");
        Harm harm = After(sim, CommandButtons.Fire, seconds: 12f);
        Assert.True(Body(sim, 0).KnockedOut);
        Assert.True(harm.ByPlayer);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AGrenade_IsWhoseverItWas(bool byGuard)
    {
        Level level = Hall(b =>
        {
            b.Guard("one", "hall", new Vector3(20f, 0f, 4.4f), -90f, Soldier());
            b.Guard("two", "hall", new Vector3(20f, 0f, 5.6f), -90f, Soldier());
        });
        GameSim sim = Start(level, new Vector3(2f, 0f, 5f));
        sim.Guards.Frozen = true;
        sim.AddGrenade(new Vector3(20f, 0.3f, 5f), Vector3.Zero, 0.2f, byGuard);
        Assert.True(RunUntil(sim, () => Body(sim, 0).IsDown && Body(sim, 1).IsDown, 2f) >= 0f);
        Harm one = sim.Figures.DownBy(0), two = sim.Figures.DownBy(1);
        Assert.Equal(one, two);
        Assert.Equal(!byGuard, one.BlownUpBy("grenade"));
        Assert.Equal(!byGuard, one.ByPlayer);
    }

    [Fact]
    public void WhatThePlaceDoes_IsNobodys()
    {
        GameSim sim = Behind(4f, Pistol);
        sim.Figures.Hurt(0, 1000f, sim.Seconds, sim.Events);
        Assert.False(sim.Figures.DownBy(0).ByPlayer);
    }

    [Fact]
    public void ALevelWithNoMission_HasNothingToEarn()
    {
        GameSim sim = Behind(1f, Pistol);
        sim.KillPlayer("FELL", Vector3.UnitY, DeathCauses.Fall);
        Run(sim, 0.1f);
        Assert.Empty(sim.Feats.Earned);
    }
}
