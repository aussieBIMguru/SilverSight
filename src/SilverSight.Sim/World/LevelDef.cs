using System.Numerics;

namespace SilverSight.Sim.World;

// The level format: plain records with stable ids and no logic, so they can be written to a file and read
// back (LevelJson). Plan positions are Vector2 (X, Z) in metres; heights are Y. See ENGINE §3.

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

    /// <summary>
    /// The largest piece the scenery listed under this room is cut into for its light, in metres; 0 for the
    /// same as <see cref="LightCell"/>. Large, for a city no lamp reaches (STREETS): cut as fine as a
    /// floor, a street of houses is a third of a million triangles.
    /// </summary>
    public float SceneryCell { get; init; }

    /// <summary>
    /// True where the scenery listed under this room is its own fittings, all inside its walls: it is drawn only with the room. Otherwise
    /// scenery is drawn whenever the sky is in view, wherever it is listed (MANSION: its park paid for every picture in the house).
    /// </summary>
    public bool SceneryInside { get; init; }

    /// <summary>
    /// The height of the water standing in the room, or null if it is dry (R64). Deep enough, it is swum in. Above the ceiling, the room is
    /// flooded to the top; lower than the next room's, it holds a pocket of air. Not a tide (<see cref="TideDef"/>), which is only waded.
    /// </summary>
    public float? WaterY { get; init; }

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

    /// <summary>How tall this room's rails are, in metres: a deck rail by default, a camp's wire fence if taller.</summary>
    public float RailHeight { get; init; } = 1.1f;

    /// <summary>Texture name for this room's rails.</summary>
    public string RailTexture { get; init; } = "railing";

    /// <summary>
    /// Metres one repeat of the rail's texture covers. Null fits one to the rail's height, as a handrail or a wire fence is painted to be;
    /// a house front standing in for a rail gives its storey, or one window is stretched over the whole house.
    /// </summary>
    public float? RailMetres { get; init; }

    /// <summary>True for a floor thin enough that feet on it are heard in the room beneath, as a carriage roof is.</summary>
    public bool HeardBelow { get; init; }

    /// <summary>
    /// True for a walled place under the sky that can be looked down into from higher ground: a courtyard
    /// seen from a roof. It is drawn whenever the outdoors is in view, as a railed deck is, since no
    /// opening leads the eye into it. Without it the yard is a hole with the sky's ground showing through.
    /// </summary>
    public bool SeenFromAbove { get; init; }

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
    /// Which way and how fast the room's floor runs, in metres a second along X and Z: for a floor that is
    /// water (a river bed, a fall, a harbour). Only looked at: it carries nobody. Zero for a floor that
    /// stays put. Whatever else in the room wears the floor's texture runs with it.
    /// </summary>
    public Vector2 FloorFlow { get; init; }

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
/// unlocks it. Guards carry what they need and pass regardless. It is locked from the side its reader
/// or key lock is on: from the other side it opens by hand, so nobody is shut in.
/// </param>
/// <param name="OneWay">Opens for the player only from its portal's room A side: a door with no handle on the other.</param>
/// <param name="Window">
/// Has a vision panel at head height: you and the guards can see through it, and a bullet goes through it,
/// while the door is shut.
/// </param>
public sealed record DoorDef(
    DoorKind Kind, string Texture, float OpenSeconds = 0.7f, float HoldSeconds = 4f, bool StartsOpen = false,
    bool Locked = false, bool OneWay = false, bool Window = false)
{
    /// <summary>
    /// True for a door that shuts and is barred the moment the alarm first rings (TOWER's lifts: Gavin's
    /// review, 25 Dec 2026, "the lifts do nothing at the trip"). One standing open shuts; none opens again.
    /// A door with the player in the dead-end room behind it is left alone, so nobody is shut in.
    /// </summary>
    public bool ShutsOnAlarm { get; init; }

    /// <summary>
    /// True for one that passes for the wall it is in: while it is locked, Use finds nothing there. "LOCKED" said of a stretch of wall
    /// gave away both FORTRESS's hidden panel and UNDERWORKS' (the review of R55).
    /// </summary>
    public bool Secret { get; init; }

    /// <summary>With <see cref="OneWay"/>: what the screen says to somebody who tries it from the wrong side, in capitals.</summary>
    public string WrongSide { get; init; } = "NO HANDLE THIS SIDE";

    /// <summary>With <see cref="OneWay"/>: what the screen says when the player first opens it from its near side, after which it opens from both (FACTORY). Null for a door that locks again behind them.</summary>
    public string? OffTheLatch { get; init; }

    /// <summary>With <see cref="Window"/>, true for a cell door with a slot at its foot (RESCUE): boots are seen through it, and a box goes under. Eyes and rounds pass it as they pass the window.</summary>
    public bool Slot { get; init; }
}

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

    /// <summary>
    /// True for a wire fence or a grille across the opening: it is seen through, shot through and heard
    /// through, and nobody walks through it. Each room draws it in its own rail texture, to its rail height.
    /// </summary>
    public bool Fence { get; init; }

    /// <summary>With <see cref="Fence"/>: nothing is drawn there. For a window with its own pane of glass, which nobody climbs out of (R40).</summary>
    public bool FenceUnseen { get; init; }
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
/// <param name="Scenery">
/// Something to look at that nobody can get to: a boat on the water beyond a rail, a rig's leg in the sea.
/// It may lie outside its room, which only says when it is drawn.
/// </param>
/// <param name="Breaks">
/// For a crate: how many bullets it takes before it bursts, with a small bang. 0 for a thing that never
/// breaks: a steel box, a desk. A blast breaks it at once.
/// </param>
/// <param name="YawDegrees">
/// How far the box is turned about its own upright middle; positive turns left, as a figure's facing
/// does. <paramref name="Min"/> and <paramref name="Max"/> are the box before it is turned (see <see cref="PropShape"/>).
/// </param>
/// <param name="Passing">
/// For scenery beside a level that is meant to be moving (a train): it slides past at the level's
/// <see cref="LevelDef.Passing"/> speed and comes round again. Only looked at; nothing in the sim knows of it.
/// </param>
public sealed record PropDef(
    string Id, string Room, Vector3 Min, Vector3 Max, string Texture, float TextureMetres = 1f, bool Glass = false,
    bool Explosive = false, bool Scenery = false, int Breaks = 0, float YawDegrees = 0f, bool Passing = false)
{
    /// <summary>
    /// True for glass that is glass to the player only (TRIAL): it is drawn as glass, nobody in the level sees
    /// through it, and neither a round nor a blast gets through or breaks it.
    /// </summary>
    public bool OneWay { get; init; }

    /// <summary>True for scenery the sim turns about its foot (a range's boards): no ray meets it where the level put it, as whatever turns it looks for hits where it is.</summary>
    public bool Swung { get; init; }

    /// <summary>True for something only looked at that the player can get to (FACTORY's loads and presses): bodies, rounds and looks all pass through it.</summary>
    public bool Ghost { get; init; }

    /// <summary>True for something low that the player may step on and nobody else does: a conveyor. Everybody else walks round it.</summary>
    public bool KeepOff { get; init; }

    /// <summary>
    /// The name of a model drawn in its place (<see cref="PropModels"/>), its foot at the middle of the box's; null to draw the box. To
    /// everything but the eye it is still the box.
    /// </summary>
    public string? Model { get; init; }
}

