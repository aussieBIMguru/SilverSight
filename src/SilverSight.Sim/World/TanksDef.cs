namespace SilverSight.Sim.World;

/// <summary>
/// Glass tanks of something that must not get out (FORTRESS, R55; Gavin, 30 Dec 2026: "if we hit the tubes the room fills with green
/// gas and we lose, reason: TANKS COMPROMISED"). One round or blast of the player's breaks one, and a few seconds later the mission is
/// lost. Nobody else's rounds do: to lose for a shot somebody else fired would not be fair. Every number is a first guess.
/// </summary>
/// <param name="Props">The ids of the props that are tanks.</param>
public sealed record TanksDef(string[] Props)
{
    /// <summary>What the screen says as one breaks.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>Seconds from the first one breaking to the end: long enough to see the gas come and know why.</summary>
    public float LostSeconds { get; init; } = 3f;

    /// <summary>The id of the objective after which they are behind shields and safe from everybody, or null.</summary>
    public string? ShieldedAfter { get; init; }

    /// <summary>Seconds after that before the shields are up.</summary>
    public float ShieldedAfterSeconds { get; init; }
}
