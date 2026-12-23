using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Design;

/// <summary>The kinds of thing in a level that the designer can pick, move and delete.</summary>
public enum ThingKind
{
    /// <summary>A room.</summary>
    Room,
    /// <summary>A box prop, a pane of glass or a fuel drum.</summary>
    Prop,
    /// <summary>A pad: a start point, a guard's post.</summary>
    Pad,
    /// <summary>A fixed lamp.</summary>
    Lamp,
    /// <summary>A posed figure or a guard.</summary>
    Figure,
    /// <summary>A device: reader, lock, camera, terminal, safe and the rest.</summary>
    Device,
    /// <summary>Something to pick up.</summary>
    Item,
    /// <summary>A wall button.</summary>
    Button,
    /// <summary>A laser beam.</summary>
    Laser,
    /// <summary>A searchlight, beacon or spotlight.</summary>
    MovingLight,
    /// <summary>A ladder.</summary>
    Ladder,
    /// <summary>A portal: picked to give it a door, never moved by hand.</summary>
    Portal,
}

/// <summary>One thing in a level, by kind and id.</summary>
/// <param name="Kind">What it is.</param>
/// <param name="Id">Its stable name.</param>
public readonly record struct ThingRef(ThingKind Kind, string Id);

/// <summary>What an edit did: the level afterwards, or the level untouched and why not.</summary>
/// <param name="Level">The level after the edit; the very same one as before if it was refused.</param>
/// <param name="Problem">Why it was refused, in plain words; null if it was done.</param>
/// <param name="Made">Ids of whatever the edit added, in order.</param>
public readonly record struct Edit(LevelDef Level, string? Problem = null, IReadOnlyList<string>? Made = null)
{
    /// <summary>True if the edit was done.</summary>
    public bool Ok => Problem is null;

    /// <summary>The first thing the edit added, or an empty name.</summary>
    public string First => Made is { Count: > 0 } ? Made[0] : string.Empty;
}

/// <summary>
/// Every change the level designer can make, as a pure function from one level to the next (BRIEF §13).
/// Nothing here knows about a window or a mouse: a click is one call, and a test can make it. A change that
/// would leave a room that can't be one (not convex, no area) is refused and says why.
/// </summary>
/// <remarks>
/// Rooms are the spaces and walls are the gaps between them (D-121): after any change to rooms the joins
/// are remade by <see cref="Relink"/>, so no portal is drawn by hand or left stale. Things in rooms are in
/// <c>LevelEdit.Things.cs</c>.
/// </remarks>
public static partial class LevelEdit
{
    /// <summary>The look a new room is given until it is told otherwise.</summary>
    public static RoomLook PlainLook { get; } = new("concrete_wall", "floor_tiles", "ceiling_panels");

    /// <summary>The look of a doorway's own sides, floor and soffit.</summary>
    public static RoomLook FrameLook { get; } = new("door_frame", "deck_plate", "door_frame");

    /// <summary>The shortest shared stretch of edge that joins two rooms, in metres.</summary>
    public const float ShortestJoin = 0.05f;

    /// <summary>The least height an opening between two rooms can have, in metres.</summary>
    public const float LowestOpening = 0.05f;

    /// <summary>The widest gap between two rooms that a doorway will bridge, in metres: the thickest wall.</summary>
    public const float ThickestWall = 1.5f;

    /// <summary>Corners of different rooms nearer than this are one corner, and move together, in metres.</summary>
    public const float SameCorner = 0.02f;

    /// <summary>A level with nothing in it, to start from.</summary>
    public static LevelDef Empty(string id) => new() { Id = id, Rooms = [], Portals = [] };

    /// <summary>A name not yet used by anything of its kind: <c>room.1</c>, <c>room.2</c>, and so on.</summary>
    public static string NewId(LevelDef level, ThingKind kind, string? prefix = null)
    {
        string stem = prefix ?? kind.ToString().ToLowerInvariant();
        HashSet<string> taken = new(Ids(level, kind), StringComparer.Ordinal);
        for (int n = 1; ; n++)
        {
            string id = $"{stem}.{n}";
            if (!taken.Contains(id))
            {
                return id;
            }
        }
    }

