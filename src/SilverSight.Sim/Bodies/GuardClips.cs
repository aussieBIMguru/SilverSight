namespace SilverSight.Sim.Bodies;

/// <summary>A way of getting about: a looping clip and the ground one loop of it covers.</summary>
/// <param name="Clip">The clip: two steps, left then right.</param>
/// <param name="StrideMetres">
/// Metres covered in one loop. The clip is run at the speed that matches the ground actually covered, so a
/// planted foot stays where it was put.
/// </param>
public sealed record Gait(PoseClip Clip, float StrideMetres);

/// <summary>
/// The clips guards move with, and the arm poses laid over them. Angles are first guesses, judged from
/// pictures. Reactions and falls are in <c>ReactionClips</c>.
/// </summary>
public static class GuardClips
{
    /// <summary>Hip joint to the sole of the foot, in metres: what sets the length of a stride.</summary>
    private static readonly float LegLength = Skeleton.Human.HipHeight;

    /// <summary>How far the thigh swings either side of straight down in a walk, and in a run, in degrees.</summary>
    private const float WalkSwing = 24f;
    private const float RunSwing = 34f;

    /// <summary>A patrol walk.</summary>
    public static Gait Walk { get; } = new(
        Cycle("guard_walk", 1f, WalkSwing, lean: -2f, arm: 20f, elbow: 10f, lift: 24f, knee: -58f),
        StrideOf(WalkSwing));

    /// <summary>A run: longer strides, leaning in, elbows bent. The body is in the air between steps, so it covers more than the legs alone reach.</summary>
    public static Gait Run { get; } = new(
        Cycle("guard_run", 1f, RunSwing, lean: -12f, arm: 38f, elbow: 75f, lift: 46f, knee: -95f),
        StrideOf(RunSwing) * 1.3f);

    /// <summary>A limp, after a leg wound: short steps, the body rocking.</summary>
    public static Gait Limp { get; } = new(
        Cycle("guard_limp", 1f, 15f, lean: -6f, arm: 10f, elbow: 20f, lift: 14f, knee: -35f),
        StrideOf(15f));

    /// <summary>Arms for a gun carried ready across the body, muzzle down: laid over a walk when he is wary.</summary>
    public static Pose ReadyArms { get; } = new Pose()
        .Turn(BodyPart.UpperArmRight, pitch: 18f, roll: -6f).Turn(BodyPart.LowerArmRight, pitch: 62f)
        .Turn(BodyPart.UpperArmLeft, pitch: 44f, roll: 30f).Turn(BodyPart.LowerArmLeft, pitch: 58f);

    /// <summary>Arms for a gun half raised: pointing where he looks, but not yet at the shoulder.</summary>
    public static Pose HalfRaisedArms { get; } = new Pose()
        .Turn(BodyPart.UpperArmRight, pitch: 52f, roll: -8f).Turn(BodyPart.LowerArmRight, pitch: 30f)
        .Turn(BodyPart.UpperArmLeft, pitch: 58f, roll: 30f).Turn(BodyPart.LowerArmLeft, pitch: 40f);

    /// <summary>Arms for a gun aimed.</summary>
    public static Pose AimArms { get; } = new Pose()
        .Turn(BodyPart.UpperArmRight, pitch: 86f, roll: -8f).Turn(BodyPart.LowerArmRight, pitch: 4f)
        .Turn(BodyPart.UpperArmLeft, pitch: 70f, roll: 28f).Turn(BodyPart.LowerArmLeft, pitch: 26f);

    /// <summary>A sword at the run: the hilt by his right hip, the blade up and ahead of him (R62).</summary>
    public static Pose SwordCarriedArms { get; } = new Pose()
        .Turn(BodyPart.UpperArmRight, pitch: 20f, roll: -10f).Turn(BodyPart.LowerArmRight, pitch: 84f)
        .Turn(BodyPart.UpperArmLeft, pitch: 34f, roll: 34f).Turn(BodyPart.LowerArmLeft, pitch: 78f);

    /// <summary>It is over his head in both hands: the one thing the player has to see.</summary>
    public static Pose SwordRaisedArms { get; } = new Pose()
        .Turn(BodyPart.UpperArmRight, pitch: 158f, roll: -10f).Turn(BodyPart.LowerArmRight, pitch: 34f)
        .Turn(BodyPart.UpperArmLeft, pitch: 152f, roll: 16f).Turn(BodyPart.LowerArmLeft, pitch: 40f);

    /// <summary>It has come down.</summary>
    public static Pose SwordSwungArms { get; } = new Pose()
        .Turn(BodyPart.UpperArmRight, pitch: 44f, roll: -16f).Turn(BodyPart.LowerArmRight, pitch: 6f)
        .Turn(BodyPart.UpperArmLeft, pitch: 48f, roll: 30f).Turn(BodyPart.LowerArmLeft, pitch: 12f);

