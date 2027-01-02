namespace SilverSight.Sim.Bodies;

/// <summary>
/// What the twins do that nobody else can (HOTEL, R70): turning over in the air, landing on one knee, a cartwheel out of the way of a round, a
/// round turned on the flat of a blade, three strikes, and being caught out after them. They are carried along by the mover while these play.
/// Angles are first guesses, judged from pictures. A turn is written in quarters: a blend goes the short way round.
/// </summary>
public static class TwinClips
{
    /// <summary>Over once in the air, tucked, and the legs coming down for the floor. Its length is a second: the mover runs it to fit the flight.</summary>
    public static PoseClip Somersault { get; } = new(
        "twin_somersault", 1f, loops: false,
        (0f, Springing()),
        (0.14f, Reaching()),
        (0.3f, Tucked(-70f)),
        (0.42f, Tucked(-150f)),
        (0.54f, Tucked(-230f)),
        (0.68f, Tucked(-310f)),
        (0.84f, Reaching()),
        (1f, Crouched())) { Eased = false };

    /// <summary>The hero's landing: down on one knee with a fist to the floor and the other arm flung up behind, held, and up off it slowly.</summary>
    public static PoseClip HeroLanding { get; } = new(
        "twin_hero_landing", 1.3f, loops: false,
        (0f, Crouched()), (0.1f, OnOneKnee()), (0.8f, OnOneKnee()), (1.3f, Poses.Stand));

    /// <summary>A plain jump down: arms up, legs under.</summary>
    public static PoseClip Dropping { get; } = PoseClip.Held("twin_dropping", new Pose()
        .Turn(BodyPart.Torso, pitch: -8f).Turn(BodyPart.Head, pitch: -14f)
        .Turn(BodyPart.UpperArmLeft, pitch: 30f, roll: -74f).Turn(BodyPart.LowerArmLeft, pitch: 34f)
        .Turn(BodyPart.UpperArmRight, pitch: 30f, roll: 74f).Turn(BodyPart.LowerArmRight, pitch: 34f)
        .Turn(BodyPart.UpperLegLeft, pitch: 38f, roll: -6f).Turn(BodyPart.LowerLegLeft, pitch: -44f)
        .Turn(BodyPart.UpperLegRight, pitch: 20f, roll: 6f).Turn(BodyPart.LowerLegRight, pitch: -30f));

    /// <summary>The same floor met without any grace at all: both feet, flat, and the knees take it.</summary>
    public static PoseClip HeavyLanding { get; } = new(
        "twin_heavy_landing", 1.2f, loops: false,
        (0f, Squat(-0.3f)), (0.08f, Squat(-0.5f)), (0.55f, Squat(-0.46f)), (1.2f, Poses.Stand));

    /// <summary>A light landing after a leap: a dip of the knees.</summary>
    public static PoseClip LightLanding { get; } = new(
        "twin_light_landing", 0.35f, loops: false, (0f, Crouched()), (0.35f, Poses.Stand));

    /// <summary>A cartwheel to her left.</summary>
    public static PoseClip CartwheelLeft { get; } = Cartwheel("twin_cartwheel_left", 1f);

    /// <summary>And to her right.</summary>
    public static PoseClip CartwheelRight { get; } = Cartwheel("twin_cartwheel_right", -1f);

    /// <summary>Over backwards, by way of her hands.</summary>
    public static PoseClip Backflip { get; } = new(
        "twin_backflip", 0.66f, loops: false,
        (0f, Springing()),
        (0.14f, Arched(70f, -0.1f)),
        (0.28f, Arched(140f, 0.1f)),
        (0.4f, Arched(215f, 0.12f)),
        (0.52f, Arched(300f, -0.18f)),
        (0.66f, Crouched())) { Eased = false };

    /// <summary>A round turned: the blade swept across from one shoulder to the other, and back to guard.</summary>
    public static PoseClip Deflect { get; } = new(
        "twin_deflect", 0.42f, loops: false,
        (0f, Guarding(34f, 40f)), (0.09f, Guarding(-38f, -46f)), (0.24f, Guarding(-30f, -36f)), (0.42f, Guarding(0f, 0f)));

