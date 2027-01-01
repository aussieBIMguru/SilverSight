namespace SilverSight.Sim.Bodies;

/// <summary>What a hit that doesn't kill makes a guard do.</summary>
public enum ReactionKind
{
    /// <summary>His hat was shot off: he ducks and looks up.</summary>
    HatOff,
    /// <summary>Hit in the chest: rocks back, a hand to the wound.</summary>
    Chest,
    /// <summary>Hit in the stomach: doubles over, both arms in.</summary>
    Stomach,
    /// <summary>Hit in the arm that doesn't hold the gun: grabs at it.</summary>
    OffArm,
    /// <summary>Hit in the gun arm or hand: he may drop the gun.</summary>
    GunArm,
    /// <summary>Hit in a leg: down on one knee.</summary>
    Leg,
    /// <summary>Hit from behind: arches his back and half turns.</summary>
    Behind,
    /// <summary>A heavy round: spun, or thrown back a step.</summary>
    BigHit,
    /// <summary>Clubbed while he was ready for it: staggers.</summary>
    Struck,
    /// <summary>A bullet in the head that didn't kill him: he reels, and does nothing else until it passes.</summary>
    HeadStagger,
    /// <summary>A dart is in him: he sways, and his knees are going.</summary>
    Groggy,
}

/// <summary>
/// The clips guards play when hit: reactions that pass, and falls that don't. All made by hand from a few
/// poses each (BRIEF §4: no physics). Angles and timings are first guesses, judged from pictures.
/// </summary>
/// <remarks>
/// Positive pitch swings a hanging limb forward, so it tips the torso and head <i>back</i>; bending forward
/// is negative. A character faces −Z, so hips moved to +Z have gone backwards.
/// </remarks>
public static class ReactionClips
{
    /// <summary>How far below standing the hips are when sitting or lying on the floor.</summary>
    private static readonly float ToFloor = 0.15f - Skeleton.Human.HipHeight;

    /// <summary>Hips this far below standing put both knees on the ground.</summary>
    private const float OnKneesDrop = -0.42f;

    // ── Poses the falls end in ────────────────────────────────────────────────────────────────────────

    private static readonly Pose OnBack = Poses.Down;

    private static readonly Pose OnBackArmsUp = new Pose()
        .Hips(y: ToFloor, z: 0.55f)
        .Turn(BodyPart.Pelvis, pitch: 90f)
        .Turn(BodyPart.Head, yaw: -30f)
        .Turn(BodyPart.UpperArmLeft, roll: -130f).Turn(BodyPart.LowerArmLeft, roll: -30f)
        .Turn(BodyPart.UpperArmRight, roll: 115f).Turn(BodyPart.LowerArmRight, pitch: 40f)
        .Turn(BodyPart.UpperLegLeft, roll: -14f).Turn(BodyPart.UpperLegRight, roll: 9f)
        .Turn(BodyPart.FootLeft, pitch: -40f).Turn(BodyPart.FootRight, pitch: -40f);

    private static readonly Pose OnFace = new Pose()
        .Hips(y: ToFloor, z: -0.5f)
        .Turn(BodyPart.Pelvis, pitch: -90f)
        .Turn(BodyPart.Head, yaw: 55f, pitch: 10f)

        // Face down, a forward swing of an arm would put it through the floor: they only move out sideways.
        .Turn(BodyPart.UpperArmLeft, roll: -72f).Turn(BodyPart.LowerArmLeft, roll: -48f)
        .Turn(BodyPart.UpperArmRight, roll: 26f).Turn(BodyPart.LowerArmRight, roll: 14f)
        .Turn(BodyPart.UpperLegLeft, roll: -8f).Turn(BodyPart.UpperLegRight, roll: 12f).Turn(BodyPart.LowerLegRight, pitch: -30f)
        .Turn(BodyPart.FootLeft, pitch: 50f).Turn(BodyPart.FootRight, pitch: 50f);

    private static readonly Pose OnSide = new Pose()
        .Hips(y: ToFloor + 0.03f, x: 0.25f)
        .Turn(BodyPart.Pelvis, roll: 86f, pitch: 8f)
        .Turn(BodyPart.Torso, pitch: -28f).Turn(BodyPart.Head, pitch: -18f, roll: 14f)
        .Turn(BodyPart.UpperArmLeft, pitch: 35f, roll: 20f).Turn(BodyPart.LowerArmLeft, pitch: 80f)
        .Turn(BodyPart.UpperArmRight, pitch: 50f).Turn(BodyPart.LowerArmRight, pitch: 60f)
        .Turn(BodyPart.UpperLegLeft, pitch: 62f).Turn(BodyPart.LowerLegLeft, pitch: -85f)
        .Turn(BodyPart.UpperLegRight, pitch: 38f).Turn(BodyPart.LowerLegRight, pitch: -60f);

