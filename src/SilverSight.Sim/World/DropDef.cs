using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Men who come down ropes from overhead: out of a vent, a shaft, or later a helicopter (SUBWAY, R46;
/// Gavin: "make the rappel down from above mechanic we will use for helicopter drops later on"). They are
/// the guards whose <see cref="GuardDef.Wave"/> is <see cref="Wave"/> and who are
/// <see cref="GuardDef.Hidden"/>. A clang and falling grit give the warning, then the ropes drop, then the
/// men, one after another on each rope. They can be shot all the way down.
/// </summary>
/// <remarks>
/// A window ambush (<see cref="BreachDef"/>) is the other way in: a short swing through glass. Nothing here
/// cuts a hole in a ceiling, which the engine can't do: a level draws a dark opening where the rope hangs.
/// </remarks>
/// <param name="Wave">The wave number: <see cref="SiegeDef.FirstWave"/> and up.</param>
/// <param name="Lines">The ropes. The men are shared out among them in turn.</param>
public sealed record DropDef(int Wave, DropLine[] Lines)
{
    /// <summary>A rectangle in plan, as west, north, east, south: it begins when the player stands in it. Empty for none.</summary>
    public float[] Box { get; init; } = [];

    /// <summary>The id of an objective that must be done before <see cref="Box"/> counts at all: for a place that is crossed twice, and only watched the second time (FACTORY). Null for none.</summary>
    public string? BoxAfter { get; init; }

    /// <summary>The lowest and highest the player's feet may be for <see cref="Box"/> to count, in metres. Empty for any height.</summary>
    public float[] Heights { get; init; } = [];

    /// <summary>The id of an objective: it begins once that is done. Null for none.</summary>
    public string? After { get; init; }

    /// <summary>The id of a helicopter (<see cref="HelicopterDef"/>): it begins as that one comes to its hover, and its ropes are cut as it goes. Null for none.</summary>
    public string? Helicopter { get; init; }

    /// <summary>Seconds after <see cref="After"/> is done.</summary>
    public float AfterSeconds { get; init; }

    /// <summary>True for one whose box counts only while somebody is after the player or the alarm rings: a level can be crept past it.</summary>
    public bool NeedsNotice { get; init; }

    /// <summary>Seconds from the clang to the first man; 0 for the clearance's own.</summary>
    public float WarnSeconds { get; init; }

    /// <summary>Seconds between one man and the next on the same rope.</summary>
    public float GapSeconds { get; init; } = 1.4f;

    /// <summary>True for men who have come for the player and go straight to where they are; false for a patrol that sets off on its rounds.</summary>
    public bool Hunts { get; init; } = true;

    /// <summary>What the screen says as it begins; empty for nothing.</summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>One rope.</summary>
/// <param name="Landing">The id of the pad under it. The rope hangs straight above, unless it hangs from something (<see cref="From"/>).</param>
/// <param name="TopY">The height it hangs from.</param>
public sealed record DropLine(string Landing, float TopY)
{
    /// <summary>
    /// The id of a prop it hangs from, which may be moving (<see cref="LevelState.PropShift"/>): a
    /// helicopter. The rope then hangs from the middle of the prop's underside, moved by
    /// <see cref="Offset"/>, and comes down wherever that is. Null for a fixed place.
    /// </summary>
    public string? From { get; init; }

    /// <inheritdoc cref="From"/>
    public Vector3 Offset { get; init; }

    /// <summary>
    /// The height a man stops at and hangs, firing, and never comes down from: for a rope over a drop
    /// (UNDERWORKS; Gavin, 29 Dec 2026: "rapel partway down hovering over over drops and shooting at us on the
    /// rapel vs leaving it"). Killed there he falls to the pad's floor, screaming. One man hangs on such a rope at a
    /// time; the next waits above until it is free. Null for a rope that goes all the way down.
    /// </summary>
    public float? HangsAtY { get; init; }
}