    /// <summary>Waiting for it with the blade up: how Yang stands.</summary>
    public static PoseClip Guard { get; } = new("twin_guard", 1.6f, loops: true, (0f, Guarding(0f, 0f)), (0.8f, Guarding(4f, 3f).Hips(y: -0.1f)));

    /// <summary>The blade out and up, one foot forward: somebody who is about to come at you.</summary>
    public static PoseClip Calls { get; } = new(
        "twin_calls", 0.5f, loops: false,
        (0f, Poses.Stand),
        (0.3f, Lunge(-0.16f, torso: 14f, arm: 150f, elbow: 30f, across: -14f)),
        (0.5f, Lunge(-0.2f, torso: 12f, arm: 156f, elbow: 36f, across: -14f)));

    /// <summary>Yang's: low, side on, the blade drawn back as far as it goes.</summary>
    public static PoseClip Winds { get; } = new(
        "twin_winds", 0.9f, loops: false,
        (0f, Poses.Stand),
        (0.35f, Coiled(-0.2f, 40f)),
        (0.9f, Coiled(-0.3f, 62f)));

    /// <summary>Yin's three strikes: down from the right, back up from the left, and a thrust. Each begins with the blade drawn back, and lands four tenths of the way in.</summary>
    public static IReadOnlyList<PoseClip> Strikes { get; } =
    [
        Strike("twin_strike_1", Lunge(-0.1f, 16f, 160f, 30f, 30f), Lunge(-0.26f, -18f, 36f, 6f, -40f)),
        Strike("twin_strike_2", Lunge(-0.14f, -6f, 30f, 40f, -56f), Lunge(-0.24f, 4f, 118f, 8f, 44f)),
        Strike("twin_strike_3", Lunge(-0.12f, 10f, 40f, 108f, 6f), Lunge(-0.32f, -24f, 88f, 2f, -4f)),
    ];

    /// <summary>Overreached: the last strike has carried her too far, and she totters with the point of the blade on the floor.</summary>
    public static PoseClip Falters { get; } = new(
        "twin_falters", 1f, loops: true,
        (0f, Spent(-36f, -5f)), (0.5f, Spent(-28f, 7f)));

    /// <summary>Gone past, and stopping: bent over the blade, her back to whoever she missed.</summary>
    public static PoseClip Overshoots { get; } = new(
        "twin_overshoots", 1f, loops: true,
        (0f, Spent(-46f, 0f)), (0.5f, Spent(-40f, 3f)));

    /// <summary>Hit when it counts: thrown back from it, and folding.</summary>
    public static PoseClip Struck { get; } = new(
        "twin_struck", 0.7f, loops: false,
        (0f, Poses.Stand),
        (0.1f, new Pose().Hips(y: -0.08f)
            .Turn(BodyPart.Torso, pitch: 24f, yaw: 26f).Turn(BodyPart.Head, pitch: 18f)
            .Turn(BodyPart.UpperArmLeft, pitch: 20f, roll: -58f).Turn(BodyPart.LowerArmLeft, pitch: 30f)
            .Turn(BodyPart.UpperArmRight, pitch: 10f, roll: 62f).Turn(BodyPart.LowerArmRight, pitch: 26f)
            .Turn(BodyPart.UpperLegLeft, pitch: 26f).Turn(BodyPart.LowerLegLeft, pitch: -20f)
            .Turn(BodyPart.UpperLegRight, pitch: -18f).Turn(BodyPart.LowerLegRight, pitch: -16f)),
        (0.45f, Spent(-30f, 0f)),
        (0.7f, Crouched()));

    /// <summary>A round that lands while she is firing: a jerk of the shoulder, and no more.</summary>
    public static PoseClip Flinches { get; } = new(
        "twin_flinches", 0.24f, loops: false,
        (0f, Poses.Stand),
        (0.07f, new Pose().Turn(BodyPart.Torso, pitch: 12f, yaw: -20f).Turn(BodyPart.Head, pitch: 10f)
            .Turn(BodyPart.UpperArmLeft, pitch: 24f, roll: -24f).Turn(BodyPart.LowerArmLeft, pitch: 40f)
            .Turn(BodyPart.UpperArmRight, pitch: 40f, roll: 20f).Turn(BodyPart.LowerArmRight, pitch: 40f)),
        (0.24f, Poses.Stand));

