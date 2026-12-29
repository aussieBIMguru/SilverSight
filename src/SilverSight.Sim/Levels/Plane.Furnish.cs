using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the rest of the plane: freight to go round in the hold, wiring in the small rooms, one cabin that somebody lives in,
// and a flight deck that is all there but for the crew. The three bays are in Plane.Cabin.cs.
public static partial class Plane
{
    private static readonly Vector3 HoldLight = new(0.62f, 0.66f, 0.72f), RedLight = new(0.85f, 0.16f, 0.1f), CabinLight = new(0.72f, 0.66f, 0.56f), LampLight = new(0.95f, 0.66f, 0.34f), DawnLight = new(0.75f, 0.42f, 0.32f);

    private static void FurnishBelow(LevelBuilder b)
    {
        // The ramp, as it was run up: seats of red web down both sides, and the doors it came in by.
        new Fitter(b, Ramp).Hang(Wall.West, 0f, 5f, 0f, 2.7f, "hull_plate", 2.4f, 0.1f).Show(0.1f, -2.4f, 0.5f, 2.4f, 0f, 0.03f, "hazard_stripes", 0.8f).Show(0f, -0.4f, 0.14f, 0.4f, 1.3f, 2.1f, "symbol_meridian", 0.8f)
            .Show(1.6f, -2.6f, 7.4f, -2.2f, 0.42f, 0.5f, "cloth_red", 0.8f).Show(1.6f, 2.2f, 7.4f, 2.6f, 0.42f, 0.5f, "cloth_red", 0.8f).Show(1.6f, -2.6f, 7.4f, -2.56f, 0.5f, 1.3f, "cloth_red", 0.8f).Show(1.6f, 2.56f, 7.4f, 2.6f, 0.5f, 1.3f, "cloth_red", 0.8f)
            .Solid(5.6f, -1.5f, 7.6f, -0.3f, 1.1f, "cargo_case", 1.4f).Solid(3f, 0.7f, 4.4f, 1.9f, 0.9f, "crate_stencil", 1.1f);

        // The rear hold: five lots of freight, with lanes between them.
        new Fitter(b, HoldAft).Pallet(11.5f, -3f, 14f, -0.6f, 1.9f, "cargo_case", true).Pallet(11.5f, 1f, 14f, 3.2f, 1.9f, "crate_stencil", true)
            .Pallet(16.1f, -4.3f, 19f, -2.2f, 2.1f, "crate_metal").Pallet(16.1f, -0.6f, 19.4f, 1.5f, 1.8f, "cargo_case", true).Pallet(17f, 3f, 19.5f, 4.3f, 1.5f, "crate_stencil")
            .Solid(21.7f, -2.7f, 22.8f, -1.5f, 1.2f, "cargo_case", 1.2f).Solid(21.9f, 1f, 22.9f, 2f, 1.1f, "crate_metal", 1f)
            .Show(9.2f, -0.04f, 23.8f, 0.04f, 0f, 0.015f, "metal_panel", 1f).Hang(Wall.East, -3.2f, 1.6f, 0.9f, 2.1f, "notice_no_entry", 1.6f).Hang(Wall.North, 14.8f, 1.2f, 1.2f, 2.4f, "symbol_meridian")
            .Hang(Wall.North, 21f, 3f, 0.42f, 0.5f, "cloth_red", 0.8f, 0.4f).Hang(Wall.South, 11.4f, 3f, 0.42f, 0.5f, "cloth_red", 0.8f, 0.4f)
            .Hang(Wall.North, 16.5f, 14.6f, 2.75f, 3f, "pipes", 1f, 0.2f).Hang(Wall.South, 16.5f, 14.6f, 2.75f, 3f, "pipes", 1f, 0.2f);

        // The small rooms: racks, looms of wire, and a box each with its lid shut.
        Racks(new Fitter(b, RelayAft), 25f, 28.6f, 1.34f, 1.7f);
        Racks(new Fitter(b, RelayFore), 45f, 48.4f, -1.86f, -1.44f);
        new Fitter(b, Avionics).Solid(50.4f, -4.35f, 51.9f, -3.7f, 1.95f, "avionics", 1f).Solid(52.4f, -4.35f, 54.6f, -3.7f, 1.95f, "avionics", 1f).Solid(51.6f, -1.6f, 53.6f, -0.9f, 1.95f, "avionics", 1f).Hang(Wall.South, 52.6f, 5.6f, 2.2f, 2.5f, "pipes", 0.8f, 0.2f)
            .Show(51.2f, -3.72f, 51.24f, -3.66f, 2f, 2.5f, "gun_black", 0.4f).Hang(Wall.North, 52.6f, 6f, 2.2f, 2.6f, "pipes", 0.8f, 0.24f);
        JunctionBox(b, RelayAft, Boxes[0], alongX: true);
        JunctionBox(b, RelayFore, Boxes[1], alongX: true);
        JunctionBox(b, Avionics, Boxes[2], alongX: false);
        new Fitter(b, Waist).Hang(Wall.South, 26.6f, 4.4f, 0f, 2.2f, "locker_row", 2.2f, 0.3f).Hang(Wall.North, 26.6f, 1.4f, 1f, 1.9f, "fire_point", 1.4f, 0.1f);

        // The forward hold, with the cold end of it along the north side.
        Fitter fore = new(b, HoldFore);
        fore.Pallet(31.8f, -1.5f, 33.9f, 1.2f, 1.9f, "cargo_case", true).Pallet(32.6f, 3.2f, 35.4f, 4.3f, 1.4f, "crate_metal").Pallet(36.3f, 0.4f, 39.1f, 2.3f, 1.8f, "crate_stencil", true)

            // Between the lane along the cold cases and whoever is at the forward end: the way to the second small room is behind it.
            .Pallet(41.2f, -2.1f, 44f, -1.1f, 1.9f, "cargo_case", true)
            .Pallet(29.4f, -4.3f, 32f, -3.2f, 1.5f, "crate_metal")

            // Something to be behind while you look into the case that is open.
            .Solid(38.6f, -1.95f, 39.5f, -0.5f, 1.55f, "crate_metal", 1f).Solid(35.75f, -2.9f, 36.35f, -0.9f, 1.55f, "crate_stencil", 1f).Hang(Wall.North, 36.6f, 14f, 2.75f, 3f, "pipes", 1f, 0.2f).Hang(Wall.South, 36.6f, 14f, 2.75f, 3f, "pipes", 1f, 0.2f);
        ColdCases(fore);
        new Fitter(b, StairFoot).Hang(Wall.South, 46.4f, 2f, 0f, 2f, "locker_row", 2f, 0.4f).Hang(Wall.North, 46.6f, 1.2f, 1f, 1.8f, "fire_point", 1.2f, 0.1f).Hang(Wall.East, 1.5f, 0.6f, 1f, 1.6f, "notice_no_entry", 0.6f).Show(48.96f, 2.6f, 49f, 3.8f, 2.16f, 2.36f, "lamp_red_glow", 0.8f);
    }

