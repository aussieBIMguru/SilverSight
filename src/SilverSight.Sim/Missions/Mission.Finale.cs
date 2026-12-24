using SilverSight.Sim.World;

namespace SilverSight.Sim.Missions;

// A mission that ends on a staged moment (FinaleDef): what the sim asks before it begins.
public sealed partial class Mission
{
    /// <summary>
    /// True when the mission has a staged end still to come and nothing else left to do: every other
    /// thing there was to do is done, and no rule has been broken. With something failed it never
    /// begins, as a way out never counts with something failed.
    /// </summary>
    public bool OnlyFinaleLeft
    {
        get
        {
            bool finaleOpen = false;
            for (int i = 0; i < _objectives.Length; i++)
            {
                if (_objectives[i].Kind == ObjectiveKind.Finale)
                {
                    finaleOpen |= _states[i] == ObjectiveState.Open;
                }
                else if (_states[i] == ObjectiveState.Failed || (!IsKept(_objectives[i].Kind) && _states[i] != ObjectiveState.Done))
                {
                    return false;
                }
            }

            return finaleOpen;
        }
    }
}
