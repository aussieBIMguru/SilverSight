namespace SilverSight.Sim.World;

/// <summary>
/// Laser beams a friend on the radio can switch off, but not for long (RAID's vault). From the moment the
/// player first stands in <see cref="Rooms"/> they go off for a while and come back, over and over, with a
/// warning each time; once the player has been in <see cref="Past"/> they come back for good, and the way
/// out is made without help. So they must be beams that can be stepped over, ducked and waited for.
/// </summary>
/// <param name="Lasers">Ids of the beams (<see cref="LaserDef.Id"/>).</param>
/// <param name="Rooms">Ids of the rooms before them.</param>
/// <param name="Past">Id of the room beyond them.</param>
public sealed record BeamsDef(string[] Lasers, string[] Rooms, string Past)
{
    /// <summary>Seconds from the player's coming to the first time they go off: long enough to have seen them on. A first guess, like the rest.</summary>
    public float FirstSeconds { get; init; } = 4f;

    /// <summary>Seconds they are off each time, and on in between.</summary>
    public float OffSeconds { get; init; } = 12f;

    /// <inheritdoc cref="OffSeconds"/>
    public float OnSeconds { get; init; } = 7f;

    /// <summary>Seconds before they come back that the player is told.</summary>
    public float WarnSeconds { get; init; } = 3f;

    /// <summary>What is said over the radio the first time they go off, each time after, before they come back, and once they are back for good. Empty for nothing.</summary>
    public string OffRadio { get; init; } = string.Empty;

    /// <inheritdoc cref="OffRadio"/>
    public string AgainRadio { get; init; } = string.Empty;

    /// <inheritdoc cref="OffRadio"/>
    public string WarnRadio { get; init; } = string.Empty;

    /// <inheritdoc cref="OffRadio"/>
    public string LostRadio { get; init; } = string.Empty;
}
