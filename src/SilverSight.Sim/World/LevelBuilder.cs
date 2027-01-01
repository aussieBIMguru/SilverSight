using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Writes a level in C#: rooms as boxes or outlines, joined with <see cref="Link"/> and <see cref="Doorway"/>,
/// which work out the portals. Every level in the game is written with it.
/// </summary>
public sealed partial class LevelBuilder
{
    /// <summary>Edge index of a box room's north side (lowest Z).</summary>
    public const int North = 0;

    /// <summary>Edge index of a box room's east side (highest X).</summary>
    public const int East = 1;

    /// <summary>Edge index of a box room's south side (highest Z).</summary>
    public const int South = 2;

    /// <summary>Edge index of a box room's west side (lowest X).</summary>
    public const int West = 3;

    /// <summary>Shortest shared stretch of edge worth a portal, in metres.</summary>
    private const float MinOverlap = 0.05f;

    /// <summary>Widest gap between two rooms that a doorway will bridge, in metres.</summary>
    private const float MaxWallThickness = 1.5f;

    private readonly string _id;
    private readonly Dictionary<string, RoomDef> _rooms = new(StringComparer.Ordinal);
    private readonly List<string> _roomOrder = [];
    private readonly List<PortalDef> _portals = [];
    private readonly List<PropDef> _props = [];
    private readonly List<PanelDef> _panels = [];
    private readonly List<PadDef> _pads = [];
    private readonly List<LadderDef> _ladders = [];
    private readonly List<SeatDef> _seats = [];
    private readonly List<LampDef> _lamps = [];
    private readonly List<MovingLightDef> _movingLights = [];
    private readonly List<FigureDef> _figures = [];
    private readonly List<ButtonDef> _buttons = [];
    private readonly List<string> _problems = [];

    /// <summary>Starts a level.</summary>
    public LevelBuilder(string id) => _id = id;

    /// <summary>Things the builder was asked for and couldn't do, such as linking rooms that don't touch.</summary>
    public IReadOnlyList<string> Problems => _problems;

    /// <summary>Adds a room and returns its id.</summary>
    public string Room(RoomDef room)
    {
        if (_rooms.TryAdd(room.Id, room))
        {
            _roomOrder.Add(room.Id);
        }
        else
        {
            _problems.Add($"Room '{room.Id}' was added twice.");
        }

        return room.Id;
    }

    /// <summary>
    /// Adds a rectangular room and returns its id. Its edges are <see cref="North"/>, <see cref="East"/>,
    /// <see cref="South"/>, <see cref="West"/>.
    /// </summary>
    /// <param name="change">Optional tweak, such as <c>r => r with { OpenSky = true }</c>.</param>
    public string Box(
        string id, float x0, float z0, float x1, float z1, float floorY, float ceilingY, RoomLook look,
        Func<RoomDef, RoomDef>? change = null)
    {
        RoomDef room = new()
        {
            Id = id,
            Outline = [new(x0, z0), new(x1, z0), new(x1, z1), new(x0, z1)],
            FloorY = floorY,
            CeilingY = ceilingY,
            FloorAnchor = new Vector2(x0, z0),
            Look = look,
        };
        return Room(change is null ? room : change(room));
    }

    /// <summary>
    /// Adds a rectangular room turned about its middle and returns its id: the inside of a cabin set at an
    /// angle. Positive yaw turns left, as a figure's facing does.
    /// </summary>
    public string Turned(
        string id, Vector2 centre, float width, float depth, float yawDegrees, float floorY, float ceilingY, RoomLook look,
        Func<RoomDef, RoomDef>? change = null)
    {
        Vector2[] outline = new Vector2[4];
        Yard.CornersOf(centre, width, depth, yawDegrees, outline);
        RoomDef room = new() { Id = id, Outline = outline, FloorY = floorY, CeilingY = ceilingY, FloorAnchor = centre, Look = look };
        return Room(change is null ? room : change(room));
    }

