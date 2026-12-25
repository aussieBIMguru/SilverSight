namespace SilverSight.Sim.World;

/// <summary>
/// A clock the mission is played against (COUNTDOWN; Gavin, 25 Dec 2026: "Each terminal buys time").
/// It counts down at the top of the screen from the moment it starts. Things done on the way add time
/// to it (<see cref="Adds"/>); the objective <see cref="Stops"/> stops it for good. If it runs out
/// first, the objective <see cref="Fails"/> has failed, and the screen says <see cref="Why"/> for as
/// long as the player goes on (<see cref="Missions.Mission.FailedBecause"/>). Every number is a first guess.
/// </summary>
/// <param name="Id">Stable name.</param>
/// <param name="Label">What the screen calls it, in capitals: "LAUNCH".</param>
public sealed record ClockDef(string Id, string Label)
{
    /// <summary>
    /// The seconds it starts with at each clearance, easiest first. A clearance past the end of the list
    /// takes the last; a clearance whose number is 0 or less has no such clock at all.
    /// </summary>
    public float[] StartSeconds { get; init; } = [];

    /// <summary>The id of an objective: the clock starts when it is done. Null starts it with the mission.</summary>
    public string? After { get; init; }

    /// <summary>The id of the objective that stops it once done. Null for one that only the end of the mission stops.</summary>
    public string? Stops { get; init; }

    /// <summary>The id of the objective that fails when it runs out.</summary>
    public string Fails { get; init; } = string.Empty;

    /// <summary>Why the mission failed, in capitals, as the screen keeps it: "THE MISSILE HAS GONE".</summary>
    public string Why { get; init; } = string.Empty;

    /// <summary>What adds time to it, each once.</summary>
    public ClockAddDef[] Adds { get; init; } = [];

    /// <summary>Ids of props that are gone when it runs out: what left (a missile), or what came down.</summary>
    public string[] Gone { get; init; } = [];

    /// <summary>
    /// Seconds the <see cref="Gone"/> props are seen to climb for before they are gone, gaining
    /// <see cref="RisePull"/> metres a second each second (a missile leaving); 0 and they are gone at once.
    /// </summary>
    public float RiseSeconds { get; init; }

    /// <inheritdoc cref="RiseSeconds"/>
    public float RisePull { get; init; } = 3f;

    /// <summary>What the screen says as it starts and as it is stopped; empty says nothing.</summary>
    public string StartMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="StartMessage"/>
    public string StopMessage { get; init; } = string.Empty;

    /// <summary>Seconds left at which the screen says so, once each, highest first: "LAUNCH IN 60 SECONDS".</summary>
    public float[] WarnAt { get; init; } = [];

    /// <summary>The seconds a clearance starts with: by its rank, the easiest being 0.</summary>
    public float StartFor(int rank) => Pick(StartSeconds, rank);

    /// <summary>The entry of a list for a rank, the last standing for every rank past the end; 0 for an empty list.</summary>
    internal static float Pick(float[] byRank, int rank) => byRank.Length == 0 ? 0f : byRank[Math.Clamp(rank, 0, byRank.Length - 1)];
}

/// <summary>
/// Something that adds time to a <see cref="ClockDef"/>, once: an objective done (a terminal worked),
/// or a moment in the mission (a code read out over the radio).
/// </summary>
public sealed record ClockAddDef
{
    /// <summary>The id of an objective: the time is added when it is done. Null for one that goes by the mission's own time.</summary>
    public string? After { get; init; }

    /// <summary>For one with no <see cref="After"/>: seconds since the clock started at which the time is added.</summary>
    public float AtSeconds { get; init; }

    /// <summary>The seconds added at each clearance, easiest first, as <see cref="ClockDef.StartSeconds"/> is read.</summary>
    public float[] Seconds { get; init; } = [];

    /// <summary>What the screen says as it is added; empty says nothing.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>A line said over the radio as it is added; empty for none.</summary>
    public string Radio { get; init; } = string.Empty;
}