    private static readonly Pose SatAgainstWall = new Pose()
        .Hips(y: ToFloor, z: 0.12f)
        .Turn(BodyPart.Pelvis, pitch: 12f)
        .Turn(BodyPart.Torso, pitch: 4f).Turn(BodyPart.Head, pitch: -34f, yaw: 16f)
        .Turn(BodyPart.UpperArmLeft, roll: -12f, pitch: 10f).Turn(BodyPart.LowerArmLeft, pitch: 20f)
        .Turn(BodyPart.UpperArmRight, roll: 14f, pitch: 14f).Turn(BodyPart.LowerArmRight, pitch: 25f)

        // Sat on the floor: one leg flat out in front, the other with its knee up.
        .Turn(BodyPart.UpperLegLeft, pitch: 90f, roll: -9f).Turn(BodyPart.UpperLegRight, pitch: 120f, roll: 10f)
        .Turn(BodyPart.LowerLegRight, pitch: -100f).Turn(BodyPart.FootLeft, pitch: -20f);

    // ── Poses on the way down ─────────────────────────────────────────────────────────────────────────

    private static readonly Pose OnKnees = new Pose()
        .Hips(y: OnKneesDrop)
        .Turn(BodyPart.Torso, pitch: -6f).Turn(BodyPart.Head, pitch: -22f)
        .Turn(BodyPart.UpperArmLeft, roll: -8f).Turn(BodyPart.UpperArmRight, roll: 8f)
        .Turn(BodyPart.LowerLegLeft, pitch: -92f).Turn(BodyPart.LowerLegRight, pitch: -92f)
        .Turn(BodyPart.FootLeft, pitch: -70f).Turn(BodyPart.FootRight, pitch: -70f);

    private static readonly Pose RockedBack = new Pose()
        .Hips(z: 0.12f, y: -0.03f)
        .Turn(BodyPart.Pelvis, pitch: 14f)
        .Turn(BodyPart.Torso, pitch: 16f).Turn(BodyPart.Head, pitch: 18f)
        .Turn(BodyPart.UpperArmLeft, roll: -50f, pitch: 20f).Turn(BodyPart.UpperArmRight, roll: 44f, pitch: 26f)
        .Turn(BodyPart.UpperLegLeft, pitch: 16f).Turn(BodyPart.UpperLegRight, pitch: 6f).Turn(BodyPart.LowerLegRight, pitch: -20f);

    private static readonly Pose HeadSnapped = new Pose()
        .Hips(z: 0.1f)
        .Turn(BodyPart.Pelvis, pitch: 10f)
        .Turn(BodyPart.Torso, pitch: 24f).Turn(BodyPart.Head, pitch: 52f)
        .Turn(BodyPart.UpperArmLeft, roll: -70f).Turn(BodyPart.UpperArmRight, roll: 64f)
        .Turn(BodyPart.UpperLegLeft, pitch: 18f).Turn(BodyPart.LowerLegLeft, pitch: -12f);

    private static readonly Pose Folded = new Pose()
        .Hips(y: -0.1f, z: 0.1f)
        .Turn(BodyPart.Torso, pitch: -52f).Turn(BodyPart.Head, pitch: -22f)
        .Turn(BodyPart.UpperArmLeft, pitch: 30f, roll: 32f).Turn(BodyPart.LowerArmLeft, pitch: 104f)
        .Turn(BodyPart.UpperArmRight, pitch: 30f, roll: -32f).Turn(BodyPart.LowerArmRight, pitch: 104f)
        .Turn(BodyPart.UpperLegLeft, pitch: 24f).Turn(BodyPart.LowerLegLeft, pitch: -40f)
        .Turn(BodyPart.UpperLegRight, pitch: 24f).Turn(BodyPart.LowerLegRight, pitch: -40f);

    private static readonly Pose FoldedLow = new Pose()
        .Hips(y: -0.3f, z: 0.12f)
        .Turn(BodyPart.Torso, pitch: -74f, yaw: 10f).Turn(BodyPart.Head, pitch: -30f)
        .Turn(BodyPart.UpperArmLeft, pitch: 34f, roll: 34f).Turn(BodyPart.LowerArmLeft, pitch: 110f)
        .Turn(BodyPart.UpperArmRight, pitch: 34f, roll: -34f).Turn(BodyPart.LowerArmRight, pitch: 110f)
        .Turn(BodyPart.UpperLegLeft, pitch: 55f).Turn(BodyPart.LowerLegLeft, pitch: -105f)
        .Turn(BodyPart.UpperLegRight, pitch: 55f).Turn(BodyPart.LowerLegRight, pitch: -105f);

    private static readonly Pose Twisted = new Pose()
        .Hips(y: -0.04f)
        .Turn(BodyPart.Pelvis, yaw: 95f)
        .Turn(BodyPart.Torso, yaw: 40f, pitch: 10f).Turn(BodyPart.Head, yaw: 30f, pitch: 20f)
        .Turn(BodyPart.UpperArmLeft, roll: -80f).Turn(BodyPart.UpperArmRight, roll: 70f, pitch: 30f)
        .Turn(BodyPart.UpperLegLeft, pitch: 24f).Turn(BodyPart.LowerLegLeft, pitch: -30f).Turn(BodyPart.UpperLegRight, pitch: -12f);

