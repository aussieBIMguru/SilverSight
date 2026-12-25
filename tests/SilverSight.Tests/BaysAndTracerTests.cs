using System.Numerics;
using SilverSight.Engine.Rendering;
using SilverSight.Game;
using SilverSight.Game.Hud;
using SilverSight.Game.Rendering;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;

namespace SilverSight.Tests;

/// <summary>
/// The seam between the sim and what shows it (R10's review): the rules of the test bays, which used to sit
/// in the window's code; a round's streak, which used to be guessed from whichever bullet strike came next;
/// and what the HUD forgets when the sim under it is replaced.
/// </summary>
public sealed class BaysAndTracerTests
{
    private const float Step = 1f / 60f;

    [Theory]
    [InlineData("guards", -1, RigGuards.Garrison)]
    [InlineData("ambush", -1, RigGuards.Ambush)]
    [InlineData("ambush", 3, RigGuards.Ambush)]
    [InlineData("devices", -1, RigGuards.Wing)]
    [InlineData("range", -1, RigGuards.None)]
    [InlineData("range", 4, RigGuards.Garrison)]
    [InlineData(null, -1, RigGuards.None)]
    public void EachBay_HasItsOwnPeopleOnTheRig(string? bay, int maxGuards, RigGuards expected) =>
        Assert.Equal(expected, Bays.GuardsFor(bay, maxGuards));

    [Fact]
    public void ABay_StartsAtItsOwnPad_WithEveryWeapon_AndArmourWhereGuardsShoot()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig("ambush", RigTime.Day, -1, problems);
        Assert.Empty(problems);

        GameSim ambush = Bays.NewSim(level, "ambush", Difficulty.Find("agent"));
        Assert.Equal(level.FindPad("bay.ambush")!.Position, ambush.Player.Position);
        // Every weapon: the first seven, and since R35 the Krieg, the Opus Magnum and the silenced Krieg.
        Assert.Equal(SilverSight.Sim.Weapons.Arsenal.All.Count, ambush.Weapons.Slots.Count);
        Assert.Equal(10, ambush.Weapons.Slots.Count);
        Assert.Equal("agent", ambush.Difficulty.Name, ignoreCase: true);
        Assert.Equal(ambush.Difficulty.StartArmour, ambush.Vitals.Armour);

