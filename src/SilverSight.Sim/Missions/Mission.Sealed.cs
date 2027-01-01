using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Missions;

// A card reader shot off the wall seals its door for good. If something still to do lies behind that door
// and there is no other way to it, the job can never be done, and the mission says so at once (Gavin, 24 Dec
// 2026, asked whether a destroyed reader should fail the objectives behind its door: "It should fail the
// mission yes"). Before this it only said the door was sealed, and the player found out at the way out.
public sealed partial class Mission
{
    /// <summary>Said once, after the objectives that failed, when a destroyed reader has cut the player off from work still to do.</summary>
    public const string SealedOutMessage = "SEALED OUT OF WORK STILL TO DO: THE MISSION HAS FAILED";

    private int _readersBroken;

    /// <summary>
    /// Looks for card readers destroyed since the last step. When there is one, every objective still to do
    /// whose place can no longer be got to from where the player stands fails. Nothing is worked out on a
    /// step where no reader has gone.
    /// </summary>
    private void JudgeSealed(GameSim sim)
    {
        IReadOnlyList<DeviceStatus> status = sim.Devices.Status;
        IReadOnlyList<DeviceDef> devices = sim.Level.Def.Devices;
        int broken = 0;
        for (int i = 0; i < devices.Count; i++)
        {
            broken += devices[i].Kind == DeviceKind.CardReader && status[i].State == DeviceState.Broken && status[i].Door >= 0 ? 1 : 0;
        }

        if (broken == _readersBroken)
        {
            return;
        }

        _readersBroken = broken;
        if (sim.Player.Room < 0)
        {
            return;
        }

        bool[] reached = StillReachable(sim);
        bool any = false;
        _sealing = true;
        for (int i = 0; i < _objectives.Length; i++)
        {
            if (_states[i] is ObjectiveState.Open or ObjectiveState.Waiting && !IsKept(_objectives[i].Kind) && CutOff(sim, i, reached))
            {
                Settle(sim, i, ObjectiveState.Failed);
                any = true;
            }
        }

        _sealing = false;

        if (any)
        {
            sim.Messages.Add(SealedOutMessage);
        }
    }

    /// <summary>
    /// The rooms the player can still get to from where they stand, as the doors are now: through anything
    /// unlocked; through a locked door from its latch side; and through whatever a working reader, a key
    /// lock, a brake or a terminal in a room already reached would open. It is generous: any working reader
    /// counts as one the player can open, since a card or the decoder may yet be had. Only a door with no
    /// working way to open it stops the walk.
    /// </summary>
    private static bool[] StillReachable(GameSim sim)
    {
        Level level = sim.Level;
        IReadOnlyList<DeviceDef> devices = level.Def.Devices;
        IReadOnlyList<DeviceStatus> status = sim.Devices.Status;
        bool[] reached = new bool[level.Rooms.Count];
        bool[] unlocked = new bool[level.Doors.Count];
        for (int i = 0; i < unlocked.Length; i++)
        {
            unlocked[i] = !sim.State.DoorLocked[i];
        }

        Queue<int> queue = new();
        bool changed = true;
        while (changed)
        {
            changed = false;
            Array.Clear(reached);
            reached[sim.Player.Room] = true;
            queue.Enqueue(sim.Player.Room);
            while (queue.Count > 0)
            {
                int room = queue.Dequeue();
                foreach (int index in level.Rooms[room].Portals)
                {
                    Portal portal = level.Portals[index];
                    int next = portal.Other(room);
                    if (!reached[next] && !sim.State.RoomGone[next] && CanStillPass(sim, portal, room, unlocked))
                    {
                        reached[next] = true;
                        queue.Enqueue(next);
                    }
                }
            }

            for (int i = 0; i < devices.Count; i++)
            {
                DeviceDef device = devices[i];
                int room = level.RoomIndex(device.Room);
                if (room < 0 || !reached[room])
                {
                    continue;
                }

                bool working = status[i].State != DeviceState.Broken;
                if (device.Kind == DeviceKind.Terminal && working)
                {
                    foreach (TerminalEntry entry in device.Menu)
                    {
                        int offered = entry.Action == TerminalAction.UnlockDoor && entry.Door is Vector2 where ? Devices.DoorNear(level, where, device.Position.Y) : -1;
                        if (offered >= 0 && !unlocked[offered])
                        {
                            unlocked[offered] = changed = true;
                        }
                    }
                }

                // A key lock is counted even when broken: its door still answers to the key in the hand.
                bool opens = device.Kind is DeviceKind.KeyLock or DeviceKind.Brake || (device.Kind == DeviceKind.CardReader && working);
                if (opens && status[i].Door >= 0 && !unlocked[status[i].Door])
                {
                    unlocked[status[i].Door] = changed = true;
                }
            }
        }

        return reached;
    }

