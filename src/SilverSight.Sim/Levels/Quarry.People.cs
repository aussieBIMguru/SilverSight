using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// Who is in the quarry: sentries in works vests on the way down, and the men in the two helicopters. Every
// number of men is a first guess, not yet played.
public static partial class Quarry
{
    /// <summary>The men in each helicopter.</summary>
    public const int FirstLot = 3, SecondLot = 4, ThirdLot = 5;

    private const string FromSecret = "secret", FromCovert = "covert", Sentry = "quarry_guard";

    private static void BuildPeople(LevelBuilder b)
    {
        // The rim: one with his back to where you come in, and one by the head of the road.
        Man(b, "rim.1", "rim.s", (58f, 126f), FaceEast, ("rim.s", 84f, 126f, FaceEast));
        Man(b, "rim.2", "rim.s", (104f, 122.6f), FaceNorth);

        // One who comes up the road to meet you (more of them on the way down: Gavin, 28 Dec 2026).
        Man(b, "rim.3", "high.s.west", (54f, 110f), FaceEast, ("high.s", 74f, 110f, FaceEast));

        // By the ladders on the west side, which are the short way: one over the first, one at the foot of the second.
        Man(b, "home.1", "rim.w.south", (6.5f, 84f), FaceSouth, ("rim.w.south", 6.5f, 98f, FaceSouth));
        Man(b, "home.2", "middle.w", (28f, 84f), FaceNorth, ("middle.w", 28f, 74f, FaceNorth));

        // The high bench, west about to the north.
        Man(b, "high.1", "high.s.west", (24f, 113f), FaceNorth, ("high.w", 17f, 92f, FaceNorth));
        Man(b, "high.2", "high.w", (13f, 48f), FaceSouth, ("high.w", 13f, 72f, FaceSouth));
        Man(b, "high.3", "high.n", (52f, 13f), FaceSouth);
        Man(b, "high.4", "high.n", (96f, 16f), FaceWest, "secret", ("high.n", 128f, 16f, FaceEast));

        Man(b, "high.5", "high.w", (18f, 26f), FaceSouth, ("high.w", 19f, 44f, FaceSouth));

        // The middle bench, east about to the south, and the blasting store on its far side.
        Man(b, "middle.1", "middle.n.east", (118f, 28f), FaceEast, ("middle.e", 131f, 50f, FaceSouth), ("middle.e", 131f, 74f, FaceSouth));
        Man(b, "middle.2", "middle.e", (127f, 93f), FaceSouth);
        Man(b, "middle.3", "middle.w", (31.6f, 70f), FaceEast, ("middle.w", 31.6f, 50f, FaceEast));

        Man(b, "middle.4", "middle.s", (104f, 98f), FaceEast, ("middle.e", 131f, 88f, FaceNorth));
        Man(b, "middle.5", "middle.w", (25f, 53f), FaceNorth, FromSecret);

        // The old workings: one at the fork, one who walks the magazine and the passage beyond, one in the blind end.
        Man(b, "workings.1", "workings.fork", (14.6f, 42f), FaceSouth);
        Man(b, "workings.2", Magazine, (17.4f, 77.4f), FaceNorth, ("workings.bend", 28.5f, 75.5f, FaceNorth), ("workings.bend", 28.5f, 68f, FaceEast));
        Man(b, "workings.3", "workings.blind", (17.5f, 66f), FaceSouth, FromSecret);

        // The low bench.
        Man(b, "low.1", "low.s.west", (50f, 90f), FaceWest, ("low.w", 40f, 72f, FaceNorth));
        Man(b, "low.2", "low.e", (118f, 60f), FaceWest, FromSecret);

        Man(b, "low.3", "low.w", (36.5f, 56f), FaceSouth, FromSecret, ("low.w", 38f, 48f, FaceNorth));

        // The floor, round the relay.
        Man(b, "floor.1", "floor", (72f, 58f), FaceEast, ("floor", 72f, 78f, FaceWest));
        Man(b, "floor.2", "floor", (101f, 62f), FaceNorth, ("floor", 104f, 78f, FaceSouth));
        Man(b, "floor.3", "floor", (82f, 81f), FaceEast, FromSecret, ("floor", 97f, 78f, FaceNorth));

        // Three to a helicopter, and two in the second, which comes where two tunnels open. (Four in the first, with three
        // behind each tunnel's mouth, was no climb in 12 on Covert.)
        for (int i = 0; i < 3; i++)
        {
            b.Guard($"lot.1.{i + 1}", "floor", new Vector3(112f, FloorY, 74f + i * 1.6f), FaceWest, new GuardDef(Wave: FirstLot, Hidden: true), Sentry);
            b.Guard($"lot.3.{i + 1}", "high.s.east", new Vector3(148f, HighY, 110f + i * 1.6f), FaceWest, new GuardDef(Wave: ThirdLot, Hidden: true), Sentry);
            if (i < 2)
            {
                b.Guard($"lot.2.{i + 1}", "high.e", new Vector3(147f, HighY, 100f + i * 1.6f), FaceWest, new GuardDef(Wave: SecondLot, Hidden: true), Sentry);
            }
        }
    }
    private static void Man(LevelBuilder b, string id, string room, (float X, float Z) at, float yaw, params (string Room, float X, float Z, float Yaw)[] round) =>
        Man(b, id, room, at, yaw, "agent", round);

    /// <summary>A man at a place, walking on to others and back if he has any.</summary>
    private static void Man(LevelBuilder b, string id, string room, (float X, float Z) at, float yaw, string from, params (string Room, float X, float Z, float Yaw)[] round)
    {
        List<string> route = [];
        if (round.Length > 0)
        {
            b.Pad($"{id}.0", room, On(b, room, at.X, at.Z), yaw);
            route.Add($"{id}.0");
            for (int i = 0; i < round.Length; i++)
            {
                b.Pad($"{id}.{i + 1}", round[i].Room, On(b, round[i].Room, round[i].X, round[i].Z), round[i].Yaw);
                route.Add($"{id}.{i + 1}");
            }
        }

        b.Guard(id, room, On(b, room, at.X, at.Z), yaw, new GuardDef(Route: route.Count > 0 ? [.. route] : null) { From = from }, Sentry);
    }

    /// <summary>A point on a level piece of ground.</summary>
    private static Vector3 On(LevelBuilder b, string room, float x, float z) => new(x, b.RoomOf(room)?.FloorY ?? 0f, z);
}