    /// <summary>Beaten: down on one knee, the blade stood on its point, head bowed, getting her breath.</summary>
    public static PoseClip Kneels { get; } = new("twin_kneels", 2.2f, loops: true, (0f, Beaten(-16f)), (1.1f, Beaten(-22f)));

    /// <summary>Arms for a blade carried at a run: out behind her.</summary>
    public static Pose TrailedArms { get; } = new Pose()
        .Turn(BodyPart.UpperArmRight, pitch: -46f, roll: 24f).Turn(BodyPart.LowerArmRight, pitch: 10f)
        .Turn(BodyPart.UpperArmLeft, pitch: 40f, roll: 20f).Turn(BodyPart.LowerArmLeft, pitch: 70f);

    /// <summary>Arms for the blow Yang runs in behind: across, level, and all of her in it.</summary>
    public static Pose SweptArms { get; } = new Pose()
        .Turn(BodyPart.UpperArmRight, pitch: 84f, roll: -44f).Turn(BodyPart.LowerArmRight, pitch: 4f)
        .Turn(BodyPart.UpperArmLeft, pitch: 60f, roll: -20f).Turn(BodyPart.LowerArmLeft, pitch: 40f);

    /// <summary>Every clip here.</summary>
    public static IReadOnlyList<PoseClip> All { get; } =
    [
        Somersault, HeroLanding, Dropping, HeavyLanding, LightLanding, CartwheelLeft, CartwheelRight, Backflip, Deflect, Guard, Calls, Winds,
        .. Strikes, Falters, Overshoots, Struck, Flinches, Kneels,
    ];

    private static PoseClip Strike(string name, Pose back, Pose through) => new(
        name, 0.62f, loops: false, (0f, back), (0.14f, back), (0.25f, through), (0.62f, through));

    private static PoseClip Cartwheel(string name, float side) => new(
        name, 0.6f, loops: false,
        (0f, Springing()),
        (0.13f, Wheeling(side * 65f, 0f)),
        (0.25f, Wheeling(side * 140f, 0.12f)),
        (0.36f, Wheeling(side * 215f, 0.12f)),
        (0.48f, Wheeling(side * 300f, 0f)),
        (0.6f, Crouched())) { Eased = false };

    private static Pose Springing() => Squat(-0.24f);

    private static Pose Squat(float down) => new Pose()
        .Hips(y: down)
        .Turn(BodyPart.Torso, pitch: -26f).Turn(BodyPart.Head, pitch: 14f)
        .Turn(BodyPart.UpperArmLeft, pitch: -14f, roll: -50f).Turn(BodyPart.LowerArmLeft, pitch: 34f)
        .Turn(BodyPart.UpperArmRight, pitch: -14f, roll: 50f).Turn(BodyPart.LowerArmRight, pitch: 34f)
        .Turn(BodyPart.UpperLegLeft, pitch: 130f * -down + 24f, roll: -12f).Turn(BodyPart.LowerLegLeft, pitch: 200f * down - 34f).Turn(BodyPart.FootLeft, pitch: -70f * down + 10f)
        .Turn(BodyPart.UpperLegRight, pitch: 130f * -down + 24f, roll: 12f).Turn(BodyPart.LowerLegRight, pitch: 200f * down - 34f).Turn(BodyPart.FootRight, pitch: -70f * down + 10f);

    private static Pose Crouched() => new Pose()
        .Hips(y: -0.3f)
        .Turn(BodyPart.Torso, pitch: -24f).Turn(BodyPart.Head, pitch: 10f)
        .Turn(BodyPart.UpperArmLeft, pitch: 30f, roll: -36f).Turn(BodyPart.LowerArmLeft, pitch: 40f)
        .Turn(BodyPart.UpperArmRight, pitch: 10f, roll: 40f).Turn(BodyPart.LowerArmRight, pitch: 40f)
        .Turn(BodyPart.UpperLegLeft, pitch: 66f).Turn(BodyPart.LowerLegLeft, pitch: -92f).Turn(BodyPart.FootLeft, pitch: 26f)
        .Turn(BodyPart.UpperLegRight, pitch: 40f).Turn(BodyPart.LowerLegRight, pitch: -92f).Turn(BodyPart.FootRight, pitch: 20f);