/// <summary>The models a prop may be drawn as (<see cref="PropDef.Model"/>). What each looks like is the game's.</summary>
public static class PropModels
{
    /// <summary>One of the Meridian's transports, parked: nose to −Z, wheels on its foot, 44 m long.</summary>
    public const string Transport = "transport";

    /// <summary>The top of a missile, <see cref="MissileHigh"/> from its foot to its tip.</summary>
    public const string MissileTop = "missile_top";

    /// <summary>Nothing at all: a box that only stops things, inside something drawn by another.</summary>
    public const string Unseen = "unseen";

    /// <summary>How tall <see cref="MissileTop"/> is, in metres.</summary>
    public const float MissileHigh = 12f;

    /// <summary>All of them.</summary>
    public static IReadOnlyList<string> All { get; } = [Transport, MissileTop, Unseen];
}

/// <summary>
/// How the land goes by a level that stands still and is meant to be moving. Passing scenery and the ground
/// itself slide along X at this speed; a thing that goes off one end of the stretch comes on at the other.
/// </summary>
/// <param name="Speed">Metres a second along +X: positive for a level travelling towards −X.</param>
/// <param name="From">The X where passing things come on.</param>
/// <param name="Span">How long the stretch is before they come round again, in metres.</param>
public sealed record PassingDef(float Speed, float From, float Span)
{
    /// <summary>
    /// Where along the stretch each overhead bar starts (a signal gantry over a railway line). A bar that
    /// passes someone standing taller than <see cref="BarClearY"/> strikes them: on a roof, get down.
    /// </summary>
    public float[] Bars { get; init; } = [];

