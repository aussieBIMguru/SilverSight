using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The caves' own shape and light. They are laid as boxes, so rock is grown over the boxes by rule: the corner where a wall
// meets the roof is filled in two steps, buttresses stand out of the walls, and stone hangs from the roofs. Nothing grows
// within a pace or two of a doorway or of anywhere somebody stands (LevelBuilder.Standing). The work lamps are by hand.
public static partial class Underworks
{
    /// <summary>How near a doorway, and how near anywhere somebody stands, rock may be grown, in metres.</summary>
    private const float ClearOfDoors = 2f, ClearOfPeople = 1.6f;

    private static readonly Vector3 WorkLight = new(1.5f, 1.05f, 0.58f), FloodLight = new(1.05f, 1.15f, 1.3f), StripLight = new(0.76f, 0.86f, 0.84f), GrowLight = new(1.15f, 0.55f, 1.05f), Warning = new(1.15f, 0.22f, 0.12f), Moon = new(0.34f, 0.4f, 0.58f), DeepGlow = new(0.2f, 0.34f, 0.52f);

    /// <summary>Which wall of a room a run of rock is along.</summary>
    private enum Wall
    {
        North, South, West, East,
    }

    /// <summary>The walls that rock is grown along: only where there is a wall, and not an opening into the next cave.</summary>
    private static readonly (string Room, Wall Wall, float From, float To)[] RockRuns =
    [
        (FirstWest, Wall.North, 32f, 40f), (FirstWest, Wall.South, 26.3f, 30f), (FirstWest, Wall.South, 38f, 40f), (FirstWest, Wall.West, -8f, 14f),
        (FirstEast, Wall.South, 40f, 56f), (FirstEast, Wall.East, -5f, 18f), (FirstShelf, Wall.North, 40f, 54f),
        (RavineNear, Wall.North, 78f, 84f), (RavineNear, Wall.South, 78f, 84f), (RavineNear, Wall.West, 18f, 36f), (RavineFar, Wall.North, 111f, 118f), (RavineFar, Wall.South, 111f, 118f), (RavineFar, Wall.East, 18f, 36f),
        (Pumps, Wall.North, 130f, 143f), (Pumps, Wall.North, 149f, 156f), (Pumps, Wall.South, 130f, 156f), (Pumps, Wall.West, 53f, 60f), (Pumps, Wall.West, 65f, 74f),
        (Generators, Wall.North, 156f, 174f), (Generators, Wall.South, 156f, 174f), (Generators, Wall.East, 57f, 62f), (Generators, Wall.East, 67f, 78f),
        (GreatNear, Wall.North, 182f, 192f), (GreatNear, Wall.South, 182f, 192f), (GreatNear, Wall.West, 50f, 62f), (GreatNear, Wall.West, 67f, 84f),
        (GreatFar, Wall.North, 219f, 224f), (GreatFar, Wall.South, 216f, 224f), (GreatFar, Wall.East, 50f, 84f), (GreatLedge, Wall.North, 196f, 216f),
        (ArenaNear, Wall.North, 278.3f, 294f), (ArenaNear, Wall.South, 278.3f, 286f), (ArenaNear, Wall.South, 290f, 294f), (ArenaNear, Wall.West, 52f, 86f),
        (ArenaFar, Wall.North, 304f, 314f), (ArenaFar, Wall.South, 304f, 314f), (ArenaFar, Wall.East, 52f, 86f),
    ];

    /// <summary>The ends of the chasms, where the rock goes down out of the light: ribs of it, all the way.</summary>
    private static readonly (string Room, Wall Wall, float From, float To)[] DeepRuns =
    [
        ("ravine.n", Wall.North, 84f, 111f), ("ravine.s", Wall.South, 84f, 111f), ("great.pit.s", Wall.South, 192f, 216f), (ArenaPit, Wall.North, 294f, 304f), (ArenaPit, Wall.South, 294f, 304f),
    ];

    private static float Chance(int i, int salt)
    {
        uint hash = (uint)(i * 73856093) ^ (uint)(salt * 83492791);
        hash ^= hash >> 13;
        hash *= 0x5bd1e995u;
        hash ^= hash >> 15;
        return (hash & 0xFFFFFF) / 16777216f;
    }

