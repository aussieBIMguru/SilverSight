namespace SilverSight.Sim.World;

/// <summary>
/// Men who follow the player along a line (STREETS, R42). It starts quietly: a pair on foot, some way
/// behind, among the crowd. It breaks loose at the first shot or blast, when the player reaches a certain
/// place, or when they get close to one of the pair. From then on each stage sends men in pairs, from side
/// streets and streets already left, <b>never where the player can see them arrive</b>: with nowhere out of
/// sight to come from, they wait. Every number is a first guess.
/// </summary>
/// <param name="Stages">The stages, in the order they are come to.</param>
public sealed record PursuitDef(PursuitStage[] Stages)
{
    /// <summary>The <see cref="GuardDef.Wave"/> number of the men held for it. Waves numbered higher count towards how many are up, and are pressed on after the player with the rest.</summary>
    public const int Wave = 30;

    /// <summary>Ids of the men who follow on foot before it breaks loose.</summary>
    public string[] Tails { get; init; } = [];

    /// <summary>A rectangle in plan, as west, north, east, south: they set off once the player has stood in it.</summary>
    public float[] TailsFrom { get; init; } = [];

    /// <summary>Ids of rooms: standing in one breaks it loose.</summary>
    public string[] LooseRooms { get; init; } = [];

    /// <summary>How near one of the men following, once they have set off, breaks it loose. Metres.</summary>
    public float LooseMetres { get; init; } = 3f;

    /// <summary>What the screen says as it breaks loose; empty for nothing.</summary>
    public string LooseCall { get; init; } = string.Empty;

    /// <summary>How far off the men following hold, and how fast they walk to keep there: a little faster than the crowd, and never a run.</summary>
    public float TailMetres { get; init; } = 8f;

    /// <inheritdoc cref="TailMetres"/>
    public float TailSpeed { get; init; } = 2.1f;

    /// <summary>The least distance from the player a man may arrive at, in metres, however well hidden.</summary>
    public float ClearMetres { get; init; } = 11f;

    /// <summary>Seconds between the two men of a pair.</summary>
    public float PairGapSeconds { get; init; } = 0.8f;

    /// <summary>How long standing about within <see cref="StandMetres"/> brings the next pair at once, in seconds.</summary>
    public float StandSeconds { get; init; } = 20f;

    /// <inheritdoc cref="StandSeconds"/>
    public float StandMetres { get; init; } = 6f;

    /// <summary>A man this far from the player whom the player cannot see has been left behind, and is out of it. Metres.</summary>
    public float LeftBehindMetres { get; init; } = 45f;

    /// <summary>The easiest clearance, by name, on which a stage's men never run out until the player moves on or its <see cref="PursuitStage.EndedBy"/> goes.</summary>
    public string EndlessFrom { get; init; } = "covert";
}

/// <summary>One stage of a pursuit (<see cref="PursuitDef"/>).</summary>
/// <param name="Id">Its name, for tests and the log.</param>
/// <param name="Box">Where the player is for it, in plan, as west, north, east, south.</param>
/// <param name="Entries">Ids of the pads its men may arrive at.</param>
public sealed record PursuitStage(string Id, float[] Box, string[] Entries)
{
    /// <summary>
    /// Where the way out of it is, in plan. Pairs come by turns from ahead (a way in nearer this than the
    /// player is) and from wherever is nearest, if there is one to choose. Empty for always the nearest.
    /// </summary>
    public float[] Out { get; init; } = [];

    /// <summary>How many men it sends on each clearance, easiest first: an even number.</summary>
    public int[] Men { get; init; } = [2, 4, 4];

    /// <summary>The most who may be up at once on each clearance.</summary>
    public int[] MostUp { get; init; } = [2, 4, 4];

    /// <summary>Seconds after the player comes to it before the first pair.</summary>
    public float FirstSeconds { get; init; } = 3f;

    /// <summary>Seconds between one pair and the next on each clearance.</summary>
    public float[] EverySeconds { get; init; } = [16f, 14f, 7f];

    /// <summary>Seconds of quiet, at the least, once everyone who came is down, on each clearance.</summary>
    public float[] BreatherSeconds { get; init; } = [8f, 8f, 5f];

    /// <summary>The id of a prop: once it is gone nobody more is sent here. Null for none.</summary>
    public string? EndedBy { get; init; }
}
