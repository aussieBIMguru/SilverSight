namespace SilverSight.Sim.World;

/// <summary>What an objective asks for (BRIEF §10). The sim works out done and failed from its own state.</summary>
public enum ObjectiveKind
{
    /// <summary>Done when the player stands in any of the target rooms.</summary>
    Reach,
    /// <summary>Done when every target is carried: an item's id, or the name of a thing a safe, terminal or copier gives.</summary>
    Collect,
    /// <summary>Done when every target device has had its job done: a gadget planted on a spot, a terminal's power switched. Fails if one is destroyed first.</summary>
    Use,
    /// <summary>Done when every target safe, reader or lock has been opened. Fails if one is destroyed first.</summary>
    Open,
    /// <summary>Done when every target is out of action by any means: a camera, a spotlight, a lamp, a laser, an alarm button.</summary>
    Disable,
    /// <summary>Done when every target is destroyed: a device, or a prop such as a fuel drum.</summary>
    Destroy,
    /// <summary>Done when enough hostages are safe. Fails when too many are dead for that.</summary>
    Rescue,
    /// <summary>Kept for as long as every target figure is alive; settled when the mission ends. Fails if one dies.</summary>
    Protect,
    /// <summary>A rule kept for as long as it isn't broken (see <see cref="AvoidRule"/>); settled when it lifts or the mission ends.</summary>
    Avoid,
    /// <summary>Done when every target figure is dead.</summary>
    Eliminate,
    /// <summary>Done when every target figure has his hands up or is knocked out. Fails if one is killed.</summary>
    Capture,
    /// <summary>Done when the player stands in an exit room with everything else done. It ends the mission.</summary>
    Escape,
    /// <summary>Done when the level's siege is over: every wave has come (<see cref="SiegeDef"/>).</summary>
    Hold,
    /// <summary>Done when the mission's staged last moment has played out (<see cref="FinaleDef"/>). It ends the mission.</summary>
    Finale,
    /// <summary>Done when the mission's duel is won (<see cref="DuelDef"/>): its man is beaten, whatever is done with him then. Its target is him.</summary>
    Duel,
    /// <summary>Done when the mission's test of that name is passed (<see cref="StationDef"/>). Its target is the test.</summary>
    Station,
    /// <summary>Done when the player has been through customs and has their case again (<see cref="ScreeningDef"/>).</summary>
    Screened,
    /// <summary>Done when every target has been scanned and known: people wanted, or their marked bags (<see cref="HuntDef"/>).</summary>
    Tag,
    /// <summary>Done when the player is aboard the plane and it is away (<see cref="BoardingDef"/>), or has ridden out (<see cref="RideOutDef"/>). It ends the mission.</summary>
    Board,
    /// <summary>Done when the player has been taken (<see cref="TakenDef"/>). It ends the mission, as completed.</summary>
    Taken,
    /// <summary>Done when every target figure has been heard out (<see cref="ListenDef"/>). Fails if one goes down first.</summary>
    Listen,
}

/// <summary>What an <see cref="ObjectiveKind.Avoid"/> objective forbids.</summary>
public enum AvoidRule
{
    /// <summary>The alarm must never ring.</summary>
    Alarm,
    /// <summary>No guard may spot you for certain, and no camera or spotlight may catch you.</summary>
    Seen,
    /// <summary>You may kill nobody. Knocking out is never killing.</summary>
    Kill,
    /// <summary>You may not hurt a civilian or a hostage.</summary>
    HarmCivilian,
    /// <summary>You may neither kill nor knock out anybody: leave no trace.</summary>
    Touch,
    /// <summary>
    /// Nobody may challenge you: no guard's suspicion of you may reach the point where he comes over, and
    /// none may spot you for what you are. Stricter than <see cref="Seen"/>, which waits for certainty.
    /// </summary>
    Challenged,
    /// <summary>
    /// You may kill no more civilians than the difficulty allows (<see cref="ObjectiveDef.Allowed"/>). Only
    /// your own kills count: what a guard's bullet does is his doing.
    /// </summary>
    CivilianDeaths,
    /// <summary>You may hurt no more civilians than the difficulty allows (<see cref="ObjectiveDef.Allowed"/>): people, whether they live or not. Stunned is not hurt.</summary>
    CiviliansHurt,
    /// <summary>No floor of a place under siege may be lost: an attacker left standing at its heart (<see cref="SiegeDef.Floors"/>).</summary>
    LoseGround,

    /// <summary>
    /// You may kill no more of those set against you than the difficulty allows
    /// (<see cref="ObjectiveDef.Allowed"/>): police doing their job, say. Knocking out is not killing.
    /// </summary>
    GuardDeaths,

    /// <summary>
    /// You must not arrive followed. It cannot be failed: while anyone has you in sight or is still
    /// looking for you, standing at the way out does not end the mission. Lose them, and it does.
    /// </summary>
    Followed,

    /// <summary>
    /// Nobody may see you for what you are, except someone standing where he cannot pass the word on
    /// (<see cref="ObjectiveDef.ExceptRooms"/>): a man alone on a train's roof. Unlike <see cref="Seen"/>
    /// it is about who saw, and where he stood when he did.
    /// </summary>
    Made,

    /// <summary>
    /// You may be caught no more often than the difficulty allows (<see cref="ObjectiveDef.Allowed"/>),
    /// where being caught is being walked out, not shot (<see cref="EscortDef"/>).
    /// </summary>
    Caught,

    /// <summary>
    /// No shot of yours may be heard by anyone set against you: fire under thunder, or with something
    /// quiet, or from further off than the sound carries.
    /// </summary>
    Heard,

    /// <summary>
    /// A clock must not run out (<see cref="ClockDef.Fails"/> names this objective): "escape before the
    /// lair blows". Nothing else breaks it; the clock fails it, with the clock's own reason.
    /// </summary>
    OutOfTime,

