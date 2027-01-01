using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>An upright cylinder: the shape of anything that walks.</summary>
/// <param name="Radius">Radius in metres.</param>
/// <param name="Height">Height in metres, feet to top of head.</param>
/// <param name="StepUp">Highest rise it can take in its stride right now.</param>
public readonly record struct BodyShape(float Radius, float Height, float StepUp)
{
    /// <summary>True for somebody who walks round what people keep off (<see cref="PropDef.KeepOff"/>), low as it may be.</summary>
    public bool KeepsOff { get; init; }

    /// <summary>Whether a prop is in the way of this body with its feet at a height: too high to step on and too low to walk under, or not to be stepped on.</summary>
    public bool BlockedBy(PropDef prop, float feetY, float skin = 0f) =>
        (prop.Max.Y > feetY + StepUp + skin || (KeepsOff && prop.KeepOff && prop.Max.Y > feetY + skin)) && prop.Min.Y < feetY + Height;
}

/// <summary>
/// Keeps a body out of walls and props. It gathers what is solid near the body (walls, door jambs, rails,
/// shut doors, steps too high, openings too low, props) from every room the body's circle reaches, then pushes
/// the circle out of them. One instance per body; it keeps its lists so a step allocates nothing.
/// </summary>
public sealed class BodyCollider
{
    /// <summary>A body counts as standing on a prop when this much of its radius overlaps it.</summary>
    public const float SupportFraction = 0.6f;

    private const int PushPasses = 4;
    private const float Skin = 1e-4f;

    private readonly List<(Vector2 A, Vector2 B)> _walls = [];
    private readonly List<int> _props = [];
    private readonly List<int> _rooms = [];
    private readonly List<float> _standing = [];
    private readonly List<int> _portalsNear = [];

    /// <summary>Rooms the body's circle reached at the last <see cref="Gather"/>, its own room first.</summary>
    public IReadOnlyList<int> Rooms => _rooms;

    /// <summary>
    /// Collects everything solid within <paramref name="reach"/> metres of the body. Call before
    /// <see cref="PushOut"/>, <see cref="SupportHeight"/> or <see cref="Headroom"/>.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Door positions.</param>
    /// <param name="plan">Centre of the body in plan.</param>
    /// <param name="feetY">Height of its feet.</param>
    /// <param name="shape">Its shape now.</param>
    /// <param name="room">The room its centre is in.</param>
    /// <param name="reach">How far to look: the radius plus how far it may move.</param>
    public void Gather(Level level, LevelState state, Vector2 plan, float feetY, in BodyShape shape, int room, float reach)
    {
        _walls.Clear();
        _props.Clear();
        _rooms.Clear();
        _portalsNear.Clear();
        if (room < 0)
        {
            return;
        }

        // For each room reached, the height the body's feet would be at once it was in it: its own height in
        // its own room, and one step up at a time beyond. Judging every opening from where the feet are now
        // made the second step of a flight a wall to anyone still on the floor, and where a tread is no
        // deeper than the body's radius that wall stood in the way of the first (the drill hall's steps
        // could only be jumped: Gavin, 23 Dec 2026).
        _rooms.Add(room);
        _standing.Clear();
        _standing.Add(feetY);
        for (int visited = 0; visited < _rooms.Count; visited++)
        {
            Room current = level.Rooms[_rooms[visited]];
            float standing = _standing[visited];

            // A room under the open sky has walls only as high as it says (its ceiling height is their
            // top). Someone a storey above it, on a roof beside a gangway they could drop into, is over
            // those walls and not behind them: counted as solid, the gangway's end wall stopped a man on
            // the roof 0.2 m short of the plank across it, for good (TRAIN's roof guards, first review).
            bool over = visited > 0 && current.Def.OpenSky && standing >= current.Def.CeilingY - Skin
                && standing - current.FloorAt(plan) >= shape.Height;
            foreach (RoomEdge edge in current.Edges)
            {
                if (over || DistanceToSegment(plan, edge.A, edge.B) > reach)
                {
                    continue;
                }

                if (edge.Kind == EdgeKind.Rail && edge.Openings.Count == 0)
                {
                    _walls.Add((edge.A, edge.B));
                    continue;
                }

                // Solid stretches are what is left of the edge after the openings this body fits through.
                float solidFrom = 0f;
                foreach (EdgeOpening opening in edge.Openings)
                {
                    Portal portal = level.Portals[opening.Portal];
                    if (DistanceToSegment(plan, portal.A, portal.B) <= reach && !_portalsNear.Contains(portal.Index))
                    {
                        _portalsNear.Add(portal.Index);
                    }

                    if (!CanPass(level, state, portal, current.Index, plan, standing, shape))
                    {
                        continue;
                    }

                    AddWall(edge, solidFrom, opening.T0);
                    solidFrom = MathF.Max(solidFrom, opening.T1);

                    int other = portal.Other(current.Index);
                    if (!_rooms.Contains(other) && DistanceToSegment(plan, portal.A, portal.B) <= reach)
                    {
                        _rooms.Add(other);
                        float floorBeyond = MathF.Max(portal.Sill, level.Rooms[other].FloorAt(ClosestOnSegment(plan, portal.A, portal.B)));
                        _standing.Add(MathF.Max(standing, floorBeyond));
                    }
                }

                AddWall(edge, solidFrom, edge.Length);
            }

            foreach (int prop in current.Props)
            {
                // A pane of glass that has been broken is no longer in anyone's way.
                if (!state.PropGone[prop] && !state.PropAway(prop) && !level.Props[prop].Def.Ghost)
                {
                    _props.Add(prop);
                }
            }
        }
    }