    /// <summary>Arms straight up: a man held at gunpoint.</summary>
    public static Pose HandsUpArms { get; } = new Pose()
        .Turn(BodyPart.UpperArmLeft, roll: -112f).Turn(BodyPart.LowerArmLeft, roll: -58f)
        .Turn(BodyPart.UpperArmRight, roll: 112f).Turn(BodyPart.LowerArmRight, roll: 58f);

    /// <summary>
    /// What a man does to pass the time at a post: a smoke, a stretch, warming his hands, scratching his
    /// neck, shading his eyes to look out to sea. The gun stays in his right hand, so the left does the work.
    /// </summary>
    public static IReadOnlyList<PoseClip> Habits { get; } =
    [
        Habit("habit_smoke", 4f, new Pose()
            .Turn(BodyPart.Head, pitch: -6f, yaw: 8f)
            .Turn(BodyPart.UpperArmLeft, pitch: 52f, roll: 24f).Turn(BodyPart.LowerArmLeft, pitch: 134f)
            .Turn(BodyPart.UpperArmRight, roll: 6f).Turn(BodyPart.LowerArmRight, pitch: 10f)),
        Habit("habit_stretch", 3.2f, new Pose()
            .Hips(y: 0.01f)
            .Turn(BodyPart.Torso, pitch: 12f).Turn(BodyPart.Head, pitch: 16f)
            .Turn(BodyPart.UpperArmLeft, roll: -150f).Turn(BodyPart.LowerArmLeft, roll: -20f)
            .Turn(BodyPart.UpperArmRight, roll: 140f).Turn(BodyPart.LowerArmRight, roll: 24f)),
        Habit("habit_warm", 3.6f, new Pose()
            .Turn(BodyPart.Torso, pitch: -7f).Turn(BodyPart.Head, pitch: -12f)
            .Turn(BodyPart.UpperArmLeft, pitch: 36f, roll: 26f).Turn(BodyPart.LowerArmLeft, pitch: 96f)
            .Turn(BodyPart.UpperArmRight, pitch: 36f, roll: -26f).Turn(BodyPart.LowerArmRight, pitch: 96f)),
        Habit("habit_scratch", 2.6f, new Pose()
            .Turn(BodyPart.Head, pitch: -10f, yaw: 16f)
            .Turn(BodyPart.UpperArmLeft, roll: -138f, pitch: 22f).Turn(BodyPart.LowerArmLeft, roll: -112f)
            .Turn(BodyPart.UpperArmRight, roll: 6f).Turn(BodyPart.LowerArmRight, pitch: 10f)),
        Habit("habit_look", 4.4f, new Pose()
            .Turn(BodyPart.Torso, pitch: -8f).Turn(BodyPart.Head, pitch: 6f)
            .Turn(BodyPart.UpperArmLeft, pitch: 82f, roll: 12f).Turn(BodyPart.LowerArmLeft, pitch: 122f)
            .Turn(BodyPart.UpperArmRight, roll: 6f).Turn(BodyPart.LowerArmRight, pitch: 10f)
            .Turn(BodyPart.UpperLegLeft, pitch: 8f).Turn(BodyPart.LowerLegLeft, pitch: -8f)),
    ];

    /// <summary>
    /// A roll to one side in a fight: down onto a shoulder, over, and up on a knee. The body is carried
    /// sideways by the mover while it plays.
    /// </summary>
    public static PoseClip Roll { get; } = new(
        "guard_roll", 0.75f, loops: false,
        (0f, new Pose()
            .Hips(y: -0.35f)
            .Turn(BodyPart.Torso, pitch: -40f).Turn(BodyPart.Head, pitch: -20f)
            .Turn(BodyPart.UpperLegLeft, pitch: 70f).Turn(BodyPart.LowerLegLeft, pitch: -110f)
            .Turn(BodyPart.UpperLegRight, pitch: 60f).Turn(BodyPart.LowerLegRight, pitch: -100f)
            .Turn(BodyPart.UpperArmLeft, pitch: 60f, roll: 20f).Turn(BodyPart.LowerArmLeft, pitch: 90f)
            .Turn(BodyPart.UpperArmRight, pitch: 60f, roll: -20f).Turn(BodyPart.LowerArmRight, pitch: 90f)),
        (0.25f, new Pose()
            .Hips(y: 0.3f - Skeleton.Human.HipHeight)
            .Turn(BodyPart.Pelvis, roll: 90f, pitch: 20f)
            .Turn(BodyPart.Torso, pitch: -50f).Turn(BodyPart.Head, pitch: -30f)
            .Turn(BodyPart.UpperLegLeft, pitch: 95f).Turn(BodyPart.LowerLegLeft, pitch: -120f)
            .Turn(BodyPart.UpperLegRight, pitch: 95f).Turn(BodyPart.LowerLegRight, pitch: -120f)
            .Turn(BodyPart.UpperArmLeft, pitch: 70f).Turn(BodyPart.LowerArmLeft, pitch: 100f)
            .Turn(BodyPart.UpperArmRight, pitch: 70f).Turn(BodyPart.LowerArmRight, pitch: 100f)),
        (0.45f, new Pose()
            .Hips(y: 0.3f - Skeleton.Human.HipHeight)
            .Turn(BodyPart.Pelvis, roll: -90f, pitch: 20f)
            .Turn(BodyPart.Torso, pitch: -50f).Turn(BodyPart.Head, pitch: -30f)
            .Turn(BodyPart.UpperLegLeft, pitch: 95f).Turn(BodyPart.LowerLegLeft, pitch: -120f)
            .Turn(BodyPart.UpperLegRight, pitch: 95f).Turn(BodyPart.LowerLegRight, pitch: -120f)
            .Turn(BodyPart.UpperArmLeft, pitch: 70f).Turn(BodyPart.LowerArmLeft, pitch: 100f)
            .Turn(BodyPart.UpperArmRight, pitch: 70f).Turn(BodyPart.LowerArmRight, pitch: 100f)),
        (0.75f, Poses.Kneel));

