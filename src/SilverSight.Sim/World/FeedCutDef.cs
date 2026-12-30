using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// One scene of a <see cref="LiveFeedDef"/> that cuts between several, over and over: where the camera is for it, and what goes on in front
/// of it while it is up (FORTRESS's main laboratory, R55; Gavin of the painted ones: "very cartoony, ideally theyre more like ingam
/// look/fell"). It is filmed in a real room of the level, which should have no way in, and it starts afresh each time it is cut to.
/// </summary>
/// <param name="Id">Stable name.</param>
/// <param name="Lens">Where the camera's lens is: inside a room.</param>
/// <param name="LooksAt">The point it is turned on. It does not move.</param>
public sealed record FeedCutDef(string Id, Vector3 Lens, Vector3 LooksAt)
{
    /// <summary>What the ids of the props and of the figures begin with that go along together while it is up: a trolley, and who is with it. Null for none.</summary>
    public string? Moves { get; init; }

    /// <summary>How far they go in the time it is up, from where the level put them.</summary>
    public Vector3 Travel { get; init; }

    /// <summary>Who goes down in it, and when.</summary>
    public FeedFallDef[] Falls { get; init; } = [];

    /// <summary>How full its room gets of gas by the time it has been up for <see cref="GasSeconds"/>, 0 to 1. 0 for none.</summary>
    public float Gas { get; init; }

    /// <inheritdoc cref="Gas"/>
    public float GasSeconds { get; init; } = 3f;
}

/// <summary>Somebody going down in a <see cref="FeedCutDef"/>.</summary>
/// <param name="Figure">The figure's id: one with no part to play but its pose.</param>
/// <param name="AtSeconds">How long the scene has been up when they do.</param>
/// <param name="Clip">The clip they do it by, which should not loop.</param>
public sealed record FeedFallDef(string Figure, float AtSeconds, string Clip);
