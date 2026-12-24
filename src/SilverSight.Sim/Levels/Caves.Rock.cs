using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes it a cave and not rooms of rock (R29: "nothing reads as a cave: flat walls at right angles").
// The ground is still laid in rectangles; over that, rock is grown: folds standing out of every wall at
// their own angles, stone standing up from the floors of the chambers and hanging from their roofs,
// boulders, and a faint light of its own on the walls, so that a place has a shape with the torch out.
// Everything is placed by rule from the plan, the same every time, and nothing is grown where people
// stand, where a lamp or cover is, or on the trodden way.
public static partial class Caves
{
    /// <summary>
    /// The trodden way and its side trips, in plan: no rock is grown within a body's width of these
    /// lines. A scripted player walks them.
    /// </summary>
    public static IReadOnlyList<(float X, float Z)[]> Way { get; } =
    [
        [
            (6f, 57.2f), (10f, 46f), (30f, 36f), (38.4f, 35.6f), (44f, 34f), (50f, 36f), (55f, 37f), (64f, 35.6f), (68.6f, 35.6f), (71.6f, 37.8f), (78f, 33f), (82f, 32.5f),
            (88.4f, 32.6f), (88.6f, 45.6f), (101.5f, 45.6f), (101.4f, 31f), (113.6f, 31f), (116.3f, 31f), (118.6f, 31f), (124f, 31f), (131f, 31f), (139f, 30f), (142.6f, 27f),
            (145.6f, 26.9f), (153.6f, 26.9f), (157f, 30f), (157f, 44.9f), (159.6f, 44.9f), (167.6f, 44.9f), (170.4f, 44.9f), (175f, 45f), (181f, 45f), (184f, 45f), (190f, 43.8f),
            (196f, 43.8f), (203f, 43.8f), (207f, 41f), (212f, 41f), (219f, 41f), (224f, 42.6f), (233f, 41.8f), (235.3f, 41f),
        ],
        [(10f, 46f), (12f, 44f), (22f, 24f), (28.4f, 17.4f), (30f, 36f)],
        [(55f, 37f), (63.5f, 26f), (63.5f, 21.3f)],
        [(224f, 42.6f), (221f, 46f)],
        [(196f, 26f), (196f, 16.6f)],
        [(62.5f, 50f), (62.5f, 57f)],
    ];

    /// <summary>How near the trodden way rock may be grown, in metres, for what stands in the open and for a wall's folds.</summary>
    public const float WayClearMetres = 1.7f, WayClearOfFolds = 2.3f;

    /// <summary>How near a kept place (a post, a lamp, cover) rock may be grown, in metres.</summary>
    public const float KeptClearMetres = 2.4f;

    private static readonly Vector3 Lichen = new(0.11f, 0.25f, 0.22f);

    /// <summary>How far a point in plan is from the trodden way.</summary>
    public static float FromTheWay(float x, float z)
    {
        float nearest = float.MaxValue;
        Vector2 at = new(x, z);
        foreach ((float X, float Z)[] line in Way)
        {
            for (int i = 0; i + 1 < line.Length; i++)
            {
                Vector2 a = new(line[i].X, line[i].Z), b = new(line[i + 1].X, line[i + 1].Z), along = b - a;
                float t = along.LengthSquared() < 1e-6f ? 0f : Math.Clamp(Vector2.Dot(at - a, along) / along.LengthSquared(), 0f, 1f);
                nearest = MathF.Min(nearest, Vector2.Distance(at, a + along * t));
            }
        }

        return nearest;
    }

    /// <summary>
    /// Whether a piece of ground is big enough to stand something solid in and still be walked through:
    /// the ground is cut along every wall's line, and some pieces are a metre wide.
    /// </summary>
    private static bool Roomy(LevelBuilder b, string room)
    {
        if (b.RoomOf(room) is not RoomDef def)
        {
            return false;
        }

        float x0 = def.Outline.Min(point => point.X), x1 = def.Outline.Max(point => point.X), z0 = def.Outline.Min(point => point.Y), z1 = def.Outline.Max(point => point.Y);
        return MathF.Min(x1 - x0, z1 - z0) >= 3.6f;
    }

