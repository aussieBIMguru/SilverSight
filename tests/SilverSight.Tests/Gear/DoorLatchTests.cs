using System.Numerics;
using SilverSight.Game;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;

namespace SilverSight.Tests.Gear;

/// <summary>
/// A locked door is locked from the side its lock is on and opens by hand from the other, so following
/// a guard through one and dropping him does not shut you in (Gavin, 24 Dec 2026). Fails without the rule:
/// both sides answered LOCKED.
/// </summary>
public sealed class DoorLatchTests
{
    [Fact]
    public void TheHeadquartersSideDoor_IsLockedFromTheYard_AndOpensByHandFromInside()
    {
        Level level = Bays.BuildRig(Barracks.Bay, RigTime.Night, -1, []);
        GameSim sim = Bays.NewSim(level, Barracks.Bay, Difficulty.Agent);
        int door = Devices.DoorNear(level, new Vector2(114f, 72.15f));
        Assert.True(door >= 0 && sim.State.DoorLocked[door]);

        Vector2 outside = new(114f, 73.2f), inside = new(114f, 71f);
        Assert.False(sim.Devices.MayOpen(door, level.FindRoom(new Vector3(outside.X, 1f, outside.Y), -1), outside, out string why));
        Assert.Equal("LOCKED", why);
        Assert.True(sim.Devices.MayOpen(door, level.RoomIndex("hq.back"), inside, out _));

        // Opening it from inside does not unlock it for the yard.
        Assert.True(sim.State.DoorLocked[door]);
    }

    [Fact]
    public void TheOfficeDoor_WithItsReaderInTheCorridor_LetsYouOutOfTheOffice_AndADoorWithNoLockAtItStaysShutBothWays()
    {
        Level level = Bays.BuildRig(Barracks.Bay, RigTime.Night, -1, []);
        GameSim sim = Bays.NewSim(level, Barracks.Bay, Difficulty.Agent);
        int office = Devices.DoorNear(level, new Vector2(104.15f, 66f));
        Assert.True(office >= 0 && sim.State.DoorLocked[office]);
        Assert.False(sim.Devices.MayOpen(office, level.RoomIndex("hq.upper"), new Vector2(105f, 66f), out _));
        Assert.True(sim.Devices.MayOpen(office, level.RoomIndex("hq.office"), new Vector2(103f, 66f), out _));

        // The engine's side door on the train is held by the brake, not by a lock at the door: shut from both sides.
        Level train = Bays.BuildRig(Train.Bay, RigTime.Night, -1, []);
        GameSim aboard = Bays.NewSim(train, Train.Bay, Difficulty.Agent);
        float x = Train.Span(Train.Engine).X0 + 17f;
        int side = Devices.DoorNear(train, new Vector2(x, Train.In + 0.15f));
        Assert.True(side >= 0 && aboard.State.DoorLocked[side]);
        Assert.False(aboard.Devices.MayOpen(side, train.RoomIndex(Train.Cab), new Vector2(x, Train.In - 0.5f), out _));
        Assert.False(aboard.Devices.MayOpen(side, train.RoomIndex(Train.Trackside), new Vector2(x, Train.Out + 0.5f), out _));
    }
}