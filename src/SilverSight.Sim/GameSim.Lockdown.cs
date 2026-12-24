using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Doors that shut for good when the alarm first rings (DoorDef.ShutsOnAlarm): TOWER's lifts, which
// stand open and lit until the building is tripped.
public sealed partial class GameSim
{
    private bool _lockedDown;

    /// <summary>True once the alarm has rung and every door that shuts for it has been told to.</summary>
    public bool LockedDown => _lockedDown;

    private void StepLockdown()
    {
        if (_lockedDown || !Guards.AlarmOn)
        {
            return;
        }

        _lockedDown = true;
        for (int door = 0; door < Level.Doors.Count; door++)
        {
            Portal portal = Level.Portals[Level.Doors[door]];
            if (portal.Def.Door is not { ShutsOnAlarm: true })
            {
                continue;
            }

            // Nobody is shut in: a car with the player in it keeps its door.
            int inside = Level.Rooms[portal.RoomA].Portals.Count == 1 ? portal.RoomA : Level.Rooms[portal.RoomB].Portals.Count == 1 ? portal.RoomB : -1;
            if (inside >= 0 && Player.Room == inside)
            {
                continue;
            }

            State.DoorBarred[door] = true;
            if (Doors.Phase(door) is DoorPhase.Open or DoorPhase.Opening)
            {
                Doors.Use(door, Events);
            }
        }
    }
}