    /// <summary>
    /// Adds a space with an outline. A convex outline is one room; one that bends inwards is cut into convex
    /// rooms, which join each other. Returns the ids of the rooms made.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="outline">The outline in plan, either way round.</param>
    /// <param name="floorY">Floor height.</param>
    /// <param name="ceilingY">Ceiling height.</param>
    /// <param name="look">Textures; the plain look if null.</param>
    /// <param name="change">An optional tweak applied to every room made, such as open sky.</param>
    /// <param name="id">A name for the room (or a stem for the pieces); a fresh one if null.</param>
    public static Edit AddRoom(
        LevelDef level, IReadOnlyList<Vector2> outline, float floorY = 0f, float ceilingY = 3f, RoomLook? look = null,
        Func<RoomDef, RoomDef>? change = null, string? id = null)
    {
        if (ceilingY <= floorY)
        {
            return new Edit(level, "The ceiling must be above the floor.");
        }

        List<List<Vector2>> pieces = Polygons.SplitConvex(outline);
        if (pieces.Count == 0)
        {
            return new Edit(level, "That outline can't be a floor: it crosses itself or has no area.");
        }

        if (id is not null && pieces.Count == 1 && level.Rooms.Any(room => room.Id == id))
        {
            return new Edit(level, $"There is already a room called '{id}'.");
        }

        List<RoomDef> rooms = [.. level.Rooms];
        List<string> made = [];
        LevelDef growing = level;
        foreach (List<Vector2> piece in pieces)
        {
            string name = id is not null && pieces.Count == 1 ? id : NewId(growing, ThingKind.Room, id);
            RoomDef room = new()
            {
                Id = name,
                Outline = [.. piece],
                FloorY = floorY,
                CeilingY = ceilingY,
                FloorAnchor = piece[0],
                Look = look ?? PlainLook,
            };
            rooms.Add(change is null ? room : change(room) with { Id = name });
            made.Add(name);
            growing = growing with { Rooms = [.. rooms] };
        }

        return new Edit(Relink(growing), Made: made);
    }

    /// <summary>Adds a rectangular room between two opposite corners.</summary>
    public static Edit AddBox(
        LevelDef level, Vector2 corner, Vector2 opposite, float floorY = 0f, float ceilingY = 3f, RoomLook? look = null,
        Func<RoomDef, RoomDef>? change = null, string? id = null)
    {
        Vector2 min = Vector2.Min(corner, opposite), max = Vector2.Max(corner, opposite);
        return AddRoom(level, [min, new Vector2(max.X, min.Y), max, new Vector2(min.X, max.Y)], floorY, ceilingY, look, change, id);
    }

    /// <summary>
    /// Changes a room's own settings: heights, slope, textures, light, fog, open sky, rails. The outline is
    /// changed by the corner and wall tools, not here. Joins are remade, since heights decide them.
    /// </summary>
    public static Edit ChangeRoom(LevelDef level, string roomId, Func<RoomDef, RoomDef> change)
    {
        int index = RoomIndex(level, roomId);
        if (index < 0)
        {
            return new Edit(level, $"There is no room '{roomId}'.");
        }

        RoomDef changed = change(level.Rooms[index]) with { Id = roomId, Outline = level.Rooms[index].Outline };
        if (!changed.OpenSky && changed.CeilingY <= HighestFloor(changed))
        {
            return new Edit(level, "The ceiling must be above the floor.");
        }

        List<RoomDef> rooms = [.. level.Rooms];
        rooms[index] = changed;
        return new Edit(Relink(level with { Rooms = rooms }));
    }

    /// <summary>
    /// Moves a corner of a room. Corners of other rooms at the same point, on the same storey, move with it,
    /// so rooms that were joined stay joined. Refused if any room would stop being convex.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="roomId">The room.</param>
    /// <param name="corner">Which corner of its outline.</param>
    /// <param name="to">Where to put it, in plan.</param>
    /// <param name="together">False to move this room's corner alone.</param>
    public static Edit MoveCorner(LevelDef level, string roomId, int corner, Vector2 to, bool together = true)
    {
        int index = RoomIndex(level, roomId);
        if (index < 0 || corner < 0 || corner >= level.Rooms[index].Outline.Length)
        {
            return new Edit(level, $"Room '{roomId}' has no such corner.");
        }

        Vector2 from = level.Rooms[index].Outline[corner];
        return MovePoints(level, index, together, point => Vector2.Distance(point, from) <= SameCorner ? to : point);
    }

