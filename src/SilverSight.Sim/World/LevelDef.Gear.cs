using System.Numerics;

namespace SilverSight.Sim.World;

// What can be carried, used, watched by, switched or broken: cards, items, terminals, lasers and devices.
// Split from LevelDef.cs, which holds rooms, doors, people and the level itself.

/// <summary>A keycard's level. A higher card opens every reader a lower one does.</summary>
public enum CardLevel
{
    /// <summary>No card.</summary>
    None,
    /// <summary>The lowest: outer doors.</summary>
    Blue,
    /// <summary>The middle.</summary>
    Amber,
    /// <summary>The highest.</summary>
    Red,
}

/// <summary>What a thing lying about to be picked up is.</summary>
public enum ItemKind
{
    /// <summary>A keycard of some level.</summary>
    Card,
    /// <summary>A metal key for one old lock; its id is what the lock asks for.</summary>
    Key,
    /// <summary>The decoder: opens any card reader, slowly, beeping as it works.</summary>
    Decoder,
    /// <summary>The jammer: blinds a camera for half a minute without anyone noticing.</summary>
    Jammer,
    /// <summary>A listening bug, to plant on a marked spot.</summary>
    Bug,
    /// <summary>A tracker, to plant on a marked crate or vehicle.</summary>
    Tracker,
    /// <summary>The data copier, to plant on a terminal and collect when it has finished.</summary>
    Copier,
    /// <summary>An explosive charge, to plant on a marked spot.</summary>
    Charge,
    /// <summary>A slip of paper with a safe's combination on it; its id is the one the safe names.</summary>
    Code,
    /// <summary>Something a mission is about: a ledger, a tape. Listed, never lost, never dropped.</summary>
    Quest,
    /// <summary>A vest of body armour: worn the moment it is picked up. Not there at all on the hardest difficulty.</summary>
    Armour,
    /// <summary>A uniform: put on the moment it is taken, and from then on guards see a colleague (BRIEF §9). Listed like a quest item.</summary>
    Uniform,
    /// <summary>A weapon left for you: a dead drop. <see cref="ItemDef.Weapon"/> names it.</summary>
    Weapon,
    /// <summary>The Travelling Kettle: the Gadget button empties it into the carriage as steam. It fills at any tap.</summary>
    Kettle,
    /// <summary>A miniature camera: photographs whatever a marked spot holds, a ledger or a chart, and leaves it where it was.</summary>
    Camera,
}

/// <summary>What a line of a terminal's menu does.</summary>
public enum TerminalAction
{
    /// <summary>Shows what a camera can see just now: clear, or movement.</summary>
    WatchCamera,
    /// <summary>Unlocks and opens a door.</summary>
    UnlockDoor,
    /// <summary>Switches the power to everything the terminal is linked to.</summary>
    SwitchPower,
    /// <summary>Shuts the alarm off.</summary>
    StopAlarm,
    /// <summary>Copies files: takes a while, and you have to stay at the screen.</summary>
    CopyFiles,
}

/// <summary>One line of a terminal's menu.</summary>
/// <param name="Label">What the screen says.</param>
/// <param name="Action">What it does.</param>
/// <param name="Target">For watching a camera, its id; for copying files, the id of the quest item you get.</param>
/// <param name="Door">For unlocking a door, a point in plan on its doorway.</param>
/// <param name="Seconds">For copying files, how long it takes.</param>
public sealed record TerminalEntry(string Label, TerminalAction Action, string? Target = null, Vector2? Door = null, float Seconds = 0f);

/// <summary>How a laser beam behaves over time.</summary>
public enum LaserPattern
{
    /// <summary>Always on, never moves.</summary>
    Hold,
    /// <summary>Always on, slides to and fro by <see cref="LaserDef.Travel"/>.</summary>
    Sweep,
    /// <summary>Switches on and off, with a warning flicker before it comes on.</summary>
    Switch,
}

/// <summary>
/// One laser beam: a straight line between two points that raises the alarm if you touch it, and never
/// hurts. Always visible. Patterns run on the sim clock, so a grid is the same every time (D-39, D-40).
/// </summary>
public sealed record LaserDef
{
    /// <summary>Stable name. A breaker, generator or terminal that lists it can switch it off.</summary>
    public required string Id { get; init; }

