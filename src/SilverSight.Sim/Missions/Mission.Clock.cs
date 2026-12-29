using SilverSight.Sim.World;

namespace SilverSight.Sim.Missions;

// What a mission's clocks need of it (ClockDef; GameSim.LaunchClock.cs): the clearance's rank, and a way
// to fail an objective with a reason of the clock's own.
public sealed partial class Mission
{
    /// <summary>The clearance's rank: the easiest is 0.</summary>
    public int Rank => _rank;

    /// <summary>Whether an objective is one of the mission's at this clearance.</summary>
    public bool Has(string objective) => IndexOf(objective) >= 0;

    /// <summary>True when nothing has failed and all that is left to do is to get aboard (<see cref="ObjectiveKind.Board"/>).</summary>
    public bool OnlyBoardingLeft => OnlyLeft(ObjectiveKind.Board);

    /// <summary>True when nothing has failed and all that is left to do is of one kind: the one that ends the mission.</summary>
    public bool OnlyLeft(ObjectiveKind last)
    {
        for (int i = 0; i < _states.Length; i++)
        {
            bool toDo = _states[i] is ObjectiveState.Open or ObjectiveState.Waiting && !IsKept(_objectives[i].Kind) && _objectives[i].Kind != last;
            if (toDo || _states[i] == ObjectiveState.Failed)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>What ended the mission with the player alive, in capitals: "THE MISSILE HAS GONE". Null unless <see cref="Outcome"/> is <see cref="MissionOutcome.Failed"/>.</summary>
    public string? EndedBy { get; private set; }

    /// <summary>
    /// Ends the mission as failed with the player alive. Nearly every failure is played on from; this is for
    /// one that leaves nothing to play for (Gavin, 28 Dec 2026, of COUNTDOWN's missile).
    /// </summary>
    internal void EndFailed(string why)
    {
        if (Outcome == MissionOutcome.Playing)
        {
            (Outcome, EndedBy) = (MissionOutcome.Failed, why);
        }
    }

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