    /// <summary>
    /// Opens a portal wherever two rooms share a stretch of edge: fully open, from the higher floor to the
    /// lower ceiling. Use it for open joins, steps and ledges. Returns how many portals it made.
    /// </summary>
    /// <param name="fence">True to run a fence across every opening made: seen and shot through, never walked through.</param>
    /// <param name="sloping">
    /// True for two pieces of sloping ground that meet along the slope: the opening's sill is the low end
    /// of the shared edge, and the floors themselves are what you stand on all the way along it. Without
    /// this the sill is level at the higher floor, which is right for a step and walls off a slope.
    /// </param>
    /// <param name="head">The highest the opening may reach, if lower than both rooms allow: the top of a window.</param>
    public int Link(string roomA, string roomB, DoorDef? door = null, bool fence = false, bool sloping = false, float? head = null)
    {
        if (!TryGeometry(roomA, out Room? a) || !TryGeometry(roomB, out Room? b))
        {
            return 0;
        }

        int made = 0;
        foreach (RoomEdge edgeA in a.Edges)
        {
            foreach (RoomEdge edgeB in b.Edges)
            {
                if (!SharedSpan(edgeA, edgeB, out Vector2 from, out Vector2 to))
                {
                    continue;
                }

                float sill = sloping
                    ? MathF.Max(MathF.Min(a.FloorAt(from), a.FloorAt(to)), MathF.Min(b.FloorAt(from), b.FloorAt(to)))
                    : MathF.Max(MathF.Max(a.FloorAt(from), a.FloorAt(to)), MathF.Max(b.FloorAt(from), b.FloorAt(to)));
                float top = MathF.Min(MathF.Min(HeadOf(a.Def), HeadOf(b.Def)), head ?? float.MaxValue);
                _portals.Add(new PortalDef
                {
                    Id = $"{roomA}|{roomB}" + (made > 0 ? $"#{made + 1}" : string.Empty),
                    RoomA = roomA,
                    RoomB = roomB,
                    A = from,
                    B = to,
                    SillY = sill,
                    HeadY = top,
                    Door = door,
                    Fence = fence,
                });
                made++;
            }
        }

        if (made == 0)
        {
            _problems.Add($"Link: rooms '{roomA}' and '{roomB}' share no edge.");
        }

        return made;
    }

    /// <summary>
    /// Cuts a doorway through the wall between two rooms whose edges face each other across a gap: a small
    /// room fills the gap (two halves when there is a door, which sits between them). Returns the ids of the
    /// rooms it made, or an empty list if the rooms don't face each other near <paramref name="at"/>.
    /// </summary>
    /// <param name="roomA">Room on one side.</param>
    /// <param name="roomB">Room on the other.</param>
    /// <param name="at">A plan point roughly at the middle of the doorway.</param>
    /// <param name="width">Width of the opening.</param>
    /// <param name="height">Height of the opening above the floor.</param>
    /// <param name="look">Textures for the doorway's own sides, floor and soffit.</param>
    /// <param name="door">The door, or null for an open doorway.</param>
    public IReadOnlyList<string> Doorway(
        string roomA, string roomB, Vector2 at, float width, float height, RoomLook look, DoorDef? door = null)
    {
        if (!TryGeometry(roomA, out Room? a) || !TryGeometry(roomB, out Room? b))
        {
            return [];
        }

        foreach (RoomEdge edgeA in a.Edges)
        {
            foreach (RoomEdge edgeB in b.Edges)
            {
                // Facing each other: opposite inward normals, B's edge a wall's thickness outside A's.
                float gap = Vector2.Dot(edgeB.A - edgeA.A, -edgeA.InwardNormal);
                bool facing = Vector2.Dot(edgeA.InwardNormal, edgeB.InwardNormal) < -0.999f;
                if (!facing || gap < MinOverlap || gap > MaxWallThickness)
                {
                    continue;
                }

                float middle = Vector2.Dot(at - edgeA.A, edgeA.Direction);
                float bMiddle = Vector2.Dot(at - edgeB.A, edgeB.Direction);
                float half = width / 2f;
                if (middle - half < -Level.OnEdgeTolerance || middle + half > edgeA.Length + Level.OnEdgeTolerance ||
                    bMiddle - half < -Level.OnEdgeTolerance || bMiddle + half > edgeB.Length + Level.OnEdgeTolerance)
                {
                    continue;
                }

                Vector2 outward = -edgeA.InwardNormal;
                Vector2 left = edgeA.A + edgeA.Direction * (middle - half);
                Vector2 right = edgeA.A + edgeA.Direction * (middle + half);
                float floor = MathF.Max(a.FloorAt(left), b.FloorAt(left + outward * gap));
                string name = $"door.{roomA}.{roomB}";

                // Two rooms may have more than one way between them (PLANE's two aisles): the second is numbered.
                for (int nth = 2; _rooms.ContainsKey(name) || _rooms.ContainsKey(name + ".a"); nth++)
                {
                    name = $"door.{roomA}.{roomB}.{nth}";
                }

                RoomDef Slice(string id, float near, float far) => new()
                {
                    Id = id,
                    Outline = [left + outward * near, right + outward * near, right + outward * far, left + outward * far],
                    FloorY = floor,
                    CeilingY = floor + height,
                    Look = look,
                    Ambient = Vector3.Lerp(a.Def.Ambient, b.Def.Ambient, 0.5f),
                    Fog = a.Def.Fog,
                    LightCell = a.Def.LightCell,
                    TextureMetres = a.Def.TextureMetres,

                    // Between two flooded rooms the way through is flooded too, as high as the higher of them.
                    WaterY = a.Def.WaterY is float waterA && b.Def.WaterY is float waterB ? MathF.Max(waterA, waterB) : null,
                };

                if (door is null)
                {
                    string only = Room(Slice(name, 0f, gap));
                    Link(roomA, only);
                    Link(only, roomB);
                    return [only];
                }

                string nearHalf = Room(Slice(name + ".a", 0f, gap / 2f));
                string farHalf = Room(Slice(name + ".b", gap / 2f, gap));
                Link(roomA, nearHalf);
                Link(nearHalf, farHalf, door);
                Link(farHalf, roomB);
                return [nearHalf, farHalf];
            }
        }

        _problems.Add($"Doorway: rooms '{roomA}' and '{roomB}' don't face each other across a wall near ({at.X}, {at.Y}).");
        return [];
    }