    private static Pose Reaching() => new Pose()
        .Turn(BodyPart.Torso, pitch: 8f).Turn(BodyPart.Head, pitch: -6f)
        .Turn(BodyPart.UpperArmLeft, pitch: 130f, roll: -24f).Turn(BodyPart.LowerArmLeft, pitch: 10f)
        .Turn(BodyPart.UpperArmRight, pitch: 130f, roll: 24f).Turn(BodyPart.LowerArmRight, pitch: 10f)
        .Turn(BodyPart.UpperLegLeft, pitch: 14f).Turn(BodyPart.LowerLegLeft, pitch: -12f).Turn(BodyPart.FootLeft, pitch: -40f)
        .Turn(BodyPart.UpperLegRight, pitch: -10f).Turn(BodyPart.LowerLegRight, pitch: -14f).Turn(BodyPart.FootRight, pitch: -40f);

    private static Pose Tucked(float over) => new Pose()
        .Turn(BodyPart.Pelvis, pitch: over)
        .Turn(BodyPart.Torso, pitch: -46f).Turn(BodyPart.Head, pitch: -32f)
        .Turn(BodyPart.UpperArmLeft, pitch: 72f, roll: 14f).Turn(BodyPart.LowerArmLeft, pitch: 70f)
        .Turn(BodyPart.UpperArmRight, pitch: 72f, roll: -14f).Turn(BodyPart.LowerArmRight, pitch: 70f)
        .Turn(BodyPart.UpperLegLeft, pitch: 110f).Turn(BodyPart.LowerLegLeft, pitch: -122f)
        .Turn(BodyPart.UpperLegRight, pitch: 102f).Turn(BodyPart.LowerLegRight, pitch: -116f);

    private static Pose Arched(float over, float down) => new Pose()
        .Hips(y: down)
        .Turn(BodyPart.Pelvis, pitch: over)
        .Turn(BodyPart.Torso, pitch: 24f).Turn(BodyPart.Head, pitch: 20f)
        .Turn(BodyPart.UpperArmLeft, pitch: 172f, roll: -8f).Turn(BodyPart.UpperArmRight, pitch: 172f, roll: 8f)
        .Turn(BodyPart.UpperLegLeft, pitch: -12f).Turn(BodyPart.LowerLegLeft, pitch: -18f).Turn(BodyPart.FootLeft, pitch: -50f)
        .Turn(BodyPart.UpperLegRight, pitch: 22f).Turn(BodyPart.LowerLegRight, pitch: -30f).Turn(BodyPart.FootRight, pitch: -50f);

    private static Pose Wheeling(float over, float down) => new Pose()
        .Hips(y: down)
        .Turn(BodyPart.Pelvis, roll: over)
        .Turn(BodyPart.UpperArmLeft, roll: -148f).Turn(BodyPart.UpperArmRight, roll: 148f)
        .Turn(BodyPart.UpperLegLeft, roll: -38f).Turn(BodyPart.FootLeft, pitch: -46f)
        .Turn(BodyPart.UpperLegRight, roll: 38f).Turn(BodyPart.FootRight, pitch: -46f);

    private static Pose OnOneKnee() => new Pose()
        .Hips(y: -0.44f)
        .Turn(BodyPart.Torso, pitch: -44f, yaw: -10f).Turn(BodyPart.Head, pitch: 26f)
        .Turn(BodyPart.UpperLegLeft, pitch: 82f, roll: -14f).Turn(BodyPart.LowerLegLeft, pitch: -82f)
        .Turn(BodyPart.UpperLegRight, pitch: -6f, roll: 14f).Turn(BodyPart.LowerLegRight, pitch: -84f).Turn(BodyPart.FootRight, pitch: -60f)
        .Turn(BodyPart.UpperArmLeft, pitch: 48f, roll: 4f).Turn(BodyPart.LowerArmLeft, pitch: 6f)
        .Turn(BodyPart.UpperArmRight, pitch: -62f, roll: 54f).Turn(BodyPart.LowerArmRight, pitch: 4f);

