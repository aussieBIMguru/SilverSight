using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The flight deck from the bow to the hangar, what is parked on it, the island beside it, and the two helicopters that come.
public static partial class Carrier
{
    /// <summary>The helicopters, in the order they come.</summary>
    public const string FirstHeli = "heli.1", SecondHeli = "heli.2", ThirdHeli = "heli.3";

    /// <summary>The box the jet is drawn in place of, and what bars the hangar until its doors are open.</summary>
    public const string JetHull = "jet.hull", HangarBar = "hangar.bar";

    /// <summary>Where the jet's middle stands, how far either side it can be steered, half the width of the hangar's doorway, and its height.</summary>
    private const float JetZ = 10f, JetSteers = 3f, DoorHalf = 9.5f, DoorHigh = 6.2f;

    /// <summary>How high the room at the foot of the island is, and the hangar's front.</summary>
    private const float IslandFoot = 3f, HangarHigh = 12f;

    /// <summary>How high over the deck the helicopters hang.</summary>
    private const float HoverHigh = 13f;

    /// <summary>Where each stretch ends and the next begins. The last is short: to be on it is to have reached the hangar, and Eagle sets to work then.</summary>
    private static readonly float[] DeckLines = [BowZ, -195f, -150f, -120f, -108f, -75f, -40f, -20f, HangarZ];

    /// <summary>Where each hangs: one forward, one half-way, and the last in front of the hangar doors.</summary>
    private static readonly Vector2 FirstHover = new(-4f, -84f), SecondHover = new(4f, -52f), ThirdHover = new(-1f, -29f);

    private static void BuildFlightDeck(LevelBuilder b, List<string> trouble)
    {
        RoomLook look = new("haze_grey", "flight_deck", "haze_grey");
        for (int i = 0; i < Decks.Count; i++)
        {
            // Beside the island the deck is narrower. Nothing is solid but the island and the hangar: round the rest there are nets.
            bool beside = i == 3;

            // An edge with a doorway in it is a wall as high as the room, sky or no sky. So beside the island they are as high as its foot, and the rest as high as the hangar:
            // at 40 m both were blank slabs that hid the tower.
            float high = i is 2 or 3 or 4 ? IslandFoot : HangarHigh;
            b.Box(Decks[i], -HalfWide, DeckLines[i], beside ? 12f : HalfWide, DeckLines[i + 1], 0f, high, look, room => Open(room) with { RailEdges = [North, East, South, West] });
            if (i > 0)
            {
                b.Link(Decks[i - 1], Decks[i]);
            }
        }

        Cut(b, trouble, Decks[3], Island, DeckDoor.X, DeckDoor.Y, 1.2f, door: HeldDoor);
        Markings(b);
        DeckLights(b);
        IslandOutside(b);
        HangarOutside(b);
        ParkedAircraft(b);
        HelicopterAt(b, FirstHeli, Decks[4], FirstHover);
        HelicopterAt(b, SecondHeli, Decks[5], SecondHover);
        HelicopterAt(b, ThirdHeli, Decks[6], ThirdHover);
    }

    /// <summary>The stretch of deck a place is on.</summary>
    private static string DeckAt(float z)
    {
        int i = 0;
        while (i < Decks.Count - 1 && z > DeckLines[i + 1])
        {
            i++;
        }

        return Decks[i];
    }

    /// <summary>A broken line down the middle, a whole one down each side, bars towards the bow, and a walkway in front of the island.</summary>
    private static void Markings(LevelBuilder b)
    {
        const float high = 0.012f;
        for (float z = -6f; z > BowZ + 44f; z -= 12f)
        {
            b.Scenery($"line.{z:0}", DeckAt(z - 3f), new Vector3(-0.22f, 0f, z - 6f), new Vector3(0.22f, high, z), "runway_paint");
        }

        for (int i = 0; i < Decks.Count; i++)
        {
            foreach (float x in (float[])[-10.5f, 10.5f])
            {
                b.Scenery($"side.{i}.{x:0}", Decks[i], new Vector3(x - 0.14f, 0f, DeckLines[i] + (i == 0 ? 1f : 0f)), new Vector3(x + 0.14f, high, DeckLines[i + 1]), "runway_paint");
            }
        }

        for (int i = 0; i < 5; i++)
        {
            float z = BowZ + 2f + i * i * 2.2f;
            b.Scenery($"bar.{i}", Decks[0], new Vector3(-9f, 0f, z), new Vector3(9f, high, z + 0.9f), "hazard_stripes");
        }

        b.Scenery("walkway", Decks[3], new Vector3(10.8f, 0f, -119.6f), new Vector3(11.9f, high, -108.4f), "hazard_stripes");
    }