    /// <summary>No call about you may get out by radio (<see cref="CallDef"/>). Being seen is not enough to break it.</summary>
    CalledIn,

    /// <summary>The public must not be frightened by you, nor security sure of you, while you are among them (<see cref="HuntDef"/>).</summary>
    Public,

    /// <summary>Nobody may be scanned who was not wanted (<see cref="HuntDef"/>).</summary>
    WrongFace,

    /// <summary>No tank may be broken (<see cref="TanksDef"/>).</summary>
    Tanks,

    /// <summary>
    /// Guards may be sure of you no more often than the difficulty allows (<see cref="ObjectiveDef.Allowed"/>; HOTEL). Everyone who is sure
    /// of you at once is one time, and so is losing them and being seen again before it has all died down.
    /// </summary>
    Sightings,
}

/// <summary>
/// A place whose guards are on your own side (ARCHIVE): they never fire. One who is sure of you comes
/// after you, and when he reaches you, you are caught: stood down, walked back to a pad, and the clock
/// is charged for it. How often that may happen is a rule's business (<see cref="AvoidRule.Caught"/>).
/// </summary>
/// <param name="Pad">The id of the pad the player is walked back to.</param>
public sealed record EscortDef(string Pad)
{
    /// <summary>How near a guard who has seen you for what you are must come to catch you, in metres. A first guess.</summary>
    public float CatchMetres { get; init; } = 1.7f;

    /// <summary>Seconds added to the mission's clock each time, for the walk back. A first guess.</summary>
    public float PenaltySeconds { get; init; } = 40f;

    /// <summary>What the screen says when you are walked back.</summary>
    public string Message { get; init; } = "CAUGHT: WALKED BACK";

    /// <summary>The id of someone who will speak for you, once, if you are caught near them; or null.</summary>
    public string? Voucher { get; init; }

    /// <summary>How near the voucher you must be for that, in metres. A first guess.</summary>
    public float VouchMetres { get; init; } = 7f;

    /// <summary>What the voucher says, shown on screen.</summary>
    public string VouchLine { get; init; } = string.Empty;

    /// <summary>The voucher's words alone, said aloud where they sit; empty for none.</summary>
    public string VouchWords { get; init; } = string.Empty;
}

/// <summary>Men called out some seconds after a mission's staged shot, by the wave they were held in.</summary>
/// <param name="AfterSeconds">Seconds after the shot.</param>
/// <param name="Wave">The wave number their <see cref="GuardDef.Wave"/> gives: use 3 and up, since 1 and 2 answer an alarm.</param>
public sealed record CallOutDef(float AfterSeconds, int Wave);

/// <summary>
/// A mission's one staged moment: the player comes near someone, and someone else shoots them dead.
/// </summary>
/// <param name="Victim">The id of the figure who is shot.</param>
/// <param name="Shooter">The id of the figure who fires: someone standing where the player cannot reach.</param>
public sealed record AmbushDef(string Victim, string Shooter)
{
    /// <summary>How near the victim the player must come for it to happen, in metres.</summary>
    public float TriggerMetres { get; init; } = 3f;

    /// <summary>Seconds the shooter stays in view afterwards.</summary>
    public float ShooterLeavesSeconds { get; init; } = 4f;

    /// <summary>How far the shot is heard, in metres.</summary>
    public float NoiseMetres { get; init; } = 60f;

    /// <summary>Said on screen as it happens, and when the first men are called out.</summary>
    public string Message { get; init; } = string.Empty;

    /// <inheritdoc cref="Message"/>
    public string CalledMessage { get; init; } = string.Empty;

    /// <summary>Who is sent to look, and when.</summary>
    public CallOutDef[] CallOuts { get; init; } = [];

    /// <summary>
    /// The name of something the player must carry before the victim will be spoken to, or null. With
    /// one, coming near is not enough: nothing happens until the player, carrying it, faces the victim
    /// within <see cref="TalkMetres"/> and presses Use. The shot comes <see cref="ShotAfterSeconds"/>
    /// later. Without one the shot comes as the player comes near, as before.
    /// </summary>
    public string? Word { get; init; }

    /// <summary>How near the victim the player must be to speak, in metres.</summary>
    public float TalkMetres { get; init; } = 2.4f;

    /// <summary>What the Use prompt says when the word can be given.</summary>
    public string TalkPrompt { get; init; } = "SPEAK";

    /// <summary>The name of what the player carries away from the exchange, or null: the answer given back.</summary>
    public string? Reply { get; init; }

    /// <summary>What the screen says as the word is given and answered.</summary>
    public string TalkMessage { get; init; } = string.Empty;

    /// <summary>What the screen says, once, to a player who comes up without the word.</summary>
    public string NoWordMessage { get; init; } = string.Empty;

    /// <summary>Seconds between the word being given and the shot. A first guess.</summary>
    public float ShotAfterSeconds { get; init; } = 2f;

    /// <summary>How the shooter comes, passes the time and goes, or null for one who is simply there at the shot and gone <see cref="ShooterLeavesSeconds"/> after it.</summary>
    public ShooterStrollDef? Stroll { get; init; }
}

/// <summary>
/// A shooter in plain sight (VIENNA; Gavin, 31 Dec 2026: "ideally he strolls by then runs off"). Out of a door once the player
/// has the word, to and fro along the far side like anybody out for the air; on the word he stops at his mark, which is where
/// the level stands him, turns, fires, tips his hat to the player and runs back to the door. Nothing the player does hurts him.
/// </summary>
/// <param name="Door">Where he comes from and goes back to: against a door, so that he is not seen to appear.</param>
/// <param name="From">One end of his stroll.</param>
/// <param name="To">The other end.</param>
/// <remarks>All in a straight line with his mark: he walks by no planner. Every number is a first guess until played.</remarks>
public sealed record ShooterStrollDef(System.Numerics.Vector3 Door, System.Numerics.Vector3 From, System.Numerics.Vector3 To)
{
    /// <summary>How fast he strolls, and how fast he runs, in metres a second.</summary>
    public float StrollSpeed { get; init; } = 1.3f;

