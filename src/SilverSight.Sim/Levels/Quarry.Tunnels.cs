using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// The old workings under the west side, where the charges are kept, and the short tunnels men come out of once the alarm
// is on (Gavin, 28 Dec 2026: "some tunnels in the quarry you have to navigate for the charges to take down the relay",
// "some tunnel entries that emit guards during the alarm/escape phase"). All of it lies under a bench: rooms may lie one
// over another, and a tunnel's mouth is an opening low in a bench's own wall.
public static partial class Quarry
{
    /// <summary>The charges for the relay, and the room they are in.</summary>
    public const string Charges = "workings.charges", Magazine = "workings.magazine";

    /// <summary>The way into the old workings, off the middle bench, and the way out, onto the low one.</summary>
    public const string WorkingsIn = "workings.in", WorkingsOut = "workings.out";

    /// <summary>The first wave of the men behind tunnel mouths; each mouth has the next number.</summary>
    public const int FirstMouth = 10;

    /// <summary>How high a tunnel is, and how many lengths the way down is cut into.</summary>
    private const float TunnelHigh = 2.6f;

    private const int DownPieces = 4;

    private const string Timber = "timber_wall";

    private static readonly RoomLook Bored = new("quarry_rock_shade", "quarry_ground_dark", "quarry_rock_shade");

    private static readonly Vector3 Lantern = new(1f, 0.66f, 0.32f);

    private static RoomDef Under(RoomDef room) => room with
    {
        Ambient = new Vector3(0.15f, 0.12f, 0.095f),
        Fog = new FogDef(new Vector3(0.05f, 0.035f, 0.025f), 6f, 40f),
        TextureMetres = 4f,
        LightCell = 1.5f,
        Echo = 0.8f,
    };

    /// <summary>
    /// The old workings: in from the middle bench at the west, a fork with a dead end, down a slope to the bottom of the
    /// low bench, the magazine with the charges, and out by a crooked passage to the low bench. Also a short cut, for
    /// whoever can get through it.
    /// </summary>
    private static void BuildWorkings(LevelBuilder b)
    {
        const float slope = 1.5f, piece = 5f;
        b.Box(WorkingsIn, 17f, 44f, MiddleIn, 47f, MiddleY, MiddleY + TunnelHigh, Bored, Under);
        b.Box("workings.fork", 12f, 40f, 17f, 51f, MiddleY, MiddleY + 3f, Bored, Under);
        b.Link("middle.w", WorkingsIn);
        b.Link(WorkingsIn, "workings.fork");
        string above = "workings.fork";
        for (int i = 0; i < DownPieces; i++)
        {
            float head = MiddleY - slope * i, z = 51f + piece * i;
            string down = b.Box($"workings.down.{i + 1}", 12f, z, 15f, z + piece, head, head + TunnelHigh, Bored, room => Under(room) with { FloorGradient = new Vector2(0f, -slope / piece) });
            b.Link(above, down);
            above = down;
        }

        b.Box(Magazine, 11f, 71f, 20f, 80f, LowY, LowY + 3.6f, Bored, Under);
        b.Box("workings.blind", 16f, 62f, 19f, 71f, LowY, LowY + TunnelHigh, Bored, Under);
        b.Box("workings.east", 20f, 74f, 27f, 77f, LowY, LowY + TunnelHigh, Bored, Under);
        b.Box("workings.bend", 27f, 66f, 30f, 77f, LowY, LowY + TunnelHigh, Bored, Under);
        b.Box(WorkingsOut, 30f, 66f, LowIn, 69f, LowY, LowY + TunnelHigh, Bored, Under);
        b.Link(above, Magazine);
        b.Link("workings.blind", Magazine);
        b.Link(Magazine, "workings.east");
        b.Link("workings.east", "workings.bend");
        b.Link("workings.bend", WorkingsOut);
        b.Link(WorkingsOut, "low.w");

        // The magazine: charges on a bench at the far end, powder in crates to go round, and a cart on its rails.
        b.Prop("workings.bench", Magazine, new Vector3(12.4f, LowY, 78.6f), new Vector3(15.4f, LowY + 0.85f, 79.6f), "crate_wood", 1f);
        b.Item(Charges, Magazine, new Vector3(13.9f, LowY + 0.9f, 79.05f), ItemKind.Charge);
        b.Scenery("workings.sign", Magazine, new Vector3(13.2f, LowY + 1.3f, 79.94f), new Vector3(14.6f, LowY + 2.7f, 79.99f), "sign_danger", 1.4f);
        b.Prop("workings.crate.1", Magazine, new Vector3(16f, LowY, 73.6f), new Vector3(17.5f, LowY + 1.5f, 75.1f), "crate_wood", 1.5f);
        b.Prop("workings.crate.2", Magazine, new Vector3(13.2f, LowY, 75f), new Vector3(14.4f, LowY + 1.2f, 76.2f), "crate_wood", 1.2f);
        b.Prop("workings.crate.3", Magazine, new Vector3(18.4f, LowY, 78.4f), new Vector3(19.8f, LowY + 1.4f, 79.8f), "crate_wood", 1.4f);
        b.Item("workings.vest", "workings.blind", new Vector3(17.5f, LowY, 63.2f), ItemKind.Armour);
        b.Prop("workings.fall", "workings.blind", new Vector3(16f, LowY, 62f), new Vector3(19f, LowY + 1.5f, 62.7f), PlainRock, 3f);
        b.Prop("workings.cart", "workings.fork", new Vector3(12.8f, MiddleY + 0.3f, 48.4f), new Vector3(14f, MiddleY + 1.15f, 50.2f), "hull_rust", 1f);
        foreach (float rail in (float[])[12.95f, 13.75f])
        {
            b.Scenery($"workings.rail.{rail:0}", "workings.fork", new Vector3(rail, MiddleY, 40.4f), new Vector3(rail + 0.07f, MiddleY + 0.08f, 51f), "gun_steel", 1f);
            b.Scenery($"workings.rail.low.{rail:0}", Magazine, new Vector3(rail, LowY, 71f), new Vector3(rail + 0.07f, LowY + 0.08f, 74.6f), "gun_steel", 1f);
        }

        Hang(b, "in", WorkingsIn, 19.6f, MiddleY + TunnelHigh, 45.5f);
        Hang(b, "fork", "workings.fork", 14.6f, MiddleY + 3f, 41.8f);
        Hang(b, "down", "workings.down.3", 13.5f, MiddleY - slope * 2f + TunnelHigh, 62.6f);
        Hang(b, "down.1", "workings.down.1", 13.5f, MiddleY - 0.6f + TunnelHigh, 53f);
        Hang(b, "out", WorkingsOut, 32.6f, LowY + TunnelHigh, 67.5f);
        Hang(b, "magazine", Magazine, 14f, LowY + 3.6f, 77.4f);
        Hang(b, "bend", "workings.bend", 28.5f, LowY + TunnelHigh, 72f);

        // Pit props: at both mouths, and wherever the way turns.
        Props(b, "in", WorkingsIn, MiddleIn, 44f, 47f, MiddleY, 1f);
        Props(b, "in.2", WorkingsIn, 17.3f, 44f, 47f, MiddleY, 1f);
        Props(b, "out", WorkingsOut, LowIn, 66f, 69f, LowY, 1f);
        Props(b, "east", "workings.east", 20.3f, 74f, 77f, LowY, 1f);
        Props(b, "out.2", WorkingsOut, 30.3f, 66f, 69f, LowY, 1f);
        b.Scenery("workings.board", "middle.w", new Vector3(MiddleIn, MiddleY + 0.9f, 47.5f), new Vector3(MiddleIn + 0.05f, MiddleY + 1.9f, 48.5f), "sign_danger", 1f);
    }

