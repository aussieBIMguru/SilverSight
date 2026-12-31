namespace SilverSight.Sim.Bodies;

/// <summary>Poses for a man behind a seat (PLANE, R52).</summary>
public static class CoverClips
{
    /// <summary>Down on both knees and bent forward with his gun held in to him: all of him below the back of a seat. A first guess.</summary>
    private static readonly Pose Ducked = new Pose()
        .Hips(y: -0.47f)
        .Turn(BodyPart.Torso, pitch: -42f).Turn(BodyPart.Head, pitch: 8f)
        .Turn(BodyPart.LowerLegLeft, pitch: -88f).Turn(BodyPart.FootLeft, pitch: -85f)
        .Turn(BodyPart.LowerLegRight, pitch: -88f).Turn(BodyPart.FootRight, pitch: -85f)
        .Turn(BodyPart.UpperArmLeft, pitch: 58f, roll: 20f).Turn(BodyPart.LowerArmLeft, pitch: 60f)
        .Turn(BodyPart.UpperArmRight, pitch: 62f, roll: -10f).Turn(BodyPart.LowerArmRight, pitch: 52f);

    /// <summary>Held down behind something.</summary>
    public static PoseClip Duck { get; } = PoseClip.Held("duck", Ducked);
}
