namespace SilverSight.Sim.Actors;

/// <summary>
/// Every number that sets how guards move, notice and react. All first guesses for the middle difficulty
/// until played (R5); the round file's design tables are where they came from.
/// </summary>
/// <remarks>How they behave as a group under fire is in <c>GuardTuning.Group.cs</c>.</remarks>
public sealed partial record GuardTuning
{
    /// <summary>The setting used unless a caller passes its own.</summary>
    public static GuardTuning Default { get; } = new();

    // ── Body and movement ─────────────────────────────────────────────────────────────────────────────

    /// <summary>Height of a standing guard, in metres.</summary>
    public float Height { get; init; } = 1.8f;

    /// <summary>The rise he takes in his stride, in metres.</summary>
    public float StepUp { get; init; } = 0.4f;

    /// <summary>Height of his eyes above his feet.</summary>
    public float EyeHeight { get; init; } = 1.62f;

    /// <summary>Speeds in metres per second: on patrol, when going to look at something, and flat out.</summary>
    public float WalkSpeed { get; init; } = 1.35f;

    /// <inheritdoc cref="WalkSpeed"/>
    public float WarySpeed { get; init; } = 1.9f;

    /// <inheritdoc cref="WalkSpeed"/>
    public float RunSpeed { get; init; } = 4.4f;

    /// <summary>Speed with a leg wound.</summary>
    public float LimpSpeed { get; init; } = 1f;

    /// <summary>How fast he gets up to speed and stops, in metres per second squared.</summary>
    public float Acceleration { get; init; } = 9f;

    /// <summary>How fast he turns, in degrees per second.</summary>
    public float TurnDegreesPerSecond { get; init; } = 300f;

    /// <summary>How close to a point on his path counts as there, in metres.</summary>
    public float ArriveMetres { get; init; } = 0.18f;

    /// <summary>How near a shut door he starts it opening, and how near he stops to wait for it.</summary>
    public float DoorReachMetres { get; init; } = 1.7f;

    /// <inheritdoc cref="DoorReachMetres"/>
    public float DoorWaitMetres { get; init; } = 0.95f;

    /// <summary>Seconds of getting nowhere before he plans his way again.</summary>
    public float StuckSeconds { get; init; } = 1.2f;

    /// <summary>Seconds he then ignores other people in his way, so two in a doorway can't jam for good.</summary>
    public float SqueezeSeconds { get; init; } = 1.5f;

    /// <summary>How fast his feet follow the floor up and down steps, in metres per second.</summary>
    public float ClimbSpeed { get; init; } = 3f;

    // ── Sight ─────────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Beyond this he never notices you, in metres (lit, standing).</summary>
    public float SightMetres { get; init; } = 30f;

    /// <summary>How far a guard makes anyone out in a building with its power cut, in metres, unless some light is on them. A first guess (R44).</summary>
    public float PowerCutSightMetres { get; init; } = 6f;

    /// <summary>Distances and the seconds his notice takes to fill at each, lit and standing. Read as one curve.</summary>
    public float[] NoticeAtMetres { get; init; } = [3f, 8f, 15f, 25f, 30f];

    /// <inheritdoc cref="NoticeAtMetres"/>
    public float[] NoticeSeconds { get; init; } = [0.25f, 0.7f, 1.4f, 2.5f, 4f];

    /// <summary>
    /// In full dark, sight range is multiplied by this and notice time divided by it. Was 0.5: fifteen
    /// metres of sight is still most rooms from end to end, and Gavin found that "guards generally spot you
    /// even if you take out lights". At a quarter he sees 7.5 metres and takes four times as long.
    /// </summary>
    public float DarkScale { get; init; } = 0.25f;

    /// <summary>
    /// The same under open sky: at night out of doors he makes you out at half his lit range, about
    /// fifteen metres, and takes twice as long (Gavin, 23 Dec 2026). In a lit path or a spotlight he sees
    /// as far as ever. A first guess.
    /// </summary>
    public float OutdoorDarkScale { get; init; } = 0.5f;

    // ── Disguise (BRIEF §9) ───────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// In a uniform, a guard only grows suspicious if you are this close to him, in metres, or doing
    /// something no soldier does: crouching, with a gun up, or somewhere soldiers may not go. Running is
    /// allowed: it is the player's ordinary pace.
    /// </summary>
    public float DisguiseCloseMetres { get; init; } = 2.5f;