    private static void DeckLights(LevelBuilder b)
    {
        int at = 0;
        for (float z = -8f; z > BowZ + 30f; z -= 11f, at++)
        {
            foreach (float x in (float[])[-10.5f, 10.5f])
            {
                b.Scenery($"light.{at}.{x:0}", DeckAt(z), new Vector3(x - 0.14f, 0f, z - 0.14f), new Vector3(x + 0.14f, 0.1f, z + 0.14f), "lamp_white_glow");
            }
        }

        for (int i = 0; i <= 14; i++)
        {
            float x = -10.5f + i * 1.5f;
            b.Scenery($"edge.{i}", Decks[0], new Vector3(x - 0.16f, 0f, BowZ + 0.3f), new Vector3(x + 0.16f, 0.12f, BowZ + 0.62f), "lamp_red_glow");
        }

        Vector3 flood = new(1.2f, 1.1f, 0.85f);
        foreach ((float x, float z) in ((float, float)[])[(10f, -8f), (-10f, -30f), (12f, -56f), (-12f, -70f), (10f, -92f), (9f, -113f), (10f, -138f), (-10f, -172f)])
        {
            b.BareLamp($"flood.{z:0}", DeckAt(z), new Vector3(x, 8f, z), flood, 24f);
        }

        b.BareLamp("edge.red", Decks[0], new Vector3(0f, 2f, BowZ + 6f), RedLamp, 14f);
    }

    /// <summary>The island from outside: a tower in steps, its bridge lit, its mast over all, and its number.</summary>
    private static void IslandOutside(LevelBuilder b)
    {
        string deck = Decks[3];
        void Block(string id, float x0, float y0, float z0, float x1, float y1, float z1, string texture, float metres = 3f) =>
            b.Scenery("tower." + id, deck, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);

        // Its foot is the room Eagle waits in, so these are only its skin, left open at the door.
        float doorNorth = DeckDoor.Y - 0.6f, doorSouth = DeckDoor.Y + 0.6f;
        Block("skin.w1", 11.96f, 0f, -120f, 12f, 3f, doorNorth, "haze_grey");
        Block("skin.w2", 11.96f, 0f, doorSouth, 12f, 3f, -108f, "haze_grey");
        Block("skin.w3", 11.96f, 2.1f, doorNorth, 12f, 3f, doorSouth, "haze_grey");
        Block("skin.n", 11.96f, 0f, -120.04f, 24f, 3f, -120f, "haze_grey");
        Block("skin.s", 11.96f, 0f, -108f, 24f, 3f, -107.96f, "haze_grey");
        Block("base", 11.9f, 3f, -120.1f, 24f, 9f, -107.9f, "haze_grey");
        Block("mid", 12.8f, 9f, -118.6f, 23f, 14f, -109.4f, "haze_grey");
        Block("bridge", 12.2f, 14f, -119.4f, 23.4f, 17f, -109f, "haze_grey");
        Block("glass", 12.1f, 15f, -119.5f, 23.5f, 16.1f, -108.9f, "wheelhouse_glow", 2f);
        Block("mast", 17.6f, 17f, -114.4f, 18.4f, 30f, -113.6f, "gun_steel");
        Block("yard", 14.6f, 24f, -114.2f, 21.4f, 24.4f, -113.8f, "gun_steel");
        Block("dish", 16.4f, 20f, -115.2f, 19.6f, 21.6f, -114.9f, "mast_lattice", 1.6f);
        Block("beacon", 17.75f, 30f, -114.25f, 18.25f, 30.5f, -113.75f, "lamp_red_glow");
        Block("number", 11.84f, 4f, -117f, 11.9f, 8.4f, -111.6f, "hull_number", 5.4f);
        for (int i = 0; i < 4; i++)
        {
            Block($"lamp.{i}", 12.72f, 11f, -117.8f + i * 2.4f, 12.8f, 11.5f, -117.1f + i * 2.4f, "lamp_glow");
        }

        TowerFittings(Block);
    }