    /// <summary>Two racks of boxes with lights on along one wall, and a loom of wire over them.</summary>
    private static void Racks(Fitter fit, float x0, float x1, float z0, float z1)
    {
        float middle = (x0 + x1) / 2f;
        fit.Solid(x0, z0, middle - 0.1f, z1, 1.95f, "avionics", 1f).Solid(middle + 0.1f, z0, x1, z1, 1.95f, "avionics", 1f).Show(x0, z0, x1, z1, 2.25f, 2.5f, "pipes", 0.8f);
    }

    /// <summary>A junction box, on the wall it is worked from: a case with wires out of the top, a lamp, and a stencil under it.</summary>
    private static void JunctionBox(LevelBuilder b, string room, string box, bool alongX)
    {
        Vector3 at = box == Boxes[0] ? new Vector3(26.7f, 1.25f, Half - 0.12f) : box == Boxes[1] ? new Vector3(46.7f, 1.25f, -Half + 0.12f) : new Vector3(55.88f, 1.25f, -2.6f);
        Vector3 half = alongX ? new Vector3(0.36f, 0.36f, 0.12f) : new Vector3(0.12f, 0.36f, 0.36f), wire = alongX ? new Vector3(0.05f, 0f, 0.06f) : new Vector3(0.06f, 0f, 0.05f);
        b.Scenery($"{box}.case", room, at - half, at + half, "junction_box", 0.72f);
        for (int i = -1; i <= 1; i++)
        {
            Vector3 along = alongX ? new Vector3(i * 0.2f, 0f, 0f) : new Vector3(0f, 0f, i * 0.2f);
            b.Scenery($"{box}.wire.{i + 2}", room, at + along - wire + new Vector3(0f, 0.36f, 0f), at + along + wire + new Vector3(0f, 1.4f, 0f), i == 0 ? "cloth_red" : "gun_black", 0.4f);
        }
    }

