using SilverSight.Sim.World;

namespace SilverSight.Sim.Missions;

// What a mission's clocks need of it (ClockDef; GameSim.LaunchClock.cs): the clearance's rank, and a way
// to fail an objective with a reason of the clock's own.
public sealed partial class Mission
{
    /// <summary>The clearance's rank: the easiest is 0.</summary>
    public int Rank => _rank;

    /// <summary>
    /// A clock has run out: the objective it was against has failed, whatever kind it is, unless it was
    /// already done or is not in play at this clearance. The reason kept for the screen is the clock's.
    /// </summary>
    /// <param name="sim">The sim.</param>
    /// <param name="objective">The objective's id.</param>
    /// <param name="why">Why, in capitals: "THE MISSILE HAS GONE".</param>
    internal void FailByClock(GameSim sim, string objective, string why)
    {
        int index = IndexOf(objective);
        if (index < 0 || _states[index] is ObjectiveState.Done or ObjectiveState.Failed)
        {
            return;
        }

        FailedBecause ??= _objectives[index].Text.ToUpperInvariant() + (why.Length > 0 ? ": " + why : ": OUT OF TIME");
        Settle(sim, index, ObjectiveState.Failed);
    }
}
