using Microsoft.Xna.Framework;

namespace SilverSight.Engine.Rendering;

/// <summary>A point light baked into vertex colours.</summary>
/// <param name="Position">Where it hangs.</param>
/// <param name="Colour">Its colour at full strength.</param>
/// <param name="Radius">Metres at which its light has faded to nothing.</param>
public readonly record struct Lamp(Vector3 Position, Color Colour, float Radius);

/// <summary>
/// Simple baked light for R1: ambient plus lamps, with smooth fall-off and facing but no shadows.
/// M2 replaces it with the full bake (shadowing, light through doorways).
/// </summary>
public static class LampLight
{
    /// <summary>Light at a point on a surface facing <paramref name="normal"/>.</summary>
    public static Color At(Vector3 position, Vector3 normal, Color ambient, IReadOnlyList<Lamp> lamps)
    {
        Vector3 total = ambient.ToVector3();
        foreach (Lamp lamp in lamps)
        {
            Vector3 toLamp = lamp.Position - position;
            float distance = toLamp.Length();
            if (distance >= lamp.Radius || distance < 1e-4f)
            {
                continue;
            }

            float facing = MathF.Max(0f, Vector3.Dot(normal, toLamp / distance));
            float fade = 1f - distance / lamp.Radius;
            total += lamp.Colour.ToVector3() * facing * fade * fade;
        }

        return new Color(Vector3.Clamp(total, Vector3.Zero, Vector3.One));
    }
}