    /// <summary>
    /// Adds a flight of steps as a run of thin rooms and links each to the next. Step k (from 0) has its floor
    /// at <c>baseY + rise × (k + 1)</c>; give a negative rise to go down. Returns the ids, first to last.
    /// </summary>
    /// <param name="id">Prefix for the step rooms' ids.</param>
    /// <param name="corner">Plan corner where the flight starts.</param>
    /// <param name="along">Unit plan direction of travel.</param>
    /// <param name="across">Unit plan direction of the flight's width.</param>
    /// <param name="width">Width in metres.</param>
    /// <param name="count">Number of steps.</param>
    /// <param name="tread">Depth of each step.</param>
    /// <param name="baseY">Floor height before the first step.</param>
    /// <param name="rise">Height of each step.</param>
    /// <param name="ceilingY">Ceiling height over the whole flight.</param>
    /// <param name="look">Textures.</param>
    /// <param name="change">Optional tweak applied to every step.</param>
    public IReadOnlyList<string> Steps(
        string id, Vector2 corner, Vector2 along, Vector2 across, float width, int count, float tread,
        float baseY, float rise, float ceilingY, RoomLook look, Func<RoomDef, RoomDef>? change = null)
    {
        List<string> ids = [];
        for (int k = 0; k < count; k++)
        {
            Vector2 near = corner + along * (tread * k);
            Vector2 far = corner + along * (tread * (k + 1));
            RoomDef step = new()
            {
                Id = $"{id}.{k + 1}",
                Outline = [near, far, far + across * width, near + across * width],
                FloorY = baseY + rise * (k + 1),
                CeilingY = ceilingY,
                Look = look,
            };
            ids.Add(Room(change is null ? step : change(step)));
            if (k > 0)
            {
                Link(ids[k - 1], ids[k]);
            }
        }

        return ids;
    }

    /// <summary>Adds a box prop.</summary>
    public void Prop(string id, string room, Vector3 min, Vector3 max, string texture, float textureMetres = 1f) =>
        _props.Add(new PropDef(id, room, min, max, texture, textureMetres));

    /// <summary>Adds a box prop turned about its own middle: a cabin's stove, a lorry parked askew.</summary>
    public void Prop(string id, string room, Vector3 min, Vector3 max, string texture, float textureMetres, float yawDegrees) =>
        _props.Add(new PropDef(id, room, min, max, texture, textureMetres, YawDegrees: yawDegrees));

    /// <summary>Adds a wooden crate: cover that bursts after a few bullets, or at once in a blast.</summary>
    public void Crate(string id, string room, Vector3 min, Vector3 max, float yawDegrees = 0f, int shots = 3) =>
        _props.Add(new PropDef(id, room, min, max, "crate_wood", MathF.Max(0.5f, max.X - min.X), Breaks: shots, YawDegrees: yawDegrees));

