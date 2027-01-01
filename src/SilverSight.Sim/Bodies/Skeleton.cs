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
    /// <summary>
    /// A skirt, or the skirts of a long coat: one part hanging from the hips. Only some builds have one; on
    /// the rest its block is empty, and nothing is drawn or hit there.
    /// </summary>
    Skirt,
}

/// <summary>Which body a character has (LOOKS.md): the proportions, not the clothes.</summary>
public enum BodyBuild
{
    /// <summary>A man, about 1.8 m tall.</summary>
    Man,
    /// <summary>A woman: the same joints at the same heights, so every pose fits, but narrower and lighter.</summary>
    Woman,
    /// <summary>A mammoth of a man, in plate: the same joints at the same heights, and half as broad again (BlitzKrieg).</summary>
    Giant,
}

/// <summary>How long a skirt or a coat's skirts hang.</summary>
public enum SkirtLength
{
    /// <summary>None: trousers.</summary>
    None,
    /// <summary>To the knee.</summary>
    Knee,
    /// <summary>To the ankle.</summary>
    Long,
    /// <summary>Over the hips and no further: a parka (SURFACE).</summary>
    Hip,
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
    public const int PartCount = 17;

    /// <summary>How far a skirt swings with the legs: half the mean turn of the two thighs. A first guess.</summary>
    public const float SkirtFollowsLegs = 0.5f;

    private static readonly Skeleton[] Builds = CreateAll();
    private readonly Bone[] _bones;

    private Skeleton(float hipHeight, Bone[] bones)
    {
        HipHeight = hipHeight;
        _bones = bones;
        HasSkirt = bones[(int)BodyPart.Skirt].BoxMin != bones[(int)BodyPart.Skirt].BoxMax;
    }

    /// <summary>An average man, about 1.8 m tall. A first guess at proportions.</summary>
    public static Skeleton Human => Builds[0];

    /// <summary>True when this build wears a skirt part: it is drawn, and can be hit.</summary>
    public bool HasSkirt { get; }

    /// <summary>The skeleton for a body and what hangs from its hips. All are made once and shared.</summary>
    public static Skeleton For(BodyBuild build, SkirtLength skirt) => Builds[(int)build * SkirtCount + (int)skirt];

    /// <summary>How many lengths of skirt there are.</summary>
    private const int SkirtCount = (int)SkirtLength.Hip + 1;

    private static Skeleton[] CreateAll()
    {
        BodyBuild[] builds = Enum.GetValues<BodyBuild>();
        Skeleton[] all = new Skeleton[builds.Length * SkirtCount];
        foreach (BodyBuild build in builds)
        {
            foreach (SkirtLength skirt in Enum.GetValues<SkirtLength>())
            {
                all[(int)build * SkirtCount + (int)skirt] = Create(build, skirt);
            }
        }

        return all;
    }

    /// <summary>Height of the pelvis joint above the feet when standing straight.</summary>
    public float HipHeight { get; }

    /// <summary>The parts, indexed by <see cref="BodyPart"/>.</summary>
    public IReadOnlyList<Bone> Bones => _bones;

    /// <summary>The bone for a part.</summary>
    public Bone this[BodyPart part] => _bones[(int)part];

