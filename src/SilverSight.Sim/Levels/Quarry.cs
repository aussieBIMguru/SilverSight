using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// QUARRY, the seventh mission of Act Two (◆; R48): an open quarry late in the afternoon, in low sun and
/// dust. Down it unseen to a relay at the bottom, and back up it on foot with men coming down ropes from
/// helicopters.
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up. The pit is a set of steps ("benches") one inside another, each
/// <see cref="Step"/> metres below the last, from the rim down to the floor at 0. A haul road goes down
/// from each to the next by a ramp that lies along the lower one's outer side, on alternate sides of the
/// pit, so the long way down is right round it. This file lays the ground.
/// </remarks>
public static partial class Quarry
{
    /// <summary>The bay name, and the pad the mission starts at.</summary>
    public const string Bay = "quarry", StartPad = "bay.quarry";

    /// <summary>The size of the land, and how far each bench stands above the one inside it, in metres.</summary>
    public const float LandX = 160f, LandZ = 130f, Step = 6f;

    /// <summary>The heights: the rim, the three benches, and the floor.</summary>
    public const float RimY = Step * 4f, HighY = Step * 3f, MiddleY = Step * 2f, LowY = Step, FloorY = 0f;

    /// <summary>How far in from the land's edge each level begins: the rim at 0, then the benches, then the floor.</summary>
    public const float HighIn = 10f, MiddleIn = 22f, LowIn = 34f, FloorIn = 46f;

    /// <summary>How wide the haul road is, how long each ramp of it, and how long the landing at its head.</summary>
    public const float RoadWide = 6f, RampLong = 34f, LandingLong = 7f;

    /// <summary>
    /// How many lengths a ramp is cut into, for the light and the routes. Its open side is a bank that follows the slope
    /// (RoomMeshBuilder.AddEdge); until 28 Dec 2026 each length had a level bank, and the edge looked like a saw.
    /// </summary>
    private const int RampPieces = 10;

    /// <summary>How high the rock stands round the outside of the land.</summary>
    private const float EdgeHigh = 5f;

    private static readonly RoomLook Rock = new("quarry_rock", "quarry_ground", "quarry_rock");

    /// <summary>The last hour of sun: warm, and still bright. A first guess.</summary>
    public static readonly Vector3 Sun = new(0.62f, 0.49f, 0.34f);

    /// <summary>The dust everything fades into, which is the horizon's own colour.</summary>
    private static readonly Vector3 Dust = new(0.78f, 0.55f, 0.33f), Zenith = new(0.3f, 0.37f, 0.52f);

    /// <summary>How far anybody can make you out through the dust, in metres. A first guess: it makes the way down a matter of keeping your distance.</summary>
    public const float DustSight = 22f;

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> rooms = [];

        // Each bench is the ring between its own edge and the next one's. The ramp down to it lies in it:
        // from the rim on the south side, going west; then north, going east; then south again.
        Ring(b, rooms, "rim", 0f, HighIn, RimY, null);
        Ring(b, rooms, "high", HighIn, MiddleIn, HighY, true);
        Ring(b, rooms, "middle", MiddleIn, LowIn, MiddleY, false);
        Ring(b, rooms, "low", LowIn, FloorIn, LowY, true);
        rooms.Add(b.Box("floor", FloorIn, FloorIn, LandX - FloorIn, LandZ - FloorIn, FloorY, RimY + EdgeHigh, Rock, Open));
        BuildLastRamp(b, rooms);
        JoinAll(b, rooms);

        b.Pad(StartPad, "rim.s", new Vector3(20f, RimY, LandZ - 5f), -90f);
        BuildWorks(b);
        BuildPeople(b);
        b.Mission = Mission(b);
        problems = b.Problems;
        LevelDef built = b.Build();
        return built with { Helicopters = Helicopters, HazeMetres = DustSight, Sky = new SkyDef(Zenith, Dust, -2f, "quarry_ground", built.Sky.SkyTexture) };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true,
        Ambient = Sun,
        Fog = new FogDef(Dust, 18f, 150f),
        LightCell = 4f,