    /// <summary>The height of the underside of the bars.</summary>
    public float BarClearY { get; init; }

    /// <summary>What a bar does to someone it strikes.</summary>
    public float BarDamage { get; init; } = 40f;

    /// <summary>
    /// The light passing scenery is drawn in, as a colour that multiplies its texture; null for the
    /// usual, a night sky's dim blue. (LAIR's crater is lit red from the lake under it.)
    /// </summary>
    public Vector3? Light { get; init; }

    /// <summary>Where something that is passing is now, given how far the land has travelled.</summary>
    public float Where(float startX, double travelled)
    {
        float along = (float)((startX - From + travelled) % Span);
        return From + (along < 0f ? along + Span : along);
    }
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
public sealed record LadderDef(string Id, string Room, Vector2 A, Vector2 B, float BottomY, float TopY, string Texture)
{
    /// <summary>How fast it is climbed, as a share of the usual: a wet chain is slower than rungs (CARRIER).</summary>
    public float Speed { get; init; } = 1f;

    /// <summary>True for one the player can't step or jump off part-way: it is held on to until the foot or the top of it.</summary>
    public bool Holds { get; init; }
}

/// <summary>A place to sit: the player can take it if nobody is in it.</summary>
/// <param name="Id">Stable id.</param>
/// <param name="Room">The room it is in.</param>
/// <param name="Position">Where someone sat in it is, at floor height.</param>
/// <param name="YawDegrees">The way they face.</param>
public sealed record SeatDef(string Id, string Room, Vector3 Position, float YawDegrees)
{
    /// <summary>
    /// The name of something the player is given for sitting here a moment, or null: a word passed by
    /// whoever is in the next seat (VIENNA's church). It is carried as a quest item and given once.
    /// </summary>
    public string? Gives { get; init; }

    /// <summary>Seconds sat here before <see cref="Gives"/> is handed over. A first guess.</summary>
    public float GivesSeconds { get; init; } = 2.5f;

    /// <summary>The id of an objective that has to be done before those seconds begin to count, or null: nobody breaks in on music that isn't playing (RETREAT).</summary>
    public string? GivesAfter { get; init; }