    /// <summary>Three cold cases, and the lid of one of them off: a steel bottle in white foam, with frost on it. Nobody says what it is.</summary>
    private static void ColdCases(Fitter fit)
    {
        for (int i = 0; i < 3; i++)
        {
            float x = 36.6f + i * 1.5f - 0.0f;
            bool open = i == 0;
            fit.Solid(x, -4.3f, x + 1.3f, -2.95f, 0.8f, "cold_case", 1.35f);
            if (!open)
            {
                fit.Show(x + 0.02f, -4.28f, x + 1.28f, -2.97f, 0.8f, 0.92f, "cold_case", 1.35f).Show(x + 0.5f, -2.96f, x + 0.8f, -2.93f, 0.62f, 0.74f, "lamp_blue_glow", 0.3f);
                continue;
            }

            // The lid leans on the wall behind. In it, foam with three places, and one bottle standing proud of the others.
            fit.Show(x + 0.04f, -4.36f, x + 1.26f, -4.28f, 0.8f, 2f, "cold_case", 1.35f).Show(x + 0.08f, -4.24f, x + 1.22f, -3.01f, 0.8f, 0.84f, "cloth_white", 0.8f)
                .Show(x + 0.55f, -3.5f, x + 0.85f, -3.2f, 0.84f, 1.22f, "canister", 0.38f).Show(x + 0.62f, -3.43f, x + 0.78f, -3.27f, 1.22f, 1.3f, "gun_steel", 0.3f)
                .Show(x + 0.16f, -3.5f, x + 0.44f, -3.2f, 0.84f, 0.9f, "gun_steel", 0.3f).Show(x + 0.92f, -3.5f, x + 1.18f, -3.2f, 0.84f, 0.9f, "gun_steel", 0.3f).Show(x + 0.5f, -2.96f, x + 0.8f, -2.93f, 0.62f, 0.74f, "lamp_blue_glow", 0.3f);
        }

        fit.Show(36.4f, -2.9f, 41.2f, -2.82f, 0f, 0.015f, "hazard_stripes", 0.8f).Hang(Wall.North, 40.4f, 1.1f, 1.3f, 2.4f, "symbol_meridian");
    }