    /// <summary>Id of the room it is in.</summary>
    public required string Room { get; init; }

    /// <summary>One end of the beam.</summary>
    public required Vector3 From { get; init; }

    /// <summary>The other end.</summary>
    public required Vector3 To { get; init; }

    /// <summary>How it behaves.</summary>
    public LaserPattern Pattern { get; init; }

    /// <summary>For a sweep: how far both ends move from where they start, at the far end of the sweep.</summary>
    public Vector3 Travel { get; init; }

    /// <summary>Seconds for one sweep there and back, or one cycle of on and off.</summary>
    public float PeriodSeconds { get; init; } = 4f;

    /// <summary>For a switching beam: the share of each cycle it is on, 0..1.</summary>
    public float OnShare { get; init; } = 0.5f;

    /// <summary>Where in its cycle it starts, 0..1: lets beams in a group take turns.</summary>
    public float Phase { get; init; }

    /// <summary>For a switching beam: seconds of warning flicker before it comes on.</summary>
    public float WarnSeconds { get; init; } = 0.6f;
}

/// <summary>Something to pick up by walking over it.</summary>
/// <param name="Id">Stable name. For a metal key, the name its lock asks for.</param>
/// <param name="Room">Id of the room it lies in.</param>
/// <param name="Position">Where it lies.</param>
/// <param name="Kind">What it is.</param>
/// <param name="Card">For a keycard, its level.</param>
/// <param name="Weapon">For a weapon, its id, such as <c>kolt_varga_74</c>.</param>
/// <param name="CarriedBy">
/// The id of a guard who has it on him: it is nowhere until he goes down, and then lies beside him. Null
/// for a thing that lies where the level put it.
/// </param>
public sealed record ItemDef(
    string Id, string Room, Vector3 Position, ItemKind Kind, CardLevel Card = CardLevel.None, string? Weapon = null, string? CarriedBy = null)
{
    /// <summary>True for a vest that is there on every clearance, the hardest too: the one before a fight at the end of a level with no way back to it (UNDERWORKS).</summary>
    public bool OnEveryClearance { get; init; }

    /// <summary>For a weapon that is thrown: how many lie there; for a gun, the rounds that come with it. 0 for the usual handful, or what the gun holds.</summary>
    public int Count { get; init; }

    /// <summary>
    /// Seconds after it is taken until there is another in its place, once the player is out of reach of it; 0 for never.
    /// For guns by a fight that has to be won and can't be left: without one, somebody who had missed too often had nothing left to win it with.
    /// </summary>
    public float BackAfterSeconds { get; init; }

    /// <summary>The highest clearance it is there at, by name ("secret"), or null for all of them (HOTEL's Lullaby).</summary>
    public string? Upto { get; init; }
}

/// <summary>The kinds of device: things you use, break, jam or switch (ENGINE §8).</summary>
public enum DeviceKind
{
    /// <summary>Opens its door for a card of its level or higher, or for the decoder. Shot, it jams the door shut.</summary>
    CardReader,
    /// <summary>An old lock: opens its door for the metal key it names.</summary>
    KeyLock,
    /// <summary>Sweeps, watches, and raises the alarm after a short sighting. Jam it, shoot it, or cut its power.</summary>
    Camera,
    /// <summary>Hears with a guard's ears and sends the nearest guard to look. Cut its wire, or go quietly.</summary>
    Microphone,
    /// <summary>A breaker box: switches the power to whatever it is linked to.</summary>
    BreakerBox,
    /// <summary>A terminal: a small screen with a short menu. While you are at it you can hear but not see.</summary>
    Terminal,
    /// <summary>A safe: three numbers on a dial, found by ear; or its combination, if you have it.</summary>
    Safe,
    /// <summary>A marked spot where one kind of gadget can be planted: a bug, a tracker, the copier, a charge.</summary>
    PlantSpot,
    /// <summary>A generator: it powers everything it is linked to, and an explosion destroys it for good.</summary>
    Generator,
    /// <summary>
    /// A coupling release: worked once, the rooms it is linked to (by id) are uncoupled and left behind,
    /// with whoever is in them.
    /// </summary>
    Coupling,
    /// <summary>A tap: it fills the Travelling Kettle.</summary>
    Tap,
    /// <summary>
    /// An emergency brake: pulled once, a level meant to be moving slows to a stop, and the door the
    /// device names is unlocked, so there is a way off.
    /// </summary>
    Brake,
    /// <summary>
    /// A bar on the door it names: dropped, nobody opens that door until the bar is lifted again or has
    /// been forced for long enough to break it.
    /// </summary>
    DoorBar,
    /// <summary>A stove: hold Use at it for <see cref="DeviceDef.UseSeconds"/> and the papers are burnt.</summary>
    Stove,
    /// <summary>
    /// A recorder in a surveillance room: hold Use to wipe what the cameras have kept (ARCHIVE). Done once.
    /// <see cref="DeviceDef.UseSeconds"/> is how long it takes.
    /// </summary>
    Recorder,
    /// <summary>
    /// A marked place where a trap is set (<see cref="TrapDef"/>): hold Use for <see cref="DeviceDef.UseSeconds"/>
    /// with the thing its <see cref="DeviceDef.Key"/> names in your pockets. Done once. Its words are in <see cref="DeviceDef.Says"/>.
    /// </summary>
    TrapSpot,
}

