namespace SilverSight.Sim.Story;

/// <summary>
/// How far a file has got through the story (R22): which of the fourteen missions it has closed and at what
/// clearance, and which hidden evidence it has brought back. Everything the story dossier shows is worked
/// out from this and nothing else.
/// </summary>
public sealed record StoryProgress
{
    /// <summary>How many missions the story has.</summary>
    public const int Missions = 14;

    /// <summary>What <see cref="Best"/> holds for a mission never closed.</summary>
    public const int Never = -1;

    /// <summary>The hardest clearance each mission has been closed at, first mission first; <see cref="Never"/> if it never has.</summary>
    public IReadOnlyList<int> Best { get; init; } = [];

    /// <summary>The missions, numbered from 1, whose hidden evidence has been brought back.</summary>
    public IReadOnlySet<int> Evidence { get; init; } = new HashSet<int>();

    /// <summary>
    /// The missions, numbered from 1, whose hidden evidence is there to be found. A mission whose level has
    /// no such thing in it yet gets no hint about where it is.
    /// </summary>
    public IReadOnlySet<int> Placed { get; init; } = new HashSet<int>();

    /// <summary>Whether a mission, numbered from 1, has been closed at any clearance.</summary>
    public bool Closed(int mission) => ClearanceOf(mission) > Never;

    /// <summary>The hardest clearance a mission, numbered from 1, has been closed at; <see cref="Never"/> if it never has.</summary>
    public int ClearanceOf(int mission) => mission >= 1 && mission <= Best.Count ? Best[mission - 1] : Never;

    /// <summary>How many missions have been closed.</summary>
    public int ClosedCount
    {
        get
        {
            int closed = 0;
            for (int mission = 1; mission <= Best.Count; mission++)
            {
                closed += Closed(mission) ? 1 : 0;
            }

            return closed;
        }
    }

    /// <summary>
    /// A file that has closed the first so many missions in order: for pictures and tests.
    /// </summary>
    /// <param name="missions">How many missions are closed, from the first.</param>
    /// <param name="evidence">Whether each closed mission's evidence was brought back.</param>
    /// <param name="clearance">The clearance each was closed at.</param>
    public static StoryProgress Through(int missions, bool evidence, int clearance = 1)
    {
        missions = Math.Clamp(missions, 0, Missions);
        int[] best = new int[Missions];
        HashSet<int> found = [], placed = [];
        for (int mission = 1; mission <= Missions; mission++)
        {
            best[mission - 1] = mission <= missions ? clearance : Never;
            placed.Add(mission);
            if (evidence && mission <= missions)
            {
                found.Add(mission);
            }
        }

        return new StoryProgress { Best = best, Evidence = found, Placed = placed };
    }
}

/// <summary>
/// When a piece of the story may be shown. Every condition given must hold. The default shows always.
/// </summary>
/// <param name="After">The mission, from 1, that must be closed; 0 for none.</param>
/// <param name="Until">Shown only while this mission, from 1, is not yet closed; 0 for no end.</param>
/// <param name="Clearance">The clearance <paramref name="After"/> must have been closed at, at least.</param>
/// <param name="Evidence">The mission, from 1, whose evidence must have been brought back; 0 for none.</param>
/// <param name="Missed">
/// The mission, from 1, that is closed without its evidence while that evidence is there to find; 0 for
/// none. This is when a hint is owed.
/// </param>
public readonly record struct StoryGate(int After = 0, int Until = 0, int Clearance = 0, int Evidence = 0, int Missed = 0)
{
    /// <summary>Shown always.</summary>
    public static StoryGate Always => default;

    /// <summary>Whether a file has got far enough.</summary>
    public bool Open(StoryProgress progress) =>
        (After == 0 || (progress.Closed(After) && progress.ClearanceOf(After) >= Clearance))
        && (Until == 0 || !progress.Closed(Until))
        && (Evidence == 0 || progress.Evidence.Contains(Evidence))
        && (Missed == 0 || (progress.Closed(Missed) && !progress.Evidence.Contains(Missed) && progress.Placed.Contains(Missed)));

    /// <summary>The latest mission this waits on: what a reader must have closed, at least, to see it.</summary>
    public int Needs => Math.Max(After, Math.Max(Evidence, Missed));
}