    /// <inheritdoc cref="StrollSpeed"/>
    public float RunSpeed { get; init; } = 4.6f;

    /// <summary>Seconds he has the gun up before he fires, and seconds from the shot to the hat.</summary>
    public float AimSeconds { get; init; } = 0.9f;

    /// <inheritdoc cref="AimSeconds"/>
    public float LowerSeconds { get; init; } = 0.8f;

    /// <summary>The id of the gun in his hand for the shot.</summary>
    public string Gun { get; init; } = "opus_magnum";

    /// <summary>What the screen says as he tips his hat.</summary>
    public string HatMessage { get; init; } = string.Empty;
}

/// <summary>One objective, as data.</summary>
/// <param name="Id">Stable name; other objectives refer to it.</param>
/// <param name="Kind">What it asks for.</param>
/// <param name="Text">What the player is told, as an order: "Crack the safe".</param>
public sealed record ObjectiveDef(string Id, ObjectiveKind Kind, string Text)
{
    /// <summary>What it is about, by id: rooms, items, devices, lamps, lights, lasers, buttons, props or figures, as the kind needs.</summary>
    public string[] Targets { get; init; } = [];

    /// <summary>The easiest difficulty it applies on, by name (BRIEF §10): "agent" for all three, "secret", or "covert".</summary>
    public string From { get; init; } = "agent";

    /// <summary>The id of an objective that must be done before this one is given, or null. Until then it isn't shown.</summary>
    public string? After { get; init; }

    /// <summary>True for one that nobody could have ordered beforehand, or that would give the story away: it is not in the mission's folder, and is first read when it is given.</summary>
    public bool NotInFolder { get; init; }

    /// <summary>With <see cref="After"/>, for one about several devices: it is given once this many are dealt with (SURFACE's helicopters, one for each outpost). 0 waits for all of it.</summary>
    public int AfterCount { get; init; }

    /// <summary>
    /// For a rule: the id of an objective that lifts it when done, or null to last the whole mission. "No
    /// alarm before the safe"; "kill nobody until you are cleared to".
    /// </summary>
    public string? Until { get; init; }

    /// <summary>For <see cref="ObjectiveKind.Avoid"/>: what is forbidden.</summary>
    public AvoidRule Rule { get; init; }

    /// <summary>For <see cref="ObjectiveKind.Rescue"/>: how many must be safe; 0 means every one.</summary>
    public int Count { get; init; }

    /// <summary>
    /// For <see cref="AvoidRule.CivilianDeaths"/>: how many are allowed on each difficulty, easiest first.
    /// A difficulty past the end of the list allows none. For <see cref="ObjectiveKind.Rescue"/> (SIEGE):
    /// how many may die, easiest first, the last number standing for any harder; everyone else must be
    /// safe, so that nobody alive is left behind.
    /// </summary>
    public int[] Allowed { get; init; } = [];

    /// <summary>
    /// For <see cref="AvoidRule.GuardDeaths"/>: ids of figures whose deaths this rule does not count,
    /// though they are set against you: a hired watcher among police. For <see cref="AvoidRule.HarmCivilian"/>:
    /// ids of bystanders the rule isn't about. For <see cref="AvoidRule.Seen"/>: ids of guards who may see you, being past what it asks.
    /// </summary>
    public string[] Except { get; init; } = [];

    /// <summary>
    /// For <see cref="AvoidRule.Made"/>: ids of the rooms where a man who sees you for what you are does
    /// not break the rule, because from there he can tell nobody.
    /// </summary>
    public string[] ExceptRooms { get; init; } = [];

    /// <summary>
    /// For <see cref="AvoidRule.Made"/>: true where those rooms are ones the player may be seen in, whoever sees them and from
    /// wherever (MANSION, which asks it of one floor), and a camera that raises the alarm counts as somebody.
    /// </summary>
    public bool WherePlayerIs { get; init; }

    /// <summary>
    /// Ids of figures who must be alive, and awake, for this to be done: someone to speak to, someone to be given
    /// something by. If one dies or is knocked out before it is done, it has failed.
    /// </summary>
    public string[] NeedsAlive { get; init; } = [];

    /// <summary>For <see cref="ObjectiveKind.Eliminate"/>: true where a man knocked out is as good as dead, because what matters is that he is not standing there.</summary>
    public bool DownWillDo { get; init; }

    /// <summary>A line from your handler when this is done, or when this rule lifts; null for none.</summary>
    public string? Radio { get; init; }

    /// <summary>
    /// Ids of rooms this must be done before the player stands in: step into one with it still open and
    /// it has failed (FREIGHTER: "bring down the radio mast before you reach the bridge"). Empty for none.
    /// </summary>
    public string[] Before { get; init; } = [];
}

/// <summary>A level's mission: what to do there, and where it ends.</summary>
/// <param name="Title">The mission's name.</param>
public sealed record MissionDef(string Title)
{
    /// <summary>The briefing, a line at a time.</summary>
    public string[] Briefing { get; init; } = [];

    /// <summary>The objectives, in the order they are listed. Any order unless one waits for another.</summary>
    public ObjectiveDef[] Objectives { get; init; } = [];

    /// <summary>The time to beat, in seconds; 0 for none.</summary>
    public float TargetSeconds { get; init; }

    /// <summary>Where it is, as the screen says on arriving: "North Sea". Empty for none.</summary>
    public string Place { get; init; } = string.Empty;

    /// <summary>When it is, as the screen says on arriving: "0410 hours". Empty for none.</summary>
    public string When { get; init; } = string.Empty;

    /// <summary>What the rest of the office has added to the dossier, in the order written.</summary>
    public DossierNote[] Notes { get; init; } = [];

    /// <summary>The weapons you start with, in order. Empty leaves it to whoever starts the level (a test bay gives everything).</summary>
    public LoadoutItem[] Loadout { get; init; } = [];

