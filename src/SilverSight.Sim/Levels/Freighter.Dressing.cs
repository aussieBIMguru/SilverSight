using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands about her: the anchor gear in her bows, the hatches and derrick posts of the well deck,
// the cargo in her holds, the boxes lashed on deck, and what is in each room of the house. A fight wants
// cover every few paces (Gavin, 25 Dec 2026), so most of it is something to stand behind.
public static partial class Freighter
{
    /// <summary>The cases in the second hold, the place a camera is pointed at them, and the photograph it takes.</summary>
    public const string CargoSpot = "hold.cargo.spot", CargoPhoto = "freighter.cargo";

    /// <summary>The story's hidden evidence for this mission: the master's standing orders, in the pantry.</summary>
    public const string Evidence = "freighter.orders";

    /// <summary>The vests left aboard: in the bosun's store, among the deck cargo, and on the engine room's platform. Not there at all on the hardest clearance.</summary>
    public static IReadOnlyList<string> Vests { get; } = ["freighter.vest.store", "freighter.vest.cargo", "freighter.vest.engine"];

    private static void BuildDressing(Site s)
    {
        DressForedeck(s);
        DressWell(s);
        DressHolds(s);
        DressCargo(s);
        DressGangway(s);
        DressHouse(s);
        DressBridge(s);
    }