    /// <summary>On his back, but having turned as he fell: his head ends up the way he was facing.</summary>
    private static readonly Pose OnBackTurned = new Pose()
        .Hips(y: ToFloor, z: -0.45f, x: 0.2f)
        .Turn(BodyPart.Pelvis, pitch: 90f, yaw: 165f)
        .Turn(BodyPart.Head, yaw: 35f)
        .Turn(BodyPart.UpperArmLeft, roll: -75f).Turn(BodyPart.UpperArmRight, roll: 30f).Turn(BodyPart.LowerArmRight, pitch: 60f)
        .Turn(BodyPart.UpperLegLeft, roll: -16f, pitch: 20f).Turn(BodyPart.LowerLegLeft, pitch: -40f).Turn(BodyPart.UpperLegRight, roll: 8f)
        .Turn(BodyPart.FootLeft, pitch: -40f).Turn(BodyPart.FootRight, pitch: -40f);

    private static readonly Pose InTheAir = new Pose()
        .Hips(y: 0.12f, z: 0.55f)
        .Turn(BodyPart.Pelvis, pitch: 48f)
        .Turn(BodyPart.Torso, pitch: -20f).Turn(BodyPart.Head, pitch: -24f)
        .Turn(BodyPart.UpperArmLeft, pitch: 70f, roll: -30f).Turn(BodyPart.UpperArmRight, pitch: 70f, roll: 30f)
        .Turn(BodyPart.UpperLegLeft, pitch: 50f).Turn(BodyPart.LowerLegLeft, pitch: -30f)
        .Turn(BodyPart.UpperLegRight, pitch: 36f).Turn(BodyPart.LowerLegRight, pitch: -50f);

    private static readonly Pose Thrown = new Pose()
        .Hips(y: ToFloor, z: 1.5f)
        .Turn(BodyPart.Pelvis, pitch: 90f)
        .Turn(BodyPart.Head, yaw: 20f)
        .Turn(BodyPart.UpperArmLeft, roll: -95f).Turn(BodyPart.UpperArmRight, roll: 80f).Turn(BodyPart.LowerArmRight, pitch: 35f)
        .Turn(BodyPart.UpperLegLeft, roll: -20f, pitch: 25f).Turn(BodyPart.LowerLegLeft, pitch: -45f).Turn(BodyPart.UpperLegRight, roll: 16f)
        .Turn(BodyPart.FootLeft, pitch: -40f).Turn(BodyPart.FootRight, pitch: -40f);

    private static readonly Pose BackToWall = new Pose()
        .Hips(z: 0.12f, y: -0.05f)
        .Turn(BodyPart.Pelvis, pitch: 6f)
        .Turn(BodyPart.Torso, pitch: 6f).Turn(BodyPart.Head, pitch: 20f)
        .Turn(BodyPart.UpperArmLeft, roll: -30f).Turn(BodyPart.UpperArmRight, roll: 30f)
        .Turn(BodyPart.UpperLegLeft, pitch: 12f).Turn(BodyPart.LowerLegLeft, pitch: -16f)
        .Turn(BodyPart.UpperLegRight, pitch: 12f).Turn(BodyPart.LowerLegRight, pitch: -16f);

    private static readonly Pose HalfDownWall = new Pose()
        .Hips(z: 0.12f, y: ToFloor * 0.55f)
        .Turn(BodyPart.Pelvis, pitch: 10f)
        .Turn(BodyPart.Head, pitch: -10f, yaw: 10f)
        .Turn(BodyPart.UpperArmLeft, roll: -18f).Turn(BodyPart.UpperArmRight, roll: 18f)
        .Turn(BodyPart.UpperLegLeft, pitch: 64f).Turn(BodyPart.LowerLegLeft, pitch: -100f)
        .Turn(BodyPart.UpperLegRight, pitch: 56f).Turn(BodyPart.LowerLegRight, pitch: -88f);

    private static readonly Pose ReachingForRadio = new Pose()
        .Hips(y: OnKneesDrop)
        .Turn(BodyPart.Torso, pitch: -18f, yaw: -10f).Turn(BodyPart.Head, pitch: -30f, yaw: 20f)
        .Turn(BodyPart.UpperArmLeft, pitch: 58f, roll: 34f).Turn(BodyPart.LowerArmLeft, pitch: 118f)
        .Turn(BodyPart.UpperArmRight, roll: 16f, pitch: -8f)
        .Turn(BodyPart.LowerLegLeft, pitch: -92f).Turn(BodyPart.LowerLegRight, pitch: -92f)
        .Turn(BodyPart.FootLeft, pitch: -70f).Turn(BodyPart.FootRight, pitch: -70f);

    private static readonly Pose Buckling = new Pose()
        .Hips(y: -0.22f, x: 0.06f)
        .Turn(BodyPart.Torso, pitch: -14f, roll: 10f).Turn(BodyPart.Head, roll: 18f, pitch: -10f)
        .Turn(BodyPart.UpperArmLeft, roll: -20f).Turn(BodyPart.UpperArmRight, roll: 26f)
        .Turn(BodyPart.UpperLegLeft, pitch: 40f).Turn(BodyPart.LowerLegLeft, pitch: -78f)
        .Turn(BodyPart.UpperLegRight, pitch: 28f).Turn(BodyPart.LowerLegRight, pitch: -62f);

