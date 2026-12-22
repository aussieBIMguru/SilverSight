using System.Numerics;

namespace SilverSight.Sim.Bodies;

/// <summary>The rigid parts a character is made of (BRIEF §4). Parents come before their children.</summary>
public enum BodyPart
{
    /// <summary>The root: everything hangs off it.</summary>
    Pelvis,
    /// <summary>Chest and stomach.</summary>
    Torso,
    /// <summary>Head.</summary>
    Head,
    /// <summary>Left upper arm.</summary>
    UpperArmLeft,
    /// <summary>Left forearm.</summary>
    LowerArmLeft,
    /// <summary>Left hand.</summary>
    HandLeft,
    /// <summary>Right upper arm.</summary>
    UpperArmRight,
    /// <summary>Right forearm.</summary>
    LowerArmRight,
    /// <summary>Right hand.</summary>
    HandRight,
    /// <summary>Left thigh.</summary>
    UpperLegLeft,
    /// <summary>Left shin.</summary>
    LowerLegLeft,
    /// <summary>Left foot.</summary>
    FootLeft,
    /// <summary>Right thigh.</summary>
    UpperLegRight,
    /// <summary>Right shin.</summary>
    LowerLegRight,
    /// <summary>Right foot.</summary>
    FootRight,
    /// <summary>A cap or helmet: its own part, sitting on the head, so it can be knocked off.</summary>
    Hat,
}

/// <summary>One part of a skeleton.</summary>
/// <param name="Part">Which part.</param>
/// <param name="Parent">The part it is jointed to; the pelvis is its own parent.</param>
/// <param name="Joint">Where its joint sits, in the parent's space, in metres.</param>
/// <param name="BoxMin">Lowest corner of its block, in its own space with the joint at the origin.</param>
/// <param name="BoxMax">Highest corner of its block.</param>
/// <param name="TopScale">How wide and deep its top end is, as a share of the block: under 1 tapers it.</param>
/// <param name="BottomScale">The same for its bottom end, so a thigh narrows to the knee and a head to the jaw.</param>
/// <param name="Rounded">Whether its corners are cut off, giving eight sides instead of four.</param>
public readonly record struct Bone(
    BodyPart Part, BodyPart Parent, Vector3 Joint, Vector3 BoxMin, Vector3 BoxMax,
    float TopScale = 1f, float BottomScale = 1f, bool Rounded = false);

/// <summary>
/// A character's build: blocks joined at joints. Local axes: +Y up, −Z forward, +X to the character's right;
/// a limb hangs down from its joint. Drawing and, later, hit zones both use these blocks, so a hit lands
/// where the body is drawn.
/// </summary>
public sealed class Skeleton
{
    /// <summary>Number of parts.</summary>
    public const int PartCount = 16;

    private readonly Bone[] _bones;

    private Skeleton(float hipHeight, Bone[] bones)
    {
        HipHeight = hipHeight;
        _bones = bones;
    }

    /// <summary>An average man, about 1.8 m tall. A first guess at proportions.</summary>
    public static Skeleton Human { get; } = CreateHuman();

    /// <summary>Height of the pelvis joint above the feet when standing straight.</summary>
    public float HipHeight { get; }

    /// <summary>The parts, indexed by <see cref="BodyPart"/>.</summary>
    public IReadOnlyList<Bone> Bones => _bones;

    /// <summary>The bone for a part.</summary>
    public Bone this[BodyPart part] => _bones[(int)part];

    private static Skeleton CreateHuman()
    {
        const float thigh = 0.43f, shin = 0.38f, foot = 0.08f, hipDrop = 0.08f;
        const float upperArm = 0.3f, forearm = 0.27f, chest = 0.46f;

        // Shaping (play-test, R3): parts taper and have their corners cut, so a figure reads as a person
        // rather than a stack of boxes. The blocks themselves are unchanged; hit zones will use them.
        Bone Arm(BodyPart part, BodyPart parent, Vector3 joint, float length, float half, float top, float bottom) =>
            new(part, parent, joint, new Vector3(-half, -length, -half - 0.005f), new Vector3(half, 0.02f, half + 0.005f), top, bottom, Rounded: true);

        Bone[] bones = new Bone[PartCount];
        void Add(Bone bone) => bones[(int)bone.Part] = bone;

        Add(new Bone(BodyPart.Pelvis, BodyPart.Pelvis, Vector3.Zero, new Vector3(-0.17f, -0.1f, -0.11f), new Vector3(0.17f, 0.1f, 0.11f), 0.92f, 1f, Rounded: true));
        Add(new Bone(BodyPart.Torso, BodyPart.Pelvis, new Vector3(0f, 0.1f, 0f), new Vector3(-0.2f, 0f, -0.13f), new Vector3(0.2f, chest, 0.13f), 1f, 0.78f, Rounded: true));
        Add(new Bone(BodyPart.Head, BodyPart.Torso, new Vector3(0f, chest, 0f), new Vector3(-0.1f, 0.02f, -0.11f), new Vector3(0.1f, 0.27f, 0.11f), 0.96f, 0.74f, Rounded: true));
        Add(new Bone(BodyPart.Hat, BodyPart.Head, new Vector3(0f, 0.2f, 0f), new Vector3(-0.112f, 0f, -0.122f), new Vector3(0.112f, 0.1f, 0.122f), 0.9f, 1f, Rounded: true));

        foreach ((float side, BodyPart upper, BodyPart lower, BodyPart hand) in new[]
        {
            (-1f, BodyPart.UpperArmLeft, BodyPart.LowerArmLeft, BodyPart.HandLeft),
            (1f, BodyPart.UpperArmRight, BodyPart.LowerArmRight, BodyPart.HandRight),
        })
        {
            Add(Arm(upper, BodyPart.Torso, new Vector3(side * 0.255f, chest - 0.04f, 0f), upperArm, 0.058f, 1f, 0.8f));
            Add(Arm(lower, upper, new Vector3(0f, -upperArm, 0f), forearm, 0.048f, 1f, 0.72f));
            Add(new Bone(hand, lower, new Vector3(0f, -forearm, 0f), new Vector3(-0.04f, -0.1f, -0.05f), new Vector3(0.04f, 0f, 0.05f)));
        }

        foreach ((float side, BodyPart upper, BodyPart lower, BodyPart footPart) in new[]
        {
            (-1f, BodyPart.UpperLegLeft, BodyPart.LowerLegLeft, BodyPart.FootLeft),
            (1f, BodyPart.UpperLegRight, BodyPart.LowerLegRight, BodyPart.FootRight),
        })
        {
            Add(new Bone(upper, BodyPart.Pelvis, new Vector3(side * 0.09f, -hipDrop, 0f), new Vector3(-0.082f, -thigh, -0.09f), new Vector3(0.082f, 0f, 0.09f), 1f, 0.76f, Rounded: true));
            Add(new Bone(lower, upper, new Vector3(0f, -thigh, 0f), new Vector3(-0.065f, -shin, -0.075f), new Vector3(0.065f, 0f, 0.075f), 1f, 0.7f, Rounded: true));
            Add(new Bone(footPart, lower, new Vector3(0f, -shin, 0f), new Vector3(-0.06f, -foot, -0.2f), new Vector3(0.06f, 0f, 0.07f)));
        }

        return new Skeleton(hipDrop + thigh + shin + foot, bones);
    }
}
