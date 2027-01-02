using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The ballroom of the Jewel of the Mandarin (HOTEL, R70), and the twins in it: a hall laid for a banquet nobody has come to, with a stage at
/// the north end, a balcony over it, and the window the player breaks in by high in the south wall. Put into any level at any place, so that
/// the test bay (<see cref="TwinsBay"/>) and the mission have the same one.
/// </summary>
/// <remarks>X runs east, Z south. The middle of the hall's north wall, at floor level, is the corner it is measured from.</remarks>
public static class Ballroom
{
    /// <summary>The ids of its rooms: the hall, the balcony, and the stair behind it that the twins leave by.</summary>
    public const string Hall = "ballroom", Balcony = "ballroom.balcony", Stair = "ballroom.stair";

    /// <summary>The ids of the twins, and of the power cut Yang fights in.</summary>
    public const string Yin = "yin", Yang = "yang", Cut = "ballroom.dark";

    /// <summary>Half its width, how deep it is, how high, and how far up the balcony is, in metres.</summary>
    public const float HalfWidth = 13f, Depth = 20f, Height = 8f, BalconyUp = 3.4f;

    /// <summary>The stage: how high it stands and how far it comes out from the north wall.</summary>
    private const float StageHeight = 0.8f, StageDepth = 3f;

    private const float TableHeight = 0.78f, TableHalf = 0.95f, Wall = 0.2f;

    private static readonly RoomLook Rich = new("lacquer_red", "carpet_red", "lattice_gold"), Plain = new("lacquer_red", "wood_dark", "wood_dark");
    private static readonly Vector3 Glow = new(1.9f, 1.4f, 0.9f), Dusk = new(0.2f, 0.16f, 0.15f);

    private static readonly (string Id, float X, float Z)[] _spots =
    [
        ("north", 0f, 5f), ("north.w", -10.4f, 3f), ("north.e", 10.4f, 3f), ("middle", 0f, 10f), ("west", -10.6f, 13f), ("east", 10.4f, 8f),
        ("south.w", -10.4f, 17.6f), ("south.e", 10.2f, 18.2f), ("south", 0f, 15.5f), ("inner.w", -2.8f, 12.6f), ("inner.e", 2.8f, 7.6f),
    ];

    /// <summary>The tables: each is cover to whoever crouches behind it.</summary>
    private static readonly (string Id, float X, float Z)[] _tables = [("nw", -7f, 7f), ("ne", 7f, 6f), ("sw", -7f, 13.6f), ("se", 7f, 13f)];

    /// <summary>Everything the twins do and say.</summary>
    public static TwinsDef Twins { get; } = new(Yin, Yang)
    {
        Rooms = [Hall],
        Spots = [.. _spots.Select(spot => PadOf(spot.Id))],
        YinLands = PadOf("foot.w"),
        YinPerforms = PadOf("middle"),
        YangLands = PadOf("foot.e"),
        YinRests = PadOf("rest"),
        YinClimbs = [PadOf("foot.w"), PadOf("stage.w"), PadOf("post.w"), PadOf("rail.w")],
        YangClimbs = [PadOf("foot.e"), PadOf("stage.e"), PadOf("post.e"), PadOf("rail.e")],
        LeavesBy = PadOf("away"),
        Cut = Cut,
        Greeting =
        [
            new(false, "Look, sister! A little bird has flown in...", 2.47f),
            new(true, "...through the window.", 1.10f),
            new(false, "With all of Shanghai to land in, you chose...", 2.44f),
            new(true, "...us. A bad choice.", 2.34f),
            new(false, "Shall I go first, or...", 1.77f),
            new(true, "...you go. I will watch.", 2.25f),
        ],
        Between =
        [
            new(false, "Oh, sister. I have made...", 1.90f),
            new(true, "...a mess. And always I must clean it up.", 3.78f),
        ],
        Beaten =
        [
            new(true, "Enough.", 0.77f),
            new(false, "When she says enough...", 0.96f),
            new(true, "...I mean it.", 0.91f),
        ],
        Farewell =
        [
            new(false, "You fight much better than you dance...", 1.44f),
            new(true, "...little bird. We will remember that.", 3.09f),
            new(false, "But we are only two...", 1.12f),
            new(true, "...of many. And they are all looking for you.", 3.19f),
        ],
        YinQuips =
        [
            "Who taught you to walk? A wardrobe?",
            "So clunky! Is that how they dance in London?",
            "My grandmother had that footwork. She threw it out.",
            "Too slow. Try it with music.",
            "Left foot, right foot. You do know there are others?",
            "You shoot like somebody filling in a form.",
        ],
        YangQuips =
        [
            "I see you. You do not see me.",
            "Lead. Steel. Steel wins.",
            "Stand still.",
            "My sister plays. I work.",
            "You breathe too loud.",
        ],
        YinCharges = ["Ready? One, two, three!", "My turn to lead!", "Catch me if you can!"],
        YangCharges = ["Now.", "This ends.", "Through you!"],
        DarkRadio = "That's not me. She's pulled the main. Watch for her, and give me a second.",
        LightsRadio = "I've got the ballroom! She's winding up: lights on. Get out of her way!",
        YinHint = "THREE STRIKES: BACK AWAY, THEN SHOOT",
        YangHint = "STEP ASIDE, THEN SHOOT HER IN THE BACK",
    };

