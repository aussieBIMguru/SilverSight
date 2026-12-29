namespace SilverSight.Sim.Bodies;

/// <summary>
/// Clips for people who are part of a level's story and not of its fight (R34): a man talking into a
/// desk microphone, the same man on the telephone, and with the receiver down when nobody is there.
/// A posed figure takes one by name. Angles are first guesses, judged from stills.
/// </summary>
public static class StoryClips
{
    // Leaning over a desk on both hands, the microphone under his chin.
    private static readonly Pose AtTheDesk = new Pose()
        .Turn(BodyPart.Torso, pitch: -16f).Turn(BodyPart.Head, pitch: 8f)
        .Turn(BodyPart.UpperArmLeft, pitch: 34f, roll: -14f).Turn(BodyPart.LowerArmLeft, pitch: 18f)
        .Turn(BodyPart.UpperArmRight, pitch: 34f, roll: 14f).Turn(BodyPart.LowerArmRight, pitch: 18f);

    // The same, with the right hand up and a finger at whoever is listening.
    private static readonly Pose MakingAPoint = new Pose()
        .Turn(BodyPart.Torso, pitch: -10f, yaw: 8f).Turn(BodyPart.Head, pitch: 2f, yaw: -8f)
        .Turn(BodyPart.UpperArmLeft, pitch: 30f, roll: -14f).Turn(BodyPart.LowerArmLeft, pitch: 20f)
        .Turn(BodyPart.UpperArmRight, pitch: 62f, roll: 18f).Turn(BodyPart.LowerArmRight, pitch: 74f);

    // The receiver at the left ear, hunched over it and half turned from the room; the right hand begs.
    private static readonly Pose Receiver = new Pose()
        .Turn(BodyPart.Torso, pitch: -12f, yaw: 26f).Turn(BodyPart.Head, pitch: 12f, yaw: 10f)
        .Turn(BodyPart.UpperArmLeft, pitch: 52f, roll: -20f).Turn(BodyPart.LowerArmLeft, pitch: 138f)
        .Turn(BodyPart.UpperArmRight, pitch: 20f, roll: 10f).Turn(BodyPart.LowerArmRight, pitch: 40f);

    private static readonly Pose Pleading = new Pose()
        .Turn(BodyPart.Torso, pitch: -18f, yaw: 30f).Turn(BodyPart.Head, pitch: 16f, yaw: 14f)
        .Turn(BodyPart.UpperArmLeft, pitch: 56f, roll: -20f).Turn(BodyPart.LowerArmLeft, pitch: 140f)
        .Turn(BodyPart.UpperArmRight, pitch: 52f, roll: 30f).Turn(BodyPart.LowerArmRight, pitch: 62f);

    // Upright, the receiver let down to the chest, looking at nothing.
    private static readonly Pose LineDead = new Pose()
        .Turn(BodyPart.Head, pitch: -6f)
        .Turn(BodyPart.UpperArmLeft, pitch: 26f, roll: -8f).Turn(BodyPart.LowerArmLeft, pitch: 84f)
        .Turn(BodyPart.UpperArmRight, roll: 6f).Turn(BodyPart.LowerArmRight, pitch: 8f);

    /// <summary>Talking into a desk microphone: leaning on the desk, and now and then making a point.</summary>
    public static PoseClip Microphone { get; } = new("at_microphone", 5.6f, loops: true, (0f, AtTheDesk), (2.2f, AtTheDesk), (3.2f, MakingAPoint), (4.6f, MakingAPoint));

    /// <summary>On the telephone and asking for something.</summary>
    public static PoseClip Telephone { get; } = new("telephone", 3f, loops: true, (0f, Receiver), (1.5f, Pleading));

    /// <summary>The line has gone dead.</summary>
    public static PoseClip TelephoneDead { get; } = PoseClip.Held("telephone_dead", LineDead);

    // Upright, the right hand held out level to whoever is in front of him.
    private static readonly Pose HandOut = new Pose()
        .Turn(BodyPart.Torso, pitch: -5f, yaw: 6f).Turn(BodyPart.Head, pitch: 3f, yaw: -6f)
        .Turn(BodyPart.UpperArmLeft, roll: -5f).Turn(BodyPart.LowerArmLeft, pitch: 8f)
        .Turn(BodyPart.UpperArmRight, pitch: 42f, roll: -6f).Turn(BodyPart.LowerArmRight, pitch: 34f);

    /// <summary>A hand held out to be shaken (RETREAT).</summary>
    public static PoseClip OfferHand { get; } = PoseClip.Held("offer_hand", HandOut);

    /// <summary>Every clip here.</summary>
    public static IReadOnlyList<PoseClip> All { get; } = [Microphone, Telephone, TelephoneDead, OfferHand];

    /// <summary>The clip with a name, or null if there is none here.</summary>
    public static PoseClip? Find(string name)
    {
        for (int i = 0; i < All.Count; i++)
        {
            if (string.Equals(All[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return All[i];
            }
        }

        // The ending's own (EndingClips.cs, R36): sat at a desk or a table, writing, waving.
        return EndingClips.Find(name);
    }
}