    /// <summary>What the screen says as it is handed over; empty for the plain words.</summary>
    public string GivesMessage { get; init; } = string.Empty;
}

/// <summary>A fixed lamp, baked into the room's light.</summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">Id of the room it hangs in.</param>
/// <param name="Position">Where it hangs.</param>
/// <param name="Colour">Colour at full strength, 0..1 per channel.</param>
/// <param name="Radius">Metres at which its light has faded to nothing.</param>
/// <param name="Breakable">Whether it can be shot out.</param>
public sealed record LampDef(string Id, string Room, Vector3 Position, Vector3 Colour, float Radius, bool Breakable = true)
{
    /// <summary>
    /// True for a light with no ceiling fitting drawn at it: the glow of a brazier, a table lamp, a
    /// lantern. The level draws what it shines from. Without this a lamp at head height showed a ceiling
    /// panel hanging in mid-air.
    /// </summary>
    public bool Bare { get; init; }
}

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
/// <param name="Hidden">
/// For a guard in a wave: true if he is nowhere at all until his wave is sent, and then appears where the
/// level put him, which should be a dead end out of the way. False leaves him standing there in plain view
/// from the start, as the first rig's barracks did.
/// </param>
/// <param name="Asleep">True for a man asleep where he was put: he lies still and senses nothing until something wakes him.</param>
public sealed record GuardDef(
    GuardKind Kind = GuardKind.Soldier, string[]? Route = null, bool Dummy = false, string? ChatsWith = null, int Wave = 0,
    CardLevel Carries = CardLevel.None, bool Hidden = false, bool Asleep = false)
{
    /// <summary>
    /// The id of the gun he carries, or null for what the level arms his kind with
    /// (<see cref="LevelDef.SoldierGun"/>, <see cref="LevelDef.OfficerGun"/>). His kind still says how he
    /// fights: a soldier in bursts, an officer a shot at a time.
    /// </summary>
    public string? Gun { get; init; }

    /// <summary>
    /// True for a man sat down where he was put, which should be on a seat, facing the way he sits. He
    /// sees and hears as usual, and gets to his feet in front of the seat the moment anything troubles him.
    /// </summary>
    public bool Seated { get; init; }

    /// <summary>
    /// True for a man going through a crowd looking for someone (TRAIN's searchers, berth by berth).
    /// Where the player passes for one of that crowd (<see cref="MissionDef.PassengerCover"/>), he looks
    /// hard at anyone on their feet near him and is satisfied by anyone sat down: so taking a seat as
    /// he comes through is the answer, and walking past him is not.
    /// </summary>
    public bool ChecksFaces { get; init; }

    /// <summary>
    /// Carries a torch: a cone of light in front of him as wide and as long as he sees clearly, so where
    /// it falls is where he will see you (ARCHIVE; Gavin: "guards and torch extents will be needed so you
    /// know when/where they will see you"). It lights whoever stands in it, as any light does.
    /// </summary>
    public bool Torch { get; init; }

    /// <summary>
    /// True for a man on show (CHAMBERS' stage): he walks his round and minds nothing else until the sim ends the
    /// show (<see cref="StandoffDef"/>), and from then on he is a guard like any other, with night vision on.
    /// </summary>
    public bool Performs { get; init; }

    /// <summary>Set for a man in a nest: a marksman or a spotter, who watches a long way out from where he was put.</summary>
    public NestDef? Nest { get; init; }

    /// <summary>The easiest clearance he is there on, by name (SIEGE): "agent" for all three, "secret", or "covert". On an easier one he is not in the level at all.</summary>
    public string From { get; init; } = "agent";

    /// <summary>What his health is multiplied by, on top of the clearance's own scale: plates and a visor (SIEGE's elite).</summary>
    public float Health { get; init; } = 1f;

    /// <summary>What his chance to hit is multiplied by, on top of the level's and the clearance's own: a man firing into a blizzard (ESCAPE's walls). Below 1, his misses miss even with the muzzle against you.</summary>
    public float Aim { get; init; } = 1f;

    /// <summary>
    /// True for a man held back for a wave (<see cref="Wave"/>) who is only on his rounds when he comes (CARRIER's patrol): he finds the
    /// fallen, holds and searches as anybody does. Without it a late wave is taken for men storming a house, who step over them.
    /// </summary>
    public bool OnRounds { get; init; }

    /// <summary>
    /// True for somebody stood behind a searchlight (CARRIER's lookout): their eyes are no good for the dark beside it, so they see the
    /// player only where there is light on them. Then the light is the one thing to wait for.
    /// </summary>
    public bool Dazzled { get; init; }

    /// <summary>
    /// True for a man who only watches (TRIAL's Pemberton): unarmed and without a word, he walks his round and goes to
    /// see what a noise was, and seeing the player is told to whoever set the test (<see cref="WatchedDef"/>) and to
    /// nobody else. He looks for them only while the test is on.
    /// </summary>
    public bool Watcher { get; init; }

    /// <summary>True for one who carries a sword as well as his gun, and comes for whoever gets close (R62; Guards.Sword.cs).</summary>
    public bool Sword { get; init; }

    /// <summary>True for a man who never puts his hands up, however he is caught.</summary>
    public bool NeverYields { get; init; }

    /// <summary>
    /// For somebody green (COMMAND's recruits): once the player has put down so many of the others in the same room, he throws his gun down and
    /// puts his hands up, for good. 0 for a man who doesn't.
    /// </summary>
    public int YieldsAfter { get; init; }

    /// <summary>Seconds it takes him, the first time he fights and no other, to believe it and get his gun up, on top of what it takes anybody (COMMAND's class).</summary>
    public float StartledSeconds { get; init; }

    /// <summary>
    /// Seconds of knowing the player is there after which he breaks off and runs for an alarm button, soldier or not (RESCUE): the time there is to
    /// stop him, and the time he is running. One man goes at a time; if he is stopped, the next. Null for a man who stays and fights.
    /// </summary>
    public float? RunsForAlarmAfter { get; init; }

    /// <summary>
    /// True for a man with no gun (CARRIER's sailors): he sees and hears as anyone does, and all he can do about the player is run for an alarm
    /// (<see cref="RunsForAlarmAfter"/>). Once it rings he keeps down where he is.
    /// </summary>
    public bool Unarmed { get; init; }

    /// <summary>True for a man with night vision on from the start (FORTRESS): the dark hides nobody from him.</summary>
    public bool NightEyes { get; init; }

    /// <summary>
    /// For a man told to hold a building (STREETS): a shot, blast or shout further off than this many metres
    /// is somebody else's business, and he stays where he is. 0 for no limit.
    /// </summary>
    public float AnswersWithin { get; init; }

    /// <summary>True for one of those who still answers anything on his own floor as anyone would, however far along it: the limit is for the floors below.</summary>
    public bool AnswersOwnFloor { get; init; }
}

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