    /// <summary>How many bullets a barrier is said to take: more than anyone carries, so only a blast shifts it.</summary>
    public const int BarrierShots = 100_000;

    /// <summary>
    /// Adds something that stands in the way until it is blown up: a gate's leaf, a gun on its mount.
    /// Bullets do nothing to it; a blast that reaches it takes it away for good.
    /// </summary>
    public void Barrier(string id, string room, Vector3 min, Vector3 max, string texture, float textureMetres = 1f, float yawDegrees = 0f) =>
        _props.Add(new PropDef(id, room, min, max, texture, textureMetres, Breaks: BarrierShots, YawDegrees: yawDegrees));

    /// <summary>
    /// Adds scenery that a mission's change may take away or bring in (<see cref="MissionDef.Changes"/>): a
    /// boat hanging in its davits. Like other scenery it may lie outside its room and stops nobody; unlike
    /// it, it is drawn by itself and not as part of its room, so it can go.
    /// </summary>
    public void Staged(string id, string room, Vector3 min, Vector3 max, string texture, float textureMetres = 1f) =>
        _props.Add(new PropDef(id, room, min, max, texture, textureMetres, Scenery: true, Breaks: BarrierShots));

    /// <summary>
    /// Adds something turned that the sim takes away or brings in (<see cref="IceSiteDef"/>): drawn each frame and not built into its
    /// room, as <see cref="Staged"/> is, and with <paramref name="solid"/> walked round as well. Only a blast of the player's shifts it.
    /// </summary>
    public void Shifts(string id, string room, Vector3 min, Vector3 max, string texture, float textureMetres, float yawDegrees, bool solid) =>
        _props.Add(new PropDef(id, room, min, max, texture, textureMetres, Scenery: !solid, Breaks: BarrierShots, YawDegrees: yawDegrees));

    /// <summary>Adds a fighter on the player's side (<see cref="AlliesDef"/>).</summary>
    public void Ally(string id, string room, Vector3 position, float yawDegrees, string outfit) =>
        _figures.Add(new FigureDef(id, room, position, yawDegrees, "idle", outfit) { Role = FigureRole.Ally });

    /// <summary>Adds something that goes by outside a level meant to be moving: a telegraph pole, a fir.</summary>
    public void Passing(string id, string room, Vector3 min, Vector3 max, string texture, float textureMetres = 1f, float yawDegrees = 0f) =>
        _props.Add(new PropDef(id, room, min, max, texture, textureMetres, Scenery: true, YawDegrees: yawDegrees, Passing: true));

    /// <summary>Adds something the sim moves and nothing meets: a load on a belt, the head of a press (<see cref="BeltsDef"/>).</summary>
    public void Ghost(string id, string room, Vector3 min, Vector3 max, string texture, float textureMetres = 1f) =>
        _props.Add(new PropDef(id, room, min, max, texture, textureMetres) { Ghost = true });

    /// <summary>Adds the box a belt is the top of (<see cref="BeltDef.Prop"/>): the player may step on it, and everybody else walks round.</summary>
    public void Belt(string id, string room, Vector3 min, Vector3 max, string texture, float textureMetres = 1f) =>
        _props.Add(new PropDef(id, room, min, max, texture, textureMetres) { KeepOff = true });

    /// <summary>Adds turned scenery: the roof of a cabin set at an angle.</summary>
    public void Scenery(string id, string room, Vector3 min, Vector3 max, string texture, float textureMetres, float yawDegrees) =>
        _props.Add(new PropDef(id, room, min, max, texture, textureMetres, Scenery: true, YawDegrees: yawDegrees));

    /// <summary>Adds something to look at that can't be got to, which may lie outside its room: a boat on the water, a rig's leg.</summary>
    public void Scenery(string id, string room, Vector3 min, Vector3 max, string texture, float textureMetres = 1f) =>
        _props.Add(new PropDef(id, room, min, max, texture, textureMetres, Scenery: true));

    /// <summary>Adds a flat face at any angle, only looked at.</summary>
    public void Panel(PanelDef panel) => _panels.Add(panel);

    /// <summary>Adds a pad.</summary>
    public void Pad(string id, string room, Vector3 position, float yawDegrees) =>
        _pads.Add(new PadDef(id, room, position, yawDegrees));

    /// <summary>Adds a ladder.</summary>
    public void Ladder(string id, string room, Vector2 a, Vector2 b, float bottomY, float topY, string texture) =>
        _ladders.Add(new LadderDef(id, room, a, b, bottomY, topY, texture));