    /// <summary>What hangs on the tower: a gallery round each step with its rail, lit ports on the sides the deck sees, a funnel, two white domes, aerials, and a second, smaller bridge looking aft.</summary>
    private static void TowerFittings(Action<string, float, float, float, float, float, float, string, float> block)
    {
        void Gallery(string id, float y, float x0, float z0, float x1, float z1)
        {
            block($"{id}.floor", x0, y, z0, x1, y + 0.14f, z1, "deck_plate", 2f);
            foreach (float up in (float[])[0.55f, 1.05f])
            {
                block($"{id}.w{up:0.0}", x0, y + up, z0, x0 + 0.05f, y + up + 0.05f, z1, "gun_steel", 1f);
                block($"{id}.n{up:0.0}", x0, y + up, z0, x1, y + up + 0.05f, z0 + 0.05f, "gun_steel", 1f);
                block($"{id}.s{up:0.0}", x0, y + up, z1 - 0.05f, x1, y + up + 0.05f, z1, "gun_steel", 1f);
            }
        }

        Gallery("low", 9f, 11.2f, -120.8f, 23.6f, -107.2f);
        Gallery("high", 14f, 11.4f, -120.2f, 23.8f, -108.2f);
        for (int i = 0; i < 5; i++)
        {
            float x = 14f + i * 1.9f;
            block($"port.n{i}", x, 6f, -120.16f, x + 0.55f, 6.5f, -120.1f, "lamp_glow", 1f);
            block($"port.s{i}", x, 6f, -107.9f, x + 0.55f, 6.5f, -107.84f, "lamp_glow", 1f);
        }

        // Forward of the mast a smaller bridge, over the big one; aft of it the funnel, black at the lip.
        block("upper", 13.6f, 17f, -118.6f, 17f, 19.2f, -115.6f, "haze_grey", 3f);
        block("upper.glass", 13.5f, 17.9f, -118.7f, 17.1f, 18.6f, -115.5f, "wheelhouse_glow", 2f);
        block("funnel", 18.6f, 17f, -112.6f, 22.4f, 22f, -109.8f, "haze_grey", 3f);
        block("funnel.lip", 18.5f, 21.4f, -112.7f, 22.5f, 22.3f, -109.7f, "gun_black", 2f);
        foreach ((string id, float x, float z) in ((string, float, float)[])[("dome.1", 13.4f, -111.2f), ("dome.2", 20.6f, -117.2f)])
        {
            // A dome is three boxes: narrow, wide, narrow.
            block($"{id}.a", x, 17f, z, x + 1.4f, 17.5f, z + 1.4f, "cloth_white", 2f);
            block($"{id}.b", x - 0.25f, 17.5f, z - 0.25f, x + 1.65f, 18.7f, z + 1.65f, "cloth_white", 2f);
            block($"{id}.c", x + 0.1f, 18.7f, z + 0.1f, x + 1.3f, 19.2f, z + 1.3f, "cloth_white", 2f);
        }

        block("yard.low", 15.6f, 21.9f, -114.15f, 20.4f, 22.2f, -113.85f, "gun_steel", 1f);
        foreach (float x in (float[])[14.7f, 16.2f, 19.8f, 21.3f])
        {
            block($"whip.{x:0.0}", x - 0.03f, 24.4f, -114.03f, x + 0.03f, 27f, -113.97f, "gun_steel", 1f);
        }

        block("yard.light.w", 14.5f, 24.4f, -114.1f, 14.7f, 24.6f, -113.9f, "lamp_red_glow", 1f);
        block("yard.light.e", 21.3f, 24.4f, -114.1f, 21.5f, 24.6f, -113.9f, "lamp_green_glow", 1f);
    }

    /// <summary>What stands on the hangar's roof and hangs on its front: ribs, two lamps over the doors, a rail, a fan housing and a pair of aerials.</summary>
    private static void HangarFittings(LevelBuilder b, string deck)
    {
        void Put(string id, float x0, float y0, float z0, float x1, float y1, float z1, string texture, float metres = 2f) =>
            b.Scenery("hangar." + id, deck, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);

        foreach (float x in (float[])[-21f, -15f, -10.2f, 10.2f, 15f, 21f])
        {
            Put($"rib.{x:0}", x - 0.2f, 0f, HangarZ - 0.34f, x + 0.2f, 12f, HangarZ - 0.06f, "gun_steel");
        }

        foreach (float x in (float[])[-6f, 6f])
        {
            Put($"lamp.{x:0}", x - 0.5f, 7.1f, HangarZ - 0.4f, x + 0.5f, 7.4f, HangarZ - 0.06f, "lamp_white_glow", 1f);
        }

        foreach (float up in (float[])[12.7f, 13.2f])
        {
            Put($"rail.{up:0.0}", -HalfWide, up, HangarZ, HalfWide, up + 0.05f, HangarZ + 0.05f, "gun_steel", 1f);
        }

        Put("fans", -16f, 12.2f, 4f, -9f, 14.4f, 9f, "vent_grille");
        Put("hut", 11f, 12.2f, 2f, 17f, 15f, 7f, "haze_grey", 3f);
        Put("hut.glass", 10.9f, 13.4f, 1.9f, 17.1f, 14.2f, 7.1f, "wheelhouse_glow");
        Put("aerial.w", -18.1f, 12.2f, 1f, -18f, 17.4f, 1.1f, "gun_steel", 1f);
        Put("aerial.e", 20f, 12.2f, 1f, 20.1f, 16.6f, 1.1f, "gun_steel", 1f);
    }

