using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A door that is shut on the player once an objective is done, and let go again a while later (FORTRESS, R55; Gavin, 30 Dec 2026: "maybe
/// the lab doors shut briefly before we can escape, quill overrides them eventually"). While it is held nobody opens it and no guard's way
/// goes through it, so there is time for what is said, and for men to take their places on the other side.
/// </summary>
/// <param name="After">The id of the objective.</param>
/// <param name="Door">A point in plan on the door.</param>
/// <param name="Y">The height of the floor it is on.</param>
/// <param name="Seconds">How long it is held, in seconds from the objective.</param>
public sealed record DoorHoldDef(string After, Vector2 Door, float Y, float Seconds)
{
    /// <summary>What the screen says as it shuts; empty says nothing.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>What the screen says as it is let go; empty says nothing.</summary>
    public string OpensMessage { get; init; } = string.Empty;
}