    /// <summary>
    /// Moves a wall of a room sideways, keeping it parallel to itself. Corners of other rooms that lie on
    /// the wall, on the same storey, move with it: a joined room is stretched, and a doorway in the wall
    /// gets longer or shorter instead of being left behind.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="roomId">The room.</param>
    /// <param name="edge">Which wall: edge i runs from outline point i to i+1.</param>
    /// <param name="outwards">How far to move it, in metres: positive makes the room bigger.</param>
    /// <param name="together">False to move this room's wall alone.</param>
    public static Edit MoveWall(LevelDef level, string roomId, int edge, float outwards, bool together = true)
    {
        int index = RoomIndex(level, roomId);
        if (index < 0 || edge < 0 || edge >= level.Rooms[index].Outline.Length)
        {
            return new Edit(level, $"Room '{roomId}' has no such wall.");
        }

        Room room = new(-1, level.Rooms[index]);
        RoomEdge wall = room.Edges[edge];
        Vector2 shift = -wall.InwardNormal * outwards;
        return MovePoints(level, index, together, point => Polygons.DistanceToSegment(point, wall.A, wall.B) <= SameCorner ? point + shift : point);
    }

    /// <summary>Moves a whole room, and everything in it, across the floor and up or down.</summary>
    public static Edit MoveRoom(LevelDef level, string roomId, Vector3 by)
    {
        int index = RoomIndex(level, roomId);
        if (index < 0)
        {
            return new Edit(level, $"There is no room '{roomId}'.");
        }

        Vector2 plan = new(by.X, by.Z);
        RoomDef room = level.Rooms[index];
        List<RoomDef> rooms = [.. level.Rooms];
        rooms[index] = room with
        {
            Outline = [.. room.Outline.Select(point => point + plan)],
            FloorAnchor = room.FloorAnchor + plan,
            FloorY = room.FloorY + by.Y,
            CeilingY = room.CeilingY + by.Y,
        };
        return new Edit(Relink(MoveContents(level with { Rooms = rooms }, roomId, by)));
    }

    /// <summary>Deletes a room and everything in it.</summary>
    public static Edit DeleteRoom(LevelDef level, string roomId)
    {
        if (RoomIndex(level, roomId) < 0)
        {
            return new Edit(level, $"There is no room '{roomId}'.");
        }

        LevelDef without = DeleteContents(level, roomId) with { Rooms = [.. level.Rooms.Where(room => room.Id != roomId)] };
        return new Edit(Relink(without));
    }

    /// <summary>
    /// Remakes every join between rooms. Two rooms that touch along a stretch of edge, with heights that
    /// overlap there, get an open portal from the higher floor to the lower ceiling. A door stays with the
    /// portal between the same two rooms. Nothing else in the level changes.
    /// </summary>
    public static LevelDef Relink(LevelDef level)
    {
        Room[] rooms = [.. level.Rooms.Select(def => new Room(-1, def))];
        List<PortalDef> portals = [];
        HashSet<string> used = new(StringComparer.Ordinal);
        for (int i = 0; i < rooms.Length; i++)
        {
            for (int j = i + 1; j < rooms.Length; j++)
            {
                Room a = rooms[i], b = rooms[j];
                if (a.BoundsMax.X < b.BoundsMin.X - SameCorner || b.BoundsMax.X < a.BoundsMin.X - SameCorner
                    || a.BoundsMax.Y < b.BoundsMin.Y - SameCorner || b.BoundsMax.Y < a.BoundsMin.Y - SameCorner)
                {
                    continue;
                }

                foreach (RoomEdge edgeA in a.Edges)
                {
                    foreach (RoomEdge edgeB in b.Edges)
                    {
                        if (!SharedSpan(edgeA, edgeB, out Vector2 from, out Vector2 to))
                        {
                            continue;
                        }

                        float sill = MathF.Max(MathF.Max(a.FloorAt(from), a.FloorAt(to)), MathF.Max(b.FloorAt(from), b.FloorAt(to)));
                        float head = MathF.Min(HeadOf(a.Def), HeadOf(b.Def));
                        if (head - sill < LowestOpening)
                        {
                            continue;
                        }

                        PortalDef? old = OldPortal(level, a.Def.Id, b.Def.Id, from, to);
                        string id = old is not null && used.Add(old.Id) ? old.Id : FreshPortalId(a.Def.Id, b.Def.Id, used);
                        portals.Add(new PortalDef { Id = id, RoomA = a.Def.Id, RoomB = b.Def.Id, A = from, B = to, SillY = sill, HeadY = head, Door = old?.Door });
                    }
                }
            }
        }

        return level with { Portals = portals };
    }