    /// <summary>For a hostage: their name on screen and how they go to safety while the player goes on (R41); null for the plain rules.</summary>
    public HeldDef? Held { get; init; }

    /// <summary>
    /// For a civilian with somewhere to be: ids of pads they walk between in turn while nothing frightens
    /// them, standing a while at each. A waiter between the kitchen and the buffet. Empty stays put.
    /// </summary>
    public string[] Round { get; init; } = [];

    /// <summary>True for a bystander whom neither guns nor shots frighten: they go on standing as they were (Quill, R46).</summary>
    public bool Steady { get; init; }

    /// <summary>True for a bystander whom it is no harm to knock out, because the job is done at their elbow (BARRACKS' clerk, TRAIN's guard). To shoot them still is.</summary>
    public bool MayBeStunned { get; init; }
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
    /// <summary>Turns a course's beams on the men in them (<see cref="CourseRescueDef"/>).</summary>
    Beams,
    /// <summary>One of the switches of a hack (<see cref="HackDef"/>).</summary>
    Switch,
    /// <summary>Switches on a course's mounted guns (<see cref="GunneryDef"/>).</summary>
    Guns,
    /// <summary>For a test bay: springs the level's next breach (<see cref="BreachDef"/>), with new glass in its windows.</summary>
    Breach,
}

/// <summary>A button on a wall, worked with Use.</summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">Id of the room it is in.</param>
/// <param name="Position">Where its middle is.</param>
/// <param name="Action">What it does.</param>
/// <param name="Texture">Texture name for its face.</param>
public sealed record ButtonDef(string Id, string Room, Vector3 Position, ButtonAction Action, string Texture)
{
    /// <summary>What the screen says it would do, in capitals, while it would do something; empty says nothing.</summary>
    public string Prompt { get; init; } = string.Empty;
}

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
public sealed record SkyDef(Vector3 Zenith, Vector3 Horizon, float SeaLevel, string SeaTexture, string SkyTexture)
{
    /// <summary>Which way and how fast the sea runs, in metres a second along X and Z. Zero for a sea that lies still.</summary>
    public Vector2 SeaFlow { get; init; }