    /// <summary>The gadgets already on you at the start: a mission doesn't make you find your own tools.</summary>
    public ItemKind[] Kit { get; init; } = [];

    /// <summary>
    /// Ids of the rooms where a hostage is safe, when that is not the way out: a helipad they are lifted
    /// from while you go on. Empty means the way out. A hostage who is safe is soon gone.
    /// </summary>
    public string[] SafeRooms { get; init; } = [];

    /// <summary>
    /// The id of an objective that opens the way to <see cref="SafeRooms"/>, or null. Until it is done a
    /// freed hostage stays where they were freed: they do not go and stand at a gate that is about to be
    /// blown (JUNGLE; Gavin, 24 Dec 2026: "the rescued scientists wait at the gate before its open so
    /// would get blown up too").
    /// </summary>
    public string? SafeAfter { get; init; }

    /// <summary>Whole buildings' lights that can be cut (CHAMBERS). Empty for none.</summary>
    public PowerCutDef[] PowerCuts { get; init; } = [];

    /// <summary>Alarms that ring of themselves as objectives are done (FORTRESS). Empty for none.</summary>
    public BellDef[] Bells { get; init; } = [];

    /// <summary>A television camera and the screens it is shown on, live (CHAMBERS); null for none.</summary>
    public LiveFeedDef? Feed { get; init; }

    /// <summary>A hall held on television, and the one way to break it (CHAMBERS); null for none.</summary>
    public StandoffDef? Standoff { get; init; }

    /// <summary>Night vision goggles, on the Gadget button (CHAMBERS); null for none.</summary>
    public GogglesDef? Goggles { get; init; }

    /// <summary>A torch the player carries and switches with the Gadget button (CAVES); null for none.</summary>
    public TorchDef? Torch { get; init; }

    /// <summary>Men who come looking for the player as they get on (JUNGLE). Empty for none.</summary>
    public PartyDef[] Parties { get; init; } = [];

    /// <summary>Men on ropes who crash in through the windows as the player reaches a room (R40). Empty for none.</summary>
    public BreachDef[] Breaches { get; init; } = [];

    /// <summary>Switches thrown as somebody on the radio says (QUARRY); null for none.</summary>
    public HackDef? Hack { get; init; }

    /// <summary>Tunnels that men come out of while the alarm is on (QUARRY). Empty for none.</summary>
    public MouthDef[] Mouths { get; init; } = [];

    /// <summary>Floors that ring the alarm until an objective is done (MANSION), or null for none.</summary>
    public PressureDef? Pressure { get; init; }

    /// <summary>People asleep who may be woken (MANSION), or null for none.</summary>
    public SleepersDef? Sleepers { get; init; }

    /// <summary>Men who come down ropes from overhead (R46). Empty for none.</summary>
    public DropDef[] Drops { get; init; } = [];

    /// <summary>Whose job it is, as the paperwork has it: who the equipment is signed out to.</summary>
    public string Agent { get; init; } = "SPARROW";

    /// <summary>True where the only orders are a sheet somebody pulled out of a fire (SIEGE): its foot is burnt away, and the words stop above it.</summary>
    public bool Burnt { get; init; }

    /// <summary>
    /// Who wrote the order by hand, where it is a note from one agent to the other (Act Three): "eagle" or "sparrow", as a
    /// <see cref="DossierNote.From"/> names them. Null for an order typed in the office.
    /// </summary>
    public string? OrdersFrom { get; init; }

    /// <summary>True where there is no paper at all, only what the player scratched on a wall (ESCAPE): the first page of the dossier is that wall.</summary>
    public bool Scratched { get; init; }

    /// <summary>Patches of floor that burn from the start (SIEGE's typing pool). Empty for none. A place that is coming apart has its own (<see cref="DestructDef.Fires"/>).</summary>
    public FireDef[] Fires { get; init; } = [];

    /// <summary>Men waiting further on, warned or not by what the player has done by then (SIEGE's ground floor), or null.</summary>
    public ReceptionDef? Reception { get; init; }

    /// <summary>
    /// The id of the objective that puts a friend on the radio, or null for one there from the start
    /// (SIEGE: Hask, once he has reached the roof). Until it is done no radio line is said: a cue waits,
    /// and what is done is only noted. Something <see cref="RadioCueDef.Seen"/> is not the radio.
    /// </summary>
    public string? RadioAfter { get; init; }

    /// <summary>Doors that are let go when an objective is done (SUMMIT's dome, shut until the dish is down). Empty for none.</summary>
    public UnlockDef[] Unlocks { get; init; } = [];

    /// <summary>
    /// Ids of the rooms no ordinary soldier may be in: in a uniform, being seen there is as odd as running
    /// or crouching, and a guard's doubt builds (BRIEF §9).
    /// </summary>
    public string[] Restricted { get; init; } = [];

    /// <summary>
    /// True where the player starts as one of the crowd: with nothing in their hands they pass for a
    /// passenger, by the rule a stolen uniform works by, until the alarm rings. <see cref="Restricted"/>
    /// are then the places no passenger may be.
    /// </summary>
    public bool PassengerCover { get; init; }

    /// <summary>True where the player starts with nothing in their hands. A mission with <see cref="PassengerCover"/> does anyway.</summary>
    public bool StartHolstered { get; init; }

    /// <summary>
    /// True where the player starts with nothing at all: no gun, no knife, only their hands (PRISON). A
    /// blow with the hand still lands, and the first weapon taken up comes straight to hand.
    /// </summary>
    public bool StartsUnarmed { get; init; }

    /// <summary>
    /// True for a mission nobody ordered (PRISON; STORY, mission 9: "no folder"): its dossier's first
    /// page is not headed as an order and nobody has signed it.
    /// </summary>
    public bool NoOrder { get; init; }

