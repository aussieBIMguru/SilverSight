namespace SilverSight.Sim.Bodies;

/// <summary>
/// A short animation: poses at set times, blended in between and usually looped. A held pose is a clip with
/// one key. Sampling is a pure function of time, so an animation looks the same in a replay.
/// </summary>
public sealed class PoseClip
{
    private readonly (float Time, Pose Pose)[] _keys;

    /// <summary>Creates a clip.</summary>
    /// <param name="name">The name levels and code refer to it by.</param>
    /// <param name="length">Seconds it lasts; after that a looping clip starts again.</param>
    /// <param name="loops">Whether it repeats or holds its last pose.</param>
    /// <param name="keys">Poses and the times they are reached, in order, starting at 0.</param>
    public PoseClip(string name, float length, bool loops, params (float Time, Pose Pose)[] keys)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(keys.Length, 1);
        Name = name;
        Length = MathF.Max(length, 0.001f);
        Loops = loops;
        _keys = keys;
    }

    /// <summary>The name levels and code refer to it by.</summary>
    public string Name { get; }

    /// <summary>Seconds it lasts.</summary>
    public float Length { get; }

    /// <summary>Whether it repeats.</summary>
    public bool Loops { get; }

    /// <summary>
    /// Whether limbs ease in and out of each key. True for most clips. A walk sets it false: a planted foot
    /// only stays put if the leg over it swings back at an even rate.
    /// </summary>
    public bool Eased { get; init; } = true;

    /// <summary>A clip that just holds one pose.</summary>
    public static PoseClip Held(string name, Pose pose) => new(name, 1f, loops: true, (0f, pose));

    /// <summary>Writes the pose at a time into <paramref name="into"/>. Allocates nothing.</summary>
    public void Sample(double seconds, Pose into)
    {
        float time = Loops
            ? (float)(seconds - Math.Floor(seconds / Length) * Length)
            : (float)Math.Clamp(seconds, 0.0, Length);

        // Find the keys either side. A looping clip blends from its last key back round to its first.
        int next = 0;
        while (next < _keys.Length && _keys[next].Time <= time)
        {
            next++;
        }

        (float Time, Pose Pose) from = _keys[Math.Max(0, next - 1)];
        (float Time, Pose Pose) to;
        float toTime;
        if (next < _keys.Length)
        {
            to = _keys[next];
            toTime = to.Time;
        }
        else if (Loops)
        {
            to = _keys[0];
            toTime = Length;
        }
        else
        {
            into.CopyFrom(from.Pose);
            return;
        }

        float span = toTime - from.Time;
        float amount = span <= 1e-5f ? 1f : (time - from.Time) / span;

        // Ease in and out of each key, so limbs slow as they change direction.
        Pose.Blend(from.Pose, to.Pose, Eased ? amount * amount * (3f - 2f * amount) : amount, into);
    }
}

/// <summary>The poses and clips characters use so far. Angles are first guesses, judged from pictures.</summary>
public static class Poses
{
    /// <summary>Hips this far below standing put one knee on the ground.</summary>
    private const float KneelDrop = -0.4f;

    /// <summary>Standing at ease, arms a little out from the sides.</summary>
    public static Pose Stand { get; } = new Pose()
        .Turn(BodyPart.UpperArmLeft, roll: -5f).Turn(BodyPart.UpperArmRight, roll: 5f)
        .Turn(BodyPart.LowerArmLeft, pitch: 8f).Turn(BodyPart.LowerArmRight, pitch: 8f);

    /// <summary>Standing square with a pistol held out in both hands.</summary>
    public static Pose Aim { get; } = new Pose()
        .Turn(BodyPart.Torso, yaw: -12f).Turn(BodyPart.Head, yaw: 12f)
        .Turn(BodyPart.UpperArmRight, pitch: 86f, roll: -8f).Turn(BodyPart.LowerArmRight, pitch: 4f)
        .Turn(BodyPart.UpperArmLeft, pitch: 70f, roll: 28f).Turn(BodyPart.LowerArmLeft, pitch: 26f)
        .Turn(BodyPart.UpperLegLeft, pitch: 14f).Turn(BodyPart.LowerLegLeft, pitch: -16f)
        .Turn(BodyPart.UpperLegRight, pitch: -10f).Turn(BodyPart.FootRight, pitch: 10f)
        .Hips(y: -0.02f);

    /// <summary>Down on the right knee, aiming.</summary>
    public static Pose Kneel { get; } = new Pose()
        .Hips(y: KneelDrop)
        .Turn(BodyPart.Torso, pitch: 6f)
        .Turn(BodyPart.UpperLegLeft, pitch: 76f).Turn(BodyPart.LowerLegLeft, pitch: -76f)
        .Turn(BodyPart.UpperLegRight, pitch: -4f).Turn(BodyPart.LowerLegRight, pitch: -86f).Turn(BodyPart.FootRight, pitch: -88f)
        .Turn(BodyPart.UpperArmRight, pitch: 82f, roll: -8f)
        .Turn(BodyPart.UpperArmLeft, pitch: 68f, roll: 28f).Turn(BodyPart.LowerArmLeft, pitch: 26f);

    /// <summary>Hands up.</summary>
    public static Pose Surrender { get; } = new Pose()
        .Turn(BodyPart.Head, pitch: -6f)
        .Turn(BodyPart.UpperArmLeft, roll: -112f).Turn(BodyPart.LowerArmLeft, roll: -58f)
        .Turn(BodyPart.UpperArmRight, roll: 112f).Turn(BodyPart.LowerArmRight, roll: 58f);

    /// <summary>Flat on the back, arms flung out. Where a figure ends up at 0 health until M4 gives it a fall.</summary>
    public static Pose Down { get; } = new Pose()
        .Hips(y: 0.15f - Skeleton.Human.HipHeight, z: 0.5f)
        .Turn(BodyPart.Pelvis, pitch: 90f)
        .Turn(BodyPart.Head, yaw: 25f)
        .Turn(BodyPart.UpperArmLeft, roll: -55f).Turn(BodyPart.UpperArmRight, roll: 40f).Turn(BodyPart.LowerArmRight, pitch: 30f)
        .Turn(BodyPart.UpperLegLeft, roll: -8f).Turn(BodyPart.UpperLegRight, roll: 12f, pitch: 10f).Turn(BodyPart.LowerLegRight, pitch: -25f)
        .Turn(BodyPart.FootLeft, pitch: -40f).Turn(BodyPart.FootRight, pitch: -40f);

    /// <summary>A hostage: on both knees, hands behind the back, head bowed. A first guess, not yet seen.</summary>
    public static Pose HeldPose { get; } = new Pose()
        .Hips(y: -0.47f)
        .Turn(BodyPart.Torso, pitch: 8f).Turn(BodyPart.Head, pitch: 20f)
        .Turn(BodyPart.LowerLegLeft, pitch: -88f).Turn(BodyPart.FootLeft, pitch: -85f)
        .Turn(BodyPart.LowerLegRight, pitch: -88f).Turn(BodyPart.FootRight, pitch: -85f)
        .Turn(BodyPart.UpperArmLeft, pitch: -28f, roll: 6f).Turn(BodyPart.LowerArmLeft, roll: 42f)
        .Turn(BodyPart.UpperArmRight, pitch: -28f, roll: -6f).Turn(BodyPart.LowerArmRight, roll: -42f);