    /// <summary>
    /// The light on the sea, as a colour its texture is multiplied by: white leaves it as painted, which
    /// is too bright for a night with no moon.
    /// </summary>
    public Vector3 SeaTint { get; init; } = Vector3.One;

    /// <summary>How the sea leans and lifts as seen from a ship that rolls in it, or null for a sea that lies level (<see cref="SeaSwayDef"/>).</summary>
    public SeaSwayDef? SeaSway { get; init; }

    /// <summary>The colour of an aurora's curtains across the north of the sky, at their brightest, 0..1 per channel; or null for none (SURFACE, R56).</summary>
    public Vector3? Aurora { get; init; }

    /// <summary>The texture of a range of mountains all the way round the horizon, further off than anybody can go; or null for none (FACTORY, R67).</summary>
    public string? Ridge { get; init; }
}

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

    /// <summary>Flat faces at any angle, only looked at (<see cref="PanelDef"/>).</summary>
    public IReadOnlyList<PanelDef> Panels { get; init; } = [];

    /// <summary>Pads.</summary>
    public IReadOnlyList<PadDef> Pads { get; init; } = [];

    /// <summary>Ladders.</summary>
    public IReadOnlyList<LadderDef> Ladders { get; init; } = [];

    /// <summary>
    /// True where a round that leaves the rooms (out of a window, over a parapet) is gone and hits
    /// nobody beyond. Nobody out there can see in by that way either, so without this the player could
    /// shoot men in the street from a window and never be answered. A first step: it may be right for
    /// every level, and is on only where it was found.
    /// </summary>
    public bool RoundsLeave { get; init; }

    /// <summary>
    /// Whether, in a room with more in it than a way can be found round (<see cref="RoutePlanner.MaxBlockers"/>), what would stop a body is
    /// counted before what is only looked at (SURFACE). Better everywhere, but it changes how men come at the player, and the missions before
    /// it were balanced without it: on only where it is asked for.
    /// </summary>
    public bool WaysRoundSolidFirst { get; init; }

    /// <summary>Places to sit.</summary>
    public IReadOnlyList<SeatDef> Seats { get; init; } = [];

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

    /// <summary>A live picture in a level with no mission to have one: the news at the end of Act Two (R59).</summary>
    public LiveFeedDef? Film { get; init; }

    /// <summary>The live picture on this level's screens, whoever has it; null for none.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public LiveFeedDef? Feed => Mission?.Feed ?? Film;

    /// <summary>How the land goes by, for a level meant to be moving; null for one that stands still.</summary>
    public PassingDef? Passing { get; init; }

    /// <summary>True for a level where a long drop does no harm, whatever <see cref="Player.PlayerTuning.SafeDropMetres"/> says.</summary>
    public bool NoFallDamage { get; init; }

    /// <summary>The furthest any guard can make somebody out through what hangs in the air, in metres, whatever his eyes are good for (QUARRY's dust); 0 for clear air.</summary>
    public float HazeMetres { get; init; }

    /// <summary>The attack a level is held against, wave by wave; null for a level nobody storms.</summary>
    public SiegeDef? Siege { get; init; }

    /// <summary>The storm over the level: lightning on a rhythm and thunder that hides a shot; null for a quiet sky.</summary>
    public StormDef? Storm { get; init; }

    /// <summary>The blizzard over the level: whiteouts on a rhythm in which nobody sees far; null for clear air.</summary>
    public BlizzardDef? Blizzard { get; init; }
    /// <summary>A tide that comes in over part of the level; null for one that stays dry.</summary>
    public TideDef? Tide { get; init; }

    /// <summary>Places where mist stands: spray at the foot of falling water, over a rapid. Only looked at.</summary>
    public IReadOnlyList<MistDef> Mists { get; init; } = [];

    /// <summary>Traps the player can set (<see cref="TrapDef"/>). Empty for none.</summary>
    public IReadOnlyList<TrapDef> Traps { get; init; } = [];

    /// <summary>Something heavy that goes over the level on a rhythm (a train on a viaduct); null for none.</summary>
    public OverheadDef? Overhead { get; init; }

    /// <summary>A car that runs a line through the level on a clock and kills whoever is in its way; null for none.</summary>
    public RailCarDef? RailCar { get; init; }

    /// <summary>Helicopters that bring men (QUARRY). Empty for none.</summary>
    public IReadOnlyList<HelicopterDef> Helicopters { get; init; } = [];

    /// <summary>Dogs on a lead with a guard, who track (MANSION). Empty for none.</summary>
    public IReadOnlyList<DogDef> Dogs { get; init; } = [];

    /// <summary>Lines that trains run on without stopping (SUBWAY). Empty for none.</summary>
    public IReadOnlyList<TrainDef> Trains { get; init; } = [];

    /// <summary>Rails that give a shock (SUBWAY). Empty for none.</summary>
    public IReadOnlyList<LiveRailDef> LiveRails { get; init; } = [];

    /// <summary>Wires with tins on them, which rattle when somebody walks through (SUBWAY). Empty for none.</summary>
    public IReadOnlyList<WireDef> Wires { get; init; } = [];

    /// <summary>Floors that kill whoever stands on them; null for none.</summary>
    public DeadlyFloorDef? DeadlyFloors { get; init; }

    /// <summary>Someone the attackers come for who is not the player (<see cref="SnatchDef"/>); null for nobody.</summary>
    public SnatchDef? Snatch { get; init; }

    /// <summary>Things that move once: a car that drives up, a load that falls (<see cref="MoverDef"/>). Empty for none.</summary>
    public IReadOnlyList<MoverDef> Movers { get; init; } = [];

    /// <summary>Its conveyors, and the machines over them (FACTORY); null for none.</summary>
    public BeltsDef? Belts { get; init; }

    /// <summary>Props that are speedboats (<see cref="SpeedboatDef"/>). Empty for none.</summary>
    public IReadOnlyList<SpeedboatDef> Speedboats { get; init; } = [];

    /// <summary>Props that are snowmobiles (<see cref="SnowmobileDef"/>). Empty for none.</summary>
    public IReadOnlyList<SnowmobileDef> Snowmobiles { get; init; } = [];

    /// <summary>Snowmobiles with men on them who fight from them (<see cref="SledDef"/>). Empty for none.</summary>
    public IReadOnlyList<SledDef> Sleds { get; init; } = [];

    /// <summary>
    /// The id of the gun this level's soldiers carry, and its officers: the rifle and the small pistol
    /// unless a level says otherwise (R35: the Krieg indoors and in town, the Opus Magnum for the officers
    /// of the last garrisons). One man can differ (<see cref="GuardDef.Gun"/>).
    /// </summary>
    public string SoldierGun { get; init; } = "kolt_varga_74";

    /// <inheritdoc cref="SoldierGun"/>
    public string OfficerGun { get; init; } = "wren9";

    /// <summary>This level with its soldiers, its officers or both carrying another gun.</summary>
    public LevelDef Armed(string? soldiers = null, string? officers = null) =>
        this with { SoldierGun = soldiers ?? SoldierGun, OfficerGun = officers ?? OfficerGun };
}

