using System.Numerics;

namespace SilverSight.Sim.World;

// The level format: plain records with stable ids and no logic, so the designer and JSON can take them over
// later (BRIEF §7). Plan positions are Vector2 (X, Z) in metres; heights are Y. See ENGINE §3.

/// <summary>What an edge of a room is where no portal opens it.</summary>
public enum EdgeKind
{
    /// <summary>A wall to the room's full height.</summary>
    Wall,
    /// <summary>A low rail: blocks bodies, never rays or sight. The world's edge outdoors.</summary>
    Rail,
}

/// <summary>Fog for a room's surfaces.</summary>
/// <param name="Colour">Fog colour, 0..1 per channel.</param>
/// <param name="Start">Metres from the eye where fog begins.</param>
/// <param name="End">Metres from the eye where everything is fog.</param>
public readonly record struct FogDef(Vector3 Colour, float Start, float End);

/// <summary>The textures a room is drawn with, by name.</summary>
/// <param name="Wall">Wall texture.</param>
/// <param name="Floor">Floor texture.</param>
/// <param name="Ceiling">Ceiling texture; unused under open sky.</param>
public sealed record RoomLook(string Wall, string Floor, string Ceiling);

/// <summary>A convex room (D-50).</summary>
public sealed record RoomDef
{
    /// <summary>Stable name, unique in the level, such as <c>deck.2</c>.</summary>
    public required string Id { get; init; }

    /// <summary>The convex floor outline in plan (X, Z). Either winding; the level sorts it out.</summary>
    public required Vector2[] Outline { get; init; }

    /// <summary>Floor height at <see cref="FloorAnchor"/>.</summary>
    public float FloorY { get; init; }

    /// <summary>Ceiling height; under open sky, the height of the room's walls.</summary>
    public float CeilingY { get; init; } = 3f;

    /// <summary>No ceiling: the sky shows, and nothing stops a jump.</summary>
    public bool OpenSky { get; init; }

    /// <summary>Rise in metres per metre along X and Z, for a ramp. Zero for a flat floor.</summary>
    public Vector2 FloorGradient { get; init; }

    /// <summary>The plan point where the floor is exactly <see cref="FloorY"/>.</summary>
    public Vector2 FloorAnchor { get; init; }

    /// <summary>Textures.</summary>
    public required RoomLook Look { get; init; }

    /// <summary>Edges that are rails instead of walls, by index: edge i runs from outline point i to i+1.</summary>
    public int[] RailEdges { get; init; } = [];

    /// <summary>Per-edge wall texture overrides, by edge index. Missing or null entries use the room's wall.</summary>
    public string?[] EdgeTextures { get; init; } = [];

    /// <summary>Light that reaches everywhere in the room, 0..1 per channel.</summary>
    public Vector3 Ambient { get; init; } = new(0.2f, 0.2f, 0.22f);

    /// <summary>Fog for this room's surfaces.</summary>
    public FogDef Fog { get; init; } = new(new Vector3(0.09f, 0.11f, 0.13f), 6f, 30f);

    /// <summary>Largest cell, in metres, its faces are split into for baked light (D-54).</summary>
    public float LightCell { get; init; } = 1f;

    /// <summary>Metres per texture repeat on its walls, floor and ceiling.</summary>
    public float TextureMetres { get; init; } = 2f;

    /// <summary>
    /// How much the room rings, 0 (dead) to 1 (a tiled hall); negative to have it worked out from the room's
    /// size and what its walls are made of (<see cref="RoomSound.EchoOf"/>).
    /// </summary>
    public float Echo { get; init; } = -1f;

    /// <summary>How loud the hum of machinery is here, 0 to 1. Most rooms have none.</summary>
    public float Hum { get; init; }
}

/// <summary>How a door moves.</summary>
public enum DoorKind
{
    /// <summary>Slides sideways into the wall.</summary>
    Slide,
    /// <summary>Swings on a hinge at the portal's first end.</summary>
    Swing,
    /// <summary>Slides up into the lintel.</summary>
    Lift,
}