    /// <summary>Seconds of standing too close to a soldier, in a uniform and doing nothing else wrong, before he sees through it.</summary>
    public float DisguiseCloseSeconds { get; init; } = 8f;

    /// <summary>
    /// How near a man who is checking faces (<see cref="World.GuardDef.ChecksFaces"/>) takes an interest
    /// in someone on their feet, in metres; the seconds of that before he knows them; and how much
    /// quicker it is if they are running. First guesses.
    /// </summary>
    public float CheckFacesMetres { get; init; } = 6f;

    /// <inheritdoc cref="CheckFacesMetres"/>
    public float CheckFacesSeconds { get; init; } = 2.4f;

    /// <inheritdoc cref="CheckFacesMetres"/>
    public float CheckFacesRunScale { get; init; } = 0.4f;

    /// <summary>How many times longer his notice takes, in a uniform, when you are acting oddly: he looks twice before he is sure.</summary>
    public float DisguiseOddTimeScale { get; init; } = 1.6f;

    /// <summary>An officer's notice of a uniform takes this share of a soldier's: he sees through it faster.</summary>
    public float DisguiseOfficerScale { get; init; } = 0.5f;

    /// <summary>How fast a guard's doubt about a uniform drains, each second you behave, as a multiple of the usual drain.</summary>
    public float DisguiseCalmScale { get; init; } = 2f;

    /// <summary>
    /// Seconds a guard gives someone he takes for a guest or a passenger to leave a place they may not
    /// be, after telling them so, before he treats them as an intruder. A first guess.
    /// </summary>
    public float TrespassWarnSeconds { get; init; } = 6f;

    /// <summary>
    /// Light on your chest at or below this counts as full dark, and at or above the next as fully lit.
    /// Were 0.1 and 0.4: a room's own glow with every lamp shot out is up to 0.2, which made such a room
    /// only two thirds dark. Now a room with its lamps out is dark.
    /// </summary>
    public float DarkBelow { get; init; } = 0.2f;

    /// <inheritdoc cref="DarkBelow"/>
    public float LitAbove { get; init; } = 0.45f;

    /// <summary>Notice takes this many times longer when you crouch, run, or are at the edge of his vision.</summary>
    public float CrouchTimeScale { get; init; } = 1.6f;

    /// <inheritdoc cref="CrouchTimeScale"/>
    public float RunTimeScale { get; init; } = 0.7f;

    /// <inheritdoc cref="CrouchTimeScale"/>
    public float EdgeTimeScale { get; init; } = 2f;

    /// <summary>Notice time when he is already alert.</summary>
    public float AlertTimeScale { get; init; } = 0.4f;

    /// <summary>Notice time while he is in the middle of a habit: patience is rewarded.</summary>
    public float HabitTimeScale { get; init; } = 1.25f;

    /// <summary>Half-widths of his clear vision and of its edge, in degrees each side; and of both when alert.</summary>
    public float ClearDegrees { get; init; } = 45f;

    /// <inheritdoc cref="ClearDegrees"/>
    public float EdgeDegrees { get; init; } = 80f;

    /// <inheritdoc cref="ClearDegrees"/>
    public float AlertDegrees { get; init; } = 100f;

    /// <summary>How much of his notice drains away each second he can't see you.</summary>
    public float NoticeDrainPerSecond { get; init; } = 0.22f;

    /// <summary>Notice at which he stops and looks, at which he turns and comes, and at which you are spotted.</summary>
    public float CuriousAt { get; init; } = 0.35f;

    /// <inheritdoc cref="CuriousAt"/>
    public float SuspiciousAt { get; init; } = 0.7f;

    /// <summary>Notice a guard who has lost you once starts from, for the rest of the mission.</summary>
    public float WaryNotice { get; init; } = 0.15f;

    /// <summary>
    /// Every notice time is multiplied by this: 1 on the middle difficulty, 1.7 on the easy one, 0.5 on the
    /// hard one (the round file's table). Difficulty settings arrive in R6.
    /// </summary>
    public float DifficultyTimeScale { get; init; } = 1f;

    /// <summary>Speed above which you count as running, in metres per second.</summary>
    public float RunningAbove { get; init; } = 3.5f;

    // ── Hearing ───────────────────────────────────────────────────────────────────────────────────────

    /// <summary>How far your footsteps carry, running and walking, in metres. Crouched, nothing.</summary>
    public float RunStepMetres { get; init; } = 8f;

    /// <inheritdoc cref="RunStepMetres"/>
    public float WalkStepMetres { get; init; } = 3f;

