using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

/// <summary>
/// Checks that nothing in a level can lock the player out (ENGINE §8): starting from a pad with empty
/// pockets, every room and every item can be reached, picking up cards and keys on the way (a card on a
/// guard counts: he can be put down), using them on the readers and locks they open, and opening whatever
/// doors a reachable terminal offers. The decoder isn't counted on: a level must be passable without it.
/// </summary>
public static class LockCheck
{
    /// <summary>Everything that can't be reached, in plain words. Empty means the level is sound.</summary>
    /// <param name="level">The level.</param>
    /// <param name="startPad">Id of the pad the player starts at.</param>
    public static IReadOnlyList<string> Problems(Level level, string startPad)
    {
        List<string> problems = [];
        if (level.FindPad(startPad) is not PadDef pad)
        {
            return [$"there is no pad '{startPad}' to start from"];
        }

        int start = level.FindRoom(pad.Position + Vector3.UnitY * 0.5f);
        bool[] reached = new bool[level.Rooms.Count];
        bool[] unlocked = new bool[level.Doors.Count];
        bool[] taken = new bool[level.Def.Items.Count];
        CardLevel card = CardLevel.None;
        HashSet<string> keys = new(StringComparer.Ordinal);

        // Walk as far as the doors allow, pick up what is there, open what that opens, and go round again
        // until a pass changes nothing.
        bool changed = true;
        while (changed)
        {
            changed = false;
            Array.Clear(reached);
            Queue<int> queue = new();
            reached[start] = true;
            queue.Enqueue(start);
            while (queue.Count > 0)
            {
                int room = queue.Dequeue();
                foreach (int index in level.Rooms[room].Portals)
                {
                    Portal portal = level.Portals[index];
                    int next = portal.Other(room);
                    if (!reached[next] && CanPass(level, portal, room, unlocked))
                    {
                        reached[next] = true;
                        queue.Enqueue(next);
                    }
                }
            }

            for (int i = 0; i < taken.Length; i++)
            {
                ItemDef item = level.Def.Items[i];
                int room = level.RoomIndex(item.Room);
                if (taken[i] || room < 0 || !reached[room])
                {
                    continue;
                }

                taken[i] = true;
                changed = true;
                card = item.Kind == ItemKind.Card ? (CardLevel)Math.Max((int)card, (int)item.Card) : card;
                if (item.Kind == ItemKind.Key)
                {
                    keys.Add(item.Id);
                }
            }

            // A card on a guard is a card to be had: he can be put down wherever he can be got at.
            foreach (FigureDef figure in level.Def.Figures)
            {
                int room = level.RoomIndex(figure.Room);
                if (figure.Guard is { Carries: > CardLevel.None } guard && room >= 0 && reached[room] && (int)guard.Carries > (int)card)
                {
                    card = guard.Carries;
                    changed = true;
                }
            }

            // And so is a card someone hands over, once the room they are in can be reached.
            foreach (HandoverDef handover in level.Def.Mission?.Handovers ?? [])
            {
                foreach (FigureDef figure in level.Def.Figures)
                {
                    int room = level.RoomIndex(figure.Room);
                    if (figure.Id == handover.Who && room >= 0 && reached[room] && (int)handover.Card > (int)card)
                    {
                        card = handover.Card;
                        changed = true;
                    }
                }
            }

            // A terminal that can be reached opens whatever doors its menu offers.
            foreach (DeviceDef terminal in level.Def.Devices)
            {
                int room = level.RoomIndex(terminal.Room);
                if (terminal.Kind != DeviceKind.Terminal || room < 0 || !reached[room])
                {
                    continue;
                }

                foreach (TerminalEntry entry in terminal.Menu)
                {
                    int offered = entry.Action == TerminalAction.UnlockDoor && entry.Door is Vector2 where ? Devices.DoorNear(level, where, terminal.Position.Y) : -1;
                    if (offered >= 0 && !unlocked[offered])
                    {
                        unlocked[offered] = true;
                        changed = true;
                    }
                }
            }

            // A door the mission lets go when an objective is done (MissionDef.Unlocks) is counted as
            // open: whether the objective can be done is the mission's own check.
            foreach (UnlockDef unlock in level.Def.Mission?.Unlocks ?? [])
            {
                int let = Devices.DoorNear(level, unlock.Door, unlock.Y);
                if (let >= 0 && !unlocked[let])
                {
                    unlocked[let] = true;
                    changed = true;
                }
            }

            // The door a ride opens as it arrives (MissionDef.Ride) is open once its car can be stood in.
            if (level.Def.Mission?.Ride is RideDef ride && level.RoomIndex(ride.Car) is >= 0 and int car && reached[car]
                && Devices.DoorNear(level, ride.OutDoor, ride.Y + Devices.WallThingHeight) is >= 0 and int arrives && !unlocked[arrives])
            {
                unlocked[arrives] = true;
                changed = true;
            }

            foreach (DeviceDef device in level.Def.Devices)
            {
                int room = level.RoomIndex(device.Room);
                int door = device.Door is Vector2 at ? Devices.DoorNear(level, at, device.Position.Y) : -1;
                bool has = device.Kind == DeviceKind.CardReader ? (int)card >= (int)device.Card
                    : device.Kind == DeviceKind.Brake || (device.Kind == DeviceKind.KeyLock && device.Key is not null && keys.Contains(device.Key));
                if (door >= 0 && !unlocked[door] && room >= 0 && reached[room] && has)
                {
                    unlocked[door] = true;
                    changed = true;
                }
            }
        }

        for (int i = 0; i < reached.Length; i++)
        {
            // A room with nothing but fenced openings is only looked into: a window's view, not a place.
            bool onlyLookedInto = level.Rooms[i].Portals.Count > 0 && level.Rooms[i].Portals.All(portal => level.Portals[portal].Def.Fence);
            if (!reached[i] && !onlyLookedInto)
            {
                problems.Add($"room '{level.Rooms[i].Def.Id}' can't be reached from '{startPad}'");
            }
        }

        for (int i = 0; i < taken.Length; i++)
        {
            if (!taken[i])
            {
                problems.Add($"item '{level.Def.Items[i].Id}' can't be reached from '{startPad}'");
            }
        }

        return problems;
    }

    /// <summary>
    /// Whether the player can go through a portal from one of its rooms: any opening without a door; a door
    /// that isn't locked, or has been unlocked; and a one-way door only from its handle side.
    /// </summary>
    private static bool CanPass(Level level, Portal portal, int fromRoom, bool[] unlocked)
    {
        if (portal.Def.Fence)
        {
            return false;
        }

        if (portal.Door < 0)
        {
            return true;
        }

        DoorDef door = portal.Def.Door!;
        if (door.StartsOpen)
        {
            return true;
        }

        if (door.Locked && !unlocked[portal.Door])
        {
            return false;
        }

        if (!door.OneWay)
        {
            return true;
        }

        // The handle is on room A's side. A doorway's own little room counts as the side it joins.
        return fromRoom == portal.RoomA;
    }
}