    /// <summary>
    /// Down on both knees with the arms over the head: someone frightened by gunfire. The legs are the held
    /// pose's, so a coat or a skirt hangs straight. The first guess was a deep squat with the thighs past
    /// level, which Gavin saw as "bends over weirdly and doesn't sit neatly".
    /// </summary>
    public static Pose CowerPose { get; } = new Pose()
        .Hips(y: -0.47f)
        .Turn(BodyPart.Torso, pitch: 24f).Turn(BodyPart.Head, pitch: 26f)
        .Turn(BodyPart.LowerLegLeft, pitch: -88f).Turn(BodyPart.FootLeft, pitch: -85f)
        .Turn(BodyPart.LowerLegRight, pitch: -88f).Turn(BodyPart.FootRight, pitch: -85f)

        // The arms are the surrender's, folded further: elbows out, hands onto the head.
        .Turn(BodyPart.UpperArmLeft, roll: -105f).Turn(BodyPart.LowerArmLeft, roll: -118f)
        .Turn(BodyPart.UpperArmRight, roll: 105f).Turn(BodyPart.LowerArmRight, roll: 118f);

    /// <summary>
    /// Sat on a seat about knee high: hips down to it, thighs out in front, shins down, hands in the lap.
    /// The figure is placed on the seat itself, not in front of it. A first guess, not yet seen.
    /// </summary>
    public static Pose SitPose { get; } = new Pose()
        .Hips(y: -0.4f)
        .Turn(BodyPart.Torso, pitch: 4f).Turn(BodyPart.Head, pitch: 6f)
        .Turn(BodyPart.UpperLegLeft, pitch: 86f).Turn(BodyPart.LowerLegLeft, pitch: -86f)
        .Turn(BodyPart.UpperLegRight, pitch: 86f).Turn(BodyPart.LowerLegRight, pitch: -86f)
        .Turn(BodyPart.UpperArmLeft, pitch: 24f, roll: -6f).Turn(BodyPart.LowerArmLeft, pitch: 58f)
        .Turn(BodyPart.UpperArmRight, pitch: 24f, roll: 6f).Turn(BodyPart.LowerArmRight, pitch: 58f);

    /// <summary>
    /// Frightened without getting up: still sat, bent forward over the knees, hands onto the back of the
    /// head. Someone in a seat who dropped to their knees where they were knelt inside the seat (Gavin,
    /// 24 Dec 2026).
    /// </summary>
    /// <remarks>
    /// A pitch turns a part about its joint the way it swings a hanging leg forward, so a torso, which
    /// stands up from its joint, leans forward on a negative one. The first build of this pose had it
    /// positive: everyone frightened in a seat threw themselves back through the seat's back.
    /// </remarks>
    public static Pose SitCowerPose { get; } = new Pose()
        .Hips(y: -0.4f)
        .Turn(BodyPart.Torso, pitch: -32f).Turn(BodyPart.Head, pitch: -20f)
        .Turn(BodyPart.UpperLegLeft, pitch: 86f).Turn(BodyPart.LowerLegLeft, pitch: -86f)
        .Turn(BodyPart.UpperLegRight, pitch: 86f).Turn(BodyPart.LowerLegRight, pitch: -86f)

        // Elbows forward, not out: in a window seat the wall is a hand's width from the shoulder, and
        // elbows held out sideways went through it.
        .Turn(BodyPart.UpperArmLeft, pitch: 112f, roll: -6f).Turn(BodyPart.LowerArmLeft, pitch: 122f)
        .Turn(BodyPart.UpperArmRight, pitch: 112f, roll: 6f).Turn(BodyPart.LowerArmRight, pitch: 122f);

    /// <summary>
    /// Out cold or dead in a seat: still sat, slumped forward, forearms on the knees. Someone struck in
    /// a seat used to be slid off it and laid flat, and between two seats a body's length does not fit:
    /// it lay through the seat behind.
    /// </summary>
    public static Pose SitSlumpPose { get; } = new Pose()
        .Hips(y: -0.4f)
        .Turn(BodyPart.Torso, pitch: -30f).Turn(BodyPart.Head, pitch: -34f, yaw: 14f)
        .Turn(BodyPart.UpperLegLeft, pitch: 86f).Turn(BodyPart.LowerLegLeft, pitch: -86f)
        .Turn(BodyPart.UpperLegRight, pitch: 86f).Turn(BodyPart.LowerLegRight, pitch: -80f)
        .Turn(BodyPart.UpperArmLeft, pitch: 44f, roll: -4f).Turn(BodyPart.LowerArmLeft, pitch: 58f)
        .Turn(BodyPart.UpperArmRight, pitch: 50f, roll: 4f).Turn(BodyPart.LowerArmRight, pitch: 50f);
    /// <summary>
    /// Asleep on the back in a bed: straight, arms in, hands on the stomach. The fall's end pose has the
    /// arms flung out, wider than a bunk.
    /// </summary>
    public static Pose AsleepPose { get; } = new Pose()
        .Hips(y: 0.15f - Skeleton.Human.HipHeight, z: 0.5f)
        .Turn(BodyPart.Pelvis, pitch: 90f)
        .Turn(BodyPart.Head, yaw: 20f)
        .Turn(BodyPart.UpperArmLeft, roll: -5f).Turn(BodyPart.LowerArmLeft, pitch: 30f, roll: 42f)
        .Turn(BodyPart.UpperArmRight, roll: 5f).Turn(BodyPart.LowerArmRight, pitch: 30f, roll: -42f)
        .Turn(BodyPart.FootLeft, pitch: -40f).Turn(BodyPart.FootRight, pitch: -40f);

    private static readonly Pose Breathe = new Pose()
        .Turn(BodyPart.Torso, pitch: 2.5f).Turn(BodyPart.Head, pitch: -2.5f, yaw: 6f)
        .Turn(BodyPart.UpperArmLeft, pitch: 4f, roll: -7f).Turn(BodyPart.UpperArmRight, pitch: 4f, roll: 7f)
        .Turn(BodyPart.LowerArmLeft, pitch: 10f).Turn(BodyPart.LowerArmRight, pitch: 10f);

    private static readonly Pose StrideLeft = new Pose()
        .Turn(BodyPart.Torso, pitch: 4f)
        .Turn(BodyPart.UpperLegLeft, pitch: 30f).Turn(BodyPart.LowerLegLeft, pitch: -12f)
        .Turn(BodyPart.UpperLegRight, pitch: -24f).Turn(BodyPart.LowerLegRight, pitch: -32f).Turn(BodyPart.FootRight, pitch: 20f)
        .Turn(BodyPart.UpperArmLeft, pitch: -22f, roll: -4f).Turn(BodyPart.LowerArmLeft, pitch: 14f)
        .Turn(BodyPart.UpperArmRight, pitch: 26f, roll: 4f).Turn(BodyPart.LowerArmRight, pitch: 28f)
        .Hips(y: -0.03f);