    /// <summary>
    /// Notice that footsteps he can hear add each second, up to the point where he comes to look: about a
    /// third of a second of running in earshot turns his head.
    /// </summary>
    public float StepNoticePerSecond { get; init; } = 1f;

    /// <summary>Most guards who go to look at one noise.</summary>
    public int MaxResponders { get; init; } = 3;

    /// <summary>How far a guard's shout carries to other guards, in metres.</summary>
    public float ShoutMetres { get; init; } = 22f;

    // ── Finding things, searching ─────────────────────────────────────────────────────────────────────

    /// <summary>How far away he can make out a body on the floor, in metres.</summary>
    public float BodySightMetres { get; init; } = 14f;

    /// <summary>How near he must come to see a body the player has dragged into full darkness, in metres. A first guess.</summary>
    public float HiddenBodyMetres { get; init; } = 2f;

    /// <summary>Seconds he kneels over a body before running for the alarm.</summary>
    public float CheckBodySeconds { get; init; } = 2f;

    /// <summary>
    /// Whether a guard who has found a body runs for the alarm. False since Gavin's note of 23 Dec 2026:
    /// "finding a body shouldn't trigger an alarm, it should force guards to patrol about more, but only
    /// alarm if they see you". A body now starts a long search and puts everyone in earshot on alert; the
    /// alarm is for a guard who has seen you. True gives the old rule.
    /// </summary>
    public bool BodyRaisesAlarm { get; init; }

    /// <summary>How many places a guard checks in the search a body starts: twice an ordinary search.</summary>
    public int BodySearchPlaces { get; init; } = 6;

    /// <summary>Seconds out of sight before he gives up following and goes to where he last saw you.</summary>
    public float LoseSeconds { get; init; } = 4f;

    /// <summary>Seconds a search lasts, and how many places he checks in it.</summary>
    public float SearchSeconds { get; init; } = 25f;

    /// <inheritdoc cref="SearchSeconds"/>
    public int SearchPlaces { get; init; } = 3;

    /// <summary>Seconds he stands looking about at each place he checks.</summary>
    public float LookAboutSeconds { get; init; } = 2.5f;

    /// <summary>How near he comes when following you with his gun on you, in metres.</summary>
    public float FollowMetres { get; init; } = 5f;

    // ── Holding up, and the strike ────────────────────────────────────────────────────────────────────

    /// <summary>How near you must be, and how long your aim must stay on him, for his hands to go up.</summary>
    public float HoldUpMetres { get; init; } = 5f;

    /// <inheritdoc cref="HoldUpMetres"/>
    public float HoldUpSeconds { get; init; } = 0.5f;

    /// <summary>How far off his body your aim may be and still count as on him, in degrees.</summary>
    public float HoldUpAimDegrees { get; init; } = 7f;

    /// <summary>Look away this long, or go this far, and a man with his hands up runs for the alarm.</summary>
    public float UnwatchedSeconds { get; init; } = 4f;

    /// <inheritdoc cref="UnwatchedSeconds"/>
    public float UnwatchedMetres { get; init; } = 10f;

    /// <summary>How far off your view's centre he may be and still count as watched, in degrees.</summary>
    public float WatchedDegrees { get; init; } = 50f;

    /// <summary>Damage a blow does to a guard who has noticed you.</summary>
    public float StrikeDamage { get; init; } = 25f;

    // ── Posts, habits, chat ───────────────────────────────────────────────────────────────────────────

    /// <summary>Seconds he waits at each pad of a patrol.</summary>
    public float PostSeconds { get; init; } = 4f;

    /// <summary>Seconds between habits at a post, least and most.</summary>
    public float HabitGapMin { get; init; } = 8f;

    /// <inheritdoc cref="HabitGapMin"/>
    public float HabitGapMax { get; init; } = 20f;

    /// <summary>How near two guards who chat must be to start, and how near you must be to read it.</summary>
    public float ChatMetres { get; init; } = 3f;

    /// <inheritdoc cref="ChatMetres"/>
    public float OverhearMetres { get; init; } = 8f;

    /// <summary>Seconds each line of a chat stays up.</summary>
    public float ChatLineSeconds { get; init; } = 2.8f;

    /// <summary>Seconds before the same pair will chat again.</summary>
    public float ChatAgainSeconds { get; init; } = 45f;

    // ── Reactions ─────────────────────────────────────────────────────────────────────────────────────

