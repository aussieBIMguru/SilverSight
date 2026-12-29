using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// RETREAT, Act Two's twelfth mission (R53): an island, a few years ago, played as Sparrow. A cabin, a wood of palms and a
/// deck chair by the sea; then a call on the wireless, the way back with nothing in your hands, and the whole width of the
/// island to the house the Registry keeps behind the great waterfall. Somebody has got there first.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up. The sea is at the west edge and in a cove to the south; the way goes from the west beach back to
/// the cabin and then east: a track, a first fall, the cove, a rope bridge, caves, a ledge, a stream, the great fall. The
/// ground is one <see cref="Yard"/>, as in CAVES: every open place is a rectangle in <see cref="Opens"/>, and the rest is
/// forest or rock too thick to go through. Everything can be walked backwards, so nothing missed is lost.
/// </para>
/// <para>
/// This file lays the land. The cabin is in <c>Retreat.Cabin.cs</c>, the falls, bridge, boats and mast in
/// <c>Retreat.Stages.cs</c>, the house behind the water in <c>Retreat.House.cs</c>, what grows in <c>Retreat.Growth.cs</c>, the
/// people in <c>Retreat.People.cs</c> and what there is to do in <c>Retreat.Mission.cs</c>.
/// </para>
/// </remarks>
public static partial class Retreat
{
    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "retreat";

    /// <summary>The pad the mission starts at: in the cabin, facing the open door and the sea.</summary>
    public const string StartPad = "bay.retreat";

    /// <summary>The size of the land.</summary>
    public const float LandX = 439f, LandZ = 92f;

    /// <summary>The heights of the ground: the sea's bed, the sand, the cabin's shelf, the ravine's rims, the low caves, the ledge, and the last valley.</summary>
    public const float SeaBedY = -0.5f, SandY = 0.6f, ShelfY = 4f, RimY = 4.6f, DeepY = 2.8f, LedgeY = 5f, ValleyY = 2f;

    /// <summary>The height of the sea, and of the bottom of the ravine.</summary>
    public const float SeaY = -0.12f, RavineY = -12f;

    /// <summary>How high the forest and the rock stand over the ground beside them, in metres.</summary>
    public const float WallHigh = 7.5f;

    /// <summary>What a piece of ground is.</summary>
    public enum Footing
    {
        /// <summary>The beaches.</summary>
        Sand,
        /// <summary>The forest's floor, where things grow.</summary>
        Litter,
        /// <summary>A trodden track.</summary>
        Track,
        /// <summary>Water to wade in.</summary>
        Water,
        /// <summary>Under rock, with a roof.</summary>
        Cave,
    }

    /// <summary>One open place on the land, in plan. A piece of ground belongs to the first that holds its middle.</summary>
    /// <param name="Name">What it is.</param>
    /// <param name="X0">West side.</param>
    /// <param name="Z0">North side.</param>
    /// <param name="X1">East side.</param>
    /// <param name="Z1">South side.</param>
    /// <param name="Kind">What is underfoot.</param>
    /// <param name="Head">In a cave, metres from its floor to its roof.</param>
    public readonly record struct Open(string Name, float X0, float Z0, float X1, float Z1, Footing Kind, float Head = 0f)
    {
        /// <summary>Whether a point in plan is inside it.</summary>
        public bool Holds(float x, float z) => x > X0 && x < X1 && z > Z0 && z < Z1;
    }

