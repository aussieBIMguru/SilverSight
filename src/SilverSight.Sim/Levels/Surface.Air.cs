using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What comes over the ice: the helicopter that brings the player, the three that come after each outpost, the holes the last of them make
// in the lake, and the snowmobiles. How each behaves is the sim's; here is where and when. Every number is a first guess.
public static partial class Surface
{
    /// <summary>The player's own helicopter, and the three that come as one, two and then three outposts are done.</summary>
    public const string Ours = "heli.ours", FirstHeli = "heli.1", SecondHeli = "heli.2", ThirdHeli = "heli.3";

    /// <summary>What the ids of each hole in the ice start with.</summary>
    public static IReadOnlyList<string> Holes { get; } = ["ice.1.", "ice.2.", "ice.3.", "ice.4."];

    /// <summary>Where each hole is: a corner of the lake.</summary>
    public static IReadOnlyList<Vector3> HoleMiddles { get; } = [new(63.5f, 0f, 46.5f), new(86.5f, 0f, 46.5f), new(63.5f, 0f, 63.5f), new(86.5f, 0f, 63.5f)];

    /// <summary>What the two tanks of one that fights can take, and how small a mark its pilot is, in metres: "we can also take out the pilot alternatively but its a much tigher shot".</summary>
    public const float TankHealth = 340f, PilotMark = 0.2f;

    /// <summary>How hard each one's door gun hits, against the usual: there are three of them to stand up to on the hardest clearance.</summary>
    public const float GunScale = 0.35f;

    /// <summary>Waves: the men on each helicopter's ropes, and one for each snowmobile.</summary>
    private const int FirstRopes = 20, SecondRopes = 21, ThirdRopes = 22, FirstSledWave = 30;

    /// <summary>How many are due once that many outposts are done.</summary>
    private const int AfterOne = 1, AfterTwo = 2;

    /// <summary>Where each of the three hangs to let its men down: the tops of the north, the west and the east swells.</summary>
    private static readonly Vector2 FirstHover = new(75f, 26f), SecondHover = new(42f, 55f), ThirdHover = new(106f, 55f);

    /// <summary>All of the open snow, as west, north, east and south: coming out of an outpost is being in it.</summary>
    private static readonly float[] Open = [OutpostDeep, 0f, LandX - OutpostDeep, 98f];

    /// <summary>The survey hut in the middle of the lake and its mast, which a rotor keeps clear of and a machine with nobody steering it hits.</summary>
    private static Vector3 Hut => new(75f, 5.2f, 55f);

    private static IceSiteDef[] Sites => [.. Holes.Select((id, i) => new IceSiteDef(id, HoleMiddles[i]) { Metres = HoleMetres })];

    /// <summary>How wide each hole is with its slabs, from the middle, in metres.</summary>
    private const float HoleMetres = 4.6f;

    private static HelicopterDef[] Helicopters =>
    [
        // In over the west of the field with its open door to the north, so that the bunker, the lake and the fight go by in it. It starts
        // over ground there is: nobody can be carried where there is no room, and from further off they were left standing on the snow.
        new(Ours, Ours + ".", Ours + ".body")
        {
            HoverYaw = -90f, After = Relays, From = new Vector3(-68f, 16f, 8f), Away = new Vector3(40f, 34f, 120f), FlySeconds = 7f, HoverSeconds = 1f, Round = LakeMiddle, CrashAt = LakeMiddle,
        },
        Enemy(FirstHeli, AfterOne, FromCovert, null, new Vector3(20f, 30f, -130f), new Vector3(-60f, 34f, -120f), "A HELICOPTER, FROM THE BUNKER"),
        Enemy(SecondHeli, AfterTwo, FromSecret, FirstHeli, new Vector3(-130f, 28f, -40f), new Vector3(-90f, 34f, -110f), "ANOTHER ONE, FROM THE WEST") with { AfterSeconds = 13f }, // After the launch notice and what Hask says to it.
        Enemy(ThirdHeli, 0, FromAgent, SecondHeli, new Vector3(120f, 30f, -70f), new Vector3(90f, 34f, -110f), "THE LAST ONE, FROM THE RUNWAY"),
    ];

    private static HelicopterDef Enemy(string id, int after, string fights, string? follows, Vector3 from, Vector3 away, string message) => new(id, id + ".", id + ".body")
    {
        After = Relays, AfterCount = after, AfterSeconds = 3f, Follows = follows, Boxes = [Open], From = from, Away = away, Message = message,
        Skin = "heli_skin_arctic", Gunners = 3, GunScale = GunScale, FightsFrom = fights, TankHealth = TankHealth, PilotMark = PilotMark, Round = LakeMiddle, Clear = Hut, CrashAt = HoleMiddles[0], Ice = Sites,
    };

