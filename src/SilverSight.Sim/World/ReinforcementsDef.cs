namespace SilverSight.Sim.World;

/// <summary>
/// Men who keep coming, a few at a time, from one moment in a mission to another (FORTRESS, R55; Gavin, 30 Dec 2026: "guards begin to
/// spawn in the level regularly until we get to the lift down"). Each wave named waits at a place of its own out of the way; when some
/// are due they come from whichever of those is nearest the player, never where the player could see them appear, and only while few
/// enough are up already. Every number is a first guess.
/// </summary>
/// <param name="After">The id of the objective that starts it.</param>
/// <param name="Waves">The <see cref="GuardDef.Wave"/> of the men at each place, held in reserve until they are due.</param>
public sealed record ReinforcementsDef(string After, int[] Waves)
{
    /// <summary>With <see cref="After"/>, for an objective about several devices: it starts once this many are dealt with (SURFACE's outposts). 0 waits for the objective to be done.</summary>
    public int AfterCount { get; init; }

    /// <summary>With this, it does not start until the player has also come into one of these rooms. Empty for at once.</summary>
    public string[] FromRooms { get; init; } = [];

    /// <summary>Ids of rooms that end it for good when the player comes into one.</summary>
    public string[] UntilRooms { get; init; } = [];

    /// <summary>Ids of the rooms the player must be in for anybody to come: nobody is sent to a house from the terrace. Empty for anywhere.</summary>
    public string[] WhileIn { get; init; } = [];

    /// <summary>Seconds before the first of them, and between one lot and the next.</summary>
    public float FirstSeconds { get; init; } = 4f;

    /// <inheritdoc cref="FirstSeconds"/>
    public float EverySeconds { get; init; } = 14f;

    /// <summary>How many come at once.</summary>
    public int Together { get; init; } = 2;

    /// <summary>With this many of them up and near the player already, no more come.</summary>
    public int MostUp { get; init; } = 3;

    /// <summary>They never come from nearer than this, in metres.</summary>
    public float NearestMetres { get; init; } = 7f;

    /// <summary>Nor from further than this, in metres: he would be a minute walking.</summary>
    public float FurthestMetres { get; init; } = 45f;
}