    /// <summary>The hangar's front: a wall across the end of the deck with a doorway in it, and the two leaves that shut it.</summary>
    private static void HangarOutside(LevelBuilder b)
    {
        string deck = Decks[^1];
        void Face(string id, float x0, float y0, float x1, float y1, string texture = "haze_grey", float front = 0.06f) =>
            b.Scenery("hangar.face." + id, deck, new Vector3(x0, y0, HangarZ - front), new Vector3(x1, y1, HangarZ + 0.01f), texture, 3f);

        Face("w", -HalfWide, 0f, -DoorHalf, 12f);
        Face("e", DoorHalf, 0f, HalfWide, 12f);
        Face("top", -DoorHalf, DoorHigh, DoorHalf, 12f);
        Face("stripe", -DoorHalf, DoorHigh, DoorHalf, DoorHigh + 0.5f, "hazard_stripes", 0.1f);
        b.Scenery("hangar.roof", deck, new Vector3(-HalfWide, 11.9f, HangarZ), new Vector3(HalfWide, 12.2f, 25f), "haze_grey", 3f);
        HangarFittings(b, deck);
        b.Scenery("hangar.panel", deck, new Vector3(11f, 0.95f, HangarZ - 0.2f), new Vector3(11.8f, 1.75f, HangarZ - 0.05f), "junction_box", 0.8f);
        b.Scenery("hangar.panel.light", deck, new Vector3(11.2f, 1.85f, HangarZ - 0.16f), new Vector3(11.6f, 2f, HangarZ - 0.05f), "lamp_green_glow", 0.4f);
        b.BareLamp("hangar.front", deck, new Vector3(0f, 7f, HangarZ - 3f), new Vector3(1f, 0.92f, 0.75f), 18f);

        b.Barrier(HangarBar, deck, new Vector3(-DoorHalf, 0f, HangarZ - 0.3f), new Vector3(DoorHalf, DoorHigh, HangarZ - 0.24f), "clear");
        b.Staged("hangar.leaf.w", deck, new Vector3(-DoorHalf - 0.2f, 0f, HangarZ - 0.22f), new Vector3(0f, DoorHigh, HangarZ - 0.1f), "hatch_steel", 3.1f);
        b.Staged("hangar.leaf.e", deck, new Vector3(0f, 0f, HangarZ - 0.22f), new Vector3(DoorHalf + 0.2f, DoorHigh, HangarZ - 0.1f), "hatch_steel", 3.1f);

        // What slides is drawn on its way and is still in the way where it stood, so once it has run it is taken off and another is put there, beside the doorway.
        b.Staged("hangar.open.w", deck, new Vector3(-DoorHalf * 2f - 0.2f, 0f, HangarZ - 0.22f), new Vector3(-DoorHalf, DoorHigh, HangarZ - 0.1f), "hatch_steel", 3.1f);
        b.Staged("hangar.open.e", deck, new Vector3(DoorHalf, 0f, HangarZ - 0.22f), new Vector3(DoorHalf * 2f + 0.2f, DoorHigh, HangarZ - 0.1f), "hatch_steel", 3.1f);
        b.Pad("eagle.panel", deck, new Vector3(11.4f, 0f, HangarZ - 1f), FaceSouth);

        // To fight from while Eagle works: pallets, a tractor, and a blast wall to each side.
        RoomFitter front = new(b, deck);
        front.Solid(5.1f, -13.4f, 8.5f, -12.2f, 1.15f, "crate_stencil", 1.2f).Solid(13.2f, -10.6f, 16.4f, -9.6f, 1.2f, "crate_stencil", 1.2f).Solid(-8.1f, -14f, -5.1f, -12.8f, 1.15f, "cargo_case", 1.2f).Solid(-15.4f, -11f, -12f, -10f, 1.2f, "sandbags", 1.2f);
    }

