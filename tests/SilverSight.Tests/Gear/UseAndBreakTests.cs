using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;
using static SilverSight.Tests.Actors.GuardWorld;

namespace SilverSight.Tests.Gear;

/// <summary>
/// Who gets a press of Use, and what breaks a device (R10's review): a device with nothing to do leaves Use
/// for the door beside it; one hold does one job; a bullet and a blast break things by the same rule, and
/// neither reaches through a wall.
/// </summary>
public sealed class UseAndBreakTests
{
    private static readonly PlayerCommand HoldUse = PlayerCommand.Idle with { Buttons = CommandButtons.Use };

    /// <summary>The player a metre short of the doorway between the two halls, facing it.</summary>
    private static readonly Vector3 AtTheDoor = new(11f, 0f, 4.8f);

    private static int TheDoor(GameSim sim) => Devices.DoorNear(sim.Level, new Vector2(12.15f, 5f));

    [Fact]
    public void AReaderThatHasDoneItsJob_LeavesUseForItsDoor()
    {
        // The reader is on the wall right beside the door it opens, as readers are.
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal", Locked: true), b => b.Device(new DeviceDef
        {
            Id = "reader", Room = "west", Position = new Vector3(11.97f, 1.3f, 4.2f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue,
            Door = new Vector2(12.15f, 5f),
        }));
        GameSim sim = Start(level, AtTheDoor, yawDegrees: -90f);
        sim.Devices.Give(ItemKind.Card, CardLevel.Blue);

        Run(sim, 0.5f, HoldUse);
        Assert.True(sim.Devices.Status[0].Opened);

        // Let it shut again. The door is unlocked now, so Use on it opens it, with the reader still in view.
        Run(sim, 9f);
        Assert.Equal(0f, sim.State.DoorOpen[TheDoor(sim)]);
        Assert.Equal("UNLOCKED", sim.Devices.Prompt.Text);
        Clear(sim);