    /// <summary>
    /// True where what is said as objectives are done comes over a loudspeaker in the building and not
    /// over the player's radio (PRISON, where they have none): shown and voiced so, in <see cref="RadioVoice"/>.
    /// </summary>
    public bool Loudspeaker { get; init; }

    /// <summary>Set where the guards are colleagues who catch and never shoot; null everywhere else.</summary>
    public EscortDef? Escort { get; init; }

    /// <summary>The mission's staged shot, if it has one.</summary>
    public AmbushDef? Ambush { get; init; }
    /// <summary>
    /// True where the cover is being one of a crowd of strangers (passengers, guests), not one of a body
    /// of men who know each other (a borrowed uniform among soldiers). Three things follow. Standing near
    /// a guard, or being walked past by one, is what such people do: nearness alone never gives you
    /// away. Somewhere you may not be, unarmed, you are first told to go back, and only dealt with if
    /// you stay. And an alarm that nobody's eyes caused (a camera's, a tripped beam) does not end the
    /// cover: it ends when someone has seen you for what you are.
    /// </summary>
    public bool CrowdCover { get; init; }

    /// <summary>
    /// Ids of pads people run to when they take fright, where there are any: out of the room and away,
    /// not down on the floor in the line of fire. Each goes to the nearest that is not where they stand.
    /// </summary>
    public string[] FleeTo { get; init; } = [];

    /// <summary>Set for a street full of people who run at the first shot and do not come back; null for the plain rules.</summary>
    public CrowdDef? Crowd { get; init; }

    /// <summary>Set for men who follow the player along a line of stages; null for none.</summary>
    public PursuitDef? Pursuit { get; init; }

    /// <summary>What some of the people say to the player in passing, while nothing is wrong (<c>People.Talk.cs</c>).</summary>
    public SmallTalkDef[] SmallTalk { get; init; } = [];

    /// <summary>People who hand the player something, with a word, when the player comes up to them.</summary>
    public HandoverDef[] Handovers { get; init; } = [];

    /// <summary>How this mission's guards see and hear, where it differs from the usual; null for the usual.</summary>
    public SensesDef? Senses { get; init; }

    /// <summary>What the player's partner will do for them when asked (R63); null where nobody is there to ask.</summary>
    public FavoursDef? Favours { get; init; }

    /// <summary>Who there is to listen to with the distance microphone (R63).</summary>
    public ListenDef[] Listening { get; init; } = [];

    /// <summary>The points a line can be fired to (R63).</summary>
    public GrappleDef[] Grapples { get; init; } = [];

    /// <summary>What picking up a uniform in the level says on screen; null for the plain words.</summary>
    public string? UniformTaken { get; init; }

    /// <summary>What that cover is called on screen: a passenger on a train, a guest at a party.</summary>
    public string CoverName { get; init; } = "PASSENGER";

    /// <summary>
    /// True where running breaks the cover: a town where the police are after someone hurrying away.
    /// Seen running, the player is noticed as if they had no cover at all. Elsewhere the ordinary pace
    /// is nothing odd (BARRACKS: "let me run/normal pace").
    /// </summary>
    public bool CoverNoRunning { get; init; }

    /// <summary>
    /// How hard anyone looks at someone under this cover: the distance inside which they are looked at
    /// twice is multiplied by it, and the seconds that takes divided by it. 1 is a soldier among
    /// soldiers; more is a man answering a description among police who have it.
    /// </summary>
    public float CoverScrutiny { get; init; } = 1f;

    /// <summary>What a uniform found in the level is called on screen once it is on: a soldier's coat, a waiter's jacket.</summary>
    public string UniformName { get; init; } = "IN UNIFORM";

    /// <summary>
    /// Ids of the rooms out of bounds once a uniform is on, when they differ from <see cref="Restricted"/>:
    /// a waiter may go where no guest may, and still not upstairs. Null leaves <see cref="Restricted"/> as it is.
    /// </summary>
    public string[]? UniformRestricted { get; init; }

    /// <summary>
    /// Badges this mission does not offer though its data would allow them: one that cannot be earned
    /// here for a reason the data doesn't show (see <see cref="SilverSight.Sim.Missions.Badges.OnOffer"/>).
    /// </summary>
    public SilverSight.Sim.Missions.BadgeKind[] BadgesNotOffered { get; init; } = [];

    /// <summary>
    /// The voice the radio's lines are said in, where it is not the usual handler's; null for his. The
    /// name is one the game's voices know: the sim only carries it.
    /// </summary>
    public string? RadioVoice { get; init; }

    /// <summary>Fighters on the player's side who come in part-way through, or null.</summary>
    public AlliesDef? Allies { get; init; }

    /// <summary>A staged last moment the mission ends on, or null for one that ends at a way out.</summary>
    public FinaleDef? Finale { get; init; }
    /// <summary>Who is on your radio, by name in lower case: "hask" as a rule, "ellery" when she takes it over herself (STORY, mission 7).</summary>
    public string Handler { get; init; } = "hask";

    /// <summary>Who signs an order as a rule, and as what: the first act's, all of them.</summary>
    public const string Ellery = "M. Ellery", ElleryOffice = "Section Chief";

    /// <summary>Who signed this one, and as what. In Act Two it is Hask, who is Chief now (ACT2_STORY §2).</summary>
    public string SignedBy { get; init; } = Ellery;

    /// <inheritdoc cref="SignedBy"/>
    public string SignedAs { get; init; } = ElleryOffice;

    /// <summary>What your handler says as you come to places, or as people go down: each once.</summary>
    public RadioCueDef[] Cues { get; init; } = [];

    /// <summary>Clocks the mission is played against (COUNTDOWN). Empty for none.</summary>
    public ClockDef[] Clocks { get; init; } = [];

    /// <summary>Someone who talks over the place's loudspeakers the whole way through, or null.</summary>
    public TannoyDef? Tannoy { get; init; }

    /// <summary>People who make for the way out by themselves once an objective is done (<see cref="LeaverDef"/>). Empty for none.</summary>
    public LeaverDef[] Leavers { get; init; } = [];