    private static void BuildHangar(LevelBuilder b, List<string> trouble)
    {
        b.Box(Hangar, -14f, -1.7f, 14f, 24f, 0f, 9.4f, new RoomLook("haze_grey", "concrete_floor", "hold_ribs"), room => Below(0.22f)(room) with { LightCell = 2f, TextureMetres = 3f, Echo = 0.6f });
        if (b.Doorway(Decks[^1], Hangar, new Vector2(0f, -1.85f), DoorHalf * 2f, DoorHigh, Frame).Count == 0)
        {
            trouble.Add("The hangar has no door.");
        }

        // The box is the jet's body, not its wings: they are overhead for anybody on foot.
        b.Prop(JetHull, Hangar, new Vector3(-1.5f, 0f, JetZ - 7.5f), new Vector3(1.5f, 2.2f, JetZ + 7.5f), "gun_black");
        new RoomFitter(b, Hangar).Solid(-14f, 4f, -12.8f, 9f, 1.1f, "metal_panel", 1.2f).Solid(-13.8f, 14f, -12.4f, 16.8f, 2f, "lockers", 2f).Solid(12.6f, 2f, 13.9f, 7f, 1.9f, "shelf_stores", 2f).Solid(11.2f, 18f, 13.8f, 22f, 1.3f, "crate_stencil", 1.2f).Solid(-12f, 20.6f, -9.4f, 23.4f, 1.4f, "fuel_tank", 1.4f)
            .Hang(West, 6.5f, 4.6f, 1.3f, 2.6f, "toolboard", 2.2f).Show(-0.12f, -1.7f, 0.12f, 2f, 0f, 0.012f, "runway_paint").Show(-6.6f, 2f, -6.4f, 22f, 0f, 0.012f, "hazard_stripes").Show(6.4f, 2f, 6.6f, 22f, 0f, 0.012f, "hazard_stripes")
            .Lamp(WhiteLamp * 1.1f, 15f, (-7f, 5f), (7f, 5f), (0f, 18f));
    }

    private static void ParkedAircraft(LevelBuilder b)
    {
        (float X, float Z, float Nose)[] places =
        [
            (-17f, -182f, -1f), (-17f, -162f, -1f), (17f, -166f, -1f), (17f, -138f, -1f), (-17f, -134f, 1f), (-17f, -101f, 1f), (17f, -98f, -1f), (-17f, -83f, 1f), (17f, -82f, -1f), (-17f, -48f, 1f), (17f, -52f, -1f), (-17f, -28f, 1f), (17f, -28f, -1f),
        ];
        for (int i = 0; i < places.Length; i++)
        {
            Aircraft(b, $"parked.{i + 1}", places[i].X, places[i].Z, places[i].Nose);
        }

        // A tractor or a pallet wherever it is a long run from one aircraft to the next: nobody is to cross open deck with nothing by them.
        foreach ((float x, float z, string what) in ((float, float, string)[])[(9.4f, -102f, "plant_yellow"), (-9f, -92f, "cargo_case"), (8.6f, -86f, "crate_stencil"), (-8f, -76.4f, "plant_yellow"), (9.6f, -68f, "cargo_case"), (-9.4f, -60f, "crate_stencil"), (7.6f, -46f, "plant_yellow"), (-8f, -39f, "cargo_case"), (9f, -32f, "crate_stencil"), (-8.6f, -22f, "plant_yellow")])
        {
            b.Prop($"cover.{z:0}", DeckAt(z), new Vector3(x - 1.5f, 0f, z - 0.8f), new Vector3(x + 1.5f, 1.2f, z + 0.8f), what, 1.4f);
        }

        // Two deck houses near the sides, which one group comes round from ahead of the player and another from behind them; and by the
        // hangar a screen to each side, against the heat of engines, which the last two come round from.
        foreach (float side in (float[])[-1f, 1f])
        {
            void Put(string id, float x0, float z0, float x1, float z1, float high, string texture, float metres) =>
                b.Prop($"{id}.{(side > 0f ? 'e' : 'w')}", DeckAt(z1), new Vector3(MathF.Min(side * x0, side * x1), 0f, z0), new Vector3(MathF.Max(side * x0, side * x1), high, z1), texture, metres);

            Put("house", 18f, -72f, 23.4f, -66f, 2.6f, "haze_grey", 2.6f);
            Put("screen", 19.8f, -20.5f, 23.9f, -20.1f, 2.4f, "haze_grey", 2.4f);
            // Just long enough to hide whoever is to come: any longer, and they stood at the end of it with no more than an arm to be shot at.
            Put("screen.end", 19.8f, -22.4f, 20.2f, -20.5f, 2.4f, "haze_grey", 2.4f);
            b.Scenery($"screen.stripe.{side:0}", Decks[6], new Vector3(MathF.Min(side * 19.78f, side * 23.9f), 1.9f, -20.12f), new Vector3(MathF.Max(side * 19.78f, side * 23.9f), 2.2f, -20.06f), "hazard_stripes", 1f);
            b.Scenery($"house.door.{side:0}", Decks[5], new Vector3(MathF.Min(side * 17.94f, side * 18f), 0f, -69.6f), new Vector3(MathF.Max(side * 17.94f, side * 18f), 2.05f, -68.6f), "door_metal", 2.05f);
            b.Scenery($"house.lamp.{side:0}", Decks[5], new Vector3(MathF.Min(side * 17.86f, side * 18f), 2.2f, -69.3f), new Vector3(MathF.Max(side * 17.86f, side * 18f), 2.4f, -68.9f), "lamp_red_glow", 0.4f);
            b.Scenery($"house.fans.{side:0}", Decks[5], new Vector3(MathF.Min(side * 19f, side * 22f), 2.6f, -71f), new Vector3(MathF.Max(side * 19f, side * 22f), 3.3f, -68f), "vent_grille", 1.4f);
        }
    }