    /// <summary>A lantern on a hook in a tunnel's roof.</summary>
    private static void Hang(LevelBuilder b, string id, string room, float x, float roof, float z)
    {
        b.Scenery($"lantern.{id}", room, new Vector3(x - 0.09f, roof - 0.42f, z - 0.09f), new Vector3(x + 0.09f, roof - 0.16f, z + 0.09f), "lamp_glow", 0.3f);
        b.Scenery($"lantern.{id}.hook", room, new Vector3(x - 0.015f, roof - 0.16f, z - 0.015f), new Vector3(x + 0.015f, roof, z + 0.015f), "gun_black", 1f);
        b.BareLamp($"lantern.{id}.light", room, new Vector3(x, roof - 0.5f, z), Lantern, 7.5f, breakable: true);
    }

    /// <summary>Two props and a beam across a tunnel that runs east and west (or, with a sign of 0, north and south), just inside a line.</summary>
    private static void Props(LevelBuilder b, string id, string room, float x, float z0, float z1, float y, float inside)
    {
        float x0 = x - 0.3f * inside, x1 = x0 + 0.24f;
        b.Scenery($"prop.{id}.n", room, new Vector3(x0, y, z0), new Vector3(x1, y + TunnelHigh, z0 + 0.24f), Timber, 2f);
        b.Scenery($"prop.{id}.s", room, new Vector3(x0, y, z1 - 0.24f), new Vector3(x1, y + TunnelHigh, z1), Timber, 2f);
        b.Scenery($"prop.{id}.beam", room, new Vector3(x0 - 0.02f, y + TunnelHigh - 0.26f, z0), new Vector3(x1 + 0.02f, y + TunnelHigh, z1), Timber, 2f);
    }