    private static void FurnishAbove(LevelBuilder b)
    {
        // The head of the stair.
        new Fitter(b, Landing).Hang(Wall.North, 58f, 5.4f, 0f, 2.2f, "locker_row", 2.2f, 0.45f).Hang(Wall.South, 57.6f, 2f, 1f, 2.2f, "notice_board", 2f).Solid(56f, -0.7f, 58.8f, 0.5f, 0.95f, "cargo_case", 1.2f)
            .Hang(Wall.East, 0f, 1.4f, 0.8f, 2.2f, "symbol_meridian").Show(54.1f, 1.95f, 54.16f, 4.4f, 0f, 0.02f, "hazard_stripes", 0.6f);
        new Fitter(b, Crew).Hang(Wall.North, 51f, 0.56f, 0.98f, 1.54f, "cabin_window_glow", 0.56f, 0.03f).Solid(50.4f, 0.8f, 53f, 1.65f, 0.92f, "metal_panel", 1f).Show(50.8f, 1f, 51.2f, 1.4f, 0.92f, 1.24f, "brass", 0.5f).Show(51.6f, 1.05f, 52.6f, 1.45f, 0.92f, 1f, "cloth_white", 0.5f)
            .Hang(Wall.West, 0.2f, 1.2f, 0.9f, 2.1f, "duty_board", 1.2f).Hang(Wall.South, 51.7f, 2.4f, 1.5f, 2.2f, "cabin_locker", 1.1f, 0.35f).Solid(52.4f, -2.2f, 53.2f, -1.4f, 0.74f, "wood_polished", 0.9f).Solid(51.5f, -2.05f, 51.95f, -1.6f, 0.45f, "seat_blue", 0.6f);
        foreach (string passage in (string[])[PassPort, PassStarboard])
        {
            Fitter pass = new(b, passage);
            Wall hull = passage == PassPort ? Wall.North : Wall.South, inner = passage == PassPort ? Wall.South : Wall.North;
            for (float x = 37.4f; x < 47.4f; x += 1.9f)
            {
                pass.Hang(hull, x, 0.42f, 0.98f, 1.54f, "cabin_window_glow", 0.56f, 0.03f);
            }

            pass.Hang(inner, 38.6f, 1.6f, 1f, 2f, "painting_landscape", 1.6f).Hang(inner, 46f, 1.4f, 1f, 2f, "map_routes", 1.4f);
        }

        // Where his men sleep: four bunks, two high, and a table with a game left on it.
        Fitter bunks = new(b, Bunks);
        foreach (float z in (float[])[-1.7f, 0.9f])
        {
            bunks.Solid(28.05f, z, 30.05f, z + 0.85f, 0.5f, "cloth_olive", 0.8f).Show(28.13f, z + 0.02f, 29.97f, z + 0.83f, 1.35f, 1.5f, "cloth_olive", 0.8f).Show(28.05f, z, 28.12f, z + 0.85f, 0.5f, 1.9f, "metal_panel").Show(29.98f, z, 30.05f, z + 0.85f, 0.5f, 1.9f, "metal_panel").Show(28.15f, z + 0.1f, 28.5f, z + 0.75f, 0.5f, 0.6f, "cloth_white", 0.5f);
        }

        bunks.Hang(Wall.North, 30f, 2.6f, 0f, 2f, "locker_row", 2f, 0.4f).Hang(Wall.South, 30f, 2.6f, 0f, 2f, "locker_row", 2f, 0.4f).Solid(32.2f, -0.9f, 33.2f, 0.1f, 0.74f, "wood_polished", 0.9f).Show(32.5f, -0.6f, 32.9f, -0.2f, 0.74f, 0.76f, "cloth_white", 0.3f);

        FurnishCabin(b);

        // The galley and the service bay: a block down the middle of each, with a way round either side.
        new Fitter(b, Galley).Solid(81.4f, -1.2f, 82f, 1.2f, 2f, "galley_front", 1f).Solid(83.2f, -1.2f, 83.9f, 1.2f, 1f, "galley_front", 1f).Solid(81.8f, 3.35f, 83.6f, 4.35f, 0.95f, "galley_front", 1f).Solid(81.8f, -4.35f, 83.6f, -3.35f, 0.95f, "galley_front", 1f).Show(83.3f, -0.9f, 83.8f, -0.4f, 1f, 1.34f, "brass", 0.5f)
            .Show(83.3f, 0.1f, 83.8f, 0.8f, 1f, 1.12f, "cloth_white", 0.4f).Hang(Wall.South, 82.7f, 2.4f, 1.5f, 2.2f, "cabin_locker", 1.1f, 0.4f).Hang(Wall.North, 82.7f, 2.4f, 1.5f, 2.2f, "cabin_locker", 1.1f, 0.4f);
        new Fitter(b, Service).Solid(103.6f, -1.2f, 105.2f, 0.4f, 2.3f, "metal_panel", 1f).Show(103.9f, 0.4f, 104.9f, 0.5f, 0.85f, 1.75f, "door_controls_glow", 1f).Solid(103.4f, -4.35f, 105.4f, -3.4f, 0.95f, "galley_front", 1f).Hang(Wall.South, 104.4f, 2.4f, 0f, 2.1f, "locker_row", 2.1f, 0.4f)
            .Hang(Wall.East, 0f, 1.2f, 0.9f, 2f, "notice_side_door", 1.2f).Hang(Wall.West, 0f, 1.2f, 0.9f, 1.8f, "fire_point", 1.2f, 0.1f);
        new Fitter(b, Vestibule).Hang(Wall.North, 128.1f, 2.6f, 0f, 2.1f, "avionics", 1f, 0.45f).Hang(Wall.South, 128.1f, 2.6f, 0f, 2.1f, "locker_row", 2.1f, 0.45f).Hang(Wall.East, 1.6f, 0.9f, 1f, 1.9f, "notice_no_entry", 0.9f);
        FurnishDeck(b);
    }