    private static bool NearKept(Site s, float x, float z, float metres)
    {
        Vector2 at = new(x, z);
        foreach (Vector2 kept in s.Kept)
        {
            if (Vector2.DistanceSquared(kept, at) < metres * metres)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Grows the rock: folds on the walls, stone up from the floors and down from the roofs, boulders, lichen.</summary>
    private static void BuildRock(Site s)
    {
        // The set pieces are kept clear as well as the people.
        foreach ((float x, float z) in ((float, float)[])[(30f, 14.6f), (33.5f, 19.5f), (RockfallX, 31f), (RockfallX + 2f, 31f), (63.5f, 20.6f), (58f, 21f), (233.9f, 16f), (3f, 59f), (Start.X, Start.Y)])
        {
            s.Kept.Add(new Vector2(x, z));
        }

        BuildFolds(s);
        BuildStanding(s);
        BuildHanging(s);
        BuildLichen(s);
    }

    /// <summary>
    /// Folds of rock standing out of the walls, each at its own angle, floor to roof: what breaks every
    /// straight wall and square corner. Solid. None where the wall is short of running on both ways (a
    /// tunnel's mouth, an outside corner), nor where the place is too narrow to spare the room.
    /// </summary>
    private static void BuildFolds(Site s)
    {
        LevelBuilder b = s.Builder;
        int folds = 0;
        Span<Vector2> corners = stackalloc Vector2[4];
        for (int i = 0; i * 2.6f < LandX; i++)
        {
            for (int j = 0; j * 2.6f < LandZ; j++)
            {
                float x = 1f + i * 2.6f + Chance(i, j, 71) * 1.6f, z = 1f + j * 2.6f + Chance(i, j, 72) * 1.6f;
                if (OpenAt(x, z) is not Open place || Chance(i, j, 73) < 0.15f)
                {
                    continue;
                }

                float clear = ClearOf(x, z, 1.9f, out Vector2 towards);
                if (clear >= 1.9f)
                {
                    continue;
                }

                // Room to spare across the place, and the wall running on both ways along it.
                Vector2 wall = new Vector2(x, z) + towards * clear, along = new(-towards.Y, towards.X);
                bool wide = true;
                for (float across = 0.5f; across < 5.6f && wide; across += 0.5f)
                {
                    Vector2 back = wall - towards * across;
                    wide = !IsRock(back.X, back.Y) && !InChasm(back.X, back.Y) && back.X > 0.5f;
                }

                bool runsOn = IsRock(wall.X + towards.X * 0.4f + along.X * 2.4f, wall.Y + towards.Y * 0.4f + along.Y * 2.4f)
                    && IsRock(wall.X + towards.X * 0.4f - along.X * 2.4f, wall.Y + towards.Y * 0.4f - along.Y * 2.4f)
                    && !IsRock(wall.X - towards.X * 0.6f + along.X * 2.4f, wall.Y - towards.Y * 0.6f + along.Y * 2.4f)
                    && !IsRock(wall.X - towards.X * 0.6f - along.X * 2.4f, wall.Y - towards.Y * 0.6f - along.Y * 2.4f);
                if (!wide || !runsOn || NearKept(s, wall.X, wall.Y, KeptClearMetres + 0.6f) || FromTheWay(wall.X, wall.Y) < WayClearOfFolds)
                {
                    continue;
                }

                // Its middle is just inside the rock, so about half of it stands out into the place.
                bool beach = place.Stage == 1;
                float width = 2.2f + Chance(i, j, 74) * 1.8f, depth = 1.3f + Chance(i, j, 75) * 1.3f;
                float wallYaw = MathF.Atan2(-towards.X, -towards.Y) * 180f / MathF.PI, yaw = wallYaw + 20f + Chance(i, j, 76) * 50f;
                Vector2 middle = wall + towards * 0.25f;
                Yard.CornersOf(middle, width, depth, yaw, corners);

                // Filed under each piece of ground it stands in, so that it stops whoever is on any of them.
                string first = string.Empty, second = string.Empty, third = string.Empty;
                foreach (Vector2 probe in (Vector2[])[wall - towards * 0.5f, wall - towards * 0.5f + along * 1.2f, wall - towards * 0.5f - along * 1.2f])
                {
                    string room = s.Yard.At(probe.X, probe.Y);
                    if (room.Length == 0 || room == first || room == second || room == third)
                    {
                        continue;
                    }

                    (first, second, third) = first.Length == 0 ? (room, second, third) : second.Length == 0 ? (first, room, third) : (first, second, room);
                }

                if (first.Length == 0)
                {
                    continue;
                }

                // Scenery stops a body as a prop does, so a fold is never stood in a piece of ground
                // too small to be walked round it in: the ground is cut fine where the plan steps.
                bool tight = !Roomy(b, first) || (second.Length > 0 && !Roomy(b, second)) || (third.Length > 0 && !Roomy(b, third));
                for (int corner = 0; corner < corners.Length && !tight; corner++)
                {
                    string under = s.Yard.At(corners[corner].X, corners[corner].Y);
                    tight = under.Length > 0 && !Roomy(b, under);
                }

                if (tight)
                {
                    continue;
                }

                float foot = s.Y(wall.X - towards.X * 0.5f, wall.Y - towards.Y * 0.5f);
                float top = beach ? foot + 2.2f + Chance(i, j, 77) * 4.4f : MathF.Max(b.RoomOf(first)?.CeilingY ?? foot + 3f, foot + 2.6f) + 0.2f;
                folds++;
                foreach (string room in (string[])[first, second, third])
                {
                    if (room.Length > 0)
                    {
                        // Drawn with each piece of ground it stands in. It is half in the wall, and a
                        // solid thing may not leave its room, so what is drawn is only looked at...
                        b.Scenery($"fold.{folds}.{room}", room, new Vector3(middle.X - width / 2f, foot - 0.6f, middle.Y - depth / 2f), new Vector3(middle.X + width / 2f, top, middle.Y + depth / 2f), "cave_rock", 2.4f, yaw);
                    }
                }

                // ...and what stops a body is a core inside it, square to the ground and wholly in one piece of it.
                Vector2 core = wall - towards * 0.62f;
                string holds = s.Yard.Holding(core.X - 0.56f, core.Y - 0.56f, core.X + 0.56f, core.Y + 0.56f);
                if (holds.Length > 0 && Roomy(b, holds))
                {
                    float under = MathF.Min(top, (b.RoomOf(holds)?.CeilingY ?? top) - 0.02f);
                    b.Prop($"fold.{folds}.core", holds, new Vector3(core.X - 0.52f, foot - 0.3f, core.Y - 0.52f), new Vector3(core.X + 0.52f, beach ? top - 0.3f : under, core.Y + 0.52f), "cave_rock", 2.4f);
                }
            }
        }
    }

    /// <summary>
    /// Stone standing up from the floors: in the caves, spikes in three steps that a man can fight from
    /// behind; on the beach, boulders. Solid, and each on one piece of ground.
    /// </summary>
    private static void BuildStanding(Site s)
    {
        LevelBuilder b = s.Builder;
        int standing = 0;
        for (int i = 0; i * 4.4f < LandX; i++)
        {
            for (int j = 0; j * 4.4f < LandZ; j++)
            {
                float x = 2f + i * 4.4f + Chance(i, j, 81) * 3f, z = 2f + j * 4.4f + Chance(i, j, 82) * 3f;
                if (OpenAt(x, z) is not Open place || Chance(i, j, 83) < 0.42f || ClearOf(x, z, 2.2f) < 2.2f || InChasm(x, z)
                    || NearKept(s, x, z, KeptClearMetres) || FromTheWay(x, z) < WayClearMetres || x < 8f)
                {
                    continue;
                }

                float half = 0.42f + Chance(i, j, 84) * 0.3f, yaw = Chance(i, j, 85) * 80f;
                // A boulder is up to twice as long as a spike is wide, and turned: its ground must hold all of it.
                bool low = place.Stage == 1 || place.Head < 3.4f;
                float reach = low ? half * 3.4f : half * 1.5f;
                string room = s.Yard.Holding(x - reach, z - reach, x + reach, z + reach);
                if (room.Length == 0 || !Roomy(b, room))
                {
                    continue;
                }

                float foot = s.Y(x, z);
                standing++;
                if (low)
                {
                    // A boulder: low, wide, half buried.
                    float wide = half * (1.3f + Chance(i, j, 86));
                    b.Prop($"boulder.{standing}", room, new Vector3(x - wide, foot - 0.4f, z - half), new Vector3(x + wide, foot + 0.5f + Chance(i, j, 87) * 0.7f, z + half), place.Stage == 1 ? "rock_wet" : "cave_rock", 1.6f, yaw);
                    continue;
                }

                float height = 1.5f + Chance(i, j, 88) * 1.6f;
                b.Prop($"spike.{standing}.foot", room, new Vector3(x - half, foot - 0.3f, z - half), new Vector3(x + half, foot + height * 0.4f, z + half), "cave_rock", 1.4f, yaw);
                b.Prop($"spike.{standing}.waist", room, new Vector3(x - half * 0.62f, foot + height * 0.4f, z - half * 0.62f), new Vector3(x + half * 0.62f, foot + height * 0.75f, z + half * 0.62f), "cave_rock", 1.4f, yaw + 25f);
                b.Scenery($"spike.{standing}.tip", room, new Vector3(x - half * 0.3f, foot + height * 0.75f, z - half * 0.3f), new Vector3(x + half * 0.3f, foot + height, z + half * 0.3f), "cave_rock", 1.4f, yaw + 50f);
            }
        }
    }

    /// <summary>Stone hanging from the roofs, in two steps, clear of anyone's head: only looked at.</summary>
    private static void BuildHanging(Site s)
    {
        LevelBuilder b = s.Builder;
        int hanging = 0;
        for (int i = 0; i * 3.2f < LandX; i++)
        {
            for (int j = 0; j * 3.2f < LandZ; j++)
            {
                float x = 2f + i * 3.2f + Chance(i, j, 91) * 2.4f, z = 2f + j * 3.2f + Chance(i, j, 92) * 2.4f;
                if (OpenAt(x, z) is not Open place || place.Stage == 1 || Chance(i, j, 93) < 0.3f)
                {
                    continue;
                }

                float half = 0.22f + Chance(i, j, 94) * 0.3f;
                string room = s.Yard.Holding(x - half - 0.1f, z - half - 0.1f, x + half + 0.1f, z + half + 0.1f);
                if (room.Length == 0 || b.RoomOf(room) is not RoomDef def || def.OpenSky)
                {
                    continue;
                }

                float roof = def.CeilingY, room2 = roof - s.Y(x, z) - 2.35f;
                if (room2 < 0.35f)
                {
                    continue;
                }

                float drop = MathF.Min(room2, 0.5f + Chance(i, j, 95) * 2.6f), yaw = Chance(i, j, 96) * 80f;
                hanging++;
                b.Scenery($"hang.{hanging}.root", room, new Vector3(x - half, roof - drop * 0.55f, z - half), new Vector3(x + half, roof + 0.1f, z + half), "cave_rock", 1.4f, yaw);
                b.Scenery($"hang.{hanging}.tip", room, new Vector3(x - half * 0.5f, roof - drop, z - half * 0.5f), new Vector3(x + half * 0.5f, roof - drop * 0.55f, z + half * 0.5f), "cave_rock", 1.4f, yaw + 30f);
            }
        }
    }

    /// <summary>
    /// A faint light of the rock's own along the walls of every cave: enough to give a place its shape
    /// with the torch out, and too little to be seen by.
    /// </summary>
    private static void BuildLichen(Site s)
    {
        LevelBuilder b = s.Builder;
        int patches = 0;
        for (int i = 0; i * 7f < LandX; i++)
        {
            for (int j = 0; j * 7f < LandZ; j++)
            {
                float x = 2f + i * 7f + Chance(i, j, 101) * 5f, z = 2f + j * 7f + Chance(i, j, 102) * 5f;
                if (OpenAt(x, z) is not Open place || place.Stage is 1 or 5 || InChasm(x, z))
                {
                    continue;
                }

                float clear = ClearOf(x, z, 4f, out Vector2 towards);
                Vector2 at = new Vector2(x, z) + towards * MathF.Max(0f, clear - 0.7f);
                string room = s.Yard.At(at.X, at.Y);
                if (room.Length == 0 || b.RoomOf(room) is not RoomDef def || def.OpenSky)
                {
                    continue;
                }

                float foot = s.Y(at.X, at.Y);
                b.BareLamp($"lichen.{++patches}", room, new Vector3(at.X, foot + 0.9f + Chance(i, j, 103) * MathF.Min(2.2f, def.CeilingY - foot - 1.4f), at.Y), Lichen * (0.8f + Chance(i, j, 104) * 0.6f), 9f);
            }
        }
    }
}