    private static Skeleton Create(BodyBuild build, SkirtLength skirt)
    {
        // Lengths are the same for every build, so joints sit at the same heights and one set of poses
        // fits them all. Only widths and depths change.
        const float thigh = 0.43f, shin = 0.38f, foot = 0.08f, hipDrop = 0.08f;
        const float upperArm = 0.3f, forearm = 0.27f, chest = 0.46f;
        bool woman = build == BodyBuild.Woman;

        // First guesses, all of them, until seen beside a man in play.
        float shoulders = woman ? 0.17f : 0.2f, chestDepth = woman ? 0.115f : 0.13f, waist = woman ? 0.7f : 0.78f;
        float hips = woman ? 0.165f : 0.17f, hipDepth = woman ? 0.105f : 0.11f;
        float armOut = woman ? 0.218f : 0.255f, upperArmHalf = woman ? 0.047f : 0.058f, forearmHalf = woman ? 0.039f : 0.048f;
        float handHalf = woman ? 0.034f : 0.04f, handDepth = woman ? 0.043f : 0.05f;
        float legOut = woman ? 0.085f : 0.09f, thighHalf = woman ? 0.076f : 0.082f, thighDepth = woman ? 0.082f : 0.09f;
        float shinHalf = woman ? 0.056f : 0.065f, shinDepth = woman ? 0.064f : 0.075f;
        float footHalf = woman ? 0.05f : 0.06f, footFront = woman ? 0.17f : 0.2f, footBack = woman ? 0.06f : 0.07f;
        float headHalf = woman ? 0.095f : 0.1f, headDepth = woman ? 0.105f : 0.11f, jaw = woman ? 0.68f : 0.74f;
        if (build == BodyBuild.Giant)
        {
            // First guesses, from stills. His head hardly grows, which is what makes the rest of him look the size it is.
            (shoulders, chestDepth, waist, hips, hipDepth) = (0.32f, 0.215f, 0.88f, 0.255f, 0.18f);
            (armOut, upperArmHalf, forearmHalf, handHalf, handDepth) = (0.4f, 0.098f, 0.088f, 0.062f, 0.072f);
            (legOut, thighHalf, thighDepth, shinHalf, shinDepth) = (0.135f, 0.122f, 0.13f, 0.1f, 0.11f);
            (footHalf, footFront, footBack, headHalf, headDepth, jaw) = (0.085f, 0.24f, 0.1f, 0.11f, 0.12f, 0.88f);
        }

        // Shaping (play-test, R3): parts taper and have their corners cut, so a figure reads as a person
        // rather than a stack of boxes. The blocks themselves are unchanged; hit zones will use them.
        Bone Arm(BodyPart part, BodyPart parent, Vector3 joint, float length, float half, float top, float bottom) =>
            new(part, parent, joint, new Vector3(-half, -length, -half - 0.005f), new Vector3(half, 0.02f, half + 0.005f), top, bottom, Rounded: true);

        Bone[] bones = new Bone[PartCount];
        void Add(Bone bone) => bones[(int)bone.Part] = bone;

        Add(new Bone(BodyPart.Pelvis, BodyPart.Pelvis, Vector3.Zero, new Vector3(-hips, -0.1f, -hipDepth), new Vector3(hips, 0.1f, hipDepth), 0.92f, 1f, Rounded: true));
        Add(new Bone(BodyPart.Torso, BodyPart.Pelvis, new Vector3(0f, 0.1f, 0f), new Vector3(-shoulders, 0f, -chestDepth), new Vector3(shoulders, chest, chestDepth), 1f, waist, Rounded: true));
        Add(new Bone(BodyPart.Head, BodyPart.Torso, new Vector3(0f, chest, 0f), new Vector3(-headHalf, 0.02f, -headDepth), new Vector3(headHalf, 0.27f, headDepth), 0.96f, jaw, Rounded: true));
        Add(new Bone(BodyPart.Hat, BodyPart.Head, new Vector3(0f, 0.2f, 0f), new Vector3(-headHalf - 0.012f, 0f, -headDepth - 0.012f), new Vector3(headHalf + 0.012f, 0.1f, headDepth + 0.012f), 0.9f, 1f, Rounded: true));

        // The skirt hangs from just under the waist and flares to its hem, wide enough that a walking
        // leg stays inside it. A long one stops just clear of the floor.
        Add(skirt switch
        {
            SkirtLength.Knee => new Bone(BodyPart.Skirt, BodyPart.Pelvis, new Vector3(0f, 0.06f, 0f), new Vector3(-0.2f, -0.62f, -0.165f), new Vector3(0.2f, 0f, 0.165f), 0.86f, 1f, Rounded: true),
            SkirtLength.Long => new Bone(BodyPart.Skirt, BodyPart.Pelvis, new Vector3(0f, 0.06f, 0f), new Vector3(-0.29f, -0.99f, -0.27f), new Vector3(0.29f, 0f, 0.27f), 0.6f, 1f, Rounded: true),
            SkirtLength.Hip => new Bone(BodyPart.Skirt, BodyPart.Pelvis, new Vector3(0f, 0.06f, 0f), new Vector3(-0.21f, -0.32f, -0.16f), new Vector3(0.21f, 0f, 0.16f), 0.86f, 1f, Rounded: true),
            _ => new Bone(BodyPart.Skirt, BodyPart.Pelvis, Vector3.Zero, Vector3.Zero, Vector3.Zero),
        });

        foreach ((float side, BodyPart upper, BodyPart lower, BodyPart hand) in new[]
        {
            (-1f, BodyPart.UpperArmLeft, BodyPart.LowerArmLeft, BodyPart.HandLeft),
            (1f, BodyPart.UpperArmRight, BodyPart.LowerArmRight, BodyPart.HandRight),
        })
        {
            Add(Arm(upper, BodyPart.Torso, new Vector3(side * armOut, chest - 0.04f, 0f), upperArm, upperArmHalf, 1f, 0.8f));
            Add(Arm(lower, upper, new Vector3(0f, -upperArm, 0f), forearm, forearmHalf, 1f, 0.72f));
            Add(new Bone(hand, lower, new Vector3(0f, -forearm, 0f), new Vector3(-handHalf, -0.1f, -handDepth), new Vector3(handHalf, 0f, handDepth)));
        }

        foreach ((float side, BodyPart upper, BodyPart lower, BodyPart footPart) in new[]
        {
            (-1f, BodyPart.UpperLegLeft, BodyPart.LowerLegLeft, BodyPart.FootLeft),
            (1f, BodyPart.UpperLegRight, BodyPart.LowerLegRight, BodyPart.FootRight),
        })
        {
            Add(new Bone(upper, BodyPart.Pelvis, new Vector3(side * legOut, -hipDrop, 0f), new Vector3(-thighHalf, -thigh, -thighDepth), new Vector3(thighHalf, 0f, thighDepth), 1f, 0.76f, Rounded: true));
            Add(new Bone(lower, upper, new Vector3(0f, -thigh, 0f), new Vector3(-shinHalf, -shin, -shinDepth), new Vector3(shinHalf, 0f, shinDepth), 1f, 0.7f, Rounded: true));
            Add(new Bone(footPart, lower, new Vector3(0f, -shin, 0f), new Vector3(-footHalf, -foot, -footFront), new Vector3(footHalf, 0f, footBack)));
        }

        return new Skeleton(hipDrop + thigh + shin + foot, bones);
    }
}