    private static void BuildRock(LevelBuilder b)
    {
        Vector2[] doors = [new(26.15f, 3f), new(56.15f, 8f), new(77.85f, 27f), new(118.15f, 25.5f), ServerBlockDoor, ArenaDoor, SecretDoor];
        Vector2[] standing = [.. b.Standing.Select(at => new Vector2(at.X, at.Z))];
        bool Clear(Vector2 at, float half) => doors.All(door => Vector2.Distance(door, at) > ClearOfDoors + half) && standing.All(who => Vector2.Distance(who, at) > ClearOfPeople + half);

        for (int run = 0; run < RockRuns.Length; run++)
        {
            (string room, Wall wall, float from, float to) = RockRuns[run];
            Haunch(b, room, wall, from, to, run);
            Buttresses(b, room, wall, from, to, run, Clear);
        }

        for (int run = 0; run < DeepRuns.Length; run++)
        {
            (string room, Wall wall, float from, float to) = DeepRuns[run];
            RoomDef def = b.RoomOf(room)!;
            int piece = 0;
            for (float at = from + 0.6f; at < to - 3f; at += 3.2f + Chance(piece, run + 700) * 2.4f)
            {
                float wide = 1.4f + Chance(piece, run + 710) * 1.4f, deep = 0.6f + Chance(piece, run + 720) * 1f;
                Along(b, $"{room}.rib.{run}.{++piece}", room, wall, at, at + wide, deep, def.FloorY, def.CeilingY, 3f);
            }
        }

        Hanging(b, Clear);
        RopeHoles(b);
        Boulders(b);
        LightCaves(b);
    }

    /// <summary>A piece of rock against a wall: along it from one place to another, so deep, and between two heights.</summary>
    private static void Along(LevelBuilder b, string id, string room, Wall wall, float from, float to, float deep, float low, float high, float metres)
    {
        RoomDef def = b.RoomOf(room)!;
        Vector2 min = def.Outline[0], max = def.Outline[2];
        (float x0, float z0, float x1, float z1) = wall switch
        {
            Wall.North => (from, min.Y, to, min.Y + deep),
            Wall.South => (from, max.Y - deep, to, max.Y),
            Wall.West => (min.X, from, min.X + deep, to),
            _ => (max.X - deep, from, max.X, to),
        };
        b.Prop(id, room, new Vector3(x0, low, z0), new Vector3(x1, high, z1), Stone, metres);
    }

    /// <summary>Fills the corner between a wall and the roof, in two steps, in lengths of their own depth: from below it is a curve and not a right angle.</summary>
    private static void Haunch(LevelBuilder b, string room, Wall wall, float from, float to, int salt)
    {
        float roof = b.RoomOf(room)!.CeilingY;
        int piece = 0;
        for (float at = from; at < to - 0.4f; piece++)
        {
            float next = MathF.Min(at + 2.6f + Chance(piece, salt) * 3.4f, to), deep = 1f + Chance(piece, salt + 100) * 1.1f, tall = 0.9f + Chance(piece, salt + 200) * 0.9f;
            Along(b, $"{room}.haunch.{salt}.{piece}.a", room, wall, at, next, deep, roof - tall, roof, 3f);
            Along(b, $"{room}.haunch.{salt}.{piece}.b", room, wall, at, next, deep * 0.5f, roof - tall * 2f, roof - tall, 3f);
            at = next;
        }
    }

    /// <summary>Stone standing out of a wall from the floor up, wider at its foot.</summary>
    private static void Buttresses(LevelBuilder b, string room, Wall wall, float from, float to, int salt, Func<Vector2, float, bool> clear)
    {
        RoomDef def = b.RoomOf(room)!;
        Vector2 min = def.Outline[0], max = def.Outline[2];
        int piece = 0;
        for (float at = from + Chance(0, salt + 300) * 1.5f; at < to - 1f; at += 3f + Chance(piece, salt + 310) * 2.6f)
        {
            piece++;
            float wide = MathF.Min(0.9f + Chance(piece, salt + 320) * 1.2f, to - at), deep = 0.35f + Chance(piece, salt + 330) * 0.55f, foot = 0.7f + Chance(piece, salt + 340) * 1.3f, middle = at + wide / 2f;
            Vector2 where = wall switch
            {
                Wall.North => new Vector2(middle, min.Y),
                Wall.South => new Vector2(middle, max.Y),
                Wall.West => new Vector2(min.X, middle),
                _ => new Vector2(max.X, middle),
            };
            if (!clear(where, wide / 2f))
            {
                continue;
            }

            Along(b, $"{room}.rib.{salt}.{piece}", room, wall, at + wide * 0.15f, at + wide * 0.85f, deep, def.FloorY, def.CeilingY, 3f);
            Along(b, $"{room}.rib.{salt}.{piece}.foot", room, wall, at, at + wide, deep + 0.35f, def.FloorY, def.FloorY + foot, 3f);
        }
    }

