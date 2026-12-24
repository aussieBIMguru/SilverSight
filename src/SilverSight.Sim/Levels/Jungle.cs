using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// JUNGLE, the eighth mission (CAMPAIGN 8 ◆): a camp behind a palisade at the head of a river, at dawn,
/// in mist. The first half is alone and quiet: from a landing at the river's mouth up three gullies and
/// in at the back of the camp, by a drain or by the hill. A charge on the inside of the gate ends that
/// half; six commandos come through it, and the second half is a fight across the camp beside them.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up. The land is 200 by 92 metres. Everything west of the falls is at 0 and
/// everything east of them 3 metres higher, the hill 3 more; the ground is one <see cref="Yard"/>, with
/// rock for the gullies' banks and the palisade as thin blocks of it.
/// </para>
/// <para>
/// This file lays the land. The camp's buildings, gate, guns and mast are in <c>Jungle.Camp.cs</c>,
/// trees, water and the rest of what makes it a jungle in <c>Jungle.Dressing.cs</c>, and the people
/// and the mission in <c>Jungle.People.cs</c>.
/// </para>
/// </remarks>
public static partial class Jungle
{
    /// <summary>The pad the mission starts at: the landing, facing up the river.</summary>
    public const string StartPad = "bay.jungle";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "jungle";

    /// <summary>The size of the land.</summary>
    public const float LandX = 200f, LandZ = 92f;

    /// <summary>The height of the camp's ground, of the hilltop, and of every bank, wall and palisade above its own ground.</summary>
    public const float CampY = 3f, HillY = 6f, WallTop = 4.5f;

    /// <summary>The gullies: the river's bed, between rock, from the landing to the foot of the hill.</summary>
    public const float GullyNorth = 62f, GullySouth = 78f, LandingEast = 28f, LandingWater = 14f;

    /// <summary>The falls: the ground climbs between these two lines of X, on both sides of a rock that parts the water.</summary>
    public const float FallsWest = 88f, FallsEast = 102f;

    /// <summary>The camp inside its palisade, the gate in its west side, and the wicket in its east side.</summary>
    public const float CampWest = 112f, CampNorth = 8f, CampEast = 160f, CampSouth = 54f, GateNorth = 28f, GateSouth = 34f, WicketNorth = 30f, WicketSouth = 32f;

    /// <summary>The drain through the rock under the camp's south side.</summary>
    public const float DrainWest = 130f, DrainEast = 132f;

    /// <summary>How thick the palisade is, and a building's wall.</summary>
    public const float Stake = 0.4f, Wall = 0.3f;

    private const float Ceiling = 2.8f;

    /// <summary>How fast the river runs in its beds, and over the falls, in metres a second. First guesses.</summary>
    public const float RiverFlow = 0.7f, FallsFlow = 3.2f;

    private static readonly RoomLook Ground = new("rock_wet", "jungle_floor", "jungle_floor");
    private static readonly RoomLook Hut = new("timber_wall", "floor_planks", "thatch");
    private static readonly RoomLook Shed = new("metal_panel", "concrete_floor", "hull_plate");
    private static readonly RoomLook Frame = new("door_frame", "floor_planks", "door_frame");

    /// <summary>
    /// First light through mist: brighter than a night level, and still under the line guards count as
    /// dark (<see cref="Actors.GuardTuning.DarkBelow"/>) away from the camp's lamps. A first guess.
    /// </summary>
    public static readonly Vector3 Dawn = new(0.27f, 0.32f, 0.29f);

    private static readonly Vector3 Mist = new(0.5f, 0.58f, 0.54f);
    private static readonly Vector3 WarmLamp = new(1.3f, 0.95f, 0.55f);

    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_wood", OpenSeconds: 0.6f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> trouble = [];
        Yard yard = new(b, "ground", 0f, 0f, LandX, LandZ, 0f, WallTop, Ground, room => room with
        {
            Ambient = Dawn,
            Fog = new FogDef(Mist, 7f, 58f),
            LightCell = 2f,
            TextureMetres = 3f,
        })
        {
            EdgeTexture = "jungle_wall",
            FenceTexture = "fence_wire",
            FenceHeight = 2.6f,
        };

