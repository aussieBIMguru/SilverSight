using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// The geometry of a prop that may be turned about its own upright middle (<see cref="PropDef.YawDegrees"/>):
/// its <see cref="PropDef.Min"/> and <see cref="PropDef.Max"/> are the box before turning. Everything that
/// asks where a prop is (bodies, rays, routes, the level's own checks) goes through here, so a turned box
/// is the same box to all of them.
/// </summary>
public static class PropShape
{
    /// <summary>True if the prop is turned at all.</summary>
    public static bool Turned(PropDef prop) => prop.YawDegrees != 0f;

    /// <summary>The middle of the prop in plan.</summary>
    public static Vector2 Centre(PropDef prop) => new((prop.Min.X + prop.Max.X) * 0.5f, (prop.Min.Z + prop.Max.Z) * 0.5f);

    /// <summary>A plan point as the prop's own unturned box sees it.</summary>
    public static Vector2 ToLocal(PropDef prop, Vector2 plan)
    {
        if (!Turned(prop))
        {
            return plan;
        }

        (float sin, float cos) = MathF.SinCos(prop.YawDegrees * MathF.PI / 180f);
        Vector2 centre = Centre(prop), from = plan - centre;
        return centre + new Vector2(from.X * cos - from.Y * sin, from.X * sin + from.Y * cos);
    }

    /// <summary>A point of the unturned box, where it really is.</summary>
    public static Vector2 ToWorld(PropDef prop, Vector2 local)
    {
        if (!Turned(prop))
        {
            return local;
        }

        Vector2 centre = Centre(prop);
        return centre + Turn(prop, local - centre);
    }

    /// <summary>A plan direction of the unturned box, as it really points. Positive yaw turns left, as a figure's does.</summary>
    public static Vector2 Turn(PropDef prop, Vector2 direction)
    {
        if (!Turned(prop))
        {
            return direction;
        }

        (float sin, float cos) = MathF.SinCos(prop.YawDegrees * MathF.PI / 180f);
        return new Vector2(direction.X * cos + direction.Y * sin, -direction.X * sin + direction.Y * cos);
    }

    /// <summary>A plan direction as the unturned box sees it.</summary>
    public static Vector2 TurnBack(PropDef prop, Vector2 direction)
    {
        if (!Turned(prop))
        {
            return direction;
        }

        (float sin, float cos) = MathF.SinCos(prop.YawDegrees * MathF.PI / 180f);
        return new Vector2(direction.X * cos - direction.Y * sin, direction.X * sin + direction.Y * cos);
    }

    /// <summary>The prop's four corners in plan, where they really are.</summary>
    public static void Corners(PropDef prop, Span<Vector2> corners)
    {
        corners[0] = ToWorld(prop, new Vector2(prop.Min.X, prop.Min.Z));
        corners[1] = ToWorld(prop, new Vector2(prop.Max.X, prop.Min.Z));
        corners[2] = ToWorld(prop, new Vector2(prop.Max.X, prop.Max.Z));
        corners[3] = ToWorld(prop, new Vector2(prop.Min.X, prop.Max.Z));
    }

    /// <summary>The smallest box on the axes that holds the prop in plan: for anything that only needs to keep clear of it.</summary>
    public static (Vector2 Min, Vector2 Max) Bounds(PropDef prop)
    {
        Span<Vector2> corners = stackalloc Vector2[4];
        Corners(prop, corners);
        Vector2 min = corners[0], max = corners[0];
        for (int i = 1; i < 4; i++)
        {
            min = Vector2.Min(min, corners[i]);
            max = Vector2.Max(max, corners[i]);
        }

        return (min, max);
    }
}