        sim.Step(HoldUse, Step);

        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DoorOpening);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.Refused);
    }

    [Fact]
    public void ACameraYouCantJam_LeavesUseForTheDoorUnderIt()
    {
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b => b.Device(new DeviceDef
        {
            Id = "cam", Room = "west", Position = new Vector3(11.9f, 2.6f, 4.8f), Kind = DeviceKind.Camera, YawDegrees = 90f, SweepDegrees = 0f,
        }));
        GameSim sim = Start(level, AtTheDoor, yawDegrees: -90f);
        Assert.False(sim.Devices.HasJammer);

        sim.Step(HoldUse, Step);

        Assert.Contains(sim.Events, e => e.Kind == SimEventKind.DoorOpening);
    }

    [Fact]
    public void ASpentReader_NeverHidesTheLockBesideIt()
    {
        // Two devices in reach: the nearer has been used, the further still wants its key.
        Level level = Hall(b =>
        {
            b.Device(new DeviceDef { Id = "near", Room = "hall", Position = new Vector3(20f, 1.3f, 0.03f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue });
            b.Device(new DeviceDef { Id = "far", Room = "hall", Position = new Vector3(20.5f, 1.3f, 0.03f), Kind = DeviceKind.KeyLock, Key = "cellar" });
        });
        GameSim sim = Start(level, new Vector3(20f, 0f, 1.2f), yawDegrees: 0f);
        sim.Devices.Give(ItemKind.Card, CardLevel.Blue);
        Run(sim, 0.5f, HoldUse);
        Assert.True(sim.Devices.Status[0].Opened);

        sim.Step(PlayerCommand.Idle, Step);

        Assert.Equal("NEEDS KEY", sim.Devices.Prompt.Text);
    }

    [Fact]
    public void OneHoldOfUse_DoesOneJob()
    {
        Level level = Hall(b => b.Device(new DeviceDef { Id = "breaker", Room = "hall", Position = new Vector3(20f, 1.3f, 0.03f), Kind = DeviceKind.BreakerBox }));
        GameSim sim = Start(level, new Vector3(20f, 0f, 1.2f), yawDegrees: 0f);

        // Held for long enough to throw it three times over.
        Run(sim, Devices.BreakerSeconds * 3.5f, HoldUse);

        Assert.Equal(1, sim.Events.Count(e => e.Kind == SimEventKind.DeviceUsed));
        Assert.Equal(DeviceState.Off, sim.Devices.Status[0].State);

        // Let go, and hold again: that is a second job.
        sim.Step(PlayerCommand.Idle, Step);
        Run(sim, Devices.BreakerSeconds + 0.1f, HoldUse);
        Assert.Equal(DeviceState.Working, sim.Devices.Status[0].State);
    }

    [Fact]
    public void ABullet_BreaksSmallElectrics_ButNotASafeAGeneratorOrAPlantSpot()
    {
        DeviceKind[] kinds = Enum.GetValues<DeviceKind>();
        Level level = Hall(b =>
        {
            for (int i = 0; i < kinds.Length; i++)
            {
                b.Device(new DeviceDef { Id = kinds[i].ToString(), Room = "hall", Position = new Vector3(5f + i * 2f, 1.3f, 0.03f), Kind = kinds[i], Needed = true });
            }
        });
        GameSim sim = Start(level, new Vector3(30f, 0f, 8f));

        for (int i = 0; i < kinds.Length; i++)
        {
            Clear(sim);
            bool broke = sim.Devices.OnBulletHit(sim.Level.Def.Devices[i].Position, sim.Events, sim.Messages);

            Assert.Equal(Devices.BulletBreaks(kinds[i]), broke);
            Assert.Equal(broke ? DeviceState.Broken : DeviceState.Working, sim.Devices.Status[i].State);

            // A mission that needed it is told, whatever broke it.
            Assert.Equal(broke, sim.Events.Any(e => e.Kind == SimEventKind.NeededThingDestroyed && e.Subject == i));
        }

        Assert.False(Devices.BulletBreaks(DeviceKind.Safe));
        Assert.False(Devices.BulletBreaks(DeviceKind.PlantSpot));
        Assert.False(Devices.BulletBreaks(DeviceKind.Generator));
        Assert.True(Devices.BlastBreaks(DeviceKind.Generator));
        Assert.False(Devices.BlastBreaks(DeviceKind.Safe));
    }

    [Fact]
    public void AnArmouredReader_IsBrokenByNeitherABulletNorABlast_AndStillOpensItsDoor()
    {
        // The reader on a gate a fight happens in front of (PRISON, SUMMIT, SHIPYARD): Gavin "often failed
        // the mission randomly" when a stray round or a guard's grenade sealed one.
        Level level = TwoHalls(new DoorDef(DoorKind.Slide, "door_metal", Locked: true), b => b.Device(new DeviceDef
        {
            Id = "reader", Room = "west", Position = new Vector3(11.97f, 1.3f, 4.2f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue,
            Door = new Vector2(12.15f, 5f), Needed = true, Armoured = true,
        }));
        GameSim sim = Start(level, AtTheDoor, yawDegrees: -90f);
        sim.Devices.Give(ItemKind.Card, CardLevel.Blue);

        Assert.False(sim.Devices.OnBulletHit(sim.Level.Def.Devices[0].Position, sim.Events, sim.Messages));
        Assert.False(sim.Devices.OnBlast(0, sim.Events, sim.Messages));

        Assert.Equal(DeviceState.Working, sim.Devices.Status[0].State);
        Assert.DoesNotContain(sim.Events, e => e.Kind == SimEventKind.NeededThingDestroyed);
        Run(sim, 0.5f, HoldUse);
        Assert.True(sim.Devices.Status[0].Opened);
    }

    [Fact]
    public void ABlast_DoesNotReachADeviceOrADrum_ThroughAWall()
    {
        // A terminal and a fuel drum just the other side of the wall between the halls, the door shut.
        static GameSim Halls() => Start(
            TwoHalls(new DoorDef(DoorKind.Slide, "door_metal"), b =>
            {
                b.Device(new DeviceDef { Id = "terminal", Room = "east", Position = new Vector3(12.33f, 1.2f, 2f), Kind = DeviceKind.Terminal, Needed = true });
                b.Drum("drum", "east", new Vector3(13.4f, 0f, 2f));
            }),
            new Vector3(3f, 0f, 8f));

        GameSim walled = Halls();
        walled.Explode(new Vector3(11.5f, 1f, 2f), 6f, 200f);
        Run(walled, 1f);

        Assert.Equal(DeviceState.Working, walled.Devices.Status[0].State);
        Assert.Equal(1, walled.Explosions);
        Assert.DoesNotContain(walled.Events, e => e.Kind == SimEventKind.NeededThingDestroyed);

        // The same blast on their own side of the wall takes both.
        GameSim inside = Halls();
        inside.Explode(new Vector3(15f, 1f, 2f), 6f, 200f);
        Run(inside, 1f);

        Assert.Equal(DeviceState.Broken, inside.Devices.Status[0].State);
        Assert.Equal(2, inside.Explosions);
        Assert.Contains(inside.Events, e => e.Kind == SimEventKind.NeededThingDestroyed);
    }

    [Fact]
    public void ACrateInTheWay_DoesNotSaveADevice_FromABlast()
    {
        Level level = Hall(b =>
        {
            b.Device(new DeviceDef { Id = "breaker", Room = "hall", Position = new Vector3(20f, 1.2f, 0.03f), Kind = DeviceKind.BreakerBox });
            b.Prop("crate", "hall", new Vector3(19.4f, 0f, 1f), new Vector3(20.6f, 2f, 2f), "crate_wood");
        });
        GameSim sim = Start(level, new Vector3(35f, 0f, 8f));

        sim.Explode(new Vector3(20f, 1f, 3.5f), 6f, 200f);

        Assert.Equal(DeviceState.Broken, sim.Devices.Status[0].State);
    }

    [Fact]
    public void AMuzzlePressedAgainstYou_StillHitsYou()
    {
        Level level = Hall(b => b.Guard("g", "hall", new Vector3(5f, 0f, 5f), -90f, Soldier()));
        Vector3 feet = new(20f, 0f, 5f);
        GameSim sim = Start(level, feet);

        // Fired from ten centimetres off the middle of the player, at chest height, pointing away through them.
        sim.Guards.Shots.Add(new GuardShot(0, feet + new Vector3(-0.1f, 1.1f, 0f), Vector3.UnitX, 5f, "wren9"));
        sim.Step(PlayerCommand.Idle, Step);

        Assert.True(sim.Vitals.Health < 100f, "a shot from inside the player's own outline missed them");
    }

    [Fact]
    public void DyingAtAHurtButton_IsDyingLikeAnyOther()
    {
        Level level = Hall(b => b.Button("hurt", "hall", new Vector3(20f, 1.3f, 0.03f), ButtonAction.Hurt, "button_hurt"));
        GameSim sim = Start(level, new Vector3(20f, 0f, 1.2f), yawDegrees: 0f);

        for (int press = 0; press < 12 && !sim.PlayerDead; press++)
        {
            sim.Step(HoldUse, Step);
            sim.Step(PlayerCommand.Idle, Step);
        }

        Assert.True(sim.PlayerDead);
        Assert.Single(sim.Events, e => e.Kind == SimEventKind.PlayerDied);
        Assert.Contains("YOU ARE DOWN", sim.Messages);
    }
}