        // A bay about something else gives no armour; and one that doesn't exist starts at the usual place.
        GameSim range = Bays.NewSim(level, "range", Difficulty.SecretAgent);
        Assert.Equal(0f, range.Vitals.Armour);
        Assert.Equal(HalcyonRig.StartPad, Bays.StartPad(level, "nowhere", out bool found));
        Assert.False(found);
    }

    [Fact]
    public void SwappingDayForNightWhereYouStand_KeepsYourDifficultyAndYourGuns()
    {
        List<string> problems = [];
        Level level = Bays.BuildRig("guards", RigTime.Night, -1, problems);
        Vector3 standing = level.FindPad("bay.deck")!.Position;

        GameSim sim = Bays.NewSimAt(level, "guards", Difficulty.Find("covert"), standing, 1f);

        Assert.Equal(standing, sim.Player.Position);
        Assert.Equal("covert", sim.Difficulty.Name, ignoreCase: true);
        Assert.Equal(10, sim.Weapons.Slots.Count);
        Assert.Equal(sim.Difficulty.StartArmour, sim.Vitals.Armour);
    }

    [Fact]
    public void ADeath_IsTriedAgainOnAFreshPress_NotOnAButtonStillHeld()
    {
        Level level = GuardWorld.Hall(_ => { });
        GameSim sim = GuardWorld.Start(level, new Vector3(20f, 0f, 5f));
        Assert.False(Bays.ShouldRestart(sim, freshPress: true));

        sim.Explode(sim.Player.Position + Vector3.UnitY, 5f, 5000f);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.True(sim.PlayerDead);
        Assert.False(Bays.ShouldRestart(sim, freshPress: true), "not in the first moment: that would be an accident");

        GuardWorld.Run(sim, Bays.RestartAfterSeconds + 0.1f);
        Assert.False(Bays.ShouldRestart(sim, freshPress: false));
        Assert.True(Bays.ShouldRestart(sim, freshPress: true));
    }

    [Fact]
    public void EveryShot_ReportsItsOwnFlight_WhateverItHit()
    {
        // A wall twenty metres ahead to the east; nothing at all overhead in an open yard.
        LevelBuilder b = new("yard");
        b.Box("yard", 0f, 0f, 40f, 10f, 0f, 3f, GuardWorld.Look, r => r with { OpenSky = true, Ambient = GuardWorld.Lit });
        Level level = World.TestLevels.Built(b);
        GameSim sim = new(level, new Vector3(20f, 0f, 5f), -MathF.PI / 2f);
        GuardWorld.Run(sim, 0.8f);
        GuardWorld.Clear(sim);

        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        SimEvent atTheWall = Assert.Single(sim.Events, e => e.Kind == SimEventKind.Tracer);
        Assert.Equal(0, atTheWall.Detail);
        Assert.InRange(atTheWall.Amount, 19f, 21f);

        // Straight up: it hits nothing, and still there is exactly one streak, the length of the gun's range.
        GuardWorld.Run(sim, 0.5f);
        GuardWorld.Run(sim, 0.5f, new PlayerCommand(Vector2.Zero, 0f, 0.05f, CommandButtons.None));
        GuardWorld.Clear(sim);
        sim.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Fire }, Step);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.BulletHit);
        SimEvent intoTheSky = Assert.Single(sim.Events, e => e.Kind == SimEventKind.Tracer);
        Assert.Equal(GameSim.ShotRange, intoTheSky.Amount);
    }

    [Fact]
    public void AGuardsRound_LeavesAStreakThatEndsWhereItStopped()
    {
        Level level = GuardWorld.Hall(b => b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, GuardWorld.Soldier()));
        Vector3 feet = new(20f, 0f, 5f);
        GameSim sim = GuardWorld.Start(level, feet);
        Vector3 muzzle = new(10f, 1.1f, 5f);

        // One at the player, ten metres off; one past them into the far wall, thirty off.
        sim.Guards.Shots.Add(new GuardShot(0, muzzle, Vector3.UnitX, 5f, "wren9"));
        sim.Guards.Shots.Add(new GuardShot(0, muzzle + new Vector3(0f, 0f, 3f), Vector3.UnitX, 5f, "wren9"));
        sim.Step(PlayerCommand.Idle, Step);

        SimEvent[] tracers = [.. sim.Events.Where(e => e.Kind == SimEventKind.Tracer)];
        Assert.Equal(2, tracers.Length);
        Assert.All(tracers, tracer => Assert.Equal(1, tracer.Detail));
        Assert.InRange(tracers[0].Amount, 9f, 10.2f);
        Assert.InRange(tracers[1].Amount, 29.5f, 30.5f);
    }

    [Fact]
    public void AStreak_IsDrawnFromTheBarrelForYou_FromTheMuzzleForAGuard_AndNoFurtherThanTheRoundWent()
    {
        Vector3 eye = new(1f, 1.7f, 2f);
        SimEvent yours = new(SimEventKind.Tracer, -1, eye, 12f, Vector3.UnitX, Detail: 0);
        SimEvent his = new(SimEventKind.Tracer, 3, eye, 12f, Vector3.UnitX, Detail: 1);
        SimEvent missed = new(SimEventKind.Tracer, -1, eye, GameSim.ShotRange, Vector3.UnitX, Detail: 0);
        SimEvent pointBlank = new(SimEventKind.Tracer, -1, eye, 0.1f, Vector3.UnitX, Detail: 0);

        (Vector3 from, Vector3 to) = GamePresenter.TracerOf(yours);
        Assert.Equal(eye + Vector3.UnitX * 12f, to);
        Assert.NotEqual(eye, from);
        Assert.True(Vector3.Distance(from, eye) < 0.7f, "it starts at the barrel, a hand's reach from the eye");

        Assert.Equal((eye, eye + Vector3.UnitX * 12f), GamePresenter.TracerOf(his));
        Assert.True(Vector3.Distance(eye, GamePresenter.TracerOf(missed).To) < 100f, "a miss is drawn a long way, not four hundred metres");

        // Against a wall the streak can't start beyond where the round stopped.
        (Vector3 start, Vector3 end) = GamePresenter.TracerOf(pointBlank);
        Assert.True(start.X <= end.X + 1e-4f);

        // Straight up, where "to the right" has no meaning, it is still a number.
        (Vector3 up, _) = GamePresenter.TracerOf(yours with { Direction = Vector3.UnitY });
        Assert.False(float.IsNaN(up.X));
    }

    [Fact]
    public void WhenTheSimIsReplaced_TheHudForgetsTheOldOne()
    {
        Level level = GuardWorld.Hall(_ => { });
        GameSim sim = GuardWorld.Start(level, new Vector3(20f, 0f, 5f));
        HudDirector hud = new();
        hud.Say("alarm off");
        Assert.Equal("ALARM OFF", hud.Build(sim, Vector2.Zero, scoped: false).Message);

        hud.Reset();

        HudState after = hud.Build(sim, Vector2.Zero, scoped: false);
        Assert.Null(after.Message);
        Assert.Null(after.Subtitle);
        Assert.Equal(0f, after.HitFlash);
    }

    [Fact]
    public void TheEngine_KnowsNothingOfTheSimOrTheGame()
    {
        string?[] references = [.. typeof(LineBatch).Assembly.GetReferencedAssemblies().Select(name => name.Name)];

        Assert.DoesNotContain("SilverSight.Sim", references);
        Assert.DoesNotContain("SilverSight.Game", references);
    }
}