    /// <summary>Things in the level that are taken away or brought in when an objective is done (FREIGHTER's boat, lowered). Empty for none.</summary>
    public SceneChangeDef[] Changes { get; init; } = [];

    /// <summary>A ride in a car while the land goes by, or null (LAIR).</summary>
    public RideDef? Ride { get; init; }

    /// <summary>A lift somebody else is working, that stops where it is told, or null (RAID).</summary>
    public LiftDef? Lift { get; init; }

    /// <summary>A radio call the player must stop from getting out, or null (RAID).</summary>
    public CallDef? Call { get; init; }

    /// <summary>Beams a friend on the radio holds off for the player, or null (RAID's vault).</summary>
    public BeamsDef? Beams { get; init; }

    /// <summary>The parachute jump the mission ends with, or null (RAID's roof).</summary>
    public JumpDef? Jump { get; init; }

    /// <summary>A fight with one man that ends in a choice, or null (LAIR).</summary>
    public DuelDef? Duel { get; init; }

    /// <summary>Two fights with Haoran's twins, one after the other, or null (HOTEL). An objective of kind <see cref="ObjectiveKind.Duel"/> is done once they have gone.</summary>
    public TwinsDef? Twins { get; init; }

    /// <summary>Customs the player has to get their case through (AIRPORT); null for none.</summary>
    public ScreeningDef? Screening { get; init; }

    /// <summary>People to be found in a crowd, and the one who runs (AIRPORT); null for none.</summary>
    public HuntDef? Hunt { get; init; }

    /// <summary>A moving plane to get aboard at the end (AIRPORT); null for none.</summary>
    public BoardingDef? Boarding { get; init; }

    /// <summary>For a fight in an aeroplane in the air: the seats, the side door, and what a grenade does (PLANE). Null for none.</summary>
    public CabinDef? Cabin { get; init; }

    /// <summary>A copy the player has to stay with (PLANE). Null for none.</summary>
    public StayDef? Stay { get; init; }

    /// <summary>For a mission that ends with the player taken (PLANE). Null for none.</summary>
    public TakenDef? Taken { get; init; }

    /// <summary>A wireless that is the mission's music for a while (RETREAT). Null for none.</summary>
    public WirelessDef? Wireless { get; init; }

    /// <summary>Every cell let go at once (ESCAPE). Null for none.</summary>
    public JailbreakDef? Jailbreak { get; init; }

    /// <summary>A friend with a rifle who clears the way (ESCAPE). Null for none.</summary>
    public OverwatchDef? Overwatch { get; init; }

    /// <summary>Somebody let down on a rope and drawn up again, for whoever is looking (ESCAPE). Null for nobody.</summary>
    public HangingDef? Hanging { get; init; }

    /// <summary>A machine the player rides out on, from their own eyes, at the end (ESCAPE). Null for none.</summary>
    public RideOutDef? RideOut { get; init; }

    /// <summary>A jet the player flies off a flight deck at the end (CARRIER). Null for none.</summary>
    public JetDef? Jet { get; init; }

    /// <summary>Something plugged in and left running while the player hides by it (CARRIER). Null for none.</summary>
    public PlugDef? Plug { get; init; }

    /// <summary>Favours somebody on the radio asks of the player, each done at a panel against the clock (COMMAND). Null for none.</summary>
    public AskedDef? Asked { get; init; }

    /// <summary>A class being lectured, for the player to break in on (COMMAND). Null for none.</summary>
    public LectureDef? Lecture { get; init; }

    /// <summary>Passages gone along on hands and knees, with no hand for a gun (COMMAND). Null for none.</summary>
    public CrawlDef? Crawl { get; init; }

    /// <summary>A box of tricks for the building's wiring, on the Gadget button (HOTEL). Null for none.</summary>
    public OverloaderDef? Overloader { get; init; }

    /// <summary>A cleaners' cradle down the outside of the building (HOTEL). Null for none.</summary>
    public CradleDef? Cradle { get; init; }

    /// <summary>Where <see cref="PassengerCover"/> is put down for the middle of a mission (HOTEL). Null where it holds throughout.</summary>
    public CoverGapDef? CoverGap { get; init; }

    /// <summary>When the alarms stop working for good (COMMAND). Null for never.</summary>
    public AlarmsCutDef? AlarmsCut { get; init; }

    /// <summary>When the people here stop being against the player (CARRIER). Null for never.</summary>
    public TruceDef? Truce { get; init; }

    /// <summary>Scenes played from the player's own eyes, with the controls taken from them (RESCUE). Empty for none.</summary>
    public SceneDef[] Scenes { get; init; } = [];

    /// <summary>Somebody who runs for it while the player clears the way with a rifle (RESCUE). Null for nobody.</summary>
    public WallRunDef? WallRun { get; init; }

    /// <summary>For a mission in which nobody may live to say who the player is (RESCUE). Null for none.</summary>
    public WitnessDef? Witness { get; init; }

    /// <summary>Somebody who fights beside the player (HAVEN). Null for nobody.</summary>
    public PartnerDef? Partner { get; init; }

    /// <summary>A scene in which the player is held at gunpoint and freed (HAVEN). Null for none.</summary>
    public CaptureDef? Capture { get; init; }

    /// <summary>Somebody who keeps ahead of the player from room to room (HAVEN). Null for nobody.</summary>
    public FugitiveDef? Fugitive { get; init; }

    /// <summary>The back of a plane, held until it goes (HAVEN). Null for none.</summary>
    public RampDef? Ramp { get; init; }

    /// <summary>A start in a helicopter, and down a rope (SURFACE). Null for a mission that starts on its feet.</summary>
    public RopeInDef? RopeIn { get; init; }

    /// <summary>A start inside a crate that is carried in (FACTORY). Null for a mission that starts on its feet.</summary>
    public StowDef? Stowed { get; init; }

