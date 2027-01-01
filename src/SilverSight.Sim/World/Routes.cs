using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A way to walk from one place to another: points to head for in turn. A point that lies in a portal names
/// it, so whoever walks the path knows when a door is coming. Fixed size: planning allocates nothing.
/// </summary>
public sealed class RoutePath
{
    /// <summary>Most points a path can hold: enough for five flights of sixteen steps and the rooms between (SAFEHOUSE).</summary>
    public const int MaxPoints = 192;

    private readonly Vector3[] _points = new Vector3[MaxPoints];
    private readonly int[] _portals = new int[MaxPoints];

    /// <summary>How many points it has.</summary>
    public int Count { get; private set; }

    /// <summary>The point being walked to now.</summary>
    public int Next { get; set; }

    /// <summary>True when there is nowhere left to go.</summary>
    public bool Done => Next >= Count;

    /// <summary>The last point, where the path ends.</summary>
    public Vector3 Goal => Count > 0 ? _points[Count - 1] : default;

    /// <summary>A point by index.</summary>
    public Vector3 Point(int index) => _points[index];

    /// <summary>The portal a point lies in, or −1.</summary>
    public int Portal(int index) => _portals[index];

    /// <summary>Empties the path.</summary>
    public void Clear()
    {
        Count = 0;
        Next = 0;
    }

    internal bool Add(Vector3 point, int portal)
    {
        if (Count >= MaxPoints)
        {
            return false;
        }

        _points[Count] = point;
        _portals[Count++] = portal;
        return true;
    }
}

/// <summary>
/// Finds ways to walk through the level, using the rooms and portals themselves (no separate map): a
/// shortest-way search from portal to portal, then, inside each convex room, a way round the props standing
/// in it. One planner serves every walker of the same build; it keeps its buffers.
/// </summary>
public sealed class RoutePlanner
{
    /// <summary>Extra cost of going through a door, in metres: a way without one is preferred when close.</summary>
    public const float DoorCostMetres = 1.5f;

    /// <summary>How far clear of a prop a path stays, beyond the walker's radius, in metres.</summary>
    public const float PropMargin = 0.12f;

    /// <summary>How far clear of a portal's jambs a crossing point stays, beyond the walker's radius.</summary>
    public const float JambMargin = 0.08f;

    /// <summary>
    /// How many things in one room a way is found round: the first there are, or the solid ones first (<see cref="LevelDef.WaysRoundSolidFirst"/>).
    /// Any more are walked into. (Thirty-two came with BARRACKS' dressed huts: two tiers of bunks down both walls is two dozen boxes in one room.)
    /// </summary>
    public const int MaxBlockers = 48;

    private const int MaxNodes = 2 + MaxBlockers * 4;

    private readonly Level _level;
    private readonly BodyShape _shape;
    private readonly float _dropDown;
    private readonly bool[] _passable;
    private readonly float[] _cost;
    private readonly int[] _cameFrom;
    private readonly bool[] _closed;
    private readonly int[] _chain;

    private readonly (Vector2 Min, Vector2 Max)[] _blockers = new (Vector2, Vector2)[MaxBlockers];
    private readonly Vector2[] _nodes = new Vector2[MaxNodes];
    private readonly float[] _nodeCost = new float[MaxNodes];
    private readonly int[] _nodeFrom = new int[MaxNodes];
    private readonly bool[] _nodeClosed = new bool[MaxNodes];
    private readonly int[] _nodeOrder = new int[MaxNodes];

    /// <summary>Creates a planner for walkers of one build.</summary>
    /// <param name="level">The level.</param>
    /// <param name="shape">The walker: radius, height and the rise it takes in its stride.</param>
    /// <param name="dropDown">The biggest drop it will step down, in metres.</param>
    public RoutePlanner(Level level, BodyShape shape, float dropDown = 0.45f)
    {
        _level = level;
        _shape = shape;
        _dropDown = dropDown;

        // A node is a portal crossed in one direction: portal × 2, plus 1 when crossed from its room B.
        int nodes = level.Portals.Count * 2;
        _passable = new bool[nodes];
        _cost = new float[nodes];
        _cameFrom = new int[nodes];
        _closed = new bool[nodes];
        _chain = new int[nodes];
        for (int i = 0; i < level.Portals.Count; i++)
        {
            Portal portal = level.Portals[i];
            _passable[i * 2] = CanCross(portal, portal.RoomA);
            _passable[i * 2 + 1] = CanCross(portal, portal.RoomB);
        }
    }