    /// <summary>The cabin at the tail: panelling, a red carpet, a desk as big as a boat, and nothing on it out of line.</summary>
    private static void FurnishCabin(LevelBuilder b)
    {
        new Fitter(b, Cabin).Solid(38.3f, -1.3f, 39.4f, 1.3f, 0.82f, "wood_polished", 1.1f).Show(38.25f, -1.35f, 39.45f, 1.35f, 0.82f, 0.87f, "desk_green", 1.2f)

            // The computer, a lamp, papers squared up with the edge, and his chair.
            .Show(38.6f, -0.35f, 39.05f, 0.35f, 0.87f, 1.28f, "gun_steel", 0.6f).Show(38.56f, -0.29f, 38.6f, 0.29f, 0.93f, 1.24f, "terminal_glow", 0.58f).Show(38.85f, 0.75f, 39.1f, 1f, 0.87f, 0.92f, "brass", 0.3f).Show(38.94f, 0.84f, 39f, 0.9f, 0.92f, 1.2f, "brass", 0.3f).Show(38.8f, 0.66f, 39.14f, 1.1f, 1.2f, 1.36f, "cloth_green", 0.4f)
            .Show(38.5f, -1.1f, 38.9f, -0.7f, 0.87f, 0.9f, "cloth_white", 0.4f).Solid(37f, -0.32f, 37.6f, 0.32f, 0.5f, "seat_red", 0.7f).Show(36.95f, -0.34f, 37.1f, 0.34f, 0.5f, 1.35f, "seat_red", 0.7f)

            // Behind it: books, a chart of where it all is, and the mark. A cabinet with a drawer not quite shut.
            .Hang(Wall.West, -1.75f, 1.6f, 0f, 2.2f, "bookshelf", 1.1f, 0.35f).Hang(Wall.West, 0f, 1.7f, 1f, 2.25f, "map_routes", 1.7f, 0.06f).Solid(36.02f, 1.5f, 37.4f, 2.66f, 0.9f, "wood_polished", 0.9f)
            .Hang(Wall.North, 39.6f, 1.3f, 0.95f, 2.1f, "painting_portrait", 1.3f, 0.07f).Hang(Wall.South, 39.6f, 1.6f, 1f, 2.1f, "painting_still", 1.6f, 0.07f).Hang(Wall.North, 45f, 1.8f, 1f, 2.1f, "painting_landscape", 1.8f, 0.07f).Hang(Wall.East, 0f, 1.3f, 0.8f, 2.1f, "symbol_meridian", 1.3f, 0.06f)

            // To sit and be given a drink: a sofa, two low chairs, a table and a decanter; and a globe.
            .Solid(47f, -1.1f, 47.95f, 1.1f, 0.46f, "seat_red", 0.9f).Show(47.7f, -1.1f, 47.95f, 1.1f, 0.46f, 0.95f, "seat_red", 0.9f).Solid(45f, -0.45f, 45.9f, 0.45f, 0.42f, "wood_polished", 0.8f).Show(45.3f, -0.1f, 45.48f, 0.08f, 0.42f, 0.7f, "glass_amber", 0.3f)
            .Show(36.2f, 1.62f, 36.3f, 1.72f, 0.9f, 1.2f, "glass_amber", 0.3f).Show(36.42f, 1.66f, 36.54f, 1.78f, 0.9f, 1.14f, "cloth_green", 0.3f).Show(36.22f, 1.9f, 36.32f, 2f, 0.9f, 1.24f, "glass_amber", 0.3f)
            .Solid(46.2f, -2.66f, 47.6f, -1.85f, 0.78f, "wood_polished", 0.9f).Solid(46.9f, 1.9f, 47.6f, 2.6f, 0.75f, "wood_polished", 0.7f).Show(47.02f, 2.02f, 47.48f, 2.48f, 0.75f, 1.21f, "globe", 0.46f)
            .Show(40.6f, -1.5f, 44.8f, 1.5f, 0f, 0.012f, "rug", 3f);
    }

