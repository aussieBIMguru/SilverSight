using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the first station, the tunnels and the junction. Anything a person could hide behind is solid;
// the rest is only looked at. The ways the patrols walk are left clear. The lost station and Quill's tunnels are
// Subway.Lost.cs.
public static partial class Subway
{
    private static void Solid(LevelBuilder b, string room, string id, float y, float x0, float z0, float x1, float z1, float low, float high, string texture, float metres = 1f) =>
        b.Prop($"{room}.{id}", room, new Vector3(x0, y + low, z0), new Vector3(x1, y + high, z1), texture, metres);

    private static void Show(LevelBuilder b, string room, string id, float y, float x0, float z0, float x1, float z1, float low, float high, string texture, float metres = 1f) =>
        b.Scenery($"{room}.{id}", room, new Vector3(x0, y + low, z0), new Vector3(x1, y + high, z1), texture, metres);

    /// <summary>A square iron or tiled post from floor to ceiling, thick enough to stand behind.</summary>
    private static void Post(LevelBuilder b, string room, float y, float x, float z, float top, string texture = "wall_tiles", float half = 0.32f)
    {
        string id = FormattableString.Invariant($"post.{x:0}.{z:0}");
        Solid(b, room, id, y, x - half, z - half, x + half, z + half, 0f, top - y, texture, 1.5f);
        Show(b, room, id + ".foot", y, x - half - 0.05f, z - half - 0.05f, x + half + 0.05f, z + half + 0.05f, 0f, 0.22f, "marble_dark");
    }

    /// <summary>A slatted bench along X.</summary>
    private static void Bench(LevelBuilder b, string room, string id, float y, float x, float z, float length = 1.8f)
    {
        Solid(b, room, id, y, x, z, x + length, z + 0.5f, 0.36f, 0.44f, "wood_polished", 1.2f);
        Show(b, room, id + ".legs", y, x + 0.1f, z + 0.06f, x + length - 0.1f, z + 0.44f, 0f, 0.36f, "gun_black");
    }

    /// <summary>A table on four legs: a top to be seen under, not a block.</summary>
    private static void Table(LevelBuilder b, string room, string id, float y, float x0, float z0, float x1, float z1, float high = 0.8f, string texture = "wood_polished")
    {
        Solid(b, room, id, y, x0, z0, x1, z1, high - 0.07f, high, texture, 1.4f);
        int leg = 0;
        foreach (float x in (float[])[x0 + 0.06f, x1 - 0.14f])
        {
            foreach (float z in (float[])[z0 + 0.06f, z1 - 0.14f])
            {
                Show(b, room, $"{id}.leg.{leg++}", y, x, z, x + 0.08f, z + 0.08f, 0f, high - 0.07f, texture, 0.8f);
            }
        }
    }

    /// <summary>A wall of sandbags: small bags, and a top course that isn't quite straight.</summary>
    private static void Sacks(LevelBuilder b, string room, string id, float y, float x0, float z0, float x1, float z1, float high)
    {
        Solid(b, room, id, y, x0, z0, x1, z1, 0f, high, "sandbags", 0.7f);
        bool alongX = x1 - x0 > z1 - z0;
        float length = alongX ? x1 - x0 : z1 - z0;
        int bags = (int)(length / 0.62f);
        for (int i = 0; i < bags; i++)
        {
            float from = i * length / bags + 0.05f, to = (i + 1) * length / bags - 0.05f, up = 0.1f + i % 3 * 0.035f;
            Show(b, room, $"{id}.bag.{i}", y, alongX ? x0 + from : x0 + 0.08f, alongX ? z0 + 0.08f : z0 + from, alongX ? x0 + to : x1 - 0.08f, alongX ? z1 - 0.08f : z0 + to, high, high + up, "sandbags", 0.7f);
        }
    }