    /// <summary>Every clip here, by name.</summary>
    public static IReadOnlyList<PoseClip> All { get; } = [Walk.Clip, Run.Clip, Limp.Clip, .. Habits, Roll];

    /// <summary>A habit: up into the pose, held with a little movement, and back to standing.</summary>
    private static PoseClip Habit(string name, float seconds, Pose pose)
    {
        Pose relaxed = new();
        Pose.Blend(pose, Poses.Stand, 0.18f, relaxed);
        return new PoseClip(
            name, seconds, loops: false,
            (0f, Poses.Stand), (0.6f, pose), (seconds * 0.5f, relaxed), (seconds - 0.7f, pose), (seconds, Poses.Stand));
    }

    /// <summary>Ground covered by one loop of a cycle whose thighs swing this far: four half-strides.</summary>
    private static float StrideOf(float swingDegrees) => 4f * LegLength * MathF.Sin(swingDegrees * MathF.PI / 180f);

    /// <summary>
    /// A two-step cycle from four keys: left foot down in front, right leg passing, then the same mirrored.
    /// The leg on the ground stays straight and swings back evenly, which is what keeps the foot planted.
    /// </summary>
    private static PoseClip Cycle(string name, float length, float swing, float lean, float arm, float elbow, float lift, float knee)
    {
        // How far the hips sink when the legs are apart: a straight leg at an angle reaches less far down.
        float drop = LegLength * (1f - MathF.Cos(swing * MathF.PI / 180f));

        Pose contact = new Pose()
            .Hips(y: -drop)
            .Turn(BodyPart.Torso, pitch: lean, yaw: -5f).Turn(BodyPart.Head, pitch: -lean * 0.6f, yaw: 5f)
            .Turn(BodyPart.UpperLegLeft, pitch: swing).Turn(BodyPart.FootLeft, pitch: -swing)
            .Turn(BodyPart.UpperLegRight, pitch: -swing).Turn(BodyPart.LowerLegRight, pitch: -10f).Turn(BodyPart.FootRight, pitch: 14f)
            .Turn(BodyPart.UpperArmRight, pitch: arm, roll: 4f).Turn(BodyPart.LowerArmRight, pitch: elbow + 12f)
            .Turn(BodyPart.UpperArmLeft, pitch: -arm * 0.8f, roll: -4f).Turn(BodyPart.LowerArmLeft, pitch: elbow);

        Pose passing = new Pose()
            .Hips(y: -0.01f)
            .Turn(BodyPart.Torso, pitch: lean).Turn(BodyPart.Head, pitch: -lean * 0.6f)
            .Turn(BodyPart.UpperLegRight, pitch: lift).Turn(BodyPart.LowerLegRight, pitch: knee).Turn(BodyPart.FootRight, pitch: 10f)
            .Turn(BodyPart.UpperArmRight, pitch: 2f, roll: 4f).Turn(BodyPart.LowerArmRight, pitch: elbow + 4f)
            .Turn(BodyPart.UpperArmLeft, pitch: 2f, roll: -4f).Turn(BodyPart.LowerArmLeft, pitch: elbow + 4f);

        return new PoseClip(
            name, length, loops: true,
            (0f, contact), (length * 0.25f, passing), (length * 0.5f, contact.Mirrored()), (length * 0.75f, passing.Mirrored()))
        {
            Eased = false,
        };
    }
}