    private static Pose Beaten(float bowed) => new Pose()
        .Hips(y: -0.42f)
        .Turn(BodyPart.Torso, pitch: bowed).Turn(BodyPart.Head, pitch: -22f)
        .Turn(BodyPart.UpperLegLeft, pitch: 78f, roll: -6f).Turn(BodyPart.LowerLegLeft, pitch: -78f)
        .Turn(BodyPart.UpperLegRight, pitch: -4f).Turn(BodyPart.LowerLegRight, pitch: -86f).Turn(BodyPart.FootRight, pitch: -80f)
        .Turn(BodyPart.UpperArmLeft, pitch: 40f, roll: 10f).Turn(BodyPart.LowerArmLeft, pitch: 46f)
        .Turn(BodyPart.UpperArmRight, pitch: 52f, roll: -6f).Turn(BodyPart.LowerArmRight, pitch: 10f);

    private static Pose Spent(float over, float sway) => new Pose()
        .Hips(y: -0.14f)
        .Turn(BodyPart.Torso, pitch: over, roll: sway).Turn(BodyPart.Head, pitch: 12f)
        .Turn(BodyPart.UpperArmLeft, pitch: 24f, roll: -46f).Turn(BodyPart.LowerArmLeft, pitch: 20f)
        .Turn(BodyPart.UpperArmRight, pitch: 46f, roll: 8f).Turn(BodyPart.LowerArmRight, pitch: 4f)
        .Turn(BodyPart.UpperLegLeft, pitch: 42f).Turn(BodyPart.LowerLegLeft, pitch: -46f)
        .Turn(BodyPart.UpperLegRight, pitch: -22f).Turn(BodyPart.LowerLegRight, pitch: -22f).Turn(BodyPart.FootRight, pitch: -20f);

    private static Pose Guarding(float turned, float across) => new Pose()
        .Hips(y: -0.08f)
        .Turn(BodyPart.Torso, yaw: turned * 0.5f).Turn(BodyPart.Head, yaw: -turned * 0.4f)
        .Turn(BodyPart.UpperArmRight, pitch: 66f, roll: -8f + across * 0.5f).Turn(BodyPart.LowerArmRight, pitch: 62f, roll: across)
        .Turn(BodyPart.UpperArmLeft, pitch: 20f, roll: -34f).Turn(BodyPart.LowerArmLeft, pitch: 60f)
        .Turn(BodyPart.UpperLegLeft, pitch: 24f).Turn(BodyPart.LowerLegLeft, pitch: -30f)
        .Turn(BodyPart.UpperLegRight, pitch: -14f).Turn(BodyPart.LowerLegRight, pitch: -18f);

    private static Pose Lunge(float down, float torso, float arm, float elbow, float across) => new Pose()
        .Hips(y: down)
        .Turn(BodyPart.Torso, pitch: torso, yaw: -across * 0.5f).Turn(BodyPart.Head, pitch: -torso * 0.6f, yaw: across * 0.3f)
        .Turn(BodyPart.UpperArmRight, pitch: arm, roll: across).Turn(BodyPart.LowerArmRight, pitch: elbow)
        .Turn(BodyPart.UpperArmLeft, pitch: -30f, roll: -46f).Turn(BodyPart.LowerArmLeft, pitch: 24f)
        .Turn(BodyPart.UpperLegLeft, pitch: 34f - 110f * down).Turn(BodyPart.LowerLegLeft, pitch: -34f + 120f * down)
        .Turn(BodyPart.UpperLegRight, pitch: -24f + 40f * down).Turn(BodyPart.LowerLegRight, pitch: -12f).Turn(BodyPart.FootRight, pitch: 20f);

    private static Pose Coiled(float down, float turned) => new Pose()
        .Hips(y: down)
        .Turn(BodyPart.Torso, pitch: -14f, yaw: -turned).Turn(BodyPart.Head, pitch: 6f, yaw: turned * 0.9f)
        .Turn(BodyPart.UpperArmRight, pitch: -30f, roll: 52f).Turn(BodyPart.LowerArmRight, pitch: 24f)
        .Turn(BodyPart.UpperArmLeft, pitch: 78f, roll: -10f).Turn(BodyPart.LowerArmLeft, pitch: 20f)
        .Turn(BodyPart.UpperLegLeft, pitch: 40f - 90f * down).Turn(BodyPart.LowerLegLeft, pitch: -40f + 110f * down)
        .Turn(BodyPart.UpperLegRight, pitch: -26f + 30f * down).Turn(BodyPart.LowerLegRight, pitch: -24f).Turn(BodyPart.FootRight, pitch: 20f);
}