        // The sun is low in the west: what faces it glows, and what has its back to it is dark.
        EdgeTextures = ["quarry_rock", "quarry_rock_lit", "quarry_rock", "quarry_rock_shade"],
        TextureMetres = 7f,
    };

    /// <summary>
    /// One bench: four strips round the pit between two distances in from the edge. Where the road comes
    /// down to it, its south or north strip is cut in two along its length: the road against the rock, and
    /// the bench beside it.
    /// </summary>
    /// <param name="b">The level being written.</param>
    /// <param name="rooms">Every piece of ground so far; the new ones are added.</param>
    /// <param name="id">Its name.</param>
    /// <param name="outer">How far in it begins.</param>
    /// <param name="inner">How far in the next begins.</param>
    /// <param name="y">Its height.</param>
    /// <param name="roadOnSouth">Which side the road comes down: south (true), north (false), or none (null).</param>
    private static void Ring(LevelBuilder b, List<string> rooms, string id, float outer, float inner, float y, bool? roadOnSouth)
    {
        float x0 = outer, x1 = LandX - outer, z0 = outer, z1 = LandZ - outer, top = RimY + EdgeHigh;
        float wide = inner - outer;
        if (outer > 0f)
        {
            rooms.Add(b.Box($"{id}.w", x0, z0 + wide, x0 + wide, z1 - wide, y, top, Rock, Open));
        }
        else
        {
            // The rim's west side in three: where the lorry stands is a place of its own, for that is where you are going.
            rooms.Add(b.Box($"{id}.w.north", x0, z0 + wide, x0 + wide, YardNorth, y, top, Rock, Open));
            rooms.Add(b.Box(Yard, x0, YardNorth, x0 + wide, YardSouth, y, top, Rock, Open));
            rooms.Add(b.Box($"{id}.w.south", x0, YardSouth, x0 + wide, z1 - wide, y, top, Rock, Open));
        }

        rooms.Add(b.Box($"{id}.e", x1 - wide, z0 + wide, x1, z1 - wide, y, top, Rock, Open));
        Side(b, rooms, $"{id}.n", x0, z0, x1, z0 + wide, y, roadOnSouth == false, outerIsNorth: true);
        Side(b, rooms, $"{id}.s", x0, z1 - wide, x1, z1, y, roadOnSouth == true, outerIsNorth: false);
    }

    private static void Side(LevelBuilder b, List<string> rooms, string id, float x0, float z0, float x1, float z1, float y, bool road, bool outerIsNorth)
    {
        float top = RimY + EdgeHigh;
        if (!road)
        {
            rooms.Add(b.Box(id, x0, z0, x1, z1, y, top, Rock, Open));
            return;
        }

        // The road lies against the outer rock in the middle of the side, with plain bench at either end.
        float middle = (x0 + x1) / 2f, long2 = (RampLong + LandingLong) / 2f;
        float r0 = outerIsNorth ? z0 : z1 - RoadWide, r1 = r0 + RoadWide;
        float s0 = outerIsNorth ? r1 : z0, s1 = outerIsNorth ? z1 : r0;
        rooms.Add(b.Box($"{id}.west", x0, z0, middle - long2, z1, y, top, Rock, Open));
        rooms.Add(b.Box($"{id}.east", middle + long2, z0, x1, z1, y, top, Rock, Open));
        rooms.Add(b.Box(id, middle - long2, s0, middle + long2, s1, y, top, Rock, Open));

        // South: down towards the west. North: down towards the east.
        float head = outerIsNorth ? middle - long2 : middle + long2 - LandingLong;
        float from = outerIsNorth ? head + LandingLong : middle - long2, slope = (outerIsNorth ? -Step : Step) / RampLong;
        rooms.Add(b.Box($"{id}.landing", head, r0, head + LandingLong, r1, y + Step, top, Rock, Open));
        Ramp(b, rooms, $"{id}.ramp", from, r0, outerIsNorth ? y + Step : y, slope);
    }

    /// <summary>The road's last length, off the lowest bench: along the floor's north side, down towards the east.</summary>
    private static void BuildLastRamp(LevelBuilder b, List<string> rooms)
    {
        // The floor is made again round it: the ramp against the rock, and the rest of the floor in three.
        const float x0 = FloorIn, x1 = LandX - FloorIn, z0 = FloorIn, foot = FloorIn + LandingLong + RampLong;
        b.Change("floor", room => room with { Outline = [new(x0, z0 + RoadWide), new(x1, z0 + RoadWide), new(x1, LandZ - FloorIn), new(x0, LandZ - FloorIn)] });
        float top = RimY + EdgeHigh;
        rooms.Add(b.Box("floor.landing", x0, z0, x0 + LandingLong, z0 + RoadWide, LowY, top, Rock, Open));
        Ramp(b, rooms, "floor.ramp", x0 + LandingLong, z0, LowY, -Step / RampLong);
        rooms.Add(b.Box("floor.n", foot, z0, x1, z0 + RoadWide, FloorY, top, Rock, Open));
    }

    /// <summary>One ramp, in its lengths from west to east.</summary>
    private static void Ramp(LevelBuilder b, List<string> rooms, string id, float west, float north, float westY, float slope)
    {
        const float piece = RampLong / RampPieces;
        for (int i = 0; i < RampPieces; i++)
        {
            rooms.Add(b.Box($"{id}.{i + 1}", west + piece * i, north, west + piece * (i + 1), north + RoadWide, westY + slope * piece * i, RimY + EdgeHigh, Rock, room => Open(room) with { FloorGradient = new Vector2(slope, 0f) }));
        }
    }

    /// <summary>Joins every two pieces of ground that touch.</summary>
    private static void JoinAll(LevelBuilder b, List<string> rooms)
    {
        for (int i = 0; i < rooms.Count; i++)
        {
            for (int j = i + 1; j < rooms.Count; j++)
            {
                if (Touch(b.RoomOf(rooms[i])!, b.RoomOf(rooms[j])!))
                {
                    b.Link(rooms[i], rooms[j], sloping: true);
                }
            }
        }
    }

    private static bool Touch(RoomDef a, RoomDef c)
    {
        (Vector2 a0, Vector2 a1) = (a.Outline[0], a.Outline[2]);
        (Vector2 c0, Vector2 c1) = (c.Outline[0], c.Outline[2]);
        float acrossX = MathF.Min(a1.X, c1.X) - MathF.Max(a0.X, c0.X), acrossZ = MathF.Min(a1.Y, c1.Y) - MathF.Max(a0.Y, c0.Y);
        const float near = 0.01f, shares = 0.1f;
        return (MathF.Abs(acrossX) < near && acrossZ > shares) || (MathF.Abs(acrossZ) < near && acrossX > shares);
    }
}