    /// <summary>Adds a ladder that is more than a ladder: slower, or held on to.</summary>
    public void Ladder(LadderDef ladder) => _ladders.Add(ladder);

    /// <summary>Adds a place to sit, at floor height on the seat itself.</summary>
    public void Seat(string id, string room, Vector3 position, float yawDegrees) => _seats.Add(new SeatDef(id, room, position, yawDegrees));

    /// <summary>Adds a place to sit that is more than a seat: one where sitting gets you something.</summary>
    public void Seat(SeatDef seat) => _seats.Add(seat);

    /// <summary>Adds a lamp.</summary>
    public void Lamp(string id, string room, Vector3 position, Vector3 colour, float radius, bool breakable = true) =>
        _lamps.Add(new LampDef(id, room, position, colour, radius, breakable));

    /// <summary>Adds a light with no fitting drawn: put it in or on something the level draws itself.</summary>
    public void BareLamp(string id, string room, Vector3 position, Vector3 colour, float radius, bool breakable = false) =>
        _lamps.Add(new LampDef(id, room, position, colour, radius, breakable) { Bare = true });

    /// <summary>Adds a searchlight or beacon.</summary>
    public void MovingLight(MovingLightDef light) => _movingLights.Add(light);

    /// <summary>Adds a posed character.</summary>
    public void Figure(string id, string room, Vector3 position, float yawDegrees, string clip, string outfit) =>
        _figures.Add(new FigureDef(id, room, position, yawDegrees, clip, outfit));

    /// <summary>Adds a guard: a figure who walks, notices and reacts. An officer wears the officer's outfit.</summary>
    /// <param name="outfit">What he wears, if not the usual for his kind.</param>
    public void Guard(string id, string room, Vector3 position, float yawDegrees, GuardDef guard, string? outfit = null) =>
        _figures.Add(new FigureDef(id, room, position, yawDegrees, "idle", outfit ?? (guard.Kind == GuardKind.Officer ? "officer" : "guard"), guard));

    /// <summary>Adds a wall button.</summary>
    public void Button(string id, string room, Vector3 position, ButtonAction action, string texture, string prompt = "") =>
        _buttons.Add(new ButtonDef(id, room, position, action, texture) { Prompt = prompt });

    /// <summary>Adds a device: a reader, a lock, a camera, a microphone or a breaker box.</summary>
    public void Device(DeviceDef device) => _devices.Add(device);

    /// <summary>Adds something to pick up.</summary>
    public void Item(string id, string room, Vector3 position, ItemKind kind, CardLevel card = CardLevel.None) =>
        _items.Add(new ItemDef(id, room, position, kind, card));

    /// <summary>Gives somebody, guard or not, something that falls where they do: a uniform, a key.</summary>
    public void Carried(string id, string guard, ItemKind kind)
    {
        FigureDef? who = _figures.Find(figure => figure.Id == guard);
        if (who is null)
        {
            _problems.Add($"Item '{id}' is carried by '{guard}', who isn't in the level yet.");
            return;
        }

        _items.Add(new ItemDef(id, who.Room, who.Position, kind, CarriedBy: guard));
    }

    /// <summary>Leaves a weapon to be picked up: a dead drop.</summary>
    public void Weapon(string id, string room, Vector3 position, string weapon) =>
        _items.Add(new ItemDef(id, room, position, ItemKind.Weapon, Weapon: weapon));

    /// <summary>The ids of every room added so far, in the order they were added.</summary>
    public IReadOnlyList<string> RoomIds => _roomOrder;

    /// <summary>The definition of a room added so far, or null.</summary>
    public RoomDef? RoomOf(string id) => _rooms.GetValueOrDefault(id);

    /// <summary>Replaces a room added earlier with a changed copy of itself.</summary>
    public void Change(string id, Func<RoomDef, RoomDef> change)
    {
        if (_rooms.TryGetValue(id, out RoomDef? room))
        {
            _rooms[id] = change(room) with { Id = id };
        }
    }

    /// <summary>Adds a pane of glass: a thin box that stops bodies, lets sight through, and breaks when shot.</summary>
    public void Glass(string id, string room, Vector3 min, Vector3 max) =>
        _props.Add(new PropDef(id, room, min, max, "glass", 1f, Glass: true));

