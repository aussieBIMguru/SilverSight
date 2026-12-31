namespace SilverSight.Sim.Bodies;

/// <summary>
/// How men sit on a snowmobile (SURFACE, R56): astride it, knees out and boots on the boards. They are carried along by whoever moves
/// the machine. First guesses, judged from pictures.
/// </summary>
public static class RideClips
{
    /// <summary>At the bars: leaning into the wind, with both hands out in front.</summary>
    public static PoseClip Drive { get; } = new("sled_drive", 0.5f, loops: true, (0f, AtTheBars(0f)), (0.25f, AtTheBars(2.5f)));

    /// <summary>On the back, with nothing to hold: he sits up, and his arms are whatever his gun asks for.</summary>
    public static PoseClip Pillion { get; } = new("sled_pillion", 0.6f, loops: true, (0f, Behind(0f)), (0.3f, Behind(3f)));

    /// <summary>Hit there: he rocks back, and rights himself.</summary>
    public static PoseClip Hit { get; } = new(
        "sled_hit", 0.45f, loops: false,
        (0f, Behind(0f)), (0.1f, Behind(20f).Turn(BodyPart.Head, pitch: 18f)), (0.45f, Behind(0f)));

    /// <summary>Every clip here.</summary>
    public static IReadOnlyList<PoseClip> All { get; } = [Drive, Pillion, Hit];

    private static Pose Astride() => new Pose()
        .Hips(y: -0.4f)
        .Turn(BodyPart.UpperLegLeft, pitch: 66f, roll: -24f).Turn(BodyPart.LowerLegLeft, pitch: -72f, roll: 18f)
        .Turn(BodyPart.UpperLegRight, pitch: 66f, roll: 24f).Turn(BodyPart.LowerLegRight, pitch: -72f, roll: -18f);

    // A torso stands up from its joint, so it leans forward on a negative pitch (Poses.SitCowerPose).
    private static Pose AtTheBars(float shake) => Astride()
        .Turn(BodyPart.Torso, pitch: -20f + shake).Turn(BodyPart.Head, pitch: 12f)
        .Turn(BodyPart.UpperArmLeft, pitch: 58f, roll: -14f).Turn(BodyPart.LowerArmLeft, pitch: 28f)
        .Turn(BodyPart.UpperArmRight, pitch: 58f, roll: 14f).Turn(BodyPart.LowerArmRight, pitch: 28f);

    private static Pose Behind(float back) => Astride()
        .Turn(BodyPart.Torso, pitch: back)
        .Turn(BodyPart.UpperArmLeft, pitch: 40f, roll: -10f).Turn(BodyPart.LowerArmLeft, pitch: 50f)
        .Turn(BodyPart.UpperArmRight, pitch: 40f, roll: 10f).Turn(BodyPart.LowerArmRight, pitch: 50f);
}
