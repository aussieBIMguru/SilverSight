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

    // Both hands up at an open panel, chest high, the head down to it; and the same with the hands crossed over.
    private static readonly Pose HandsAtPanel = new Pose()
        .Turn(BodyPart.Torso, pitch: -8f).Turn(BodyPart.Head, pitch: -8f)
        .Turn(BodyPart.UpperArmLeft, pitch: 48f, roll: 8f).Turn(BodyPart.LowerArmLeft, pitch: 52f)
        .Turn(BodyPart.UpperArmRight, pitch: 54f, roll: -10f).Turn(BodyPart.LowerArmRight, pitch: 40f);

    private static readonly Pose HandsBusy = new Pose()
        .Turn(BodyPart.Torso, pitch: -11f, yaw: 5f).Turn(BodyPart.Head, pitch: -11f, yaw: -7f)
        .Turn(BodyPart.UpperArmLeft, pitch: 58f, roll: 14f).Turn(BodyPart.LowerArmLeft, pitch: 36f)
        .Turn(BodyPart.UpperArmRight, pitch: 44f, roll: -4f).Turn(BodyPart.LowerArmRight, pitch: 62f);

    /// <summary>Working at a panel in a wall, in a hurry (HAVEN).</summary>
    public static PoseClip AtPanel { get; } = new("at_panel", 0.9f, loops: true, (0f, HandsAtPanel), (0.45f, HandsBusy));

    /// <summary>The arms of somebody shot in the left one, who holds it in the other hand (HAVEN). Laid over whatever else they do.</summary>
    public static Pose HoldsArm { get; } = new Pose()
        .Turn(BodyPart.UpperArmLeft, pitch: 12f, roll: -4f).Turn(BodyPart.LowerArmLeft, pitch: 62f)
        .Turn(BodyPart.UpperArmRight, pitch: 40f, roll: 34f).Turn(BodyPart.LowerArmRight, pitch: 74f);

    // The right hand to the brim; and the hat brought forward off the brow with a bow of the head under it.
    private static readonly Pose HandToBrim = new Pose()
        .Turn(BodyPart.UpperArmLeft, roll: -5f).Turn(BodyPart.LowerArmLeft, pitch: 8f)
        .Turn(BodyPart.UpperArmRight, pitch: 82f, roll: -12f).Turn(BodyPart.LowerArmRight, pitch: 122f);

    private static readonly Pose HatTipped = new Pose()
        .Turn(BodyPart.Torso, pitch: -10f).Turn(BodyPart.Head, pitch: -12f).Turn(BodyPart.Hat, pitch: -28f)
        .Turn(BodyPart.UpperArmLeft, roll: -5f).Turn(BodyPart.LowerArmLeft, pitch: 10f)
        .Turn(BodyPart.UpperArmRight, pitch: 88f, roll: -12f).Turn(BodyPart.LowerArmRight, pitch: 108f);

    /// <summary>A hat tipped to somebody, without hurry (VIENNA).</summary>
    public static PoseClip TipHat { get; } = new(
        "tip_hat", 2.4f, loops: false, (0f, Poses.Stand), (0.5f, HandToBrim), (0.9f, HatTipped), (1.5f, HatTipped), (1.9f, HandToBrim), (2.4f, Poses.Stand));

    // Head down on a rope (RESCUE): the whole body turned over about the hips, one knee crooked round the rope, and both arms let down past the head.
    private static readonly Pose HeadDown = new Pose()
        .Turn(BodyPart.Pelvis, pitch: 180f).Turn(BodyPart.Head, pitch: 14f)
        .Turn(BodyPart.UpperArmLeft, pitch: 160f, roll: -8f).Turn(BodyPart.LowerArmLeft, pitch: 12f)
        .Turn(BodyPart.UpperArmRight, pitch: 152f, roll: 8f).Turn(BodyPart.LowerArmRight, pitch: 20f)
        .Turn(BodyPart.UpperLegRight, pitch: 34f).Turn(BodyPart.LowerLegRight, pitch: -70f);

    private static readonly Pose HeadDownSwung = new Pose()
        .Turn(BodyPart.Pelvis, pitch: 180f, yaw: 5f).Turn(BodyPart.Head, pitch: 18f, yaw: -6f)
        .Turn(BodyPart.UpperArmLeft, pitch: 154f, roll: -10f).Turn(BodyPart.LowerArmLeft, pitch: 18f)
        .Turn(BodyPart.UpperArmRight, pitch: 158f, roll: 6f).Turn(BodyPart.LowerArmRight, pitch: 14f)
        .Turn(BodyPart.UpperLegRight, pitch: 38f).Turn(BodyPart.LowerLegRight, pitch: -74f);

    /// <summary>Hanging head down from a rope, turning a little on it (ESCAPE, RESCUE). The figure is placed where standing feet would be, so the head is just above that and the boots at the top.</summary>
    public static PoseClip UpsideDown { get; } = new("upside_down", 3.4f, loops: true, (0f, HeadDown), (1.7f, HeadDownSwung));

    /// <summary>Every clip here.</summary>
    public static IReadOnlyList<PoseClip> All { get; } = [Microphone, Telephone, TelephoneDead, OfferHand, AtPanel, TipHat, UpsideDown];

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