    // ── Reactions ─────────────────────────────────────────────────────────────────────────────────────

    private static readonly Pose ChestA = new Pose()
        .Hips(z: 0.08f)
        .Turn(BodyPart.Torso, pitch: 14f).Turn(BodyPart.Head, pitch: -12f)
        .Turn(BodyPart.UpperArmLeft, pitch: 42f, roll: 36f).Turn(BodyPart.LowerArmLeft, pitch: 116f)
        .Turn(BodyPart.UpperArmRight, roll: 16f)
        .Turn(BodyPart.UpperLegRight, pitch: -12f).Turn(BodyPart.LowerLegRight, pitch: -10f);

    private static readonly Pose ChestB = new Pose()
        .Hips(z: 0.06f, x: -0.04f)
        .Turn(BodyPart.Torso, pitch: 10f, yaw: 26f).Turn(BodyPart.Head, pitch: -8f, yaw: -20f)
        .Turn(BodyPart.UpperArmLeft, pitch: 36f, roll: 30f).Turn(BodyPart.LowerArmLeft, pitch: 110f)
        .Turn(BodyPart.UpperArmRight, roll: 42f, pitch: -10f)
        .Turn(BodyPart.UpperLegLeft, pitch: -10f).Turn(BodyPart.LowerLegLeft, pitch: -12f);

    private static readonly Pose StomachB = new Pose()
        .Hips(y: -0.14f, z: 0.12f, x: 0.04f)
        .Turn(BodyPart.Torso, pitch: -44f, yaw: 16f).Turn(BodyPart.Head, pitch: -10f, yaw: -14f)
        .Turn(BodyPart.UpperArmLeft, pitch: 28f, roll: 34f).Turn(BodyPart.LowerArmLeft, pitch: 100f)
        .Turn(BodyPart.UpperArmRight, pitch: 22f, roll: -20f).Turn(BodyPart.LowerArmRight, pitch: 90f)
        .Turn(BodyPart.UpperLegLeft, pitch: 34f).Turn(BodyPart.LowerLegLeft, pitch: -56f)
        .Turn(BodyPart.UpperLegRight, pitch: 14f).Turn(BodyPart.LowerLegRight, pitch: -26f);

    private static readonly Pose OffArmA = new Pose()
        .Turn(BodyPart.Torso, yaw: 22f, pitch: 6f).Turn(BodyPart.Head, yaw: 24f, pitch: -10f)
        .Turn(BodyPart.UpperArmLeft, pitch: -26f, roll: -28f).Turn(BodyPart.LowerArmLeft, pitch: 30f)
        .Turn(BodyPart.UpperLegLeft, pitch: -10f).Turn(BodyPart.LowerLegLeft, pitch: -8f);

    private static readonly Pose OffArmB = new Pose()
        .Hips(y: -0.05f)
        .Turn(BodyPart.Torso, pitch: -14f, roll: -8f).Turn(BodyPart.Head, yaw: 30f, pitch: -16f)
        .Turn(BodyPart.UpperArmLeft, pitch: 40f, roll: 22f).Turn(BodyPart.LowerArmLeft, pitch: 96f)
        .Turn(BodyPart.UpperLegLeft, pitch: 12f).Turn(BodyPart.LowerLegLeft, pitch: -20f);

    private static readonly Pose GunArmA = new Pose()
        .Turn(BodyPart.Torso, yaw: -26f, pitch: 8f).Turn(BodyPart.Head, yaw: -22f, pitch: -10f)
        .Turn(BodyPart.UpperArmRight, pitch: -28f, roll: 34f).Turn(BodyPart.LowerArmRight, pitch: 24f)
        .Turn(BodyPart.UpperArmLeft, pitch: 46f, roll: 42f).Turn(BodyPart.LowerArmLeft, pitch: 84f)
        .Turn(BodyPart.UpperLegRight, pitch: -10f).Turn(BodyPart.LowerLegRight, pitch: -8f);

    private static readonly Pose GunArmB = new Pose()
        .Hips(y: -0.05f)
        .Turn(BodyPart.Torso, pitch: -16f, roll: 8f).Turn(BodyPart.Head, yaw: -30f, pitch: -16f)
        .Turn(BodyPart.UpperArmRight, pitch: 48f, roll: -24f).Turn(BodyPart.LowerArmRight, pitch: 118f)
        .Turn(BodyPart.UpperArmLeft, pitch: 50f, roll: 40f).Turn(BodyPart.LowerArmLeft, pitch: 96f)
        .Turn(BodyPart.UpperLegRight, pitch: 12f).Turn(BodyPart.LowerLegRight, pitch: -20f);