    /// <summary>The cut of the lights the fight with Yang is in: just enough left to see her by, as there are no goggles. A first guess.</summary>
    public static PowerCutDef Dark { get; } = new(Cut) { Rooms = [Hall, Balcony], AmbientShare = 0.16f, Message = "THE LIGHTS ARE OUT" };

    /// <summary>Puts it into a level.</summary>
    /// <param name="b">The level.</param>
    /// <param name="at">Where the middle of the hall's north wall is, at floor level.</param>
    public static void Add(LevelBuilder b, Vector3 at)
    {
        b.Box(Hall, at.X - HalfWidth, at.Z, at.X + HalfWidth, at.Z + Depth, at.Y, at.Y + Height, Rich, Lit);
        b.Box(Balcony, at.X - 7f, at.Z - 3.4f, at.X + 7f, at.Z, at.Y + BalconyUp, at.Y + Height - 1f, Rich, room => Lit(room) with { RailTexture = "railing", RailHeight = 1f });
        b.Link(Balcony, Hall, fence: true);
        b.Box(Stair, at.X - 2f, at.Z - 7.6f, at.X + 2f, at.Z - 3.4f - Wall, at.Y + BalconyUp, at.Y + BalconyUp + 2.8f, Plain, Lit);
        b.Doorway(Balcony, Stair, new Vector2(at.X, at.Z - 3.4f - Wall / 2f), 1.4f, 2.3f, Plain);

        AddPads(b, at);
        AddFurniture(b, at);
        AddLanterns(b, at);

        GuardDef sword = new(GuardKind.Officer) { Gun = "wren9" };
        b.Guard(Yin, Balcony, at + new Vector3(-2.4f, BalconyUp, -0.9f), 180f, sword, "yin");
        b.Guard(Yang, Balcony, at + new Vector3(2.4f, BalconyUp, -0.9f), 180f, sword, "yang");
    }

    private static string PadOf(string id) => $"ballroom.{id}";

    private static RoomDef Lit(RoomDef room) => room with { Ambient = Dusk };

    private static void AddPads(LevelBuilder b, Vector3 at)
    {
        foreach ((string id, float x, float z) in _spots)
        {
            Put(id, Hall, new Vector3(x, 0f, z));
        }

        Put("rest", Hall, new Vector3(-12.2f, 0f, 1f));
        foreach (int side in (int[])[-1, 1])
        {
            // From the floor by way of the stage, and the top of the lantern post at the end of it.
            string way = side < 0 ? "w" : "e";
            Put($"foot.{way}", Hall, new Vector3(side * 1.9f, 0f, 4.1f));
            Put($"stage.{way}", Hall, new Vector3(side * 2.6f, StageHeight, 1.7f));
            Put($"post.{way}", Hall, new Vector3(side * 5.2f, PostHeight, 1.2f));
            Put($"rail.{way}", Balcony, new Vector3(side * 2.4f, BalconyUp, -0.9f));
        }

        Put("away", Stair, new Vector3(0f, BalconyUp, -6.6f));

        void Put(string id, string room, Vector3 where) => b.Pad(PadOf(id), room, at + where, 180f);
    }

    private const float PostHeight = 2.1f;