    /// <summary>The rounds the machines go: one over the west swell and the lake's edge, one over the east, and a long one round all of it. None goes where the ice may.</summary>
    private static readonly Vector2[] West = [new(44f, 18f), new(60f, 24f), new(60f, 36f), new(55f, 46f), new(56f, 55f), new(55f, 64f), new(59f, 75f), new(46f, 86f), new(38f, 74f), new(37f, 55f), new(38f, 34f)],
        East = [new(106f, 18f), new(90f, 24f), new(90f, 36f), new(95f, 46f), new(94f, 55f), new(95f, 64f), new(91f, 75f), new(104f, 86f), new(112f, 74f), new(113f, 55f), new(112f, 34f)],
        Around = [new(46f, 88f), new(36f, 70f), new(36f, 40f), new(46f, 17f), new(75f, 17f), new(104f, 17f), new(114f, 40f), new(114f, 70f), new(104f, 88f), new(75f, 89f)],
        Back = [new(104f, 88f), new(114f, 70f), new(114f, 40f), new(104f, 17f), new(75f, 17f), new(46f, 17f), new(36f, 40f), new(36f, 70f), new(46f, 88f), new(75f, 89f)];

    /// <summary>Two after the first outpost and two more after the second (Gavin, 30 Dec 2026: "Can we do two snowmobiles in wave 2 vs 1"), each pair from both sides at once.</summary>
    private static SledDef[] Sleds =>
    [
        Machine(1, West, [new(4f, -34f), new(4f, 2f), new(14f, 14f), new(32f, 17f)], AfterOne, 6f),
        Machine(2, East, [new(146f, -34f), new(146f, 2f), new(136f, 14f), new(118f, 17f)], AfterOne, 9f),
        Machine(3, Around, [new(4f, 114f), new(4f, 96f), new(18f, 89f), new(34f, 89f)], AfterTwo, 8f),
        Machine(4, Back, [new(146f, 114f), new(146f, 96f), new(132f, 89f), new(116f, 89f)], AfterTwo, 24f),
    ];

    /// <summary>How many of them there are.</summary>
    public const int Machines = 4;

    private static SledDef Machine(int number, Vector2[] way, Vector2[] enters, int after, float seconds) => new($"sled.{number}", $"sled.{number}.driver", way)
    {
        Passenger = $"sled.{number}.gun", Enters = enters, After = Relays, AfterCount = after, AfterSeconds = seconds, Boxes = [Open], Obstacles = [new Vector3(Hut.X, Hut.Z, 5.4f)],
        Hunts = Open, Message = number == 1 ? "SNOWMOBILES" : string.Empty,
    };

    private static DropDef[] Drops =>
    [
        new DropDef(FirstRopes, Ropes(FirstHeli)) { Helicopter = FirstHeli, WarnSeconds = 1f }, new DropDef(SecondRopes, Ropes(SecondHeli)) { Helicopter = SecondHeli, WarnSeconds = 1f },
        new DropDef(ThirdRopes, Ropes(ThirdHeli)) { Helicopter = ThirdHeli, WarnSeconds = 1f },
    ];

    private static DropLine[] Ropes(string id) =>
    [
        new DropLine(id + ".land", HoverHigh) { From = id + ".body", Offset = new Vector3(-1.5f, 0f, 0f) }, new DropLine(id + ".land", HoverHigh) { From = id + ".body", Offset = new Vector3(1.5f, 0f, 0f) },
    ];

    /// <summary>How high over the snow they hang, in metres.</summary>
    private const float HoverHigh = 10f;

    private static void BuildAir(Field field)
    {
        LevelBuilder b = field.Builder;
        foreach ((string id, float x, float z) in ((string, float, float)[])[(Ours, StartX, StartZ), (FirstHeli, FirstHover.X, FirstHover.Y), (SecondHeli, SecondHover.X, SecondHover.Y), (ThirdHeli, ThirdHover.X, ThirdHover.Y)])
        {
            // One box, which its ropes hang from: what it looks like is the game's own model, nose to the north where it hangs.
            string room = field.At(x, z, id);
            Vector3 at = field.On(x, z, HoverHigh);
            b.Scenery(id + ".body", room, at + new Vector3(-1.1f, 0f, -2.4f), at + new Vector3(1.1f, 2.1f, 2.4f), "gun_black", 1.6f);
            b.Pad(id + ".land", room, field.On(x, z), FaceSouth);
        }

        for (int i = 0; i < Holes.Count; i++)
        {
            BuildHole(field, Holes[i], HoleMiddles[i], i);
        }
    }