    /// <summary>
    /// Cuts a doorway through the wall between two rooms that face each other across a gap: a small room
    /// fills the gap (two halves when there is a door, which sits between them). The same shape the rig's
    /// own doorways have.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="roomA">Room on one side.</param>
    /// <param name="roomB">Room on the other.</param>
    /// <param name="at">A plan point roughly at the middle of the doorway.</param>
    /// <param name="width">Width of the opening.</param>
    /// <param name="height">Height of the opening above its floor.</param>
    /// <param name="door">The door, or null for an open doorway.</param>
    /// <param name="sill">How far above the floor the opening starts: 0 for a doorway, more for a window or a vent.</param>
    /// <param name="look">Textures for the doorway's own sides; the frame look if null.</param>
    public static Edit AddDoorway(
        LevelDef level, string roomA, string roomB, Vector2 at, float width = 1.2f, float height = 2.1f, DoorDef? door = null,
        float sill = 0f, RoomLook? look = null)
    {
        int indexA = RoomIndex(level, roomA), indexB = RoomIndex(level, roomB);
        if (indexA < 0 || indexB < 0 || indexA == indexB)
        {
            return new Edit(level, "A doorway needs two different rooms.");
        }

        Room a = new(-1, level.Rooms[indexA]), b = new(-1, level.Rooms[indexB]);
        foreach (RoomEdge edgeA in a.Edges)
        {
            foreach (RoomEdge edgeB in b.Edges)
            {
                // Facing each other: opposite inward normals, B's edge a wall's thickness outside A's.
                float gap = Vector2.Dot(edgeB.A - edgeA.A, -edgeA.InwardNormal);
                bool facing = Vector2.Dot(edgeA.InwardNormal, edgeB.InwardNormal) < -0.999f;
                if (!facing || gap < ShortestJoin || gap > ThickestWall)
                {
                    continue;
                }

                float middle = Vector2.Dot(at - edgeA.A, edgeA.Direction), bMiddle = Vector2.Dot(at - edgeB.A, edgeB.Direction);
                float half = width / 2f;
                if (middle - half < -Level.OnEdgeTolerance || middle + half > edgeA.Length + Level.OnEdgeTolerance
                    || bMiddle - half < -Level.OnEdgeTolerance || bMiddle + half > edgeB.Length + Level.OnEdgeTolerance)
                {
                    continue;
                }

                Vector2 outward = -edgeA.InwardNormal;
                Vector2 left = edgeA.A + edgeA.Direction * (middle - half), right = edgeA.A + edgeA.Direction * (middle + half);
                float floor = MathF.Max(a.FloorAt(left), b.FloorAt(left + outward * gap)) + sill;
                string name = $"door.{roomA}.{roomB}";
                if (level.Rooms.Any(room => room.Id == name || room.Id == name + ".a"))
                {
                    name = NewId(level, ThingKind.Room, name);
                }

                RoomDef Slice(string id, float near, float far) => new()
                {
                    Id = id,
                    Outline = [left + outward * near, right + outward * near, right + outward * far, left + outward * far],
                    FloorY = floor,
                    CeilingY = floor + height,
                    FloorAnchor = left + outward * near,
                    Look = look ?? FrameLook,
                    Ambient = Vector3.Lerp(a.Def.Ambient, b.Def.Ambient, 0.5f),
                    Fog = a.Def.Fog,
                    LightCell = a.Def.LightCell,
                    TextureMetres = a.Def.TextureMetres,
                };

                if (door is null)
                {
                    LevelDef open = Relink(level with { Rooms = [.. level.Rooms, Slice(name, 0f, gap)] });
                    return new Edit(open, Made: [name]);
                }

                string nearHalf = name + ".a", farHalf = name + ".b";
                LevelDef halves = Relink(level with { Rooms = [.. level.Rooms, Slice(nearHalf, 0f, gap / 2f), Slice(farHalf, gap / 2f, gap)] });
                return new Edit(WithDoor(halves, nearHalf, farHalf, door), Made: [nearHalf, farHalf]);
            }
        }

        return new Edit(level, $"Rooms '{roomA}' and '{roomB}' don't face each other across a wall there. Leave a wall's thickness between them (up to {ThickestWall} m).");
    }

