using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Gear;

/// <summary>Terminals, the safe and planting (R8 P0 to P2).</summary>
public sealed class GadgetTests
{
    private static readonly PlayerCommand HoldUse = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
    private static readonly Vector3 OnTheWall = new(6f, 1.2f, 0.05f);
    private static readonly Vector3 Standing = new(6f, 0f, 1.2f);

    /// <summary>One press of a button, or one push of the stick: a step with it, then a step without.</summary>
    private static void Tap(GameSim sim, PlayerCommand command)
    {
        sim.Step(command, Step);
        sim.Step(PlayerCommand.Idle, Step);
    }

    /// <summary>
    /// Two rooms with a locked door between; a terminal on the west room's north wall with the player at it;
    /// a camera and a guard in the east room.
    /// </summary>
    private static GameSim AtATerminal(Action<LevelBuilder>? extras = null, bool gunAway = true)
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal", Locked: true), b =>
        {
            b.Device(new DeviceDef
            {
                Id = "terminal", Room = "west", Position = OnTheWall, Kind = DeviceKind.Terminal, Links = ["cam"],
                Menu =
                [
                    new TerminalEntry("CAMERA", TerminalAction.WatchCamera, Target: "cam"),
                    new TerminalEntry("DOOR", TerminalAction.UnlockDoor, Door: new Vector2(12.15f, 5f)),
                    new TerminalEntry("POWER", TerminalAction.SwitchPower),
                    new TerminalEntry("ALARM", TerminalAction.StopAlarm),
                    new TerminalEntry("FILES", TerminalAction.CopyFiles, Target: "site.plans", Seconds: 3f),
                ],
            });
            b.Device(new DeviceDef { Id = "cam", Room = "east", Position = new Vector3(24.1f, 3f, 5f), Kind = DeviceKind.Camera, YawDegrees = 90f, SweepDegrees = 0f });
            b.Guard("g", "east", new Vector3(18f, 0f, 5f), -90f, Soldier());
            b.Button("alarm", "east", new Vector3(24.27f, 1.3f, 8f), ButtonAction.Alarm, "button_hurt");
            extras?.Invoke(b);
        });
        GameSim sim = Start(level, Standing, yawDegrees: 0f, gunAway: gunAway);
        Run(sim, Devices.SitSeconds + 0.1f, HoldUse);
        sim.Step(PlayerCommand.Idle, Step);
        return sim;
    }

    /// <summary>A guard's round into the player's chest from the east: enough to hurt, and to throw them out of a screen.</summary>
    private static void ShootThePlayer(GameSim sim) =>
        sim.Guards.Shots.Add(new GuardShot(0, Standing + new Vector3(3f, 1.1f, 0f), -Vector3.UnitX, 5f, "wren9"));

    [Fact]
    public void ThrownOutOfATerminal_WhatYouWereHolding_DoesNothingUntilYouLetGo()
    {
        // Copying files with the trigger held, gun in hand, when a round arrives.
        GameSim firing = AtATerminal(gunAway: false);
        PlayerCommand holdFire = PlayerCommand.Idle with { Buttons = CommandButtons.Fire };
        Tap(firing, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None));
        Run(firing, 0.5f, holdFire);
        Clear(firing);
        ShootThePlayer(firing);
        Run(firing, 0.5f, holdFire);

        Assert.Equal(ScreenMode.None, firing.Devices.Mode);
        Assert.DoesNotContain(firing.Events, e => e.Kind == SimEventKind.ShotFired);

        // Let go and pull it again: now it is a shot.
        firing.Step(PlayerCommand.Idle, Step);
        Run(firing, 0.2f, holdFire);
        Assert.Contains(firing.Events, e => e.Kind == SimEventKind.ShotFired);

        // The same with Use held: you are not sat straight back down.
        GameSim using_ = AtATerminal();
        Tap(using_, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None));
        Run(using_, 0.5f, HoldUse);
        ShootThePlayer(using_);
        Run(using_, 1f, HoldUse);
        Assert.Equal(ScreenMode.None, using_.Devices.Mode);
    }

    [Fact]
    public void AHalfFinishedCopy_IsStillHalfFinished_WhenYouGetUpAndComeBack()
    {
        GameSim sim = AtATerminal();
        PlayerCommand up = new(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None);
        Tap(sim, up);
        Run(sim, 1.5f, HoldUse);
        Assert.InRange(sim.Devices.Status[0].Copy, 0.45f, 0.55f);

        // Up, a moment away from it, and down again.
        sim.Step(PlayerCommand.Idle, Step);
        Tap(sim, PlayerCommand.Idle with { Buttons = CommandButtons.Jump });
        Assert.Equal(ScreenMode.None, sim.Devices.Mode);
        Run(sim, 0.5f);
        Run(sim, Devices.SitSeconds + 0.1f, HoldUse);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(ScreenMode.Terminal, sim.Devices.Mode);
        Assert.InRange(sim.Devices.Status[0].Copy, 0.45f, 0.55f);

        // The other half is all it needs.
        Tap(sim, up);
        Run(sim, 1.7f, HoldUse);
        Assert.Equal(["site.plans"], sim.Devices.Quest);
    }

    [Fact]
    public void SittingDownAtATerminal_TakesTheControls_AndGettingUpGivesThemBack()
    {
        GameSim sim = AtATerminal();
        Assert.Equal(ScreenMode.Terminal, sim.Devices.Mode);
        Assert.Equal(0, sim.Devices.Selected);
        Assert.Equal(UsePrompt.None, sim.Devices.Prompt);

        // Forward and back move up and down the menu, not the body; firing chooses, it doesn't shoot.
        Vector3 at = sim.Player.Position;
        Tap(sim, new PlayerCommand(new Vector2(0f, -1f), 0f, 0f, CommandButtons.None));
        Assert.Equal(1, sim.Devices.Selected);
        Tap(sim, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None));
        Tap(sim, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None));
        Assert.Equal(4, sim.Devices.Selected);
        Assert.Equal(at, sim.Player.Position);

        Tap(sim, PlayerCommand.Idle with { Buttons = CommandButtons.Jump });
        Assert.Equal(ScreenMode.None, sim.Devices.Mode);
        Run(sim, 0.5f, new PlayerCommand(new Vector2(0f, -1f), 0f, 0f, CommandButtons.None));
        Assert.NotEqual(at, sim.Player.Position);
    }

    [Fact]
    public void ATerminalsMenu_WatchesACamera_OpensADoor_SwitchesPower_AndStopsTheAlarm()
    {
        GameSim sim = AtATerminal();
        PlayerCommand choose = PlayerCommand.Idle with { Buttons = CommandButtons.Use };
        PlayerCommand down = new(new Vector2(0f, -1f), 0f, 0f, CommandButtons.None);

        // The camera in the next room has the guard in its view.
        Tap(sim, choose);
        Assert.Equal("CAMERA: ONE MAN", sim.Devices.ScreenNote);

        Tap(sim, down);
        Tap(sim, choose);
        Assert.Equal("DOOR UNLOCKED", sim.Devices.ScreenNote);
        Assert.False(sim.State.DoorLocked[0]);

        Tap(sim, down);
        Tap(sim, choose);
        Assert.Equal("POWER OFF", sim.Devices.ScreenNote);
        Assert.Equal(DeviceState.Off, sim.Devices.Status[1].State);
        Tap(sim, choose);
        Assert.Equal(DeviceState.Working, sim.Devices.Status[1].State);

        Tap(sim, down);
        sim.Guards.RaiseAlarm(0, sim.Events);
        Tap(sim, choose);
        Assert.Equal("ALARM STOPPED", sim.Devices.ScreenNote);
        Assert.False(sim.Guards.AlarmOn);
    }

    [Fact]
    public void CopyingFiles_TakesItsTimeAtTheScreen_AndKeepsItsPlaceIfYouLetGo()
    {
        GameSim sim = AtATerminal();
        Tap(sim, new PlayerCommand(new Vector2(0f, 1f), 0f, 0f, CommandButtons.None));
        Assert.Equal(4, sim.Devices.Selected);

        Run(sim, 1.5f, HoldUse);
        Assert.Empty(sim.Devices.Quest);
        Run(sim, 0.5f);
        Run(sim, 1.6f, HoldUse);

        Assert.Equal(["site.plans"], sim.Devices.Quest);
        Assert.Equal("FILES COPIED", sim.Devices.ScreenNote);
        Assert.Contains("TAKEN: PLANS", sim.Messages);
    }

    [Fact]
    public void AnyHit_ThrowsYouOutOfATerminal_AndSoDoesCuttingItsPower()
    {
        GameSim hit = AtATerminal();
        hit.Guards.Shots.Add(new GuardShot(0, Standing + new Vector3(3f, 1.1f, 0f), -Vector3.UnitX, 5f, "wren9"));
        hit.Step(PlayerCommand.Idle, Step);
        Assert.True(hit.Vitals.Health < 100f);
        Assert.Equal(ScreenMode.None, hit.Devices.Mode);

        GameSim blast = AtATerminal();
        blast.Explode(OnTheWall + new Vector3(4f, 0f, 3f), 6f, 10f);
        Assert.Equal(ScreenMode.None, blast.Devices.Mode);
        Assert.Equal(DeviceState.Broken, blast.Devices.Status[0].State);
    }

    [Fact]
    public void AGuardWhoSeesYouAtATerminal_KnowsWhatYouAre()
    {
        GameSim sim = AtATerminal(b => b.Guard("watcher", "west", new Vector3(6f, 0f, 9f), 0f, Soldier()));

        // Ten metres behind you, looking your way: an ordinary sighting would take most of a second.
        Run(sim, 0.15f);

        Assert.True(sim.Guards.All[1].HasSpotted);
    }

    /// <summary>A safe on the wall with the player sat at it. Its numbers are 10, 30, 20.</summary>
    private static GameSim AtASafe(bool sit = true, Action<LevelBuilder>? extras = null, string? wire = null)
    {
        Level level = Hall(b =>
        {
            b.Device(new DeviceDef
            {
                Id = "safe", Room = "hall", Position = OnTheWall, Kind = DeviceKind.Safe, Combination = [10, 30, 20], Key = "safe.code", Holds = "night.ledger", AlarmWire = wire,
            });
            extras?.Invoke(b);
        });
        GameSim sim = Start(level, Standing, yawDegrees: 0f);
        if (sit)
        {
            Run(sim, Devices.SitSeconds + 0.1f, HoldUse);
            sim.Step(PlayerCommand.Idle, Step);
        }

        return sim;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AWiredSafe_RingsTheAlarmWhenItOpens_UnlessItsBoxWasDealtWithFirst(bool cutFirst)
    {
        // BARRACKS (Gavin, 23 Dec 2026): the commandant's safe raises the alarm "only if you miss the wire".
        Vector3 box = new(30f, 1.4f, 0.03f);
        GameSim sim = AtASafe(sit: false, b => b.Device(new DeviceDef { Id = "wire", Room = "hall", Position = box, Kind = DeviceKind.BreakerBox }), wire: "wire");
        if (cutFirst)
        {
            Assert.True(sim.Devices.OnBulletHit(box, sim.Events, sim.Messages));
        }

        Run(sim, Devices.SitSeconds + 0.1f, HoldUse);
        sim.Step(PlayerCommand.Idle, Step);
        TurnTo(sim, 10);
        TurnTo(sim, 30);
        TurnTo(sim, 20);

        Assert.True(sim.Devices.Status[0].Opened);
        Assert.Equal(["night.ledger"], sim.Devices.Quest);
        Assert.Equal(!cutFirst, sim.Guards.AlarmOn);
        Assert.Equal(!cutFirst, sim.Messages.Contains("THE SAFE WAS WIRED"));
    }

    /// <summary>Turns the dial steadily to a mark and rests there.</summary>
    private static void TurnTo(GameSim sim, int mark, float rest = 0.5f)
    {
        // Eight marks a second: slow enough to hear each one.
        float perStep = 8f / Devices.DialMarksPerRadian * Step;
        for (int i = 0; i < 600 && MathF.Abs(MathF.IEEERemainder(sim.Devices.Dial - mark, Devices.DialMarks)) > 0.12f; i++)
        {
            float off = MathF.IEEERemainder(mark - sim.Devices.Dial, Devices.DialMarks);
            sim.Step(new PlayerCommand(Vector2.Zero, -MathF.Sign(off) * MathF.Min(perStep, MathF.Abs(off) / Devices.DialMarksPerRadian), 0f, CommandButtons.None), Step);
        }

        Run(sim, rest);
    }

    [Fact]
    public void TheSafe_OpensToThreeNumbersFoundByEar_EachSetByStoppingOnItsClick()
    {
        GameSim sim = AtASafe();
        Assert.Equal(ScreenMode.Safe, sim.Devices.Mode);
        Clear(sim);

        TurnTo(sim, 10);
        Assert.Equal(1, sim.Devices.DialStage);

        // A tick for every mark passed, and exactly one heavier click: on the number.
        Assert.InRange(sim.Events.Count(e => e.Kind == SimEventKind.SafeTick), 9, 12);
        Assert.Single(sim.Events, e => e.Kind == SimEventKind.SafeTick && e.Detail == 1);

        TurnTo(sim, 30);
        Assert.Equal(2, sim.Devices.DialStage);
        TurnTo(sim, 20);

        Assert.True(sim.Devices.Status[0].Opened);
        Assert.Equal(ScreenMode.None, sim.Devices.Mode);
        Assert.Equal(["night.ledger"], sim.Devices.Quest);
        Assert.Contains("SAFE OPEN", sim.Messages);
    }

    [Fact]
    public void SpinningPastANumber_DoesNotSetIt_AndRestingOnTheWrongOneDoesNothing()
    {
        GameSim sim = AtASafe();

        // Straight through 10 without stopping, on to 16, and rest there.
        TurnTo(sim, 16, rest: 1f);

        Assert.Equal(0, sim.Devices.DialStage);
    }

    [Fact]
    public void WhatYouHaveSetOnTheSafe_IsKept_IfYouGetUpAndComeBack()
    {
        GameSim sim = AtASafe();
        TurnTo(sim, 10);
        Tap(sim, PlayerCommand.Idle with { Buttons = CommandButtons.Crouch });
        Assert.Equal(ScreenMode.None, sim.Devices.Mode);
        Run(sim, 1f);

        Run(sim, Devices.SitSeconds + 0.1f, HoldUse);
        sim.Step(PlayerCommand.Idle, Step);

        Assert.Equal(ScreenMode.Safe, sim.Devices.Mode);
        Assert.Equal(1, sim.Devices.DialStage);
    }

    [Fact]
    public void WithTheCombinationInHand_TheSafeOpensAtOnce()
    {
        GameSim sim = AtASafe(sit: false);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("CRACK SAFE", sim.Devices.Prompt.Text);

        sim.Devices.Give(ItemKind.Code, key: "safe.code");
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("OPEN SAFE", sim.Devices.Prompt.Text);
        Run(sim, Devices.KeySeconds + 0.1f, HoldUse);

        Assert.True(sim.Devices.Status[0].Opened);
        Assert.Equal(ScreenMode.None, sim.Devices.Mode);
        Assert.Contains("night.ledger", sim.Devices.Quest);
    }

    /// <summary>A plant spot on the wall with the player at it.</summary>
    private static GameSim AtASpot(ItemKind plant, float fuse = 2f, Action<LevelBuilder>? extras = null)
    {
        Level level = Hall(b =>
        {
            b.Device(new DeviceDef { Id = "spot", Room = "hall", Position = OnTheWall, Kind = DeviceKind.PlantSpot, Plant = plant, FuseSeconds = fuse, Holds = "copied.files" });
            extras?.Invoke(b);
        });
        return Start(level, Standing, yawDegrees: 0f);
    }

    [Theory]
    [InlineData(ItemKind.Bug, "BUG")]
    [InlineData(ItemKind.Tracker, "TRACKER")]
    public void ABugOrATracker_GoesOnItsMarkedSpot_IfYouHaveOne(ItemKind kind, string name)
    {
        GameSim sim = AtASpot(kind);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal(new UsePrompt("NEEDS " + name, 0f, false), sim.Devices.Prompt);

        sim.Devices.Give(kind);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("PLANT " + name, sim.Devices.Prompt.Text);
        Run(sim, Devices.PlantSeconds - 0.2f, HoldUse);
        Assert.False(sim.Devices.Status[0].Planted);
        Run(sim, 0.3f, HoldUse);

        Assert.True(sim.Devices.Status[0].Planted);
        Assert.Equal(1, kind == ItemKind.Bug ? sim.Devices.BugsPlanted : sim.Devices.TrackersPlanted);
        Assert.Equal(0, sim.Devices.Bugs + sim.Devices.Trackers);
        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.GadgetPlanted && e.Detail == (int)kind);
        Assert.Contains(name + " PLANTED", sim.Messages);
    }

    [Fact]
    public void BeingSeenPlantingSomething_GivesYouAway()
    {
        GameSim sim = AtASpot(ItemKind.Bug, extras: b => b.Guard("watcher", "hall", new Vector3(6f, 0f, 9.5f), 0f, Soldier()));
        sim.Devices.Give(ItemKind.Bug);

        Run(sim, 0.2f, HoldUse);

        Assert.True(sim.Guards.All[0].HasSpotted);
    }

    [Fact]
    public void TheCopier_RunsByItself_AndMustBeCollected()
    {
        GameSim sim = AtASpot(ItemKind.Copier);
        sim.Devices.Give(ItemKind.Copier);
        Run(sim, Devices.PlantSeconds + 0.1f, HoldUse);
        Assert.False(sim.Devices.HasCopier);
        sim.Step(PlayerCommand.Idle, Step);
        Assert.Equal("COPYING", sim.Devices.Prompt.Text);
        Assert.False(sim.Devices.Prompt.Possible);

        // Walk off and come back: it gets on with it.
        Run(sim, Devices.CopierSeconds + 0.5f);
        Assert.True(sim.Devices.Status[0].Ready);
        Assert.Contains("COPY FINISHED", sim.Messages);
        Assert.Empty(sim.Devices.Quest);

        Run(sim, Devices.KeySeconds + 0.1f, HoldUse);
        Assert.True(sim.Devices.HasCopier);
        Assert.Equal(["copied.files"], sim.Devices.Quest);
    }

    [Fact]
    public void ACharge_GoesOffOnItsFuse_OrWaitsForTheDetonator()
    {
        GameSim fused = AtASpot(ItemKind.Charge, fuse: 2f);
        fused.Devices.Give(ItemKind.Charge);
        fused.Vitals.Heal(0f);
        Run(fused, Devices.PlantSeconds + 0.1f, HoldUse);
        Assert.Equal(0, fused.Explosions);
        float waited = RunUntil(fused, () => fused.Explosions > 0, 5f);
        Assert.InRange(waited, 1.8f, 2.05f);
        Assert.Contains(fused.Events, e => e.Kind == SimEventKind.Explosion);

        GameSim remote = AtASpot(ItemKind.Charge, fuse: 0f);
        remote.Devices.Give(ItemKind.Charge);
        Run(remote, Devices.PlantSeconds + 0.1f, HoldUse);
        Run(remote, 5f);
        Assert.Equal(0, remote.Explosions);
        remote.Step(PlayerCommand.Idle with { Buttons = CommandButtons.Gadget }, Step);
        Assert.Equal(1, remote.Explosions);
    }
}
