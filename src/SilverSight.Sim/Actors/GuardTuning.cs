namespace SilverSight.Sim.Actors;

/// <summary>
/// Every number that sets how guards move, notice and react. All first guesses for the middle difficulty
/// until played (R5); the round file's design tables are where they came from.
/// </summary>
public sealed record GuardTuning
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

    /// <summary>Distances and the seconds his notice takes to fill at each, lit and standing. Read as one curve.</summary>
    public float[] NoticeAtMetres { get; init; } = [3f, 8f, 15f, 25f, 30f];

    /// <inheritdoc cref="NoticeAtMetres"/>
    public float[] NoticeSeconds { get; init; } = [0.25f, 0.7f, 1.4f, 2.5f, 4f];

    /// <summary>In full dark, sight range is multiplied by this and notice time divided by it.</summary>
    public float DarkScale { get; init; } = 0.5f;

    /// <summary>Light on your chest at or below this counts as full dark, and at or above the next as fully lit.</summary>
    public float DarkBelow { get; init; } = 0.1f;

    /// <inheritdoc cref="DarkBelow"/>
    public float LitAbove { get; init; } = 0.4f;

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

    /// <summary>Seconds he kneels over a body before running for the alarm.</summary>
    public float CheckBodySeconds { get; init; } = 2f;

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
}
