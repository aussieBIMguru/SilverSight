using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the arch: Quill's benches (one to each half-built gadget, with its ticket), his lathe
// under the line shaft, the drawing desk, the stove, the trunk he is packing; the test range with its
// butts and the gun table; the loft with the hoist. And the signal cabin's lever frame and desk.
public static partial class Workshop
{
    /// <summary>The four gadgets on the benches, as the things carried: each is set at one marked place (<see cref="Traps"/>).</summary>
    public const string Kettle = "workshop.travelling_kettle", Knocker = "workshop.door_knocker", Nightingale = "workshop.nightingale", Hook = "workshop.obliging_hook";

    /// <summary>Marsh's envelope, in the signal cabin; and the docket in the last man's pocket, which is the story's hidden evidence.</summary>
    public const string Envelope = "workshop.envelope", Evidence = "workshop.docket";

    /// <summary>The guns on the range's table, the cartridges, and the vest.</summary>
    public const string RangeRifle = "range.rifle", RangePistol = "range.pistol", RangeVest = "range.vest";

    /// <summary>The load on the hoist over the arch's doors: gone once the hook lets it go.</summary>
    public const string HoistLoad = "hoist.load";

    /// <summary>How high a bench's top is, and how high above the floor something lying on one is put.</summary>
    private const float BenchTop = 0.9f, OnBench = 0.92f;

