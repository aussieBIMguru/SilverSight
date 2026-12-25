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

    /// <summary>Every clip here.</summary>
    public static IReadOnlyList<PoseClip> All { get; } = [SitTable, SitRead, SitDesk, SitWrite, Wave];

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
