using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A marked point a line can be fired to (R63; ACT3 §6). Look at it and press Use, and the player is pulled along to where it
/// lands them. Fixed, and one way: a level that lands somebody where there is no walk back must have another to take them off.
/// </summary>
/// <param name="Id">Its name.</param>
/// <param name="Hook">The point that is looked at, which the line goes to.</param>
/// <param name="Land">Where the player's feet come to rest.</param>
public sealed record GrappleDef(string Id, Vector3 Hook, Vector3 Land)
{
    /// <summary>How far off it can be fired at, in metres. A first guess.</summary>
    public float ReachMetres { get; init; } = 24f;

    /// <summary>How fast the line pulls, in metres a second. A first guess.</summary>
    public float MetresPerSecond { get; init; } = 10f;
}
