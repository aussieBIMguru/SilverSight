using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Design;

// Ways through walls and up: doorways and windows cut across a wall's thickness, doors hung on joins, steps.
public static partial class LevelEdit
{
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
}