    /// <summary>
    /// Cuts a window that can be come in by (<see cref="BreachDef"/>) in the outside wall of a rectangular
    /// room: an opening onto a sliver of open air, shut by a pane that breaks. Nobody climbs out of it. The
    /// pane takes the id given; the sliver is <c>id.air</c>.
    /// </summary>
    /// <param name="id">The pane's id.</param>
    /// <param name="room">The room.</param>
    /// <param name="side">Which of its walls: <see cref="North"/>, <see cref="East"/>, <see cref="South"/> or <see cref="West"/>.</param>
    /// <param name="from">Where the opening starts along that wall: an X for north and south, a Z for east and west.</param>
    /// <param name="to">Where it ends.</param>
    /// <param name="sill">Height of its sill, in the level's own heights.</param>
    /// <param name="head">Height of its head.</param>
    /// <param name="look">The look of the ledge outside.</param>
    /// <param name="change">Optional tweak to the open air: its fog and light. It is under the sky already.</param>
    public void BreachWindow(string id, string room, int side, float from, float to, float sill, float head, RoomLook look, Func<RoomDef, RoomDef>? change = null)
    {
        if (!_rooms.TryGetValue(room, out RoomDef? inside))
        {
            _problems.Add($"BreachWindow '{id}': room '{room}' doesn't exist yet.");
            return;
        }

        const float Deep = 0.25f, GlassNear = 0.02f, GlassFar = 0.05f;
        float west = inside.Outline.Min(p => p.X), east = inside.Outline.Max(p => p.X), north = inside.Outline.Min(p => p.Y), south = inside.Outline.Max(p => p.Y);
        (float X0, float Z0, float X1, float Z1) Strip(float near, float far) => side switch
        {
            North => (from, north - far, to, north - near),
            South => (from, south + near, to, south + far),
            West => (west - far, from, west - near, to),
            _ => (east + near, from, east + far, to),
        };
        (float X0, float Z0, float X1, float Z1) air = Strip(0f, Deep), glass = Strip(GlassNear, GlassFar);
        string outside = Box($"{id}.air", air.X0, air.Z0, air.X1, air.Z1, sill, sill, look, def =>
        {
            RoomDef open = def with { OpenSky = true };
            return change is null ? open : change(open);
        });
        int before = _portals.Count;
        Link(room, outside, fence: true, head: head);
        HideFences(before);
        Glass(id, outside, new Vector3(glass.X0, sill, glass.Z0), new Vector3(glass.X1, head, glass.Z1));
    }

    /// <summary>Joins two rooms by an opening that is looked and shot through and not walked through, with nothing drawn across it: a counter, a window.</summary>
    public void Hatch(string roomA, string roomB, float head)
    {
        int before = _portals.Count;
        Link(roomA, roomB, fence: true, head: head);
        HideFences(before);
    }

    private void HideFences(int from)
    {
        for (int i = from; i < _portals.Count; i++)
        {
            _portals[i] = _portals[i] with { FenceUnseen = true };
        }
    }

    /// <summary>Adds a laser beam.</summary>
    public void Laser(LaserDef laser) => _lasers.Add(laser);

    /// <summary>Adds a fuel drum: a prop that a bullet or a blast sets off.</summary>
    public void Drum(string id, string room, Vector3 at) =>
        _props.Add(new PropDef(id, room, at - new Vector3(0.4f, 0f, 0.4f), at + new Vector3(0.4f, 1.1f, 0.4f), "drum", 1.1f, Explosive: true));

    private readonly List<DeviceDef> _devices = [];
    private readonly List<ItemDef> _items = [];
    private readonly List<LaserDef> _lasers = [];

    /// <summary>Adds someone who isn't a guard: a civilian, or a hostage with or without a captor.</summary>
    /// <param name="id">Stable name.</param>
    /// <param name="room">The room they are in.</param>
    /// <param name="position">Where their feet are.</param>
    /// <param name="yawDegrees">Facing.</param>
    /// <param name="outfit">What they wear.</param>
    /// <param name="role">Civilian or hostage.</param>
    /// <param name="captor">For a hostage: the id of the guard holding them, or null.</param>
    /// <param name="follows">For a hostage: true to follow once freed, false to run for the exit alone.</param>
    /// <param name="mayBeStunned">True for one whom it is no harm to knock out (<see cref="FigureDef.MayBeStunned"/>).</param>
    public void Person(string id, string room, Vector3 position, float yawDegrees, string outfit, FigureRole role, string? captor = null, bool follows = true, bool mayBeStunned = false) =>
        _figures.Add(new FigureDef(id, room, position, yawDegrees, role == FigureRole.Hostage ? "held" : "idle", outfit)
        {
            Role = role, Captor = captor, Follows = follows, MayBeStunned = mayBeStunned,
        });