    /// <summary>Seconds before a small reaction can start again, so automatic fire can't freeze him for ever.</summary>
    public float ReactionLockSeconds { get; init; } = 0.6f;

    /// <summary>Chance a hit on the gun arm or hand makes him drop the gun.</summary>
    public float DropGunChance { get; init; } = 0.35f;

    /// <summary>How far a dropped gun lands from him, least and most, in metres.</summary>
    public float DropGunMinMetres { get; init; } = 1f;

    /// <inheritdoc cref="DropGunMinMetres"/>
    public float DropGunMaxMetres { get; init; } = 2f;

    /// <summary>Seconds he takes to pick a gun up off the floor.</summary>
    public float PickUpSeconds { get; init; } = 1.2f;

    /// <summary>Seconds he stays on one knee after a leg hit.</summary>
    public float KneeSeconds { get; init; } = 4f;

    /// <summary>Damage in one shot that counts as a big hit: he is spun or thrown back.</summary>
    public float BigHitDamage { get; init; } = 60f;

    /// <summary>How far a hit knocks him away from the shot, small and big, in metres.</summary>
    public float KnockMetres { get; init; } = 0.12f;

    /// <inheritdoc cref="KnockMetres"/>
    public float BigKnockMetres { get; init; } = 0.6f;

    /// <summary>How near the player must come to a gun on the floor to pick it up, in metres.</summary>
    public float PlayerPickUpMetres { get; init; } = 0.9f;

    // ── Fighting (R6) ─────────────────────────────────────────────────────────────────────────────────

    /// <summary>
    /// Whether a guard who has spotted you shoots. False gives R5's guard, who only comes close and holds
    /// his aim: for judging the quiet half on its own, and for tests of it.
    /// </summary>
    public bool Shoots { get; init; } = true;

    /// <summary>
    /// Whether a fighting guard moves about between bursts. False keeps him standing where he spotted you:
    /// for measuring how well he shoots with nothing else going on.
    /// </summary>
    public bool FightMoves { get; init; } = true;

    /// <summary>
    /// The chance a soldier throws his grenade when the moment comes: you out of sight in a fight, in range,
    /// and nobody has thrown one for a while (R9). 0 means guards never throw. A first guess.
    /// </summary>
    public float GrenadeChance { get; init; } = 0.5f;

    /// <summary>Grenades each soldier carries. Officers carry none.</summary>
    public int GrenadesEach { get; init; } = 1;

    /// <summary>Seconds between spotting you and his first shot.</summary>
    public float ReactionSeconds { get; init; } = 0.7f;

    /// <summary>Distances and his chance to hit with each shot at them, read as one curve.</summary>
    public float[] HitAtMetres { get; init; } = [3f, 8f, 15f, 30f, 45f];

    /// <inheritdoc cref="HitAtMetres"/>
    public float[] HitChance { get; init; } = [0.7f, 0.45f, 0.25f, 0.08f, 0.02f];

    /// <summary>Every chance to hit is multiplied by this: the difficulty's accuracy.</summary>
    public float AccuracyScale { get; init; } = 1f;

    /// <summary>What your moving does to his chance: running, crossing his line of fire, crouched, leaning out.</summary>
    public float RunningHitScale { get; init; } = 0.6f;

    /// <inheritdoc cref="RunningHitScale"/>
    public float StrafingHitScale { get; init; } = 0.75f;

    /// <inheritdoc cref="RunningHitScale"/>
    public float CrouchedHitScale { get; init; } = 0.85f;

    /// <inheritdoc cref="RunningHitScale"/>
    public float LeaningHitScale { get; init; } = 0.6f;

    /// <summary>What his own state does to it: kneeling, on the move, just hit.</summary>
    public float KneelingHitScale { get; init; } = 1.2f;

    /// <inheritdoc cref="KneelingHitScale"/>
    public float MovingHitScale { get; init; } = 0.5f;

    /// <inheritdoc cref="KneelingHitScale"/>
    public float JustHitScale { get; init; } = 0.4f;

    /// <summary>Seconds after a hit during which he counts as just hit.</summary>
    public float JustHitSeconds { get; init; } = 1f;

    /// <summary>An officer's chance to hit against a soldier's.</summary>
    public float OfficerHitScale { get; init; } = 1.25f;

    /// <summary>How far to one side of you a shot that misses is aimed, least and most, in metres.</summary>
    public float MissMinMetres { get; init; } = 0.45f;

    /// <inheritdoc cref="MissMinMetres"/>
    public float MissMaxMetres { get; init; } = 1.1f;