    /// <summary>
    /// Pushes the body's circle out of the gathered walls and props, and takes away the part of its speed that
    /// points into them, so it slides.
    /// </summary>
    public Vector2 PushOut(Level level, Vector2 plan, float feetY, in BodyShape shape, ref Vector2 velocity)
    {
        for (int pass = 0; pass < PushPasses; pass++)
        {
            bool moved = false;
            foreach ((Vector2 a, Vector2 b) in _walls)
            {
                moved |= PushFrom(ClosestOnSegment(plan, a, b), shape.Radius, ref plan, ref velocity);
            }

            foreach (int index in _props)
            {
                PropDef prop = level.Props[index].Def;
                if (!shape.BlockedBy(prop, feetY, Skin))
                {
                    continue;
                }

                // A turned box is met in its own frame: the same sums, then turned back.
                Vector2 min = new(prop.Min.X, prop.Min.Z), max = new(prop.Max.X, prop.Max.Z);
                Vector2 here = PropShape.ToLocal(prop, plan);
                Vector2 closest = Vector2.Clamp(here, min, max);
                if (closest == here)
                {
                    // The centre is inside the box: leave by the nearest side.
                    float left = here.X - min.X, right = max.X - here.X, back = here.Y - min.Y, front = max.Y - here.Y;
                    float least = MathF.Min(MathF.Min(left, right), MathF.Min(back, front));
                    closest = least == left ? new Vector2(min.X, here.Y)
                        : least == right ? new Vector2(max.X, here.Y)
                        : least == back ? new Vector2(here.X, min.Y)
                        : new Vector2(here.X, max.Y);

                    // The way out is that side's own direction, not a vector worked out from two points:
                    // with the centre exactly on the face those two are the same, and normalising nothing
                    // gives a position that is not a number, for good.
                    Vector2 away = least == left ? -Vector2.UnitX
                        : least == right ? Vector2.UnitX
                        : least == back ? -Vector2.UnitY
                        : Vector2.UnitY;
                    closest = PropShape.ToWorld(prop, closest);
                    away = PropShape.Turn(prop, away);
                    plan = closest + away * shape.Radius;
                    float inward = Vector2.Dot(velocity, away);
                    if (inward < 0f)
                    {
                        velocity -= away * inward;
                    }

                    moved = true;
                    continue;
                }

                moved |= PushFrom(PropShape.ToWorld(prop, closest), shape.Radius, ref plan, ref velocity);
            }

            if (!moved)
            {
                break;
            }
        }

        return plan;
    }