    /// <summary>The flight deck: two seats, two sticks that move by themselves, and nobody.</summary>
    private static void FurnishDeck(LevelBuilder b)
    {
        Fitter deck = new(b, FlightDeck);

        // Plain grey, with the instruments set into it: one panel to each pilot, the engines' between them, levers under that, switches overhead.
        deck.Solid(134.9f, -2.3f, 135.95f, 2.3f, 1.03f, "cockpit_shell", 1f).Show(134.76f, -2.3f, 134.9f, 2.3f, 1.0f, 1.06f, "gun_black", 0.6f).Show(134.87f, -0.38f, 134.9f, 0.38f, 0.23f, 0.99f, "cockpit_engines_glow", 0.76f)
            .Solid(134.2f, -0.35f, 134.87f, 0.35f, 0.6f, "cockpit_shell", 0.7f).Show(134.24f, -0.3f, 134.84f, 0.3f, 0.6f, 0.62f, "cockpit_levers_glow", 0.6f)
            .Show(133f, -2.3f, 135.9f, 2.3f, 2.3f, 2.5f, "cockpit_shell", 1f).Show(133.6f, -0.6f, 134.8f, 0.6f, 2.27f, 2.3f, "cockpit_switches_glow", 1.2f)
            .Hang(Wall.North, 132f, 2.4f, 0f, 2f, "avionics", 1f, 0.4f).Hang(Wall.South, 132f, 2.4f, 0.8f, 2f, "avionics", 1f, 0.3f);
        foreach (float z in (float[])[-1.15f, 1.15f])
        {
            deck.Show(134.87f, z - 0.38f, 134.9f, z + 0.38f, 0.23f, 0.99f, "cockpit_flight_glow", 0.76f);
            deck.Solid(133.3f, z - 0.34f, 133.95f, z + 0.34f, 0.5f, "seat_blue", 0.7f).Show(133.2f, z - 0.34f, 133.34f, z + 0.34f, 0.5f, 1.3f, "seat_blue", 0.7f)


                // The wheel is low and slim: it must not hide the horizon behind it.
                .Show(134.57f, z - 0.03f, 134.63f, z + 0.03f, 0f, 0.5f, "gun_steel", 0.3f).Show(134.55f, z - 0.17f, 134.61f, z + 0.17f, 0.46f, 0.51f, "gun_black", 0.4f)
                .Show(134.55f, z - 0.2f, 134.61f, z - 0.15f, 0.46f, 0.62f, "gun_black", 0.4f).Show(134.55f, z + 0.15f, 134.61f, z + 0.2f, 0.46f, 0.62f, "gun_black", 0.4f);
        }
    }