    private static readonly Pose BehindA = new Pose()
        .Hips(z: -0.1f)
        .Turn(BodyPart.Pelvis, pitch: -6f)
        .Turn(BodyPart.Torso, pitch: 24f).Turn(BodyPart.Head, pitch: 20f)
        .Turn(BodyPart.UpperArmLeft, roll: -44f, pitch: -20f).Turn(BodyPart.UpperArmRight, roll: 40f, pitch: -16f)
        .Turn(BodyPart.UpperLegLeft, pitch: 18f).Turn(BodyPart.LowerLegLeft, pitch: -10f);

    private static readonly Pose BehindB = new Pose()
        .Hips(z: -0.08f, x: 0.04f)
        .Turn(BodyPart.Pelvis, yaw: 20f)
        .Turn(BodyPart.Torso, pitch: 20f, yaw: 36f).Turn(BodyPart.Head, pitch: 10f, yaw: 30f)
        .Turn(BodyPart.UpperArmLeft, roll: -30f, pitch: -24f).Turn(BodyPart.UpperArmRight, roll: 48f, pitch: 10f)
        .Turn(BodyPart.UpperLegRight, pitch: 20f).Turn(BodyPart.LowerLegRight, pitch: -14f);

    private static readonly Pose SpunRound = new Pose()
        .Hips(y: -0.08f, z: 0.25f, x: 0.1f)
        .Turn(BodyPart.Pelvis, yaw: 120f, pitch: 8f)
        .Turn(BodyPart.Torso, yaw: 40f, pitch: -10f).Turn(BodyPart.Head, yaw: 30f)
        .Turn(BodyPart.UpperArmLeft, roll: -85f).Turn(BodyPart.UpperArmRight, roll: 60f, pitch: 30f)
        .Turn(BodyPart.UpperLegLeft, pitch: 30f).Turn(BodyPart.LowerLegLeft, pitch: -40f).Turn(BodyPart.UpperLegRight, pitch: -14f);

    private static readonly Pose ThrownBackAStep = new Pose()
        .Hips(y: -0.12f, z: 0.5f)
        .Turn(BodyPart.Pelvis, pitch: 22f)
        .Turn(BodyPart.Torso, pitch: -8f).Turn(BodyPart.Head, pitch: -14f)
        .Turn(BodyPart.UpperArmLeft, pitch: 62f, roll: -26f).Turn(BodyPart.UpperArmRight, pitch: 58f, roll: 26f)
        .Turn(BodyPart.UpperLegLeft, pitch: 44f).Turn(BodyPart.LowerLegLeft, pitch: -50f)
        .Turn(BodyPart.UpperLegRight, pitch: 4f).Turn(BodyPart.LowerLegRight, pitch: -30f);

    private static readonly Pose Ducked = new Pose()
        .Hips(y: -0.14f)
        .Turn(BodyPart.Torso, pitch: -20f).Turn(BodyPart.Head, pitch: 26f)
        .Turn(BodyPart.UpperArmLeft, roll: -22f, pitch: 20f).Turn(BodyPart.LowerArmLeft, pitch: 40f)
        .Turn(BodyPart.UpperArmRight, roll: 22f, pitch: 20f).Turn(BodyPart.LowerArmRight, pitch: 40f)
        .Turn(BodyPart.UpperLegLeft, pitch: 26f).Turn(BodyPart.LowerLegLeft, pitch: -46f)
        .Turn(BodyPart.UpperLegRight, pitch: 26f).Turn(BodyPart.LowerLegRight, pitch: -46f);

    private static readonly Pose HandToHead = new Pose()
        .Hips(y: -0.08f)
        .Turn(BodyPart.Torso, pitch: -10f, yaw: -12f).Turn(BodyPart.Head, pitch: 16f, yaw: 20f)
        .Turn(BodyPart.UpperArmLeft, roll: -128f, pitch: 30f).Turn(BodyPart.LowerArmLeft, roll: -80f)
        .Turn(BodyPart.UpperLegLeft, pitch: 16f).Turn(BodyPart.LowerLegLeft, pitch: -30f)
        .Turn(BodyPart.UpperLegRight, pitch: 16f).Turn(BodyPart.LowerLegRight, pitch: -30f);

    private static readonly Pose Staggered = new Pose()
        .Hips(x: 0.16f, y: -0.06f)
        .Turn(BodyPart.Torso, roll: 16f, pitch: -8f).Turn(BodyPart.Head, roll: 24f, yaw: -14f)
        .Turn(BodyPart.UpperArmLeft, roll: -46f).Turn(BodyPart.UpperArmRight, roll: 30f)
        .Turn(BodyPart.UpperLegRight, roll: 14f, pitch: 8f).Turn(BodyPart.LowerLegRight, pitch: -20f);

    /// <summary>His head knocked back, on his feet still.</summary>
    private static readonly Pose HeadRocked = new Pose()
        .Hips(z: 0.14f, y: -0.04f)
        .Turn(BodyPart.Pelvis, pitch: 6f)
        .Turn(BodyPart.Torso, pitch: 16f, yaw: 14f).Turn(BodyPart.Head, pitch: 38f, yaw: 16f)
        .Turn(BodyPart.UpperArmLeft, roll: -48f, pitch: 14f).Turn(BodyPart.UpperArmRight, roll: 40f, pitch: 10f)
        .Turn(BodyPart.UpperLegLeft, pitch: 14f).Turn(BodyPart.UpperLegRight, pitch: -8f).Turn(BodyPart.LowerLegRight, pitch: -18f);