/// <summary>A device's own words, where the usual ones do not fit.</summary>
/// <param name="Prompt">What the Use prompt says before it is worked.</param>
/// <param name="Done">What the prompt says afterwards.</param>
/// <param name="Message">What the screen says as it is done.</param>
public sealed record DeviceWords(string Prompt, string Done, string Message);

/// <summary>A device in the level. Every device has a state, a need, a use time and links; the rest depends on its kind.</summary>
public sealed record DeviceDef
{
    /// <summary>Stable name.</summary>
    public required string Id { get; init; }

    /// <summary>Id of the room it is in.</summary>
    public required string Room { get; init; }

    /// <summary>Where it is: on a wall for most kinds.</summary>
    public required Vector3 Position { get; init; }

    /// <summary>What it is.</summary>
    public required DeviceKind Kind { get; init; }

    /// <summary>For a reader, the card it asks for.</summary>
    public CardLevel Card { get; init; }

    /// <summary>For a key lock, the id of the key it asks for.</summary>
    public string? Key { get; init; }

    /// <summary>Seconds Use must be held to work it. 0 works at a touch.</summary>
    public float UseSeconds { get; init; }

    /// <summary>For a reader or lock: a point in plan on the doorway it opens. The door nearest it is the one.</summary>
    public Vector2? Door { get; init; }

    /// <summary>Ids of what it is linked to: for a breaker box, the devices and moving lights it powers.</summary>
    public string[] Links { get; init; } = [];

    /// <summary>For a camera: the middle of its sweep; 0 faces −Z, positive turns left.</summary>
    public float YawDegrees { get; init; }

    /// <summary>For a camera: full width of its sweep, and seconds there and back.</summary>
    public float SweepDegrees { get; init; } = 80f;

    /// <inheritdoc cref="SweepDegrees"/>
    public float PeriodSeconds { get; init; } = 8f;

    /// <summary>For a camera, how far it sees; for a microphone, nothing (it hears as a guard does).</summary>
    public float RangeMetres { get; init; } = 14f;

    /// <summary>For a camera: full width of what it sees, in degrees.</summary>
    public float ConeDegrees { get; init; } = 50f;

    /// <summary>For a terminal: the lines of its menu.</summary>
    public TerminalEntry[] Menu { get; init; } = [];

    /// <summary>For a safe: its three numbers, each 0 to 39. Its <see cref="Key"/> names the code slip that opens it at once.</summary>
    public int[] Combination { get; init; } = [];

    /// <summary>For a safe or a copier's spot: the id of the quest item it gives up.</summary>
    public string? Holds { get; init; }

    /// <summary>
    /// For a safe: the id of the breaker box on its alarm wire, or null if it has none. Opened while that
    /// box still has power, the safe raises the alarm; find the box and cut it first, and it opens quietly.
    /// </summary>
    public string? AlarmWire { get; init; }

    /// <summary>
    /// For a plant spot: the id of a safe or lock that must be open before the spot can be got at, or null.
    /// A ledger kept in a safe is photographed once the safe is open, and is left there.
    /// </summary>
    public string? Behind { get; init; }

    /// <summary>For a plant spot: which gadget goes on it.</summary>
    public ItemKind Plant { get; init; } = ItemKind.Bug;