    /// <summary>Every open place, water before the ground it lies in.</summary>
    public static IReadOnlyList<Open> Opens { get; } =
    [
        // 1. The holiday: the beach, the palms, and the clearing the cabin stands in.
        new("beach", 0f, 14f, 30f, 70f, Footing.Sand),
        new("palms", 30f, 22f, 56f, 66f, Footing.Litter),
        new("clearing", 56f, 28f, 84f, 60f, Footing.Litter),

        // 2. Beyond the back gate: the track, and the first fall in its glade.
        new("track", 85f, 40f, 102f, 52f, Footing.Track),
        new("track.north", 94f, 22f, 102f, 40f, Footing.Litter),
        new("glade.pool", 110f, 14f, 124f, 20f, Footing.Water),
        new("glade.stream", 115f, 20f, 119f, 40f, Footing.Water),
        new("glade", 102f, 14f, 130f, 40f, Footing.Litter),
        new("fallpath", 130f, 28f, 146f, 38f, Footing.Track),

        // 3. The cove, open to the sea on its south side, and the path up from it.
        new("cove", 146f, 28f, 176f, LandZ, Footing.Sand),
        new("covepath", 176f, 40f, 186f, 52f, Footing.Track),

        // 4. The ravine's two rims.
        new("rim.west", 186f, 26f, RavineX0, 60f, Footing.Litter),
        new("rim.east", RavineX1, 26f, 212f, 60f, Footing.Litter),

        // 5. The caves, with the daylight coming in.
        new("cave.mouth", 212f, 38f, 218f, 46f, Footing.Cave, 4f),
        new("cave.hall", 218f, 28f, 234f, 50f, Footing.Cave, 7f),
        new("cave.north", 222f, 22f, 230f, 28f, Footing.Cave, 4f),
        new("cave.bend", 234f, 30f, 242f, 36f, Footing.Cave, 3f),
        new("cave.low", 238f, 36f, 244f, 56f, Footing.Cave, 3f),
        new("cave.water", 248f, 56f, 256f, 62f, Footing.Cave, 6f),
        new("cave.pool", 244f, 42f, 258f, 56f, Footing.Cave, 6f),
        new("cave.out", 258f, 48f, 264f, 56f, Footing.Cave, 4f),

        // 6. The ledge, with a path winding up from it to the hill their mast is on; and down into the last of the forest, with the stream across it.
        new("ledge", 264f, 44f, 282f, 62f, Footing.Litter),
        new("mastpath.foot", 272f, 39f, 281f, 44f, Footing.Track),
        new("mastpath.1", 276f, 30f, 281f, 39f, Footing.Track),
        new("mastpath.2", 268f, 26f, 281f, 30f, Footing.Track),
        new("mastpath.3", 268f, 20f, 273f, 26f, Footing.Track),
        new("masthill", 264f, 5f, 282f, 20f, Footing.Litter),
        new("down", 282f, 44f, 298f, 58f, Footing.Track),
        new("ferns", 292f, 26f, 298f, 44f, Footing.Litter),
        new("ford", 308f, 22f, 312f, 46f, Footing.Water),
        new("stream", 298f, 22f, 324f, 46f, Footing.Litter),
        new("lastpath", 318f, 46f, 332f, 58f, Footing.Track),

        // 7. The great fall, its pool, and the way in behind it.
        new("greatpool", 345f, 30f, BehindX, 58f, Footing.Water),
        new("greatglade", 332f, 22f, BehindX, 62f, Footing.Litter),
        new("behind", BehindX, 41f, PassageEnd, 47f, Footing.Cave, 3.6f),
    ];

    /// <summary>The ravine's two sides, and how far north and south it runs.</summary>
    public const float RavineX0 = 194f, RavineX1 = 203f, RavineNorth = 20f, RavineSouth = 66f;

    /// <summary>The face the great fall comes down, and the steel door at the end of the passage behind it.</summary>
    public const float BehindX = 356f, PassageEnd = 366f;

    /// <summary>Where the ground is cut from one kind of wall to another: forest, rock, forest, rock.</summary>
    private static readonly float[] WallLines = [186f, 264f, 332f];

    private static readonly RoomLook Earth = new("jungle_wall", "jungle_floor", "jungle_floor");
    private static readonly RoomLook Rock = new("rock_wet", "cave_floor", "rock_wet");
    private static readonly RoomLook Frame = new("door_frame", "floor_planks", "door_frame");

    /// <summary>The light on a late afternoon: warm, and plenty of it. A first guess.</summary>
    public static readonly Vector3 Afternoon = new(0.78f, 0.7f, 0.56f);

    /// <summary>And past the caves, when the sun has got lower: redder, and less of it. A first guess.</summary>
    public static readonly Vector3 Evening = new(0.74f, 0.55f, 0.42f);

    /// <summary>In the caves: what comes in from outside. Never black: it is a brief way through, not CAVES again.</summary>
    public static readonly Vector3 Dim = new(0.31f, 0.34f, 0.34f);