    /// <summary>Bent forward, a hand to his head, his feet not quite under him.</summary>
    private static readonly Pose Reeling = new Pose()
        .Hips(y: -0.12f, x: 0.12f, z: 0.06f)
        .Turn(BodyPart.Torso, pitch: -26f, roll: 12f).Turn(BodyPart.Head, pitch: -20f, roll: 14f)
        .Turn(BodyPart.UpperArmLeft, roll: -112f, pitch: 34f).Turn(BodyPart.LowerArmLeft, roll: -128f)
        .Turn(BodyPart.UpperArmRight, roll: 26f, pitch: 12f)
        .Turn(BodyPart.UpperLegLeft, pitch: 26f).Turn(BodyPart.LowerLegLeft, pitch: -42f)
        .Turn(BodyPart.UpperLegRight, pitch: 10f, roll: 10f).Turn(BodyPart.LowerLegRight, pitch: -26f);

    /// <summary>
    /// The same, swaying the other way. Not <see cref="Reeling"/> mirrored: that puts the hand with the gun
    /// to his head, and a rifle in it points at the ceiling.
    /// </summary>
    private static readonly Pose ReelingAway = new Pose()
        .Hips(y: -0.12f, x: -0.12f, z: 0.08f)
        .Turn(BodyPart.Torso, pitch: -30f, roll: -12f).Turn(BodyPart.Head, pitch: -24f, roll: -14f)
        .Turn(BodyPart.UpperArmLeft, roll: -106f, pitch: 40f).Turn(BodyPart.LowerArmLeft, roll: -132f)
        .Turn(BodyPart.UpperArmRight, roll: 34f, pitch: 4f)
        .Turn(BodyPart.UpperLegRight, pitch: 26f).Turn(BodyPart.LowerLegRight, pitch: -42f)
        .Turn(BodyPart.UpperLegLeft, pitch: 10f, roll: -10f).Turn(BodyPart.LowerLegLeft, pitch: -26f);

    /// <summary>Seconds a bullet in the head that didn't kill leaves him reeling: time for a second shot (Gavin: "a second or so").</summary>
    public const float HeadStaggerSeconds = 1.1f;

    /// <summary>Nearly gone: head on the chest, arms hanging, knees giving.</summary>
    private static readonly Pose Drooping = new Pose()
        .Hips(y: -0.2f, x: 0.05f, z: 0.05f)
        .Turn(BodyPart.Torso, pitch: -32f, roll: 8f).Turn(BodyPart.Head, pitch: -42f, roll: 10f)
        .Turn(BodyPart.UpperArmLeft, roll: -10f, pitch: 30f).Turn(BodyPart.LowerArmLeft, pitch: 8f)
        .Turn(BodyPart.UpperArmRight, roll: 12f, pitch: 28f).Turn(BodyPart.LowerArmRight, pitch: 8f)
        .Turn(BodyPart.UpperLegLeft, pitch: 38f).Turn(BodyPart.LowerLegLeft, pitch: -72f)
        .Turn(BodyPart.UpperLegRight, pitch: 26f, roll: 6f).Turn(BodyPart.LowerLegRight, pitch: -58f);

    /// <summary>How long a man with a dart in him could sway for, in seconds, if it did not bring him down first.</summary>
    public const float GroggySeconds = 4f;

    /// <summary>Down on the right knee with the gun still in his hands: where a leg hit leaves him for a while.</summary>
    public static Pose OnOneKnee { get; } = new Pose()
        .Hips(y: -0.4f)
        .Turn(BodyPart.Torso, pitch: -12f).Turn(BodyPart.Head, pitch: 6f)
        .Turn(BodyPart.UpperLegLeft, pitch: 76f).Turn(BodyPart.LowerLegLeft, pitch: -76f)
        .Turn(BodyPart.UpperLegRight, pitch: -4f).Turn(BodyPart.LowerLegRight, pitch: -86f).Turn(BodyPart.FootRight, pitch: -88f)
        .Turn(BodyPart.UpperArmLeft, pitch: 38f, roll: 10f).Turn(BodyPart.LowerArmLeft, pitch: 46f)
        .Turn(BodyPart.UpperArmRight, pitch: 20f, roll: 8f).Turn(BodyPart.LowerArmRight, pitch: 30f);

    /// <summary>Held on one knee after a leg hit, on either knee.</summary>
    public static PoseClip KneeRight { get; } = PoseClip.Held("knee_right", OnOneKnee);

    /// <inheritdoc cref="KneeRight"/>
    public static PoseClip KneeLeft { get; } = PoseClip.Held("knee_left", OnOneKnee.Mirrored());

