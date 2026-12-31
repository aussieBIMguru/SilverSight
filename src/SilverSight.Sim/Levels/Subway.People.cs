using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// Who is down there: the search party, in track workers' vests over their own black, and three real track workers
// who were told to stay where they were put. Every number of men is a first guess, not yet played.
public static partial class Subway
{
    /// <summary>The patrol that comes down the first station's vent; those who come down the lost station's shafts if it is loud; and the four lots at Quill's door.</summary>
    public const int VentPatrol = 3, NorthShaft = 4, SouthShaft = 5, BehindFirst = 6, VentsFirst = 7, BehindSecond = 8, VentsSecond = 9;

    /// <summary>The track workers. Nobody has told them anything.</summary>
    public static readonly string[] Workers = ["worker.hall", "worker.mess", "worker.siding"];

    /// <summary>Quill, behind the last door.</summary>
    public const string Quill = "quill";

    private const string Patrolman = "tunnel_patrol", FromSecret = "secret", FromCovert = "covert", Pistol = "crimson8";

    /// <summary>A man at a place, walking on to others and back if he has any. Each place gives its own floor's height.</summary>
    private static void Man(LevelBuilder b, string id, string room, float y, (float X, float Z) at, float yaw, GuardDef guard, params (string Room, float X, float Y, float Z, float Yaw)[] round)
    {
        List<string> route = [];
        if (round.Length > 0)
        {
            b.Pad($"{id}.0", room, new Vector3(at.X, y, at.Z), yaw);
            route.Add($"{id}.0");
            for (int i = 0; i < round.Length; i++)
            {
                b.Pad($"{id}.{i + 1}", round[i].Room, new Vector3(round[i].X, round[i].Y, round[i].Z), round[i].Yaw);
                route.Add($"{id}.{i + 1}");
            }
        }

        b.Guard(id, room, new Vector3(at.X, y, at.Z), yaw, route.Count > 0 ? guard with { Route = [.. route] } : guard, Patrolman);
    }

    private static readonly GuardDef Plainly = new(), WithTorch = new() { Torch = true };

    private static void BuildPeople(LevelBuilder b)
    {
        PeopleAtTheFirst(b);
        PeopleAtTheJunction(b);
        PeopleAtTheLost(b);
        PeopleAtTheDoor(b);
    }

    private static void PeopleAtTheFirst(LevelBuilder b)
    {
        // The search party looks for hollow walls, and so has its back to a good many rooms. Between them there is a
        // way past every one of them, crouched, for whoever takes the time (the quiet run in SubwayQuietTests).
        // Two talking beyond the escalators, side on to the door across the hall.
        Man(b, "hall.1", TicketHall, HallY, (24.8f, 23.6f), FaceSouth, Plainly with { ChatsWith = "hall.2", Gun = Pistol });
        Man(b, "hall.2", TicketHall, HallY, (24.8f, 25.2f), FaceNorth, Plainly with { ChatsWith = "hall.1", Gun = Pistol });

        // Down the rope, with their backs to the escalators: one goes off out along the line, the next comes back along the platform.
        b.Pad("vent.land", First, new Vector3(VentX, PlatformY, 4.2f), FaceEast);
        Rope("vent.1", First, 36.6f, 6.8f, VentPatrol, "agent", true, (First, 36f, PlatformY, 1.4f, FaceEast), (NorthRun, 58f, BedY, -1.8f, FaceEast));
        Rope("vent.2", First, 36.6f, 5.4f, VentPatrol, "agent", true, (First, 27f, PlatformY, 6.6f, FaceWest), (First, 6f, PlatformY, 6.6f, FaceEast));
        Man(b, "first.1", First, PlatformY, (4.4f, 5.6f), FaceEast, WithTorch with { From = FromSecret }, (First, 13f, PlatformY, 6.8f, FaceWest));

        Man(b, "run.1", NorthRun, BedY, (76f, -1.8f), FaceWest, WithTorch, (NorthRun, 62f, BedY, -1.8f, FaceEast));
        b.Seated(Workers[0], TicketHall, new Vector3(6.4f, HallY, 30.45f), FaceNorth, "crew");

        void Rope(string id, string room, float x, float z, int wave, string from, bool torch, params (string Room, float X, float Y, float Z, float Yaw)[] round) =>
            Man(b, id, room, PlatformY, (x, z), FaceWest, new GuardDef(Wave: wave, Hidden: true) { From = from, Torch = torch }, round);
    }

