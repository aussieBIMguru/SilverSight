using System.Numerics;

namespace SilverSight.Sim.Bodies;

/// <summary>The parts of a body that take damage differently (BRIEF §6).</summary>
public enum HitZone
{
    /// <summary>Head: four times the damage.</summary>
    Head,
    /// <summary>Torso and pelvis: the stated damage.</summary>
    Torso,
    /// <summary>Arms, legs, hands and feet: half.</summary>
    Limb,
    /// <summary>The hat: no damage; it comes off.</summary>
    Hat,
}

/// <summary>Where a ray struck a body.</summary>
/// <param name="Part">The part struck.</param>
/// <param name="Distance">Metres along the ray.</param>
/// <param name="LocalPoint">The point struck, in the part's own space, so a mark can stay on it as it moves.</param>
/// <param name="LocalNormal">The face struck, in the part's own space.</param>
public readonly record struct BodyHit(BodyPart Part, float Distance, Vector3 LocalPoint, Vector3 LocalNormal);

/// <summary>
/// Hit zones: each bone's block, placed by the same pose that draws it, so a shot lands where the body is
/// seen to be. (PolyGunner's lesson: a claw couldn't be hit because its hit shape sat at the shoulder.)
/// </summary>
public static class HitZones
{
    /// <summary>The zone a part belongs to.</summary>
    public static HitZone ZoneOf(BodyPart part) => part switch
    {
        BodyPart.Head => HitZone.Head,
        BodyPart.Hat => HitZone.Hat,
        BodyPart.Torso or BodyPart.Pelvis => HitZone.Torso,
        _ => HitZone.Limb,
    };

    /// <summary>How much of a shot's damage a zone takes.</summary>
    public static float DamageScale(HitZone zone) => zone switch
    {
        HitZone.Head => 4f,
        HitZone.Torso => 1f,
        HitZone.Limb => 0.5f,
        _ => 0f,
    };

    /// <summary>The nearest part of a posed body that a ray strikes.</summary>
    /// <param name="skeleton">The build.</param>
    /// <param name="parts">Each part's place in the world, from <see cref="Pose.PlaceParts"/>.</param>
    /// <param name="origin">Where the ray starts.</param>
    /// <param name="direction">Unit direction.</param>
    /// <param name="maxDistance">How far to look.</param>
    /// <param name="hatOn">Whether the hat is still worn; a lost hat can't be hit here.</param>
    /// <param name="hit">The hit, when the result is true.</param>
    public static bool RayCast(
        Skeleton skeleton, ReadOnlySpan<Matrix4x4> parts, Vector3 origin, Vector3 direction, float maxDistance,
        bool hatOn, out BodyHit hit)
    {
        hit = default;
        float nearest = maxDistance;
        bool found = false;
        for (int i = 0; i < Skeleton.PartCount; i++)
        {
            // No hat, no hit there; and a build without a skirt has nothing where one would hang.
            if ((i == (int)BodyPart.Hat && !hatOn) || (i == (int)BodyPart.Skirt && !skeleton.HasSkirt)
                || !Matrix4x4.Invert(parts[i], out Matrix4x4 toLocal))
            {
                continue;
            }

            // Parts are placed by turns and moves only, so distances are the same in the part's own space.
            Vector3 localOrigin = Vector3.Transform(origin, toLocal);
            Vector3 localDirection = Vector3.TransformNormal(direction, toLocal);
            Bone bone = skeleton.Bones[i];
            if (RayBox(localOrigin, localDirection, bone.BoxMin, bone.BoxMax, out float distance, out Vector3 normal) && distance < nearest)
            {
                nearest = distance;
                hit = new BodyHit(bone.Part, distance, localOrigin + localDirection * distance, normal);
                found = true;
            }
        }

        return found;
    }

    /// <summary>Slab test: where a ray enters an axis-aligned box from outside, and through which face.</summary>
    private static bool RayBox(Vector3 origin, Vector3 direction, Vector3 min, Vector3 max, out float distance, out Vector3 normal)
    {
        distance = 0f;
        normal = default;
        float enter = float.MinValue, leave = float.MaxValue;
        int enterAxis = -1;
        for (int axis = 0; axis < 3; axis++)
        {
            float o = axis == 0 ? origin.X : axis == 1 ? origin.Y : origin.Z;
            float d = axis == 0 ? direction.X : axis == 1 ? direction.Y : direction.Z;
            float low = axis == 0 ? min.X : axis == 1 ? min.Y : min.Z;
            float high = axis == 0 ? max.X : axis == 1 ? max.Y : max.Z;
            if (MathF.Abs(d) < 1e-9f)
            {
                if (o < low || o > high)
                {
                    return false;
                }

                continue;
            }

            float t0 = (low - o) / d, t1 = (high - o) / d;
            if (t0 > t1)
            {
                (t0, t1) = (t1, t0);
            }

            if (t0 > enter)
            {
                enter = t0;
                enterAxis = axis;
            }

            leave = MathF.Min(leave, t1);
            if (enter > leave)
            {
                return false;
            }
        }

        if (enter < 0f || enterAxis < 0)
        {
            return false;
        }

        distance = enter;
        float sign = (enterAxis == 0 ? direction.X : enterAxis == 1 ? direction.Y : direction.Z) > 0f ? -1f : 1f;
        normal = enterAxis == 0 ? new Vector3(sign, 0f, 0f) : enterAxis == 1 ? new Vector3(0f, sign, 0f) : new Vector3(0f, 0f, sign);
        return true;
    }
}
