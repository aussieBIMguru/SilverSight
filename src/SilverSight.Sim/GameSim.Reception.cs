using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Who is waiting at the end, and whether they know (MissionDef.Reception; SIEGE's ground floor).
public sealed partial class GameSim
{
    /// <summary>True once the men of the mission's reception have taken their posts.</summary>
    public bool ReceptionPosted { get; private set; }

    /// <summary>Whether they were posted unwarned: the device that makes the difference had been worked.</summary>
    public bool ReceptionUnwarned { get; private set; }

    private void StepReception()
    {
        if (ReceptionPosted || Player.Room < 0 || Level.Def.Mission?.Reception is not ReceptionDef reception
            || Array.IndexOf(reception.Rooms, Level.Rooms[Player.Room].Def.Id) < 0)
        {
            return;
        }

        ReceptionPosted = true;
        ReceptionUnwarned = DeviceWorked(reception.Device);
        if (ReceptionUnwarned)
        {
            Guards.PostUnwarned(reception.Unwarned);
        }
        else
        {
            Guards.CallOut(reception.Ready);
        }

        string said = ReceptionUnwarned ? reception.UnwarnedRadio : reception.ReadyRadio;
        if (said.Length > 0 && Mission.RadioUp)
        {
            Messages.Add(Missions.Mission.RadioPrefix + said.ToUpperInvariant());
        }
    }

    /// <summary>Whether a device, by id, has been worked: opened, switched or planted on. Null, or a name the level has none of, has not.</summary>
    private bool DeviceWorked(string? id)
    {
        for (int i = 0; id is not null && i < Level.Def.Devices.Count; i++)
        {
            if (Level.Def.Devices[i].Id == id)
            {
                return Devices.Status[i].Opened || Devices.Status[i].Planted;
            }
        }

        return false;
    }
}