    private static void AddFurniture(LevelBuilder b, Vector3 at)
    {
        Box("stage", new(-4f, 0f, 0f), new(4f, StageHeight, StageDepth), "wood_polished", 2f);
        Box("stage.skirt", new(-4.02f, 0f, StageDepth), new(4.02f, StageHeight - 0.08f, StageDepth + 0.03f), "cloth_banquet");
        foreach ((string id, float x, float z) in _tables)
        {
            Box($"table.{id}", new(x - TableHalf, 0f, z - TableHalf), new(x + TableHalf, TableHeight, z + TableHalf), "cloth_banquet");
            Seen($"table.{id}.dish", new(x - 0.3f, TableHeight, z - 0.3f), new(x + 0.3f, TableHeight + 0.05f, z + 0.3f), "brass");
            Seen($"table.{id}.pot", new(x - 0.08f, TableHeight + 0.05f, z - 0.08f), new(x + 0.08f, TableHeight + 0.22f, z + 0.08f), "marble_dark");
            foreach ((float dx, float dz) in ((float, float)[])[(-0.65f, 0f), (0.65f, 0f), (0f, -0.65f), (0f, 0.65f)])
            {
                Seen($"table.{id}.plate.{dx}.{dz}", new(x + dx - 0.13f, TableHeight, z + dz - 0.13f), new(x + dx + 0.13f, TableHeight + 0.02f, z + dz + 0.13f), "gold_leaf");
            }
        }

        foreach ((string id, float x, float z) in ((string, float, float)[])[("nw", -4.4f, 5.4f), ("ne", 4.4f, 5.4f), ("sw", -4.4f, 15.6f), ("se", 4.4f, 15.6f)])
        {
            Box($"pillar.{id}", new(x - 0.35f, 0f, z - 0.35f), new(x + 0.35f, Height, z + 0.35f), "lacquer_red");
            Box($"pillar.{id}.foot", new(x - 0.45f, 0f, z - 0.45f), new(x + 0.45f, 0.35f, z + 0.45f), "brass");
        }

        // Folding screens, taller than anybody, and the long counters down either side.
        Box("screen.w", new(-11.6f, 0f, 9.9f), new(-8.8f, 2f, 10f), "lattice_gold");
        Box("screen.e", new(8.8f, 0f, 10.4f), new(11.6f, 2f, 10.5f), "lattice_gold");
        Box("counter.w", new(-HalfWidth, 0f, 4.6f), new(-HalfWidth + 0.75f, 1f, 8.8f), "wood_polished");
        Box("counter.e", new(HalfWidth - 0.75f, 0f, 12f), new(HalfWidth, 1f, 16.2f), "wood_polished");
        foreach (int side in (int[])[-1, 1])
        {
            string way = side < 0 ? "w" : "e";
            Box($"post.{way}", new(side * 5.2f - 0.22f, 0f, 0.98f), new(side * 5.2f + 0.22f, PostHeight, 1.42f), "wood_dark");
        }

        void Box(string id, Vector3 min, Vector3 max, string texture, float metres = 1f) => b.Prop($"ballroom.{id}", Hall, at + min, at + max, texture, metres);
        void Seen(string id, Vector3 min, Vector3 max, string texture) => b.Ghost($"ballroom.{id}", Hall, at + min, at + max, texture);
    }

    private static void AddLanterns(LevelBuilder b, Vector3 at)
    {
        int lantern = 0;
        foreach ((float x, float z) in ((float, float)[])[(-7f, 4.5f), (7f, 4.5f), (0f, 7.5f), (-8.5f, 11.5f), (8.5f, 11.5f), (0f, 13.5f), (-7f, 17.5f), (7f, 17.5f)])
        {
            Lantern($"ballroom.lantern.{++lantern}", Hall, at + new Vector3(x, 5.6f, z), 14f);
        }

        Lantern("ballroom.lantern.balcony.w", Balcony, at + new Vector3(-5f, BalconyUp + 2.7f, -1.6f), 6f);
        Lantern("ballroom.lantern.balcony.e", Balcony, at + new Vector3(5f, BalconyUp + 2.7f, -1.6f), 6f);
        b.Lamp("ballroom.lamp.stair", Stair, at + new Vector3(0f, BalconyUp + 2.75f, -5.6f), Glow, 6f);

        // A paper lantern on a cord: four sides that shine while its lamp does, between two brass rims.
        void Lantern(string id, string room, Vector3 middle, float radius)
        {
            const float half = 0.34f, tall = 0.42f;
            b.BareLamp(id, room, middle, Glow, radius);
            b.Ghost($"{id}.cord", room, middle + new Vector3(-0.015f, tall, -0.015f), middle + new Vector3(0.015f, room == Hall ? at.Y + Height - middle.Y : 1f - 0.1f, 0.015f), "wood_dark");
            b.Ghost($"{id}.top", room, middle + new Vector3(-half * 0.7f, tall, -half * 0.7f), middle + new Vector3(half * 0.7f, tall + 0.07f, half * 0.7f), "brass");
            b.Ghost($"{id}.foot", room, middle + new Vector3(-half * 0.7f, -tall - 0.07f, -half * 0.7f), middle + new Vector3(half * 0.7f, -tall, half * 0.7f), "brass");
            foreach ((int i, Vector3 facing) in ((int, Vector3)[])[(0, Vector3.UnitZ), (1, Vector3.UnitX), (2, -Vector3.UnitZ), (3, -Vector3.UnitX)])
            {
                Vector3 across = Vector3.Cross(Vector3.UnitY, facing) * half, face = middle + facing * half, up = Vector3.UnitY * tall;
                b.Panel(new PanelDef($"{id}.side.{i}", room, [face - across - up, face + across - up, face + across + up, face - across + up], facing, "lantern_red", 0.84f) { Centred = true, GlowsWith = id });
            }
        }
    }
}
