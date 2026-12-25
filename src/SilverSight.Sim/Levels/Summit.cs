using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// SUMMIT, the tenth mission: an observatory on a mountain top, in a blizzard. One road goes up it and
/// there is no other way: from the cable-car station through a gate, up three legs of a switchback cut
/// into the slope (snow sheds over the first and third, a tunnel in the second), through a second gate
/// onto the terrace with the staff block and the uplink dish, through a third to the summit, and to the
/// dome. It is a fight the whole way (Gavin, 24 Dec 2026: "a run to the top to get to the person at the
/// end"), and the blizzard's whiteouts are the cover.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up, and south is uphill. The land is 90 by 152 metres in six bands across it,
/// each its own <see cref="Yard"/> and each 4 metres higher than the one north of it. Where two bands
/// meet, the upper looks down on the lower over a guard rail and the lower sees a rock face: nobody
/// crosses it. At one end of each band the ground climbs to the next band's height, and there the two
/// are open to each other: that is the hairpin. The ends alternate, so each leg is walked the other way
/// from the one before. West of everything, and north of the station, the mountain falls away.
/// </para>
/// <para>
/// This file lays the land. The buildings, the gates, the dish, the lights and their breakers are in
/// <c>Summit.Buildings.cs</c>, the dome in <c>Summit.Dome.cs</c>, cover and what is only looked at in
/// <c>Summit.Dressing.cs</c>, the mountain itself in <c>Summit.Mountain.cs</c>, and the people and the
/// mission in <c>Summit.People.cs</c>.
/// </para>
/// </remarks>
public static partial class Summit
{
    /// <summary>The pad the mission starts at: inside the cable-car station.</summary>
    public const string StartPad = "bay.summit";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "summit";

    /// <summary>The size of the land.</summary>
    public const float LandX = 90f, LandZ = 152f;

    /// <summary>How much higher each band is than the one below it.</summary>
    public const float Rise = 4f;

    /// <summary>The height of each band's ground: the station's, the road's three legs, the terrace, the summit.</summary>
    public const float StationY = 0f, LegAY = 4f, LegBY = 8f, LegCY = 12f, TerraceY = 16f, SummitY = 20f;

    /// <summary>How high the rock, and every building, stands above the ground at its foot.</summary>
    public const float WallTop = 6f;

    /// <summary>The lines of Z the bands are cut on: the station's ground ends at the first, then each leg, then the terrace.</summary>
    public const float Z1 = 26f, Z2 = 40f, Z3 = 54f, Z4 = 68f, Z5 = 108f;

    /// <summary>A hairpin at the east end: the ground climbs between these two lines of X, and east of them is the next band's height.</summary>
    public const float EastRampWest = 70f, EastRampEast = 82f;

    /// <summary>A hairpin at the west end: the ground climbs from the first line west to the second, and west of that is the next band's height.</summary>
    public const float WestRampEast = 20f, WestRampWest = 8f;

    /// <summary>The tunnel in the second leg: where it starts and ends, and the rock that narrows the leg to it.</summary>
    public const float TunnelWest = 36f, TunnelEast = 56f, TunnelNorth = 44.5f, TunnelSouth = 49.5f;

    /// <summary>The height of the tunnel's roof.</summary>
    public const float TunnelRoofY = LegBY + 3.4f;

    /// <summary>A building's wall, and how tall the guard rail along every drop is.</summary>
    public const float Wall = 0.3f, RailHigh = 1.1f;

    private const float Ceiling = 3f;

    private static readonly RoomLook Ground = new("rock_snow", "snow_fresh", "snow_fresh");
    private static readonly RoomLook Hall = new("metal_panel", "concrete_floor", "shed_iron");
    private static readonly RoomLook Office = new("concrete_wall", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook DomeLook = new("dome_white", "floor_planks", "dome_white");
    private static readonly RoomLook Frame = new("door_frame", "concrete_floor", "door_frame");

    /// <summary>
    /// The light of a blizzard at dusk, off snow: bright to look at, and still dark as the guards count
    /// it on this mission (<see cref="SnowDarkBelow"/>) away from the lamps and floodlights. A first guess.
    /// </summary>
    public static readonly Vector3 Dusk = new(0.47f, 0.51f, 0.6f);

    private static readonly Vector3 Drift = new(0.46f, 0.5f, 0.58f);
    private static readonly Vector3 WarmLamp = new(1.3f, 0.95f, 0.55f);
    private static readonly Vector3 FloodLamp = new(1.5f, 1.5f, 1.4f);

    // Between whiteouts the air is clear enough to see the leg below and the peaks across the valley.
    private static readonly FogDef Snowfall = new(Drift, 12f, 110f);

    private static readonly DoorDef MetalDoor = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);

