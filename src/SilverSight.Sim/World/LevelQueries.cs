using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>What a ray hit.</summary>
public enum RayHitKind
{
    /// <summary>A floor.</summary>
    Floor,
    /// <summary>A ceiling.</summary>
    Ceiling,
    /// <summary>A wall, including the wall above or below a portal's opening.</summary>
    Wall,
    /// <summary>A door that is shut or nearly shut.</summary>
    Door,
    /// <summary>A prop.</summary>
    Prop,
    /// <summary>A train on its way through.</summary>
    Train,
}

/// <summary>The first thing a ray met.</summary>
/// <param name="Kind">What it was.</param>
/// <param name="Distance">Metres along the ray.</param>
/// <param name="Point">Where.</param>
/// <param name="Normal">Unit normal of the surface, facing the ray's origin.</param>
/// <param name="Room">Index of the room the hit is in.</param>
/// <param name="Index">Prop index for a prop, door index for a door, edge index for a wall; otherwise −1.</param>
public readonly record struct RayHit(RayHitKind Kind, float Distance, Vector3 Point, Vector3 Normal, int Room, int Index);

/// <summary>Rules for how far open a door must be before things pass. First guesses.</summary>
public static class DoorRules
{
    /// <summary>A door open less than this stops rays: sight, bullets and baked light.</summary>
    public const float BlocksRaysBelow = 0.2f;

    /// <summary>A door open less than this stops bodies.</summary>
    public const float BlocksBodiesBelow = 0.8f;

    /// <summary>A door's vision panel: its half-width, and its bottom and top above the sill, in metres.</summary>
    public const float WindowHalfWidth = 0.28f;

    /// <inheritdoc cref="WindowHalfWidth"/>
    public const float WindowBottom = 1.25f;

    /// <inheritdoc cref="WindowHalfWidth"/>
    public const float WindowTop = 1.85f;

    /// <summary>The slot at the foot of a cell door that has one (<see cref="DoorDef.Slot"/>): its half-width, and its top above the sill, in metres. First guesses.</summary>
    public const float SlotHalfWidth = 0.38f, SlotTop = 0.24f;

    /// <summary>
    /// Whether a ray crossing a shut door goes through its vision panel, or the slot at its foot: the door has one, and the ray
    /// crosses within it.
    /// </summary>
    /// <param name="portal">The door's portal.</param>
    /// <param name="fromMiddle">How far along the doorway from its middle the ray crosses, in metres.</param>
    /// <param name="height">The height it crosses at.</param>
    public static bool ThroughWindow(Portal portal, float fromMiddle, float height) =>
        portal.Def.Door is { Window: true } door
        && ((MathF.Abs(fromMiddle) <= WindowHalfWidth && height >= portal.Sill + WindowBottom && height <= portal.Sill + WindowTop)
            || (door.Slot && MathF.Abs(fromMiddle) <= SlotHalfWidth && height <= portal.Sill + SlotTop));
}

public sealed partial class Level
{
    /// <summary>A body may be this far below a floor and still count as in the room, in metres.</summary>
    public const float BelowFloorTolerance = 0.05f;

    /// <summary>Most rooms one ray will walk through before giving up.</summary>
    private const int MaxRayRooms = 64;

    private const float RayEpsilon = 1e-4f;

    /// <summary>
    /// The room a thing that is only looked at is in now, wherever it has been moved to (<see cref="LevelState.PropShift"/>); the one it was built
    /// in if it has not been, or is out of all of them. FACTORY's crate starts a room short of where it was built, and went out of sight there.
    /// </summary>
    public int RoomOfProp(LevelState state, int prop)
    {
        (PropDef def, int built) = (Props[prop].Def, Props[prop].Room);
        Vector3 shift = state.PropShift[prop];
        if (!def.Ghost || shift == Vector3.Zero)
        {
            return built;
        }

        int now = FindRoom((def.Min + def.Max) / 2f + shift, built);
        return now >= 0 ? now : built;
    }

