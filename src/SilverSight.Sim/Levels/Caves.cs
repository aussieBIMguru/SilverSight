using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// CAVES, the twelfth mission (CAMPAIGN 12): a black-sand beach at night where your boat has come
/// ashore, and the caverns under the volcano behind it. One winding way goes in by a sea cave, along a
/// flooded gallery to a rockfall, up to a chasm crossed by two roped spans, through a chamber of crystal,
/// and to the blast door at the back of the base. It is a fight in the dark by torchlight, with the tide
/// coming in behind.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up. The land is 244 by 72 metres and the way through it runs west to east,
/// climbing: the beach at half a metre, the sea cave and the gallery a little under the sea, the chasm
/// at 3, the crystal chamber at 6 and the door at 7.5. The ground is one <see cref="Yard"/>: every open
/// place is a rectangle in <see cref="Opens"/>, and all the rest of the land is rock.
/// </para>
/// <para>
/// This file lays the land. The chasm, the rockfall, the door and the landing stage are in
/// <c>Caves.Stages.cs</c>, what is stood about and the lamps in <c>Caves.Dressing.cs</c>, and the
/// people and the mission in <c>Caves.People.cs</c>.
/// </para>
/// </remarks>
public static partial class Caves
{
    /// <summary>The pad the mission starts at: by the boat, facing the cliff.</summary>
    public const string StartPad = "bay.caves";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "caves";

    /// <summary>The size of the land.</summary>
    public const float LandX = 244f, LandZ = 72f;

    /// <summary>The heights of the ground: the sea's bed at the land's west edge, the beach, the sea cave and gallery, the chasm's rims, the crystal chamber, the door, and the chasm's floor.</summary>
    public const float SeaBedY = -0.5f, BeachY = 0.5f, CaveY = -0.3f, ChasmY = 3f, CrystalY = 6f, DoorY = 7.5f, PitY = -13f;

    /// <summary>The height of the sea, and of the water in the caves before the tide turns.</summary>
    public const float SeaY = -0.12f;

    /// <summary>How high the cliff stands over the beach, in metres.</summary>
    public const float CliffHeight = 9f;

    /// <summary>The line of the cliff: west of it is beach, east of it is under rock.</summary>
    public const float CliffX = 40f;

    /// <summary>The two drops of the chasm, each from its west side to its east, and how far north and south they run.</summary>
    public const float ChasmWestX0 = 146f, ChasmWestX1 = 153f, ChasmEastX0 = 160f, ChasmEastX1 = 167f, ChasmNorth = 12f, ChasmSouth = 58f;

    /// <summary>The west face of the rockfall in the gallery's neck, and the line of the wall the back door is in.</summary>
    public const float RockfallX = 117f, DoorX = 236f;

    /// <summary>One open place in the rock, in plan, and how high its roof is over its floor. Under the sky it has none.</summary>
    /// <param name="Name">What it is.</param>
    /// <param name="X0">West side.</param>
    /// <param name="Z0">North side.</param>
    /// <param name="X1">East side.</param>
    /// <param name="Z1">South side.</param>
    /// <param name="Head">Metres from its floor to its roof.</param>
    /// <param name="Stage">Which stage of the way it belongs to, from 1 (the beach) to 6 (the door).</param>
    public readonly record struct Open(string Name, float X0, float Z0, float X1, float Z1, float Head, int Stage)
    {
        /// <summary>Whether a point in plan is inside it.</summary>
        public bool Holds(float x, float z) => x > X0 && x < X1 && z > Z0 && z < Z1;
    }

