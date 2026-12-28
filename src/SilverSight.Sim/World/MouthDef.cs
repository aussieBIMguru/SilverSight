using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A way out of the rock that men come from while the alarm is on (QUARRY; Gavin: "some tunnel entries that emit guards
/// during the alarm/escape phase at regular points when youre in range of them"). Its men wait out of sight where the
/// level put them, and leave one at a time while the player is near, never while the player can see where they stand.
/// Every number is a first guess until played.
/// </summary>
/// <param name="Id">Its name.</param>
/// <param name="Wave">The <see cref="GuardDef.Wave"/> of the men behind it.</param>
/// <param name="At">The middle of its opening, at the ground.</param>
public sealed record MouthDef(string Id, int Wave, Vector3 At)
{
    /// <summary>How near the player has to be, in plan, in metres.</summary>
    public float RangeMetres { get; init; } = 30f;

    /// <summary>How far above or below it the player may be, in metres: one step of a quarry.</summary>
    public float RangeHeight { get; init; } = 7f;

    /// <summary>Seconds in range before the first man, and between one and the next.</summary>
    public float FirstSeconds { get; init; } = 1.5f;

    /// <inheritdoc cref="FirstSeconds"/>
    public float EverySeconds { get; init; } = 20f;
}