    /// <summary>
    /// The room holding a point, or −1. Rooms can sit above each other, so height counts. The hint is tried
    /// first, then its neighbours, then every room, so a moving thing usually costs one test.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <param name="hint">The room it was in last, or −1.</param>
    /// <param name="belowFloor">How far under a floor still counts, for a body stepping up.</param>
    public int FindRoom(Vector3 point, int hint = -1, float belowFloor = BelowFloorTolerance)
    {
        if (hint >= 0 && hint < _rooms.Count)
        {
            if (Holds(_rooms[hint], point, belowFloor))
            {
                return hint;
            }

            foreach (int portal in _rooms[hint].Portals)
            {
                int other = _portals[portal].Other(hint);
                if (Holds(_rooms[other], point, belowFloor))
                {
                    return other;
                }
            }
        }

        // Where rooms overlap in plan within the tolerance (a step and the floor above it), take the one whose
        // floor is nearest under the point.
        int best = -1;
        float bestGap = float.MaxValue;
        foreach (Room room in _rooms)
        {
            if (Holds(room, point, belowFloor))
            {
                float gap = MathF.Abs(point.Y - room.FloorAt(new Vector2(point.X, point.Z)));
                if (gap < bestGap)
                {
                    bestGap = gap;
                    best = room.Index;
                }
            }
        }

        return best;
    }

    /// <summary>
    /// Finds the first thing a ray hits, walking from room to room through portals. Rails never stop a ray.
    /// A ray that leaves the level (into the sky, or over a rail) hits nothing.
    /// </summary>
    /// <param name="state">Door positions; null treats every door as shut.</param>
    /// <param name="origin">Where the ray starts.</param>
    /// <param name="direction">Unit direction.</param>
    /// <param name="maxDistance">How far to look, in metres.</param>
    /// <param name="startRoom">The room <paramref name="origin"/> is in, or −1 to look it up.</param>
    /// <param name="hit">The hit, when the result is true.</param>
    /// <param name="sight">
    /// True for a line of sight rather than a bullet: it passes through panes of glass and through the
    /// vision panel of a shut door. (A bullet goes through the panel too, but stops at a pane and breaks it.)
    /// </param>
    /// <param name="light">
    /// True for a ray of light: glass casts no shadow, whole or broken. Unlike a look, it does not pass a
    /// shut door's vision panel: baked light never passes a door (D-56).
    /// </param>
    public bool RayCast(
        LevelState? state, Vector3 origin, Vector3 direction, float maxDistance, int startRoom, out RayHit hit, bool sight = false,
        bool light = false) =>
        Walk(state, origin, direction, maxDistance, startRoom, out hit, sight, light, out _, out _);