    private static readonly Vector3 Zenith = new(0.16f, 0.34f, 0.62f), Horizon = new(0.93f, 0.72f, 0.48f);
    private static readonly Vector3 Haze = new(0.82f, 0.68f, 0.5f), EveningHaze = new(0.84f, 0.57f, 0.4f), CaveHaze = new(0.05f, 0.06f, 0.06f);
    private static readonly Vector3 WarmLamp = new(1.3f, 0.95f, 0.55f), DayShaft = new(1.5f, 1.25f, 0.85f);

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_wood", OpenSeconds: 0.6f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> trouble = [];
        Yard yard = new(b, "ground", 0f, 0f, LandX, LandZ, SeaBedY, SeaBedY + WallHigh, Earth, Laid) { EdgeTexture = "jungle_wall", FenceTexture = "rope_rail", FenceHeight = 1.1f };

        // Cut where the water is, so that a stream is a stream and not the whole glade it runs through.
        foreach (Open water in Opens.Where(open => open.Kind == Footing.Water))
        {
            yard.SplitAlongX(water.X0);
            yard.SplitAlongX(water.X1);
        }

        yard.SplitAlongZ(20f);

        // Up from the sea to the cabin, down to the cove, up to the bridge, down through the caves and up out of them, and down again.
        yard.RiseAlongX(4f, 12f, SandY - SeaBedY);
        yard.RiseAlongX(34f, 54f, ShelfY - SandY);
        yard.RiseAlongX(130f, 144f, SandY - ShelfY);
        yard.RiseAlongX(176f, 186f, RimY - SandY);
        yard.RiseAlongX(232f, 240f, DeepY - RimY);
        yard.RiseAlongX(258f, 264f, LedgeY - DeepY);
        yard.RiseAlongX(284f, 292f, ValleyY - LedgeY);
        yard.RiseAlongZ(72f, 82f, SeaBedY - SandY);

        Site site = new(b, yard, trouble);
        BlockCabin(yard);
        Fill(yard);
        yard.Build();
        OpenTheSea(b);
        BuildCabin(site);
        BuildStages(site);
        BuildHouse(site);
        BuildPeople(site);
        BuildGrowth(site);
        b.Mission = Mission();