    /// <summary>A hole in the ice: black water in it, and round it the slabs that came up on end, which are cover from then on.</summary>
    private static void BuildHole(Field field, string id, Vector3 at, int which)
    {
        LevelBuilder b = field.Builder;
        string room = field.At(at.X, at.Z, id);

        // The water: three squares turned over one another make a ragged round.
        for (int i = 0; i < 3; i++)
        {
            // Turned as far as they are, their corners still stop inside the ring.
            float half = i == 0 ? 2.66f : 2.1f;
            b.Shifts($"{id}water.{i + 1}", room, at + new Vector3(-half, 0f, -half), at + new Vector3(half, 0.03f + i * 0.012f, half), "tarmac_wet", 5f, i == 0 ? 0f : 10f + which * 11f + i * 30f, solid: false);
        }

        // What stops a body and a bullet: a closed ring of broken ice, square to the world, because that is how a way round a thing is found.
        // Turned slabs with gaps between them let a man in, and nobody who was in found the way out. Four boxes and no more: the way
        // finder keeps count of so many things in one room (RoutePlanner), and the lake is one room with four of these in it.
        const float outer = 3.2f, inner = 2.65f;
        (float X0, float Z0, float X1, float Z1)[] ring = [(-outer, -outer, outer, -inner), (-outer, inner, outer, outer), (-outer, -inner, -inner, inner), (inner, -inner, outer, inner)];
        for (int i = 0; i < ring.Length; i++)
        {
            (float x0, float z0, float x1, float z1) = ring[i];
            b.Shifts($"{id}ring.{i + 1}", room, at + new Vector3(x0, 0f, z0), at + new Vector3(x1, 0.95f + 0.09f * ((i * 5 + which) % 4), z1), "ice_cliff", 2f, 0f, solid: true);
        }

        // The ring is a square tub by itself. Big plates lie over all four sides of it and its corners, each at an angle of its own.
        const int plates = 12;
        for (int i = 0; i < plates; i++)
        {
            float turn = (i + 0.3f * (which % 3)) * MathF.Tau / plates, across = MathF.Max(MathF.Abs(MathF.Sin(turn)), MathF.Abs(MathF.Cos(turn))), reach = 2.95f / across, wide = 0.95f + i * 5 % 4 * 0.16f, high = 1.05f + i * 7 % 5 * 0.16f;
            Vector3 middle = at + new Vector3(MathF.Sin(turn) * reach, 0f, MathF.Cos(turn) * reach), size = new(wide, 0f, 0.34f);
            b.Shifts($"{id}plate.{i + 1}", room, middle - size, middle + size with { Y = high }, "ice_cliff", 2f, turn * 180f / MathF.PI + (i * 11 % 5 - 2) * 9f, solid: false);
        }

        // Slabs up on end all round it, each leaning a different way as near as a box can say it: one tall, one low behind it.
        const int slabs = 9;
        for (int i = 0; i < slabs; i++)
        {
            float turn = (i + 0.5f * (which % 2)) * MathF.Tau / slabs, out1 = 3.5f + 0.35f * (i * 7 % 4) / 3f, wide = 1.5f + 0.5f * (i * 5 % 3), high = 0.75f + 0.28f * (i * 11 % 4);
            Vector3 middle = at + new Vector3(MathF.Sin(turn) * out1, 0f, MathF.Cos(turn) * out1), size = new(wide / 2f, 0f, 0.22f);
            float yaw = turn * 180f / MathF.PI + (i * 13 % 5 - 2) * 7f;
            b.Shifts($"{id}slab.{i + 1}", room, middle - size, middle + size with { Y = high }, "ice_cliff", 2f, yaw, solid: false);
            Vector3 behind = middle + new Vector3(MathF.Sin(turn + 0.3f), 0f, MathF.Cos(turn + 0.3f)) * 0.5f, low = new(wide * 0.4f, 0f, 0.3f);
            b.Shifts($"{id}rubble.{i + 1}", room, behind - low, behind + low with { Y = high * 0.45f }, "snow_fresh", 2f, yaw + 24f, solid: false);
        }
    }
}