    /// <summary>Stone hanging from the roofs of the high caves, well over anybody's head and out of the way of the ropes.</summary>
    private static void Hanging(LevelBuilder b, Func<Vector2, float, bool> clear)
    {
        string[] rooms = [FirstWest, FirstEast, RavineNear, "ravine.n", "ravine.s", RavineFar, BridgePier, Pumps, Generators, GreatNear, GreatIsland, GreatFar, "great.pit.n", "great.pit.s", ArenaNear, ArenaPit, ArenaFar];
        for (int r = 0; r < rooms.Length; r++)
        {
            RoomDef def = b.RoomOf(rooms[r])!;
            Vector2 min = def.Outline[0], size = def.Outline[2] - min;
            int count = Math.Clamp((int)(size.X * size.Y / 34f), 2, 12);
            for (int i = 0; i < count; i++)
            {
                float wide = 0.5f + Chance(i, r + 400) * 0.9f, drop = 0.8f + Chance(i, r + 410) * 2.6f;
                Vector2 at = min + new Vector2(1.6f) + new Vector2(Chance(i, r + 420) * (size.X - 3.2f), Chance(i, r + 430) * (size.Y - 3.2f));
                if (!clear(at, wide))
                {
                    continue;
                }

                string id = $"{rooms[r]}.hang.{i + 1}";
                Vector3 low = new(at.X, def.CeilingY - drop, at.Y);
                b.Prop(id, rooms[r], low - new Vector3(wide / 2f, 0f, wide / 2f), new Vector3(at.X + wide / 2f, def.CeilingY, at.Y + wide / 2f), Stone, 2f, Chance(i, r + 440) * 60f);
                b.Prop($"{id}.tip", rooms[r], low - new Vector3(wide * 0.22f, drop * 0.45f, wide * 0.22f), low + new Vector3(wide * 0.22f, 0f, wide * 0.22f), Stone, 1.4f, Chance(i, r + 450) * 60f);
            }
        }
    }

    /// <summary>A fallen piece of the roof, in two lumps: something to get behind.</summary>
    private static void Boulder(LevelBuilder b, string room, float x, float z, float wide, float deep, float high, float yaw)
    {
        float y = b.RoomOf(room)!.FloorY;
        string id = $"{room}.boulder.{x:0}.{z:0}";
        b.Prop(id, room, new Vector3(x - wide / 2f, y, z - deep / 2f), new Vector3(x + wide / 2f, y + high * 0.72f, z + deep / 2f), Stone, 2f, yaw);
        b.Prop($"{id}.top", room, new Vector3(x - wide * 0.36f, y + high * 0.72f, z - deep * 0.36f), new Vector3(x + wide * 0.36f, y + high, z + deep * 0.36f), Stone, 1.6f, yaw + 21f);
    }