    /// <summary>
    /// A fuse for a charge that is not to go off in this mission at all (LAIR's pumps): longer than anyone
    /// plays, and never counted down on screen. A plain number, not infinity, which a level file can't hold.
    /// </summary>
    public const float NotThisMission = 1e7f;

    /// <summary>
    /// For a charge's spot: seconds from planting to the bang. 0 waits for the detonator (the Gadget button);
    /// <see cref="NotThisMission"/> never goes off here.
    /// </summary>
    public float FuseSeconds { get; init; } = 6f;

    /// <summary>
    /// For a copier's spot: how long the copy takes, counted down on screen (UNDERWORKS; Gavin, 29 Dec 2026: "make the
    /// data copier timed"). 0 takes the usual time, and shows no count.
    /// </summary>
    public float CopySeconds { get; init; }

    /// <summary>For a gadget's spot: the lowest difficulty it is there to be worked on, by id. Below that it is only a thing in a room, and offers nothing.</summary>
    public string From { get; init; } = "agent";

    /// <summary>
    /// For a charge's spot: true for a trip charge. Once set it waits, and goes off when anyone hostile
    /// comes near it (or on the detonator, if you would rather choose the moment).
    /// </summary>
    public bool Trip { get; init; }

    /// <summary>
    /// For a breaker box: seconds after its power is cut before it comes back by itself, or 0 to stay
    /// off until someone restores it. A switch that buys a few seconds, not a way of turning things off.
    /// </summary>
    public float RestoreSeconds { get; init; }

    /// <summary>
    /// For a recorder: what its prompt says, what it says once done, and what the screen says as it is
    /// done, where they are not about tapes (PRISON's records terminal wipes a file). Null for the usual.
    /// A brake takes its prompt and its message from here too (FREIGHTER's engine telegraph).
    /// </summary>
    public DeviceWords? Says { get; init; }

    /// <summary>For a recorder: the id of a quest item that must be in the player's pocket before it can be worked, or null; and what the prompt says until then.</summary>
    public string? Wants { get; init; }

    /// <inheritdoc cref="Wants"/>
    public string WantsPrompt { get; init; } = string.Empty;

    /// <summary>
    /// For a recorder: ids of objectives that must be done before it can be worked, where the clearance has them; <see cref="WantsPrompt"/> says so
    /// until then (RESCUE: nobody goes up to the gantry without what they came to the courtyard for, since there is no coming back).
    /// </summary>
    public string[] WantsDone { get; init; } = [];

    /// <summary>
    /// For a recorder: the name of a set of them that may be worked in any order, or null; and what the last one left is called and how long
    /// it takes, where that is another job (SURFACE: the last relay takes the QuillWorm, whichever it is).
    /// </summary>
    public string? Set { get; init; }

    /// <inheritdoc cref="Set"/>
    public DeviceWords? LastSays { get; init; }

    /// <inheritdoc cref="Set"/>
    public float LastUseSeconds { get; init; }

    /// <summary>True for a thing the level draws for itself, where the usual box on the wall would be wrong: a doorbell, a loose panel of tiles.</summary>
    public bool Bare { get; init; }

    /// <summary>
    /// True when a mission needs this thing whole. Destroying it is said at once, on screen and as an event,
    /// so an objective that depended on it can fail on the spot rather than leave you locked out.
    /// </summary>
    public bool Needed { get; init; }

    /// <summary>
    /// True for a thing in a steel case that neither a bullet nor a blast breaks: the reader on a gate
    /// that a fight is meant to happen in front of. Without it a stray round, or a guard's grenade,
    /// sealed the gate and failed the mission with the player none the wiser (Gavin, 25 Dec 2026, on
    /// PRISON: "I also often failed the mission randomly ... wasn't clear").
    /// </summary>
    public bool Armoured { get; init; }

    /// <summary>True for a thing only a charge the player plants will break, no bullet, rocket or grenade: the generator the charges are fetched for (QUARRY).</summary>
    public bool ChargeOnly { get; init; }

    /// <summary>
    /// For a key lock: true for a padlock or a bolt on the outside of a door, which a round or a blast
    /// knocks off, and then the door is free. Without it a broken lock seals its door for good. (LAIR's
    /// technicians, R34: "locked in a side room", with the key on someone in that stretch or the lock
    /// shot off.)
    /// </summary>
    public bool ShotOpens { get; init; }
}
