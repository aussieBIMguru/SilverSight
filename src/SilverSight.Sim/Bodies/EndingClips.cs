namespace SilverSight.Sim.Bodies;

/// <summary>
/// Clips for the people in the ending's three scenes (R36): sat at a desk or a table with the forearms on
/// it, sat writing, and a man waving with the one arm he has. Posed figures take them by name, as they
/// do <see cref="StoryClips"/>. Angles are first guesses, judged from stills.
/// </summary>
public static class EndingClips
{
    // The legs of anyone sat down: the sit pose's own.
    private static Pose Sat(float torso, float head, float headYaw = 0f) => new Pose()
        .Hips(y: -0.4f)
        .Turn(BodyPart.Torso, pitch: torso).Turn(BodyPart.Head, pitch: head, yaw: headYaw)
        .Turn(BodyPart.UpperLegLeft, pitch: 86f).Turn(BodyPart.LowerLegLeft, pitch: -86f)
        .Turn(BodyPart.UpperLegRight, pitch: 86f).Turn(BodyPart.LowerLegRight, pitch: -86f);

    // Forearms level, out in front: on a desk or a table top the height of the elbows.
    private static Pose ArmsOnTheTable(Pose pose, float torso) => pose
        .Turn(BodyPart.UpperArmLeft, pitch: 44f, roll: -3f).Turn(BodyPart.LowerArmLeft, pitch: 46f - torso)
        .Turn(BodyPart.UpperArmRight, pitch: 44f, roll: 3f).Turn(BodyPart.LowerArmRight, pitch: 46f - torso);

    private static readonly Pose AtTheTable = ArmsOnTheTable(Sat(-3f, 0f), -3f);
    private static readonly Pose AtTheTableStill = ArmsOnTheTable(Sat(-4f, -2f), -4f);

    // Bent over what is on the desk, reading it.
    private static readonly Pose OverTheDesk = ArmsOnTheTable(Sat(-10f, -24f), -10f);
    private static readonly Pose OverTheDeskAgain = ArmsOnTheTable(Sat(-11f, -27f, 5f), -11f);

    // Sat back with the hands on the desk's edge, looking up at whoever is across it.
    private static readonly Pose AcrossTheDesk = ArmsOnTheTable(Sat(-2f, 2f), -2f);
    private static readonly Pose AcrossTheDeskShift = ArmsOnTheTable(Sat(-4f, 0f, -7f), -4f);

    // Writing: bent over the page, the right hand on it and moving, the left holding the pad still.
    private static Pose Writing(float hand) => Sat(-14f, -26f, 6f)
        .Turn(BodyPart.UpperArmLeft, pitch: 46f, roll: 6f).Turn(BodyPart.LowerArmLeft, pitch: 58f)
        .Turn(BodyPart.UpperArmRight, pitch: 50f, roll: -8f).Turn(BodyPart.LowerArmRight, pitch: 54f, yaw: hand);

    // On his feet, the right arm up and the forearm going to and fro.
    private static Pose Waving(float forearm) => new Pose()
        .Turn(BodyPart.Head, yaw: -8f)
        .Turn(BodyPart.UpperArmLeft, roll: -4f)
        .Turn(BodyPart.UpperArmRight, roll: 118f).Turn(BodyPart.LowerArmRight, roll: forearm);

    /// <summary>Sat at a table with the forearms on it, hardly moving.</summary>
    public static PoseClip SitTable { get; } = new("sit_table", 6f, loops: true, (0f, AtTheTable), (3f, AtTheTableStill));

    /// <summary>Sat at a desk, bent over something on it and reading it; then reading it again.</summary>
    public static PoseClip SitRead { get; } = new("sit_read", 7f, loops: true, (0f, OverTheDesk), (3.2f, OverTheDesk), (4f, OverTheDeskAgain), (6.2f, OverTheDeskAgain));

    /// <summary>Sat behind a desk with the hands on it, talking to someone across it, and not comfortable.</summary>
    public static PoseClip SitDesk { get; } = new("sit_desk", 5f, loops: true, (0f, AcrossTheDesk), (2f, AcrossTheDesk), (2.8f, AcrossTheDeskShift), (4.2f, AcrossTheDeskShift));