    /// <summary>
    /// Plans a walk. Returns false, leaving the path empty, if there is no way: the two places aren't joined
    /// by anything this walker fits through.
    /// </summary>
    /// <param name="from">Where the walker's feet are.</param>
    /// <param name="fromRoom">The room that is in.</param>
    /// <param name="to">Where to go.</param>
    /// <param name="toRoom">The room that is in.</param>
    /// <param name="path">Receives the points.</param>
    public bool Plan(Vector3 from, int fromRoom, Vector3 to, int toRoom, RoutePath path)
    {
        path.Clear();
        if (fromRoom < 0 || toRoom < 0)
        {
            return false;
        }

        Vector2 start = new(from.X, from.Z), end = new(to.X, to.Z);
        int length = 0;
        if (fromRoom != toRoom && !FindChain(start, fromRoom, end, toRoom, out length))
        {
            return false;
        }

        // Walk the chain of portals, going round the props in each room on the way.
        Vector2 at = start;
        int room = fromRoom;
        Portal? entered = null;
        for (int i = 0; i < length; i++)
        {
            Portal portal = _level.Portals[_chain[i] / 2];
            Vector2 crossing = CrossingPoint(portal, at, end);

            // In by one opening and out by another in the same wall: the straight line between them runs
            // along that wall and into the end of whatever stands between the two openings. (The head
            // of a stair: off the top step, round the end of the banister, and back along the gallery.
            // A quarter of every wave in SAFEHOUSE stood on the top step for good.) So step into the
            // room and out again.
            Room within = _level.Rooms[room];
            if (entered is not null && EdgeIn(entered, room) == EdgeIn(portal, room))
            {
                Vector2 turn = (at + crossing) / 2f + within.Edges[EdgeIn(portal, room)].InwardNormal * (_shape.Radius + TurnClearMetres);
                if (within.ContainsPlan(turn))
                {
                    AroundProps(room, at, turn, path);
                    path.Add(new Vector3(turn.X, within.FloorAt(turn), turn.Y), -1);
                    at = turn;
                }
            }

            entered = portal;
            AroundProps(room, at, crossing, path);
            int beyond = portal.Other(room);
            float y = MathF.Max(_level.Rooms[room].FloorAt(crossing), _level.Rooms[beyond].FloorAt(crossing));
            path.Add(new Vector3(crossing.X, y, crossing.Y), portal.Index);
            at = crossing;
            room = beyond;
        }

        AroundProps(room, at, end, path);
        if (path.Add(new Vector3(end.X, _level.Rooms[toRoom].FloorAt(end), end.Y), -1))
        {
            return true;
        }

        // Too long for a path to hold: no way, and no half a way left behind to be walked by mistake.
        path.Clear();
        return false;
    }

    /// <summary>
    /// Shuts a portal to every way planned from now on, or gives it back (<see cref="UnlockDef.HoldsGuards"/>): somebody on the far side of
    /// a gate that nothing opens has no way through it, and fights from where they are and does not go and stand at it.
    /// </summary>
    public void Shut(Portal portal, bool shut)
    {
        _passable[Node(portal.Index, portal.RoomA)] = !shut && CanCross(portal, portal.RoomA);
        _passable[Node(portal.Index, portal.RoomB)] = !shut && CanCross(portal, portal.RoomB);
    }

    /// <summary>Whether this walker can go through a portal, starting from one of its two rooms.</summary>
    public bool CanCross(Portal portal, int fromRoom)
    {
        Vector2 middle = (portal.A + portal.B) / 2f;
        Room here = _level.Rooms[fromRoom], beyond = _level.Rooms[portal.Other(fromRoom)];
        float floorHere = here.FloorAt(middle);
        float floorBeyond = beyond.FloorAt(middle);
        float standBeyond = MathF.Max(portal.Sill, floorBeyond);

        bool lowEnoughToStepUp = standBeyond - floorHere <= _shape.StepUp + 1e-3f;
        bool notTooFarDown = floorHere - floorBeyond <= _dropDown + 1e-3f;
        bool tallEnough = MathF.Min(portal.Head, beyond.Top) - MathF.Max(standBeyond, floorHere) >= _shape.Height - 1e-3f;
        bool wideEnough = Vector2.Distance(portal.A, portal.B) >= _shape.Radius * 2f;
        return lowEnoughToStepUp && notTooFarDown && tallEnough && wideEnough && !portal.Def.Fence && !(_shape.KeepsOff && KeptOffAll(portal));
    }

