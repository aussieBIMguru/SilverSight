namespace SilverSight.Sim.Missions;

/// <summary>Where a case stands at one clearance.</summary>
public enum CaseState
{
    /// <summary>The case before it hasn't been closed at this clearance.</summary>
    Sealed,
    /// <summary>It can be played, and hasn't been closed at this clearance.</summary>
    Open,
    /// <summary>It has been closed at this clearance, or a harder one.</summary>
    Closed,
}

/// <summary>
/// The rule for what is open (R14, CAMPAIGN "Unlocking"). All that is kept for a case is the hardest
/// clearance it has been closed at; the three ladders are worked out from that. The first case is open at
/// every clearance. Closing a case opens the next one at that clearance and at every easier one.
/// </summary>
public static class CaseLadder
{
    /// <summary>How many clearances there are: 0 Agent, 1 Secret Agent, 2 Covert Agent.</summary>
    public const int Clearances = 3;

    /// <summary>The value kept for a case that has never been closed.</summary>
    public const int Never = -1;

    /// <summary>Where a case stands at a clearance.</summary>
    /// <param name="best">For each case in order, the hardest clearance it has been closed at, or <see cref="Never"/>.</param>
    /// <param name="index">Which case, from 0.</param>
    /// <param name="clearance">The clearance asked about.</param>
    public static CaseState StateOf(IReadOnlyList<int> best, int index, int clearance)
    {
        if (index < 0 || index >= best.Count)
        {
            return CaseState.Sealed;
        }

        if (best[index] >= clearance)
        {
            return CaseState.Closed;
        }

        return index == 0 || best[index - 1] >= clearance ? CaseState.Open : CaseState.Sealed;
    }

    /// <summary>How many cases are closed at a clearance.</summary>
    public static int ClosedAt(IReadOnlyList<int> best, int clearance)
    {
        int closed = 0;
        for (int i = 0; i < best.Count; i++)
        {
            closed += best[i] >= clearance ? 1 : 0;
        }

        return closed;
    }

    /// <summary>The case to open the desk on: the first that is open at this clearance; the last one if all are closed.</summary>
    public static int NewestOpen(IReadOnlyList<int> best, int clearance)
    {
        for (int i = 0; i < best.Count; i++)
        {
            if (StateOf(best, i, clearance) == CaseState.Open)
            {
                return i;
            }
        }

        return Math.Max(0, best.Count - 1);
    }

    /// <summary>What is kept for a case after closing it at a clearance: the harder of that and what was kept before.</summary>
    public static int AfterClosing(int bestBefore, int clearance) => Math.Max(bestBefore, Math.Clamp(clearance, 0, Clearances - 1));
}
