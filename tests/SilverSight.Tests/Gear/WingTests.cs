using System.Numerics;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.Tests.Actors;

namespace SilverSight.Tests.Gear;

/// <summary>The rig's secure wing, the <c>devices</c> bay: nothing can lock you out, and there is more than one way past each thing (R7).</summary>
public sealed class WingTests
{
    private const float Step = 1f / 60f;
    private static readonly Vector3 LobbyMiddle = new(-3.1f, 0f, 8.6f);

    private static GameSim Wing(RigGuards who = RigGuards.None)
    {
        Level level = Level.Build(HalcyonRig.Build(out IReadOnlyList<string> problems, who));
        Assert.Empty(problems);
        Assert.Empty(level.Problems);
        GameSim sim = GameSim.AtPad(level, "bay.devices", guardTuning: GuardWorld.Quiet);
        return sim;
    }

    private static int Device(GameSim sim, string id) => sim.Level.Def.Devices.ToList().FindIndex(d => d.Id == id);

    /// <summary>Stands the player in the middle of the lobby, in the camera's view, for a while.</summary>
    private static void StandInTheLobby(GameSim sim, float seconds)
    {
        for (int i = 0; i < (int)(seconds / Step); i++)
        {
            sim.Devices.Step(GuardWorld.PlayerAt(sim, LobbyMiddle), false, false, Step, sim.Seconds + i * Step, sim.Events, sim.Messages);
        }
    }

    [Fact]
    public void AChargeOnTheWingsGenerator_TakesOutEverythingElectric_AndTheDrumsGoToo()
    {
        GameSim sim = Wing();
        DeviceDef spot = sim.Level.Def.Devices[Device(sim, "wing.spot.charge")];
        Assert.Equal(ItemKind.Charge, spot.Plant);

        sim.Explode(spot.Position, Devices.ChargeRadius, Devices.ChargeDamage);
        GuardWorld.Run(sim, 1f);

        Assert.Equal(DeviceState.Broken, sim.Devices.Status[Device(sim, "wing.generator")].State);
        Assert.Equal(DeviceState.Off, sim.Devices.Status[Device(sim, "wing.camera")].State);
        Assert.Equal(DeviceState.Off, sim.Devices.Status[Device(sim, "wing.terminal")].State);
        Assert.All(Enumerable.Range(0, sim.Level.Def.Lasers.Count), beam => Assert.True(sim.Devices.LaserIsOff(beam)));
        Assert.Equal(3, sim.Explosions);

        // The generator is marked as needed: destroying it is a way through, with a price a mission can set.
        Assert.Contains("DESTROYED: THAT WAS NEEDED", sim.Messages);
    }

    [Fact]
    public void TheWingsKit_IsLaidOutByTheStart_AndEverySpotHasItsGadget()
    {
        GameSim sim = Wing();
        LevelDef def = sim.Level.Def;

        foreach (DeviceDef spot in def.Devices.Where(d => d.Kind == DeviceKind.PlantSpot))
        {
            Assert.Contains(def.Items, item => item.Kind == spot.Plant);
        }

        // The terminal can switch the whole laser grid, and the safe's combination can be found.
        DeviceDef terminal = def.Devices[Device(sim, "wing.terminal")];
        Assert.All(def.Lasers, laser => Assert.Contains(laser.Id, terminal.Links));
        Assert.Equal(
            [TerminalAction.WatchCamera, TerminalAction.UnlockDoor, TerminalAction.SwitchPower, TerminalAction.StopAlarm, TerminalAction.CopyFiles],
            terminal.Menu.Select(entry => entry.Action));
        DeviceDef safe = def.Devices[Device(sim, "wing.safe")];
        Assert.Equal(3, safe.Combination.Length);
        Assert.Contains(def.Items, item => item.Kind == ItemKind.Code && item.Id == safe.Key);
    }

    [Theory]
    [InlineData("start")]
    [InlineData("bay.devices")]
    [InlineData("bay.guards")]
    public void NothingOnTheRig_CanLockYouOut(string pad)
    {
        Level level = Level.Build(HalcyonRig.Build());

        Assert.Empty(LockCheck.Problems(level, pad));
    }