    /// <summary>The highest prop top the body could be standing on here, or <paramref name="floor"/> if none.</summary>
    public float SupportHeight(Level level, Vector2 plan, float feetY, in BodyShape shape, float floor)
    {
        float support = floor;
        float foot = shape.Radius * SupportFraction;
        foreach (int index in _props)
        {
            PropDef prop = level.Props[index].Def;
            if (prop.Max.Y <= support || prop.Max.Y > feetY + shape.StepUp + Skin)
            {
                continue;
            }

            Vector2 here = PropShape.ToLocal(prop, plan);
            Vector2 closest = Vector2.Clamp(here, new Vector2(prop.Min.X, prop.Min.Z), new Vector2(prop.Max.X, prop.Max.Z));
            if (Vector2.DistanceSquared(closest, here) <= foot * foot)
            {
                support = prop.Max.Y;
            }
        }

        return support;
    }

    /// <summary>The lowest thing over the body: its room's ceiling, a nearby lintel, or the underside of a prop.</summary>
    public float Headroom(Level level, Vector2 plan, float feetY, in BodyShape shape, int room)
    {
        float lowest = room >= 0 ? level.Rooms[room].Top : float.PositiveInfinity;
        foreach (int index in _portalsNear)
        {
            Portal portal = level.Portals[index];
            if (portal.Head > feetY && DistanceToSegment(plan, portal.A, portal.B) < shape.Radius)
            {
                // (Not the mouth of a tunnel under the ledge being stood on.)
                lowest = MathF.Min(lowest, portal.Head);
            }
        }

        foreach (int index in _props)
        {
            PropDef prop = level.Props[index].Def;
            Vector2 here = PropShape.ToLocal(prop, plan);
            Vector2 closest = Vector2.Clamp(here, new Vector2(prop.Min.X, prop.Min.Z), new Vector2(prop.Max.X, prop.Max.Z));
            if (prop.Min.Y >= feetY + shape.Height - Skin && Vector2.DistanceSquared(closest, here) < shape.Radius * shape.Radius)
            {
                lowest = MathF.Min(lowest, prop.Min.Y);
            }
        }

        return lowest;
    }

    /// <summary>
    /// Whether this body fits through a portal from one side: the door is open enough, the floor beyond is no
    /// more than a step up, and the opening and the room beyond are tall enough.
    /// </summary>
    public static bool CanPass(
        Level level, LevelState state, Portal portal, int fromRoom, Vector2 plan, float feetY, in BodyShape shape)
    {
        if (portal.Def.Fence || state.RoomGone[portal.Other(fromRoom)] || (portal.Door >= 0 && state.DoorOpen[portal.Door] < DoorRules.BlocksBodiesBelow))
        {
            return false;
        }

        Room beyond = level.Rooms[portal.Other(fromRoom)];
        float floorBeyond = MathF.Max(portal.Sill, beyond.FloorAt(ClosestOnSegment(plan, portal.A, portal.B)));
        if (feetY + shape.StepUp < floorBeyond - 1e-3f)
        {
            return false;
        }

        float standing = MathF.Max(feetY, floorBeyond);
        return MathF.Min(portal.Head, beyond.Top) - standing >= shape.Height - 1e-3f;
    }

    /// <summary>The nearest point of a plan segment to a point.</summary>
    public static Vector2 ClosestOnSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float lengthSquared = ab.LengthSquared();
        if (lengthSquared < 1e-12f)
        {
            return a;
        }

        float t = Math.Clamp(Vector2.Dot(point - a, ab) / lengthSquared, 0f, 1f);
        return a + ab * t;
    }

    /// <summary>Distance from a point to a plan segment.</summary>
    public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b) =>
        Vector2.Distance(point, ClosestOnSegment(point, a, b));

    private void AddWall(RoomEdge edge, float from, float to)
    {
        if (to - from > Skin)
        {
            _walls.Add((edge.A + edge.Direction * from, edge.A + edge.Direction * to));
        }
    }

    /// <summary>Moves a circle away from a point it overlaps. Returns true if it moved.</summary>
    private static bool PushFrom(Vector2 closest, float radius, ref Vector2 plan, ref Vector2 velocity)
    {
        Vector2 offset = plan - closest;
        float distanceSquared = offset.LengthSquared();
        if (distanceSquared >= (radius - Skin) * (radius - Skin) || distanceSquared < 1e-12f)
        {
            return false;
        }

        float distance = MathF.Sqrt(distanceSquared);
        Vector2 away = offset / distance;
        plan = closest + away * radius;

        float into = Vector2.Dot(velocity, away);
        if (into < 0f)
        {
            velocity -= away * into;
        }

        return true;
    }
}
