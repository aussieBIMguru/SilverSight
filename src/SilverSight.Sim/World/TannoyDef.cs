namespace SilverSight.Sim.World;

/// <summary>
/// Someone who talks to the player over a place's loudspeakers the whole way through (COUNTDOWN; STORY:
/// "Varrick is never quiet"). What he says is in sets: the set in use is the last one whose
/// <see cref="TannoySet.After"/> is done, and its lines are said in turn, one every
/// <see cref="EverySeconds"/>. Each is a line of the story: a subtitle, heard wherever the player is.
/// He stops when he is dead or gone, or when <see cref="Until"/> is done.
/// </summary>
/// <param name="Who">The id of the figure whose voice it is.</param>
public sealed record TannoyDef(string Who)
{
    /// <summary>What he says, by how far the player has got.</summary>
    public TannoySet[] Sets { get; init; } = [];

    /// <summary>Seconds into the mission before his first line, and between one line and the next. First guesses.</summary>
    public float FirstSeconds { get; init; } = 5f;

    /// <inheritdoc cref="FirstSeconds"/>
    public float EverySeconds { get; init; } = 14f;

    /// <summary>The id of an objective: once it is done he says no more from here. Null for none.</summary>
    public string? Until { get; init; }

    /// <summary>The name of the clip he stands in while he talks (<c>at_microphone</c>); empty leaves him as the level posed him.</summary>
    public string Clip { get; init; } = string.Empty;
}

/// <summary>Some of what a <see cref="TannoyDef"/> says.</summary>
/// <param name="Lines">The lines, in the order they are said.</param>
public sealed record TannoySet(string[] Lines)
{
    /// <summary>The id of an objective: this set is used once it is done. Null for the set he starts with.</summary>
    public string? After { get; init; }

    /// <summary>True to start again at the first line when the last has been said; false to fall silent until the next set.</summary>
    public bool Loop { get; init; }
}

/// <summary>
/// A floor that goes, with whoever is on it (COUNTDOWN; STORY: "the silo floor goes, and he goes with
/// it"). When <see cref="After"/> is done a short scene is played out in lines of the story, said by
/// <see cref="Who"/> at set moments; then, <see cref="FallSeconds"/> after it began, the props named in
/// <see cref="Props"/> are gone, the figures named in <see cref="Figures"/> are dead and out of sight, and
/// the player, if stood in one of <see cref="Rooms"/>, is dead as well. Every number is a first guess.
/// </summary>
/// <param name="After">The id of the objective that starts it.</param>
public sealed record CollapseDef(string After)
{
    /// <summary>The id of the figure who speaks; his lines stop if he is dead before they are said.</summary>
    public string Who { get; init; } = string.Empty;

    /// <summary>What is said, and when, in seconds since it began.</summary>
    public CollapseLine[] Lines { get; init; } = [];

    /// <summary>Seconds from the start to the floor going.</summary>
    public float FallSeconds { get; init; } = 20f;

    /// <summary>Ids of the props that go: the floor itself, and what stood on it.</summary>
    public string[] Props { get; init; } = [];

    /// <summary>Ids of the figures who go with it.</summary>
    public string[] Figures { get; init; } = [];

    /// <summary>Ids of the rooms the floor is the floor of: the player is lost with it if stood in one.</summary>
    public string[] Rooms { get; init; } = [];

    /// <summary>What the screen says as it begins, and as the floor goes; empty says nothing.</summary>
    public string StartMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="StartMessage"/>
    public string FallMessage { get; init; } = string.Empty;

    /// <summary>
    /// Seconds the floor, what stood on it and whoever stood on it are seen to fall for before they are
    /// gone; 0 and they are gone at once.
    /// </summary>
    public float DropSeconds { get; init; }
}

/// <summary>One line of a <see cref="CollapseDef"/>'s scene.</summary>
/// <param name="AtSeconds">Seconds since the scene began.</param>
/// <param name="Text">The words.</param>
public sealed record CollapseLine(float AtSeconds, string Text)
{
    /// <summary>The name of a clip the speaker takes up as he says it (<c>telephone</c>); empty leaves him as he was.</summary>
    public string Clip { get; init; } = string.Empty;
}