    [Fact]
    public void TheCheck_CatchesAKeyLeftBehindItsOwnDoor()
    {
        LevelBuilder b = new("locked-out");
        b.Box("a", 0f, 0f, 6f, 6f, 0f, 3f, GuardWorld.Look);
        b.Box("b", 6.3f, 0f, 12.3f, 6f, 0f, 3f, GuardWorld.Look);
        b.Doorway("a", "b", new Vector2(6.15f, 3f), 1.2f, 2.1f, GuardWorld.Look, new DoorDef(DoorKind.Slide, "door_metal", Locked: true));
        b.Device(new DeviceDef { Id = "reader", Room = "a", Position = new Vector3(5.97f, 1.3f, 2f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue, Door = new Vector2(6.15f, 3f) });
        b.Item("card", "b", new Vector3(9f, 0f, 3f), ItemKind.Card, CardLevel.Blue);
        b.Pad("start", "a", new Vector3(1f, 0f, 1f), 0f);
        Level level = Level.Build(b.Build());

        IReadOnlyList<string> problems = LockCheck.Problems(level, "start");

        Assert.Contains(problems, p => p.Contains("room 'b'", StringComparison.Ordinal));
        Assert.Contains(problems, p => p.Contains("item 'card'", StringComparison.Ordinal));
    }

    [Fact]
    public void TheLobbyCamera_SeesSomeoneStandingInTheLobby()
    {
        GameSim sim = Wing();

        // Its sweep takes seven seconds there and back; the middle of the room is in view for much of it.
        StandInTheLobby(sim, 8f);

        Assert.True(sim.Guards.AlarmOn);
    }

    [Theory]
    [InlineData("jam")]
    [InlineData("shoot")]
    [InlineData("power")]
    public void ThereAreThreeWaysPastTheLobbyCamera(string way)
    {
        GameSim sim = Wing();
        int camera = Device(sim, "wing.camera");
        switch (way)
        {
            case "jam":
                sim.Devices.Status[camera].State = DeviceState.Jammed;
                sim.Devices.Status[camera].JamLeft = Devices.JamSeconds;
                break;
            case "shoot":
                Assert.True(sim.Devices.OnBulletHit(sim.Level.Def.Devices[camera].Position, sim.Events, sim.Messages));
                break;
            default:
                // The breaker box in the closet.
                DeviceDef breaker = sim.Level.Def.Devices[Device(sim, "wing.breaker")];
                PlayerSeen atBreaker = GuardWorld.PlayerAt(sim, new Vector3(1.3f, 0f, 10f), -90f);
                for (int i = 0; i < 60; i++)
                {
                    sim.Devices.Step(atBreaker, true, i == 0, Step, sim.Seconds, sim.Events, sim.Messages);
                }

                Assert.Contains("POWER OFF", sim.Messages);
                Assert.Contains(breaker.Links, id => id == "wing.camera");
                break;
        }

        StandInTheLobby(sim, 12f);

        Assert.False(sim.Guards.AlarmOn);

        // Only the jammer leaves nothing behind for a guard to find.
        Assert.Equal(way == "jam" ? 0 : way == "shoot" ? 1 : 2, sim.Guards.TraceCount);
    }

    [Fact]
    public void TheWingsGuard_WalksThroughTheLockedDoor_AndItIsStillLockedToYou()
    {
        GameSim sim = Wing(RigGuards.Wing);
        int patrol = sim.Guards.All.ToList().FindIndex(guard => guard.Id == "wing.guard.office");
        int lobby = sim.Level.RoomIndex("wing.lobby");
        int door = Devices.DoorNear(sim.Level, new Vector2(-5.75f, 8.7f));
        bool wasInLobby = false, doorOpened = false;

        // Jam nothing, cut nothing: just wait in the drill hall with the wing's outer door shut.
        for (int i = 0; i < 60 * 40; i++)
        {
            sim.Step(PlayerCommand.Idle, Step);
            wasInLobby |= GuardWorld.Body(sim, patrol).Room == lobby;
            doorOpened |= sim.State.DoorOpen[door] > 0.9f;
            sim.Events.Clear();
        }

        Assert.True(doorOpened, "he should have opened the office door for himself");
        Assert.True(wasInLobby, "his patrol takes him into the lobby");
        Assert.True(sim.State.DoorLocked[door]);
        Assert.Equal(CardLevel.Blue, sim.Guards.All[patrol].Def.Carries);
    }

    [Fact]
    public void TheVaultsSpotlight_IsASpotlight_AndTheBreakerInTheClosetPutsItOut()
    {
        GameSim sim = Wing();
        int spot = sim.Level.MovingLights.ToList().FindIndex(light => light.Def.Id == "wing.spot");
        Assert.True(sim.Level.MovingLights[spot].Def.Spotlight);

        // Standing under it for one turn of the lamp catches you.
        bool caught = false;
        for (int i = 0; i < 60 * 7; i++)
        {
            sim.Devices.Step(GuardWorld.PlayerAt(sim, new Vector3(-12.2f, 0f, 10.2f)), false, false, Step, sim.Seconds + i * Step, sim.Events, sim.Messages);
            caught |= sim.Devices.InSpotlight;
        }

        Assert.True(caught);

        PlayerSeen atBreaker = GuardWorld.PlayerAt(sim, new Vector3(1.3f, 0f, 10f), -90f);
        for (int i = 0; i < 60; i++)
        {
            sim.Devices.Step(atBreaker, true, i == 0, Step, sim.Seconds, sim.Events, sim.Messages);
        }

        Assert.True(sim.State.MovingLightOff[spot]);
    }
}