/// <summary>A door in a portal. Locks and cards are devices, added in M5.</summary>
/// <param name="Kind">How it moves.</param>
/// <param name="Texture">Texture name for the leaf.</param>
/// <param name="OpenSeconds">Time to open or close fully.</param>
/// <param name="HoldSeconds">Time it stays open before closing by itself; 0 means until used again.</param>
/// <param name="StartsOpen">Open when the level starts.</param>
/// <param name="Locked">
/// Locked when the level starts: Use does nothing until a card reader, a key lock or a switch linked to it
/// unlocks it. Guards carry what they need and pass regardless.
/// </param>
/// <param name="OneWay">Opens for the player only from its portal's room A side: a door with no handle on the other.</param>
/// <param name="Window">
/// Has a vision panel at head height: you and the guards can see through it, and a bullet goes through it,
/// while the door is shut.
/// </param>
public sealed record DoorDef(
    DoorKind Kind, string Texture, float OpenSeconds = 0.7f, float HoldSeconds = 4f, bool StartsOpen = false,
    bool Locked = false, bool OneWay = false, bool Window = false);

/// <summary>An opening between two rooms along a shared stretch of edge.</summary>
public sealed record PortalDef
{
    /// <summary>Stable name.</summary>
    public required string Id { get; init; }

    /// <summary>Id of the room on one side.</summary>
    public required string RoomA { get; init; }

    /// <summary>Id of the room on the other side.</summary>
    public required string RoomB { get; init; }

    /// <summary>One end of the opening in plan.</summary>
    public required Vector2 A { get; init; }

    /// <summary>The other end.</summary>
    public required Vector2 B { get; init; }

    /// <summary>Bottom of the opening. Above a floor it is a ledge or a window sill.</summary>
    public required float SillY { get; init; }

    /// <summary>Top of the opening.</summary>
    public required float HeadY { get; init; }

    /// <summary>The door in it, if any.</summary>
    public DoorDef? Door { get; init; }
}

/// <summary>A box that blocks, can be stood on and stops rays. Axis-aligned for now.</summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">Id of the room that owns it; it should lie inside that room.</param>
/// <param name="Min">Lowest corner.</param>
/// <param name="Max">Highest corner.</param>
/// <param name="Texture">Texture name.</param>
/// <param name="TextureMetres">Metres per texture repeat.</param>
/// <param name="Glass">
/// A pane of glass: it stops bodies, but sight passes through it, and the first bullet to strike it breaks
/// it, after which it is gone.
/// </param>
/// <param name="Explosive">A fuel drum: a bullet or a blast sets it off, and it takes its neighbours with it.</param>
public sealed record PropDef(
    string Id, string Room, Vector3 Min, Vector3 Max, string Texture, float TextureMetres = 1f, bool Glass = false,
    bool Explosive = false);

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
public sealed record ItemDef(string Id, string Room, Vector3 Position, ItemKind Kind, CardLevel Card = CardLevel.None);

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
}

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

    /// <summary>For a plant spot: which gadget goes on it.</summary>
    public ItemKind Plant { get; init; } = ItemKind.Bug;

    /// <summary>For a charge's spot: seconds from planting to the bang. 0 waits for the detonator (the Gadget button).</summary>
    public float FuseSeconds { get; init; } = 6f;

    /// <summary>
    /// True when a mission needs this thing whole. Destroying it is said at once, on screen and as an event,
    /// so an objective that depended on it can fail on the spot rather than leave you locked out.
    /// </summary>
    public bool Needed { get; init; }
}

/// <summary>A named point with a facing: a start point now; guard posts and the rest later.</summary>
/// <param name="Id">Stable name, such as <c>bay.move</c>.</param>
/// <param name="Room">Id of the room it is in.</param>
/// <param name="Position">Where, at floor level.</param>
/// <param name="YawDegrees">Facing; 0 faces −Z, positive turns left.</param>
public sealed record PadDef(string Id, string Room, Vector3 Position, float YawDegrees);

/// <summary>A ladder: a strip on a wall, climbed by pushing into it.</summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">Id of the room you stand in to climb it.</param>
/// <param name="A">One end of the strip in plan, on the room's edge.</param>
/// <param name="B">The other end.</param>
/// <param name="BottomY">Height of its foot.</param>
/// <param name="TopY">Height of its top, usually the sill of the portal above it.</param>
/// <param name="Texture">Texture name.</param>
public sealed record LadderDef(string Id, string Room, Vector2 A, Vector2 B, float BottomY, float TopY, string Texture);

