using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>One thing said on a ride.</summary>
/// <param name="At">Seconds into the ride.</param>
/// <param name="Text">What is said.</param>
public sealed record RideLine(float At, string Text);

/// <summary>
/// A ride in a car that stands still while the land goes by (LAIR's monorail across the crater; the
/// level's <see cref="LevelDef.Passing"/> is what goes by). The player steps into <see cref="Car"/>, the
/// door behind shuts and is locked, the land runs for <see cref="Seconds"/>, and the door ahead lets go.
/// Until it starts and after it ends the land stands still. Someone may speak on the way
/// (<see cref="Speaker"/>); a shot from the player cuts them short. Every number is a first guess.
/// </summary>
/// <param name="Car">The id of the room ridden in.</param>
/// <param name="InDoor">A point in plan on the doorway the player comes in by.</param>
/// <param name="OutDoor">A point in plan on the doorway the player leaves by: a door made locked, with no reader.</param>
public sealed record RideDef(string Car, Vector2 InDoor, Vector2 OutDoor)
{
    /// <summary>The height of the car's floor, to tell its doors from any above or below.</summary>
    public float Y { get; init; }

    /// <summary>Seconds the ride lasts.</summary>
    public float Seconds { get; init; } = 36f;

    /// <summary>Seconds it takes to get up to speed, and to slow at the end.</summary>
    public float RampSeconds { get; init; } = 4f;

    /// <summary>The id of a figure who rides alongside and speaks; null for nobody. They are nowhere until the ride has begun, and gone when it ends.</summary>
    public string? Speaker { get; init; }

    /// <summary>Seconds into the ride at which the speaker is first there to be seen.</summary>
    public float SpeakerAtSeconds { get; init; } = 3f;

    /// <summary>What the speaker says, and when. Each is shown as a line of the story.</summary>
    public RideLine[] Lines { get; init; } = [];

    /// <summary>What the speaker says, once, if the player fires before the last line: the rest is then never said.</summary>
    public string ShotLine { get; init; } = string.Empty;

    /// <summary>What the screen says as it sets off and as it arrives; empty says nothing.</summary>
    public string StartMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="StartMessage"/>
    public string ArriveMessage { get; init; } = string.Empty;

    /// <summary>
    /// True where nobody follows: as it sets off, everyone on duty who is not aboard is out of the
    /// mission for good, as people left behind by a train are.
    /// </summary>
    public bool LeavesBehind { get; init; } = true;
}

/// <summary>
/// A fight with one man who will not stand still (LAIR's Corvane; Gavin, 25 Dec 2026: "about three times
/// a guard's health, always moving, never in the open, no helpers"). He waits out of the level until the
/// player's ride is over (or from the start, with no ride); the fight begins when the player steps into
/// one of <see cref="Rooms"/> or hurts him. He goes from one of <see cref="Covers"/> to the next,
/// stands there a moment and fires if he can see, and goes on. He cannot be killed in the fight: when
/// he has taken all he can, or the gun is shot out of his hand, he is beaten, lets it fall, and stands.
/// What the player does then is theirs: put the weapon away and he walks off (spared); shoot, and he does not.
/// </summary>
/// <param name="Who">The id of the guard: one held in a wave of his own, hidden.</param>
public sealed record DuelDef(string Who)
{
    /// <summary>The ids of the rooms the fight is in: it begins when the player first stands in one.</summary>
    public string[] Rooms { get; init; } = [];

    /// <summary>The ids of the pads he fires from: each at something solid.</summary>
    public string[] Covers { get; init; } = [];

    /// <summary>
    /// For each of <see cref="Covers"/>, in the same order, the id of a pad a step or two away where he
    /// is out of sight: he goes from one of these to the next, steps out to its cover to fire, and steps
    /// back. Empty where a cover is its own hiding place.
    /// </summary>
    public string[] Backs { get; init; } = [];

    /// <summary>
    /// The ids of the rooms that are the open floor of the fight: he never crosses one to get from one
    /// place to the next. A place he cannot reach without doing so is not gone to.
    /// </summary>
    public string[] Open { get; init; } = [];