    /// <summary>A dark hole in a ceiling with its grille hanging, where a rope comes down.</summary>
    private static void Vent(LevelBuilder b, string room, float x, float z, float top, float half = 0.62f)
    {
        string id = FormattableString.Invariant($"{room}.vent.{x:0}");
        b.Scenery(id, room, new Vector3(x - half, top - 0.05f, z - half), new Vector3(x + half, top - 0.01f, z + half), "vent_open", half * 2f);
        b.Scenery(id + ".rim.w", room, new Vector3(x - half - 0.08f, top - 0.16f, z - half - 0.08f), new Vector3(x - half, top, z + half + 0.08f), "gun_steel");
        b.Scenery(id + ".rim.e", room, new Vector3(x + half, top - 0.16f, z - half - 0.08f), new Vector3(x + half + 0.08f, top, z + half + 0.08f), "gun_steel");
        b.Scenery(id + ".rim.n", room, new Vector3(x - half, top - 0.16f, z - half - 0.08f), new Vector3(x + half, top, z - half), "gun_steel");
        b.Scenery(id + ".rim.s", room, new Vector3(x - half, top - 0.16f, z + half), new Vector3(x + half, top, z + half + 0.08f), "gun_steel");
    }

    /// <summary>A pale line along a platform's edge, and a run of name boards and posters on the wall across the rails.</summary>
    private static void Edge(LevelBuilder b, string room, string id, float x0, float x1, float z, bool bedToNorth) =>
        Show(b, room, id, PlatformY, x0, bedToNorth ? z + 0.12f : z - 0.4f, x1, bedToNorth ? z + 0.4f : z - 0.12f, 0f, 0.012f, "cloth_yellow");