    /// <summary>Her bows and foredeck: the windlass and the two chains, bitts, a winch, ventilators, lockers, and the foremast.</summary>
    private static void DressForedeck(Site s)
    {
        LevelBuilder b = s.Builder;
        b.Prop("bow.windlass", Bow, new Vector3(4.8f, MainY, 6.4f), new Vector3(6.4f, MainY + 0.9f, 9.6f), "hull_plate", 1.6f);
        b.Prop("bow.windlass.drum.n", Bow, new Vector3(5f, MainY, 5.6f), new Vector3(6.2f, MainY + 0.8f, 6.4f), "gun_black", 0.6f);
        b.Prop("bow.windlass.drum.s", Bow, new Vector3(5f, MainY, 9.6f), new Vector3(6.2f, MainY + 0.8f, 10.4f), "gun_black", 0.6f);
        b.Prop("bow.windlass.brake", Bow, new Vector3(5.4f, MainY + 0.9f, 7.8f), new Vector3(5.8f, MainY + 1.25f, 8.2f), "hull_rust", 0.4f);
        b.Scenery("bow.chain.n", Bow, new Vector3(0.5f, MainY, 6.6f), new Vector3(4.8f, MainY + 0.1f, 6.8f), "gun_black", 0.3f);
        b.Scenery("bow.chain.s", Bow, new Vector3(0.5f, MainY, 9.2f), new Vector3(4.8f, MainY + 0.1f, 9.4f), "gun_black", 0.3f);
        b.Scenery("bow.chain.over", Bow, new Vector3(-0.3f, SeaY - 1.2f, 6.6f), new Vector3(-0.1f, MainY + 0.15f, 6.8f), "gun_black", 0.3f);
        b.Scenery("bow.jackstaff", Bow, new Vector3(0.25f, MainY, 7.95f), new Vector3(0.35f, MainY + 3f, 8.05f), "gun_steel", 1f);
        b.Prop("bow.bitts.n", Bow, new Vector3(5.2f, MainY, 2.6f), new Vector3(6f, MainY + 0.55f, 3.2f), "hull_rust", 0.5f);
        b.Prop("bow.bitts.s", Bow, new Vector3(5.2f, MainY, 12.8f), new Vector3(6f, MainY + 0.55f, 13.4f), "hull_rust", 0.5f);

        s.Stand("fore.winch", 10f, 6.6f, 12f, 9.4f, 1.3f, "hull_rust");
        s.Stand("fore.vent.n", 14.2f, 5.4f, 14.9f, 6.1f, 1.9f, "hull_plate");
        s.Stand("fore.vent.s", 14.2f, 9.9f, 14.9f, 10.6f, 1.9f, "hull_plate");
        s.Stand("fore.reel", 15.6f, 8.6f, 17.2f, 10.2f, 1.2f, "rope_rail", 0.8f);
        s.Stand("fore.locker.n", 12f, 0.9f, 14.6f, 2f, 1.15f, "door_metal");
        s.Stand("fore.crates.n", 21f, 2.6f, 22.5f, 4.1f, 1.25f, "crate_wood", 1.25f);
        s.Stand("fore.drums.n", 25.6f, 0.9f, 27.4f, 1.8f, 1.1f, "drum", 1.1f);
        s.Stand("fore.locker.s", 12f, 14f, 14.6f, 15.1f, 1.15f, "door_metal");
        s.Stand("fore.crates.s", 22f, 12f, 23.5f, 13.5f, 1.25f, "crate_metal", 1.25f);
        s.Stand("fore.raft.s", 26f, 14.2f, 28f, 15.2f, 0.9f, "hatch_tarp", 1.5f);

        // The foremast, stepped on the after end of the house, with its crosstree and a masthead light;
        // and the house's own after face, which no deck stands against to draw.
        string beside = s.At(24f, 3f);
        b.Scenery("foremast", beside, new Vector3(28.6f, MainY + 2.62f, 7.75f), new Vector3(29.1f, MainY + 15f, 8.25f), "hull_rust", 1f);
        b.Scenery("foremast.crosstree", beside, new Vector3(28.75f, MainY + 9f, 5f), new Vector3(28.95f, MainY + 9.2f, 11f), "hull_rust", 1f);
        b.Scenery("foremast.light", beside, new Vector3(28.35f, MainY + 13.2f, 7.85f), new Vector3(28.6f, MainY + 13.5f, 8.15f), "lamp_white_glow", 0.3f);
        b.Scenery("fore.house.aft", beside, new Vector3(WellX - 0.05f, MainY, 5f), new Vector3(WellX, MainY + 2.5f, 11f), "ship_house", 2.5f);
        b.BareLamp("foremast.lamp", s.At(24f, 3f), new Vector3(24f, MainY + 6f, 2.5f), DeckLamp * 0.8f, 12f);
        b.BareLamp("foremast.lamp.s", s.At(24f, 13f), new Vector3(24f, MainY + 6f, 13.5f), DeckLamp * 0.8f, 12f);
        b.Scenery("fore.house.flood.n", s.At(24f, 3f), new Vector3(23.8f, MainY + 2.5f, 4.7f), new Vector3(24.2f, MainY + 2.75f, 5f), "lamp_glow", 0.3f);
        b.Scenery("fore.house.flood.s", s.At(24f, 13f), new Vector3(23.8f, MainY + 2.5f, 11f), new Vector3(24.2f, MainY + 2.75f, 11.3f), "lamp_glow", 0.3f);
        b.Scenery("fore.house.top", s.At(18.6f, 8f), new Vector3(18.9f, MainY + 2.5f, 4.9f), new Vector3(WellX, MainY + 2.62f, 11.1f), "roof_felt", 2f);
        b.Scenery("fore.lifebelt", s.At(18.6f, 9.6f), new Vector3(18.93f, MainY + 1.1f, 9.3f), new Vector3(18.99f, MainY + 1.8f, 10f), "lifebelt", 0.7f);

        // The bosun's store: shelves of paint and line, and a vest on the bench.
        s.Put("store.shelves", ForeStore, 20.6f, 10.2f, 27.4f, 10.68f, 1.9f, "toolboard", 1.9f);
        s.Put("store.bench", ForeStore, 26f, 9f, 28.4f, 9.8f, 0.85f, "wood_dark");
        s.Put("store.drums", ForeStore, 21f, 9f, 22.6f, 9.9f, 1.05f, "drum", 1.05f);
        b.Item(Vests[0], ForeStore, new Vector3(27.2f, MainY + 0.95f, 9.4f), ItemKind.Armour);
    }

