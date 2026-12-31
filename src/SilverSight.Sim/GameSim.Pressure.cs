using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Floors that ring until an objective is done (PressureDef; MANSION, R49).
public sealed partial class GameSim
{
    /// <summary>The player's feet on a floor that is wired (<see cref="PressureDef"/>).</summary>
    private void StepPressure()
    {
        if (Level.Def.Mission?.Pressure is not PressureDef wired)
        {
            return;
        }

        if (!_floorsOff && Mission.StateOf(wired.Until) == Missions.ObjectiveState.Done)
        {
            _floorsOff = true;
            for (int i = 0; i < Level.Lamps.Count; i++)
            {
                State.LampLit[i] &= Array.IndexOf(wired.Lamps, Level.Lamps[i].Def.Id) < 0;
            }

            // The bells are on the same switch, and what rings them.
            Guards.StopAlarm(Events);
            foreach (string id in wired.Bells)
            {
                if (ButtonIndex(id) is >= 0 and int button)
                {
                    Guards.CutAlarmButton(button);
                }

                Devices.CutForGood(id);
            }
        }

        if (_floorsOff || PlayerDead || Guards.AlarmOn || !Player.Grounded || Player.Room < 0
            || Array.IndexOf(wired.Rooms, Level.Rooms[Player.Room].Def.Id) < 0
            || Player.Position.Y - Level.Rooms[Player.Room].FloorAt(new Vector2(Player.Position.X, Player.Position.Z)) > OffTheFloor)
        {
            return;
        }

        Messages.Add(wired.Message);
        Guards.RaiseAlarmAt(Player.Position, Player.Room, Events);
    }

    private bool _floorsOff;

    /// <summary>Feet further than this above a wired floor, in metres, are on something and not on it.</summary>
    private const float OffTheFloor = 0.25f;
}
