using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Weapons;

/// <summary>Act Three's katana, throwing stars and pulse disc (R62).</summary>
public sealed class ActThreeBladeTests
{
    private static readonly PlayerCommand Fire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
    private static readonly PlayerCommand Aim = PlayerCommand.Idle with { Buttons = CommandButtons.Aim };

    private static GameSim With(WeaponDefinition weapon, Level level, float x = 14f)
    {
        GameSim sim = new(level, new Vector3(x, 0f, 5f), MathF.PI / 2f, loadout: [weapon], guardTuning: Quiet);
        sim.Guards.Frozen = true;
        Run(sim, 1f);
        Clear(sim);
        return sim;
    }

    /// <summary>A guard so many metres west of the player, facing him, who has or has not spotted him.</summary>
    private static GameSim Facing(WeaponDefinition weapon, float metres, bool knows)
    {
        GameSim sim = With(weapon, Hall(b => b.Guard("g", "hall", new Vector3(14f - metres, 0f, 5f), -90f, Soldier())));
        sim.Guards.All[0].HasSpotted = knows;
        return sim;
    }

    [Fact]
    public void ATap_Slashes_AndAHold_CutsHeavily()
    {
        GameSim tapped = Facing(Arsenal.Katana, 1.5f, knows: true);
        tapped.Step(Fire, Step);
        Run(tapped, 1.2f);
        Assert.Equal(Figures.FullHealth - Arsenal.Katana.Damage, Body(tapped, 0).Health, 2);

        GameSim held = Facing(Arsenal.Katana, 1.5f, knows: true);
        Run(held, 1.2f, Fire);
        Assert.True(Body(held, 0).IsDown);
        Assert.Equal(1, held.Events.Count(one => one.Kind == SimEventKind.MeleeSwing));
    }

    [Fact]
    public void WhoeverDoesNotKnow_DiesOfOneSlash_AndNoNoiseIsMade()
    {
        GameSim sim = Facing(Arsenal.Katana, 1.8f, knows: false);
        sim.Step(Fire, Step);
        Run(sim, 0.6f);
        Assert.True(Body(sim, 0).IsDown);
        Assert.False(Body(sim, 0).KnockedOut);
        Assert.DoesNotContain(sim.Events, one => one.Kind == SimEventKind.ShotFired);
    }

    [Fact]
    public void TheKatana_ReachesFurtherThanTheKnife_AndIsNeverThrown()
    {
        GameSim knife = Facing(Arsenal.Knife, 1.7f, knows: false), katana = Facing(Arsenal.Katana, 1.7f, knows: false);
        foreach (GameSim sim in new[] { knife, katana })
        {
            sim.Step(Fire, Step);
            Run(sim, 0.6f);
        }

        Assert.False(Body(knife, 0).IsDown);
        Assert.True(Body(katana, 0).IsDown);

        katana.Step(Aim with { Buttons = CommandButtons.Aim | CommandButtons.Fire }, Step);
        Run(katana, 1f, Aim);
        Assert.Empty(katana.Thrown);
        Assert.Equal(1, katana.Weapons.Current!.Magazine);
    }

    [Fact]
    public void Aim_PutsItUpToBlock_AndLeavesTheViewAlone()
    {
        GameSim sim = With(Arsenal.Katana, Hall(_ => { }));
        float view = sim.Aim.FieldOfViewDegrees;
        Run(sim, 0.5f, Aim);
        Assert.True(sim.Weapons.Blocking);
        Assert.Equal(view, sim.Aim.FieldOfViewDegrees, 2);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.False(sim.Weapons.Blocking);
    }

    [Fact]
    public void AStar_LeavesFromTheHip_AndIsPickedUpAgain()
    {
        GameSim sim = Facing(Arsenal.ThrowingStar, 5f, knows: false);
        int had = sim.Weapons.Current!.Magazine;
        sim.Step(Fire, Step);
        Assert.Equal(had - 1, sim.Weapons.Current!.Magazine);
        Assert.True(RunUntil(sim, () => Body(sim, 0).IsDown, 1f) > 0f);

        Assert.True(RunUntil(sim, () => sim.Thrown.Count == 0, 4f, PlayerCommand.Idle with { Move = Vector2.UnitY }) > 0f);
        Assert.Equal(had, sim.Weapons.Current!.Magazine);
        Assert.Single(sim.Weapons.Slots);
    }