    /// <summary>The well deck: two hatches under tarpaulin, a pair of derrick posts between them with their booms down, and seas over it.</summary>
    private static void DressWell(Site s)
    {
        LevelBuilder b = s.Builder;
        s.Put("well.hatch.1", Well, 32f, 3.5f, 45.5f, 12.5f, 1.2f, "hatch_tarp", 2f);
        s.Put("well.hatch.2", Well, 50f, 3.5f, 63.5f, 12.5f, 1.2f, "hatch_tarp", 2f);
        foreach ((string side, float z) in ((string, float)[])[("n", 2.2f), ("s", 13f)])
        {
            s.Put($"well.post.{side}", Well, 47.3f, z, 48.1f, z + 0.8f, 13f, "hull_rust");
            s.Put($"well.winch.{side}", Well, 46f, z + (side == "n" ? 1.4f : -1.8f), 47.2f, z + (side == "n" ? 2.6f : -0.6f), 1f, "hull_plate");
            b.Scenery($"well.boom.fore.{side}", Well, new Vector3(33.5f, MainY + 2.3f, z + 0.25f), new Vector3(47.3f, MainY + 2.6f, z + 0.55f), "hull_rust", 1f);
            b.Scenery($"well.boom.aft.{side}", Well, new Vector3(48.1f, MainY + 2.3f, z + 0.25f), new Vector3(62f, MainY + 2.6f, z + 0.55f), "hull_rust", 1f);
        }

        b.Scenery("well.post.beam", Well, new Vector3(47.5f, MainY + 12.4f, 2.6f), new Vector3(47.9f, MainY + 12.8f, 13.4f), "hull_rust", 1f);
        b.BareLamp("well.lamp.fore", Well, new Vector3(47.2f, MainY + 9f, 8f), CoolLamp, 22f);
        b.BareLamp("well.lamp.hatch.1", Well, new Vector3(38.7f, MainY + 3.2f, 8f), CoolLamp * 0.8f, 12f);
        b.BareLamp("well.lamp.hatch.2", Well, new Vector3(56.7f, MainY + 3.2f, 8f), CoolLamp * 0.8f, 12f);
        b.Scenery("well.lamp.glow", Well, new Vector3(47.55f, MainY + 12f, 7.8f), new Vector3(47.85f, MainY + 12.4f, 8.2f), "lamp_white_glow", 0.4f);

        // A storm board across each end of it, under the rail: the well deck is shut.
        b.Scenery("well.board.fore.n", Well, new Vector3(WellX + 0.05f, MainY, 0.2f), new Vector3(WellX + 0.12f, MainY + 0.5f, 4.9f), "hazard_stripes", 0.5f);
        b.Scenery("well.board.fore.s", Well, new Vector3(WellX + 0.05f, MainY, 11.1f), new Vector3(WellX + 0.12f, MainY + 0.5f, Beam - 0.2f), "hazard_stripes", 0.5f);
        b.Scenery("well.board.aft.n", Well, new Vector3(CargoX - 0.12f, MainY, 0.2f), new Vector3(CargoX - 0.05f, MainY + 0.5f, 8.9f), "hazard_stripes", 0.5f);
        b.Scenery("well.board.aft.s", Well, new Vector3(CargoX - 0.12f, MainY, 11.7f), new Vector3(CargoX - 0.05f, MainY + 0.5f, Beam - 0.2f), "hazard_stripes", 0.5f);
    }

