using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A mission that starts inside something that is carried in (FACTORY, R67; the way in is "in a parts crate on the goods-in conveyor,
/// looking out through the slats"). The player is at the level's start, in the crate; it travels to where the level put it, and they climb
/// out. Until then nobody sees them and nothing hurts them. They look about as they like. Every number is a first guess.
/// </summary>
/// <param name="Props">The start of the ids of the props it is made of, put where it ends up. They are only looked at (<see cref="LevelBuilder.Ghost"/>).</param>
/// <param name="From">How far from there it starts, in metres.</param>
/// <param name="Out">The id of the pad the player climbs out on to.</param>
public sealed record StowDef(string Props, Vector3 From, string Out)
{
    /// <summary>Seconds the way takes. Use hurries it, for whoever has seen it before.</summary>
    public float Seconds { get; init; } = 14f;

    /// <summary>Seconds it takes to climb out.</summary>
    public float ClimbSeconds { get; init; } = 0.9f;

    /// <summary>How far the player's feet are under the floor of it, in metres: so that whoever sits in it looks out between its slats.</summary>
    public float Sits { get; init; } = 0.5f;

    /// <summary>Ids of props that are there once it has arrived: the crate as something solid, standing open. Those it came in are then gone.</summary>
    public string[] Leaves { get; init; } = [];
}