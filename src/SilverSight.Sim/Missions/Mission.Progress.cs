using SilverSight.Sim.Gear;

namespace SilverSight.Sim.Missions;

// How far along an objective about several things is (R34): COUNTDOWN's four junction boxes, each of
// which brings two more men as it goes.
public sealed partial class Mission
{
    /// <summary>
    /// How many of the devices an objective is about are dealt with at this moment: switched off or
    /// broken, opened, or with something planted on them. All of them once the objective is done; 0
    /// for an objective that is not in play or is about no devices.
    /// </summary>
    public int DevicesDealtWith(GameSim sim, string id)
    {
        int index = IndexOf(id);
        if (index < 0)
        {
            return 0;
        }

        Target[] targets = _targets[index];
        int count = 0;
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i].Type != TargetType.Device)
            {
                continue;
            }

            DeviceStatus status = sim.Devices.Status[targets[i].Index];
            bool dealt = _states[index] == ObjectiveState.Done || status.State is DeviceState.Off or DeviceState.Broken || status.Opened || status.Planted;
            count += dealt ? 1 : 0;
        }

        return count;
    }
}