    /// <summary>
    /// The ray walk behind <see cref="RayCast"/>. Besides the first hit, it says whether the ray left the
    /// level before going its distance: out of every room, over a rail, above an open-sky wall, or through
    /// more rooms than one ray will walk. A bullet that leaves has hit nothing. A look that leaves has not
    /// seen what lies beyond: what is past the edge of the rooms is not drawn, and must not be seen either.
    /// And it says whether any room it went through is full of smoke, which stops eyes and nothing else.
    /// </summary>
    private bool Walk(
        LevelState? state, Vector3 origin, Vector3 direction, float maxDistance, int startRoom, out RayHit hit, bool sight, bool light,
        out bool left, out bool smoked)
    {
        hit = default;
        left = false;
        smoked = false;

        // A caller's room is trusted only if the origin is really in it: a point offset from a body (a
        // hand, a muzzle, a lean) may have crossed into the next room, and walking from the wrong room
        // finds walls that aren't there.
        int roomIndex = startRoom >= 0 && startRoom < _rooms.Count && Holds(_rooms[startRoom], origin, BelowFloorTolerance)
            ? startRoom
            : FindRoom(origin, startRoom);
        if (roomIndex < 0)
        {
            left = true;
            return false;
        }

        Vector2 origin2 = new(origin.X, origin.Z);
        Vector2 direction2 = new(direction.X, direction.Z);
        float entered = 0f;

        // A train on its way through stops eyes and bullets. Baked light is worked out once, with none there.
        float train = state is { Trains.Count: > 0 } && !light ? NearestTrain(state, origin, direction) : float.MaxValue;
        bool stopped = train < maxDistance;
        maxDistance = stopped ? train : maxDistance;

        for (int hop = 0; hop < MaxRayRooms; hop++)
        {
            Room room = _rooms[roomIndex];
            smoked |= state is not null && state.SmokeHides(roomIndex);

            // Where the ray leaves the outline: the nearest edge it crosses heading outward.
            float exit = float.MaxValue;
            int exitEdge = -1;
            for (int i = 0; i < room.Edges.Length; i++)
            {
                RoomEdge edge = room.Edges[i];
                float heading = Vector2.Dot(direction2, edge.InwardNormal);
                if (heading >= -1e-7f)
                {
                    continue;
                }

                float t = Vector2.Dot(edge.A - origin2, edge.InwardNormal) / heading;
                if (t < entered - 1e-3f)
                {
                    continue;
                }

                // A straight wall may be several edges end to end, and the ray meets the line of all of them at once: it leaves by
                // the one it is really in front of. (HAVEN: nobody could be shot in the last booth.)
                bool same = exitEdge >= 0 && MathF.Abs(t - exit) < 1e-3f;
                if (same ? !InFrontOf(room.Edges[exitEdge], origin2 + direction2 * exit) && InFrontOf(edge, origin2 + direction2 * t) : t < exit)
                {
                    exit = t;
                    exitEdge = i;
                }
            }

            float limit = MathF.Min(exit, maxDistance);
            if (HitInside(room, state, sight || light, origin, direction, entered, limit, out hit))
            {
                return true;
            }

            if (exitEdge < 0 || exit > maxDistance)
            {
                if (stopped && exitEdge >= 0)
                {
                    hit = new RayHit(RayHitKind.Train, maxDistance, origin + direction * maxDistance, new Vector3(0f, 0f, direction.Z > 0f ? -1f : 1f), roomIndex, -1);
                    return true;
                }

                return false;
            }

            Vector3 point = origin + direction * exit;
            RoomEdge crossed = room.Edges[exitEdge];
            float along = Vector2.Dot(new Vector2(point.X, point.Z) - crossed.A, crossed.Direction);
            Vector3 normal = new(crossed.InwardNormal.X, 0f, crossed.InwardNormal.Y);

            int next = -1;
            foreach (EdgeOpening opening in crossed.Openings)
            {
                if (along < opening.T0 || along > opening.T1)
                {
                    continue;
                }

                Portal portal = _portals[opening.Portal];
                if (point.Y < portal.Sill || point.Y > portal.Head)
                {
                    // There may be another above it or below.
                    continue;
                }

                // Ground beyond that slopes along the opening stands higher than its sill in places: that much of it is a bank.
                Room onward = _rooms[portal.Other(roomIndex)];
                if (onward.Def.FloorGradient != Vector2.Zero && point.Y < onward.FloorAt(new Vector2(point.X, point.Z)) - RayEpsilon)
                {
                    break;
                }

                bool shut = portal.Door >= 0 && (state is null || state.DoorOpen[portal.Door] < DoorRules.BlocksRaysBelow);
                if (shut && !DoorRules.ThroughWindow(portal, along - (opening.T0 + opening.T1) / 2f, point.Y))
                {
                    hit = new RayHit(RayHitKind.Door, exit, point, normal, roomIndex, portal.Door);
                    return true;
                }

                next = portal.Other(roomIndex);
                if (state is not null && state.RoomGone[next])
                {
                    // What is through there has been left behind: the ray goes out into the night.
                    left = true;
                    return false;
                }

                break;
            }

            if (next < 0)
            {
                // A rail, or the open air above an outdoor wall, lets the ray out of the level.
                bool solid = crossed.Kind == EdgeKind.Wall && point.Y <= room.Def.CeilingY;
                if (!solid)
                {
                    left = true;
                    return false;
                }

                hit = new RayHit(RayHitKind.Wall, exit, point, normal, roomIndex, exitEdge);
                return true;
            }

            roomIndex = next;
            entered = exit;
        }

        left = true;
        return false;
    }