/// <summary>A fixed lamp, baked into the room's light.</summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">Id of the room it hangs in.</param>
/// <param name="Position">Where it hangs.</param>
/// <param name="Colour">Colour at full strength, 0..1 per channel.</param>
/// <param name="Radius">Metres at which its light has faded to nothing.</param>
/// <param name="Breakable">Whether it can be shot out.</param>
public sealed record LampDef(string Id, string Room, Vector3 Position, Vector3 Colour, float Radius, bool Breakable = true);

/// <summary>What sort of guard a figure is.</summary>
public enum GuardKind
{
    /// <summary>A soldier with a rifle.</summary>
    Soldier,
    /// <summary>An officer with a pistol, who calls others.</summary>
    Officer,
}

/// <summary>What makes a figure a guard: someone who walks, notices and reacts.</summary>
/// <param name="Kind">Soldier or officer.</param>
/// <param name="Route">
/// Ids of the pads he walks between, in order, round and round, pausing at each and facing the way the pad
/// does. One pad is a post he stands at. Empty means he stays where he was put.
/// </param>
/// <param name="Dummy">
/// True for a guard who sees and hears nothing: he stands, or walks his route, and reacts to being hit. For
/// the <c>dummy</c> bay.
/// </param>
/// <param name="ChatsWith">Id of another guard he stops to talk to when they meet at a post, or null.</param>
/// <param name="Wave">
/// 1 or 2 for a guard who waits out of sight and comes only when the alarm is raised, in the first or second
/// wave; 0 for one who is on duty from the start.
/// </param>
/// <param name="Carries">A keycard he has on him. It falls where he does, to be picked up.</param>
public sealed record GuardDef(
    GuardKind Kind = GuardKind.Soldier, string[]? Route = null, bool Dummy = false, string? ChatsWith = null, int Wave = 0,
    CardLevel Carries = CardLevel.None);

/// <summary>
/// A character in the level. Without <see cref="Guard"/> it only stands and plays its clip: a target. With
/// it, it is a guard.
/// </summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">Id of the room it stands in.</param>
/// <param name="Position">Where its feet are.</param>
/// <param name="YawDegrees">Facing; 0 faces −Z, positive turns left.</param>
/// <param name="Clip">Name of the pose clip it plays, such as <c>idle</c> or <c>kneel</c>.</param>
/// <param name="Outfit">Name of what it wears, such as <c>guard</c>.</param>
/// <param name="Guard">What kind of guard it is, or null for a posed figure.</param>
public sealed record FigureDef(
    string Id, string Room, Vector3 Position, float YawDegrees, string Clip, string Outfit, GuardDef? Guard = null)
{
    /// <summary>The part it plays if it isn't a guard: a civilian, or a hostage.</summary>
    public FigureRole Role { get; init; }

    /// <summary>For a hostage: the id of the guard holding them, who turns on them if alerted; null if nobody is.</summary>
    public string? Captor { get; init; }

    /// <summary>For a hostage: true to follow the player once freed; false to run for the exit alone.</summary>
    public bool Follows { get; init; } = true;
}

/// <summary>What a wall button does when used. Stand-ins for the test bays until devices arrive (M5).</summary>
public enum ButtonAction
{
    /// <summary>Hurts the player, as if hit from the button's side.</summary>
    Hurt,
    /// <summary>Restores some health.</summary>
    Heal,
    /// <summary>Adds armour.</summary>
    Armour,
    /// <summary>Gives a magazine's worth of ammo for every gun carried.</summary>
    Ammo,
    /// <summary>An alarm button: a guard who reaches it raises the alarm; using it again shuts the alarm off.</summary>
    Alarm,
}

/// <summary>A button on a wall, worked with Use.</summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">Id of the room it is in.</param>
/// <param name="Position">Where its middle is.</param>
/// <param name="Action">What it does.</param>
/// <param name="Texture">Texture name for its face.</param>
public sealed record ButtonDef(string Id, string Room, Vector3 Position, ButtonAction Action, string Texture);

/// <summary>How a moving light moves.</summary>
public enum MovingLightKind
{
    /// <summary>Swings to and fro about its base heading: a searchlight.</summary>
    Sweep,
    /// <summary>Turns all the way round, steadily: an alarm beacon.</summary>
    Spin,
}

/// <summary>A light that moves on the sim clock and is drawn in real time, not baked (D-53).</summary>
public sealed record MovingLightDef
{
    /// <summary>Stable name.</summary>
    public required string Id { get; init; }