    /// <summary>
    /// Every open place, in the order the way goes through them. A piece of ground belongs to the first
    /// that holds its middle. Chambers are several rectangles that overlap, so that their walls step in
    /// and out; nothing here is a straight corridor for long.
    /// </summary>
    public static IReadOnlyList<Open> Opens { get; } =
    [
        // 1. The beach, under the sky.
        new("beach", 0f, 10f, CliffX, 62f, 0f, 1),

        // 2. The sea cave: the mouth, the chamber and its bays, a dead end where stores are kept.
        new("mouth", CliffX, 30f, 48f, 38f, 4.6f, 2),
        new("seacave", 48f, 22f, 76f, 50f, 7.4f, 2),
        new("seacave.north", 52f, 18f, 66f, 22f, 4.2f, 2),
        new("seacave.south", 56f, 50f, 72f, 54f, 3.8f, 2),
        new("seacave.east", 76f, 28f, 80f, 40f, 4f, 2),
        new("seacave.store", 60f, 54f, 65f, 60f, 2.6f, 2),

        // 3. The flooded gallery: low, and it doubles back on itself twice. An alcove, then the neck the rockfall is in.
        new("gallery.1", 80f, 30f, 90f, 35f, 2.5f, 3),
        new("gallery.2", 86f, 35f, 91f, 48f, 2.4f, 3),
        new("gallery.3", 91f, 43f, 104f, 48f, 2.5f, 3),
        new("gallery.4", 99f, 28f, 104f, 43f, 2.4f, 3),
        new("gallery.5", 104f, 28f, 116f, 33f, 2.6f, 3),
        new("gallery.alcove", 108f, 33f, 113f, 39f, 2.3f, 3),
        new("neck", 116f, 29f, 122f, 33f, 2.6f, 3),
        new("climb", 122f, 27f, 132f, 35f, 3.4f, 3),

        // 4. The chasm: a hall before it, the west rim, the island between the two drops, the east rim, and the way on.
        new("hall", 132f, 24f, 140f, 40f, 6f, 4),
        new("rim.west", 140f, 14f, ChasmWestX0, 56f, 9f, 4),
        new("island", ChasmWestX1, 16f, ChasmEastX0, 56f, 9f, 4),
        new("rim.east", ChasmEastX1, 34f, 174f, 56f, 9f, 4),
        new("passage.up", 174f, 42f, 182f, 48f, 3.6f, 4),

        // 5. The crystal chamber, its bays, and a side cave full of the stuff.
        new("crystal", 182f, 26f, 208f, 58f, 8.2f, 5),
        new("crystal.north", 186f, 20f, 200f, 26f, 4.4f, 5),
        new("crystal.south", 190f, 58f, 204f, 62f, 3.6f, 5),
        new("crystal.side", 194f, 13f, 200f, 20f, 3f, 5),
        new("passage.door", 208f, 38f, 218f, 44f, 3.6f, 5),

        // 6. The chamber the door is in, and the bent tunnel to the garrison's hatch.
        new("door", 218f, 28f, DoorX, 54f, 6.4f, 6),
        new("door.north", 222f, 24f, 232f, 28f, 3.8f, 6),
        new("sally.1", 224f, 18f, 228f, 24f, 2.8f, 6),
        new("sally.2", 226f, 14f, 234f, 18f, 2.8f, 6),
    ];

    private const float Ceiling = 3f;

    private static readonly RoomLook Rock = new("cave_rock", "cave_floor", "cave_rock");
    private static readonly RoomLook Sand = new("cave_rock", "black_sand", "cave_rock");
    private static readonly RoomLook Steel = new("metal_panel", "deck_plate", "hull_plate");
    private static readonly RoomLook Frame = new("door_frame", "deck_plate", "door_frame");

    /// <summary>
    /// A low moon over the sea, and the cliff's shadow: light enough to see the beach by (R29: the first
    /// screen was black), and still dark enough that the shore watch see nobody who keeps out
    /// of their fire's light (<see cref="Actors.GuardTuning.DarkBelow"/>). A first guess.
    /// </summary>
    public static readonly Vector3 Night = new(0.34f, 0.4f, 0.54f);