    /// <summary>Whether a point on an edge's line is between its two ends.</summary>
    private static bool InFrontOf(in RoomEdge edge, Vector2 point)
    {
        float along = Vector2.Dot(point - edge.A, edge.Direction);
        return along >= 0f && along <= Vector2.Dot(edge.B - edge.A, edge.Direction);
    }

    /// <summary>How far along a ray the first train on its way through is; the largest number if it meets none. One it starts inside is passed over.</summary>
    private static float NearestTrain(LevelState state, Vector3 origin, Vector3 direction)
    {
        float nearest = float.MaxValue;
        for (int i = 0; i < state.Trains.Count; i++)
        {
            (Vector3 min, Vector3 max) = state.Trains[i];
            float enter = float.MinValue, leave = float.MaxValue;
            for (int axis = 0; axis < 3; axis++)
            {
                float o = origin[axis], d = direction[axis];
                if (MathF.Abs(d) < 1e-7f)
                {
                    if (o < min[axis] || o > max[axis])
                    {
                        enter = float.MaxValue;
                    }

                    continue;
                }

                float a = (min[axis] - o) / d, b = (max[axis] - o) / d;
                enter = MathF.Max(enter, MathF.Min(a, b));
                leave = MathF.Min(leave, MathF.Max(a, b));
            }

            if (enter >= 0f && enter <= leave && enter < nearest)
            {
                nearest = enter;
            }
        }

        return nearest;
    }

    /// <summary>
    /// True if one point can be seen from another: nothing solid lies between them, and the line between
    /// them stays inside the level all the way. Rooms are looked up if not given.
    /// </summary>
    public bool HasLineOfSight(LevelState? state, Vector3 from, Vector3 to, int fromRoom = -1)
    {
        Vector3 offset = to - from;
        float distance = offset.Length();
        if (distance < RayEpsilon)
        {
            return true;
        }

        bool blocked = Walk(state, from, offset / distance, distance - RayEpsilon, fromRoom, out _, sight: true, light: false, out bool left, out _);
        return !blocked && !left;
    }

    /// <summary>
    /// As <see cref="HasLineOfSight"/>, and no room on the way is full of smoke: what eyes and lenses use.
    /// The other says only that nothing solid is in the way, which is what a hand reaching for a switch, a
    /// blow or a blast needs; smoke stops none of those.
    /// </summary>
    public bool HasClearSight(LevelState? state, Vector3 from, Vector3 to, int fromRoom = -1)
    {
        Vector3 offset = to - from;
        float distance = offset.Length();
        if (distance < RayEpsilon)
        {
            return true;
        }

        bool blocked = Walk(state, from, offset / distance, distance - RayEpsilon, fromRoom, out _, sight: true, light: false, out bool left, out bool smoked);
        return !blocked && !left && !smoked;
    }

    private static bool Holds(Room room, Vector3 point, float belowFloor)
    {
        Vector2 plan = new(point.X, point.Z);
        return room.ContainsPlan(plan, OnEdgeTolerance)
            && point.Y >= room.FloorAt(plan) - belowFloor
            && point.Y <= room.Top;
    }