    /// <summary>Puts a door in a portal, changes the one there, or takes it out (null).</summary>
    public static Edit SetDoor(LevelDef level, string portalId, DoorDef? door)
    {
        if (!level.Portals.Any(portal => portal.Id == portalId))
        {
            return new Edit(level, $"There is no portal '{portalId}'.");
        }

        return new Edit(level with { Portals = [.. level.Portals.Select(portal => portal.Id == portalId ? portal with { Door = door } : portal)] });
    }

    /// <summary>
    /// Adds a flight of steps as a run of thin rooms, each a step higher (or lower, with a negative rise).
    /// They join each other and whatever they touch at each end.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="corner">Plan corner where the flight starts.</param>
    /// <param name="along">Plan direction of travel.</param>
    /// <param name="width">Width in metres, to the right of the direction of travel.</param>
    /// <param name="count">Number of steps.</param>
    /// <param name="tread">Depth of each step.</param>
    /// <param name="baseY">Floor height before the first step.</param>
    /// <param name="rise">Height of each step.</param>
    /// <param name="ceilingY">Ceiling height over the whole flight.</param>
    /// <param name="look">Textures; the plain look if null.</param>
    /// <param name="id">A stem for the steps' names; a fresh one if null.</param>
    public static Edit AddSteps(
        LevelDef level, Vector2 corner, Vector2 along, float width, int count, float tread, float baseY, float rise, float ceilingY,
        RoomLook? look = null, string? id = null)
    {
        if (count < 1 || count > 200 || tread <= 0f || width <= 0f || along.LengthSquared() < 1e-6f)
        {
            return new Edit(level, "Steps need a direction, a width, a tread and a number from 1 to 200.");
        }

        Vector2 forward = Vector2.Normalize(along);
        Vector2 across = new(-forward.Y, forward.X);
        string stem = id ?? NewId(level, ThingKind.Room, "steps");
        List<RoomDef> rooms = [.. level.Rooms];
        List<string> made = [];
        for (int k = 0; k < count; k++)
        {
            Vector2 near = corner + forward * (tread * k), far = corner + forward * (tread * (k + 1));
            float floor = baseY + rise * (k + 1);
            if (ceilingY <= floor)
            {
                return new Edit(level, "The steps would climb through their own ceiling.");
            }

            string name = $"{stem}.{k + 1}";
            rooms.Add(new RoomDef
            {
                Id = name, Outline = [near, far, far + across * width, near + across * width], FloorY = floor, CeilingY = ceilingY,
                FloorAnchor = near, Look = look ?? PlainLook,
            });
            made.Add(name);
        }

        return new Edit(Relink(level with { Rooms = rooms }), Made: made);
    }

    /// <summary>The room a point is in: inside its outline and between its floor and its top. Null if none.</summary>
    public static string? RoomAt(LevelDef level, Vector3 point)
    {
        string? best = null;
        float nearest = float.MaxValue;
        Vector2 plan = new(point.X, point.Z);
        foreach (RoomDef def in level.Rooms)
        {
            Room room = new(-1, def);
            float floor = room.FloorAt(plan);
            if (!room.ContainsPlan(plan, Level.OnEdgeTolerance) || point.Y < floor - Level.BelowFloorTolerance || point.Y > room.Top)
            {
                continue;
            }

            // Where storeys overlap, the floor nearest under the point is the one it stands on.
            if (point.Y - floor < nearest)
            {
                nearest = point.Y - floor;
                best = def.Id;
            }
        }

        return best;
    }

    /// <summary>Position of a room in the level's list, or −1.</summary>
    public static int RoomIndex(LevelDef level, string roomId)
    {
        for (int i = 0; i < level.Rooms.Count; i++)
        {
            if (level.Rooms[i].Id == roomId)
            {
                return i;
            }
        }

        return -1;
    }

    private static float HeadOf(RoomDef room) => room.OpenSky ? Level.OpenSkyHead : room.CeilingY;