    /// <summary>Whether a portal can be gone through from one of its rooms, given which doors are or could be unlocked.</summary>
    private static bool CanStillPass(GameSim sim, Portal portal, int fromRoom, bool[] unlocked)
    {
        if (portal.Def.Fence)
        {
            return false;
        }

        if (portal.Door < 0 || portal.Def.Door!.StartsOpen)
        {
            return true;
        }

        if (!unlocked[portal.Door] && !LatchOnSideOf(sim, portal, fromRoom))
        {
            return false;
        }

        return !portal.Def.Door.OneWay || sim.State.DoorOffTheLatch[portal.Door] || fromRoom == portal.RoomA;
    }

    /// <summary>
    /// Whether a locked door opens by hand from a room's side: it has a reader or lock, and none of them is
    /// on that side (see <c>Devices.LatchOnThisSide</c>, which answers the same for where the player stands).
    /// </summary>
    private static bool LatchOnSideOf(GameSim sim, Portal portal, int fromRoom)
    {
        Level level = sim.Level;
        Vector2 middle = (portal.A + portal.B) / 2f, across = level.Rooms[portal.RoomA].Edges[portal.EdgeA].InwardNormal;
        bool fromA = fromRoom == portal.RoomA, anyLock = false;
        IReadOnlyList<DeviceDef> devices = level.Def.Devices;
        for (int i = 0; i < devices.Count; i++)
        {
            DeviceDef def = devices[i];
            if (sim.Devices.Status[i].Door != portal.Door || def.Kind is not (DeviceKind.CardReader or DeviceKind.KeyLock))
            {
                continue;
            }

            anyLock = true;
            if (Vector2.Dot(new Vector2(def.Position.X, def.Position.Z) - middle, across) >= 0f == fromA)
            {
                return false;
            }
        }

        return anyLock;
    }

    /// <summary>
    /// Whether an objective still wants something in a room that can no longer be reached. People are not
    /// judged here (they move, and have their own rules), nor are lamps, beams and props.
    /// </summary>
    private bool CutOff(GameSim sim, int index, bool[] reached)
    {
        Level level = sim.Level;
        Target[] targets = _targets[index];
        ObjectiveKind kind = _objectives[index].Kind;
        bool Unreached(string roomId) => level.RoomIndex(roomId) is >= 0 and int room && !reached[room];

        if (kind is ObjectiveKind.Reach or ObjectiveKind.Escape)
        {
            // Any one of its rooms will do.
            bool anyReached = targets.Length == 0;
            for (int i = 0; i < targets.Length; i++)
            {
                anyReached |= reached[targets[i].Index];
            }

            return !anyReached;
        }

        for (int i = 0; i < targets.Length; i++)
        {
            Target target = targets[i];
            bool latched = (_latched[index] & (1UL << (i & 63))) != 0;
            switch (kind)
            {
                case ObjectiveKind.Collect when target.Type == TargetType.Item:
                    ItemDef item = level.Def.Items[target.Index];
                    if (!sim.Devices.ItemTaken[target.Index] && item.CarriedBy is null && Unreached(item.Room))
                    {
                        return true;
                    }

                    break;

                case ObjectiveKind.Collect when target.Type == TargetType.Carried && !latched && !Carries(sim, target.Name):
                    // Something a safe, a terminal or a copier's spot gives: wherever that is.
                    foreach (DeviceDef holder in level.Def.Devices)
                    {
                        if (holder.Holds == target.Name && Unreached(holder.Room))
                        {
                            return true;
                        }
                    }

                    break;

                case ObjectiveKind.Use or ObjectiveKind.Open when !latched:
                    if (Unreached(level.Def.Devices[target.Index].Room))
                    {
                        return true;
                    }

                    break;

                case ObjectiveKind.Destroy or ObjectiveKind.Disable when target.Type == TargetType.Device:
                    DeviceState state = sim.Devices.Status[target.Index].State;
                    bool settled = state == DeviceState.Broken || (kind == ObjectiveKind.Disable && state == DeviceState.Off);
                    if (!settled && Unreached(level.Def.Devices[target.Index].Room))
                    {
                        return true;
                    }

                    break;
            }
        }

        return false;
    }
}