    private static void DressFirst(LevelBuilder b)
    {
        const float hall = HallY, y = PlatformY;

        // Under the street: a ladder up to a grille with the night behind it, and what fell through.
        Show(b, Street, "ladder", hall, -3.96f, 24f, -3.8f, 24.8f, 0f, 8.4f, "ladder", 0.8f);
        Show(b, Street, "grille", hall, -3.4f, 22f, 1.4f, 27f, 8.3f, 8.38f, "grating", 1f);
        Show(b, Street, "litter.1", hall, -0.6f, 26.4f, 0.2f, 27f, 0f, 0.02f, "papers_loose");
        // What is in front of anybody who has just come down: the way in, its name over it, and that it is shut.
        Show(b, Street, "name", hall, 1.92f, 24.6f, 1.98f, 27.4f, 2.65f, 3.35f, "sign_first", 2.8f);
        Show(b, Street, "notice", hall, 1.94f, 23.7f, 1.98f, 24.7f, 1.2f, 2.2f, "notice_shut", 1f);
        Show(b, Street, "poster", hall, 1.95f, 21.9f, 1.98f, 23.5f, 1f, 2.6f, "poster_umbrella", 1.6f);
        Show(b, Street, "leaves.1", hall, -2.6f, 24.2f, -0.8f, 25.8f, 0f, 0.015f, "leaves_plane", 1.4f);
        Show(b, Street, "leaves.2", hall, 0f, 27f, 1.2f, 27.9f, 0f, 0.015f, "leaves_plane", 1.4f);
        Show(b, Street, "puddle", hall, -1.4f, 22.6f, 0.4f, 24f, 0f, 0.01f, "puddle", 1.8f);
        Show(b, Street, "pipe", hall, 1.8f, 27.7f, 1.95f, 27.85f, 0f, 8.3f, "iron_green", 1f);
        Solid(b, Street, "bins", hall, 0.2f, 21.1f, 1.8f, 22f, 0f, 0.95f, "iron_green");

        // The ticket hall: a row of windows long boarded, gates standing open, posters nobody has changed.
        Solid(b, TicketHall, "office", hall, 9f, 30.4f, 19f, 32f, 0f, 3.8f, "wall_panelled", 2.4f);
        for (int i = 0; i < 4; i++)
        {
            float x = 9.9f + i * 2.4f;
            Show(b, TicketHall, $"window.{i}", hall, x, 30.34f, x + 1.4f, 30.4f, 1.1f, 2.2f, i == 2 ? "window_dark" : "van_boards", 1.2f);
            Show(b, TicketHall, $"window.sill.{i}", hall, x - 0.1f, 30.18f, x + 1.5f, 30.4f, 1.02f, 1.1f, "marble_dark");
        }

        Show(b, TicketHall, "office.board", hall, 9.4f, 30.3f, 18.6f, 30.4f, 2.7f, 3.3f, "sign_tickets", 2.4f);
        foreach (float z in (float[])[19.4f, 21.4f, 23.4f, 27.6f, 29.4f])
        {
            // The gates: steel boxes at the waist, with a way between each two.
            Solid(b, TicketHall, FormattableString.Invariant($"gate.{z:0}"), hall, 13f, z - 0.2f, 14.4f, z + 0.2f, 0f, 1.05f, "ticket_gate", 1.05f);
        }

        Post(b, TicketHall, hall, 7f, 20f, HallTop);
        Post(b, TicketHall, hall, 7f, 27f, HallTop);
        Post(b, TicketHall, hall, 16f, 27.6f, HallTop);
        Post(b, TicketHall, hall, 22.4f, 26f, HallTop);
        Bench(b, TicketHall, "bench.1", hall, 5.5f, 30.4f);
        Solid(b, TicketHall, "machine.1", hall, 9.6f, 18f, 10.6f, 18.6f, 0f, 1.9f, "ticket_machine", 1.9f);
        Solid(b, TicketHall, "machine.2", hall, 10.9f, 18f, 11.9f, 18.6f, 0f, 1.9f, "ticket_machine", 1.9f);
        // A row of telephone boxes at the head of the escalators, which hides whoever is on them from the far end.
        for (int i = 0; i < 6; i++)
        {
            Solid(b, TicketHall, $"telephone.{i}", hall, 22f, 18.2f + i * 1.1f, 23f, 19.2f + i * 1.1f, 0f, 2.3f, "phone_box", 2.3f);
        }

        Solid(b, TicketHall, "stall", hall, 24.6f, 30.6f, 27f, 32f, 0f, 2.2f, "shop_shut", 2.2f);
        Posters(b, TicketHall, hall, 18.03f, true, [4.6f, 23.6f, 25.3f]);
        Show(b, TicketHall, "map", hall, 2.42f, 20.6f, 2.46f, 22.6f, 0.8f, 2.8f, "subway_map", 2f);

        // The escalators' sides: brushed steel, a black handrail, and lamps gone out between.
        foreach (float x in (float[])[16.9f, 18.96f, 21.02f])
        {
            for (int i = 0; i < StairSteps; i++)
            {
                // A length to each step, so that the top of it runs down as the steps do.
                float z1 = 18f - i * 0.3f, low = HallY - (i + 1) * HallY / StairSteps;
                string step = $"escalator.{i + 1}";
                b.Scenery(FormattableString.Invariant($"{step}.side.{x:0}"), step, new Vector3(x, low, z1 - 0.3f), new Vector3(x + 0.08f, low + 0.9f, z1), "metal_panel", 1.2f);
                b.Scenery(FormattableString.Invariant($"{step}.rail.{x:0}"), step, new Vector3(x - 0.02f, low + 0.9f, z1 - 0.3f), new Vector3(x + 0.1f, low + 0.98f, z1), "rubber_tyre", 1f);
            }
        }

        // The platform.
        Vent(b, First, VentX, 4.2f, FirstTop);
        foreach (float x in (float[])[7f, 14f, 24.6f, 35f])
        {
            Post(b, First, y, x, 2.6f, FirstTop);
        }

        Bench(b, First, "bench.1", y, 9f, 7.4f);
        Bench(b, First, "bench.2", y, 26f, 7.4f);
        Solid(b, First, "kiosk", y, 11.4f, 5.4f, 13.4f, 8f, 0f, 2.4f, "shop_shut", 2.4f);
        Solid(b, First, "chocolate", y, 23.4f, 7.3f, 24.3f, 8f, 0f, 1.9f, "ticket_machine", 1.9f);
        Edge(b, First, "edge", 2f, 38f, 0f, true);
        Posters(b, First, y, 7.97f, false, [5f, 15.1f, 28.6f, 33f], 2);
        Show(b, First, "staff", y, 37.94f, 2f, 37.98f, 3.4f, 1.1f, 2.5f, "notice_staff", 1.4f);
        AcrossTheRails(b, NorthFirst, NorthZ0 + 0.02f, true, 4f, 38f, "sign_first", [13f, 26f]);
        Show(b, Landing, "map", y, 15.02f, 9f, 15.06f, 10.4f, 1f, 2.4f, "subway_map", 1.4f);
    }