        yard.RiseAlongX(FallsWest, FallsEast, CampY);
        yard.RiseAlongX(170f, 182f, HillY - CampY);

        Site site = new(b, yard, trouble);
        BuildRock(yard);
        BuildPalisade(yard);
        BuildCampBlocks(site);
        yard.Build();
        PaintGround(site);
        BuildCamp(site);
        BuildPeople(site);
        BuildDressing(site);
        BuildMission(site);

        problems = [.. b.Problems, .. trouble, .. yard.Problems];
        LevelDef built = b.Build();
        return built with
        {
            // Beyond the trees there is only mist: the "sea" is a floor of it, below the lowest ground.
            Sky = new SkyDef(new Vector3(0.56f, 0.64f, 0.62f), Mist, -0.6f, "jungle_floor", built.Sky.SkyTexture),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>The banks: rock north and south of the river, the rock that parts the falls, and the camp's south side.</summary>
    private static void BuildRock(Yard yard)
    {
        // North of the landing, and along the north bank to the falls, with one way up to the track.
        yard.Solid("rock.landing", 0f, 56f, LandingEast, GullyNorth, "rock_wet");
        yard.Solid("rock.north.west", LandingEast, 56f, 46f, GullyNorth, "rock_wet");
        yard.Solid("rock.north.mid", 50f, 56f, 108f, GullyNorth, "rock_wet");

        // Under the camp the bank is thicker and is the camp's own south side; the drain goes through it.
        yard.Solid("rock.camp.west", 108f, CampSouth, DrainWest, GullyNorth, "rock_wet");
        yard.Solid("rock.camp.east", DrainEast, CampSouth, 164f, GullyNorth, "rock_wet");

        // The south bank, all the way.
        yard.Solid("rock.south", LandingEast, GullySouth, LandX, LandZ, "rock_wet");

        // The rock the falls come down either side of: the open water to the south, the cave to the north.
        yard.Solid("rock.falls", FallsWest, 68f, FallsEast, 72f, "rock_wet");

        // No piece of ground crosses a bank's line, the track's edges, or the lines the camp is drawn on:
        // each is then wholly river, track, camp or jungle, and can be floored and named as that.
        yard.SplitAlongZ(GullyNorth);
        yard.SplitAlongZ(GullySouth);
        yard.SplitAlongZ(GateNorth);
        yard.SplitAlongZ(GateSouth);
        yard.SplitAlongX(LandingEast);
        yard.SplitAlongX(LandingWater);
        yard.SplitAlongX(CampWest);
        yard.SplitAlongX(CampWest + Stake);
        yard.SplitAlongX(CampEast + Stake);
        yard.SplitAlongX(164f);
        yard.SplitAlongX(100f);
    }

    /// <summary>The palisade: three sides of stakes (the fourth is the rock), a gateway west and a wicket east.</summary>
    private static void BuildPalisade(Yard yard)
    {
        yard.Solid("palisade.north", CampWest, CampNorth, CampEast + Stake, CampNorth + Stake, "palisade");
        yard.Solid("palisade.west.north", CampWest, CampNorth + Stake, CampWest + Stake, GateNorth, "palisade");
        yard.Solid("palisade.west.south", CampWest, GateSouth, CampWest + Stake, CampSouth, "palisade");
        yard.Solid("palisade.east.north", CampEast, CampNorth + Stake, CampEast + Stake, WicketNorth, "palisade");
        yard.Solid("palisade.east.south", CampEast, WicketSouth, CampEast + Stake, CampSouth, "palisade");
    }

    /// <summary>Floors each piece of ground as what it is: river bed, track, the camp's beaten earth, or the jungle's litter.</summary>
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

            string floor = InRiver(middle) ? "river_shallows" : InCamp(middle) || OnTrack(middle) ? "mud_track" : "jungle_floor";
            // The river runs down to the landing (R29: "the water flowing down"): slowly in the beds, fast
            // where the ground falls, and out of the drain into the upper bed.
            bool falls = room.FloorGradient != Vector2.Zero, drain = middle.Y < GullyNorth;
            Vector2 flow = floor != "river_shallows" ? Vector2.Zero : falls ? new Vector2(-FallsFlow, 0f) : drain ? new Vector2(-0.1f, RiverFlow) : new Vector2(-RiverFlow, 0f);
            s.Builder.Change(id, def => def with { Look = def.Look with { Floor = floor }, FloorFlow = flow });
        }
    }

    /// <summary>Whether a point in plan is on the river: the gullies, the drain, and the water's edge of the landing.</summary>
    public static bool InRiver(Vector2 at) =>
        (at.Y > GullyNorth && at.Y < GullySouth && at.X > LandingWater && at.X < 164f) || (at.X > DrainWest && at.X < DrainEast && at.Y > CampSouth && at.Y < GullyNorth);

    /// <summary>Whether a point in plan is inside the palisade.</summary>
    public static bool InCamp(Vector2 at) => at.X > CampWest + Stake && at.X < CampEast && at.Y > CampNorth + Stake && at.Y < CampSouth;

    /// <summary>Whether a point in plan is on the track that runs from the west edge to the gate.</summary>
    public static bool OnTrack(Vector2 at) => at.X <= CampWest + Stake && at.Y > GateNorth && at.Y < GateSouth;

    /// <summary>What the level's builders share: the level, its ground, and the list of trouble.</summary>
    private sealed class Site(LevelBuilder builder, Yard yard, List<string> trouble)
    {
        public LevelBuilder Builder { get; } = builder;

        public Yard Yard { get; } = yard;

        public List<string> Trouble { get; } = trouble;

        /// <summary>Ground in the far north-west corner: what lies off the land altogether is filed under it.</summary>
        public string Far => Yard.At(4f, 4f);

        /// <summary>
        /// Ground a long way from a point, to file under it what is only looked at there. Something
        /// filed under the ground it stands on is solid to whoever is on that ground, and stops their
        /// bullets; filed far off it is in nobody's way, and is still drawn whenever the sky is in view.
        /// </summary>
        public string Away(float x, float z)
        {
            foreach ((float px, float pz) in ((float, float)[])[(4f, 4f), (196f, 4f), (96f, 2f), (196f, 70f), (4f, 50f)])
            {
                if (Vector2.Distance(new Vector2(px, pz), new Vector2(x, z)) > 45f && Yard.At(px, pz) is { Length: > 0 } room)
                {
                    return room;
                }
            }

            return Far;
        }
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
        /// Stands something solid on the ground, in the one piece of ground that holds all of it. Where
        /// no one piece does it is left out and noted: a thing across two rooms is missed by half of them.
        /// </summary>
        public bool Stand(string id, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1f, float yaw = 0f, float sunk = 0.2f)
        {
            // Tried where it was asked for, then a little to each side: the ground is cut into pieces
            // along every wall's line, and a crate that straddles a cut is moved off it, not left out.
            // Turned, it reaches further than its sides: by up to a fifth of its length each way.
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
                return false;
            }
            float foot = MathF.Min(MathF.Min(Y(x0, z0), Y(x1, z1)), MathF.Min(Y(x0, z1), Y(x1, z0)));
            Builder.Prop(id, room, new Vector3(x0, foot - sunk, z0), new Vector3(x1, foot + height, z1), texture, metres, yaw);
            return true;
        }

        /// <summary>Something only looked at, standing on the ground at a point: it is in nobody's way and stops no bullet.</summary>
        public void Show(string id, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1f, float yaw = 0f)
        {
            float foot = Y((x0 + x1) / 2f, (z0 + z1) / 2f);
            Builder.Scenery(id, Away((x0 + x1) / 2f, (z0 + z1) / 2f), new Vector3(x0, foot + bottom, z0), new Vector3(x1, foot + top, z1), texture, metres, yaw);
        }
    }
}
