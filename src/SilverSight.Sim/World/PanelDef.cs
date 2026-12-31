using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A flat face standing anywhere in a room at any angle, seen from one side (CHAMBERS, R44): a wall that leans,
/// a piece of a dome, a round emblem. Only looked at: it stops nobody, no bullet and no light, so stand it close
/// to what does. It takes the room's baked light.
/// </summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">Id of the room it is lit by and drawn with. Every corner should lie inside it.</param>
/// <param name="Corners">Its corners in order, convex and flat: three or more.</param>
/// <param name="Facing">Roughly the way its seen side looks: only which side matters.</param>
/// <param name="Texture">Texture name.</param>
/// <param name="TextureMetres">Metres per texture repeat.</param>
public sealed record PanelDef(string Id, string Room, Vector3[] Corners, Vector3 Facing, string Texture, float TextureMetres = 1f)
{
    /// <summary>True to put the middle of one repeat of its texture on its own middle: a picture, an emblem.</summary>
    public bool Centred { get; init; }

    /// <summary>The id of a lamp it shines with: bright in that lamp's colour while the lamp is lit, and dead when it is not. Null for a plain surface.</summary>
    public string? GlowsWith { get; init; }
}