    /// <summary>Every clip, by name.</summary>
    public static IReadOnlyDictionary<string, PoseClip> Clips { get; } = new[]
    {
        new PoseClip("idle", 3.2f, loops: true, (0f, Stand), (1.6f, Breathe)),
        PoseClip.Held("aim", Aim),
        PoseClip.Held("kneel", Kneel),
        PoseClip.Held("surrender", Surrender),
        PoseClip.Held("held", HeldPose),
        PoseClip.Held("cower", CowerPose),
        PoseClip.Held("sit", SitPose),
        PoseClip.Held("sit_cower", SitCowerPose),
        PoseClip.Held("sit_slump", SitSlumpPose),
        PoseClip.Held("asleep", AsleepPose),
        new PoseClip("walk", 0.9f, loops: true, (0f, StrideLeft), (0.45f, StrideLeft.Mirrored())),
        new PoseClip("down", 0.5f, loops: false, (0f, Down)),
    }.ToDictionary(clip => clip.Name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// The clip with a name, or the idle clip if there is none. Looks here first, then among the guards'
    /// clips and their reactions.
    /// </summary>
    public static PoseClip Find(string name)
    {
        if (Clips.TryGetValue(name, out PoseClip? clip))
        {
            return clip;
        }

        // By index: walking these lists through their interface would allocate, and a posed figure asks
        // for its clip every time it is drawn.
        for (int i = 0; i < GuardClips.All.Count; i++)
        {
            if (string.Equals(GuardClips.All[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return GuardClips.All[i];
            }
        }

        for (int i = 0; i < BreachClips.All.Count; i++)
        {
            if (string.Equals(BreachClips.All[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return BreachClips.All[i];
            }
        }

        for (int i = 0; i < TwinClips.All.Count; i++)
        {
            if (string.Equals(TwinClips.All[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return TwinClips.All[i];
            }
        }

        for (int i = 0; i < RideClips.All.Count; i++)
        {
            if (string.Equals(RideClips.All[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return RideClips.All[i];
            }
        }

        for (int i = 0; i < ReactionClips.All.Count; i++)
        {
            if (string.Equals(ReactionClips.All[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return ReactionClips.All[i];
            }
        }

        // A story's own (StoryClips.cs, R34), last: a man at a microphone, on a telephone.
        return StoryClips.Find(name) ?? Clips["idle"];
    }
}

/// <summary>What a character wears, as texture names. The view picks the textures up by these.</summary>
/// <param name="Name">The name levels refer to it by.</param>
/// <param name="Face">Front of the head.</param>
/// <param name="Head">Hair: the sides, back and top of the head.</param>
/// <param name="Hat">Front of the cap, with its badge; null for a bare head. The rest of the cap is cloth.</param>
/// <param name="Chest">Front of the torso.</param>
/// <param name="Cloth">Sleeves, trousers and back.</param>
/// <param name="Skin">Hands and nose.</param>
/// <param name="Boot">Feet.</param>
public sealed record Outfit(string Name, string Face, string Head, string? Hat, string Chest, string Cloth, string Skin, string Boot)
{
    /// <summary>Which body wears it.</summary>
    public BodyBuild Build { get; init; }

    /// <summary>Whether it has a skirt, or a coat's skirts, and how long.</summary>
    public SkirtLength Skirt { get; init; }

    /// <summary>The legs, when they aren't the cloth of the rest: stockings or bare skin under a skirt. Null for the cloth.</summary>
    public string? Legs { get; init; }

    /// <summary>The arms, when they aren't sleeved in the cloth: bare, for an evening dress. Null for the cloth.</summary>
    public string? Arms { get; init; }

    /// <summary>What covers the nose, when it isn't the skin of the hands: a mask's own stuff, a bag. Null for the skin.</summary>
    public string? Nose { get; init; }

    /// <summary>The crown of the hat, when it isn't the cloth: a hard hat's shell. Null for the cloth.</summary>
    public string? HatCloth { get; init; }

    /// <summary>
    /// True where the hat is a helmet that stops a round (Act Three, R62): the top half of the head is covered until it is
    /// knocked off. The helmets of Acts One and Two are only hats, and stay so.
    /// </summary>
    public bool Helmet { get; init; }

    /// <summary>True for a bowler: a round crown and a brim all the way round, in place of a cap and its peak. Only looked at: a shot is tested against the same block.</summary>
    public bool Bowler { get; init; }

    /// <summary>A hood pushed back off the head, in this texture: a roll of cloth that lies behind the neck and on the shoulders. Null for none.</summary>
    public string? HoodDown { get; init; }

    /// <summary>Hair worn long: a shaped piece on the back of the head, in this texture. Null for cropped hair.</summary>
    public string? Hair { get; init; }

    /// <summary>With <see cref="Hair"/>: true for hair pinned up in a knot, false for a bob to the jaw.</summary>
    public bool HairUp { get; init; }

    /// <summary>
    /// True for someone whose left arm ends above the elbow: the forearm and hand are not drawn, and the
    /// sleeve is all there is (R36). Off for everyone else. Only looked at: such a figure is for a scene
    /// and not a fight, and the blocks a shot is tested against are unchanged.
    /// </summary>
    public bool EmptySleeve { get; init; }

    /// <summary>What the left forearm and hand are made of, when they are not the ones they were born with: Pemberton's new arm (R59). Null for the sleeve and the skin.</summary>
    public string? NewArm { get; init; }

    /// <summary>The skeleton this outfit is worn on.</summary>
    public Skeleton Skeleton => Skeleton.For(Build, Skirt);

    /// <summary>A rig hand in orange overalls and a hard hat (LOOKS.md).</summary>
    public static Outfit Crew { get; } = new("crew", "face_guard_b", "hair_brown", "hat_hard", "overalls_orange", "cloth_orange", "skin", "boot") { HatCloth = "cloth_yellow" };

    /// <summary>A woman of the rig's crew, in the same overalls, her hair in a bob under the hat.</summary>
    public static Outfit CrewWoman { get; } = Crew with
    {
        Name = "crew_woman", Build = BodyBuild.Woman, Face = "face_woman_a", Head = "hair_dark", Hair = "hair_all_dark",
    };

    /// <summary>A doctor or scientist in a white coat to the knee, bare-headed, her hair pinned up.</summary>
    public static Outfit CoatWoman { get; } = new("coat_woman", "face_woman_b", "hair_brown", null, "coat_white", "cloth_white", "skin", "boot")
    {
        Build = BodyBuild.Woman, Skirt = SkirtLength.Knee, Legs = "cloth_grey", Hair = "hair_all_brown", HairUp = true,
    };

    /// <summary>A man in the same white coat.</summary>
    public static Outfit CoatMan { get; } = new("coat_man", "face_guard_a", "hair_dark", null, "coat_white", "cloth_white", "skin", "boot")
    {
        Skirt = SkirtLength.Knee, Legs = "cloth_grey",
    };

    /// <summary>A woman in a long green evening dress, bare-armed, her hair pinned up: for the embassy (LOOKS.md).</summary>
    public static Outfit EveningDress { get; } = new("evening_dress", "face_woman_a", "hair_dark", null, "dress_green", "cloth_green", "skin", "boot")
    {
        Build = BodyBuild.Woman, Skirt = SkirtLength.Long, Arms = "skin", Legs = "skin", Hair = "hair_all_dark", HairUp = true,
    };

    /// <summary>A guard in olive fatigues and a cap.</summary>
    public static Outfit Guard { get; } = new("guard", "face_guard_a", "hair_dark", "cap_olive", "uniform_olive", "cloth_olive", "skin", "boot");

    /// <summary>An officer in grey and a cap.</summary>
    public static Outfit Officer { get; } = new("officer", "face_guard_b", "hair_brown", "cap_grey", "uniform_grey", "cloth_grey", "skin", "boot");

    /// <summary>A guard who has lost his cap.</summary>
    public static Outfit BareHeaded { get; } = Guard with { Name = "guard_bare", Hat = null };

    /// <summary>A winter sentry: a grey greatcoat to the knee and a fur cap (LOOKS.md, Barracks).</summary>
    public static Outfit Sentry { get; } = new("sentry", "face_guard_a", "hair_dark", "cap_fur", "greatcoat", "cloth_grey", "skin", "boot")
    {
        Skirt = SkirtLength.Knee, Legs = "cloth_grey", HatCloth = "hair_all_dark",
    };

    /// <summary>An officer out of doors: the same greatcoat under his grey cap.</summary>
    public static Outfit OfficerCoat { get; } = Sentry with { Name = "officer_coat", Face = "face_guard_b", Head = "hair_brown", Hat = "cap_grey", HatCloth = null };

    /// <summary>A soldier indoors, in grey with a cap.</summary>
    public static Outfit Soldier { get; } = new("soldier", "face_guard_a", "hair_dark", "cap_grey", "uniform_grey", "cloth_grey", "skin", "boot");

    /// <summary>The commandant, as he sleeps: an officer with his cap off.</summary>
    public static Outfit Commandant { get; } = Officer with { Name = "commandant", Hat = null };

    /// <summary>A clerk: a soldier's grey, bare-headed. No soldier.</summary>
    public static Outfit Clerk { get; } = Soldier with { Name = "clerk", Hat = null, Face = "face_guard_b", Head = "hair_brown" };

    /// <summary>
    /// A man travelling: a grey suit, bare-headed. No coat skirts, so he can sit down in it (a seated
    /// man's knees came through a coat that hung straight: Gavin, 24 Dec 2026).
    /// </summary>
    public static Outfit Traveller { get; } = new("traveller", "face_guard_b", "hair_brown", null, "uniform_grey", "cloth_grey", "skin", "boot");

    /// <summary>A woman travelling: a green jacket and trousers, her hair in a bob.</summary>
    public static Outfit TravellerWoman { get; } = new("traveller_woman", "face_woman_a", "hair_dark", null, "dress_green", "cloth_green", "skin", "boot")
    {
        Build = BodyBuild.Woman, Hair = "hair_all_dark",
    };

    /// <summary>A city policeman: the grey tunic and cap, no greatcoat.</summary>
    public static Outfit Police { get; } = Soldier with { Name = "police", Face = "face_guard_a", Head = "hair_dark", Hat = "cap_grey" };

    /// <summary>A man in a long coat, bare-headed: someone's hired watcher, not in any uniform.</summary>
    public static Outfit Plainclothes { get; } = Sentry with { Name = "plainclothes", Hat = null, HatCloth = null, Face = "face_guard_b", Head = "hair_brown" };

    /// <summary>One of the Meridian's own in the street (STREETS): a near-black coat to the knee, a white collar, a wire at his ear.</summary>
    public static Outfit LongCoat { get; } = new("long_coat", "face_agent", "hair_dark", null, "coat_agent", "cloth_agent", "skin", "boot") { Skirt = SkirtLength.Knee, Legs = "cloth_agent" };

    /// <summary>People on their way to work, all in colours: a man in a short pale mac, and one in a rust jacket. No man but an agent wears a long coat here.</summary>
    public static Outfit CommuterMac { get; } = new("commuter_mac", "face_guard_a", "hair_dark", null, "coat_mac", "cloth_mac", "skin", "boot") { Legs = "cloth_grey" };

    /// <inheritdoc cref="CommuterMac"/>
    public static Outfit CommuterRust { get; } = CommuterMac with { Name = "commuter_rust", Face = "face_guard_b", Head = "hair_brown", Chest = "coat_rust", Cloth = "cloth_rust" };

    /// <summary>The women among them: a blue coat, and a dark red one.</summary>
    public static Outfit CommuterSky { get; } = CoatWoman with { Name = "commuter_sky", Chest = "coat_sky", Cloth = "cloth_sky" };

    /// <inheritdoc cref="CommuterSky"/>
    public static Outfit CommuterBerry { get; } = new("commuter_berry", "face_woman_a", "hair_dark", null, "coat_berry", "cloth_berry", "skin", "boot")
    {
        Build = BodyBuild.Woman, Skirt = SkirtLength.Knee, Legs = "cloth_grey", Hair = "hair_all_dark",
    };

    public static Outfit Hired { get; } = Sentry with { Name = "hired", Hat = null, HatCloth = null, Face = "face_guard_b" };

    /// <summary>The one who gives the hired men their orders: the same overcoat, and a flat cap.</summary>
    public static Outfit HiredHat { get; } = Sentry with { Name = "hired_hat", Hat = "cap_grey", HatCloth = null, Head = "hair_brown" };

    /// <summary>A man at a reception: a dark evening suit over a white shirt front (EMBASSY).</summary>
    public static Outfit Guest { get; } = new("guest", "face_guard_b", "hair_brown", null, "suit_evening", "cloth_black", "skin", "boot");

    /// <summary>Another guest: the same suit, a darker head.</summary>
    public static Outfit GuestDark { get; } = Guest with { Name = "guest_dark", Face = "face_guard_a", Head = "hair_dark" };

    /// <summary>A woman at a reception in a long dark red dress, her brown hair pinned up.</summary>
    public static Outfit EveningDressRed { get; } = EveningDress with
    {
        Name = "evening_dress_red", Face = "face_woman_b", Head = "hair_brown", Chest = "dress_red", Cloth = "cloth_red", Hair = "hair_all_brown",
    };

    /// <summary>A waiter: a white jacket buttoned to the neck over dark trousers.</summary>
    public static Outfit Waiter { get; } = new("waiter", "face_guard_a", "hair_dark", null, "jacket_white", "cloth_white", "skin", "boot") { Legs = "cloth_black" };

    /// <summary>House security in plain clothes: a grey suit, bare-headed, and not there for the music.</summary>
    public static Outfit Security { get; } = Traveller with { Name = "security", Face = "face_guard_a", Head = "hair_dark" };

    /// <summary>The Registry's night staff: a dark blue tunic and cap (LOOKS.md, mission 6). They are on your side.</summary>
    public static Outfit Registry { get; } = new("registry", "face_guard_b", "hair_brown", "cap_blue", "uniform_blue", "cloth_blue", "skin", "boot");

    /// <summary>A woman of the night staff, in the same blue, her hair in a bob under the cap.</summary>
    public static Outfit RegistryWoman { get; } = Registry with
    {
        Name = "registry_woman", Build = BodyBuild.Woman, Face = "face_woman_a", Head = "hair_dark", Hair = "hair_all_dark",
    };

    /// <summary>Odette Marsh, the Chief's secretary: a blouse and skirt in her own teal, red hair to the jaw (LOOKS.md).</summary>
    public static Outfit MarshLook { get; } = new("marsh", "face_marsh", "hair_red", null, "blouse_teal", "cloth_teal", "skin", "boot")
    {
        Build = BodyBuild.Woman, Skirt = SkirtLength.Knee, Legs = "skin", Hair = "hair_all_red",
    };

    /// <summary>Section Chief Maud Ellery, working late: a dark green dress, brown hair up, and an exact look (STORY: "calm, kind, exact").</summary>
    public static Outfit ChiefLook { get; } = TravellerWoman with { Name = "chief", Face = "face_woman_b", Head = "hair_brown", Hair = "hair_all_brown" };

    /// <summary>A soldier of the river camp (JUNGLE): olive, and a bush hat with no badge.</summary>
    public static Outfit JungleSoldier { get; } = Guard with { Name = "jungle_soldier", Hat = "hat_bush", HatCloth = "cloth_olive" };

    /// <summary>A gun crew or the mast guard: the same olive under a steel helmet.</summary>
    public static Outfit JungleCrew { get; } = Guard with { Name = "jungle_crew", Hat = "helmet_steel", HatCloth = "cloth_olive", Face = "face_guard_b", Head = "hair_brown" };

    /// <summary>The camp's officer: olive, the peaked cap.</summary>
    public static Outfit JungleOfficer { get; } = Guard with { Name = "jungle_officer", Face = "face_guard_b", Head = "hair_brown" };

    /// <summary>A commando: a plain khaki smock and a knitted cap, and nothing on either to say whose he is.</summary>
    public static Outfit Commando { get; } = new("commando", "face_guard_b", "hair_dark", "cap_knit", "smock_plain", "cloth_khaki", "skin", "boot") { HatCloth = "cloth_khaki" };
    /// <summary>
    /// A yard guard in the rain: a black oilskin cape to the knee and a yellow sou'wester (LOOKS.md,
    /// mission 7). The cape is the coat's skirts, as LOOKS has it.
    /// </summary>
    public static Outfit RainCape { get; } = new("rain_cape", "face_guard_a", "hair_dark", "souwester", "cape_oilskin", "cloth_oilskin", "skin", "boot")
    {
        Skirt = SkirtLength.Knee, Legs = "cloth_grey", HatCloth = "cloth_yellow",
    };

    /// <summary>The front company's own night guard (TOWER): a dark blazer and trousers, bare-headed.</summary>
    public static Outfit TowerGuard { get; } = Guest with { Name = "tower_guard", Face = "face_guard_a", Head = "hair_dark" };

    /// <summary>Armed response (TOWER's lower floors): dark blue, and a steel helmet.</summary>
    public static Outfit TowerResponse { get; } = Registry with { Name = "tower_response", Face = "face_guard_a", Head = "hair_dark", Hat = "helmet_steel", HatCloth = "cloth_black" };

    /// <summary>An office cleaner on the night shift: a white overall jacket over dark trousers.</summary>
    public static Outfit Cleaner { get; } = Waiter with { Name = "cleaner", Face = "face_guard_b", Head = "hair_brown" };

    /// <summary>A woman of the same firm: a plain coat, her hair tied back.</summary>
    public static Outfit CleanerWoman { get; } = CoatWoman with { Name = "cleaner_woman" };
    /// <summary>
    /// One of the Chief's hired contractors (PRISON; LOOKS.md, mission 9): black, a cap, no badge, and
    /// nothing on it to say whose they are.
    /// </summary>
    public static Outfit Contractor { get; } = new("contractor", "face_guard_a", "hair_dark", "cap_black", "uniform_black", "cloth_black", "skin", "boot");

    /// <summary>A woman among them, in the same black, her hair in a bob under the cap.</summary>
    public static Outfit ContractorWoman { get; } = Contractor with
    {
        Name = "contractor_woman", Build = BodyBuild.Woman, Face = "face_woman_a", Hair = "hair_all_dark",
    };

    /// <summary>One of the Meridian's search party in the tunnels: a track worker's vest over his own black (SUBWAY).</summary>
    public static Outfit TunnelPatrol { get; } = Contractor with { Name = "tunnel_patrol", Chest = "vest_orange", Cloth = "cloth_orange", Legs = "cloth_black", HatCloth = "cloth_black" };

    /// <summary>The same men in a quarry's yellow, which shows up against its rock (QUARRY).</summary>
    public static Outfit QuarryGuard { get; } = TunnelPatrol with { Name = "quarry_guard", Chest = "vest_yellow", Cloth = "cloth_yellow" };

    /// <summary>A guard at a clean works, in its own colour and grey (FACTORY): nobody's soldier, and not to be taken for the Meridian's black.</summary>
    public static Outfit WorksGuard { get; } = TunnelPatrol with { Name = "works_guard", Chest = "cloth_teal", Cloth = "cloth_teal", Legs = "cloth_grey", HatCloth = "cloth_teal" };

    /// <summary>Whoever has a floor's card: the same black, bare-headed.</summary>
    public static Outfit ContractorChief { get; } = Contractor with { Name = "contractor_chief", Hat = null, Face = "face_guard_b", Head = "hair_brown" };

    /// <summary>Somebody held: the rig's orange overalls with no hat, which is what the place issues.</summary>
    public static Outfit Prisoner { get; } = Crew with { Name = "prisoner", Hat = null, HatCloth = null };

    /// <summary>
    /// One of Ellery's contractors on the mountain (SUMMIT): a white smock to the knee over white, and a
    /// fur cap. No badge.
    /// </summary>
    public static Outfit SnowSmock { get; } = new("snow_smock", "face_guard_a", "hair_dark", "cap_fur", "coat_white", "cloth_white", "skin", "boot")
    {
        Skirt = SkirtLength.Knee, Legs = "cloth_white", HatCloth = "cloth_white",
    };

    /// <summary>One of the Meridian's garrison in the castle (ESCAPE; Gavin, 29 Dec 2026: "in alpine coats and hats"): green wool to the knee with a fleece collar, and a hat with the fleece turned up.</summary>
    public static Outfit AlpineGuard { get; } = new("alpine_guard", "face_guard_a", "hair_dark", "cap_alpine", "coat_alpine", "cloth_alpine", "skin", "boot")
    {
        Skirt = SkirtLength.Knee, Legs = "cloth_grey", HatCloth = "cloth_alpine",
    };

    /// <summary>Their officer: the same coat, and a peaked grey cap.</summary>
    public static Outfit AlpineOfficer { get; } = AlpineGuard with { Name = "alpine_officer", Face = "face_guard_b", Head = "hair_brown", Hat = "cap_grey", HatCloth = null };

    /// <summary>One of the Meridian's garrison on the ice (SURFACE; Gavin, 30 Dec 2026: "wearing arctic jackets and furs when outside"): a blue parka over the hips with a ruff of pale fur, and a fur hat. To the knee it read as a greatcoat.</summary>
    public static Outfit ArcticGuard { get; } = new("arctic_guard", "face_guard_b", "hair_brown", "cap_arctic", "coat_arctic", "cloth_arctic", "skin", "boot")
    {
        Skirt = SkirtLength.Hip, Legs = "cloth_slate", HatCloth = "fur_pale",
    };

    /// <summary>The same with his hood drawn in, a scarf up and snow glasses on: those who ride, and those who come down ropes.</summary>
    public static Outfit ArcticRider { get; } = ArcticGuard with { Name = "arctic_rider", Face = "face_arctic", Head = "fur_pale" };

    /// <summary>
    /// A soldier of the volcano's garrison, as CAVES meets them: grey, under a steel helmet. (LOOKS.md gives
    /// the lair's guards a teal of their own, which is not painted yet; this stands in for it.)
    /// </summary>
    public static Outfit Garrison { get; } = Soldier with { Name = "garrison", Hat = "helmet_steel", HatCloth = "cloth_grey" };

    /// <summary>The garrison's officer: the same grey, the peaked cap.</summary>
    public static Outfit GarrisonOfficer { get; } = Officer with { Name = "garrison_officer" };

    /// <summary>Barnaby Quill (WORKSHOP): a white workshop coat, brown hair, no hat.</summary>
    public static Outfit QuillLook { get; } = CoatMan with { Name = "quill", Face = "face_guard_b", Head = "hair_brown" };

    /// <summary>One of Varrick's own works staff (LAIR): a grey boiler suit and a yellow hard hat.</summary>
    public static Outfit LairWorker { get; } = new("lair_worker", "face_guard_a", "hair_dark", "hat_hard", "boiler_grey", "cloth_grey", "skin", "boot") { HatCloth = "cloth_yellow" };

    /// <summary>Whoever has a stretch of the works: the same boiler suit, a white hat.</summary>
    public static Outfit LairForeman { get; } = LairWorker with { Name = "lair_foreman", Face = "face_guard_b", Head = "hair_brown", HatCloth = "cloth_white" };

    /// <summary>A steward of Varrick's table: the waiter's white jacket, and a pistol under it.</summary>
    public static Outfit Steward { get; } = Waiter with { Name = "steward" };

    /// <summary>
    /// His house guard: the lair's own teal tunic and an open helmet (LOOKS.md, mission 11: "Lair guards,
    /// `lair_teal`, open helmet"). R34: they were in dark suits, which is nobody's uniform.
    /// </summary>
    public static Outfit HouseGuard { get; } = new("house_guard", "face_guard_a", "hair_dark", "helmet_lair", "uniform_teal", "cloth_lair_teal", "skin", "boot") { HatCloth = "cloth_white" };

    /// <summary>A woman of the house guard, in the same teal, her hair in a bob under the helmet (LOOKS.md: the lair's guards are men and women).</summary>
    public static Outfit HouseGuardWoman { get; } = HouseGuard with { Name = "house_guard_woman", Build = BodyBuild.Woman, Face = "face_woman_a", Hair = "hair_all_dark" };

    /// <summary>A launch technician, locked up until wanted: a white coat.</summary>
    public static Outfit Technician { get; } = CoatMan with { Name = "technician" };

    /// <summary>A woman among them, in the same coat.</summary>
    public static Outfit TechnicianWoman { get; } = CoatWoman with { Name = "technician_woman" };

    /// <summary>Lukas Corvane: a dark evening suit and a dark hat (STORY: "polite, tidy, expensive").</summary>
    public static Outfit CorvaneLook { get; } = Guest with { Name = "corvane", Hat = "cloth_black", HatCloth = "cloth_black", Bowler = true };

    /// <summary>
    /// Control Officer Hask behind a desk (the ending, R36): the head he has in PRISON and SHIPYARD, in a
    /// grey suit with no coat over it, so he can sit down in it.
    /// </summary>
    public static Outfit HaskLook { get; } = Traveller with { Name = "hask" };

    /// <summary>The grey-haired man of the Meridian (STORY: EMBASSY's guest, and the ending's last scene): a dark evening suit, grey hair.</summary>
    public static Outfit MeridianLook { get; } = Guest with { Name = "meridian", Face = "face_grey", Head = "hair_grey" };

    /// <summary>
    /// Pemberton, who tested Quill's equipment (STORY §6: "a one-armed man waves in the final office
    /// scene"): a workshop coat, and an empty left sleeve.
    /// </summary>
    public static Outfit PembertonLook { get; } = CoatMan with { Name = "pemberton", EmptySleeve = true, Chest = "coat_singed", Cloth = "cloth_singed" };

    /// <summary>Pemberton with the arm Quill has made for him (the epilogue, R59).</summary>
    public static Outfit PembertonMended { get; } = PembertonLook with { Name = "pemberton_mended", EmptySleeve = false, NewArm = "metal_arm" };

    /// <summary>One of the Meridian's shadow operatives (ACT2_STORY §2): black, a balaclava, gloves, and no badge.</summary>
    public static Outfit Shadow { get; } = new("shadow", "face_balaclava", "balaclava", null, "shadow_smock", "cloth_black", "balaclava", "boot");

    /// <summary>One of the Meridian's hired men come ashore (RETREAT): the black of the field crew, under a hat for the sun.</summary>
    public static Outfit ShoreParty { get; } = Contractor with { Name = "meridian_shore", Hat = "hat_bush", HatCloth = "cloth_black" };

    /// <summary>
    /// The two who are waiting in the long room (RETREAT; Gavin: "hes in balaclava and suit so you can't see he's the same guy
    /// from the UN hostage meeting yet"): the suits you have met them in, and no face to either.
    /// </summary>
    public static Outfit SuitMasked { get; } = Guest with { Name = "suit_masked", Face = "face_balaclava", Head = "balaclava", Nose = "balaclava" };

    /// <inheritdoc cref="SuitMasked"/>
    public static Outfit SuitMaskedGrey { get; } = MeridianLook with { Name = "suit_masked_grey", Face = "face_balaclava", Head = "balaclava", Nose = "balaclava" };

    /// <summary>One of their elite: the same black under plates, with a helmet and its visor.</summary>
    public static Outfit ShadowElite { get; } = Shadow with { Name = "shadow_elite", Hat = "helmet_visor", HatCloth = "gun_black", Chest = "shadow_plates" };

    /// <summary>
    /// Sparrow, as the Meridian dresses them (UNDERWORKS; ACT2_STORY §2: "a mask"): a plain grey face with one dark
    /// visor across it, a slate coat to mid-thigh over black, and grey gloves. Nothing says who is under it, not even he or she.
    /// </summary>
    public static Outfit SparrowMasked { get; } = new("sparrow_masked", "mask_sparrow", "balaclava", null, "coat_sparrow", "cloth_slate", "cloth_grey", "boot")
    {
        Nose = "mask_plain", Legs = "cloth_black",
    };

    /// <summary>
    /// The same Sparrow with no mask and still no face (HAVEN; Gavin: a balaclava and night vision goggles, so that nobody can say who
    /// it is): a black hood, and goggles over what it leaves.
    /// </summary>
    public static Outfit SparrowHooded { get; } = SparrowMasked with { Name = "sparrow_hooded", Face = "face_goggles", Nose = "gun_black" };

    /// <summary>
    /// Stroud, seen at last (HAVEN; Gavin, 30 Dec 2026: "Immaculate, sixties"): thin, silver hair combed back, a charcoal suit with its
    /// waistcoat, and black gloves.
    /// </summary>
    public static Outfit Stroud { get; } = MeridianLook with { Name = "stroud", Face = "face_stroud", Head = "hair_silver", Chest = "suit_charcoal", Cloth = "cloth_charcoal", Skin = "cloth_black", Nose = "skin" };

    /// <summary>Somebody held, with a bag over the head (UNDERWORKS's lab).</summary>
    public static Outfit PrisonerHooded { get; } = Prisoner with { Name = "prisoner_hooded", Face = "sack_hood", Head = "sack_hood", Nose = "sack_hood" };

    /// <summary>The airport's own security (AIRPORT): blue, with a cap. They are staff, and nothing they do is a fight.</summary>
    public static Outfit AirportSecurity { get; } = Registry with { Name = "airport_security", Face = "face_guard_a", Head = "hair_dark" };

    /// <summary>Customs, in white shirts and black caps, and the woman at the end of the belt.</summary>
    public static Outfit CustomsOfficer { get; } = Waiter with { Name = "customs_officer", Hat = "cap_black", HatCloth = "cloth_black", Face = "face_guard_b", Head = "hair_brown" };

    /// <inheritdoc cref="CustomsOfficer"/>
    public static Outfit CustomsWoman { get; } = CustomsOfficer with { Name = "customs_woman", Build = BodyBuild.Woman, Face = "face_woman_b", Hair = "hair_all_brown" };

    /// <summary>Whoever stands behind a desk or a counter there: teal, bare-headed.</summary>
    public static Outfit DeskMan { get; } = Traveller with { Name = "desk_man", Chest = "blouse_teal", Cloth = "cloth_teal", Legs = "cloth_grey" };

    /// <inheritdoc cref="DeskMan"/>
    public static Outfit DeskWoman { get; } = DeskMan with { Name = "desk_woman", Build = BodyBuild.Woman, Face = "face_woman_b", Head = "hair_brown", Hair = "hair_all_brown" };

    /// <summary>A man who loads bags: orange, and a hard hat.</summary>
    public static Outfit BaggageHandler { get; } = Crew with { Name = "baggage_handler" };

    /// <summary>One of the Meridian's among them, in the yellow of the field crew and the black cap of nobody's.</summary>
    public static Outfit GroundAgent { get; } = QuarryGuard with { Name = "ground_agent" };

    /// <summary>The villa's own guard (FORTRESS): a balaclava with night glasses over it, a black vest and slate grey. He has thought of the dark.</summary>
    public static Outfit NightGuard { get; } = Shadow with { Name = "night_guard", Face = "face_goggles", Cloth = "cloth_slate", Nose = "gun_black" };

    /// <summary>A guard of the laboratory under it: a sealed blue suit and hood, a window for his face, and black gloves.</summary>
    public static Outfit Hazmat { get; } = new("hazmat", "face_hazmat", "cloth_hazmat", null, "suit_hazmat", "cloth_hazmat", "cloth_black", "boot") { Nose = "gun_black" };

    /// <summary>
    /// Sparrow with the hood down and the mask off, turned from the light (the epilogue, R59; Gavin: "face kept in shadow"): the slate coat, and a face
    /// that is a shape and no more. Still nobody's, and still neither he nor she.
    /// </summary>
    public static Outfit SparrowShaded { get; } = SparrowMasked with { Name = "sparrow_shaded", Face = "face_shade", Head = "hair_shade", Nose = "face_shade", HoodDown = "cloth_slate" };

    /// <summary>The councillor by day, speaking for the world (R59): the same man in a charcoal suit. The dinner jacket is for the table.</summary>
    public static Outfit CouncillorByDay { get; } = MeridianLook with { Name = "meridian_day", Chest = "suit_charcoal", Cloth = "cloth_charcoal" };

    /// <summary>The player, seen for the first time and not much of them (R59): black fatigues, black gloves, and the same shadow for a face.</summary>
    public static Outfit Eaglet { get; } = new("eaglet", "face_shade", "hair_shade", null, "uniform_black", "cloth_black", "cloth_black", "boot") { Nose = "face_shade" };

    /// <summary>The player as somebody else saw them (RESCUE; Gavin, 31 Dec 2026: "Hooded, far off"): what the castle issues, with its hood up, and a shadow for a face.</summary>
    public static Outfit EagletPrisoner { get; } = Prisoner with { Name = "eaglet_prisoner", Face = "face_shade", Head = "cloth_orange", Nose = "face_shade", Skin = "cloth_black" };

    /// <summary>
    /// Those at the Meridian's table (RESCUE; Gavin: "Six, in shadow"): Stroud, the grey-haired man, two more men and a woman, by what they wear and
    /// the colour of their hair. None of them has a face.
    /// </summary>
    public static Outfit StroudShaded { get; } = Stroud with { Name = "stroud_shaded", Face = "face_shade", Nose = "face_shade" };

    /// <inheritdoc cref="StroudShaded"/>
    public static Outfit MeridianShaded { get; } = MeridianLook with { Name = "meridian_shaded", Face = "face_shade", Nose = "face_shade" };

    /// <inheritdoc cref="StroudShaded"/>
    public static Outfit GuestShaded { get; } = Guest with { Name = "guest_shaded", Face = "face_shade", Nose = "face_shade" };

    /// <inheritdoc cref="StroudShaded"/>
    public static Outfit GuestDarkShaded { get; } = GuestDark with { Name = "guest_dark_shaded", Face = "face_shade", Nose = "face_shade" };

    /// <inheritdoc cref="StroudShaded"/>
    public static Outfit GuestRedShaded { get; } = EveningDressRed with { Name = "guest_red_shaded", Face = "face_shade", Nose = "face_shade" };

    /// <summary>Whoever reads the news (R59): a blue jacket over grey, and her hair in a bob.</summary>
    public static Outfit Newsreader { get; } = DeskWoman with { Name = "newsreader", Chest = "coat_sky", Cloth = "cloth_sky" };

    /// <summary>One of the Meridian's in Act Three: black, under a bright steel helmet that stops a round (R62).</summary>
    public static Outfit HelmetGuard { get; } = Contractor with { Name = "helmet_guard", Hat = "helmet_plate", HatCloth = "helmet_shell", Helmet = true };

    /// <summary>One who carries a sword: masked, in slate, with the same helmet.</summary>
    public static Outfit SwordGuard { get; } = Shadow with { Name = "sword_guard", Cloth = "cloth_slate", Hat = "helmet_plate", HatCloth = "helmet_shell", Helmet = true };

    /// <summary>Yin (ACT3.md): one of the twins who work for Haoran, in black edged with white, her hair in a bob.</summary>
    public static Outfit Yin { get; } = new("yin", "face_twin", "hair_raven", null, "tunic_yin", "cloth_black", "skin_twin", "boot") { Build = BodyBuild.Woman, Hair = "hair_all_raven" };

    /// <summary>Yang: the same face, and the same clothes the other way about, with her hair pinned up.</summary>
    public static Outfit Yang { get; } = Yin with { Name = "yang", Chest = "tunic_yang", Cloth = "cloth_white", HairUp = true };

    /// <summary>Haoran, the kingpin of DEN: a plum suit, a gold tie and gold-rimmed glasses.</summary>
    public static Outfit Haoran { get; } = new("haoran", "face_haoran", "hair_raven", null, "suit_plum", "cloth_plum", "skin_haoran", "boot");

    /// <summary>
    /// BlitzKrieg (Gavin, 1 Jan 2027: "an old school, large burly and heavily armored mammoth of a man"): greying blond, a broken nose over a full
    /// beard, and slabs of scarred plate with mustard straps, arms and legs too. Nothing of any army's.
    /// </summary>
    public static Outfit BlitzKrieg { get; } = new("blitzkrieg", "face_blitz", "hair_blond", null, "armour_blitz", "plate_blitz", "skin_blitz", "boot") { Build = BodyBuild.Giant, Legs = "plate_blitz" };

    /// <summary>Vyuga, which is a snowstorm in Russian: platinum hair pinned up, a red mouth, and a white fur coat to the knee.</summary>
    public static Outfit Vyuga { get; } = new("vyuga", "face_ice", "hair_ice", null, "coat_ice", "fur_ice", "skin_ice", "boot")
    {
        Build = BodyBuild.Woman, Skirt = SkirtLength.Knee, Legs = "cloth_black", Hair = "hair_all_ice", HairUp = true,
    };

    /// <summary>Karasu, which is a crow in Japanese: a black lacquer mask, and ink blue wrapped close, gloves and all. Never a face, and never he or she.</summary>
    public static Outfit Karasu { get; } = new("karasu", "mask_karasu", "balaclava", null, "wrap_karasu", "cloth_ink", "cloth_black", "boot") { Nose = "gun_black" };

    /// <summary>A ship's company (CARRIER, R66): a sailor in a blue shirt with nothing on his head, and a woman of the same; a watchman in a helmet; an officer in khaki.</summary>
    public static Outfit Sailor { get; } = Registry with { Name = "sailor", Hat = null, Legs = "cloth_slate" };

    /// <inheritdoc cref="Sailor"/>
    public static Outfit SailorWoman { get; } = RegistryWoman with { Name = "sailor_woman", Hat = null, Legs = "cloth_slate" };

    /// <inheritdoc cref="Sailor"/>
    public static Outfit NavyWatch { get; } = Registry with { Name = "navy_watch", Face = "face_guard_a", Head = "hair_dark", Hat = "helmet_steel", HatCloth = "cloth_grey", Legs = "cloth_slate" };

    /// <inheritdoc cref="Sailor"/>
    public static Outfit NavyOfficer { get; } = new("navy_officer", "face_guard_b", "hair_brown", "cap_olive", "smock_plain", "cloth_khaki", "skin", "boot");

    /// <summary>One of the Meridian's recruits (COMMAND, R69): bare-headed and in plain khaki, since the black has to be earned.</summary>
    public static Outfit Recruit { get; } = ContractorChief with { Name = "recruit", Chest = "smock_plain", Cloth = "cloth_khaki" };

    /// <summary>Every outfit.</summary>
    public static IReadOnlyList<Outfit> All { get; } =
    [
        SparrowMasked, SparrowHooded, Stroud, PrisonerHooded,
        Guard, Officer, BareHeaded, Crew, CrewWoman, CoatWoman, CoatMan, EveningDress, Sentry, OfficerCoat, Soldier, Commandant, Clerk, Traveller, TravellerWoman,
        Police, Plainclothes, LongCoat, CommuterMac, CommuterRust, CommuterSky, CommuterBerry, Hired, HiredHat, Guest, GuestDark, EveningDressRed, Waiter, Security, Registry, RegistryWoman, MarshLook, ChiefLook,
        JungleSoldier, JungleCrew, JungleOfficer, Commando,
        RainCape,
        TowerGuard, TowerResponse, Cleaner, CleanerWoman,
        Contractor, ContractorWoman, ContractorChief, Prisoner, TunnelPatrol, QuarryGuard, WorksGuard,
        SnowSmock, AlpineGuard, AlpineOfficer, ArcticGuard, ArcticRider,
        Garrison, GarrisonOfficer,
        QuillLook,
        LairWorker, LairForeman, Steward, HouseGuard, Technician, TechnicianWoman, CorvaneLook,
        HouseGuardWoman,
        HaskLook, MeridianLook, PembertonLook,
        Shadow, ShadowElite, ShoreParty, SuitMasked, SuitMaskedGrey,
        AirportSecurity, CustomsOfficer, CustomsWoman, DeskMan, DeskWoman, BaggageHandler, GroundAgent,
        NightGuard, Hazmat,
        PembertonMended, SparrowShaded, Eaglet, Newsreader, CouncillorByDay,
        EagletPrisoner, StroudShaded, MeridianShaded, GuestShaded, GuestDarkShaded, GuestRedShaded,
        HelmetGuard, SwordGuard, Yin, Yang, Haoran, BlitzKrieg, Vyuga, Karasu,
        Sailor, SailorWoman, NavyWatch, NavyOfficer,
        Recruit,
    ];

    /// <summary>The outfit with a name, or the guard's if there is none.</summary>
    public static Outfit Find(string name)
    {
        // A plain loop: this is asked for every figure in view, every redraw, and must cost the heap nothing.
        for (int i = 0; i < All.Count; i++)
        {
            if (string.Equals(All[i].Name, name, StringComparison.OrdinalIgnoreCase))
            {
                return All[i];
            }
        }

        return Guard;
    }
}
