using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Pemberton on his round; and, once Quill is taken, the Meridian in every room between. The numbers of men are first
// guesses. The mission is meant to be short.
public static partial class Trial
{
    private const string FromSecret = "secret", FromCovert = "covert", Man = "contractor";

    private static void BuildPeople(LevelBuilder b)
    {
        // Pemberton between the bookcase and his kettle: he spends his time looking at the way in and the way across.
        b.Pad("pemberton.1", Parlour, new Vector3(38.6f, 0f, -17.4f), FaceNorth);
        b.Pad("pemberton.2", Parlour, new Vector3(34.6f, 0f, -14.2f), FaceNorth);
        b.Guard(Pemberton, Parlour, new Vector3(38.6f, 0f, -17.4f), FaceNorth, new GuardDef(Route: ["pemberton.1", "pemberton.2"]) { Watcher = true, NeverYields = true }, "pemberton");
        // In the middle of the mirror, with nobody and nothing between them and it.
        b.Held(QuillHeld, Office, new Vector3(20.8f, 0f, 2.4f), FaceWest, "quill", null, new HeldDef("QUILL") { Stays = true });
        b.Held(PembertonHeld, Office, new Vector3(20.8f, 0f, 3.8f), FaceWest, "pemberton", null, new HeldDef("PEMBERTON") { Stays = true });

        Post("parlour.1", Parlour, 37f, -13f, FaceSouth, "agent");
        Post("parlour.2", Parlour, 44.4f, -20f, FaceWest, "agent");
        Post("parlour.3", Parlour, 34f, -22.6f, FaceSouth, FromSecret);

        // In among the beams, where the button outside will do for all of them at once.
        Walk("grid.1", Grid, (33.4f, -32.8f), (26f, -32.8f), "agent");
        Walk("grid.2", Grid, (22.4f, -30.4f), (31f, -30f), "agent");
        Walk("grid.3", Grid, (19f, -33.8f), (28.2f, -33.9f), "agent");
        Post("grid.4", Grid, 16.6f, -31.6f, FaceEast, FromCovert);

        Post("lane.1", Lane, 4.4f, -15.4f, FaceNorth, "agent");
        Post("lane.2", Lane, 11.8f, -10.4f, FaceNorth, "agent");
        Post("lane.3", Lane, 8f, -22f, FaceNorth, FromSecret);
        Post("line.1", Line, 9f, -3.4f, FaceNorth, "agent");
        Post("line.2", Line, 3f, -3.4f, FaceNorth, FromCovert);
        Post("hall.1", Hall, 6.4f, 3f, FaceNorth, "agent");
        Post("hall.2", Hall, 2f, 6f, FaceEast, FromSecret);

        // With Quill, and with no eyes for the mirror on the wall until something shoots out of the ceiling.
        Captor("office.1", 19.4f, 0.9f, FaceEast, "agent");
        Captor("office.2", 21f, 5.5f, FaceNorth, "agent");
        Captor("office.3", 18.4f, 5f, FaceEast, "agent");
        Captor("office.4", 22.8f, 1f, FaceWest, FromSecret);

        void Post(string id, string room, float x, float z, float yaw, string from) =>
            b.Guard(id, room, new Vector3(x, 0f, z), yaw, new GuardDef(Wave: Intruders, Hidden: true) { From = from }, Man);

        void Captor(string id, float x, float z, float yaw, string from) =>
            b.Guard(id, Office, new Vector3(x, 0f, z), yaw, new GuardDef(Wave: Intruders, Hidden: true) { From = from, Performs = true }, Man);

        void Walk(string id, string room, (float X, float Z) at, (float X, float Z) to, string from)
        {
            b.Pad(id + ".a", room, new Vector3(at.X, 0f, at.Z), at.X < to.X ? FaceEast : FaceWest);
            b.Pad(id + ".b", room, new Vector3(to.X, 0f, to.Z), at.X < to.X ? FaceWest : FaceEast);
            b.Guard(id, room, new Vector3(at.X, 0f, at.Z), FaceEast, new GuardDef(Route: [id + ".a", id + ".b"], Wave: Intruders, Hidden: true) { From = from }, Man);
        }
    }
}