    private static void Boulders(LevelBuilder b)
    {
        // The first cavern: something every few paces from the door to the far side.
        Boulder(b, FirstWest, 31.2f, 6.4f, 1.9f, 1.3f, 1.35f, 12f);
        Boulder(b, FirstWest, 33.6f, -2.2f, 2.1f, 1.5f, 1.5f, -20f);
        Boulder(b, FirstWest, 37.6f, 3.4f, 1.6f, 2f, 1.3f, 8f);
        Boulder(b, FirstEast, 42.6f, 11f, 1.5f, 2.2f, 1.4f, 14f);
        Boulder(b, FirstEast, 48.6f, 6.6f, 1.5f, 2f, 1.3f, -9f);
        Boulder(b, FirstEast, 45f, -1.6f, 2.2f, 1.4f, 1.6f, 25f);
        Boulder(b, FirstEast, 52.2f, 14.6f, 2f, 1.6f, 1.9f, 30f);

        // Either side of the ravine, and on the pier.
        Boulder(b, RavineNear, 82.4f, 23.6f, 1.4f, 1.9f, 1.3f, 6f);
        Boulder(b, RavineNear, 82.3f, 31.6f, 1.3f, 2f, 1.3f, -10f);
        Boulder(b, BridgePier, 98.4f, 23.8f, 2.2f, 1.5f, 1.8f, 15f);
        Boulder(b, BridgePier, 96f, 30.6f, 1.3f, 1.6f, 1.25f, -8f);
        Boulder(b, RavineFar, 112.9f, 29.9f, 1.2f, 1.7f, 1.25f, 5f);
        Boulder(b, RavineFar, 113.2f, 23.6f, 1.3f, 1.5f, 1.25f, -12f);

        // The great cavern: both rims, and the island.
        Boulder(b, GreatNear, 188f, 66.6f, 1.4f, 2f, 1.3f, 10f);
        Boulder(b, GreatNear, 185f, 57f, 2f, 1.6f, 1.6f, -18f);
        Boulder(b, GreatNear, 187.4f, 75f, 1.8f, 2.2f, 1.7f, 22f);
        Boulder(b, GreatIsland, 205.4f, 65f, 1.7f, 1.4f, 1.3f, 0f);
        Boulder(b, GreatIsland, 206.6f, 59.4f, 1.3f, 1.8f, 1.3f, 14f);
        Boulder(b, GreatIsland, 201.6f, 73.6f, 1.6f, 1.3f, 1.3f, -9f);
        Boulder(b, GreatFar, 218.8f, 57.6f, 1.5f, 1.9f, 1.3f, 8f);
        Boulder(b, GreatFar, 219f, 76.4f, 1.4f, 1.9f, 1.3f, -11f);

        // Our side of the arena: low enough to shoot over, near enough to each other to run between.
        Boulder(b, ArenaNear, 284.4f, 60.6f, 1.6f, 2.4f, 1.35f, 6f);
        Boulder(b, ArenaNear, 290.4f, 56.6f, 1.4f, 2.4f, 1.35f, -8f);
        // Off the line from the door to where Sparrow steps out, so that it is seen.
        Boulder(b, ArenaNear, 290.6f, 63.2f, 1.4f, 2.6f, 1.35f, 4f);
        Boulder(b, ArenaNear, 285f, 70.6f, 1.6f, 2.4f, 1.35f, -12f);
        Boulder(b, ArenaNear, 290.2f, 74.6f, 1.4f, 2.6f, 1.35f, 9f);
        Boulder(b, ArenaNear, 283f, 79.6f, 1.6f, 2.2f, 1.35f, -5f);

        // The far side: what Sparrow goes between, taller than a head, and something low for the rest of them.
        for (int i = 0; i < SparrowCover.Length; i++)
        {
            (float x, float z) = SparrowCover[i];
            b.Prop($"arena.block.{i + 1}", ArenaFar, new Vector3(x, LowerY, z), new Vector3(x + SparrowBlockDeep, LowerY + SparrowBlockHigh, z + SparrowBlockWide), "concrete_wall", 2f);
            b.Prop($"arena.block.{i + 1}.cap", ArenaFar, new Vector3(x - 0.06f, LowerY + SparrowBlockHigh, z - 0.06f), new Vector3(x + SparrowBlockDeep + 0.06f, LowerY + SparrowBlockHigh + 0.12f, z + SparrowBlockWide + 0.06f), "hazard_stripes", 0.8f);
        }

        // Lips of rock round the door nobody admits to, of the kind there is all along the wall: its edges are lost among them.
        b.Prop("arena.secret.w", ArenaNear, new Vector3(286.1f, LowerY, 85.55f), new Vector3(287.04f, LowerY + 3.5f, 86f), Stone, 3f);
        b.Prop("arena.secret.e", ArenaNear, new Vector3(288.96f, LowerY, 85.6f), new Vector3(289.8f, LowerY + 4.2f, 86f), Stone, 3f);
        b.Prop("arena.secret.top", ArenaNear, new Vector3(287.04f, LowerY + 2.56f, 85.7f), new Vector3(288.96f, LowerY + 3.3f, 86f), Stone, 3f);

        // A wall of rock across most of each alcove: in at the far end, and out of sight.
        b.Prop("arena.alcove.n", AlcoveNorth, new Vector3(314f, LowerY, 51.4f), new Vector3(321.6f, LowerY + 4f, 52f), Stone, 3f);
        b.Prop("arena.alcove.s", AlcoveSouth, new Vector3(314f, LowerY, 86f), new Vector3(321.6f, LowerY + 4f, 86.6f), Stone, 3f);

        Boulder(b, ArenaFar, 311.4f, 59.6f, 1.3f, 1.7f, 1.2f, 10f);
        Boulder(b, ArenaFar, 311.6f, 74.6f, 1.3f, 1.7f, 1.2f, -10f);
        Boulder(b, ArenaFar, 311.2f, 82.6f, 1.3f, 1.7f, 1.2f, 5f);
    }

