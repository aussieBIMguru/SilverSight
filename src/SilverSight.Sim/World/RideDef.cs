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

    /// <summary>
    /// True where the player's view is turned to the speaker while they speak and held near them (R36;
    /// Gavin: "ideally you're forced to look at him"). They may still look a little either way
    /// (<see cref="FaceFreeDegrees"/>), and may still draw and fire. False leaves the view alone.
    /// </summary>
    public bool FacesSpeaker { get; init; }

    /// <summary>How fast the view is turned to the speaker, in degrees a second. A first guess.</summary>
    public float FaceDegreesPerSecond { get; init; } = 110f;

    /// <summary>How far to either side of the speaker the player may still look while held, and how far above or below, in degrees. First guesses.</summary>
    public float FaceFreeDegrees { get; init; } = 24f;

    /// <inheritdoc cref="FaceFreeDegrees"/>
    public float FaceFreePitchDegrees { get; init; } = 12f;

    /// <summary>
    /// True where the speaker is not gone when the ride ends: some other rule has them from there (a
    /// duel's man, who gets out and walks in ahead of the player: <see cref="DuelDef.EntersBy"/>).
    /// </summary>
    public bool SpeakerStays { get; init; }

    /// <summary>How long a line takes to say, in seconds: a breath, and its letters at a talking pace. What the view is held for.</summary>
    public static float SaidInSeconds(string text) => 0.6f + text.Length / 14f;
}

/// <summary>One of a round's waves of helpers in a duel fought in rounds.</summary>
/// <param name="Wave">The <see cref="GuardDef.Wave"/> number of the men: held hidden until the round begins.</param>
/// <param name="From">The lowest clearance they come at: "agent" for always, "secret", "covert".</param>
public sealed record DuelWaveDef(int Wave, string From = "agent");

/// <summary>One round of a duel fought in rounds (<see cref="DuelDef.Rounds"/>).</summary>
/// <param name="Message">What the screen says as it begins.</param>
public sealed record DuelRoundDef(string Message)
{
    /// <summary>Who comes in as it begins.</summary>
    public DuelWaveDef[] Waves { get; init; } = [];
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
    public float ShotGapSeconds { get; init; } = 0.2f;

    /// <summary>How much longer that wait is for every second a guard at this clearance takes to react. A first guess.</summary>
    public float GapPerReaction { get; init; } = 1.7f;

    /// <summary>How much likelier his shot is to be aimed true than a guard's, and how much harder it hits.</summary>
    public float HitScale { get; init; } = 1.8f;

    /// <inheritdoc cref="HitScale"/>
    public float DamageScale { get; init; } = 0.85f;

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

    /// <summary>
    /// The id of a pad he walks to as the player's ride comes in, from wherever the level put him: he is
    /// seen to get there first, on his own feet (R36; he used to be gone from one place and there in
    /// another). Null leaves him standing where the level put him, as before.
    /// </summary>
    public string? EntersBy { get; init; }

    /// <summary>How long before the ride ends he sets off, in seconds, and how fast he walks. First guesses.</summary>
    public float EnterLeadSeconds { get; init; } = 4.5f;

    /// <inheritdoc cref="EnterLeadSeconds"/>
    public float EnterSpeed { get; init; } = 3.2f;

    /// <summary>
    /// The rounds of a fight in rounds (R36; Gavin: "maybe he spawns minions then comes out and shoots at
    /// you then retreats in a few rounds"). Empty for the fight as it was: no helpers, always out.
    /// <para>
    /// Each round its helpers come in (<see cref="DuelRoundDef.Waves"/>) while he keeps out of reach at
    /// one of <see cref="Ways"/>; when they are down, or <see cref="OutAfterSeconds"/> have gone by, he
    /// comes out to his places and fights as before for a spell (<see cref="OutSeconds"/>), then withdraws.
    /// He can be hurt only while out. Each round can cost him no more than its share of his health; when
    /// he has lost it he withdraws at once and the next round begins. Losing the last, he is beaten.
    /// </para>
    /// </summary>
    public DuelRoundDef[] Rounds { get; init; } = [];

    /// <summary>The longest he lets his helpers fight without him before he comes out all the same, in seconds. A first guess.</summary>
    public float OutAfterSeconds { get; init; } = 22f;

    /// <summary>How long after the last helper is down he comes out, in seconds. A first guess.</summary>
    public float OutBeatSeconds { get; init; } = 2.5f;

    /// <summary>How long he stays out at a time, in seconds, and how much longer for every second a guard at this clearance takes to react. First guesses.</summary>
    public float OutSeconds { get; init; } = 16f;

    /// <inheritdoc cref="OutSeconds"/>
    public float OutPerReaction { get; init; } = 14f;

    /// <summary>How long he keeps out of reach between one spell out and the next in the same round, and between one round and the next, in seconds. First guesses.</summary>
    public float AwaySeconds { get; init; } = 7f;

    /// <inheritdoc cref="AwaySeconds"/>
    public float BetweenRoundsSeconds { get; init; } = 4f;

    /// <summary>What the screen says as he comes out, as he withdraws with the round still his, and as he withdraws having lost it. Empty says nothing.</summary>
    public string OutMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="OutMessage"/>
    public string AwayMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="OutMessage"/>
    public string RoundLostMessage { get; init; } = string.Empty;

    /// <summary>
    /// With no ride: seconds between the player first standing in one of <see cref="Rooms"/> and the fight
    /// (UNDERWORKS). For that long the man, who was nowhere until then, walks to <see cref="EntersBy"/> and other people
    /// talk; nothing done to him counts. 0 for a man who is there from the start.
    /// </summary>
    public float SceneSeconds { get; init; }

    /// <summary>
    /// True for somebody who is not trying to hit (UNDERWORKS; Gavin, 29 Dec 2026: "very rarely actually hits you and
    /// seems to be pulling his shots"): each shot not aimed true (<see cref="HitScale"/>) goes where the player has just
    /// been, <see cref="BehindSeconds"/> ago, and never through where they are.
    /// </summary>
    public bool PullsShots { get; init; }

    /// <inheritdoc cref="PullsShots"/>
    public float BehindSeconds { get; init; } = 0.45f;

    /// <summary>
    /// True for somebody who does not yield when beaten, but withdraws for good, alive and still armed: nothing puts
    /// them down, there is no choice to make, and their helpers fight on. <see cref="BeatenLine"/> is said as they go.
    /// </summary>
    public bool Withdraws { get; init; }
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
