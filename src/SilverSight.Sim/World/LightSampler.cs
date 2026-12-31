using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// How much light reaches a point: the one answer used to bake room meshes, to light characters and, later,
/// to decide how easily a guard sees someone (D-52). Ambient plus every working lamp that has a clear line
/// to the point, through open portals too.
/// </summary>
public static class LightSampler
{
    /// <summary>How far a shadow ray starts off the surface, in metres, so it doesn't hit the surface itself.</summary>
    public const float SurfaceOffset = 0.03f;

    /// <summary>Light on a surface at a point.</summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Which lamps still work; null means all of them.</param>
    /// <param name="point">The point.</param>
    /// <param name="normal">Unit normal of the surface there, or zero for light from every side (a character).</param>
    /// <param name="room">The room the point belongs to.</param>
    /// <returns>Light, 0..1 per channel.</returns>
    public static Vector3 At(Level level, LevelState? state, Vector3 point, Vector3 normal, int room)
    {
        if (room < 0)
        {
            return Vector3.Zero;
        }

        Room owner = level.Rooms[room];
        Vector3 total = owner.Def.Ambient * (state?.AmbientShare[room] ?? 1f);

        // Start a little off the surface and a touch towards the room's middle, so a point on a wall, in a
        // corner or on a portal's line is safely inside its room.
        Vector3 inward = new Vector3(owner.Centre.X, point.Y, owner.Centre.Y) - point;
        Vector3 start = point + normal * SurfaceOffset;
        if (inward.LengthSquared() > 1e-6f)
        {
            start += Vector3.Normalize(inward) * (SurfaceOffset * 0.5f);
        }

        bool omni = normal == Vector3.Zero;
        foreach (int lampIndex in owner.LightSources)
        {
            if (state is not null && !state.LampLit[lampIndex])
            {
                continue;
            }

            LampDef lamp = level.Lamps[lampIndex].Def;
            Vector3 toLamp = lamp.Position - start;
            float distance = toLamp.Length();
            if (distance >= lamp.Radius || distance < 1e-3f)
            {
                continue;
            }

            Vector3 direction = toLamp / distance;
            float facing = omni ? 1f : Vector3.Dot(normal, direction);
            if (facing <= 0f)
            {
                continue;
            }

            // Doors are treated as shut here whatever they are doing: baked light never passes one (D-56).
            if (level.RayCast(null, start, direction, distance - SurfaceOffset, room, out _, light: true))
            {
                continue;
            }

            float fade = 1f - distance / lamp.Radius;
            total += lamp.Colour * (facing * fade * fade);
        }

        return Vector3.Clamp(total, Vector3.Zero, Vector3.One);
    }

    /// <summary>
    /// The light on a character standing at a point: its colour, and the direction most of it comes from.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Which lamps still work.</param>
    /// <param name="point">Usually the chest.</param>
    /// <param name="room">The room the character is in.</param>
    /// <param name="direction">Unit direction towards the strongest light, or straight up if there is none.</param>
    public static Vector3 ForCharacter(Level level, LevelState? state, Vector3 point, int room, out Vector3 direction)
    {
        direction = Vector3.UnitY;
        if (room < 0)
        {
            return Vector3.Zero;
        }

        Room owner = level.Rooms[room];
        Vector3 total = owner.Def.Ambient * (state?.AmbientShare[room] ?? 1f);
        Vector3 weighted = Vector3.Zero;
        foreach (int lampIndex in owner.LightSources)
        {
            if (state is not null && !state.LampLit[lampIndex])
            {
                continue;
            }

            LampDef lamp = level.Lamps[lampIndex].Def;
            Vector3 toLamp = lamp.Position - point;
            float distance = toLamp.Length();
            if (distance >= lamp.Radius || distance < 1e-3f)
            {
                continue;
            }

            Vector3 towards = toLamp / distance;
            if (level.RayCast(null, point, towards, distance - SurfaceOffset, room, out _, light: true))
            {
                continue;
            }

            float fade = 1f - distance / lamp.Radius;
            Vector3 light = lamp.Colour * (fade * fade);
            total += light;
            weighted += towards * (light.X + light.Y + light.Z);
        }

        if (weighted.LengthSquared() > 1e-6f)
        {
            direction = Vector3.Normalize(weighted);
        }

        return Vector3.Clamp(total, Vector3.Zero, Vector3.One);
    }
}