    private static void BuildLights(LevelBuilder b)
    {
        const string white = "lamp_white_glow", red = "lamp_red_glow";
        Fitter In(string room) => new(b, room, "light");
        In(Ramp).Strips(RedLight, 6.5f, 0.4f, red, (4f, 0f));
        // Dim, but never so dim that a man in black can't be made out against the freight: the hold is crossed by watching them.
        In(HoldAft).Strips(HoldLight * 1.4f, 8.5f, 0.5f, white, (12.7f, -0.1f), (22.4f, 0.2f)).Strips(RedLight * 0.8f, 5.5f, 0.5f, red, (17.6f, 2.4f), (17.6f, -1.4f));
        In(Waist).Strips(RedLight * 0.9f, 4.5f, 0.4f, red, (26.6f, -0.2f));
        In(RelayAft).Strips(HoldLight, 4.5f, 0.4f, white, (26.6f, 3f));
        In(HoldFore).Strips(HoldLight * 1.4f, 8.5f, 0.5f, white, (35f, 1.6f), (41.8f, 1.6f)).Strips(RedLight * 0.8f, 5.5f, 0.5f, red, (31f, -2.4f), (42f, -3f));
        b.BareLamp("cold.light", HoldFore, new Vector3(37.3f, 1.8f, -3f), new Vector3(0.35f, 0.62f, 0.85f), 3.4f);
        In(RelayFore).Strips(HoldLight, 4.5f, 0.4f, white, (46.6f, -3f));
        In(StairFoot).Strips(HoldLight * 0.9f, 5f, 0.4f, white, (46.6f, 1.6f));
        In(Avionics).Strips(HoldLight, 5f, 0.4f, white, (52.6f, -2.5f));
        b.BareLamp("stair.light", "stair.8", new Vector3(51.6f, UpperTop - 0.4f, 3.2f), CabinLight * 1.3f, 7.5f);

        In(Landing).Strips(CabinLight, 6.5f, 0.4f, white, (57.4f, -2.4f), (57.4f, 2.4f));
        In(Crew).Strips(CabinLight, 6f, 0.4f, white, (51.2f, -1.6f));
        In(PassPort).Strips(CabinLight * 0.8f, 5f, 0.4f, white, (39f, -3.7f), (45f, -3.7f));
        In(PassStarboard).Strips(CabinLight * 0.8f, 5f, 0.4f, white, (39f, 3.7f), (45f, 3.7f));
        In(Bunks).Strips(CabinLight * 0.7f, 6.5f, 0.4f, white, (32f, 0f));
        b.BareLamp("cabin.desk", Cabin, new Vector3(38.9f, UpperY + 1.6f, 0.7f), LampLight, 5f);
        b.BareLamp("cabin.sofa", Cabin, new Vector3(46f, UpperY + 1.7f, 0f), LampLight * 0.9f, 5f);
        b.BareLamp("cabin.middle", Cabin, new Vector3(42.4f, UpperTop - 0.4f, 0f), LampLight * 0.7f, 5.5f);
        In(BayOne).Strips(CabinLight, 7.5f, 0.5f, white, (65.6f, -Aisle), (65.6f, Aisle), (71f, 0f), (76.4f, -Aisle), (76.4f, Aisle));
        In(Galley).Strips(HoldLight, 6f, 0.4f, white, (82.6f, -Aisle), (82.6f, Aisle));
        In(BayTwo).Strips(LampLight * 0.85f, 7.5f, 0.5f, "lamp_glow", (88.6f, -Aisle), (88.6f, Aisle), (93.6f, 0f), (98.8f, -Aisle), (98.8f, Aisle));
        In(Service).Strips(HoldLight, 6f, 0.4f, white, (104.4f, -Aisle), (104.4f, Aisle));
        In(BayThree).Strips(CabinLight * 0.9f, 7.5f, 0.5f, white, (109.8f, -Aisle), (109.8f, Aisle), (119.8f, 0f), (124f, 0f)).Strips(RedLight, 6.5f, 0.5f, red, (114.5f, 1.6f));
        In(Vestibule).Strips(HoldLight * 0.8f, 5f, 0.4f, white, (128.1f, 0f));
        b.BareLamp("deck.dawn", FlightDeck, new Vector3(135f, UpperY + 1.8f, 0f), DawnLight, 6f);
        b.BareLamp("deck.panel", FlightDeck, new Vector3(134f, UpperY + 1.2f, 0f), new Vector3(0.25f, 0.6f, 0.45f), 3f);
    }
}