    /// <summary>People with somewhere else to be once something is done (FACTORY). Empty for none.</summary>
    public WalkOffDef[] WalkOffs { get; init; } = [];

    /// <summary>What is stamped across the last view, and heads the report, when the mission is completed. Null for the usual words.</summary>
    public string? EndStamp { get; init; }

    /// <summary>Something carried that opens a card's door without the card, or null (LAIR's Tie Clip).</summary>
    public BypassDef? Bypass { get; init; }

    /// <summary>A run of tests the player is set, and the rescue back through them, or null (TRIAL).</summary>
    public CourseDef? Course { get; init; }

    /// <summary>Things that come down as the player passes (<see cref="FallDef"/>; COUNTDOWN's flame trench). Empty for none.</summary>
    public FallDef[] Falls { get; init; } = [];

    /// <summary>
    /// The lowest <see cref="GuardDef.Wave"/> whose men are sent on after the player once any party is
    /// out (<see cref="PartyDef"/>); 0 for the usual, which is every wave from <see cref="SiegeDef.FirstWave"/>
    /// up. A level that also holds men at posts in waves of 3 and up (COUNTDOWN: each stage below a
    /// gate) sets this above them, so that they keep their posts and only the parties come.
    /// </summary>
    public int PartiesPressFrom { get; init; }

    /// <summary>The id of the objective whose doing sets the theme going at the full for the rest of the mission; null for none.</summary>
    public string? FullMusicFrom { get; init; }

    /// <summary>Seconds an alarm rings before it stops by itself, for a place with no switch to stop it at; 0 for never.</summary>
    public float AlarmSeconds { get; init; }

    /// <summary>
    /// True where the radio says one thing at a time: a line that comes while another is being said waits
    /// for it (RAID, where the lift, the beams, the cues and the objectives all have something to say).
    /// </summary>
    public bool RadioTakesTurns { get; init; }

    /// <summary>With <see cref="RadioTakesTurns"/>, true where the people who are let go wait for each other to finish as well, and the radio for them (RETREAT).</summary>
    public bool FreedTakeTurns { get; init; }

    /// <summary>Who the subtitles say is on the radio, in capitals, where the player knows them; null for "RADIO".</summary>
    public string? RadioCaption { get; init; }

    /// <summary>
    /// True where a freed hostage who goes alone makes for whichever of <see cref="SafeRooms"/> is the
    /// least walk away, not the first in the list there is a way to: a level with a way out in each
    /// stretch, and people held in each (LAIR, R34).
    /// </summary>
    public bool NearestSafeRoom { get; init; }

    /// <summary>Boards on the walls that show one of <see cref="Clocks"/>, live (<see cref="ClockBoardDef"/>, R36). Empty for none.</summary>
    public ClockBoardDef[] Boards { get; init; } = [];

    /// <summary>Guns on mounts that turn to a target and fire when given an order (<see cref="TurretDef"/>, R36). Empty for none.</summary>
    public TurretDef[] Turrets { get; init; } = [];

    /// <summary>Guns that work themselves, hidden behind panels (<see cref="DroneGunDef"/>, R55). Empty for none.</summary>
    public DroneGunDef[] DroneGuns { get; init; } = [];

    /// <summary>Tanks that must not be broken (<see cref="TanksDef"/>, R55); or null.</summary>
    public TanksDef? Tanks { get; init; }

    /// <summary>Fuel that takes the whole place with it if the player sets it off (<see cref="FuelDef"/>); or null.</summary>
    public FuelDef? Fuel { get; init; }

    /// <summary>Men who keep coming from one moment to another (<see cref="ReinforcementsDef"/>, R55). Empty for none.</summary>
    public ReinforcementsDef[] Reinforcements { get; init; } = [];

    /// <summary>Doors shut on the player for a while once something is done (<see cref="DoorHoldDef"/>, R55). Empty for none.</summary>
    public DoorHoldDef[] DoorHolds { get; init; } = [];

    /// <summary>Doors the player's allies blow in (<see cref="StormDoorsDef"/>, R55); or null.</summary>
    public StormDoorsDef? StormDoors { get; init; }

    /// <summary>Somebody's end, staged, once an objective is done (<see cref="ReckoningDef"/>, R36); or null.</summary>
    public ReckoningDef? Reckoning { get; init; }

    /// <summary>The place coming apart round the player once an objective is done (<see cref="DestructDef"/>, R36); or null.</summary>
    public DestructDef? Destruct { get; init; }
}

/// <summary>One weapon of a starting loadout.</summary>
/// <param name="Weapon">The weapon's id, such as <c>halden_s</c>.</param>
/// <param name="Count">For a knife or grenades, how many; 0 for the weapon's usual number. Ignored for a gun, which has <see cref="Spare"/>.</param>
public sealed record LoadoutItem(string Weapon, int Count = 0)
{
    /// <summary>
    /// The highest clearance this is issued at, by name ("agent"); null for every clearance. Above it the
    /// player starts without, and finds it in the level if <see cref="Drop"/> says where.
    /// </summary>
    public string? Upto { get; init; }

    /// <summary>
    /// The id of an item in the level that is this same thing, left for those it was not issued to. Where
    /// it was issued, that item is taken out of the level before play.
    /// </summary>
    public string? Drop { get; init; }

    /// <summary>True to issue it without the means to change its form: a pistol whose silencer is not issued yet (R40).</summary>
    public bool FormLocked { get; init; }

    /// <summary>For a gun, how many rounds are carried besides those in it; null for the gun's usual number (R66).</summary>
    public int? Spare { get; init; }

    /// <summary>Whether this is issued at a clearance.</summary>
    public bool IssuedAt(Core.Difficulty difficulty)
    {
        if (Upto is null)
        {
            return true;
        }

        IReadOnlyList<Core.Difficulty> all = Core.Difficulty.All;
        int limit = -1, rank = -1;
        for (int i = 0; i < all.Count; i++)
        {
            limit = all[i].Name == Upto ? i : limit;
            rank = all[i].Name == difficulty.Name ? i : rank;
        }

        return limit < 0 || rank <= limit;
    }
}