    private static void PeopleAtTheJunction(LevelBuilder b)
    {
        Man(b, "north.1", JunctionNorth, PlatformY, (87f, 3f), FaceEast, WithTorch, (JunctionNorth, 106f, PlatformY, 3f, FaceWest));
        Man(b, "north.2", JunctionNorth, PlatformY, (116f, 4.8f), FaceEast, Plainly);
        Man(b, "mess.1", MessRoom, PlatformY, (89.2f, 12f), FaceWest, Plainly with { Gun = Pistol });
        Man(b, "maps.1", MapRoom, PlatformY, (106f, 12.6f), FaceEast, new GuardDef(GuardKind.Officer));
        Man(b, "cabin.1", SignalCabin, CabinY, (102f, 11.6f), FaceSouth, Plainly);
        Man(b, "south.1", JunctionSouth, PlatformY, (88f, 17f), FaceEast, WithTorch, (JunctionSouth, 112f, PlatformY, 17f, FaceWest));
        Man(b, "south.2", JunctionSouth, PlatformY, (113.8f, 15.4f), FaceNorth, Plainly);
        b.Seated(Workers[1], MessRoom, new Vector3(93.4f, PlatformY, 12.75f), FaceNorth, "crew");
    }

    private static void PeopleAtTheLost(LevelBuilder b)
    {
        Man(b, "siding.1", Siding, BedY, (153.6f, 24.7f), FaceWest, WithTorch, (Siding, 138f, BedY, 24.7f, FaceEast));
        Man(b, "siding.2", Siding, BedY, (135.4f, 27.2f), FaceEast, Plainly with { From = FromSecret });
        b.Seated(Workers[2], Siding, new Vector3(154.9f, BedY, 27.6f), FaceWest, "crew");

        Man(b, "lost.1", LostNorth, PlatformY, (170f, 10f), FaceEast, WithTorch, (LostNorth, 187f, PlatformY, 10f, FaceWest));
        Man(b, "lost.2", LostNorth, PlatformY, (199f, 9.4f), FaceNorth, Plainly);
        Man(b, "lost.3", LostNorth, PlatformY, (181.8f, 9f), FaceNorth, Plainly with { From = FromSecret });
        Man(b, "lost.4", LostSouth, PlatformY, (187.6f, 29.8f), FaceSouth, new GuardDef(GuardKind.Officer));
        Man(b, "lost.5", LostSouth, PlatformY, (174f, 29.2f), FaceWest, WithTorch, (LostSouth, 183f, PlatformY, 29.2f, FaceSouth));
        Man(b, "lost.6", LostSouth, PlatformY, (197.8f, 31.9f), FaceSouth, Plainly);
        Man(b, "lost.7", LostSouth, PlatformY, (186.2f, 29.8f), FaceSouth, Plainly with { From = FromSecret });

        b.Pad("shaft.land.n", LostNorth, new Vector3(ShaftNorth.X, PlatformY, ShaftNorth.Y), FaceSouth);
        b.Pad("shaft.land.s", LostSouth, new Vector3(ShaftSouth.X, PlatformY, ShaftSouth.Y), FaceNorth);
        for (int i = 0; i < 3; i++)
        {
            Hidden(b, $"shaft.n.{i + 1}", LostNorth, 208.6f, 9f + i * 1.4f, NorthShaft, i < 2 ? "agent" : FromSecret);
            Hidden(b, $"shaft.s.{i + 1}", LostSouth, 208.6f, 28f + i * 1.4f, SouthShaft, i < 2 ? "agent" : FromCovert);
        }
    }

    private static void PeopleAtTheDoor(LevelBuilder b)
    {
        for (int i = 0; i < 2; i++)
        {
            b.Pad($"door.land.{i + 1}", DoorHall, new Vector3(DoorVents[i].X, PlatformY, DoorVents[i].Y), FaceWest);
        }

        for (int i = 0; i < 3; i++)
        {
            Hidden(b, $"behind.1.{i + 1}", WayIn, 204.2f + i % 2 * 1.6f, 35f + i * 1.3f, BehindFirst, i < 2 ? "agent" : FromSecret);
            Hidden(b, $"behind.2.{i + 1}", WayIn, 204.2f + i % 2 * 1.6f, 38.6f + i * 1.3f, BehindSecond, i < 2 ? "agent" : FromCovert);
            Hidden(b, $"above.1.{i + 1}", DoorHall, 195f, 44.4f + i * 1.3f, VentsFirst, i < 2 ? "agent" : FromCovert);
            Hidden(b, $"above.2.{i + 1}", DoorHall, 195f, 52.6f + i * 1.3f, VentsSecond, i < 1 ? "agent" : i < 2 ? FromSecret : FromCovert);
        }

        b.Host(Quill, Den, new Vector3(163.2f, PlatformY, 50f), FaceEast, "quill");
    }

    private static void Hidden(LevelBuilder b, string id, string room, float x, float z, int wave, string from) =>
        b.Guard(id, room, new Vector3(x, PlatformY, z), FaceWest, new GuardDef(Wave: wave, Hidden: true) { From = from }, Patrolman);

    /// <summary>Where the ropes come down: the first station's vent along its platform, the lost station's two shafts, and the two vents over Quill's door.</summary>
    public const float VentX = 31f;

    /// <inheritdoc cref="VentX"/>
    public static readonly Vector2 ShaftNorth = new(193f, 16f), ShaftSouth = new(176f, 30.4f);

    /// <inheritdoc cref="VentX"/>
    public static readonly Vector2[] DoorVents = [new(187f, 45.2f), new(185.2f, 54.6f)];
}