    private static RoomDef Open(RoomDef room) => room with { OpenSky = true, Ambient = Dusk, Fog = Snowfall, LightCell = 2f, TextureMetres = 3f };

    /// <summary>One band of the mountain: a strip of ground right across it at one height.</summary>
    /// <param name="Id">Its short name; its rooms are "ground.&lt;id&gt;.n".</param>
    /// <param name="Z0">Its north side.</param>
    /// <param name="Z1">Its south side.</param>
    /// <param name="Y">The height of its ground.</param>
    /// <param name="RampEast">True if it climbs to the next band at its east end, false at its west, null if it is the top.</param>
    public readonly record struct Band(string Id, float Z0, float Z1, float Y, bool? RampEast);

    /// <summary>The six bands, from the bottom: the station's forecourt, legs A, B and C, the terrace, the summit.</summary>
    public static IReadOnlyList<Band> Bands { get; } =
    [
        new("f", 0f, Z1, StationY, true), new("a", Z1, Z2, LegAY, false), new("b", Z2, Z3, LegBY, true),
        new("c", Z3, Z4, LegCY, false), new("t", Z4, Z5, TerraceY, true), new("s", Z5, LandZ, SummitY, null),
    ];

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> trouble = [];
        Site site = new(b, trouble);
        foreach (Band band in Bands)
        {
            Yard yard = new(b, "ground." + band.Id, 0f, band.Z0, LandX, band.Z1, band.Y, band.Y + WallTop, Ground, Open)
            {
                EdgeTexture = "rock_snow",
                FenceTexture = "railing",
                FenceHeight = RailHigh,
            };
            if (band.RampEast == true)
            {
                yard.RiseAlongX(EastRampWest, EastRampEast, Rise);
            }
            else if (band.RampEast == false)
            {
                yard.RiseAlongX(WestRampEast, WestRampWest, Rise);
            }

            site.Yards.Add((band, yard));
        }

        BuildRock(site);
        BuildBlocks(site);
        foreach ((_, Yard yard) in site.Yards)
        {
            yard.Build();
        }

        JoinBands(site);
        PaintGround(site);
        BuildBuildings(site);
        BuildDome(site);
        BuildPeople(site);
        BuildDressing(site);
        BuildMountain(site);
        BuildMission(site);

        problems = [.. b.Problems, .. trouble, .. site.Yards.SelectMany(pair => pair.Yard.Problems)];
        LevelDef built = b.Build();