/// <summary>
/// A place held against waves of attackers on a clock (SAFEHOUSE). Wave <c>i</c> (from 0) is every guard
/// whose <see cref="GuardDef.Wave"/> is <see cref="FirstWave"/> + i: they wait out of sight until its
/// time, then come for the player wherever they are. It is over a while after the last wave sets out,
/// or sooner if every attacker is down.
/// </summary>
public sealed record SiegeDef
{
    /// <summary>The <see cref="GuardDef.Wave"/> number of the first siege wave: above the two an alarm brings.</summary>
    public const int FirstWave = 3;

    /// <summary>When each wave sets out, in seconds from the start of the level.</summary>
    public required float[] WaveSeconds { get; init; }

    /// <summary>What the player is told as each wave sets out; a missing or empty entry says nothing.</summary>
    public string[] Calls { get; init; } = [];

    /// <summary>What the player is told a few seconds before each wave sets out: where it is coming from.</summary>
    public string[] Warnings { get; init; } = [];

    /// <summary>
    /// Ids of rooms that are not the place being held: the street outside, the way out. While the player
    /// stands in one the siege's clock does not run, so the place cannot be held from outside it.
    /// </summary>
    public string[] Away { get; init; } = [];

    /// <summary>Seconds after the last wave sets out at which the siege is over, whoever is still standing.</summary>
    public float OverSeconds { get; init; } = 60f;