    /// <summary>Blinded by a flash: bent a little forward, both forearms across the eyes. The two poses sway about each other.</summary>
    private static readonly Pose EyesCovered = new Pose()
        .Hips(y: -0.08f, x: 0.06f)
        .Turn(BodyPart.Torso, pitch: -14f, roll: 5f).Turn(BodyPart.Head, pitch: -24f)
        .Turn(BodyPart.UpperArmLeft, pitch: 104f, roll: 14f).Turn(BodyPart.LowerArmLeft, pitch: 112f, roll: 22f)
        .Turn(BodyPart.UpperArmRight, pitch: 96f, roll: -14f).Turn(BodyPart.LowerArmRight, pitch: 118f, roll: -22f)
        .Turn(BodyPart.UpperLegLeft, pitch: 20f, roll: -6f).Turn(BodyPart.LowerLegLeft, pitch: -30f)
        .Turn(BodyPart.UpperLegRight, pitch: 8f, roll: 8f).Turn(BodyPart.LowerLegRight, pitch: -22f);

    /// <inheritdoc cref="EyesCovered"/>
    private static readonly Pose EyesCoveredSwayed = new Pose()
        .Hips(y: -0.11f, x: -0.07f, z: 0.05f)
        .Turn(BodyPart.Torso, pitch: -22f, roll: -7f, yaw: 14f).Turn(BodyPart.Head, pitch: -30f, yaw: -16f)
        .Turn(BodyPart.UpperArmLeft, pitch: 110f, roll: 18f).Turn(BodyPart.LowerArmLeft, pitch: 116f, roll: 24f)
        .Turn(BodyPart.UpperArmRight, pitch: 90f, roll: -10f).Turn(BodyPart.LowerArmRight, pitch: 122f, roll: -20f)
        .Turn(BodyPart.UpperLegLeft, pitch: 10f, roll: -10f).Turn(BodyPart.LowerLegLeft, pitch: -26f)
        .Turn(BodyPart.UpperLegRight, pitch: 24f, roll: 6f).Turn(BodyPart.LowerLegRight, pitch: -38f);

    /// <summary>Held while a flash's blindness lasts. A first guess.</summary>
    public static PoseClip Blinded { get; } = new("blinded", 1.7f, loops: true, (0f, EyesCovered), (0.8f, EyesCoveredSwayed));

    private static readonly PoseClip[][] Reactions =
    [
        [Passing("react_hat_a", 0.6f, Ducked), Passing("react_hat_b", 0.6f, HandToHead)],
        [Passing("react_chest_a", 0.6f, ChestA), Passing("react_chest_b", 0.6f, ChestB)],
        [Passing("react_stomach_a", 0.9f, Folded), Passing("react_stomach_b", 0.9f, StomachB)],
        [Passing("react_offarm_a", 0.6f, OffArmA), Passing("react_offarm_b", 0.6f, OffArmB)],
        [Passing("react_gunarm_a", 0.7f, GunArmA), Passing("react_gunarm_b", 0.7f, GunArmB)],
        [
            new PoseClip("react_leg_right", 0.5f, loops: false, (0f, Buckling), (0.3f, OnOneKnee)),
            new PoseClip("react_leg_left", 0.5f, loops: false, (0f, Buckling.Mirrored()), (0.3f, OnOneKnee.Mirrored())),
        ],
        [Passing("react_behind_a", 0.7f, BehindA), Passing("react_behind_b", 0.7f, BehindB)],
        [Passing("react_big_spin", 1f, SpunRound), Passing("react_big_back", 1f, ThrownBackAStep)],
        [Passing("react_struck_a", 0.7f, Staggered), Passing("react_struck_b", 0.7f, Staggered.Mirrored())],
        [
            new PoseClip("react_head_a", HeadStaggerSeconds, loops: false, (0f, HeadRocked), (0.18f, HeadRocked), (0.45f, Reeling), (HeadStaggerSeconds, Reeling)),
            new PoseClip("react_head_b", HeadStaggerSeconds, loops: false, (0f, HeadRocked.Mirrored()), (0.18f, HeadRocked.Mirrored()), (0.45f, ReelingAway), (HeadStaggerSeconds, ReelingAway)),
        ],
        [
            // Longer than any dart takes, so that he drops out of the last of it and never stands up straight again first.
            new PoseClip("react_groggy_a", GroggySeconds, loops: false, (0f, Poses.Stand), (0.35f, Reeling), (0.85f, ReelingAway), (1.35f, Drooping), (GroggySeconds, Drooping)),
            new PoseClip("react_groggy_b", GroggySeconds, loops: false, (0f, Poses.Stand), (0.35f, ReelingAway), (0.85f, Reeling), (1.35f, Drooping), (GroggySeconds, Drooping)),
        ],
    ];

    // ── Falls ─────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Straight back.</summary>
    public static PoseClip DeathBack { get; } = new("death_back", 0.75f, loops: false, (0f, RockedBack), (0.2f, RockedBack), (0.75f, OnBack));

    /// <summary>Forward onto his face.</summary>
    public static PoseClip DeathFront { get; } = new("death_front", 0.9f, loops: false, (0f, BehindA), (0.25f, Buckling), (0.9f, OnFace));