/// <summary>
/// Someone who gives the player something when the player comes to them (ARCHIVE; Gavin, 24 Dec 2026:
/// "The chief should give you her card with a voice line"). It happens once, when the player stands near
/// them in their room with nothing in the way; they must be on their feet or in their chair, and alive.
/// </summary>
/// <param name="Who">The figure's id.</param>
/// <param name="Line">What they say as they hand it over.</param>
public sealed record HandoverDef(string Who, string Line)
{
    /// <summary>The keycard handed over, or none.</summary>
    public CardLevel Card { get; init; }

    /// <summary>The id of a quest item or key handed over as well, or null.</summary>
    public string? Item { get; init; }

    /// <summary>How near the player must come, in metres. A first guess.</summary>
    public float Metres { get; init; } = 2.6f;

    /// <summary>
    /// A second thing they say, <see cref="ThenSeconds"/> after the first, if they are still on their
    /// feet: for someone with more to say than one breath holds (SUMMIT). Empty for none.
    /// </summary>
    public string Then { get; init; } = string.Empty;

    /// <summary>Seconds between the first line and <see cref="Then"/>.</summary>
    public float ThenSeconds { get; init; } = 7f;

    /// <summary>The id of a weapon handed over as well, such as <c>halden_s</c>, or null: it comes to hand as one found does.</summary>
    public string? Weapon { get; init; }

    /// <summary>
    /// How many of a siege's waves must have set out before this is on offer; 0 for from the start. For
    /// someone who has it ready only part of the way through (WORKSHOP: Quill finishes a gadget).
    /// </summary>
    public int AfterWaves { get; init; }

    /// <summary>
    /// True if the way out does not end the mission between their first line and <see cref="Then"/>:
    /// for someone who is to have the last word (WORKSHOP's Marsh).
    /// </summary>
    public bool LastWord { get; init; }
}

/// <summary>
/// How a mission's guards see and hear, where it is not the usual (ARCHIVE; Gavin, 24 Dec 2026: "a bit
/// less prone to hear/see you at periphery, its more stay out of their vision, dont make too much noise
/// and youre OK"). Laid over the guard tuning when the level starts. Every number is a first guess.
/// </summary>
public sealed record SensesDef
{
    /// <summary>
    /// True for guards who notice what is out of place (Act Three, D-652): a door left open, a friend missing from his post, a
    /// lamp that is out. They go and look. Acts One and Two's do not, as they were passed without it.
    /// </summary>
    public bool Vigilant { get; init; }

    /// <summary>
    /// What their chance to hit is multiplied by on clearances where there is armour to find, for a level with less of it lying
    /// about than it was balanced for (UNDERWORKS). The hardest clearance has none to miss, and is left as it is.
    /// </summary>
    public float AimScale { get; init; } = 1f;

    /// <summary>The same for the hardest clearance, for a level that gives the player less to fight with than usual (AIRPORT, out of a suitcase).</summary>
    public float HardestAimScale { get; init; } = 1f;

    /// <summary>How far they see, in metres; 0 for the usual.</summary>
    public float SightMetres { get; init; }

    /// <summary>Degrees either side of straight ahead in which they see clearly; 0 for the usual. A torch's cone is this wide.</summary>
    public float ClearDegrees { get; init; }

    /// <summary>Degrees either side out to which they see at all; 0 for the usual.</summary>
    public float EdgeDegrees { get; init; }

    /// <summary>Multiplies the seconds they take to notice someone at the edge of their view: above 1 is slower.</summary>
    public float EdgeTimeScale { get; init; } = 1f;

    /// <summary>
    /// Multiplies the seconds they take to notice someone anywhere in their view: above 1 is slower
    /// (CAVES; Gavin, 25 Dec 2026: "Guards seemed to be abld to spot me quite easily").
    /// </summary>
    public float NoticeTimeScale { get; init; } = 1f;

    /// <summary>Multiplies how far the player's footsteps carry: below 1 is quieter.</summary>
    public float StepNoiseScale { get; init; } = 1f;

    /// <summary>
    /// From further off than this, in metres, a silenced round tells nobody where it came from: they look round the man it
    /// hit (MANSION, whose marksmen are taken from a wood). 0 for the usual, where whoever sees him hit knows.
    /// </summary>
    public float QuietShotMetres { get; init; }

    /// <summary>
    /// The brightness under which someone counts as in the dark, and over which as lit; 0 for the usual
    /// (<see cref="Actors.GuardTuning.DarkBelow"/>). For a level drawn brighter than a night level usually
    /// is, so that it can be seen, whose shadows are still shadows (SHIPYARD, R29).
    /// </summary>
    public float DarkBelow { get; init; }

    /// <inheritdoc cref="DarkBelow"/>
    public float LitAbove { get; init; }
}

/// <summary>
/// A note someone has added to a dossier (STORY, "The dossier"): a few lines in their own hand, beside the
/// typed order.
/// </summary>
/// <param name="From">Who wrote it, by name in lower case: "hask" (pencil in the margin), "marsh" (a yellow note), "quill" (a green slip with the equipment).</param>
/// <param name="Text">What it says.</param>
public sealed record DossierNote(string From, string Text);

/// <summary>What part a figure plays, beyond standing there (BRIEF §9).</summary>
public enum FigureRole
{
    /// <summary>A posed figure, or a guard if it has a <see cref="GuardDef"/>.</summary>
    None,
    /// <summary>Staff or a bystander: never fights, and is frightened by guns.</summary>
    Civilian,
    /// <summary>Held somewhere until freed; then follows, or runs for the exit.</summary>
    Hostage,
    /// <summary>A fighter on the player's side (<see cref="AlliesDef"/>): nobody's to protect, and not a bystander.</summary>
    Ally,
}
