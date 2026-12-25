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