    /// <summary>Gavin, 1 Jan 2027: "should have more range and speed, and is a stealth weapon".</summary>
    [Fact]
    public void AStar_GoesTrueAcrossALongRoom_AndNobodyBesideHimHears()
    {
        Level level = Hall(b =>
        {
            b.Guard("g", "hall", new Vector3(5f, 0f, 5f), 90f, Soldier());
            b.Guard("friend", "hall", new Vector3(3f, 0f, 9f), 90f, Soldier());
        });
        GameSim sim = With(Arsenal.ThrowingStar, level, x: 33f);
        sim.Guards.Frozen = false;
        sim.Step(Fire, Step);
        Assert.True(RunUntil(sim, () => Body(sim, 0).IsDown, 0.8f) > 0f, $"It came down at {sim.Thrown[0].Position}.");
        Assert.Equal(0f, sim.Guards.All[1].Notice);
        Assert.Equal(GuardMind.Post, sim.Guards.All[1].Mind);
    }

    [Fact]
    public void ThreeTaps_AreThreeDifferentSlashes()
    {
        GameSim sim = With(Arsenal.Katana, Hall(_ => { }));
        List<int> swings = [];
        for (int i = 0; i < 4; i++)
        {
            sim.Step(Fire, Step);
            Run(sim, 0.8f);
            swings.Add(sim.Weapons.Swing);
        }

        Assert.Equal([0, 1, 2, 0], swings);
    }

    [Fact]
    public void AStar_IsLighterThanAKnife_OnSomebodyWhoKnows()
    {
        GameSim sim = Facing(Arsenal.ThrowingStar, 5f, knows: true);
        sim.Step(Fire, Step);
        Run(sim, 1f);
        Assert.Equal(Figures.FullHealth - Arsenal.ThrowingStar.ThrownDamage, Body(sim, 0).Health, 2);
    }

    [Fact]
    public void APulse_StopsACameraAndAMicrophone_ForItsSeconds_AndHurtsNobody()
    {
        GameSim sim = With(Arsenal.PulseDisc, Hall(b =>
        {
            b.Device(new DeviceDef { Id = "near", Room = "hall", Position = new Vector3(4f, 3f, 0.2f), Kind = DeviceKind.Camera });
            b.Device(new DeviceDef { Id = "mic", Room = "hall", Position = new Vector3(4f, 3f, 5f), Kind = DeviceKind.Microphone });
            b.Device(new DeviceDef { Id = "far", Room = "hall", Position = new Vector3(38f, 3f, 0.2f), Kind = DeviceKind.Camera });
            b.Guard("g", "hall", new Vector3(8f, 0f, 8f), -90f, Soldier());
        }));
        sim.Step(Fire, Step);
        Assert.True(RunUntil(sim, () => sim.Events.Any(one => one.Kind == SimEventKind.BurstWentOff), 3f) > 0f);
        Vector3 wentOff = sim.Events.First(one => one.Kind == SimEventKind.BurstWentOff).Position;
        DeviceState[] wanted = [DeviceState.Jammed, DeviceState.Jammed, DeviceState.Working];
        Assert.True(wanted.SequenceEqual(sim.Devices.Status.Select(one => one.State)), $"it went off at {wentOff}");
        Run(sim, GameSim.PulseSeconds - 0.3f);
        Assert.Equal(DeviceState.Jammed, sim.Devices.Status[0].State);
        Run(sim, 0.5f);
        Assert.All(sim.Devices.Status, one => Assert.Equal(DeviceState.Working, one.State));
        Assert.Equal(Figures.FullHealth, Body(sim, 0).Health);
    }

    [Fact]
    public void APulse_StopsADroneGun_AndItBeginsAgainFromItsWarning()
    {
        DroneGunDef def = new("gun", "hall", new Vector3(0.6f, 1.5f, 5f)) { RestYawDegrees = -90f, HiddenBy = new Vector3(-0.8f, 0f, 0f), Damage = 0.01f };
        GameSim sim = new(Hall(b => b.Mission = new MissionDef("Range") { DroneGuns = [def] }), new Vector3(12f, 0f, 5f), MathF.PI / 2f, loadout: [Arsenal.PulseDisc], guardTuning: Quiet);
        Assert.True(RunUntil(sim, () => sim.DroneGuns[0].Shots > 0, 6f) > 0f);
        sim.Step(Fire, Step);
        Assert.True(RunUntil(sim, () => sim.DroneGuns[0].PulsedLeft > 0f, 4f) > 0f, "the disc never reached it");
        int shots = sim.DroneGuns[0].Shots;
        Run(sim, GameSim.PulseSeconds - 0.5f);
        Assert.Equal((shots, DroneGunStage.Watching), (sim.DroneGuns[0].Shots, sim.DroneGuns[0].Stage));
        Clear(sim);
        Assert.True(RunUntil(sim, () => sim.DroneGuns[0].Shots > shots, 4f) > 0f);
        Assert.Contains(sim.Events, one => one.Kind == SimEventKind.DroneGunSpins);
    }
}