    /// <summary>The floors to be held: each a name and the rooms an attacker must not be left standing in.</summary>
    public SiegeFloor[] Floors { get; init; } = [];

    /// <summary>
    /// The <see cref="GuardDef.Wave"/> number of the men left behind: nowhere until the siege is over, then
    /// each appears where the level put him and stands there, on the way out. One appears only while the
    /// player cannot see the place and is at least <see cref="LateClearMetres"/> from it.
    /// </summary>
    public const int LateWave = 20;

    /// <summary>How far the player must be from a man left behind for him to appear, in metres. A first guess.</summary>
    public float LateClearMetres { get; init; } = 7f;

    /// <summary>What the player is told when the first of the men left behind appears; empty says nothing.</summary>
    public string LateCall { get; init; } = "";

    /// <summary>What the player is told on stepping into one of the <see cref="Away"/> rooms while the siege runs.</summary>
    public string AwayMessage { get; init; } = "THE HOUSE IS NOT HELD FROM OUT HERE";

    /// <summary>
    /// Seconds a wave must have been out before the next may be brought forward because it is all but
    /// down; 0 for the usual (<c>GameSim.EarlyAfterSeconds</c>).
    /// </summary>
    public float EarlyAfterSeconds { get; init; }

    /// <summary>Seconds before a wave sets out at which the player is warned of it; 0 for the usual (<c>GameSim.WaveWarningSeconds</c>).</summary>
    public float WarningSeconds { get; init; }

    /// <summary>
    /// How many of the attackers so far may still be on their feet for the next wave to be brought
    /// forward; 0 for the usual (<c>GameSim.NearlyDownMen</c>). Two, where they come in pairs close together.
    /// </summary>
    public int EarlyWhenUp { get; init; }

    /// <summary>
    /// What the top of the screen calls each wave while it is the next to come, with the seconds until
    /// it does: "WAVE 2 OF 6". Several entries may share a name (pairs that come one after another as
    /// one wave). Empty to show no count (SAFEHOUSE).
    /// </summary>
    public string[] Counts { get; init; } = [];

    /// <summary>With <see cref="Counts"/>: what the screen says once the last has come, with the seconds until they give up.</summary>
    public string LastCount { get; init; } = "LAST WAVE";
}

/// <summary>One floor of a place under siege.</summary>
/// <param name="Name">What it is called when it is lost: "THE FIRST FLOOR".</param>
/// <param name="Rooms">Ids of the rooms at its heart.</param>
public sealed record SiegeFloor(string Name, string[] Rooms)
{
    /// <summary>
    /// Seconds an attacker may stand in it before it is lost; 0 for the usual. Short, for a place nobody
    /// of theirs is to get into at all (WORKSHOP's arch).
    /// </summary>
    public float LostSeconds { get; init; }

    /// <summary>
    /// True for ground that is lost even while the player is on its floor: a place that is all one floor,
    /// where "you are there fighting for it" would mean it could never be lost.
    /// </summary>
    public bool EvenWithPlayer { get; init; }

    /// <summary>What the screen says when it is lost, where "<see cref="Name"/> IS LOST" will not do; empty for that.</summary>
    public string LostMessage { get; init; } = string.Empty;
}