    /// <summary>Sat writing.</summary>
    public static PoseClip SitWrite { get; } = new("sit_write", 1.4f, loops: true, (0f, Writing(-10f)), (0.7f, Writing(12f)));

    /// <summary>Standing and waving with the right arm.</summary>
    public static PoseClip Wave { get; } = new("wave", 1f, loops: true, (0f, Waving(30f)), (0.5f, Waving(78f)));

    // Act Two's (R59). Leaning in over the table to say something, the left hand out to what is being passed.
    private static readonly Pose LeaningIn = Sat(-24f, 25f)
        .Turn(BodyPart.UpperArmRight, pitch: 52f, roll: 4f).Turn(BodyPart.LowerArmRight, pitch: 60f)
        .Turn(BodyPart.UpperArmLeft, pitch: 66f, roll: -4f).Turn(BodyPart.LowerArmLeft, pitch: 42f);

    private static readonly Pose LeaningInStill = Sat(-25f, 24f, 3f)
        .Turn(BodyPart.UpperArmRight, pitch: 52f, roll: 4f).Turn(BodyPart.LowerArmRight, pitch: 61f)
        .Turn(BodyPart.UpperArmLeft, pitch: 66f, roll: -4f).Turn(BodyPart.LowerArmLeft, pitch: 43f);

    // At a rostrum, a hand on each side of it; and the same with the head turned along the rows.
    private static Pose AtTheRostrum(float yaw, float nod) => new Pose()
        .Turn(BodyPart.Torso, pitch: -5f, yaw: yaw * 0.3f).Turn(BodyPart.Head, pitch: nod, yaw: yaw)
        .Turn(BodyPart.UpperArmLeft, pitch: 38f, roll: -13f).Turn(BodyPart.LowerArmLeft, pitch: 44f)
        .Turn(BodyPart.UpperArmRight, pitch: 38f, roll: 13f).Turn(BodyPart.LowerArmRight, pitch: 44f);

    // The left arm up in front of him and the forearm turned over, to see what it does.
    private static Pose TryingAnArm(float forearm, float turn) => new Pose()
        .Turn(BodyPart.Torso, pitch: -3f, yaw: 5f).Turn(BodyPart.Head, pitch: -17f, yaw: 13f)
        .Turn(BodyPart.UpperArmLeft, pitch: 40f, roll: 6f).Turn(BodyPart.LowerArmLeft, pitch: forearm, yaw: turn)
        .Turn(BodyPart.UpperArmRight, roll: 5f).Turn(BodyPart.LowerArmRight, pitch: 10f);

    // On his feet and shy about it: the head down, and then up to whoever he is speaking to.
    private static Pose Timid(float nod, float yaw) => new Pose()
        .Turn(BodyPart.Torso, pitch: -4f).Turn(BodyPart.Head, pitch: nod, yaw: yaw)
        .Turn(BodyPart.UpperArmLeft, pitch: 24f, roll: 8f).Turn(BodyPart.LowerArmLeft, pitch: 66f)
        .Turn(BodyPart.UpperArmRight, pitch: 24f, roll: -8f).Turn(BodyPart.LowerArmRight, pitch: 62f);

    // Shaking hands: a hand held out, going up and down a little.
    private static Pose HandShaken(float up) => new Pose()
        .Turn(BodyPart.Torso, pitch: -4f, yaw: 7f).Turn(BodyPart.Head, pitch: 1f, yaw: -7f)
        .Turn(BodyPart.UpperArmLeft, roll: -5f).Turn(BodyPart.LowerArmLeft, pitch: 8f)
        .Turn(BodyPart.UpperArmRight, pitch: 40f + up, roll: -4f).Turn(BodyPart.LowerArmRight, pitch: 40f + up);