    private static void Furnish(LevelBuilder b)
    {
        void Thing(string room, string name, float x0, float z0, float x1, float z1, float top, string texture, float metres = 1f, float bottom = 0f) =>
            b.Prop($"{room}.{name}", room, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture, metres);

        void Show(string room, string name, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1f) =>
            b.Scenery($"{room}.{name}", room, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture, metres);

        // A bench with one of the gadgets on it: timber, a littered top, a lamp over it, a ticket, the thing itself.
        void GadgetBench(string name, string item, float x0, float z0, float x1, float z1, Vector3 lamp)
        {
            Thing(Shop, $"bench.{name}", x0, z0, x1, z1, BenchTop - 0.04f, "wood_dark", 1.2f);
            Show(Shop, $"bench.{name}.top", x0, z0, x1, z1, BenchTop - 0.04f, BenchTop, "bench_clutter", 1.6f);
            // The thing lies at the bench's free edge, within reach of someone stood at it: the long
            // side that is not against a wall.
            bool alongWest = x1 - x0 < z1 - z0;
            Vector3 middle = alongWest ? new Vector3(x1 - 0.2f, OnBench, (z0 + z1) / 2f) : new Vector3((x0 + x1) / 2f, OnBench, z1 - 0.2f);
            Show(Shop, $"bench.{name}.works", middle.X - 0.22f, middle.Z - 0.22f, middle.X + 0.22f, middle.Z + 0.22f, BenchTop, BenchTop + 0.34f, "brass", 0.5f);
            b.Item(item, Shop, middle, ItemKind.Quest);
            b.BareLamp($"shop.bench.{name}.glow", Shop, lamp, BenchLamp, 3.2f);
            Show(Shop, $"bench.{name}.shade", lamp.X - 0.16f, lamp.Z - 0.16f, lamp.X + 0.16f, lamp.Z + 0.16f, lamp.Y + 0.05f, lamp.Y + 0.2f, "brass", 0.4f);
        }

        // The vault: the brick steps in as it rises, either side, the length of the shop.
        foreach ((string side, float x0, float x1, float low, float high) in new[]
        {
            ("w.1", 0f, 0.3f, 3.5f, 4.1f), ("w.2", 0f, 0.7f, 4.1f, 4.7f), ("w.3", 0f, 1.5f, 4.7f, Vault),
            ("e.1", ArchWidth - 0.3f, ArchWidth, 3.5f, 4.1f), ("e.2", ArchWidth - 0.7f, ArchWidth, 4.1f, 4.7f), ("e.3", ArchWidth - 1.5f, ArchWidth, 4.7f, Vault),
        })
        {
            Show(Shop, $"vault.{side}", x0, 0f, x1, FrontZ, low, high, "arch_brick", 2f);
        }

        // The west wall: two benches north of the stair, one south of it.
        GadgetBench("kettle", Kettle, 0f, 0.6f, 0.9f, 2.6f, new Vector3(0.55f, 1.9f, 1.6f));
        GadgetBench("knocker", Knocker, 0f, 3.3f, 0.9f, 5.3f, new Vector3(0.55f, 1.9f, 4.3f));
        GadgetBench("nightingale", Nightingale, 0f, 8.3f, 0.9f, 10.3f, new Vector3(0.55f, 1.9f, 9.3f));
        Show(Shop, "toolboard.w", 0.02f, 3.4f, 0.06f, 5.2f, 1.2f, 2.3f, "toolboard", 1.4f);
        Show(Shop, "kettle.pipe", 0.05f, 0.7f, 0.2f, 0.85f, BenchTop, 3.4f, "pipes", 0.8f);

        // The north wall: the drawing desk under his drawings, and the fourth bench.
        Thing(Shop, "desk", 2.4f, 0f, 4.8f, 0.85f, 0.95f, "joinery", 1.2f);
        Show(Shop, "desk.board", 2.5f, 0.05f, 4.7f, 0.8f, 0.95f, 1.02f, "blueprint", 1.1f);
        Show(Shop, "drawing.1", 2.2f, 0.02f, 3.6f, 0.05f, 1.5f, 2.6f, "blueprint", 1.2f);
        Show(Shop, "drawing.2", 3.8f, 0.02f, 5.2f, 0.05f, 1.6f, 2.7f, "blueprint", 1.2f);
        Show(Shop, "blackboard", 8.6f, 0.02f, 10.6f, 0.05f, 1.2f, 2.5f, "notice_board", 1.4f);
        GadgetBench("hook", Hook, 6f, 0f, 8f, 0.9f, new Vector3(7f, 1.9f, 0.55f));

        // The east wall: shelves of coils and books, the stove and its flue, tools by the range door.
        Thing(Shop, "shelves", ArchWidth - 0.5f, 0.9f, ArchWidth, 4.2f, 2.2f, "bookshelf", 1.6f);
        Thing(Shop, "stove", ArchWidth - 0.8f, 5f, ArchWidth - 0.1f, 5.8f, 1f, "hull_rust", 0.8f);
        Show(Shop, "stove.flue", ArchWidth - 0.55f, 5.3f, ArchWidth - 0.35f, 5.5f, 1f, Vault, "hull_rust", 0.6f);
        b.BareLamp("shop.stove.glow", Shop, new Vector3(ArchWidth - 1.1f, 0.5f, 5.4f), new Vector3(1f, 0.45f, 0.15f), 2.8f);
        Show(Shop, "toolboard.e", ArchWidth - 0.06f, 10.1f, ArchWidth - 0.02f, 11.8f, 1.1f, 2.3f, "toolboard", 1.4f);

        // The lathe, in the middle under the line shaft: a bed to fight round, the headstock, the belt up to the shaft.
        Thing(Shop, "lathe", 3.6f, 4.6f, 6.4f, 5.4f, 1.05f, "lathe_iron", 1.2f);
        Show(Shop, "lathe.head", 3.6f, 4.65f, 4.3f, 5.35f, 1.05f, 1.5f, "lathe_iron", 0.8f);
        Show(Shop, "lathe.work", 4.3f, 4.9f, 5.9f, 5.1f, 1.2f, 1.32f, "brass", 0.6f);
        Show(Shop, "lathe.belt", 3.85f, 4.95f, 3.95f, 5.05f, 1.5f, 3.9f, "tyre", 0.5f);
        Show(Shop, "shaft", 1.2f, 4.9f, ArchWidth - 1.2f, 5.1f, 3.9f, 4.1f, "pipes", 1.2f);
        Show(Shop, "shaft.wheel.1", 3.8f, 4.7f, 4f, 5.3f, 3.7f, 4.3f, "hull_rust", 0.6f);
        Show(Shop, "shaft.wheel.2", 7.9f, 4.7f, 8.1f, 5.3f, 3.7f, 4.3f, "hull_rust", 0.6f);

        // The pillar drill, with its own belt; and the trunk he is packing, its lid up.
        Thing(Shop, "drill", 7.7f, 6.4f, 8.4f, 7.1f, 1.9f, "lathe_iron", 0.9f);
        Show(Shop, "drill.belt", 8f, 6.7f, 8.1f, 6.8f, 1.9f, 3.9f, "tyre", 0.5f);
        Thing(Shop, "trunk", 6.6f, 9.9f, 7.9f, 10.6f, 0.6f, "luggage", 1.1f);
        Show(Shop, "trunk.lid", 6.6f, 10.6f, 7.9f, 10.68f, 0.6f, 1.2f, "luggage", 1.1f);
        Thing(Shop, "crate.packed", 8.2f, 10.2f, 9f, 11f, 0.7f, "crate_stencil", 0.8f);

        // By the doors: crates either side of the way in, to shoot from behind.
        b.Crate("front.crate.w", Front, new Vector3(1.4f, 0f, 13.6f), new Vector3(2.5f, 1.1f, 14.7f), shots: 8);
        b.Crate("front.crate.e", Front, new Vector3(8.9f, 0f, 13.2f), new Vector3(10f, 1.1f, 14.3f), shots: 8);
        Thing(Front, "vice.bench", 0f, 12.2f, 0.8f, 13.4f, BenchTop, "wood_dark", 1.2f);
        Show(Front, "coats", ArchWidth - 0.1f, 12.4f, ArchWidth - 0.02f, 13.6f, 1f, 1.9f, "greatcoat", 1.2f);

        // The loft: sacks and crates round the hoist's winch, and the hoist's jib out through the wall.
        Thing(Loft, "winch", 3.9f, 14.9f, 4.7f, 15.7f, LoftY + 0.9f, "lathe_iron", 0.8f, LoftY);
        Show(Loft, "winch.drum", 4f, 15.1f, 4.6f, 15.5f, LoftY + 0.9f, LoftY + 1.25f, "hull_rust", 0.5f);
        b.Crate("loft.crate.1", Loft, new Vector3(1f, LoftY, 14.4f), new Vector3(2.1f, LoftY + 1f, 15.5f));
        b.Crate("loft.crate.2", Loft, new Vector3(2.3f, LoftY, 14.7f), new Vector3(3.2f, LoftY + 0.8f, 15.6f));
        Thing(Loft, "sacks", 3.8f, 12.2f, 5.6f, 13f, LoftY + 0.6f, "sandbags", 1f, LoftY);
        Thing(Loft, "chest", 9.6f, 12.3f, 10.7f, 13.1f, LoftY + 0.7f, "luggage", 1f, LoftY);

        // The range: butts and targets at the far end, a firing bench, the gun table by the yard door.
        Thing(Range, "butts", RangeX0, 0f, RangeX1, 0.8f, 1.3f, "sandbags", 1f);
        Show(Range, "target.1", 11.6f, 0.82f, 12.3f, 0.86f, 1.35f, 2.15f, "target_board", 0.8f);
        Show(Range, "target.2", 12.9f, 0.82f, 13.6f, 0.86f, 1.35f, 2.15f, "target_board", 0.8f);
        Thing(Range, "bench", RangeX0, 11.2f, RangeX0 + 0.6f, 12.6f, 1f, "wood_dark", 1.2f);
        Thing(Range, "table", 13.3f, 13f, RangeX1, 14.6f, 0.75f, "wood_dark", 1.2f);
        Show(Range, "rack", RangeX1 - 0.07f, 12.9f, RangeX1 - 0.02f, 14.7f, 1.1f, 2f, "toolboard", 1.4f);
        b.Weapon(RangeRifle, Range, new Vector3(13.35f, 0.77f, 13.3f), "kolt_varga_74");
        b.Weapon(RangePistol, Range, new Vector3(13.35f, 0.77f, 13.8f), "wren9");
        b.Item(RangeVest, Range, new Vector3(13.35f, 0.77f, 14.3f), ItemKind.Armour);
        b.Weapon("range.rounds", Range, new Vector3(RangeX0 + 0.45f, 1.02f, 11.9f), "harrow12");

        // The signal cabin: the lever frame under the front windows, the block shelf over it, the
        // register desk, a stove. Marsh's envelope is in the register.
        Thing(Cabin, "frame", CabinX1 - Wall - 0.75f, 32.9f, CabinX1 - Wall, 37.1f, 1.15f, "lever_frame", 1.15f);
        Show(Cabin, "block.shelf", CabinX1 - Wall - 0.4f, 33.2f, CabinX1 - Wall, 36.8f, 2f, 2.4f, "console", 1.2f);
        Show(Cabin, "diagram", CabinX1 - Wall - 0.05f, 33.6f, CabinX1 - Wall - 0.02f, 36.4f, 2.45f, 2.9f, "blueprint", 1.4f);
        Thing(Cabin, "desk", YardX0 + Wall, 34f, YardX0 + Wall + 0.8f, 35.6f, 0.95f, "joinery", 1.2f);
        Show(Cabin, "register", YardX0 + Wall + 0.1f, 34.3f, YardX0 + Wall + 0.7f, 35.2f, 0.95f, 1f, "paper", 0.6f);
        b.Item(Envelope, Cabin, new Vector3(YardX0 + Wall + 0.75f, 0.97f, 34.8f), ItemKind.Quest);
        Thing(Cabin, "stove", YardX0 + Wall + 0.1f, 36.7f, YardX0 + Wall + 0.8f, 37.4f, 0.9f, "hull_rust", 0.8f);
        Show(Cabin, "stove.flue", YardX0 + Wall + 0.35f, 36.95f, YardX0 + Wall + 0.55f, 37.15f, 0.9f, 3f, "hull_rust", 0.6f);
        b.BareLamp("cabin.stove.glow", Cabin, new Vector3(YardX0 + Wall + 1.1f, 0.5f, 37f), new Vector3(1f, 0.45f, 0.15f), 2.4f);
    }
}