    /// <summary>
    /// The ids of pads on the ways round the open floor (a passage behind it): where the straight way to
    /// a place crosses the open, he goes by one of these if that way does not.
    /// </summary>
    public string[] Ways { get; init; } = [];

    /// <summary>The least time between one flinch and the next, in seconds: hit, he jerks, holds his fire a moment, and gets back out of sight.</summary>
    public float FlinchEverySeconds { get; init; } = 1.4f;

    /// <summary>How many times an ordinary guard's health he has.</summary>
    public float HealthScale { get; init; } = 3f;

    /// <summary>The least and most seconds he stands at one place before he moves again.</summary>
    public float StandMinSeconds { get; init; } = 1.3f;

    /// <inheritdoc cref="StandMinSeconds"/>
    public float StandMaxSeconds { get; init; } = 2.6f;

    /// <summary>
    /// How much longer he stands at each place for every second a guard at this clearance takes to react
    /// (<see cref="Core.Difficulty.ReactionSeconds"/>): he shows himself longer to a player who is
    /// given longer everywhere else. A first guess.
    /// </summary>
    public float StandPerReaction { get; init; } = 1.2f;

    /// <summary>How fast he goes between them, in metres a second.</summary>
    public float RunSpeed { get; init; } = 5.2f;

    /// <summary>The most he waits between one shot and the next while he stands with the player in view, in seconds.</summary>
    public float ShotGapSeconds { get; init; } = 0.35f;

    /// <summary>How much longer that wait is for every second a guard at this clearance takes to react. A first guess.</summary>
    public float GapPerReaction { get; init; } = 0.8f;

    /// <summary>How much likelier his shot is to be aimed true than a guard's, and how much harder it hits.</summary>
    public float HitScale { get; init; } = 1.8f;

    /// <inheritdoc cref="HitScale"/>
    public float DamageScale { get; init; } = 1.15f;

    /// <summary>What he says as the fight begins, when he is beaten, and when he is let go. Lines of the story; empty says nothing.</summary>
    public string BeginLine { get; init; } = string.Empty;

    /// <inheritdoc cref="BeginLine"/>
    public string BeatenLine { get; init; } = string.Empty;

    /// <inheritdoc cref="BeginLine"/>
    public string SparedLine { get; init; } = string.Empty;

    /// <summary>Seconds the player's weapon must be put away, with him beaten and in view, for him to be let go.</summary>
    public float LowerSeconds { get; init; } = 1.2f;

    /// <summary>The id of the pad he walks to when let go, where he is gone; null to stay where he stands.</summary>
    public string? LeavesBy { get; init; }
}

/// <summary>
/// Something carried that opens a card's door without the card, a set number of times (LAIR's Tie Clip:
/// "a tiny charge for one blast door"). Facing a reader the player has no card for, the Gadget button
/// sets it; a short fuse later it goes off, and the door is open. It will not work on a reader above
/// <see cref="Upto"/>. Every number is a first guess.
/// </summary>
/// <param name="Name">What it is called on screen.</param>
public sealed record BypassDef(string Name)
{
    /// <summary>How many times it works.</summary>
    public int Uses { get; init; } = 1;

    /// <summary>The highest card whose reader it opens.</summary>
    public CardLevel Upto { get; init; } = CardLevel.Amber;

    /// <summary>How near the reader the player must be, in metres.</summary>
    public float ReachMetres { get; init; } = 2.4f;

    /// <summary>Seconds from setting it to the bang.</summary>
    public float FuseSeconds { get; init; } = 3f;

    /// <summary>How far the bang reaches, and what it does at its middle.</summary>
    public float BlastMetres { get; init; } = 2.6f;

    /// <inheritdoc cref="BlastMetres"/>
    public float BlastDamage { get; init; } = 70f;

    /// <summary>What the screen says, once, to a player at such a reader without its card.</summary>
    public string Hint { get; init; } = string.Empty;

    /// <summary>What the screen says as it is set, as it goes, and at a reader it will not open.</summary>
    public string SetMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="SetMessage"/>
    public string DoneMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="SetMessage"/>
    public string RefusedMessage { get; init; } = string.Empty;
}