    /// <summary>
    /// The holds: cargo stowed to the deckhead in tiers that stand right across each hold but for a gap
    /// at one side, so that a hold is gone through from side to side and not along one lane (R34); lower
    /// cargo between the tiers to fight round; lamps under the deckhead; and in the second the long cases.
    /// </summary>
    private static void DressHolds(Site s)
    {
        LevelBuilder b = s.Builder;
        const float full = HoldTop - HoldY;

        // The first hold: one tier open at its starboard end, the next at its port end.
        s.Put("hold1.tier.a", HoldOne, 34.6f, 2f, 36.4f, 9.6f, full, "crate_stencil", 1.5f);
        s.Put("hold1.tier.b", HoldOne, 40.6f, 6.4f, 42.4f, 14f, full, "crate_stencil", 1.5f);
        (string Id, float X0, float Z0, float X1, float Z1, float High, string Texture)[] one =
        [
            ("a", 31.2f, 11.4f, 33.2f, 13.4f, 1.3f, "crate_wood"), ("g", 30.2f, 2.4f, 31.6f, 3.8f, 1.1f, "drum"), ("h", 32.4f, 8f, 33.6f, 9.4f, 1.2f, "crate_metal"),
            ("c", 38.2f, 6.6f, 39.8f, 8.6f, 1.3f, "crate_metal"), ("b", 37f, 12.2f, 38.6f, 13.6f, 2.4f, "crate_stencil"), ("i", 38.8f, 2.4f, 40.2f, 3.6f, 1.2f, "crate_wood"),
            ("e", 43.6f, 8.4f, 45.6f, 10f, 1.3f, "crate_wood"), ("f", 45.4f, 2.6f, 46.9f, 4.1f, 1.1f, "drum"), ("j", 43.2f, 3.4f, 44.4f, 5f, 1.25f, "crate_metal"),
        ];
        foreach ((string id, float x0, float z0, float x1, float z1, float high, string texture) in one)
        {
            s.Put("hold1.cargo." + id, HoldOne, x0, z0, x1, z1, high, texture, MathF.Min(high, 1.6f));
        }

        // The second hold: the long cases down its middle, and one tier across its after end, open at
        // the port side, between the cases and the hatch gear.
        s.Put("hold2.tier", HoldTwo, 60.6f, 6.2f, 62.4f, 14f, full, "crate_stencil", 1.5f);
        (string Id, float X0, float Z0, float X1, float Z1, float High, string Texture)[] two =
        [
            ("p", 49.2f, 3f, 50.7f, 5f, 1.3f, "crate_wood"), ("s", 55f, 11.2f, 58f, 13.4f, 1.3f, "crate_metal"),
            ("t", 63f, 12f, 65f, 13.4f, 1.3f, "crate_wood"), ("u", 49.2f, 7.6f, 50.4f, 9.8f, 1.1f, "drum"), ("v", 58.2f, 2.4f, 59.8f, 3.4f, 1.2f, "crate_wood"),
        ];
        foreach ((string id, float x0, float z0, float x1, float z1, float high, string texture) in two)
        {
            s.Put("hold2.cargo." + id, HoldTwo, x0, z0, x1, z1, high, texture, MathF.Min(high, 1.6f));
        }

        // What she is really carrying: two long cases on cradles, lashed down the middle of the hold.
        s.Put("hold2.case.1", HoldTwo, 52f, 5.2f, 60f, 6.6f, 1.2f, "cargo_case", 4f, up: 0.25f);
        s.Put("hold2.case.2", HoldTwo, 52f, 7.4f, 60f, 8.8f, 1.2f, "cargo_case", 4f, up: 0.25f);
        foreach (float x in (float[])[53f, 56f, 59f])
        {
            s.Put($"hold2.cradle.{x:0}", HoldTwo, x - 0.2f, 5f, x + 0.2f, 9f, 0.25f, "wood_dark");
        }

        b.Device(new DeviceDef
        {
            Id = CargoSpot, Room = HoldTwo, Position = new Vector3(56f, HoldY + 0.9f, 5.16f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Camera, Holds = CargoPhoto,
        });

        foreach ((string id, string room, float x, float z) in ((string, string, float, float)[])
            [("1", HoldOne, 32f, 7f), ("2", HoldOne, 38.5f, 9.5f), ("3", HoldOne, 45f, 6f), ("4", HoldTwo, 52f, 3.6f), ("5", HoldTwo, 56f, 10.6f), ("6", HoldTwo, 64f, 8.6f)])
        {
            b.Lamp("hold.lamp." + id, room, new Vector3(x, HoldTop - 0.12f, z), WarmLamp * 1.2f, 10f);
        }
    }

    /// <summary>The deck cargo: boxes and drums on the deck round the hood, on the row of containers, and on top of the stack.</summary>
    private static void DressCargo(Site s)
    {
        LevelBuilder b = s.Builder;
        s.Stand("cargo.crate.1", 74f, 3.3f, 75.6f, 4.6f, 1.3f, "crate_metal", 1.3f);
        s.Stand("cargo.drums.2", 82.4f, 3.5f, 84f, 4.7f, 1.1f, "drum", 1.1f);
        s.Stand("cargo.crate.2", 69.6f, 6.6f, 71.2f, 8.2f, 1.3f, "crate_wood", 1.3f);
        s.Stand("cargo.drums.1", 75.6f, 6f, 77.2f, 7.4f, 1.1f, "drum", 1.1f);
        s.Stand("cargo.crate.3", 81.4f, 10.4f, 83f, 12f, 1.2f, "crate_wood", 1.2f);
        s.Stand("cargo.crate.4", 67.4f, 14.6f, 68.8f, 15.9f, 1.3f, "crate_metal", 1.3f);
        s.Stand("cargo.post", 78.3f, 6.8f, 78.5f, 7f, 4.4f, "hull_rust");
        b.BareLamp("cargo.lamp", s.At(78f, 6.9f), new Vector3(78f, MainY + 4.5f, 6.9f), DeckLamp, 14f);
        b.Scenery("cargo.lamp.glow", s.At(78f, 6.9f), new Vector3(77.9f, MainY + 4.4f, 6.7f), new Vector3(78.3f, MainY + 4.65f, 7.1f), "lamp_glow", 0.3f);
        b.BareLamp("cargo.fore.lamp", s.At(70f, 6f), new Vector3(70f, MainY + 2.9f, 8.8f), DeckLamp * 0.7f, 10f);
        b.BareLamp("cargo.ramp.lamp", s.At(66.6f, 1.6f), new Vector3(66.6f, MainY + 2.4f, 1.6f), RedLamp, 7f);
        b.Scenery("cargo.ramp.lamp.glow", s.At(66.6f, 1.6f), new Vector3(RampX - 0.14f, MainY + 2.3f, RowZ - 0.3f), new Vector3(RampX + 0.1f, MainY + 2.54f, RowZ + 0.06f), "lamp_red_glow", 0.3f);
        b.BareLamp("cargo.aft.lamp", s.At(85.3f, 10.6f), new Vector3(85.3f, MainY + 2.9f, 10.6f), DeckLamp * 0.7f, 10f);
        b.Item(Vests[1], s.At(68.1f, 15.2f), new Vector3(68.1f, MainY + 1.4f, 15.2f), ItemKind.Armour);

        // The hood's roof, and the tops of the boxes that stand higher than a man.
        b.Scenery("aft.hood.top", s.At(77f, 10.3f), new Vector3(CargoX - 0.05f, UpperY, 8.9f), new Vector3(76.5f, UpperY + 0.1f, 11.7f), "roof_felt", 2f);
        b.Scenery("box.a.top", s.At(77f, 7f), new Vector3(78.6f, UpperY, 5.6f), new Vector3(84.6f, UpperY + 0.04f, 8.2f), "container_red", 2.6f);
        b.Scenery("box.b.top", s.At(72f, 12.5f), new Vector3(69.4f, UpperY, 13.4f), new Vector3(75.4f, UpperY + 0.04f, Beam), "container_blue", 2.6f);
        b.Scenery("box.c.top", s.At(82f, 12.5f), new Vector3(78.6f, UpperY, 13.4f), new Vector3(84.6f, UpperY + 0.04f, Beam), "container_green", 2.6f);

        // On the row: something to stand behind at each third of it.
        s.Put("cargo.row.crate", CargoRow, 75f, 2f, 76.2f, 3.1f, 1f, "crate_wood", 1f);
        s.Put("cargo.row.drums", CargoRow, 80.4f, 0.2f, 81.6f, 1.2f, 1.1f, "drum", 1.1f);

        // On top: boxes to fight round, and a lamp on a post over the middle.
        (string Id, float X0, float Z0, float X1, float Z1, float High, string Texture)[] top =
        [
            ("1", 88f, 3.6f, 89.6f, 5f, 1.1f, "crate_wood"), ("2", 88.6f, 6.2f, 90f, 7.6f, 0.9f, "crate_metal"), ("3", 90f, 9.8f, 91.4f, 11.2f, 1.2f, "crate_wood"),
            ("4", 92.6f, 12.6f, 94f, 14f, 1.1f, "crate_metal"), ("5", 91.4f, 0.9f, 93.4f, 2.1f, 1.2f, "crate_wood"),
        ];
        foreach ((string id, float x0, float z0, float x1, float z1, float high, string texture) in top)
        {
            s.Put("cargo.top.box." + id, CargoTop, x0, z0, x1, z1, high, texture, high);
        }

        s.Put("cargo.top.post", CargoTop, 91.9f, 7.9f, 92.1f, 8.1f, 3.4f, "hull_rust");
        b.BareLamp("cargo.top.lamp", CargoTop, new Vector3(92f, UpperY + 3.5f, 8f), DeckLamp * 0.8f, 12f);
        b.Scenery("cargo.top.lamp.glow", CargoTop, new Vector3(91.8f, UpperY + 3.4f, 7.8f), new Vector3(92.2f, UpperY + 3.65f, 8.2f), "lamp_glow", 0.3f);
    }

    /// <summary>A port in a cabin's side: a ring of brass round black glass, on the wall that is her side. <paramref name="alongX"/> for a wall that runs fore and aft.</summary>
    private static void Port(LevelBuilder b, string id, string room, float floor, float x, float z, bool alongX = true)
    {
        const float half = 0.3f, thin = 0.03f, low = 1.35f;
        Vector3 min = alongX ? new Vector3(x - half, floor + low, z - thin) : new Vector3(x - thin, floor + low, z - half);
        Vector3 max = alongX ? new Vector3(x + half, floor + low + half * 2f, z + thin) : new Vector3(x + thin, floor + low + half * 2f, z + half);
        b.Scenery(id, room, min, max, "ship_port", half * 2f);
    }

    /// <summary>A run of pipes under a deckhead, fore and aft.</summary>
    private static void Pipes(LevelBuilder b, string id, string room, float top, float x0, float x1, float z0, float z1) =>
        b.Scenery(id, room, new Vector3(x0, top - 0.34f, z0), new Vector3(x1, top - 0.04f, z1), "pipes", 0.3f);

    /// <summary>
    /// The house's upper deck: the gallery's lockers, the alleyway with its pipes and grab rails, the
    /// mess, the pantry with what is hidden in it, the wireless room and the master's cabin. Every room
    /// against her side has ports in it (R34: without them it was an office).
    /// </summary>
    private static void DressHouse(Site s)
    {
        LevelBuilder b = s.Builder;
        s.Put("gallery.locker.n", GalleryPort, 101.4f, 3f, 102.8f, 4.2f, 1.15f, "door_metal");
        s.Put("gallery.locker.s", GalleryStarboard, 101.5f, 10.4f, 102.8f, 11.6f, 1.15f, "door_metal");
        b.Scenery("gallery.lifebelt", Gallery, new Vector3(FrontX - 0.06f, UpperY + 1.1f, 5.4f), new Vector3(FrontX - 0.01f, UpperY + 1.8f, 6.1f), "lifebelt", 0.7f);
        b.Scenery("gallery.board", Gallery, new Vector3(FrontX - 0.05f, UpperY + 1.2f, 9.6f), new Vector3(FrontX - 0.01f, UpperY + 2f, 10.8f), "shipping_board", 1.2f);

        // The alleyway: pipes under the deckhead down its port side, and a grab rail along each
        // bulkhead, broken at the doors.
        Pipes(b, "alley.pipes", Alley, CabinTop, FrontX + Wall + 0.1f, 119.4f, 7.04f, 7.44f);
        foreach ((string id, float x0, float x1, bool port) in ((string, float, float, bool)[])
            [("n.1", 103.5f, 107.2f, true), ("n.2", 108.8f, 116.8f, true), ("s.1", 103.5f, 105.2f, false), ("s.2", 106.8f, 113.2f, false), ("s.3", 114.8f, 116.8f, false)])
        {
            float z = port ? 7.01f : 8.93f;
            b.Scenery("alley.rail." + id, Alley, new Vector3(x0, UpperY + 0.92f, z), new Vector3(x1, UpperY + 0.98f, z + 0.06f), "brass", 0.5f);
        }

        b.Scenery("alley.hose", Alley, new Vector3(110.2f, UpperY + 1.1f, 8.9f), new Vector3(110.9f, UpperY + 1.8f, 8.99f), "lifebelt", 0.7f);

        // The mess: one long table with a fiddle round it, benches either side, a sideboard, oilskins on hooks.
        s.Put("mess.table", Mess, 105.5f, 3.9f, 110.5f, 5.1f, 0.78f, "wood_polished", 1.2f);
        s.Put("mess.bench.n", Mess, 105.8f, 3.1f, 110.2f, 3.5f, 0.45f, "wood_dark");
        s.Put("mess.bench.s", Mess, 105.8f, 5.5f, 110.2f, 5.9f, 0.45f, "wood_dark");
        s.Put("mess.sideboard", Mess, 111f, 2.34f, 112.9f, 2.9f, 0.95f, "wood_polished");
        s.Put("mess.urn", Mess, 111.6f, 2.4f, 112f, 2.8f, 0.5f, "brass", 0.5f, up: 0.95f);
        Pipes(b, "mess.pipes", Mess, CabinTop, FrontX + Wall + 0.1f, 112.9f, 6.2f, 6.6f);
        b.Scenery("mess.hooks", Mess, new Vector3(FrontX + Wall + 0.01f, UpperY + 1.1f, 5.2f), new Vector3(FrontX + Wall + 0.07f, UpperY + 1.9f, 6.4f), "hat_on_hook", 0.8f);
        foreach (float x in (float[])[105f, 107.6f, 110.2f])
        {
            Port(b, $"mess.port.{x:0}", Mess, UpperY, x, 2f + Wall + 0.03f);
        }

        // The pantry: shelves, a range, and on the table by the bottles the master's standing orders.
        s.Put("pantry.shelves", Pantry, 113.6f, 2.34f, 116f, 2.85f, 2f, "wine_rack", 2f);
        s.Put("pantry.range", Pantry, 115.6f, 3.4f, 116.26f, 5.2f, 0.9f, "range_front", 0.9f);
        s.Put("pantry.table", Pantry, 113.6f, 5.3f, 115f, 6.3f, 0.85f, "wood_dark");
        b.Item(Evidence, Pantry, new Vector3(114.3f, UpperY + 0.95f, 5.8f), ItemKind.Quest);

        // The wireless room: the set on its bench under the ports, and a chair.
        s.Put("wireless.bench", Wireless, 104f, 12.9f, 108f, 13.66f, 0.8f, "wood_dark");
        s.Put("wireless.set", Wireless, 104.6f, 13.1f, 107f, 13.66f, 0.5f, "console", 0.6f, up: 0.8f);
        s.Put("wireless.chair", Wireless, 105.6f, 11.9f, 106.1f, 12.4f, 0.5f, "wood_dark");
        s.Put("wireless.files", Wireless, 103.34f, 9.6f, 103.9f, 11.2f, 1.3f, "filing_cabinet", 1.3f);
        Port(b, "wireless.port.1", Wireless, UpperY + 0.2f, 104.3f, 14f - Wall - 0.03f);
        Port(b, "wireless.port.2", Wireless, UpperY + 0.2f, 107.6f, 14f - Wall - 0.03f);

        // The master's cabin: a bunk with a lee board, a desk with a chart on it, a sea chest, a picture.
        // He is not in it: he is below, on the engine room's platform.
        s.Put("master.bunk", MasterCabin, 113.2f, 12.5f, 116.1f, 13.66f, 0.6f, "blanket", 1.4f);
        s.Put("master.bunk.board", MasterCabin, 113.2f, 12.4f, 116.1f, 12.5f, 0.85f, "wood_polished", 0.85f);
        s.Put("master.desk", MasterCabin, 110f, 12.7f, 112.4f, 13.66f, 0.78f, "wood_polished");
        s.Put("master.desk.chart", MasterCabin, 110.3f, 12.8f, 111.5f, 13.5f, 0.02f, "ship_chart", 1.2f, up: 0.78f);
        s.Put("master.chest", MasterCabin, 114.8f, 9.4f, 116.1f, 10.2f, 0.6f, "luggage", 0.8f);
        b.Scenery("master.picture", MasterCabin, new Vector3(109.32f, UpperY + 1.3f, 10.6f), new Vector3(109.36f, UpperY + 2f, 11.8f), "painting_landscape", 1.2f);
        Port(b, "master.port.1", MasterCabin, UpperY, 111.2f, 14f - Wall - 0.03f);
        Port(b, "master.port.2", MasterCabin, UpperY + 0.15f, 114.6f, 14f - Wall - 0.03f);
    }

    /// <summary>The bridge deck: the wheel and binnacle, the telegraph, the consoles under the windows, the chart table, and what is on the wing and the boat deck.</summary>
    private static void DressBridge(Site s)
    {
        LevelBuilder b = s.Builder;

        // The wheel: a pedestal, and on it a real wheel, spoked, with the air between its spokes.
        s.Put("wheel.stand", Wheelhouse, 104.5f, 7.8f, 104.9f, 8.2f, 0.95f, "wood_polished", 0.6f);
        s.Put("wheel.rim", Wheelhouse, 104.9f, 7.4f, 104.95f, 8.6f, 1.2f, "ship_wheel", 1.2f, up: 0.4f);
        s.Put("wheel.binnacle", Wheelhouse, 105.9f, 7.75f, 106.4f, 8.25f, 1.25f, "brass", 0.6f);
        s.Put("wheel.console.n", Wheelhouse, 103.36f, 3f, 103.9f, 6.2f, 0.9f, "console", 0.9f);
        s.Put("wheel.console.s", Wheelhouse, 103.36f, 10.6f, 103.9f, 13.2f, 0.9f, "monitors", 0.9f);
        s.Put("wheel.table", Wheelhouse, 108.3f, 6.7f, 109.7f, 8.9f, 0.9f, "wood_polished");
        s.Put("wheel.table.chart", Wheelhouse, 108.4f, 6.8f, 109.6f, 8.8f, 0.02f, "ship_chart", 1.2f, up: 0.9f);
        s.Put("wheel.locker", Wheelhouse, 108.6f, 12.6f, 109.9f, 13.66f, 1.2f, "door_metal");
        s.Put("telegraph.head", Wheelhouse, 104.15f, 9.25f, 104.65f, 9.75f, 0.4f, "brass", 0.4f, up: 1.05f);
        Pipes(b, "wheelhouse.voicepipes", Wheelhouse, BridgeTop, 104f, 109.9f, 2.4f, 2.7f);

        s.Put("chart.table", ChartRoom, 113f, 4f, 116.5f, 6f, 0.9f, "wood_polished");
        s.Put("chart.table.chart", ChartRoom, 113.4f, 4.2f, 115.4f, 5.8f, 0.02f, "ship_chart", 1.6f, up: 0.9f);
        s.Put("chart.settee", ChartRoom, 117.6f, 2.4f, 119.1f, 5f, 0.5f, "blanket", 1.2f);
        s.Put("chart.rack", ChartRoom, 110.36f, 6.2f, 110.9f, 8.6f, 1.6f, "box_files", 1.6f);
        b.Scenery("chart.keys", ChartRoom, new Vector3(112f, BridgeY + 1.2f, 2.32f), new Vector3(113f, BridgeY + 1.9f, 2.36f), "key_board", 1f);
        Port(b, "chart.port.1", ChartRoom, BridgeY, 114.6f, 2f + Wall + 0.03f);
        Port(b, "chart.port.2", ChartRoom, BridgeY, 117.4f, 2f + Wall + 0.03f);
        Pipes(b, "chart.pipes", ChartRoom, BridgeTop, 110.4f, 119.1f, 8.2f, 8.6f);

        s.Put("passage.locker", Passage, 116f, 9.34f, 117.2f, 9.85f, 1.2f, "door_metal");
        Pipes(b, "passage.pipes", Passage, BridgeTop, 110.4f, 125.6f, 10.9f, 11.26f);
        s.Put("wing.lamp.stand", Wing, 104.3f, 15f, 104.9f, 15.6f, 1.3f, "hull_plate", 0.6f);
        s.Put("boatdeck.locker", BoatDeck, 120.8f, 14.04f, 122.6f, 14.7f, 1.1f, "door_metal");
        s.Put("boatdeck.raft", BoatDeck, 115f, 14.04f, 116.6f, 14.9f, 0.7f, "hatch_tarp", 1.2f);
        b.Scenery("boatdeck.lifebelt", BoatDeck, new Vector3(117f, UpperY + 1.1f, 14.01f), new Vector3(117.7f, UpperY + 1.8f, 14.06f), "lifebelt", 0.7f);
    }
}