    /// <summary>Adds a civilian who walks a round of pads, standing a while at each: a waiter, a guest taking a turn.</summary>
    public void Stroller(string id, string room, Vector3 position, float yawDegrees, string outfit, params string[] round) =>
        _figures.Add(new FigureDef(id, room, position, yawDegrees, "idle", outfit) { Role = FigureRole.Civilian, Round = round });

    /// <summary>Adds somebody standing where they mean to stand, whom nothing frightens (<see cref="FigureDef.Steady"/>).</summary>
    public void Host(string id, string room, Vector3 position, float yawDegrees, string outfit) =>
        _figures.Add(new FigureDef(id, room, position, yawDegrees, "idle", outfit) { Role = FigureRole.Civilian, Steady = true });

    /// <summary>Adds somebody standing with their hands up, who goes on doing it (AIRPORT's handlers: a man with a gun has just been through).</summary>
    public void Surrendered(string id, string room, Vector3 position, float yawDegrees, string outfit) =>
        _figures.Add(new FigureDef(id, room, position, yawDegrees, "surrender", outfit) { Role = FigureRole.Civilian, Steady = true });

    /// <summary>Adds a civilian sitting down: put them on the seat itself, facing the way they sit.</summary>
    public void Seated(string id, string room, Vector3 position, float yawDegrees, string outfit, bool mayBeStunned = false) =>
        _figures.Add(new FigureDef(id, room, position, yawDegrees, "sit", outfit) { Role = FigureRole.Civilian, MayBeStunned = mayBeStunned });

    /// <summary>Adds a civilian lying asleep: put them on the bed itself, at its height. A fright gets them up.</summary>
    public void Asleep(string id, string room, Vector3 position, float yawDegrees, string outfit) =>
        _figures.Add(new FigureDef(id, room, position, yawDegrees, "asleep", outfit) { Role = FigureRole.Civilian });

    /// <summary>What there is to do in the level, or null for none.</summary>
    public MissionDef? Mission { get; set; }

    /// <summary>The finished level data.</summary>
    public LevelDef Build() => new()
    {
        Mission = Mission,
        Lasers = [.. _lasers],
        Devices = [.. _devices],
        Items = [.. _items],
        Buttons = [.. _buttons],
        Figures = [.. _figures],
        MovingLights = [.. _movingLights],
        Id = _id,
        Rooms = [.. _roomOrder.Select(id => _rooms[id])],
        Portals = [.. _portals],
        Props = [.. _props],
        Panels = [.. _panels],
        Pads = [.. _pads],
        Ladders = [.. _ladders],
        Seats = [.. _seats],
        Lamps = [.. _lamps],
    };

    private static float HeadOf(RoomDef room) => room.OpenSky ? Level.OpenSkyHead : room.CeilingY;

    private bool TryGeometry(string id, [System.Diagnostics.CodeAnalysis.NotNullWhen(true)] out Room? room)
    {
        if (_rooms.TryGetValue(id, out RoomDef? def))
        {
            room = new Room(-1, def);
            return true;
        }

        _problems.Add($"Room '{id}' doesn't exist yet.");
        room = null;
        return false;
    }

    /// <summary>The stretch two edges share, if they lie on the same line.</summary>
    private static bool SharedSpan(RoomEdge a, RoomEdge b, out Vector2 from, out Vector2 to)
    {
        from = to = default;
        if (MathF.Abs(Vector2.Dot(b.A - a.A, a.InwardNormal)) > Level.OnEdgeTolerance ||
            MathF.Abs(Vector2.Dot(b.B - a.A, a.InwardNormal)) > Level.OnEdgeTolerance)
        {
            return false;
        }

        float s0 = Vector2.Dot(b.A - a.A, a.Direction), s1 = Vector2.Dot(b.B - a.A, a.Direction);
        float low = MathF.Max(0f, MathF.Min(s0, s1)), high = MathF.Min(a.Length, MathF.Max(s0, s1));
        if (high - low < MinOverlap)
        {
            return false;
        }

        from = a.A + a.Direction * low;
        to = a.A + a.Direction * high;
        return true;
    }
}
