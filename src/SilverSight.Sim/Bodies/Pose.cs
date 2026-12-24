using System.Numerics;

namespace SilverSight.Sim.Bodies;

/// <summary>
/// How a skeleton is held at one moment: a turn for every joint, plus how far the hips are moved from their
/// standing place (down for a kneel). Poses blend, which is all the animation there is (BRIEF §4).
/// </summary>
/// <remarks>
/// Turns are given as pitch, yaw and roll in degrees. Positive pitch swings a hanging limb forward, so a
/// knee bends with a negative pitch on the shin and an elbow with a positive one on the forearm. Positive
/// roll swings a hanging limb towards the character's right: the right arm lifts outwards with positive
/// roll, the left with negative.
/// </remarks>
public sealed class Pose
{
    private readonly Quaternion[] _turns = new Quaternion[Skeleton.PartCount];

    /// <summary>Creates a pose standing straight with every joint at rest.</summary>
    public Pose() => Array.Fill(_turns, Quaternion.Identity);

    /// <summary>How far the hips are from their standing place, in the character's own space.</summary>
    public Vector3 HipOffset { get; set; }

    /// <summary>The turn at a part's joint.</summary>
    public Quaternion this[BodyPart part]
    {
        get => _turns[(int)part];
        set => _turns[(int)part] = value;
    }

    /// <summary>Sets a joint's turn in degrees and returns this pose, so a pose can be written as a chain.</summary>
    public Pose Turn(BodyPart part, float pitch = 0f, float yaw = 0f, float roll = 0f)
    {
        const float toRadians = MathF.PI / 180f;
        _turns[(int)part] = Quaternion.CreateFromYawPitchRoll(yaw * toRadians, pitch * toRadians, roll * toRadians);
        return this;
    }

    /// <summary>Moves the hips and returns this pose.</summary>
    public Pose Hips(float x = 0f, float y = 0f, float z = 0f)
    {
        HipOffset = new Vector3(x, y, z);
        return this;
    }

    /// <summary>Copies another pose into this one.</summary>
    public void CopyFrom(Pose other)
    {
        other._turns.CopyTo(_turns, 0);
        HipOffset = other.HipOffset;
    }

    /// <summary>The same pose with left and right swapped.</summary>
    public Pose Mirrored()
    {
        Pose mirrored = new() { HipOffset = HipOffset with { X = -HipOffset.X } };
        for (int i = 0; i < Skeleton.PartCount; i++)
        {
            // Reflecting in the plane between left and right keeps pitch and reverses yaw and roll.
            Quaternion q = _turns[i];
            mirrored._turns[(int)Opposite((BodyPart)i)] = new Quaternion(q.X, -q.Y, -q.Z, q.W);
        }

        return mirrored;
    }

    /// <summary>
    /// Writes a blend of two poses into <paramref name="into"/>: 0 gives <paramref name="from"/>, 1 gives
    /// <paramref name="to"/>. Allocates nothing.
    /// </summary>
    public static void Blend(Pose from, Pose to, float amount, Pose into)
    {
        amount = Math.Clamp(amount, 0f, 1f);
        for (int i = 0; i < Skeleton.PartCount; i++)
        {
            into._turns[i] = Quaternion.Slerp(from._turns[i], to._turns[i], amount);
        }

        into.HipOffset = Vector3.Lerp(from.HipOffset, to.HipOffset, amount);
    }

    /// <summary>
    /// Blends some parts of this pose towards another's, leaving the rest alone: a raised gun laid over a
    /// walk. Allocates nothing.
    /// </summary>
    /// <param name="over">The pose to take the parts from.</param>
    /// <param name="amount">0 leaves this pose as it is; 1 takes the other's parts whole.</param>
    /// <param name="parts">Which parts.</param>
    public void Overlay(Pose over, float amount, ReadOnlySpan<BodyPart> parts)
    {
        amount = Math.Clamp(amount, 0f, 1f);
        foreach (BodyPart part in parts)
        {
            _turns[(int)part] = Quaternion.Slerp(_turns[(int)part], over._turns[(int)part], amount);
        }
    }

    /// <summary>
    /// Works out where every part is in the world for a pose.
    /// </summary>
    /// <param name="skeleton">The build.</param>
    /// <param name="root">Where the character stands: its feet on the ground, facing along its own −Z.</param>
    /// <param name="into">Receives one matrix per part, indexed by <see cref="BodyPart"/>, taking a point in the part's own space to the world.</param>
    public void PlaceParts(Skeleton skeleton, in Matrix4x4 root, Span<Matrix4x4> into)
    {
        for (int i = 0; i < Skeleton.PartCount; i++)
        {
            Bone bone = skeleton.Bones[i];

            // A skirt has no turn of its own in any clip: it swings part of the way with the legs, so a
            // stride or a kneel doesn't leave them sticking out of it.
            Quaternion own = i == (int)BodyPart.Skirt
                ? Quaternion.Slerp(
                    Quaternion.Identity,
                    Quaternion.Slerp(_turns[(int)BodyPart.UpperLegLeft], _turns[(int)BodyPart.UpperLegRight], 0.5f),
                    Skeleton.SkirtFollowsLegs)
                : _turns[i];
            Matrix4x4 turn = Matrix4x4.CreateFromQuaternion(own);
            if (i == (int)BodyPart.Pelvis)
            {
                Vector3 hips = HipOffset + new Vector3(0f, skeleton.HipHeight, 0f);
                into[i] = turn * Matrix4x4.CreateTranslation(hips) * root;
            }
            else
            {
                // Parents come first in the enum, so the parent's matrix is already there.
                into[i] = turn * Matrix4x4.CreateTranslation(bone.Joint) * into[(int)bone.Parent];
            }
        }
    }

    private static BodyPart Opposite(BodyPart part) => part switch
    {
        BodyPart.UpperArmLeft => BodyPart.UpperArmRight,
        BodyPart.LowerArmLeft => BodyPart.LowerArmRight,
        BodyPart.HandLeft => BodyPart.HandRight,
        BodyPart.UpperArmRight => BodyPart.UpperArmLeft,
        BodyPart.LowerArmRight => BodyPart.LowerArmLeft,
        BodyPart.HandRight => BodyPart.HandLeft,
        BodyPart.UpperLegLeft => BodyPart.UpperLegRight,
        BodyPart.LowerLegLeft => BodyPart.LowerLegRight,
        BodyPart.FootLeft => BodyPart.FootRight,
        BodyPart.UpperLegRight => BodyPart.UpperLegLeft,
        BodyPart.LowerLegRight => BodyPart.LowerLegLeft,
        BodyPart.FootRight => BodyPart.FootLeft,
        _ => part,
    };
}