    /// <summary>Id of the room it is mounted in.</summary>
    public required string Room { get; init; }

    /// <summary>Where the lamp is.</summary>
    public required Vector3 Position { get; init; }

    /// <summary>How it moves.</summary>
    public MovingLightKind Kind { get; init; } = MovingLightKind.Sweep;

    /// <summary>Colour at full strength, 0..1 per channel.</summary>
    public Vector3 Colour { get; init; } = Vector3.One;

    /// <summary>Metres at which its light has faded to nothing.</summary>
    public float Range { get; init; } = 20f;

    /// <summary>Full width of its cone in degrees.</summary>
    public float ConeDegrees { get; init; } = 30f;

    /// <summary>Heading at the middle of a sweep, or at the start of a spin; 0 faces −Z, positive turns left.</summary>
    public float YawDegrees { get; init; }

    /// <summary>Tilt; negative points down.</summary>
    public float PitchDegrees { get; init; } = -30f;

    /// <summary>Full width of a sweep in degrees. Unused by a spin.</summary>
    public float SweepDegrees { get; init; } = 90f;

    /// <summary>Seconds for one sweep there and back, or one full turn.</summary>
    public float PeriodSeconds { get; init; } = 8f;

    /// <summary>True for an alarm beacon: it shines only while the alarm is on.</summary>
    public bool OnAlarm { get; init; }

    /// <summary>
    /// True for a spotlight: being caught in its beam gives you away to every guard who can see you, its
    /// lamp can be shot out, and a breaker box linked to it cuts its power.
    /// </summary>
    public bool Spotlight { get; init; }
}

/// <summary>What lies beyond the level's edge outdoors.</summary>
/// <param name="Zenith">Sky colour overhead, 0..1 per channel.</param>
/// <param name="Horizon">Sky colour at the horizon. Outdoor fog should match it.</param>
/// <param name="SeaLevel">Height of the sea.</param>
/// <param name="SeaTexture">Texture name for the sea.</param>
/// <param name="SkyTexture">Texture name for the clouds: a brightness map the sky colours show through.</param>
public sealed record SkyDef(Vector3 Zenith, Vector3 Horizon, float SeaLevel, string SeaTexture, string SkyTexture);

/// <summary>A whole level as data.</summary>
public sealed record LevelDef
{
    /// <summary>Sky and sea, drawn whenever an open-sky room is in view.</summary>
    public SkyDef Sky { get; init; } = new(new Vector3(0.3f, 0.36f, 0.45f), new Vector3(0.62f, 0.66f, 0.7f), -18f, "sea", "sky");

    /// <summary>Stable name.</summary>
    public required string Id { get; init; }

    /// <summary>Rooms.</summary>
    public required IReadOnlyList<RoomDef> Rooms { get; init; }

    /// <summary>Portals.</summary>
    public required IReadOnlyList<PortalDef> Portals { get; init; }

    /// <summary>Props.</summary>
    public IReadOnlyList<PropDef> Props { get; init; } = [];

    /// <summary>Pads.</summary>
    public IReadOnlyList<PadDef> Pads { get; init; } = [];

    /// <summary>Ladders.</summary>
    public IReadOnlyList<LadderDef> Ladders { get; init; } = [];

    /// <summary>Lamps.</summary>
    public IReadOnlyList<LampDef> Lamps { get; init; } = [];

    /// <summary>Searchlights and beacons.</summary>
    public IReadOnlyList<MovingLightDef> MovingLights { get; init; } = [];

    /// <summary>Posed characters.</summary>
    public IReadOnlyList<FigureDef> Figures { get; init; } = [];

    /// <summary>Wall buttons.</summary>
    public IReadOnlyList<ButtonDef> Buttons { get; init; } = [];

    /// <summary>Devices: readers, locks, cameras, microphones, breaker boxes.</summary>
    public IReadOnlyList<DeviceDef> Devices { get; init; } = [];

    /// <summary>Things to pick up: cards, keys, the decoder, the jammer.</summary>
    public IReadOnlyList<ItemDef> Items { get; init; } = [];

    /// <summary>Laser beams.</summary>
    public IReadOnlyList<LaserDef> Lasers { get; init; } = [];

    /// <summary>What there is to do here, or null for a level that is only a place.</summary>
    public MissionDef? Mission { get; init; }
}