        // The ground was laid open to the sky and its openings reach as high as the sky does; where the
        // tunnel has since been roofed, each opening into it stops at the roof.
        HashSet<string> roofed = [.. built.Rooms.Where(room => !room.OpenSky && room.Id.StartsWith("ground", StringComparison.Ordinal)).Select(room => room.Id)];
        return built.Armed(officers: Weapons.Arsenal.OpusMagnum.Id) with
        {
            Portals = [.. built.Portals.Select(portal => roofed.Contains(portal.RoomA) || roofed.Contains(portal.RoomB) ? portal with { HeadY = MathF.Min(portal.HeadY, TunnelRoofY) } : portal)],

            // Below the mountain there is only cloud: the "sea" is a floor of it, a long way down.
            Sky = new SkyDef(new Vector3(0.34f, 0.37f, 0.45f), Drift, CloudY, "snow", built.Sky.SkyTexture),
            Blizzard = new BlizzardDef(),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>
    /// The rock that stands on the bands: the shoulder the first gate is set against, the spur the tunnel
    /// goes through, the bluff over the terrace, the crest behind the dome. And the three gate walls.
    /// </summary>
    private static void BuildRock(Site s)
    {
        // East of the forecourt the mountain comes down to the foot of the road.
        s.Rock("rock.shoulder", 58f, 0f, LandX, 10f);

        // The tunnel: the second leg is pinched to five metres between two shoulders of rock, and roofed.
        s.Rock("rock.tunnel.north", TunnelWest, Z2, TunnelEast, TunnelNorth);
        s.Rock("rock.tunnel.south", TunnelWest, TunnelSouth, TunnelEast, Z3);

        // The bluff over the terrace's east end: the last ramp runs under it.
        s.Rock("rock.bluff", GateTerraceX, Z4, LandX, 94f);

        // The crest behind the dome, which the summit's east end runs along the foot of.
        s.Rock("rock.crest", 60f, 128f, LandX, LandZ);

        // The gates: a concrete wall right across the way, with one door in it (Summit.Buildings.cs).
        s.Rock("gate.station.wall", GateStationX, 10f, GateStationX + GateThick, Z1, "concrete_wall");
        s.Rock("gate.road.wall", GateRoadX, Z3, GateRoadX + GateThick, Z4, "concrete_wall");
        s.Rock("gate.terrace.wall", GateTerraceX, 94f, GateTerraceX + GateThick, Z5, "concrete_wall");

        // No piece of ground crosses these lines: each leg then has a road and a verge under the rock,
        // and props that stand along it have pieces of ground of a size to stand in.
        foreach ((Band band, Yard yard) in s.Yards)
        {
            foreach (float x in (float[])[30f, 44f, 58f])
            {
                yard.SplitAlongX(x);
            }

            if (band.Id is "a" or "b" or "c")
            {
                yard.SplitAlongZ(band.Z1 - VergeDeep);
            }
        }

        // The tunnel's rock stands right up to the third leg's edge: that leg is cut at its ends, so that
        // the pieces of it along the rock's top can have a rail there and not a wall (JoinBands).
        s.YardOf("c").SplitAlongX(TunnelWest);
        s.YardOf("c").SplitAlongX(TunnelEast);
        s.YardOf("f").SplitAlongZ(10f);
        s.YardOf("t").SplitAlongZ(94f);
        s.YardOf("s").SplitAlongZ(118f);
        s.YardOf("s").SplitAlongZ(128f);
    }

    /// <summary>How deep the verge of fresh snow under each leg's rock face is.</summary>
    public const float VergeDeep = 2.4f;

    /// <summary>
    /// Joins each band to the one above it. Where the two are at one height (the head of a hairpin) they
    /// are open to each other; everywhere else there is a rail along the upper one's edge, which is seen
    /// and shot across and never crossed.
    /// </summary>
    private static void JoinBands(Site s)
    {
        LevelBuilder b = s.Builder;
        for (int i = 0; i + 1 < s.Yards.Count; i++)
        {
            (Band lower, Yard low) = s.Yards[i];
            (Band upper, Yard high) = s.Yards[i + 1];
            foreach ((string below, float bx0, float bz0, float bx1, float bz1) in s.GroundOf(lower))
            {
                if (MathF.Abs(bz1 - lower.Z1) > 0.01f)
                {
                    continue;
                }

                foreach ((string above, float ax0, float az0, float ax1, _) in s.GroundOf(upper))
                {
                    float x0 = MathF.Max(bx0, ax0), x1 = MathF.Min(bx1, ax1);
                    if (MathF.Abs(az0 - upper.Z0) > 0.01f || x1 - x0 < 0.1f)
                    {
                        continue;
                    }

                    float z = lower.Z1;
                    bool level = MathF.Abs(low.HeightAt(x0 + 0.02f, z - 0.02f) - high.HeightAt(x0 + 0.02f, z + 0.02f)) < 0.02f
                        && MathF.Abs(low.HeightAt(x1 - 0.02f, z - 0.02f) - high.HeightAt(x1 - 0.02f, z + 0.02f)) < 0.02f;
                    b.Link(below, above, fence: !level);
                }
            }
        }

        // The world's edge: a rail, and the drop beyond it, along the whole west side, north of the
        // station and south of the summit.
        foreach ((Band band, _) in s.Yards)
        {
            foreach ((string id, float x0, float z0, float x1, float z1) in s.GroundOf(band))
            {
                List<int> rails = [];
                if (x0 < 0.01f)
                {
                    rails.Add(LevelBuilder.West);
                }

                if (band.Id == "f" && z0 < 0.01f)
                {
                    rails.Add(LevelBuilder.North);
                }

                // Over the tunnel's rock, which stands against the third leg from below: a rail, and its snowy top beyond.
                if (band.Id == "c" && z0 < Z3 + 0.01f && x0 > TunnelWest - 0.01f && x1 < TunnelEast + 0.01f)
                {
                    rails.Add(LevelBuilder.North);
                }

                if (band.Id == "s" && z1 > LandZ - 0.01f)
                {
                    rails.Add(LevelBuilder.South);
                }

                if (rails.Count > 0)
                {
                    b.Change(id, def => def with { RailEdges = [.. rails] });
                }
            }
        }
    }

    /// <summary>Floors the road as packed snow and leaves the rest as it fell; roofs the tunnel.</summary>
    private static void PaintGround(Site s)
    {
        foreach ((Band band, _) in s.Yards)
        {
            foreach ((string id, float x0, float z0, float x1, float z1) in s.GroundOf(band))
            {
                Vector2 middle = new((x0 + x1) / 2f, (z0 + z1) / 2f);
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
    }

    /// <summary>Whether a point in plan is in the tunnel.</summary>
    public static bool InTunnel(Vector2 at) => at.X > TunnelWest && at.X < TunnelEast && at.Y > TunnelNorth && at.Y < TunnelSouth;

    /// <summary>
    /// Whether a point in plan is on the road, where the snow is packed: the three legs but for the verge
    /// under their rock, the forecourt's way from the station to its ramp, and the last ramp.
    /// </summary>
    public static bool OnRoad(Vector2 at) =>
        (at.Y > Z1 && at.Y < Z4 && !(at.Y > Z2 - VergeDeep && at.Y < Z2) && !(at.Y > Z3 - VergeDeep && at.Y < Z3) && !(at.Y > Z4 - VergeDeep))
        || (at.Y > 10f && at.Y < Z1 && at.X > 30f)
        || (at.Y > 94f && at.Y < Z5 && at.X > 58f)
        || (at.Y > Z5 && at.Y < 118f && at.X > 30f);

    /// <summary>
    /// The stage a point in plan is in, from 1: the station, the road (its three legs), the terrace, the
    /// summit. A hairpin belongs to the stage below it.
    /// </summary>
    public static int StageOf(Vector2 at) => at.Y < Z1 ? 1 : at.Y < Z4 ? 2 : at.Y < Z5 ? 3 : 4;

    /// <summary>
    /// The five climbs, in the order they are made, as west, north, east, south: the only ways from each
    /// band to the next.
    /// </summary>
    public static IReadOnlyList<(float X0, float Z0, float X1, float Z1)> Ramps { get; } =
    [
        (EastRampWest, 0f, EastRampEast, Z1), (WestRampWest, Z1, WestRampEast, Z2), (EastRampWest, Z2, EastRampEast, Z3),
        (WestRampWest, Z3, WestRampEast, Z4), (EastRampWest, Z4, EastRampEast, Z5),
    ];

    /// <summary>How far down the cloud lies under the mountain.</summary>
    public const float CloudY = -34f;

    /// <summary>What the level's builders share: the level, its bands of ground, and the list of trouble.</summary>
    private sealed class Site(LevelBuilder builder, List<string> trouble)
    {
        public LevelBuilder Builder { get; } = builder;

        public List<(Band Band, Yard Yard)> Yards { get; } = [];

        public List<string> Trouble { get; } = trouble;

        /// <summary>Ground at the forecourt's edge: what is only looked at from far off is filed under it.</summary>
        public string Far => YardOf("f").At(40f, 4f);

        public Yard YardOf(string band) => Yards.First(pair => pair.Band.Id == band).Yard;

        /// <summary>The band a line of Z is in, and its ground.</summary>
        public (Band Band, Yard Yard) BandAt(float z)
        {
            foreach ((Band band, Yard yard) in Yards)
            {
                if (z < band.Z1)
                {
                    return (band, yard);
                }
            }

            return Yards[^1];
        }

        /// <summary>Every piece of a band's ground, with its sides: west, north, east, south.</summary>
        public IEnumerable<(string Id, float X0, float Z0, float X1, float Z1)> GroundOf(Band band)
        {
            string prefix = "ground." + band.Id + ".";
            foreach (string id in Builder.RoomIds.Where(id => id.StartsWith(prefix, StringComparison.Ordinal)).ToArray())
            {
                if (Builder.RoomOf(id) is RoomDef room)
                {
                    yield return (id, room.Outline.Min(point => point.X), room.Outline.Min(point => point.Y), room.Outline.Max(point => point.X), room.Outline.Max(point => point.Y));
                }
            }
        }

        /// <summary>The ground at a point; empty if it is in rock or a building.</summary>
        public string Ground(float x, float z) => BandAt(z).Yard.At(x, z);

        /// <summary>The ground at a point, or the far ground with a note of trouble if there is none there.</summary>
        public string At(float x, float z, string what)
        {
            string room = Ground(x, z);
            if (room.Length == 0)
            {
                Trouble.Add($"'{what}' at ({x}, {z}) is not on open ground.");
                return Far;
            }

            return room;
        }

        /// <summary>The height of the ground at a point.</summary>
        public float Y(float x, float z) => BandAt(z).Yard.HeightAt(x, z);

        /// <summary>A point on the ground.</summary>
        public Vector3 On(float x, float z, float above = 0f) => new(x, Y(x, z) + above, z);

        /// <summary>
        /// Stands rock (or a wall) on a band: nothing walks, sees or shoots through it. Its top is under
        /// snow, since the bands above look down on it; and where it stands on its band's north edge its
        /// outer face is drawn too, above what the band below already draws of it.
        /// </summary>
        public void Rock(string id, float x0, float z0, float x1, float z1, string texture = "rock_snow")
        {
            (Band band, Yard yard) = BandAt((z0 + z1) / 2f);
            yard.Solid(id, x0, z0, x1, z1, texture);
            Topped.Add((id, x0, z0, x1, z1, band.Y + WallTop, texture, MathF.Abs(z0 - band.Z0) < 0.01f && band.Y > 0f));
        }

        /// <summary>What has been stood on the bands and wants its top drawn once the ground is laid.</summary>
        public List<(string Id, float X0, float Z0, float X1, float Z1, float Top, string Texture, bool NorthFace)> Topped { get; } = [];

        /// <summary>
        /// Stands something solid on the ground, in the one piece of ground that holds all of it; tried
        /// where it was asked for and then a little to each side, since the ground is cut along every
        /// wall's line. Where no one piece holds it, it is left out and noted. Out of doors it has snow on it.
        /// </summary>
        public bool Stand(string id, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f, float sunk = 0.15f, bool snow = true)
        {
            Yard yard = BandAt((z0 + z1) / 2f).Yard;
            string room = string.Empty;
            foreach ((float dx, float dz) in ((float, float)[])[(0f, 0f), (0.7f, 0f), (-0.7f, 0f), (0f, 0.7f), (0f, -0.7f), (1.4f, 0f), (-1.4f, 0f), (0f, 1.4f), (0f, -1.4f)])
            {
                room = yard.Holding(x0 + dx - 0.05f, z0 + dz - 0.05f, x1 + dx + 0.05f, z1 + dz + 0.05f);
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
            bool roofed = Builder.RoomOf(room) is { OpenSky: false };
            if (snow && !roofed && texture != "snow_fresh" && x1 - x0 > 0.5f && z1 - z0 > 0.5f)
            {
                Builder.Scenery(id + ".snow", room, new Vector3(x0 + 0.04f, foot + height, z0 + 0.04f), new Vector3(x1 - 0.04f, foot + height + 0.12f, z1 - 0.04f), "snow_fresh", 2f);
            }

            return true;
        }

        /// <summary>Something only looked at, over the ground at a point, filed under the ground it is over so that ground's light is on it.</summary>
        public void Show(string id, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1f, float yaw = 0f)
        {
            float x = (x0 + x1) / 2f, z = (z0 + z1) / 2f, foot = Y(x, z);
            Builder.Scenery(id, At(x, z, id), new Vector3(x0, foot + bottom, z0), new Vector3(x1, foot + top, z1), texture, metres, yaw);
        }

        /// <summary>Every piece of ground that lies along the outside of a rectangle.</summary>
        public List<string> Around(float x0, float z0, float x1, float z1)
        {
            List<string> found = [];
            void Look(float x, float z)
            {
                if (Ground(x, z) is { Length: > 0 } room && !found.Contains(room))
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
