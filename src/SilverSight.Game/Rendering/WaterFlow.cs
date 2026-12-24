using Microsoft.Xna.Framework;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Water that runs (R29; Gavin, 24 Dec 2026, of JUNGLE: "static water texturing that looks a bit ugly",
/// "the water flowing down"). A floor, a tide's sheet or the sea is drawn with its texture slid across it
/// a little further each moment (<see cref="Engine.Rendering.WorldEffect.SetScroll"/>). This works out how far.
/// </summary>
public static class WaterFlow
{
    /// <summary>How fast a tide's sheet drifts when nothing says otherwise, in metres a second along X and Z. A first guess.</summary>
    public static readonly N.Vector2 TideDrift = new(0.12f, 0.07f);

    /// <summary>
    /// How far a texture has slid, in repeats along U and V, each from 0 up to 1: a surface whose texture
    /// is laid by the metre along X and Z then seems to run the way of <paramref name="metresPerSecond"/>.
    /// </summary>
    /// <param name="metresPerSecond">Which way and how fast the water runs, along X and Z.</param>
    /// <param name="seconds">The level's clock.</param>
    /// <param name="textureMetres">Metres one repeat of the texture covers.</param>
    public static Vector2 Scroll(N.Vector2 metresPerSecond, double seconds, float textureMetres)
    {
        if (textureMetres <= 0f || metresPerSecond == N.Vector2.Zero)
        {
            return Vector2.Zero;
        }

        // The pattern moves with the water, so its coordinates go the other way. Wrapped in doubles: a
        // level an hour old must run as smoothly as a new one.
        return new Vector2(Wrapped(-metresPerSecond.X * seconds / textureMetres), Wrapped(-metresPerSecond.Y * seconds / textureMetres));
    }

    private static float Wrapped(double repeats) => (float)(repeats - Math.Floor(repeats));
}
