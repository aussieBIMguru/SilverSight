using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Fuel that takes the whole place with it (COUNTDOWN's second gantry; Gavin, 31 Dec 2026: "invulnerable to enemy fire but if we blow
/// them up the facility blows up like the grenade in plane, cause of death Fuel explosion"). One round or blast of the player's in any
/// of it sets off a chain, and the last of the chain is where they stand. Nobody else's rounds do anything to it, and nor does the place
/// coming apart by itself: to die for a shot somebody else fired would not be fair.
/// </summary>
/// <param name="Props">The ids of the drums and tanks.</param>
public sealed record FuelDef(string[] Props)
{
    /// <summary>What the screen says as the player dies of it.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>A point in plan that the place goes round: the chain comes round it to the player from both sides.</summary>
    public Vector2 Round { get; init; }
}
