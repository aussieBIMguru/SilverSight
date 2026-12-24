using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// SUMMIT, the tenth mission: an observatory on a mountain top, in a blizzard. One road goes up it and
/// there is no other way: from the cable-car station, along two walled legs of a switchback (a snow shed
/// over the first, a tunnel in the second), across the terrace with the staff block and the uplink dish,
/// and on to the dome. It is a fight the whole way (Gavin, 24 Dec 2026: "a run to the top to get to the
/// person at the end"), and the blizzard's whiteouts are the cover.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up, and south is uphill. The land is 74 by 156 metres, one <see cref="Yard"/>.
/// Each stage is a band of level ground across it, 3 metres higher than the last; between two bands is a
/// strip of rock 6 metres thick with one gap in it, and the gap is a ramp. The gaps are at opposite ends
/// in turn, so each leg of the road is walked the other way from the one before.
/// </para>
/// <para>
/// This file lays the land. The buildings, the dish, the lights and their breakers are in
/// <c>Summit.Buildings.cs</c>, cover and what is only looked at in <c>Summit.Dressing.cs</c>, and the
/// people and the mission in <c>Summit.People.cs</c>.
/// </para>
/// </remarks>
public static partial class Summit
{
    /// <summary>The pad the mission starts at: inside the cable-car station.</summary>
    public const string StartPad = "bay.summit";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "summit";

    /// <summary>The size of the land.</summary>
    public const float LandX = 74f, LandZ = 156f;

    /// <summary>The height of each stage's ground: the station's, the road's two legs, the terrace, the summit.</summary>
    public const float StationY = 0f, LegAY = 3f, LegBY = 6f, TerraceY = 9f, SummitY = 12f;

    /// <summary>How high the rock stands above whatever ground is at its foot.</summary>
    public const float WallTop = 5f;

    /// <summary>
    /// The lines of Z the stages are cut on: the station's ground ends at the first; each pair after it
    /// is a strip of rock, then a band of road or terrace.
    /// </summary>
    public const float Z1 = 24f, Z2 = 30f, Z3 = 42f, Z4 = 48f, Z5 = 60f, Z6 = 66f, Z7 = 104f, Z8 = 110f;

    /// <summary>The gaps in the rock, as west and east: the first and third are at the east end, the second and fourth at the west.</summary>
    public const float EastGapWest = 58f, EastGapEast = 68f, WestGapWest = 4f, WestGapEast = 14f;

    /// <summary>The tunnel in the second leg: where it starts and ends, and the rock that narrows the leg to it.</summary>
    public const float TunnelWest = 30f, TunnelEast = 46f, TunnelNorth = 51.5f, TunnelSouth = 56.5f;

    /// <summary>The height of the tunnel's roof.</summary>
    public const float TunnelRoofY = LegBY + 3.4f;

    /// <summary>A building's wall.</summary>
    public const float Wall = 0.3f;

    private const float Ceiling = 3f;

    private static readonly RoomLook Ground = new("rock_wet", "snow", "snow");
    private static readonly RoomLook Hall = new("metal_panel", "concrete_floor", "shed_iron");
    private static readonly RoomLook Office = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook DomeLook = new("metal_panel", "floor_planks", "hull_plate");
    private static readonly RoomLook Frame = new("door_frame", "concrete_floor", "door_frame");

    /// <summary>
    /// The light of a blizzard at dusk: under the line guards count as dark
    /// (<see cref="Actors.GuardTuning.DarkBelow"/>) away from the lamps and floodlights. A first guess.
    /// </summary>
    public static readonly Vector3 Dusk = new(0.2f, 0.215f, 0.25f);

    private static readonly Vector3 Drift = new(0.4f, 0.43f, 0.48f);
    private static readonly Vector3 WarmLamp = new(1.3f, 0.95f, 0.55f);
    private static readonly Vector3 FloodLamp = new(1.5f, 1.5f, 1.4f);
    private static readonly FogDef Snowfall = new(Drift, 6f, 48f);