    /// <summary>A lamp on a stand, of the kind left where people are still building.</summary>
    private static void WorkLamp(LevelBuilder b, string room, float x, float z, float reach = 10.5f, float bright = 1.75f)
    {
        float y = b.RoomOf(room)!.FloorY;
        string id = $"{room}.lamp.{x:0}.{z:0}";
        b.Prop($"{id}.foot", room, new Vector3(x - 0.3f, y, z - 0.3f), new Vector3(x + 0.3f, y + 0.08f, z + 0.3f), "metal_panel", 0.6f);
        b.Prop($"{id}.post", room, new Vector3(x - 0.04f, y + 0.08f, z - 0.04f), new Vector3(x + 0.04f, y + 2.1f, z + 0.04f), "metal_panel", 0.4f);
        // Scenery, as a thing in a glowing texture is only drawn alight as that: the head used to look switched off.
        b.Scenery($"{id}.head", room, new Vector3(x - 0.24f, y + 2.1f, z - 0.24f), new Vector3(x + 0.24f, y + 2.4f, z + 0.24f), "lamp_white_glow", 0.5f);
        b.BareLamp(id, room, new Vector3(x, y + 2.75f, z), WorkLight * bright, reach);
    }

    private static void LightCaves(LevelBuilder b)
    {
        foreach ((string room, float x, float z) in ((string, float, float)[])
        [
            (FirstWest, 29.4f, 11.4f), (FirstWest, 38.6f, -6.4f), (FirstEast, 54.4f, 3.4f), (FirstEast, 43f, 16.6f), (FirstShelf, 52.6f, -9.6f), (RavineNear, 79.6f, 21f), (RavineNear, 79.8f, 33.6f), (BridgePier, 95.4f, 23.4f),
            (RavineFar, 116.8f, 20.2f), (RavineFar, 116.8f, 34.4f), (Pumps, 131.6f, 55f), (Pumps, 141.6f, 72.4f), (Pumps, 154f, 57f), (Generators, 166.6f, 58.6f), (Generators, 166f, 76.4f), (GreatNear, 183.6f, 53f),
            (GreatNear, 183.8f, 80f), (GreatIsland, 201.2f, 58.2f), (GreatFar, 222.6f, 56f), (GreatFar, 222.6f, 81.6f), (GreatLedge, 214.6f, 41.2f), (ArenaNear, 280f, 54f), (ArenaNear, 280f, 84.4f), (ArenaNear, 292.4f, 84.6f),
            (ArenaFar, 306f, 53.6f), (ArenaFar, 306f, 84.4f),
        ])
        {
            WorkLamp(b, room, x, z);
        }

        // And a small one by the way on out of the great cavern, which was in the dark between two others.
        WorkLamp(b, GreatFar, 222.9f, 63.6f, reach: 8f, bright: 1.7f);

        // Something a long way down in every chasm, so that it is a drop and not a black floor; and a little up under the roofs.
        foreach ((string room, float x, float z, float y, float reach) in ((string, float, float, float, float)[])
        [
            ("ravine.n", 97f, 15f, -24f, 22f), ("ravine.s", 97f, 39f, -24f, 22f), ("great.pit.n", 204f, 50f, -30f, 24f), ("great.pit.s", 204f, 84f, -30f, 24f), (ArenaPit, 299f, 56f, -26f, 20f), (ArenaPit, 299f, 82f, -26f, 20f),
            ("ravine.n", 92f, 15f, UpperY + 5f, 17f), ("ravine.s", 103f, 39f, UpperY + 5f, 17f), ("great.pit.n", 203f, 50f, LowerY + 7f, 19f), ("great.pit.s", 205f, 84f, LowerY + 7f, 19f),
        ])
        {
            b.BareLamp($"{room}.glow.{y:0}.{x:0}.{z:0}", room, new Vector3(x, y, z), DeepGlow * 2f, reach);
        }

        // Low passages, a lamp to each on the roof.
        foreach ((string room, float x, float z, float up) in ((string, float, float, float)[])
        [
            (Landing, 3f, 2.5f, 3f), ("first.nook", 34f, 17f, 5f), ($"{Slope}.top", 146f, 34f, 4f), ($"{Slope}.1", 146f, 41f, 4f), ($"{Slope}.2", 146f, 49f, 4f), (PumpHole, 126f, 62.5f, 3.4f), (Tunnel, 178f, 64.5f, 3.6f),
            (AlcoveNorth, 319f, 49f, 4f), (AlcoveSouth, 319f, 89f, 4f), (Hidden, 288f, 90f, 3.2f), ($"{Hidden}.up.2", 288f, 103f, 4.2f), ($"{Hidden}.up.4", 288f, 115f, 4.2f),
        ])
        {
            bool shadows = room is AlcoveNorth or AlcoveSouth;
            b.Lamp($"{room}.lamp", room, new Vector3(x, b.RoomOf(room)!.FloorY + up - 0.12f, z), shadows ? Warning : WorkLight, shadows ? 6f : 7f);
        }

        // The arena is lit from its roof, floodlights that somebody turned on for it.
        // The far side is the brighter of the two, and its back wall with it: whoever is over there has to be seen.
        foreach ((string room, float x, float z, float bright, float reach) in ((string, float, float, float, float)[])[(ArenaNear, 287f, 61f, 1.4f, 15f), (ArenaNear, 287f, 76f, 1.4f, 15f), (ArenaFar, 311f, 61f, 2.3f, 21f), (ArenaFar, 311f, 76f, 2.3f, 21f)])
        {
            float roof = b.RoomOf(room)!.CeilingY;
            b.Scenery($"{room}.flood.{z:0}", room, new Vector3(x - 0.8f, roof - 4.2f, z - 0.3f), new Vector3(x + 0.8f, roof - 4f, z + 0.3f), "lamp_white_glow", 1f);
            b.Prop($"{room}.flood.{z:0}.arm", room, new Vector3(x - 0.05f, roof - 4f, z - 0.05f), new Vector3(x + 0.05f, roof, z + 0.05f), "metal_panel", 0.5f);
            b.BareLamp($"{room}.flood.{z:0}.light", room, new Vector3(x, roof - 5f, z), FloodLight * bright, reach);
        }

        // The moon, down the shaft: cold, and still the brightest thing at that end of the passage.
        b.BareLamp("shaft.moon", Shaft, new Vector3(288f, LightY + 1.6f, 121f), Moon * 2.4f, 13f);
        b.BareLamp("wood.moon", Light, new Vector3(288f, LightY + 2.8f, 126f), Moon, 10f);
    }

