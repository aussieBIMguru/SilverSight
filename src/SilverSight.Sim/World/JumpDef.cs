namespace SilverSight.Sim.World;

/// <summary>
/// A parachute jump that ends a mission (RAID's roof). From the moment the player steps into one of
/// <see cref="Rooms"/> their hands are off the controls: they drop, the canopy opens, they swing round to a
/// heading and come down over what is below; and only then is being there leaving. Any of Fire, Use or Jump
/// ends it early. Nothing hurts them on the way.
/// </summary>
/// <param name="Rooms">Ids of the rooms of air. They should also be the way out's targets (<c>ObjectiveKind.Escape</c>).</param>
/// <param name="Canopy">What the ids of the canopy's scenery begin with: hidden until it opens, then carried over the player's head.</param>
/// <param name="CanopyAt">Where the canopy was built round, as the feet of whoever hangs from it.</param>
public sealed record JumpDef(string[] Rooms, string Canopy, System.Numerics.Vector3 CanopyAt)
{
    /// <summary>Seconds of falling before the canopy opens. A first guess, like the rest.</summary>
    public float OpenSeconds { get; init; } = 1.7f;

    /// <summary>How hard the player falls before then, in metres a second squared: less than when jumping about on foot, which is quick for the hand's sake and would have them in the street in no time.</summary>
    public float FallPull { get; init; } = 9f;

    /// <summary>Seconds from the edge to the end.</summary>
    public float Seconds { get; init; } = 7.5f;

    /// <summary>Seconds before a press ends it: so the press that went over the edge doesn't.</summary>
    public float SkipAfterSeconds { get; init; } = 1f;

    /// <summary>How fast the player goes over the ground, and comes down once the canopy is open, in metres a second.</summary>
    public float DriftSpeed { get; init; } = 10f;

    /// <inheritdoc cref="DriftSpeed"/>
    public float SinkSpeed { get; init; } = 4.5f;

    /// <summary>The heading the canopy swings round to, in degrees (0 is −Z, positive turns left), and how fast it does.</summary>
    public float HeadingDegrees { get; init; }

    /// <inheritdoc cref="HeadingDegrees"/>
    public float TurnDegreesPerSecond { get; init; } = 60f;
}
