namespace SilverSight.Sim.World;

/// <summary>
/// Something that comes down as the player passes (COUNTDOWN's flame trench; Gavin, 25 Dec 2026: "as
/// the roof comes in"). The prop named is not there at all until the player first stands in
/// <see cref="Box"/> with <see cref="After"/> done; then it drops from <see cref="DropMetres"/> above
/// where the level put it, and is solid from the moment it lands. Whoever is under it then is hurt.
/// It must be a turned prop or a crate, which are drawn one by one. Every number is a first guess.
/// </summary>
/// <param name="Prop">The id of the prop that falls.</param>
/// <param name="Box">A rectangle in plan, as west, north, east, south: it falls when the player first stands in it.</param>
public sealed record FallDef(string Prop, float[] Box)
{
    /// <summary>The id of an objective that must be done before it can fall. Null for none.</summary>
    public string? After { get; init; }

    /// <summary>Seconds after the player steps into the box before it lets go.</summary>
    public float DelaySeconds { get; init; }

    /// <summary>How far above its resting place it starts.</summary>
    public float DropMetres { get; init; } = 4f;

    /// <summary>What it does to a player it lands on.</summary>
    public float Damage { get; init; } = 35f;

    /// <summary>What the screen says as it lets go; empty says nothing.</summary>
    public string Message { get; init; } = string.Empty;
}
