using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>A span of a room edge opened by a portal.</summary>
/// <param name="T0">Metres along the edge where the opening starts.</param>
/// <param name="T1">Metres along the edge where it ends.</param>
/// <param name="Portal">Index of the portal.</param>
public readonly record struct EdgeOpening(float T0, float T1, int Portal);

/// <summary>One edge of a room's outline, with what was worked out from it.</summary>
public sealed class RoomEdge
{
    internal RoomEdge(Vector2 a, Vector2 b, Vector2 inward, EdgeKind kind, string texture)
    {
        A = a;
        B = b;
        Length = Vector2.Distance(a, b);
        Direction = Length > 0f ? (b - a) / Length : Vector2.UnitX;
        InwardNormal = inward;
        Kind = kind;
        Texture = texture;
    }

    /// <summary>Start, in plan.</summary>
    public Vector2 A { get; }

    /// <summary>End, in plan.</summary>
    public Vector2 B { get; }

    /// <summary>Unit direction from <see cref="A"/> to <see cref="B"/>.</summary>
    public Vector2 Direction { get; }

    /// <summary>Length in metres.</summary>
    public float Length { get; }

    /// <summary>Unit normal pointing into the room.</summary>
    public Vector2 InwardNormal { get; }

    /// <summary>Wall or rail, where no portal opens it.</summary>
    public EdgeKind Kind { get; }

    /// <summary>Wall texture name for this edge.</summary>
    public string Texture { get; }

    /// <summary>Portal openings, sorted along the edge.</summary>
    public List<EdgeOpening> Openings { get; } = [];
}

/// <summary>A room, ready for queries.</summary>
public sealed class Room
{
    internal Room(int index, RoomDef def)
    {
        Index = index;
        Def = def;
        Outline = def.Outline;

        // Twice the signed area: positive means the outline turns left in (X, Z), so "inward" is to the left.
        float area2 = 0f;
        Vector2 min = new(float.MaxValue), max = new(float.MinValue), sum = Vector2.Zero;
        for (int i = 0; i < Outline.Length; i++)
        {
            Vector2 a = Outline[i], b = Outline[(i + 1) % Outline.Length];
            area2 += a.X * b.Y - b.X * a.Y;
            min = Vector2.Min(min, a);
            max = Vector2.Max(max, a);
            sum += a;
        }

        BoundsMin = min;
        BoundsMax = max;
        Centre = Outline.Length > 0 ? sum / Outline.Length : Vector2.Zero;
        TurnsLeft = area2 >= 0f;

        Edges = new RoomEdge[Outline.Length];
        float floorMin = float.MaxValue, floorMax = float.MinValue;
        for (int i = 0; i < Outline.Length; i++)
        {
            Vector2 a = Outline[i], b = Outline[(i + 1) % Outline.Length];
            Vector2 along = b - a;
            Vector2 left = new(-along.Y, along.X);
            Vector2 inward = TurnsLeft ? left : -left;
            inward = inward.LengthSquared() > 0f ? Vector2.Normalize(inward) : Vector2.UnitX;

            EdgeKind kind = Array.IndexOf(def.RailEdges, i) >= 0 ? EdgeKind.Rail : EdgeKind.Wall;
            string texture = i < def.EdgeTextures.Length && def.EdgeTextures[i] is string named ? named : def.Look.Wall;
            Edges[i] = new RoomEdge(a, b, inward, kind, texture);

            float floor = FloorAt(a);
            floorMin = MathF.Min(floorMin, floor);
            floorMax = MathF.Max(floorMax, floor);
        }

        FloorMin = floorMin;
        FloorMax = floorMax;
    }

    /// <summary>Position in <see cref="Level.Rooms"/>.</summary>
    public int Index { get; }

    /// <summary>The data it was built from.</summary>
    public RoomDef Def { get; }

    /// <summary>The outline as given.</summary>
    public Vector2[] Outline { get; }

    /// <summary>True if the outline turns left in (X, Z).</summary>
    public bool TurnsLeft { get; }

    /// <summary>Edges; edge i runs from outline point i to i+1.</summary>
    public RoomEdge[] Edges { get; }

    /// <summary>Indices of the portals that open onto this room.</summary>
    public List<int> Portals { get; } = [];

    /// <summary>Indices of the props it owns.</summary>
    public List<int> Props { get; } = [];

    /// <summary>Indices of its ladders.</summary>
    public List<int> Ladders { get; } = [];

    /// <summary>Indices of its lamps.</summary>
    public List<int> Lamps { get; } = [];

    /// <summary>Lowest plan corner of its bounds.</summary>
    public Vector2 BoundsMin { get; }