    /// <summary>
    /// The mouths along the way up: where each opens, and the corner its men wait round. The first number of each corner is
    /// where the passage goes in from the bench's wall, the second where it turns.
    /// </summary>
    private static readonly (string Id, string Bench, float Y, float[] In, float[] Round, Vector2 At)[] MouthsAt =
    [
        ("mouth.floor", "floor", FloorY, [84f, LandZ - FloorIn, 87f, 87.6f], [87f, 85f, 91.4f, 87.6f], new(85.5f, 84f)),
        ("mouth.low", "low.e", LowY, [LandX - LowIn, 75f, 129.6f, 78f], [127f, 78f, 129.6f, 82.4f], new(126f, 76.5f)),
        ("mouth.south", "middle.s", MiddleY, [116f, LandZ - MiddleIn, 119f, 111.6f], [119f, 109f, 123.4f, 111.6f], new(117.5f, 108f)),
        ("mouth.middle", "middle.e", MiddleY, [LandX - MiddleIn, 62f, 141.6f, 65f], [139f, 65f, 141.6f, 69.4f], new(138f, 63.5f)),
        ("mouth.north", "high.n", HighY, [44f, 6.4f, 47f, HighIn], [47f, 6.4f, 51.4f, 9f], new(45.5f, 10f)),
        ("mouth.high", "high.w", HighY, [6.4f, 56f, HighIn, 59f], [6.4f, 59f, 9f, 63.4f], new(10f, 57.5f)),
    ];

    private static void BuildMouths(LevelBuilder b)
    {
        for (int i = 0; i < MouthsAt.Length; i++)
        {
            (string id, string bench, float y, float[] mouth, float[] round, _) = MouthsAt[i];
            b.Box(id, mouth[0], mouth[1], mouth[2], mouth[3], y, y + TunnelHigh, Bored, Under);
            b.Box(id + ".back", round[0], round[1], round[2], round[3], y, y + TunnelHigh, Bored, Under);
            b.Link(bench, id);
            b.Link(id, id + ".back");
            Frame(b, id, bench, y, mouth, MouthsAt[i].At);

            // One man behind each, and a second from Secret Agent up. (Three, and one every nine seconds, was no climb in 36.)
            bool along = round[2] - round[0] > round[3] - round[1];
            for (int man = 0; man < 2; man++)
            {
                float share = (man + 1f) / 3f;
                Vector3 at = along ? new Vector3(round[0] + (round[2] - round[0]) * (0.25f + share * 0.75f), y, (round[1] + round[3]) / 2f) : new Vector3((round[0] + round[2]) / 2f, y, round[1] + (round[3] - round[1]) * (0.25f + share * 0.75f));
                Behind(b, $"{id}.{man + 1}", id + ".back", at, FirstMouth + i, man == 0 ? "agent" : FromSecret);
            }
        }

        // And the old workings' own way out, once you have been through it.
        for (int man = 0; man < 2; man++)
        {
            Behind(b, $"mouth.workings.{man + 1}", "workings.bend", new Vector3(28.5f, LowY, 72.6f + man * 1.5f), FirstMouth + MouthsAt.Length, man == 0 ? "agent" : FromSecret);
        }
    }

    private static void Behind(LevelBuilder b, string id, string room, Vector3 at, int wave, string from) =>
        b.Guard(id, room, at, FaceNorth, new GuardDef(Wave: wave, Hidden: true) { From = from }, Sentry);

    /// <summary>Pit props round a mouth, on the bench's side, and a lamp over it: it is seen for what it is before anybody comes out.</summary>
    private static void Frame(LevelBuilder b, string id, string bench, float y, float[] mouth, Vector2 at)
    {
        const float post = 0.26f, out1 = 0.18f;
        bool eastWest = at.X == mouth[0] || at.X == mouth[2];
        float near = eastWest ? at.X : at.Y, side = eastWest ? (at.X == mouth[0] ? -1f : 1f) : at.Y == mouth[1] ? -1f : 1f;
        (float low, float high) = eastWest ? (mouth[1], mouth[3]) : (mouth[0], mouth[2]);
        void Piece(string part, float a0, float y0, float a1, float y1)
        {
            float n0 = MathF.Min(near, near + side * out1), n1 = MathF.Max(near, near + side * out1);
            (Vector3 min, Vector3 max) = eastWest ? (new Vector3(n0, y0, a0), new Vector3(n1, y1, a1)) : (new Vector3(a0, y0, n0), new Vector3(a1, y1, n1));
            b.Scenery($"{id}.{part}", bench, min, max, part == "lamp" ? "lamp_glow" : Timber, part == "lamp" ? 0.4f : 2f);
        }

        Piece("post.a", low - post, y, low, y + TunnelHigh + post);
        Piece("post.b", high, y, high + post, y + TunnelHigh + post);
        Piece("beam", low - 0.5f, y + TunnelHigh, high + 0.5f, y + TunnelHigh + post);
        Piece("lamp", (low + high) / 2f - 0.14f, y + TunnelHigh + post, (low + high) / 2f + 0.14f, y + TunnelHigh + post + 0.2f);
    }

    private static readonly MouthDef[] Mouths =
    [
        .. MouthsAt.Select((mouth, i) => new MouthDef(mouth.Id, FirstMouth + i, new Vector3(mouth.At.X, mouth.Y, mouth.At.Y))),
        new MouthDef("mouth.workings", FirstMouth + MouthsAt.Length, new Vector3(LowIn, LowY, 67.5f)),
    ];
}