    /// <summary>His legs go and he crumples onto his side.</summary>
    public static PoseClip DeathCrumple { get; } = new("death_crumple", 0.9f, loops: false, (0f, Buckling), (0.35f, FoldedLow), (0.9f, OnSide));

    /// <summary>Spins and falls.</summary>
    public static PoseClip DeathSpin { get; } = new("death_spin", 1f, loops: false, (0f, Twisted), (0.3f, Twisted), (1f, OnBackTurned));

    /// <summary>Drops to his knees, stays there a moment, then goes down on his face.</summary>
    public static PoseClip DeathKnees { get; } = new("death_knees", 1.6f, loops: false, (0f, Buckling), (0.4f, OnKnees), (1f, OnKnees), (1.6f, OnFace));

    /// <summary>Clutches his stomach, folds, and rolls onto his side.</summary>
    public static PoseClip DeathFold { get; } = new("death_fold", 1.4f, loops: false, (0f, Folded), (0.4f, Folded), (0.85f, FoldedLow), (1.4f, OnSide));

    /// <summary>Slides down the wall behind him and sits.</summary>
    public static PoseClip DeathWall { get; } = new("death_wall", 1.3f, loops: false, (0f, BackToWall), (0.3f, BackToWall), (0.8f, HalfDownWall), (1.3f, SatAgainstWall));

    /// <summary>Over backwards from a head shot.</summary>
    public static PoseClip DeathHead { get; } = new("death_head", 0.6f, loops: false, (0f, HeadSnapped), (0.14f, HeadSnapped), (0.6f, OnBackArmsUp));

    /// <summary>A slow one: on his knees, reaching for his radio, before he slumps.</summary>
    public static PoseClip DeathRadio { get; } = new("death_radio", 2.2f, loops: false, (0f, Buckling), (0.5f, OnKnees), (1f, ReachingForRadio), (1.6f, ReachingForRadio), (2.2f, OnSide));

    /// <summary>Thrown off his feet by a heavy round.</summary>
    public static PoseClip DeathThrown { get; } = new("death_thrown", 0.7f, loops: false, (0f, RockedBack), (0.08f, RockedBack), (0.3f, InTheAir), (0.7f, Thrown));

    /// <summary>Knocked out from behind: pitches forward.</summary>
    public static PoseClip KnockedOutFront { get; } = new("ko_front", 0.8f, loops: false, (0f, Staggered), (0.2f, Buckling), (0.8f, OnFace));

    /// <summary>Knocked out: his legs go and he drops where he stands.</summary>
    public static PoseClip KnockedOutSide { get; } = new("ko_side", 0.85f, loops: false, (0f, Staggered.Mirrored()), (0.3f, FoldedLow), (0.85f, OnSide));

    /// <summary>Every fall, in a fixed order. A fall's place in this list is its number.</summary>
    public static IReadOnlyList<PoseClip> Deaths { get; } =
        [DeathBack, DeathFront, DeathCrumple, DeathSpin, DeathKnees, DeathFold, DeathWall, DeathHead, DeathRadio, DeathThrown];

    /// <summary>The two falls of a man knocked out by a blow.</summary>
    public static IReadOnlyList<PoseClip> KnockOuts { get; } = [KnockedOutFront, KnockedOutSide];

    /// <summary>Every clip here.</summary>
    public static IReadOnlyList<PoseClip> All { get; } =
        [.. Reactions.SelectMany(pair => pair), .. Deaths, .. KnockOuts, KneeRight, KneeLeft, Blinded];

    /// <summary>The versions of a reaction: always at least two, so two guards hit alike don't look alike.</summary>
    public static IReadOnlyList<PoseClip> Versions(ReactionKind kind) => Reactions[(int)kind];

    /// <summary>How far clear behind him a fall needs to be, in metres; 0 if it needs nothing.</summary>
    public static float RoomBehind(PoseClip fall) =>
        ReferenceEquals(fall, DeathThrown) ? 2.6f
        : ReferenceEquals(fall, DeathBack) || ReferenceEquals(fall, DeathHead) ? 1.6f
        : 0f;

    /// <summary>How far clear in front of him a fall needs to be, in metres; 0 if it needs nothing.</summary>
    public static float RoomInFront(PoseClip fall) =>
        ReferenceEquals(fall, DeathFront) || ReferenceEquals(fall, DeathKnees) || ReferenceEquals(fall, KnockedOutFront) || ReferenceEquals(fall, DeathSpin) ? 1.6f : 0f;

    /// <summary>
    /// A reaction that passes: he snaps into the pose, eases half-way out of it, and the rest of the way is
    /// the blend back to whatever he does next.
    /// </summary>
    private static PoseClip Passing(string name, float seconds, Pose peak)
    {
        Pose easing = new();
        Pose.Blend(peak, Poses.Stand, 0.45f, easing);
        return new PoseClip(name, seconds, loops: false, (0f, peak), (seconds * 0.4f, peak), (seconds, easing));
    }
}
