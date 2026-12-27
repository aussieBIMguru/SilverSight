namespace SilverSight.Sim.Bodies;

/// <summary>
/// The clips of a man coming in through a window on a rope (R40). He is carried along his way by the mover
/// while they play. First guesses, judged from pictures.
/// </summary>
public static class BreachClips
{
    /// <summary>On the rope: both hands on it above his head, sat back in the harness with his boots to the wall. It sways a little.</summary>
    public static PoseClip RopeWait { get; } = new("rope_wait", 1.2f, loops: true, (0f, OnRope(0f)), (0.6f, OnRope(6f)));

    /// <summary>The swing: he leans back, and his legs come up straight in front to take the glass.</summary>
    public static PoseClip RopeSwing { get; } = new(
        "rope_swing", 0.6f, loops: false,
        (0f, OnRope(0f)),
        (0.18f, FeetFirst(62f, 24f)),
        (0.34f, FeetFirst(84f, 30f)),
        (0.6f, new Pose()
            .Hips(y: -0.2f)
            .Turn(BodyPart.Torso, pitch: -20f).Turn(BodyPart.Head, pitch: -10f)
            .Turn(BodyPart.UpperArmLeft, pitch: 70f, roll: 34f).Turn(BodyPart.LowerArmLeft, pitch: 60f)
            .Turn(BodyPart.UpperArmRight, pitch: 70f, roll: -34f).Turn(BodyPart.LowerArmRight, pitch: 60f)
            .Turn(BodyPart.UpperLegLeft, pitch: 58f).Turn(BodyPart.LowerLegLeft, pitch: -62f)
            .Turn(BodyPart.UpperLegRight, pitch: 46f).Turn(BodyPart.LowerLegRight, pitch: -56f)));

    /// <summary>A forward somersault, tucked, and up on to one knee.</summary>
    public static PoseClip Roll { get; } = new(
        "breach_roll", 0.6f, loops: false,
        (0f, Tucked(-30f, -0.42f)),
        (0.12f, Tucked(-100f, -0.55f)),
        (0.24f, Tucked(-180f, -0.6f)),
        (0.36f, Tucked(-265f, -0.55f)),
        (0.46f, Tucked(-340f, -0.45f)),
        (0.6f, Poses.Kneel)) { Eased = false };

    /// <summary>Every clip here.</summary>
    public static IReadOnlyList<PoseClip> All { get; } = [RopeWait, RopeSwing, Roll];

    private static Pose OnRope(float sway) => new Pose()
        .Hips(z: 0.1f)
        .Turn(BodyPart.Pelvis, pitch: 14f, yaw: sway)
        .Turn(BodyPart.Torso, pitch: -10f).Turn(BodyPart.Head, pitch: -12f, yaw: sway)
        .Turn(BodyPart.UpperArmLeft, pitch: 158f, roll: 6f).Turn(BodyPart.LowerArmLeft, pitch: 24f)
        .Turn(BodyPart.UpperArmRight, pitch: 146f, roll: -6f).Turn(BodyPart.LowerArmRight, pitch: 40f)
        .Turn(BodyPart.UpperLegLeft, pitch: 58f).Turn(BodyPart.LowerLegLeft, pitch: -46f)
        .Turn(BodyPart.UpperLegRight, pitch: 74f).Turn(BodyPart.LowerLegRight, pitch: -66f);

    private static Pose FeetFirst(float legs, float back) => new Pose()
        .Hips(z: 0.1f)
        .Turn(BodyPart.Pelvis, pitch: back)
        .Turn(BodyPart.Torso, pitch: -8f).Turn(BodyPart.Head, pitch: -34f)
        .Turn(BodyPart.UpperArmLeft, pitch: 140f, roll: 6f).Turn(BodyPart.LowerArmLeft, pitch: 30f)
        .Turn(BodyPart.UpperArmRight, pitch: 130f, roll: -6f).Turn(BodyPart.LowerArmRight, pitch: 44f)
        .Turn(BodyPart.UpperLegLeft, pitch: legs - back, roll: -5f).Turn(BodyPart.LowerLegLeft, pitch: -8f)
        .Turn(BodyPart.UpperLegRight, pitch: legs - back - 6f, roll: 5f).Turn(BodyPart.LowerLegRight, pitch: -14f);

    private static Pose Tucked(float over, float down) => new Pose()
        .Hips(y: down)
        .Turn(BodyPart.Pelvis, pitch: over)
        .Turn(BodyPart.Torso, pitch: -48f).Turn(BodyPart.Head, pitch: -36f)
        .Turn(BodyPart.UpperArmLeft, pitch: 76f, roll: 16f).Turn(BodyPart.LowerArmLeft, pitch: 92f)
        .Turn(BodyPart.UpperArmRight, pitch: 76f, roll: -16f).Turn(BodyPart.LowerArmRight, pitch: 92f)
        .Turn(BodyPart.UpperLegLeft, pitch: 104f).Turn(BodyPart.LowerLegLeft, pitch: -124f)
        .Turn(BodyPart.UpperLegRight, pitch: 96f).Turn(BodyPart.LowerLegRight, pitch: -118f);
}
