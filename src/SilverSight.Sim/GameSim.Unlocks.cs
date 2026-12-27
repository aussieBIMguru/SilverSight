using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Doors that let go when an objective is done (MissionDef.Unlocks; SUMMIT's dome and its dish).
public sealed partial class GameSim
{
    private bool[]? _unlocked;
    private float[]? _unlockDue;
    private int[]? _waveDoor;
    private bool _atHeldDoor;

    /// <summary>How near a door that waits for everything else the player must come to be told what is left, in metres. A first guess.</summary>
    public const float TriedMetres = 2f;

    /// <summary>How many of the mission's held doors have let go so far.</summary>
    public int DoorsLetGo { get; private set; }

    private void StepUnlocks()
    {
        UnlockDef[] unlocks = Level.Def.Mission?.Unlocks ?? [];
        if (unlocks.Length == 0)
        {
            return;
        }

        _unlocked ??= new bool[unlocks.Length];
        for (int i = 0; i < unlocks.Length; i++)
        {
            UnlockDef unlock = unlocks[i];
            if (_unlocked[i])
            {
                // Let go already; the men behind it may still be waiting for it to come up (WaveWhenUp).
                if (_waveDoor is not null && _waveDoor[i] > 0 && State.DoorOpen[_waveDoor[i] - 1] >= DoorRules.BlocksBodiesBelow)
                {
                    _waveDoor[i] = 0;
                    Guards.CallOut(unlock.Wave);
                }

                continue;
            }

            if (unlock.WhenOnlyLeavingIsLeft && !(Mission.CanBeCompleted && Mission.RemainingBeforeLeaving == 0))
            {
                // The line is made only when it is said: this is asked every step.
                bool atIt = MathF.Abs(Player.Position.Y - unlock.Y) < Actors.Guards.SameFloorMetres
                    && Vector2.Distance(new Vector2(Player.Position.X, Player.Position.Z), unlock.Door) < TriedMetres;
                if (atIt && !_atHeldDoor && Mission.NotYet() is string left)
                {
                    Messages.Add(left);
                }

                _atHeldDoor = atIt;
                continue;
            }

            if (Mission.StateOf(unlock.After) != ObjectiveState.Done)
            {
                continue;
            }

            if (unlock.AfterSeconds > 0f)
            {
                // It waits a while first: counted from the step the objective was first seen done.
                _unlockDue ??= new float[unlocks.Length];
                _unlockDue[i] = _unlockDue[i] > 0f ? _unlockDue[i] : (float)Seconds + unlock.AfterSeconds;
                if (Seconds < _unlockDue[i])
                {
                    continue;
                }
            }

            _unlocked[i] = true;
            int door = Devices.DoorNear(Level, unlock.Door, unlock.Y);
            if (door < 0)
            {
                continue;
            }

            State.DoorLocked[door] = false;
            DoorsLetGo++;
            if (unlock.Opens && Doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
            {
                Doors.Use(door, Events);
            }

            if (unlock.Wave > 0 && unlock.WaveWhenUp)
            {
                // Not yet: when it is up (above). The door's index plus one is kept until then.
                _waveDoor ??= new int[unlocks.Length];
                _waveDoor[i] = door + 1;
            }
            else if (unlock.Wave > 0)
            {
                Guards.CallOut(unlock.Wave);
            }

            if (unlock.Message.Length > 0)
            {
                Messages.Add(unlock.Message);
            }
        }
    }
}