        problems = [.. b.Problems, .. trouble, .. yard.Problems];
        LevelDef built = b.Build();
        return built with
        {
            Sky = new SkyDef(Zenith, Horizon, SeaY, "sea", built.Sky.SkyTexture) { SeaFlow = new Vector2(0.25f, 0.05f), SeaTint = new Vector3(0.75f, 1.05f, 1f) },
            Mists = Spray,
            Helicopters = Helicopters,
            Movers = Landing,
            Speedboats = Speedboats,
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>The open place a point in plan is in, or null if nobody can stand there.</summary>
    public static Open? OpenAt(float x, float z)
    {
        for (int i = 0; i < Opens.Count; i++)
        {
            if (Opens[i].Holds(x, z))
            {
                return Opens[i];
            }
        }

        return null;
    }

    /// <summary>Whether a point in plan is over the ravine.</summary>
    public static bool InRavine(float x, float z) => x > RavineX0 && x < RavineX1 && z > RavineNorth && z < RavineSouth;

    /// <summary>Whether a point in plan is forest or rock too thick to go through.</summary>
    public static bool IsThick(float x, float z) => x > 0f && x < LandX && z > 0f && z < LandZ && OpenAt(x, z) is null && !InRavine(x, z);

    /// <summary>How far a point is from the nearest thick, looking sixteen ways, up to <paramref name="most"/>; and which way that is.</summary>
    private static float ClearOf(float x, float z, float most, out Vector2 towards)
    {
        float nearest = most;
        towards = Vector2.UnitX;
        for (int way = 0; way < 16; way++)
        {
            (float sin, float cos) = MathF.SinCos(way * MathF.Tau / 16f);
            for (float along = 0.25f; along < nearest; along += 0.25f)
            {
                if (IsThick(x + cos * along, z + sin * along))
                {
                    (nearest, towards) = (along, new Vector2(cos, sin));
                    break;
                }
            }
        }

        return nearest;
    }

    /// <summary>Makes each piece of ground what it is.</summary>
    private static RoomDef Laid(RoomDef room)
    {
        Vector2 middle = Vector2.Zero;
        foreach (Vector2 point in room.Outline)
        {
            middle += point / room.Outline.Length;
        }

        Open place = OpenAt(middle.X, middle.Y) ?? Opens[0];
        if (place.Kind == Footing.Cave)
        {
            float highest = room.CeilingY - WallHigh, uneven = Chance((int)middle.X, (int)middle.Y, 11) * 0.5f;
            return room with
            {
                OpenSky = false, CeilingY = highest + place.Head + uneven, Look = place.Name == "cave.water" ? Rock with { Floor = "cave_water" } : Rock,
                Ambient = Dim, Fog = new FogDef(CaveHaze, 14f, 90f), LightCell = 2f, TextureMetres = 3f, Echo = 0.75f,
            };
        }

        string floor = place.Kind switch
        {
            Footing.Sand => "beach_sand",
            Footing.Track => "mud_track",
            Footing.Water => "river_shallows",
            _ => "jungle_floor",
        };
        Vector2 flow = place.Kind == Footing.Water ? place.Name == "greatpool" ? new Vector2(-0.5f, 0f) : new Vector2(0f, 0.6f) : Vector2.Zero;
        bool rock = middle.X is > 186f and < 264f or > 332f, evening = middle.X > 264f;
        return room with
        {
            Look = new RoomLook(rock ? "rock_wet" : "jungle_wall", floor, floor), Ambient = evening ? Evening : Afternoon, Fog = new FogDef(evening ? EveningHaze : Haze, 40f, 300f), LightCell = 2.5f, TextureMetres = 4f, FloorFlow = flow,
        };
    }

    /// <summary>Fills what is no open place: a row at a time, each unbroken run one block, cut where forest gives way to rock.</summary>
    private static void Fill(Yard yard)
    {
        float[] xs = [.. Opens.SelectMany(open => (float[])[open.X0, open.X1]).Concat(WallLines).Append(0f).Append(RavineX0).Append(RavineX1).Append(LandX).Distinct().Order()];
        float[] zs = [.. Opens.SelectMany(open => (float[])[open.Z0, open.Z1]).Append(0f).Append(LandZ).Distinct().Order()];
        int blocks = 0;
        for (int j = 0; j + 1 < zs.Length; j++)
        {
            int from = -1;
            for (int i = 0; i < xs.Length; i++)
            {
                bool thick = i + 1 < xs.Length && OpenAt((xs[i] + xs[i + 1]) / 2f, (zs[j] + zs[j + 1]) / 2f) is null;
                bool cut = Array.IndexOf(WallLines, xs[i]) >= 0;
                if (from >= 0 && (!thick || cut))
                {
                    bool rock = xs[from] is >= 186f and < 264f or >= 332f;
                    yard.Solid($"thick.{++blocks}", xs[from], zs[j], xs[i], zs[j + 1], rock ? "rock_wet" : "jungle_wall");
                    from = -1;
                }

                from = thick && from < 0 ? i : from;
            }
        }
    }

    /// <summary>The west beach and the cove run out into the sea: a line nobody wades past, with nothing drawn on it.</summary>
    private static void OpenTheSea(LevelBuilder b)
    {
        foreach (string id in b.RoomIds.ToArray())
        {
            if (b.RoomOf(id) is not { OpenSky: true } room)
            {
                continue;
            }

            if (room.Outline.Min(point => point.X) < 0.01f)
            {
                b.Change(id, def => def with { RailEdges = [LevelBuilder.West], RailHeight = 0.04f });
            }
            else if (room.Outline.Max(point => point.Y) > LandZ - 0.01f)
            {
                b.Change(id, def => def with { RailEdges = [LevelBuilder.South], RailHeight = 0.04f });
            }
        }
    }

    /// <summary>A number from 0 to 1 that depends only on a place: the level is the same every time it is built.</summary>
    private static float Chance(int i, int j, int salt)
    {
        uint hash = (uint)(i * 73856093) ^ (uint)(j * 19349663) ^ (uint)(salt * 83492791);
        hash ^= hash >> 13;
        hash *= 0x5bd1e995u;
        hash ^= hash >> 15;
        return (hash & 0xFFFFFF) / 16777216f;
    }

    /// <summary>What the level's builders share: the level, its ground, the list of trouble, and where nothing is to grow.</summary>
    private sealed class Site(LevelBuilder builder, Yard yard, List<string> trouble)
    {
        private static readonly (float X, float Z)[] FarOff = [(8f, 20f), (8f, 64f), (62f, 31f), (106f, 36f), (160f, 40f), (170f, 88f), (268f, 56f), (336f, 26f), (336f, 58f)];

        public LevelBuilder Builder { get; } = builder;

        public Yard Yard { get; } = yard;

        public List<string> Trouble { get; } = trouble;

        /// <summary>Places in plan where nothing grows, and how far round them.</summary>
        public List<(Vector2 At, float Metres)> Kept { get; } = [];

        /// <summary>Keeps a place clear.</summary>
        public void Keep(float x, float z, float metres = 2.2f) => Kept.Add((new Vector2(x, z), metres));

        /// <summary>Whether something may grow at a point.</summary>
        public bool Free(float x, float z)
        {
            foreach ((Vector2 at, float metres) in Kept)
            {
                if (Vector2.DistanceSquared(at, new Vector2(x, z)) < metres * metres)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Ground a long way from a point, to file under it what is only looked at there: filed under the ground it stands on, it
        /// would stop whoever walks there, and their bullets. It is still drawn whenever the sky is in view.
        /// </summary>
        public string Away(float x, float z)
        {
            foreach ((float px, float pz) in FarOff)
            {
                if (Vector2.Distance(new Vector2(px, pz), new Vector2(x, z)) > 45f && Yard.At(px, pz) is { Length: > 0 } room)
                {
                    return room;
                }
            }

            return Yard.At(8f, 20f);
        }

        /// <summary>The ground at a point, or the first ground there is with a note of trouble if there is none there.</summary>
        public string At(float x, float z, string what)
        {
            string room = Yard.At(x, z);
            if (room.Length == 0)
            {
                Trouble.Add($"'{what}' at ({x}, {z}) is not on open ground.");
                return Yard.At(8f, 20f);
            }

            return room;
        }

        /// <summary>The height of the ground at a point.</summary>
        public float Y(float x, float z) => Yard.HeightAt(x, z);

        /// <summary>A point on the ground.</summary>
        public Vector3 On(float x, float z, float above = 0f) => new(x, Y(x, z) + above, z);

        /// <summary>
        /// Stands something solid on the ground, in the one piece of ground that holds all of it, trying a little to each side.
        /// False where no one piece does. What grows is stood where it was asked for or not at all: moved, it could stand on the way.
        /// </summary>
        public bool Stand(string id, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f, float yaw = 0f, float sunk = 0.2f, bool exact = false)
        {
            float grow = yaw == 0f ? 0.05f : 0.05f + 0.22f * MathF.Max(x1 - x0, z1 - z0);
            foreach ((float dx, float dz) in ((float, float)[])[(0f, 0f), (0.7f, 0f), (-0.7f, 0f), (0f, 0.7f), (0f, -0.7f), (1.4f, 0f), (-1.4f, 0f), (0f, 1.4f), (0f, -1.4f)])
            {
                if (exact && (dx != 0f || dz != 0f))
                {
                    return false;
                }

                string room = Yard.Holding(x0 + dx - grow, z0 + dz - grow, x1 + dx + grow, z1 + dz + grow);
                if (room.Length == 0)
                {
                    continue;
                }

                (x0, z0, x1, z1) = (x0 + dx, z0 + dz, x1 + dx, z1 + dz);
                float foot = MathF.Min(MathF.Min(Y(x0, z0), Y(x1, z1)), MathF.Min(Y(x0, z1), Y(x1, z0)));
                Builder.Prop(id, room, new Vector3(x0, foot - sunk, z0), new Vector3(x1, foot + height, z1), texture, metres, yaw);
                return true;
            }

            return false;
        }

        /// <summary>As <see cref="Stand"/>, for something the level can't do without: trouble if there is no room for it.</summary>
        public void Must(string id, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f, float yaw = 0f)
        {
            if (!Stand(id, x0, z0, x1, z1, height, texture, metres, yaw))
            {
                Trouble.Add($"'{id}' at ({x0}, {z0}) fits on no one piece of ground.");
            }
        }

        /// <summary>Something only looked at, standing on the ground: it is in nobody's way and stops no bullet.</summary>
        public void Show(string id, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1f, float yaw = 0f)
        {
            float foot = Y((x0 + x1) / 2f, (z0 + z1) / 2f);
            Builder.Scenery(id, Away((x0 + x1) / 2f, (z0 + z1) / 2f), new Vector3(x0, foot + bottom, z0), new Vector3(x1, foot + top, z1), texture, metres, yaw);
        }
    }
}