    private static float HighestFloor(RoomDef room) => new Room(-1, room).FloorMax;

    /// <summary>
    /// Moves outline points of a room, and of rooms on the same storey when moving together, by a rule; then
    /// checks every room it touched is still a room.
    /// </summary>
    private static Edit MovePoints(LevelDef level, int index, bool together, Func<Vector2, Vector2> rule)
    {
        Room moved = new(-1, level.Rooms[index]);
        List<RoomDef> rooms = [.. level.Rooms];
        for (int i = 0; i < rooms.Count; i++)
        {
            if (i != index && (!together || !SameStorey(moved, new Room(-1, rooms[i]))))
            {
                continue;
            }

            RoomDef room = rooms[i];
            Vector2[] outline = [.. room.Outline.Select(rule)];
            if (outline.AsSpan().SequenceEqual(room.Outline))
            {
                continue;
            }

            if (Polygons.Tidy(outline).Count != outline.Length || !Polygons.IsConvex(outline) || MathF.Abs(Polygons.SignedArea(outline)) < Polygons.SmallestArea)
            {
                return new Edit(level, $"That would leave room '{room.Id}' bent inwards or with no floor.");
            }

            // The floor's height is fixed where the anchor is; keep the anchor on the corner it was on.
            int anchor = Array.FindIndex(room.Outline, point => Vector2.Distance(point, room.FloorAnchor) <= SameCorner);
            rooms[i] = room with { Outline = outline, FloorAnchor = anchor >= 0 ? outline[anchor] : room.FloorAnchor };
        }

        return new Edit(Relink(level with { Rooms = rooms }));
    }

    /// <summary>Whether two rooms' heights overlap or touch: they are on the same storey, and a shared corner is one corner.</summary>
    private static bool SameStorey(Room a, Room b) =>
        a.FloorMin <= HeadOf(b.Def) + SameCorner && b.FloorMin <= HeadOf(a.Def) + SameCorner;

    /// <summary>The stretch two edges share, if they lie on the same line.</summary>
    private static bool SharedSpan(RoomEdge a, RoomEdge b, out Vector2 from, out Vector2 to)
    {
        from = to = default;
        if (MathF.Abs(Vector2.Dot(b.A - a.A, a.InwardNormal)) > Level.OnEdgeTolerance
            || MathF.Abs(Vector2.Dot(b.B - a.A, a.InwardNormal)) > Level.OnEdgeTolerance)
        {
            return false;
        }

        float s0 = Vector2.Dot(b.A - a.A, a.Direction), s1 = Vector2.Dot(b.B - a.A, a.Direction);
        float low = MathF.Max(0f, MathF.Min(s0, s1)), high = MathF.Min(a.Length, MathF.Max(s0, s1));
        if (high - low < ShortestJoin)
        {
            return false;
        }

        from = a.A + a.Direction * low;
        to = a.A + a.Direction * high;
        return true;
    }

    /// <summary>The portal that joined the same two rooms along an overlapping stretch before, if any: its door and name carry over.</summary>
    private static PortalDef? OldPortal(LevelDef level, string roomA, string roomB, Vector2 from, Vector2 to)
    {
        Vector2 middle = (from + to) / 2f;
        foreach (PortalDef portal in level.Portals)
        {
            bool samePair = (portal.RoomA == roomA && portal.RoomB == roomB) || (portal.RoomA == roomB && portal.RoomB == roomA);
            if (samePair && Polygons.DistanceToSegment(middle, portal.A, portal.B) <= ShortestJoin + Vector2.Distance(from, to) / 2f)
            {
                return portal;
            }
        }

        return null;
    }

    private static string FreshPortalId(string roomA, string roomB, HashSet<string> used)
    {
        string id = $"{roomA}|{roomB}";
        for (int n = 2; !used.Add(id); n++)
        {
            id = $"{roomA}|{roomB}#{n}";
        }

        return id;
    }

    private static LevelDef WithDoor(LevelDef level, string roomA, string roomB, DoorDef door) => level with
    {
        Portals =
        [
            .. level.Portals.Select(portal =>
                (portal.RoomA == roomA && portal.RoomB == roomB) || (portal.RoomA == roomB && portal.RoomB == roomA) ? portal with { Door = door } : portal),
        ],
    };
}