    /// <summary>The nearest hit on a room's floor, ceiling or props between two distances along the ray.</summary>
    private bool HitInside(Room room, LevelState? state, bool sight, Vector3 origin, Vector3 direction, float from, float to, out RayHit hit)
    {
        hit = default;
        float nearest = to;
        bool found = false;

        // Floor: the plane y = FloorY + gradient · (plan − anchor).
        Vector2 gradient = room.Def.FloorGradient;
        Vector3 floorNormal = Vector3.Normalize(new Vector3(-gradient.X, 1f, -gradient.Y));
        float approach = Vector3.Dot(direction, floorNormal);
        if (approach < -1e-7f)
        {
            Vector3 onFloor = new(room.Def.FloorAnchor.X, room.Def.FloorY, room.Def.FloorAnchor.Y);
            float t = Vector3.Dot(onFloor - origin, floorNormal) / approach;
            if (t >= from - 1e-3f && t <= nearest)
            {
                nearest = t;
                hit = new RayHit(RayHitKind.Floor, t, origin + direction * t, floorNormal, room.Index, -1);
                found = true;
            }
        }

        if (!room.Def.OpenSky && direction.Y > 1e-7f)
        {
            float t = (room.Def.CeilingY - origin.Y) / direction.Y;
            if (t >= from - 1e-3f && t <= nearest)
            {
                nearest = t;
                hit = new RayHit(RayHitKind.Ceiling, t, origin + direction * t, -Vector3.UnitY, room.Index, -1);
                found = true;
            }
        }

        foreach (int propIndex in room.Props)
        {
            PropDef prop = _props[propIndex].Def;

            // A broken pane is gone; a whole one doesn't stop a look, only a bullet.
            if ((state is not null && (state.PropGone[propIndex] || state.PropAway(propIndex))) || (sight && prop is { Glass: true, OneWay: false }) || prop.Swung || prop.Ghost)
            {
                continue;
            }

            // A turned box is met in its own frame; the distance along the ray is the same in both.
            Vector3 rayFrom = origin, rayAlong = direction;
            if (PropShape.Turned(prop))
            {
                Vector2 localFrom = PropShape.ToLocal(prop, new Vector2(origin.X, origin.Z)), localAlong = PropShape.TurnBack(prop, new Vector2(direction.X, direction.Z));
                rayFrom = new Vector3(localFrom.X, origin.Y, localFrom.Y);
                rayAlong = new Vector3(localAlong.X, direction.Y, localAlong.Y);
            }

            if (RayBox(rayFrom, rayAlong, prop.Min, prop.Max, out float t, out Vector3 normal) && t >= from - 1e-3f && t <= nearest)
            {
                if (PropShape.Turned(prop))
                {
                    Vector2 turned = PropShape.Turn(prop, new Vector2(normal.X, normal.Z));
                    normal = new Vector3(turned.X, normal.Y, turned.Y);
                }

                nearest = t;
                hit = new RayHit(RayHitKind.Prop, t, origin + direction * t, normal, room.Index, propIndex);
                found = true;
            }
        }

        return found;
    }

    /// <summary>Slab test: where a ray enters an axis-aligned box from outside, and through which face.</summary>
    private static bool RayBox(Vector3 origin, Vector3 direction, Vector3 min, Vector3 max, out float distance, out Vector3 normal)
    {
        distance = 0f;
        normal = default;
        float enter = float.MinValue, leave = float.MaxValue;
        int enterAxis = -1;

        for (int axis = 0; axis < 3; axis++)
        {
            float o = axis == 0 ? origin.X : axis == 1 ? origin.Y : origin.Z;
            float d = axis == 0 ? direction.X : axis == 1 ? direction.Y : direction.Z;
            float low = axis == 0 ? min.X : axis == 1 ? min.Y : min.Z;
            float high = axis == 0 ? max.X : axis == 1 ? max.Y : max.Z;

            if (MathF.Abs(d) < 1e-9f)
            {
                if (o < low || o > high)
                {
                    return false;
                }

                continue;
            }

            float t0 = (low - o) / d, t1 = (high - o) / d;
            if (t0 > t1)
            {
                (t0, t1) = (t1, t0);
            }

            if (t0 > enter)
            {
                enter = t0;
                enterAxis = axis;
            }

            leave = MathF.Min(leave, t1);
            if (enter > leave)
            {
                return false;
            }
        }

        // Starting inside a box counts as no hit: a shadow ray from a prop's own face must get away.
        if (enter < 0f || enterAxis < 0)
        {
            return false;
        }

        distance = enter;
        float sign = (enterAxis == 0 ? direction.X : enterAxis == 1 ? direction.Y : direction.Z) > 0f ? -1f : 1f;
        normal = enterAxis == 0 ? new Vector3(sign, 0f, 0f) : enterAxis == 1 ? new Vector3(0f, sign, 0f) : new Vector3(0f, 0f, sign);
        return true;
    }
}