    /// <summary>A helicopter where it hovers: one box, which is what its ropes hang from. What it looks like is the game's own model.</summary>
    private static void HelicopterAt(LevelBuilder b, string id, string room, Vector2 over)
    {
        Vector3 at = new(over.X, HoverHigh, over.Y);
        b.Scenery($"{id}.body", room, at + new Vector3(-1.1f, 0f, -2.4f), at + new Vector3(1.1f, 2.1f, 2.4f), "gun_black", 1.6f);
        b.Pad($"{id}.land", room, new Vector3(over.X, 0f, over.Y), FaceNorth);
    }

    private static DropLine[] RopesOf(string id) =>
    [
        new DropLine(id + ".land", HoverHigh) { From = id + ".body", Offset = new Vector3(-1.5f, 0f, 0f) },
        new DropLine(id + ".land", HoverHigh) { From = id + ".body", Offset = new Vector3(1.5f, 0f, 0f) },
    ];

    private static HelicopterDef[] Helicopters =>
    [
        new(FirstHeli, FirstHeli + ".", FirstHeli + ".body")
        {
            After = Deck, AfterSeconds = 9f, From = new Vector3(-110f, 24f, 20f), Away = new Vector3(-90f, 34f, -80f), FlySeconds = 7f, Message = "A HELICOPTER, FROM THE WEST",
        },
        new(SecondHeli, SecondHeli + ".", SecondHeli + ".body")
        {
            After = Deck, Follows = FirstHeli, Boxes = [[-HalfWide, SecondFrom, HalfWide, HangarZ]], From = new Vector3(110f, 24f, 30f), Away = new Vector3(90f, 34f, 90f), FlySeconds = 6f, HoverYaw = 180f, Message = "ANOTHER ONE, FROM THE EAST",
        },

        // As Eagle sets to work: in plain sight, twenty-odd metres from the doors, and not at the far end of the deck.
        new(ThirdHeli, ThirdHeli + ".", ThirdHeli + ".body")
        {
            After = Aft, AfterSeconds = 2f, Follows = SecondHeli, From = new Vector3(-110f, 26f, -30f), Away = new Vector3(-90f, 34f, -90f), FlySeconds = 6f, Message = "A THIRD, RIGHT IN FRONT OF THE DOORS",
        },
    ];

    /// <summary>How far down the deck the player has come before the men who come up the sides, before the second helicopter, and before those who come round behind: one lot and then the next, with something to get behind at each. First guesses.</summary>
    public const float SidesFrom = -90f, SecondFrom = -74f, ThirdFrom = -50f;

    private static DropDef[] Drops =>
    [
        new DropDef(FirstLot, RopesOf(FirstHeli)) { Helicopter = FirstHeli, WarnSeconds = 1.2f },
        new DropDef(SecondLot, RopesOf(SecondHeli)) { Helicopter = SecondHeli, WarnSeconds = 1.2f },
        new DropDef(FirstRush, RopesOf(ThirdHeli)) { Helicopter = ThirdHeli, WarnSeconds = 1.2f },
    ];
}
