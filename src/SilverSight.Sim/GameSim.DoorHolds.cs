using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Doors shut on the player for a while once something has been done (DoorHoldDef; FORTRESS, R55).
public sealed partial class GameSim
{
    private bool[]? _holdBegun, _holdOver;

    /// <summary>True while any of the mission's doors is held shut on the player.</summary>
    public bool ShutIn { get; private set; }

    private void StepDoorHolds()
    {
        DoorHoldDef[] all = Level.Def.Mission?.DoorHolds ?? [];
        if (all.Length == 0)
        {
            return;
        }

        _holdBegun ??= new bool[all.Length];
        _holdOver ??= new bool[all.Length];
        ShutIn = false;
        for (int i = 0; i < all.Length; i++)
        {
            DoorHoldDef def = all[i];
            if (_holdOver[i] || Mission.StateOf(def.After) != ObjectiveState.Done || Devices.DoorNear(Level, def.Door, def.Y + Devices.WallThingHeight) is not (>= 0 and int door))
            {
                continue;
            }

            if (ObjectiveDoneFor(def.After, def.Seconds))
            {
                _holdOver[i] = true;
                State.DoorLocked[door] = false;
                HoldAgainstGuards(door, held: false);
                if (Doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
                {
                    Doors.Use(door, Events);
                }

                SayIfAny(def.OpensMessage);
                continue;
            }

            ShutIn = true;
            if (!_holdBegun[i])
            {
                _holdBegun[i] = true;
                State.DoorLocked[door] = true;
                HoldAgainstGuards(door, held: true);
                SayIfAny(def.Message);
            }

            // Somebody in the doorway holds it up, and no longer than that.
            if (Doors.Phase(door) == DoorPhase.Open)
            {
                Doors.Use(door, Events);
            }
        }
    }

    private void SayIfAny(string message)
    {
        if (message.Length > 0)
        {
            Messages.Add(message);
        }
    }
}