    /// <summary>Shots in a rifle burst, least and most. A pistol fires one at a time.</summary>
    public int BurstMin { get; init; } = 2;

    /// <inheritdoc cref="BurstMin"/>
    public int BurstMax { get; init; } = 4;

    /// <summary>Seconds between a guard's bursts, least and most.</summary>
    public float BurstGapMin { get; init; } = 0.6f;

    /// <inheritdoc cref="BurstGapMin"/>
    public float BurstGapMax { get; init; } = 1.4f;

    /// <summary>Seconds a guard takes to reload.</summary>
    public float ReloadSeconds { get; init; } = 2.2f;

    /// <summary>Damage to you from a guard's rifle round and pistol round, before difficulty.</summary>
    public float RifleDamage { get; init; } = 14f;

    /// <inheritdoc cref="RifleDamage"/>
    public float PistolDamage { get; init; } = 18f;

    /// <summary>
    /// A guard with a magnum (R35: the officers of the last garrisons): each round does this many times
    /// a pistol's, and he waits this many times as long between shots, so he is no more dangerous over
    /// a minute and a good deal more so in a moment. First guesses.
    /// </summary>
    public float MagnumDamageScale { get; init; } = 1.4f;

    /// <inheritdoc cref="MagnumDamageScale"/>
    public float MagnumPauseScale { get; init; } = 1.45f;

    /// <summary>Every bullet's damage to you is multiplied by this: the difficulty's.</summary>
    public float DamageScale { get; init; } = 1f;

    /// <summary>Most guards firing at once. The rest move, or wait their turn.</summary>
    public int MaxFiring { get; init; } = 3;

    /// <summary>Seconds between a fighting guard's choices of what to do next, least and most.</summary>
    public float MoveGapMin { get; init; } = 1f;

    /// <inheritdoc cref="MoveGapMin"/>
    public float MoveGapMax { get; init; } = 2f;

    /// <summary>How far a sidestep goes, least and most, and how far a roll goes, in metres.</summary>
    public float SidestepMin { get; init; } = 1f;

    /// <inheritdoc cref="SidestepMin"/>
    public float SidestepMax { get; init; } = 2f;

    /// <inheritdoc cref="SidestepMin"/>
    public float RollMetres { get; init; } = 2.2f;

    /// <summary>How near he comes when he advances, in metres.</summary>
    public float AdvanceToMetres { get; init; } = 6f;

    /// <summary>Half the width of the lane to you he checks for friends before firing, in metres.</summary>
    public float LaneMetres { get; init; } = 0.5f;

    /// <summary>Seconds the others are shaken for when their officer goes down, and what it does to their aim.</summary>
    public float ShakenSeconds { get; init; } = 10f;

    /// <inheritdoc cref="ShakenSeconds"/>
    public float ShakenHitScale { get; init; } = 0.6f;

    /// <summary>Chance a prisoner you stop watching goes for his gun instead of the alarm. Never the same man twice.</summary>
    public float GrabGunChance { get; init; } = 0.4f;

    /// <summary>Seconds from the alarm being raised to the first wave setting out, and between waves.</summary>
    public float WaveDelaySeconds { get; init; } = 3f;

    /// <inheritdoc cref="WaveDelaySeconds"/>
    public float WaveGapSeconds { get; init; } = 15f;

    /// <summary>Guards in each wave.</summary>
    public int WaveSize { get; init; } = 3;

    /// <summary>What a guard's health is multiplied by: the difficulty's.</summary>
    public float HealthScale { get; init; } = 1f;

    /// <summary>What his sight range and the reach of his hearing are multiplied by: the difficulty's.</summary>
    public float SenseRangeScale { get; init; } = 1f;

    /// <summary>These numbers with a difficulty's laid over them.</summary>
    public GuardTuning For(Core.Difficulty difficulty) => this with
    {
        ReactionSeconds = difficulty.ReactionSeconds,
        AccuracyScale = difficulty.Accuracy,
        DamageScale = difficulty.DamageToYou,
        HealthScale = difficulty.GuardHealth,
        DifficultyTimeScale = difficulty.NoticeTime,
        SenseRangeScale = difficulty.SenseRange,
        WaveSize = difficulty.WaveSize,
        WaveGapSeconds = difficulty.WaveGapSeconds,
        GrenadeChance = difficulty.GuardsThrowGrenades ? GrenadeChance : 0f,
        HeadStaggerChance = difficulty.HeadStaggerChance,
    };
}
