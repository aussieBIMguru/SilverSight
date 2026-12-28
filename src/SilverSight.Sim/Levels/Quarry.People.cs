using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// Who is in the quarry: sentries in works vests on the way down, and the men in the two helicopters. Every
// number of men is a first guess, not yet played.
public static partial class Quarry
{
    /// <summary>The men in the first helicopter and in the second.</summary>
    public const int FirstLot = 3, SecondLot = 4;

    private const string FromSecret = "secret", FromCovert = "covert", Sentry = "tunnel_patrol";

    private static void BuildPeople(LevelBuilder b)
    {
        // The rim: one with his back to where you come in, and one by the head of the road.
        Man(b, "rim.1", "rim.s", (58f, 126f), FaceEast, ("rim.s", 84f, 126f, FaceEast));
        Man(b, "rim.2", "rim.s", (104f, 122.6f), FaceNorth);

        // The high bench, west about to the north.
        Man(b, "high.1", "high.s.west", (24f, 113f), FaceNorth, ("high.w", 17f, 92f, FaceNorth));
        Man(b, "high.2", "high.w", (13f, 48f), FaceSouth, ("high.w", 13f, 72f, FaceSouth));
        Man(b, "high.3", "high.n", (52f, 13f), FaceSouth);
        Man(b, "high.4", "high.n", (96f, 16f), FaceWest, "secret", ("high.n", 128f, 16f, FaceEast));

        // The middle bench, east about to the south, and the blasting store on its far side.
        Man(b, "middle.1", "middle.n.east", (118f, 28f), FaceEast, ("middle.e", 131f, 50f, FaceSouth), ("middle.e", 131f, 74f, FaceSouth));
        Man(b, "middle.2", "middle.e", (127f, 93f), FaceSouth);
        Man(b, "middle.3", "middle.w", (31.6f, 70f), FaceEast, ("middle.w", 31.6f, 50f, FaceEast));

        // The low bench.
        Man(b, "low.1", "low.s.west", (50f, 90f), FaceWest, ("low.w", 40f, 72f, FaceNorth));
        Man(b, "low.2", "low.e", (118f, 60f), FaceWest, FromSecret);

        // The floor, round the relay.
        Man(b, "floor.1", "floor", (72f, 58f), FaceEast, ("floor", 72f, 78f, FaceWest));
        Man(b, "floor.2", "floor", (101f, 62f), FaceNorth, ("floor", 104f, 78f, FaceSouth));
        Man(b, "floor.3", "floor", (82f, 79f), FaceEast, FromSecret, ("floor", 106f, 79f, FaceNorth));

        // Three to a helicopter; four in the first from Secret Agent up. (Five and four on Covert was 1 climb in 12.)
        for (int i = 0; i < 4; i++)
        {
            string from = i < 3 ? "agent" : FromSecret;
            b.Guard($"lot.1.{i + 1}", "floor", new Vector3(112f, FloorY, 74f + i * 1.6f), FaceWest, new GuardDef(Wave: FirstLot, Hidden: true) { From = from }, Sentry);
            if (i > 2)
            {
                continue;
            }

            b.Guard($"lot.2.{i + 1}", "high.s.east", new Vector3(148f, HighY, 110f + i * 1.6f), FaceWest, new GuardDef(Wave: SecondLot, Hidden: true) { From = from }, Sentry);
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