    /// <summary>Highest plan corner of its bounds.</summary>
    public Vector2 BoundsMax { get; }

    /// <summary>Middle of the outline.</summary>
    public Vector2 Centre { get; }

    /// <summary>Lowest floor height at any corner.</summary>
    public float FloorMin { get; }

    /// <summary>Highest floor height at any corner.</summary>
    public float FloorMax { get; }

    /// <summary>Top of the space: the ceiling, or no limit under open sky.</summary>
    public float Top => Def.OpenSky ? float.PositiveInfinity : Def.CeilingY;

    /// <summary>Floor height under a plan point.</summary>
    public float FloorAt(Vector2 plan) => Def.FloorY + Vector2.Dot(Def.FloorGradient, plan - Def.FloorAnchor);

    /// <summary>True if the plan point is inside the outline, or within <paramref name="tolerance"/> metres of it.</summary>
    public bool ContainsPlan(Vector2 plan, float tolerance = 0f)
    {
        foreach (RoomEdge edge in Edges)
        {
            if (Vector2.Dot(plan - edge.A, edge.InwardNormal) < -tolerance)
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>A portal, ready for queries.</summary>
public sealed class Portal
{
    internal Portal(int index, PortalDef def, int roomA, int roomB, int edgeA, int edgeB, int door)
    {
        Index = index;
        Def = def;
        RoomA = roomA;
        RoomB = roomB;
        EdgeA = edgeA;
        EdgeB = edgeB;
        Door = door;
    }

    /// <summary>Position in <see cref="Level.Portals"/>.</summary>
    public int Index { get; }

    /// <summary>The data it was built from.</summary>
    public PortalDef Def { get; }

    /// <summary>Room index on one side.</summary>
    public int RoomA { get; }

    /// <summary>Room index on the other side.</summary>
    public int RoomB { get; }

    /// <summary>Which edge of <see cref="RoomA"/> it opens.</summary>
    public int EdgeA { get; }

    /// <summary>Which edge of <see cref="RoomB"/> it opens.</summary>
    public int EdgeB { get; }

    /// <summary>Index into <see cref="Level.Doors"/>, or −1 for an open portal.</summary>
    public int Door { get; }

    /// <summary>One end in plan.</summary>
    public Vector2 A => Def.A;

    /// <summary>The other end in plan.</summary>
    public Vector2 B => Def.B;

    /// <summary>Bottom of the opening.</summary>
    public float Sill => Def.SillY;

    /// <summary>Top of the opening.</summary>
    public float Head => Def.HeadY;

    /// <summary>The room on the far side from <paramref name="room"/>.</summary>
    public int Other(int room) => room == RoomA ? RoomB : RoomA;
}

/// <summary>A prop with its room resolved.</summary>
/// <param name="Def">The data.</param>
/// <param name="Room">Index of the owning room.</param>
public sealed record Prop(PropDef Def, int Room);

/// <summary>A ladder with its room and facing resolved.</summary>
/// <param name="Def">The data.</param>
/// <param name="Room">Index of the room you climb it from.</param>
/// <param name="IntoWall">Unit plan direction from the room into the wall it is fixed to.</param>
public sealed record Ladder(LadderDef Def, int Room, Vector2 IntoWall);

/// <summary>A lamp with its room resolved.</summary>
/// <param name="Def">The data.</param>
/// <param name="Room">Index of the room it hangs in.</param>
public sealed record Lamp(LampDef Def, int Room);

/// <summary>
/// A level built from its data and ready for queries: which room, ray casts, what blocks a body, what can be
/// seen. It never changes; doors and lamps that do are in <see cref="LevelState"/>.
/// </summary>
public sealed partial class Level
{
    /// <summary>How close a portal's ends must be to a room's edge to count as on it, in metres.</summary>
    public const float OnEdgeTolerance = 0.01f;

    /// <summary>Head height used for portals between two open-sky rooms: far above anything walkable.</summary>
    public const float OpenSkyHead = 60f;

    private readonly Dictionary<string, int> _roomIndex = new(StringComparer.Ordinal);
    private readonly List<Room> _rooms = [];
    private readonly List<Portal> _portals = [];
    private readonly List<Prop> _props = [];
    private readonly List<Ladder> _ladders = [];
    private readonly List<Lamp> _lamps = [];
    private readonly List<int> _doors = [];
    private readonly List<string> _problems = [];

    private Level(LevelDef def) => Def = def;

    /// <summary>The data it was built from.</summary>
    public LevelDef Def { get; }

    /// <summary>Rooms.</summary>
    public IReadOnlyList<Room> Rooms => _rooms;

    /// <summary>Portals that joined two rooms properly.</summary>
    public IReadOnlyList<Portal> Portals => _portals;

    /// <summary>Props.</summary>
    public IReadOnlyList<Prop> Props => _props;

    /// <summary>Ladders.</summary>
    public IReadOnlyList<Ladder> Ladders => _ladders;

    /// <summary>Lamps.</summary>
    public IReadOnlyList<Lamp> Lamps => _lamps;

    /// <summary>For each door, the index of the portal that holds it.</summary>
    public IReadOnlyList<int> Doors => _doors;

    /// <summary>
    /// Everything wrong with the data, in plain words. A level with problems still loads: the broken part is
    /// left out, so nothing reaches the player as an exception.
    /// </summary>
    public IReadOnlyList<string> Problems => _problems;

    /// <summary>Builds a level and lists its problems.</summary>
    public static Level Build(LevelDef def)
    {
        Level level = new(def);
        level.AddRooms();
        level.AddPortals();
        level.AddContents();
        return level;
    }

    /// <summary>Index of the room with this id, or −1.</summary>
    public int RoomIndex(string id) => _roomIndex.TryGetValue(id, out int index) ? index : -1;

    /// <summary>The pad with this id, or null.</summary>
    public PadDef? FindPad(string id)
    {
        foreach (PadDef pad in Def.Pads)
        {
            if (pad.Id == id)
            {
                return pad;
            }
        }

        return null;
    }

    private void AddRooms()
    {
        foreach (RoomDef def in Def.Rooms)
        {
            if (def.Outline.Length < 3)
            {
                _problems.Add($"Room '{def.Id}' has fewer than three corners and was left out.");
                continue;
            }

            if (!_roomIndex.TryAdd(def.Id, _rooms.Count))
            {
                _problems.Add($"Two rooms are called '{def.Id}'; the second was left out.");
                continue;
            }

            Room room = new(_rooms.Count, def);
            _rooms.Add(room);
            if (!IsConvex(room))
            {
                _problems.Add($"Room '{def.Id}' is not convex. Split it into convex rooms joined by open portals.");
            }

            if (!def.OpenSky && def.CeilingY <= room.FloorMax)
            {
                _problems.Add($"Room '{def.Id}' has its ceiling at or below its floor.");
            }
        }
    }

    private void AddPortals()
    {
        HashSet<string> ids = new(StringComparer.Ordinal);
        foreach (PortalDef def in Def.Portals)
        {
            if (!ids.Add(def.Id))
            {
                _problems.Add($"Two portals are called '{def.Id}'; the second was left out.");
                continue;
            }

            int roomA = RoomIndex(def.RoomA), roomB = RoomIndex(def.RoomB);
            if (roomA < 0 || roomB < 0 || roomA == roomB)
            {
                _problems.Add($"Portal '{def.Id}' needs two different rooms that exist ('{def.RoomA}', '{def.RoomB}').");
                continue;
            }

            int edgeA = FindEdge(_rooms[roomA], def.A, def.B, out float a0, out float a1);
            int edgeB = FindEdge(_rooms[roomB], def.A, def.B, out float b0, out float b1);
            if (edgeA < 0 || edgeB < 0)
            {
                string missing = edgeA < 0 ? def.RoomA : def.RoomB;
                _problems.Add($"Portal '{def.Id}' doesn't lie on an edge of room '{missing}' and was left out.");
                continue;
            }

            if (def.HeadY <= def.SillY || Vector2.Distance(def.A, def.B) < OnEdgeTolerance)
            {
                _problems.Add($"Portal '{def.Id}' has no size and was left out.");
                continue;
            }

            int door = -1;
            if (def.Door is not null)
            {
                door = _doors.Count;
                _doors.Add(_portals.Count);
            }

            int index = _portals.Count;
            _portals.Add(new Portal(index, def, roomA, roomB, edgeA, edgeB, door));
            AddOpening(_rooms[roomA], edgeA, new EdgeOpening(a0, a1, index), def.Id);
            AddOpening(_rooms[roomB], edgeB, new EdgeOpening(b0, b1, index), def.Id);
            _rooms[roomA].Portals.Add(index);
            _rooms[roomB].Portals.Add(index);
        }
    }

    private void AddOpening(Room room, int edgeIndex, EdgeOpening opening, string portalId)
    {
        List<EdgeOpening> openings = room.Edges[edgeIndex].Openings;
        foreach (EdgeOpening other in openings)
        {
            if (opening.T0 < other.T1 - OnEdgeTolerance && other.T0 < opening.T1 - OnEdgeTolerance)
            {
                _problems.Add($"Portal '{portalId}' overlaps another portal on the same edge of room '{room.Def.Id}'.");
            }
        }

        openings.Add(opening);
        openings.Sort(static (x, y) => x.T0.CompareTo(y.T0));
    }

    private void AddContents()
    {
        foreach (PropDef def in Def.Props)
        {
            int room = RoomIndex(def.Room);
            if (room < 0)
            {
                _problems.Add($"Prop '{def.Id}' names a room that doesn't exist ('{def.Room}') and was left out.");
                continue;
            }

            Room owner = _rooms[room];
            bool inside =
                owner.ContainsPlan(new Vector2(def.Min.X, def.Min.Z), OnEdgeTolerance) &&
                owner.ContainsPlan(new Vector2(def.Max.X, def.Min.Z), OnEdgeTolerance) &&
                owner.ContainsPlan(new Vector2(def.Max.X, def.Max.Z), OnEdgeTolerance) &&
                owner.ContainsPlan(new Vector2(def.Min.X, def.Max.Z), OnEdgeTolerance);
            if (!inside)
            {
                _problems.Add($"Prop '{def.Id}' sticks out of room '{def.Room}'. Rays and bodies in the next room will miss it.");
            }

            owner.Props.Add(_props.Count);
            _props.Add(new Prop(def, room));
        }

        foreach (LadderDef def in Def.Ladders)
        {
            int room = RoomIndex(def.Room);
            int edge = room < 0 ? -1 : FindEdge(_rooms[room], def.A, def.B, out _, out _);
            if (edge < 0)
            {
                _problems.Add($"Ladder '{def.Id}' isn't on an edge of a room that exists and was left out.");
                continue;
            }

            _rooms[room].Ladders.Add(_ladders.Count);
            _ladders.Add(new Ladder(def, room, -_rooms[room].Edges[edge].InwardNormal));
        }

        foreach (LampDef def in Def.Lamps)
        {
            int room = RoomIndex(def.Room);
            if (room < 0)
            {
                _problems.Add($"Lamp '{def.Id}' names a room that doesn't exist ('{def.Room}') and was left out.");
                continue;
            }

            _rooms[room].Lamps.Add(_lamps.Count);
            _lamps.Add(new Lamp(def, room));
        }

        foreach (PadDef pad in Def.Pads)
        {
            int room = RoomIndex(pad.Room);
            if (room < 0 || !_rooms[room].ContainsPlan(new Vector2(pad.Position.X, pad.Position.Z), OnEdgeTolerance))
            {
                _problems.Add($"Pad '{pad.Id}' is not inside room '{pad.Room}'.");
            }
        }
    }

    /// <summary>The edge of a room that a plan segment lies along, with the span it covers, or −1.</summary>
    private static int FindEdge(Room room, Vector2 a, Vector2 b, out float t0, out float t1)
    {
        for (int i = 0; i < room.Edges.Length; i++)
        {
            RoomEdge edge = room.Edges[i];
            float offA = MathF.Abs(Vector2.Dot(a - edge.A, edge.InwardNormal));
            float offB = MathF.Abs(Vector2.Dot(b - edge.A, edge.InwardNormal));
            float alongA = Vector2.Dot(a - edge.A, edge.Direction);
            float alongB = Vector2.Dot(b - edge.A, edge.Direction);
            float low = MathF.Min(alongA, alongB), high = MathF.Max(alongA, alongB);
            if (offA <= OnEdgeTolerance && offB <= OnEdgeTolerance &&
                low >= -OnEdgeTolerance && high <= edge.Length + OnEdgeTolerance)
            {
                t0 = MathF.Max(0f, low);
                t1 = MathF.Min(edge.Length, high);
                return i;
            }
        }

        t0 = t1 = 0f;
        return -1;
    }

    private static bool IsConvex(Room room)
    {
        // Every corner must lie on the inner side of every edge.
        foreach (Vector2 corner in room.Outline)
        {
            if (!room.ContainsPlan(corner, OnEdgeTolerance))
            {
                return false;
            }
        }

        return true;
    }
}

/// <summary>The parts of a level that change while it runs: how far each door is open and which lamps still work.</summary>
public sealed class LevelState
{
    /// <summary>Creates the starting state for a level.</summary>
    public LevelState(Level level)
    {
        DoorOpen = new float[level.Doors.Count];
        for (int i = 0; i < DoorOpen.Length; i++)
        {
            DoorOpen[i] = level.Portals[level.Doors[i]].Def.Door!.StartsOpen ? 1f : 0f;
        }

        LampLit = new bool[level.Lamps.Count];
        Array.Fill(LampLit, true);
    }

    /// <summary>How far each door is open: 0 shut, 1 fully open.</summary>
    public float[] DoorOpen { get; }

    /// <summary>Whether each lamp still works.</summary>
    public bool[] LampLit { get; }
}