    /// <summary>
    /// Holes in the roofs over every rope, black all the way up, with a broken edge of rock round each: somewhere for whoever
    /// comes down to have come from (Gavin, 29 Dec 2026).
    /// </summary>
    private static void RopeHoles(LevelBuilder b)
    {
        const float half = 0.85f, lip = 0.4f;
        (string Room, float X, float Z)[] ropes =
        [
            (FirstEast, 45.5f, 3.5f), (FirstEast, 50.5f, 9.5f), ("ravine.n", 95f, 14.6f), ("ravine.s", 91f, 38f), ("ravine.n", 106f, 16f), ("ravine.s", 104f, 39f), ("great.pit.n", 199f, 51f), ("great.pit.s", 197f, 82f),
            ("great.pit.n", 211f, 53f), ("great.pit.s", 211f, 82f), (GreatFar, 219.4f, 66f), (GreatFar, 219.4f, 80f), (ArenaFar, 305.3f, 60.6f), (ArenaFar, 305.3f, 75f), (ArenaFar, 305.4f, 68f),
        ];
        for (int i = 0; i < ropes.Length; i++)
        {
            (string room, float x, float z) = ropes[i];
            float roof = b.RoomOf(room)!.CeilingY;
            b.Scenery($"rope.hole.{i}", room, new Vector3(x - half, roof - 0.05f, z - half), new Vector3(x + half, roof - 0.01f, z + half), "silo_void", 2f);
            float Hangs(int side) => roof - 0.45f - Chance(i, side + 800) * 0.6f;
            b.Prop($"rope.hole.{i}.n", room, new Vector3(x - half - lip, Hangs(0), z - half - lip), new Vector3(x + half, roof, z - half), Stone, 2f);
            b.Prop($"rope.hole.{i}.s", room, new Vector3(x - half, Hangs(1), z + half), new Vector3(x + half + lip, roof, z + half + lip), Stone, 2f);
            b.Prop($"rope.hole.{i}.w", room, new Vector3(x - half - lip, Hangs(2), z - half), new Vector3(x - half, roof, z + half + lip), Stone, 2f);
            b.Prop($"rope.hole.{i}.e", room, new Vector3(x + half, Hangs(3), z - half - lip), new Vector3(x + half + lip, roof, z + half), Stone, 2f);
        }
    }
}