    /// <summary>Old posters in frames along a wall that runs along X.</summary>
    private static void Posters(LevelBuilder b, string room, float y, float z, bool facesSouth, float[] xs, int first = 0)
    {
        string[] pictures = ["poster_seaside", "poster_tea", "poster_zoo", "poster_band", "poster_umbrella"];
        for (int i = 0; i < xs.Length; i++)
        {
            float z0 = facesSouth ? z : z - 0.03f, x = xs[i];
            Show(b, room, FormattableString.Invariant($"poster.{x:0}"), y, x, z0, x + 1.6f, z0 + 0.03f, 1f, 2.6f, pictures[(first + i) % pictures.Length], 1.6f);
        }
    }

    /// <summary>What faces a platform from the far side of the rails: tiles, posters, and the station's name.</summary>
    private static void AcrossTheRails(LevelBuilder b, string bed, float z, bool facesSouth, float x0, float x1, string name, float[] names)
    {
        float a = facesSouth ? z - 0.02f : z, c = facesSouth ? z : z + 0.02f;
        for (int i = 0; i < names.Length; i++)
        {
            b.Scenery($"{bed}.name.{i}", bed, new Vector3(names[i], 1.2f, a - (facesSouth ? 0f : 0.03f)), new Vector3(names[i] + 2.8f, 1.9f, c + (facesSouth ? 0.03f : 0f)), name, 2.8f);
        }

        // A course of tiles over the height of the nooks' mouths, for the whole length of the platform.
        b.Scenery($"{bed}.course", bed, new Vector3(x0, BedY + NookHigh + 0.2f, a), new Vector3(x1, BedY + NookHigh + 0.9f, c), "wall_tiles", 1.4f);
    }

    private static void DressTunnels(LevelBuilder b)
    {
        // Iron ribs across the roofs, which is what the lamps of a train run along.
        for (float x = 44f; x < 80f; x += 4f)
        {
            Rib(NorthRun, x, NorthZ0, NorthZ1);
        }

        for (float x = 128f; x < 160f; x += 4f)
        {
            Rib(SouthRun, x, SouthZ0, SouthZ1);
        }

        // The stalled works train: two flat cars and a van, put where nothing can hit them.
        Solid(b, Siding, "van", BedY, 140.4f, 25.7f, 145.4f, 27.5f, 0.5f, 2.7f, "works_car", 2.2f);
        Solid(b, Siding, "van.under", BedY, 140.7f, 25.9f, 145.1f, 27.3f, 0f, 0.5f, "van_under", 1f);
        Solid(b, Siding, "flat", BedY, 145.9f, 25.7f, 150.6f, 27.5f, 0.2f, 0.75f, "crane_steel", 1.2f);
        Solid(b, Siding, "flat.load", BedY, 146.4f, 25.9f, 148.6f, 27.3f, 0.75f, 1.6f, "sandbags", 1.2f);
        b.Crate("siding.crate", Siding, new Vector3(149.2f, BedY + 0.75f, 26f), new Vector3(150.3f, BedY + 1.75f, 27.1f));
        Solid(b, Siding, "drums", BedY, 134.1f, 24.1f, 134.9f, 25.7f, 0f, 0.95f, "drum", 0.95f);
        Bench(b, Siding, "bench", BedY, 153.8f, 28f, 1.6f);
        Show(b, Siding, "notice", BedY, 140f, 28.54f, 141.6f, 28.58f, 1.2f, 2.2f, "notice_board", 1.6f);

        void Rib(string room, float x, float z0, float z1)
        {
            string id = FormattableString.Invariant($"{room}.rib.{x:0}");
            b.Scenery(id, room, new Vector3(x - 0.12f, TunnelTop - 0.22f, z0), new Vector3(x + 0.12f, TunnelTop, z1), "hull_rust", 1f);
        }
    }