    private static readonly DoorDef MetalDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);

    private static RoomDef Open(RoomDef room) => room with { OpenSky = true, Ambient = Dusk, Fog = Snowfall, LightCell = 2f, TextureMetres = 3f };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> trouble = [];
        Yard yard = new(b, "ground", 0f, 0f, LandX, LandZ, StationY, WallTop, Ground, Open)
        {
            EdgeTexture = "rock_wet",
            FenceTexture = "fence_wire",
            FenceHeight = 2.4f,
        };

        yard.RiseAlongZ(Z1, Z2, LegAY - StationY);
        yard.RiseAlongZ(Z3, Z4, LegBY - LegAY);
        yard.RiseAlongZ(Z5, Z6, TerraceY - LegBY);
        yard.RiseAlongZ(Z7, Z8, SummitY - TerraceY);

        Site site = new(b, yard, trouble);
        BuildRock(yard);
        BuildBlocks(site);
        yard.Build();
        PaintGround(site);
        BuildBuildings(site);
        BuildPeople(site);
        BuildDressing(site);
        BuildMission(site);

        problems = [.. b.Problems, .. trouble, .. yard.Problems];
        LevelDef built = b.Build();

        // The ground was laid open to the sky and its openings reach as high as the sky does; where the
        // tunnel has since been roofed, each opening into it stops at the roof.
        HashSet<string> roofed = [.. built.Rooms.Where(room => !room.OpenSky && room.Id.StartsWith("ground", StringComparison.Ordinal)).Select(room => room.Id)];
        return built with
        {
            Portals = [.. built.Portals.Select(portal => roofed.Contains(portal.RoomA) || roofed.Contains(portal.RoomB) ? portal with { HeadY = MathF.Min(portal.HeadY, TunnelRoofY) } : portal)],
            // Below the mountain there is only cloud: the "sea" is a floor of it, under the lowest ground.
            Sky = new SkyDef(new Vector3(0.3f, 0.32f, 0.37f), Drift, -3f, "snow", built.Sky.SkyTexture),
            Blizzard = new BlizzardDef(),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>The rock: a strip between each stage and the next with one gap in it, and the tunnel's sides.</summary>
    private static void BuildRock(Yard yard)
    {
        // East of the station's forecourt the mountain comes down to the road's foot.
        yard.Solid("rock.station", 44f, 0f, LandX, 12f, "rock_wet");

        yard.Solid("rock.1.west", 0f, Z1, EastGapWest, Z2, "rock_wet");
        yard.Solid("rock.1.east", EastGapEast, Z1, LandX, Z2, "rock_wet");
        yard.Solid("rock.2.west", 0f, Z3, WestGapWest, Z4, "rock_wet");
        yard.Solid("rock.2.east", WestGapEast, Z3, LandX, Z4, "rock_wet");
        yard.Solid("rock.3.west", 0f, Z5, EastGapWest, Z6, "rock_wet");
        yard.Solid("rock.3.east", EastGapEast, Z5, LandX, Z6, "rock_wet");
        yard.Solid("rock.4.west", 0f, Z7, WestGapWest, Z8, "rock_wet");
        yard.Solid("rock.4.east", WestGapEast, Z7, LandX, Z8, "rock_wet");

        // The tunnel: the second leg is pinched to five metres between two shoulders of rock, and roofed.
        yard.Solid("rock.tunnel.north", TunnelWest, Z4, TunnelEast, TunnelNorth, "concrete_wall");
        yard.Solid("rock.tunnel.south", TunnelWest, TunnelSouth, TunnelEast, Z5, "concrete_wall");

        // No piece of ground crosses the ends of a gap, so that each ramp is its own rooms and a test
        // can say "without these, the stage above is cut off".
        foreach (float x in (float[])[WestGapWest, WestGapEast, EastGapWest, EastGapEast, 24f, 38f, 52f])
        {
            yard.SplitAlongX(x);
        }

        foreach (float z in (float[])[12f, 36f, 78f, 92f, 118f, 126f])
        {
            yard.SplitAlongZ(z);
        }
    }

    /// <summary>Floors the road and the trodden ground as packed snow, and everything else as fresh; roofs the tunnel.</summary>
    private static void PaintGround(Site s)
    {
        foreach (string id in s.Builder.RoomIds.Where(id => id.StartsWith("ground", StringComparison.Ordinal)).ToArray())
        {
            if (s.Builder.RoomOf(id) is not RoomDef room)
            {
                continue;
            }

            Vector2 middle = Vector2.Zero;
            foreach (Vector2 point in room.Outline)
            {
                middle += point / room.Outline.Length;
            }

            if (InTunnel(middle))
            {
                // Under the rock: a ceiling, concrete, and no snow falling.
                s.Builder.Change(id, def => def with
                {
                    OpenSky = false, Look = new RoomLook("concrete_wall", "concrete_floor", "concrete_wall"), Ambient = new Vector3(0.07f, 0.07f, 0.08f),
                    Fog = new FogDef(new Vector3(0.05f, 0.05f, 0.06f), 14f, 60f), CeilingY = TunnelRoofY,
                });
            }
            else if (OnRoad(middle))
            {
                s.Builder.Change(id, def => def with { Look = def.Look with { Floor = "snow_path" } });
            }
        }
    }

    /// <summary>Whether a point in plan is in the tunnel.</summary>
    public static bool InTunnel(Vector2 at) => at.X > TunnelWest && at.X < TunnelEast && at.Y > TunnelNorth && at.Y < TunnelSouth;

    /// <summary>Whether a point in plan is on the road: its two legs and the four ramps.</summary>
    public static bool OnRoad(Vector2 at) =>
        (at.Y > Z1 && at.Y < Z6) || (at.Y > Z7 && at.Y < Z8);

    /// <summary>
    /// The stage a point in plan is in, from 1: the station, the road (both legs and the ramps between),
    /// the terrace, the summit. The ramp up to a stage belongs to the stage below it.
    /// </summary>
    public static int StageOf(Vector2 at) => at.Y < Z1 ? 1 : at.Y < Z6 ? 2 : at.Y < Z8 ? 3 : 4;

    /// <summary>
    /// The gaps in the rock, in the order they are climbed, as west, north, east, south: the only ways
    /// from each stage or leg to the next.
    /// </summary>
    public static IReadOnlyList<(float X0, float Z0, float X1, float Z1)> Gaps { get; } =
    [
        (EastGapWest, Z1, EastGapEast, Z2), (WestGapWest, Z3, WestGapEast, Z4), (EastGapWest, Z5, EastGapEast, Z6), (WestGapWest, Z7, WestGapEast, Z8),
    ];

    /// <summary>What the level's builders share: the level, its ground, and the list of trouble.</summary>
    private sealed class Site(LevelBuilder builder, Yard yard, List<string> trouble)
    {
        public LevelBuilder Builder { get; } = builder;

        public Yard Yard { get; } = yard;

        public List<string> Trouble { get; } = trouble;

        /// <summary>Ground at the station's far corner: what is only looked at from far off is filed under it.</summary>
        public string Far => Yard.At(34f, 2f);

        /// <summary>The ground at a point, or the far ground with a note of trouble if there is none there.</summary>
        public string At(float x, float z, string what)
        {
            string room = Yard.At(x, z);
            if (room.Length == 0)
            {
                Trouble.Add($"'{what}' at ({x}, {z}) is not on open ground.");
                return Far;
            }

            return room;
        }

        /// <summary>The height of the ground at a point.</summary>
        public float Y(float x, float z) => Yard.HeightAt(x, z);

        /// <summary>A point on the ground.</summary>
        public Vector3 On(float x, float z, float above = 0f) => new(x, Y(x, z) + above, z);

        /// <summary>
        /// Stands something solid on the ground, in the one piece of ground that holds all of it; tried
        /// where it was asked for and then a little to each side, since the ground is cut along every
        /// wall's line. Where no one piece holds it, it is left out and noted.
        /// </summary>
        public bool Stand(string id, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f, float sunk = 0.15f)
        {
            string room = string.Empty;
            foreach ((float dx, float dz) in ((float, float)[])[(0f, 0f), (0.7f, 0f), (-0.7f, 0f), (0f, 0.7f), (0f, -0.7f), (1.4f, 0f), (-1.4f, 0f), (0f, 1.4f), (0f, -1.4f)])
            {
                room = Yard.Holding(x0 + dx - 0.05f, z0 + dz - 0.05f, x1 + dx + 0.05f, z1 + dz + 0.05f);
                if (room.Length > 0)
                {
                    (x0, z0, x1, z1) = (x0 + dx, z0 + dz, x1 + dx, z1 + dz);
                    break;
                }
            }

            if (room.Length == 0)
            {
                Trouble.Add($"'{id}' at ({x0}, {z0}) fits no one piece of ground.");
                return false;
            }

            float foot = MathF.Min(MathF.Min(Y(x0, z0), Y(x1, z1)), MathF.Min(Y(x0, z1), Y(x1, z0)));
            Builder.Prop(id, room, new Vector3(x0, foot - sunk, z0), new Vector3(x1, foot + height, z1), texture, metres);
            return true;
        }

        /// <summary>Something only looked at, over the ground at a point, filed under the ground it is over so that ground's light is on it.</summary>
        public void Show(string id, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1f)
        {
            float x = (x0 + x1) / 2f, z = (z0 + z1) / 2f, foot = Y(x, z);
            Builder.Scenery(id, At(x, z, id), new Vector3(x0, foot + bottom, z0), new Vector3(x1, foot + top, z1), texture, metres);
        }

        /// <summary>Every piece of ground that lies along the outside of a rectangle.</summary>
        public List<string> Around(float x0, float z0, float x1, float z1)
        {
            List<string> found = [];
            void Look(float x, float z)
            {
                if (Yard.At(x, z) is { Length: > 0 } room && !found.Contains(room))
                {
                    found.Add(room);
                }
            }

            const float Out = 0.2f, Every = 0.5f;
            for (float x = x0 + 0.25f; x < x1; x += Every)
            {
                Look(x, z0 - Out);
                Look(x, z1 + Out);
            }

            for (float z = z0 + 0.25f; z < z1; z += Every)
            {
                Look(x0 - Out, z);
                Look(x1 + Out, z);
            }

            return found;
        }
    }
}