    /// <summary>Inside: almost nothing. What you see by is your torch, theirs, and the lamps at their posts.</summary>
    public static readonly Vector3 Dark = new(0.085f, 0.095f, 0.112f);

    private static readonly Vector3 SeaMist = new(0.1f, 0.13f, 0.2f), CaveBlack = new(0.012f, 0.015f, 0.019f);
    private static readonly Vector3 WarmLamp = new(1.35f, 0.95f, 0.5f), CrystalGlow = new(0.3f, 0.95f, 0.9f), DeepGlow = new(1.2f, 0.34f, 0.12f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> trouble = [];
        Yard yard = new(b, "ground", 0f, 0f, LandX, LandZ, SeaBedY, SeaBedY + CliffHeight, Rock, Roofed)
        {
            EdgeTexture = "cave_rock",
            FenceTexture = "rope_rail",
            FenceHeight = 1f,
        };

        // The way climbs as it goes east: up the beach, down into the sea cave, then up three times.
        yard.RiseAlongX(4f, 12f, BeachY - SeaBedY);
        yard.RiseAlongX(CliffX, 48f, CaveY - BeachY);
        yard.RiseAlongX(120f, 130f, ChasmY - CaveY);
        yard.RiseAlongX(168f, 176f, CrystalY - ChasmY);
        yard.RiseAlongX(210f, 216f, DoorY - CrystalY);

        Site site = new(b, yard, trouble);
        CarveRock(yard);
        BuildOutcrops(yard);
        yard.Build();
        OpenTheSea(b);
        BuildStages(site);
        BuildPeople(site);
        BuildDressing(site);
        BuildMission(site);

        problems = [.. b.Problems, .. trouble, .. yard.Problems];
        LevelDef built = b.Build();
        NightTuning night = NightTuning.Default;
        return built with
        {
            // The sea beyond the beach runs in, and is as dark as the night (R29): as painted it was the
            // brightest thing in the level.
            Sky = new SkyDef(new Vector3(0.025f, 0.04f, 0.1f), SeaMist, SeaY, built.Sky.SeaTexture, built.Sky.SkyTexture) { SeaFlow = new Vector2(0.3f, 0.1f), SeaTint = new Vector3(0.3f, 0.33f, 0.38f) },
            Tide = BuildTide(),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>The open place a point in plan is in, or null if it is in the rock.</summary>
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

    /// <summary>Whether a point in plan is in one of the chasm's two drops.</summary>
    public static bool InChasm(float x, float z) =>
        z > ChasmNorth && z < ChasmSouth && ((x > ChasmWestX0 && x < ChasmWestX1) || (x > ChasmEastX0 && x < ChasmEastX1));

    /// <summary>Whether a point in plan is solid rock: on the land, in no open place, and not over the chasm.</summary>
    public static bool IsRock(float x, float z) => x > 0f && x < DoorX + 0.5f && z > 0f && z < LandZ && OpenAt(x, z) is null && !InChasm(x, z);

    /// <summary>
    /// How far a point in plan is from the nearest rock, looking sixteen ways, up to <paramref name="most"/>;
    /// and which way that rock is.
    /// </summary>
    public static float ClearOf(float x, float z, float most, out Vector2 towards)
    {
        float nearest = most;
        towards = Vector2.UnitX;
        for (int way = 0; way < 16; way++)
        {
            (float sin, float cos) = MathF.SinCos(way * MathF.Tau / 16f);
            for (float along = 0.25f; along < nearest; along += 0.25f)
            {
                if (IsRock(x + cos * along, z + sin * along))
                {
                    nearest = along;
                    towards = new Vector2(cos, sin);
                    break;
                }
            }
        }

        return nearest;
    }

    /// <inheritdoc cref="ClearOf(float, float, float, out Vector2)"/>
    public static float ClearOf(float x, float z, float most) => ClearOf(x, z, most, out _);
    /// <summary>
    /// Makes each piece of ground what it is: the beach keeps the sky; everything else gets the roof its
    /// open place has, a little higher or lower from one piece to the next, and the dark.
    /// </summary>
    private static RoomDef Roofed(RoomDef room)
    {
        Vector2 middle = Vector2.Zero;
        foreach (Vector2 point in room.Outline)
        {
            middle += point / room.Outline.Length;
        }

        Open place = OpenAt(middle.X, middle.Y) ?? Opens[0];
        if (place.Stage == 1)
        {
            return room with { Look = Sand, Ambient = Night, Fog = new FogDef(SeaMist, 20f, 120f), LightCell = 2f, TextureMetres = 3f };
        }

        // The yard gave it the cliff's height over its highest corner; take that off to find the corner.
        float highest = room.CeilingY - CliffHeight;
        float uneven = place.Head > 5f ? Chance((int)middle.X, (int)middle.Y, 11) * 1.6f - 0.4f : Chance((int)middle.X, (int)middle.Y, 12) * 0.3f;

        // A vault, not a box: the roof of a high place comes down towards its walls (R29).
        float vault = place.Head > 4.5f ? 0.5f + 0.5f * Math.Clamp((ClearOf(middle.X, middle.Y, 7f) - 1f) / 5f, 0f, 1f) : 1f;
        return room with
        {
            OpenSky = false,
            CeilingY = highest + MathF.Max(2.5f, place.Head * vault) + uneven,
            Look = Rock,
            Ambient = Dark,
            Fog = new FogDef(CaveBlack, 7f, 52f),
            LightCell = 2f,
            TextureMetres = 3f,
            Echo = place.Head > 5f ? 0.95f : 0.8f,
        };
    }

    /// <summary>Fills the land that is no open place with rock: a row at a time, each unbroken run one block.</summary>
    private static void CarveRock(Yard yard)
    {
        float[] xs = [.. Opens.SelectMany(open => (float[])[open.X0, open.X1]).Append(0f).Append(LandX).Distinct().Order()];
        float[] zs = [.. Opens.SelectMany(open => (float[])[open.Z0, open.Z1]).Append(0f).Append(LandZ).Distinct().Order()];
        int blocks = 0;
        for (int j = 0; j + 1 < zs.Length; j++)
        {
            int from = -1;
            for (int i = 0; i + 1 <= xs.Length; i++)
            {
                bool rock = i + 1 < xs.Length && OpenAt((xs[i] + xs[i + 1]) / 2f, (zs[j] + zs[j + 1]) / 2f) is null;
                if (rock && from < 0)
                {
                    from = i;
                }
                else if (!rock && from >= 0)
                {
                    yard.Solid($"rock.{++blocks}", xs[from], zs[j], xs[i], zs[j + 1], "cave_rock");
                    from = -1;
                }
            }
        }

        // No piece of ground crosses the cliff's line or the tide's last low place: each is then wholly
        // beach or cave, wet or dry.
        yard.SplitAlongX(CliffX);
        yard.SplitAlongX(RockfallX);
    }

    /// <summary>Rock standing out of the sand and the cave floors: cover, and what keeps a chamber from being a box.</summary>
    private static void BuildOutcrops(Yard yard)
    {
        (float X0, float Z0, float X1, float Z1, string Texture)[] outcrops =
        [
            // The sea cave: two pillars from floor to roof.
            (57f, 31f, 60f, 34.5f, "cave_rock"), (67f, 41f, 70.5f, 44f, "cave_rock"),

            // The crystal chamber: three masses of crystal.
            (191f, 34f, 194.5f, 38f, "crystal"), (198f, 45f, 201f, 49.5f, "crystal"), (187f, 50f, 189.5f, 53f, "crystal"),

            // The door's chamber: a pillar to fight round.
            (225f, 37f, 228f, 40.5f, "cave_rock"),
        ];
        for (int i = 0; i < outcrops.Length; i++)
        {
            (float x0, float z0, float x1, float z1, string texture) = outcrops[i];
            yard.Solid($"outcrop.{i + 1}", x0, z0, x1, z1, texture);
        }
    }

    /// <summary>The beach's west side is the sea: a line nobody wades past, with nothing drawn on it.</summary>
    private static void OpenTheSea(LevelBuilder b)
    {
        foreach (string id in b.RoomIds.ToArray())
        {
            if (b.RoomOf(id) is RoomDef room && room.OpenSky && room.Outline.Min(point => point.X) < 0.01f)
            {
                b.Change(id, def => def with { RailEdges = [LevelBuilder.West], RailHeight = 0.04f });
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

    /// <summary>What the level's builders share: the level, its ground, and the list of trouble.</summary>
    private sealed class Site(LevelBuilder builder, Yard yard, List<string> trouble)
    {
        public LevelBuilder Builder { get; } = builder;

        public Yard Yard { get; } = yard;

        public List<string> Trouble { get; } = trouble;

        /// <summary>Places in plan that rock is not grown over: where people stand, lamps, cover, the set pieces.</summary>
        public List<Vector2> Kept { get; } = [];

        /// <summary>The ground at a point, or the first ground there is with a note of trouble if there is none there.</summary>
        public string At(float x, float z, string what)
        {
            string room = Yard.At(x, z);
            if (room.Length == 0)
            {
                Trouble.Add($"'{what}' at ({x}, {z}) is not on open ground.");
                return Yard.At(8f, 36f);
            }

            return room;
        }

        /// <summary>The height of the ground at a point.</summary>
        public float Y(float x, float z) => Yard.HeightAt(x, z);

        /// <summary>A point on the ground.</summary>
        public Vector3 On(float x, float z, float above = 0f) => new(x, Y(x, z) + above, z);

        /// <summary>The height of the roof over a point; the cliff's top under the sky.</summary>
        public float Roof(float x, float z) => Builder.RoomOf(Yard.At(x, z)) is RoomDef room ? room.CeilingY : Y(x, z) + Ceiling;

        /// <summary>
        /// Stands something solid on the ground, in the one piece of ground that holds all of it, trying a
        /// little to each side if it straddles two. Where no one piece does it is left out and noted.
        /// </summary>
        public bool Stand(string id, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f, float yaw = 0f, float sunk = 0.15f, int breaks = 0)
        {
            float grow = yaw == 0f ? 0.05f : 0.05f + 0.22f * MathF.Max(x1 - x0, z1 - z0);
            string room = string.Empty;
            foreach ((float dx, float dz) in ((float, float)[])[(0f, 0f), (0.7f, 0f), (-0.7f, 0f), (0f, 0.7f), (0f, -0.7f), (1.4f, 0f), (-1.4f, 0f), (0f, 1.4f), (0f, -1.4f)])
            {
                room = Yard.Holding(x0 + dx - grow, z0 + dz - grow, x1 + dx + grow, z1 + dz + grow);
                if (room.Length > 0)
                {
                    (x0, z0, x1, z1) = (x0 + dx, z0 + dz, x1 + dx, z1 + dz);
                    break;
                }
            }

            if (room.Length == 0)
            {
                Trouble.Add($"'{id}' at ({x0}, {z0}) fits on no one piece of ground.");
                return false;
            }

            float foot = MathF.Min(MathF.Min(Y(x0, z0), Y(x1, z1)), MathF.Min(Y(x0, z1), Y(x1, z0)));
            if (breaks > 0)
            {
                Builder.Crate(id, room, new Vector3(x0, foot, z0), new Vector3(x1, foot + height, z1), yaw, breaks);
            }
            else
            {
                Builder.Prop(id, room, new Vector3(x0, foot - sunk, z0), new Vector3(x1, foot + height, z1), texture, metres, yaw);
            }

            return true;
        }
    }
}