    /// <summary>
    /// Whether what people keep off (<see cref="PropDef.KeepOff"/>) leaves no room to walk in an opening: a belt that fills its own tunnel. Without this the
    /// tunnel was the shortest way between FACTORY's halls, and whoever took it stood pushing at the end of the belt.
    /// </summary>
    private bool KeptOffAll(Portal portal)
    {
        const float every = 0.1f, near = 0.1f;
        float width = Vector2.Distance(portal.A, portal.B), free = 0f;
        for (float along = 0f; along <= width; along += every)
        {
            Vector2 at = Vector2.Lerp(portal.A, portal.B, along / width);
            bool kept = false;
            for (int i = 0; i < _level.Props.Count && !kept; i++)
            {
                PropDef prop = _level.Props[i].Def;
                kept = prop.KeepOff && (_level.Props[i].Room == portal.RoomA || _level.Props[i].Room == portal.RoomB)
                    && at.X > prop.Min.X - near && at.X < prop.Max.X + near && at.Y > prop.Min.Z - near && at.Y < prop.Max.Z + near;
            }

            free = kept ? 0f : free + every;
            if (free >= _shape.Radius * 2f)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>The shortest chain of portals from one room to another, into <see cref="_chain"/>.</summary>
    private bool FindChain(Vector2 start, int fromRoom, Vector2 end, int toRoom, out int length)
    {
        Array.Fill(_cost, float.PositiveInfinity);
        Array.Fill(_closed, false);
        foreach (int index in _level.Rooms[fromRoom].Portals)
        {
            int node = Node(index, fromRoom);
            if (_passable[node])
            {
                _cost[node] = Vector2.Distance(start, Middle(index)) + DoorCost(index);
                _cameFrom[node] = -1;
            }
        }

        int bestEnd = -1;
        float bestTotal = float.PositiveInfinity;
        while (true)
        {
            int current = -1;
            float least = bestTotal;
            for (int i = 0; i < _cost.Length; i++)
            {
                if (!_closed[i] && _cost[i] < least)
                {
                    least = _cost[i];
                    current = i;
                }
            }

            if (current < 0)
            {
                break;
            }

            _closed[current] = true;
            Portal portal = _level.Portals[current / 2];
            int room = (current & 1) == 0 ? portal.RoomB : portal.RoomA;
            Vector2 middle = Middle(portal.Index);
            if (room == toRoom)
            {
                float total = _cost[current] + Vector2.Distance(middle, end);
                if (total < bestTotal)
                {
                    bestTotal = total;
                    bestEnd = current;
                }

                continue;
            }

            foreach (int index in _level.Rooms[room].Portals)
            {
                int node = Node(index, room);
                if (index == portal.Index || !_passable[node] || _closed[node])
                {
                    continue;
                }

                float through = _cost[current] + Vector2.Distance(middle, Middle(index)) + DoorCost(index);
                if (through < _cost[node])
                {
                    _cost[node] = through;
                    _cameFrom[node] = current;
                }
            }
        }

        length = 0;
        if (bestEnd < 0)
        {
            return false;
        }

        for (int node = bestEnd; node >= 0; node = _cameFrom[node])
        {
            _chain[length++] = node;
        }

        Array.Reverse(_chain, 0, length);
        return true;
    }

    /// <summary>How far clear of a wall, beyond its own radius, a walker turns between two openings in it, in metres.</summary>
    private const float TurnClearMetres = 0.25f;

    private static int EdgeIn(Portal portal, int room) => portal.RoomA == room ? portal.EdgeA : portal.EdgeB;

    private int Node(int portal, int fromRoom) => portal * 2 + (_level.Portals[portal].RoomA == fromRoom ? 0 : 1);

    private Vector2 Middle(int portal) => (_level.Portals[portal].A + _level.Portals[portal].B) / 2f;

    private float DoorCost(int portal) => _level.Portals[portal].Door >= 0 ? DoorCostMetres : 0f;

    /// <summary>
    /// Where to cross a portal: where the straight line to the journey's end meets it, kept clear of the
    /// jambs. A narrow doorway gives its middle; a wide opening on the deck lets the walker cut the corner.
    /// </summary>
    private Vector2 CrossingPoint(Portal portal, Vector2 from, Vector2 end)
    {
        Vector2 along = portal.B - portal.A;
        float width = along.Length();
        float clear = _shape.Radius + JambMargin;
        if (width <= clear * 2f + 0.05f)
        {
            return (portal.A + portal.B) / 2f;
        }

        along /= width;
        Vector2 travel = end - from;
        float cross = travel.X * along.Y - travel.Y * along.X;
        float t;
        if (MathF.Abs(cross) < 1e-5f)
        {
            t = Vector2.Dot(from - portal.A, along);
        }
        else
        {
            // Solve from + travel·s = A + along·t for t.
            Vector2 toA = portal.A - from;
            float s = (toA.X * along.Y - toA.Y * along.X) / cross;
            t = Vector2.Dot(from + travel * s - portal.A, along);
        }

        // Clear of the jambs is not always clear enough. Where ground meets a building set at an angle
        // it comes to a point, and a crossing 0.4 m from that point is in a sliver a hand wide: a walker
        // sent there stands for ever just short of it (VIENNA, 24 Dec 2026: one policeman did, and a
        // sweep found one plan in eleven had such a point). So the crossing slides along towards the
        // middle of the opening until both rooms have room for a body beside it.
        float want = Math.Clamp(t, clear, width - clear);
        Vector2 best = portal.A + along * want;
        if (HoldsBody(portal, best))
        {
            return best;
        }

        float middle = width / 2f, step = want < middle ? CrossingSlide : -CrossingSlide;
        for (float at = want + step; step > 0f ? at < middle : at > middle; at += step)
        {
            Vector2 slid = portal.A + along * at;
            if (HoldsBody(portal, slid))
            {
                return slid;
            }
        }

        Vector2 centre = portal.A + along * middle;
        return HoldsBody(portal, centre) ? centre : best;
    }

    /// <summary>How far a crossing is moved along its opening at each try for somewhere a body fits, in metres.</summary>
    private const float CrossingSlide = 0.25f;

    /// <summary>Whether a body can stand just inside both rooms at a point on the opening between them.</summary>
    private bool HoldsBody(Portal portal, Vector2 at) => HoldsBody(portal.RoomA, portal.EdgeA, at) && HoldsBody(portal.RoomB, portal.EdgeB, at);

    private bool HoldsBody(int roomIndex, int throughEdge, Vector2 at)
    {
        Room room = _level.Rooms[roomIndex];
        Vector2 inside = at + room.Edges[throughEdge].InwardNormal * (_shape.Radius + 0.05f);
        if (!room.ContainsPlan(inside))
        {
            return false;
        }

        for (int i = 0; i < room.Edges.Length; i++)
        {
            RoomEdge edge = room.Edges[i];
            if (i != throughEdge && BodyCollider.DistanceToSegment(inside, edge.A, edge.A + edge.Direction * edge.Length) < _shape.Radius * 0.9f)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Adds the points needed to get from one place to another inside a room without walking into its props:
    /// none if the way is clear, otherwise the corners to turn at.
    /// </summary>
    private void AroundProps(int roomIndex, Vector2 from, Vector2 to, RoutePath path)
    {
        Room room = _level.Rooms[roomIndex];
        float floor = room.FloorAt(from);
        float grow = _shape.Radius + PropMargin;
        int blockers = 0;

        // In a level that asks for it, what would stop a body first, and what is only looked at with whatever count is left: walked round
        // where it can be, for the look of it. (Taken as they came, SURFACE's scenery left no count for the ice, and men stood pressed
        // against it.) Not everywhere: it changes how men come in any crowded room, and the missions before it were balanced as they were.
        bool solidFirst = _level.Def.WaysRoundSolidFirst;
        for (int pass = solidFirst ? 0 : 1; pass < 2; pass++)
        {
            foreach (int index in room.Props)
            {
                PropDef prop = _level.Props[index].Def;
                bool inTheWay = !prop.Ghost && (!solidFirst || prop.Scenery == (pass == 1)) && _shape.BlockedBy(prop, floor);
                if (inTheWay && blockers < MaxBlockers)
                {
                    // A turned box is walked round by the box on the axes that holds it: wider than need be, never too narrow.
                    (Vector2 low, Vector2 high) = PropShape.Bounds(prop);
                    _blockers[blockers++] = (low - new Vector2(grow), high + new Vector2(grow));
                }
            }
        }

        if (blockers == 0 || IsClear(from, to, blockers))
        {
            return;
        }

        // A small map of this room: the two ends and every prop corner a walker could stand at.
        const float beyondCorner = 0.06f;
        int count = 0;
        _nodes[count++] = from;
        _nodes[count++] = to;
        for (int i = 0; i < blockers; i++)
        {
            (Vector2 min, Vector2 max) = _blockers[i];
            min -= new Vector2(beyondCorner);
            max += new Vector2(beyondCorner);
            for (int corner = 0; corner < 4; corner++)
            {
                Vector2 point = new((corner & 1) == 0 ? min.X : max.X, (corner & 2) == 0 ? min.Y : max.Y);
                if (room.ContainsPlan(point, -_shape.Radius) && !InsideAny(point, blockers))
                {
                    _nodes[count++] = point;
                }
            }
        }

        for (int i = 0; i < count; i++)
        {
            _nodeCost[i] = float.PositiveInfinity;
            _nodeClosed[i] = false;
            _nodeFrom[i] = -1;
        }

        _nodeCost[0] = 0f;
        while (true)
        {
            int current = -1;
            float least = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (!_nodeClosed[i] && _nodeCost[i] < least)
                {
                    least = _nodeCost[i];
                    current = i;
                }
            }

            if (current < 0 || current == 1)
            {
                break;
            }

            _nodeClosed[current] = true;
            for (int next = 1; next < count; next++)
            {
                float through = _nodeCost[current] + Vector2.Distance(_nodes[current], _nodes[next]);
                if (!_nodeClosed[next] && through < _nodeCost[next] && IsClear(_nodes[current], _nodes[next], blockers))
                {
                    _nodeCost[next] = through;
                    _nodeFrom[next] = current;
                }
            }
        }

        if (_nodeFrom[1] < 0)
        {
            // No way found: go straight and let the walker's own collision slide it round.
            return;
        }

        int steps = 0;
        for (int node = _nodeFrom[1]; node > 0; node = _nodeFrom[node])
        {
            _nodeOrder[steps++] = node;
        }

        for (int i = steps - 1; i >= 0; i--)
        {
            Vector2 point = _nodes[_nodeOrder[i]];
            path.Add(new Vector3(point.X, room.FloorAt(point), point.Y), -1);
        }
    }

    private bool InsideAny(Vector2 point, int blockers)
    {
        for (int i = 0; i < blockers; i++)
        {
            if (point.X > _blockers[i].Min.X && point.X < _blockers[i].Max.X && point.Y > _blockers[i].Min.Y && point.Y < _blockers[i].Max.Y)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether a straight walk between two points misses every prop. A prop that one of the ends is already
    /// inside (someone standing hard against a crate) is ignored, or nothing could ever leave it.
    /// </summary>
    private bool IsClear(Vector2 from, Vector2 to, int blockers)
    {
        for (int i = 0; i < blockers; i++)
        {
            (Vector2 min, Vector2 max) = _blockers[i];
            bool endInside = (from.X > min.X && from.X < max.X && from.Y > min.Y && from.Y < max.Y)
                || (to.X > min.X && to.X < max.X && to.Y > min.Y && to.Y < max.Y);
            if (!endInside && SegmentCrossesBox(from, to, min, max))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Whether a segment passes through the inside of a box in plan. Touching an edge doesn't count.</summary>
    public static bool SegmentCrossesBox(Vector2 from, Vector2 to, Vector2 min, Vector2 max)
    {
        const float skin = 1e-3f;
        Vector2 travel = to - from;
        float enter = 0f, leave = 1f;
        for (int axis = 0; axis < 2; axis++)
        {
            float origin = axis == 0 ? from.X : from.Y;
            float delta = axis == 0 ? travel.X : travel.Y;
            float low = (axis == 0 ? min.X : min.Y) + skin;
            float high = (axis == 0 ? max.X : max.Y) - skin;
            if (MathF.Abs(delta) < 1e-7f)
            {
                if (origin <= low || origin >= high)
                {
                    return false;
                }

                continue;
            }

            float t0 = (low - origin) / delta, t1 = (high - origin) / delta;
            if (t0 > t1)
            {
                (t0, t1) = (t1, t0);
            }

            enter = MathF.Max(enter, t0);
            leave = MathF.Min(leave, t1);
            if (enter >= leave)
            {
                return false;
            }
        }

        return true;
    }
}