    // Leaning in to the microphone, for the last thing he says.
    private static readonly Pose ToTheMicrophone = new Pose()
        .Turn(BodyPart.Torso, pitch: -14f).Turn(BodyPart.Head, pitch: 9f)
        .Turn(BodyPart.UpperArmLeft, pitch: 46f, roll: -14f).Turn(BodyPart.LowerArmLeft, pitch: 34f)
        .Turn(BodyPart.UpperArmRight, pitch: 46f, roll: 14f).Turn(BodyPart.LowerArmRight, pitch: 34f);

    /// <summary>Leaning in over a table, into the light (R59).</summary>
    public static PoseClip SitLean { get; } = new("sit_lean", 5f, loops: true, (0f, LeaningIn), (2.5f, LeaningInStill));

    /// <summary>Speaking from a rostrum, to one side of the hall and then the other (R59).</summary>
    public static PoseClip Rostrum { get; } = new("rostrum", 7f, loops: true, (0f, AtTheRostrum(0f, 1f)), (1.8f, AtTheRostrum(-12f, 0f)), (3.6f, AtTheRostrum(-10f, 2f)), (4.8f, AtTheRostrum(11f, 0f)), (6.2f, AtTheRostrum(9f, 2f)));

    /// <summary>The same, leaning in to the microphone and still.</summary>
    public static PoseClip RostrumClose { get; } = PoseClip.Held("rostrum_close", ToTheMicrophone);

    /// <summary>Trying a new left arm: bent, turned over, and straightened (R59).</summary>
    public static PoseClip TryArm { get; } = new("try_arm", 3.4f, loops: true, (0f, TryingAnArm(62f, 0f)), (0.8f, TryingAnArm(98f, 0f)), (1.6f, TryingAnArm(98f, 40f)), (2.4f, TryingAnArm(70f, -30f)));

    /// <summary>Getting up the nerve to say something, and then looking up to say it (R59). Plays once.</summary>
    public static PoseClip TimidLook { get; } = new("timid", 3f, loops: false, (0f, Timid(-26f, -4f)), (1.4f, Timid(-22f, 6f)), (2.2f, Timid(-1f, 2f)), (3f, Timid(1f, 0f)));

    /// <summary>Shaking hands: up and down twice, and then held (R59). Plays once.</summary>
    public static PoseClip Handshake { get; } = new("handshake", 2.4f, loops: false, (0f, HandShaken(0f)), (0.4f, HandShaken(6f)), (0.9f, HandShaken(-1f)), (1.4f, HandShaken(5f)), (2f, HandShaken(1f)), (2.4f, HandShaken(1f)));

    // On their feet and turned from the waist, arms clear of the sides: from the side, somebody standing square is a post with a head on it.
    private static Pose TurnedTo(float yaw, float shift) => new Pose()
        .Turn(BodyPart.Torso, pitch: shift, yaw: yaw).Turn(BodyPart.Head, yaw: -yaw * 0.55f)
        .Turn(BodyPart.UpperArmLeft, pitch: 4f, roll: -13f).Turn(BodyPart.LowerArmLeft, pitch: 14f)
        .Turn(BodyPart.UpperArmRight, pitch: 4f, roll: 13f).Turn(BodyPart.LowerArmRight, pitch: 14f)
        .Turn(BodyPart.UpperLegLeft, roll: -5f).Turn(BodyPart.UpperLegRight, roll: 5f);

    /// <summary>Standing, turned from the waist to one's own right, or left (R59).</summary>
    public static PoseClip TurnedRight { get; } = new("turned_right", 4f, loops: true, (0f, TurnedTo(-42f, 0f)), (2f, TurnedTo(-40f, -2f)));

    /// <inheritdoc cref="TurnedRight"/>
    public static PoseClip TurnedLeft { get; } = new("turned_left", 4.6f, loops: true, (0f, TurnedTo(42f, 0f)), (2.3f, TurnedTo(40f, -2f)));

    /// <summary>Every clip here.</summary>
    public static IReadOnlyList<PoseClip> All { get; } = [SitTable, SitRead, SitDesk, SitWrite, Wave, SitLean, Rostrum, RostrumClose, TryArm, TimidLook, Handshake, TurnedRight, TurnedLeft];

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

        return null;
    }
}