    // What comes up on the cabin's board with the signals.
    private static readonly string[] BoardLit = [.. Enumerable.Range(0, 8).Select(i => $"cabin.board.lit.{i}")];

    private static void DressJunction(LevelBuilder b)
    {
        const float y = PlatformY;
        foreach (float x in (float[])[88.6f, 98f, 107.4f, 116.8f])
        {
            Post(b, JunctionNorth, y, x, 1.7f, JunctionTop, "iron_green", 0.26f);
            Post(b, JunctionSouth, y, x, 18.4f, JunctionTop, "iron_green", 0.26f);
        }

        Edge(b, JunctionNorth, "edge", 84f, 122f, NorthZ1, true);
        Edge(b, JunctionSouth, "edge", 84f, 122f, SouthZ0, false);
        AcrossTheRails(b, NorthJunction, NorthZ0 + 0.02f, true, 84f, 122f, "sign_junction", [95f, 107f]);
        AcrossTheRails(b, SouthJunction, SouthZ1 - 0.02f, false, 84f, 122f, "sign_junction", [95f, 107f]);
        Bench(b, JunctionNorth, "bench.1", y, 99f, 5.45f);
        Bench(b, JunctionNorth, "bench.2", y, 113.4f, 5.45f);
        Bench(b, JunctionSouth, "bench.1", y, 95f, 14.05f);
        Solid(b, JunctionNorth, "kiosk", y, 84f, 4f, 85.8f, 6f, 0f, 2.3f, "shop_shut", 2.3f);
        Solid(b, JunctionNorth, "trolley", y, 109.4f, 4.7f, 111.4f, 5.8f, 0.12f, 1.15f, "luggage", 1f);
        Solid(b, JunctionSouth, "crates", y, 108f, 14f, 110f, 15.2f, 0f, 1.2f, "crate_stencil", 1.2f);
        Solid(b, JunctionSouth, "cabinet", y, 113f, 14f, 114.6f, 14.6f, 0f, 1.9f, "iron_green", 1.9f);
        Posters(b, JunctionNorth, y, 5.97f, false, [89f, 104.6f, 118f], 1);
        Posters(b, JunctionSouth, y, 14.03f, true, [89f, 91.4f, 105.4f], 3);
        Show(b, JunctionSouth, "staff", y, 121.94f, 16.2f, 121.98f, 17.6f, 1.1f, 2.5f, "notice_staff", 1.4f);

        // The south side is the older one: a brown band along its wall, and a clock that stopped with the trains that stopped here.
        Show(b, JunctionSouth, "band.w", y, 84f, 14.01f, 98.6f, 14.04f, 2.75f, 3.05f, "wood_dark", 1.2f);
        Show(b, JunctionSouth, "band.e", y, 107.2f, 14.01f, 122f, 14.04f, 2.75f, 3.05f, "wood_dark", 1.2f);
        Show(b, JunctionSouth, "clock", y, 110.8f, 14.02f, 111.8f, 14.1f, 3.2f, 4.2f, "wall_clock", 1f);

        // The mess: a table with a hand of cards on it, lockers, a stove, and a bench for whoever has been told to sit.
        Table(b, MessRoom, "table", y, 91.6f, 9.4f, 94f, 10.8f, 0.78f);
        for (int i = 0; i < 3; i++)
        {
            Show(b, MessRoom, $"mug.{i}", y, 91.9f + i * 0.8f, 9.55f + i % 2 * 0.9f, 92f + i * 0.8f, 9.65f + i % 2 * 0.9f, 0.78f, 0.9f, i == 1 ? "cloth_red" : "cloth_white");
        }

        Show(b, MessRoom, "table.cards", y, 92.4f, 9.8f, 93f, 10.3f, 0.78f, 0.8f, "papers_loose", 0.6f);
        Solid(b, MessRoom, "lockers", y, 88f, 10.6f, 88.5f, 13.4f, 0f, 1.95f, "lockers", 1.95f);
        Solid(b, MessRoom, "stove", y, 96.4f, 6.5f, 97.5f, 7.4f, 0f, 0.92f, "range_front", 0.92f);
        Show(b, MessRoom, "stove.kettle", y, 96.7f, 6.7f, 97f, 7f, 0.92f, 1.16f, "gun_steel");
        Bench(b, MessRoom, "bench", y, 92.5f, 12.9f);

        // The room with the map: theirs is spread on the table, and the railway's own hangs on the wall behind it.
        Table(b, MapRoom, "table", y, 101.6f, 8.8f, 104.4f, 10.2f, 0.86f);
        Show(b, MapRoom, "table.map", y, 101.8f, 8.9f, 104.2f, 10.1f, 0.86f, 0.87f, "plans_map", 1.4f);
        Show(b, MapRoom, "wall.map", y, 102f, 6.42f, 103.8f, 6.46f, 0.9f, 2.7f, "subway_map", 1.8f);
        Solid(b, MapRoom, "cabinet", y, 98f, 6.4f, 98.6f, 8.6f, 0f, 1.4f, "filing_cabinet", 1.4f);
        Solid(b, MapRoom, "desk", y, 106.6f, 11.6f, 108f, 13.4f, 0f, 0.78f, "wood_polished", 1.4f);
        Show(b, MapRoom, "desk.radio", y, 106.9f, 12.2f, 107.6f, 12.9f, 0.78f, 1.1f, "tape_drive", 0.7f);

        // The cabin: a long frame of levers under each window, and a board of the lines with its lamps out.
        Solid(b, SignalCabin, "frame", CabinY, 101f, 6.5f, 106f, 7.1f, 0f, 0.5f, "iron_green", 1f);
        for (int i = 0; i < 14; i++)
        {
            // Real levers, a few of them pulled, with a bright handle to each.
            float x = 101.2f + i * 0.34f, z = i % 5 == 2 ? 6.95f : 6.7f;
            Show(b, SignalCabin, $"lever.{i}", CabinY, x, z, x + 0.05f, z + 0.05f, 0.5f, 1.02f, "gun_steel");
            Show(b, SignalCabin, $"lever.{i}.grip", CabinY, x - 0.01f, z - 0.01f, x + 0.06f, z + 0.06f, 1.02f, 1.2f, i % 4 == 1 ? "cloth_red" : i % 4 == 3 ? "cloth_sky" : "cloth_white");
        }

        Show(b, SignalCabin, "switch", CabinY, 98f, 9.4f, 98.05f, 10.6f, 0.8f, 2f, "lift_panel", 1.2f);
        Solid(b, SignalCabin, "desk", CabinY, 98.1f, 12.6f, 100f, 13.5f, 0f, 0.78f, "wood_polished", 1.4f);

        // The board of the lines over the switch, dead until the switch is thrown.
        b.Staged("cabin.board.dark", SignalCabin, new Vector3(98.02f, CabinY + 1.95f, 8.6f), new Vector3(98.05f, CabinY + 2.65f, 11.4f), "monitors_dark", 0.7f);
        b.Staged(BoardLit[0], SignalCabin, new Vector3(98.02f, CabinY + 1.95f, 8.6f), new Vector3(98.05f, CabinY + 2.65f, 11.4f), "monitors", 0.7f);
        for (int i = 1; i < BoardLit.Length; i++)
        {
            // The two lines, and a lamp on them for each stop.
            float up = CabinY + (i % 2 == 0 ? 2.42f : 2.12f), z = 8.6f + i * 0.34f;
            b.Staged(BoardLit[i], SignalCabin, new Vector3(98.05f, up, z), new Vector3(98.08f, up + 0.1f, z + 0.2f), i % 3 == 0 ? "lamp_red_glow" : "lamp_green_glow", 0.2f);
        }

        b.Staged("cabin.switch.lit", SignalCabin, new Vector3(98.05f, CabinY + 1.6f, 9.8f), new Vector3(98.09f, CabinY + 1.8f, 10.2f), "lamp_green_glow", 0.2f);
    }
}
