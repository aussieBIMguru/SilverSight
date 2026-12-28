using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the rooms round the hall. Anything a person could hide behind is solid; the rest is only looked
// at. The ways the patrols walk are left clear.
public static partial class Chambers
{
    // Plain cloth in the colours the game has: rows of flags, and no country's in particular.
    private static readonly string[] FlagCloths = ["cloth_red", "cloth_sky", "cloth_green", "cloth_yellow", "cloth_white", "cloth_blue", "cloth_orange", "cloth_teal", "cloth_berry"];

    private static void Solid(LevelBuilder b, string room, string id, float y, float x0, float z0, float x1, float z1, float low, float high, string texture, float metres = 1f) =>
        b.Prop($"{room}.{id}", room, new Vector3(x0, y + low, z0), new Vector3(x1, y + high, z1), texture, metres);

    private static void Show(LevelBuilder b, string room, string id, float y, float x0, float z0, float x1, float z1, float low, float high, string texture, float metres = 1f) =>
        b.Scenery($"{room}.{id}", room, new Vector3(x0, y + low, z0), new Vector3(x1, y + high, z1), texture, metres);

    private static void DressGround(LevelBuilder b)
    {
        const float y = GroundY;

        // A caterer's lorry, backed up to the dock.
        Solid(b, Street, "lorry.box", y, -61.6f, 29f, -59.2f, 34.6f, 0.7f, 3f, "van_side", 3f);
        Solid(b, Street, "lorry.under", y, -61.4f, 27.2f, -59.4f, 34.4f, 0.3f, 0.7f, "gun_black");
        Solid(b, Street, "lorry.cab", y, -61.5f, 27f, -59.3f, 28.8f, 0.7f, 2.3f, "van_cab", 2.2f);
        foreach ((float x, float z) in (ReadOnlySpan<(float, float)>)[(-61.4f, 28f), (-59.7f, 28f), (-61.4f, 33f), (-59.7f, 33f)])
        {
            Show(b, Street, $"lorry.wheel.{x:0.0}.{z:0}", y, x, z - 0.4f, x + 0.3f, z + 0.4f, 0f, 0.8f, "car_wheel", 0.8f);
        }

        b.Crate("dock.crate.1", Dock, new Vector3(-49.6f, y, 27f), new Vector3(-48.2f, y + 1.3f, 28.4f));
        b.Crate("dock.crate.2", Dock, new Vector3(-49.5f, y, 28.8f), new Vector3(-48.3f, y + 1.1f, 30f));
        b.Crate("dock.crate.3", Dock, new Vector3(-46f, y, 40.4f), new Vector3(-44.6f, y + 1.3f, 41.7f));
        Solid(b, Dock, "sacks", y, -44.2f, 40.7f, -42.4f, 41.8f, 0f, 0.8f, "sandbags", 1.2f);

        // The kitchens: ranges and their hoods down one wall, a steel table with its pans, and shelves of stores.
        Solid(b, Kitchen, "ranges", y, -41f, 33f, -40.3f, 41f, 0f, 0.92f, "range_front", 0.92f);
        Show(b, Kitchen, "hood", y, -41f, 33f, -40f, 41f, 2.2f, 2.8f, "metal_panel", 1.4f);
        Solid(b, Kitchen, "table", y, -38.2f, 32f, -37.2f, 37f, 0f, 0.9f, "metal_panel", 1.2f);
        for (int i = 0; i < 5; i++)
        {
            Show(b, Kitchen, $"pan.{i}", y, -37.95f + i % 2 * 0.16f, 32.4f + i * 0.9f, -37.6f + i % 2 * 0.16f, 32.75f + i * 0.9f, 0.9f, 1.02f + i % 3 * 0.08f, i % 2 == 0 ? "gun_steel" : "brass");
            Show(b, Kitchen, $"pot.{i}", y, -40.85f, 33.6f + i * 1.5f, -40.45f, 34f + i * 1.5f, 0.92f, 1.2f, "gun_black");
        }

        Solid(b, Kitchen, "stores", y, -34.5f, 37.6f, -34.1f, 41.6f, 0f, 2.1f, "produce", 0.7f);
        Solid(b, Pantry, "shelves", y, -33.4f, 27.6f, -30f, 27.95f, 0f, 2.1f, "produce", 0.7f);
        Show(b, WestPassage, "stair.sign", y, -27f, 19f, -26.3f, 19.05f, 2.4f, 3.1f, "sign_stair_down", 0.7f);
        Show(b, ServiceTop, "notices", y, -31.6f, 16f, -30f, 16.05f, 1.2f, 2.2f, "notice_board", 1.6f);

        // Every nation's flag down both passages and across the foyer, and somewhere for their delegates to sit.
        foreach (int side in (int[])[-1, 1])
        {
            string room = side < 0 ? WestPassage : EastPassage;
            for (int i = 0; i < 9; i++)
            {
                Flag(b, room, i + (side < 0 ? 0 : 4), side * 19.85f, 12.4f + i * 1.9f);
            }

            foreach (float z in (float[])[21f, 25f, 34.4f])
            {
                float x0 = side < 0 ? -26.9f : 26.3f;
                Solid(b, room, $"bench.{z:0}", y, x0, z, x0 + 0.6f, z + 1.8f, 0f, 0.44f, "wood_polished", 1.8f);
            }
        }

        for (int i = 0; i < 7; i++)
        {
            Flag(b, Foyer, i, -16.5f + i * 1.7f, 41.9f);
            Flag(b, Foyer, i + 7, 16.5f - i * 1.7f, 41.9f);
        }

        Solid(b, Foyer, "desk", y, 8f, 35.2f, 13f, 36f, 0f, 1.05f, "wood_polished", 2f);
        Show(b, Foyer, "desk.top", y, 7.95f, 35.15f, 13.05f, 36.05f, 1.05f, 1.09f, "marble_dark", 1.6f);
        Show(b, Foyer, "desk.telephone", y, 9f, 35.5f, 9.3f, 35.75f, 1.09f, 1.22f, "gun_black");
        Solid(b, Foyer, "bench", y, -13f, 35f, -9f, 35.7f, 0f, 0.44f, "cloth_teal");
        foreach (float x in (float[])[-17.8f, -4f, 4f, 17.8f])
        {
            Solid(b, Foyer, $"tub.{x:0}", y, x - 0.35f, 35f, x + 0.35f, 35.7f, 0f, 0.6f, "marble_dark", 1.2f);
            Show(b, Foyer, $"fern.{x:0}", y, x - 0.42f, 34.93f, x + 0.42f, 35.77f, 0.6f, 1.5f, "foliage");
        }
    }

    private static void Flag(LevelBuilder b, string room, int number, float x, float z)
    {
        string id = $"{room}.flag.{number}", cloth = FlagCloths[number * 4 % FlagCloths.Length], second = FlagCloths[(number * 5 + 2) % FlagCloths.Length];
        b.Scenery(id + ".pole", room, new Vector3(x - 0.02f, 0f, z - 0.02f), new Vector3(x + 0.02f, 2.75f, z + 0.02f), "brass", 1f);
        b.Scenery(id + ".foot", room, new Vector3(x - 0.17f, 0f, z - 0.17f), new Vector3(x + 0.17f, 0.08f, z + 0.17f), "wood_dark", 1f);

        // Hung out from its pole towards whoever is walking by, in two bands, thin enough to read as cloth.
        bool foyer = room == Foyer;
        float outX = foyer ? 0f : x < 0f ? -0.62f : 0.62f, outZ = foyer ? -0.62f : 0f;
        const float thin = 0.018f;
        void Band(string name, float low, float high, string of) => b.Scenery(id + name, room,
            new Vector3(MathF.Min(x, x + outX) - (foyer ? thin : 0f), low, MathF.Min(z, z + outZ) - (foyer ? 0f : thin)),
            new Vector3(MathF.Max(x, x + outX) + (foyer ? thin : 0f), high, MathF.Max(z, z + outZ) + (foyer ? 0f : thin)), of, 1f);
        Band(".cloth", 2.15f, 2.65f, cloth);
        Band(".fold", 1.65f, 2.15f, second);
    }

    private static void DressBelow(LevelBuilder b)
    {
        const float y = BaseY;

        // The crisis room: a table with a map of the world's troubles under a wall of screens, desks either side of it, the time in four cities.
        Solid(b, CrisisRoom, "table", y, -2.6f, 16.2f, 2.6f, 19.4f, 0f, 0.86f, "wood_dark", 2f);
        Show(b, CrisisRoom, "map", y, -2.4f, 16.4f, 2.4f, 19.2f, 0.86f, 0.88f, "ship_chart", 2.8f);
        Show(b, CrisisRoom, "wall", y, -6.4f, 10f, 6.4f, 10.28f, 0.7f, 3.1f, "gun_black");
        foreach (int side in (int[])[-1, 1])
        {
            string name = side < 0 ? "w" : "e";
            for (int i = 0; i < 3; i++)
            {
                float x = side * (2.5f + i * 1.35f);
                Show(b, CrisisRoom, $"screen.{name}.{i}.1", y, x - 0.6f, 10.28f, x + 0.6f, 10.32f, 1.95f, 2.95f, "monitors_dark", 1.2f);
                Show(b, CrisisRoom, $"screen.{name}.{i}.2", y, x - 0.6f, 10.28f, x + 0.6f, 10.32f, 0.85f, 1.85f, i == 1 ? "monitors" : "monitors_dark", 1.2f);
            }

            float x0 = side < 0 ? -5.3f : 4.5f;
            Solid(b, CrisisRoom, $"desk.{name}", y, x0, 14.6f, x0 + 0.8f, 20.6f, 0f, 0.8f, "wood_dark", 2f);
            for (int i = 0; i < 4; i++)
            {
                float z = 15.2f + i * 1.45f;
                Show(b, CrisisRoom, $"set.{name}.{i}", y, x0 + 0.15f, z, x0 + 0.65f, z + 0.5f, 0.8f, 1.22f, "console", 0.8f);
                Show(b, CrisisRoom, $"telephone.{name}.{i}", y, x0 + 0.2f, z + 0.75f, x0 + 0.5f, z + 0.98f, 0.8f, 0.92f, i == 2 ? "cloth_red" : "gun_black");
                Show(b, CrisisRoom, $"papers.{name}.{i}", y, x0 + 0.3f, z + 1.02f, x0 + 0.6f, z + 1.35f, 0.8f, 0.815f, "papers_loose", 0.4f);
            }
        }

        // The sea they came by, the building with the hall ringed, and what the duty officer had pinned up.
        Show(b, CrisisRoom, "chart", y, -10f, 17f, -9.95f, 18.9f, 0.95f, 2.85f, "ship_chart", 1.9f);
        Show(b, CrisisRoom, "plan", y, -10f, 19.05f, -9.95f, 20.95f, 0.95f, 2.85f, "floor_plan", 1.9f);
        Show(b, CrisisRoom, "notices", y, -10f, 21.1f, -9.95f, 23f, 0.95f, 2.85f, "notice_board", 1.9f);
        for (int i = 0; i < 4; i++)
        {
            Show(b, CrisisRoom, $"clock.{i}", y, 2.4f + i * 1.3f, 25.95f, 3.1f + i * 1.3f, 26f, 2.1f, 2.8f, "wall_clock", 0.7f);
        }

        Solid(b, CrisisRoom, "files", y, 9.5f, 18f, 10f, 23f, 0f, 1.4f, "filing_cabinet", 1.4f);

        // Their stores: what is wanted lies along the counter.
        Solid(b, Supplies, "counter", y, -18f, 11.4f, -16.5f, 16.6f, 0f, 0.86f, "metal_panel", 1.5f);
        Show(b, Supplies, "board", y, -18f, 11.6f, -17.95f, 16.4f, 1.3f, 2.7f, "toolboard", 1.4f);
        Solid(b, Supplies, "rack.1", y, -15.6f, 10f, -11.6f, 10.45f, 0f, 2.2f, "crate_stencil", 0.73f);
        Solid(b, Supplies, "rack.2", y, -17.6f, 17.5f, -14.2f, 18f, 0f, 2.2f, "lockers", 1.8f);
        b.Crate("supplies.crate", Supplies, new Vector3(-11.8f, y, 16.6f), new Vector3(-10.7f, y + 1f, 17.7f));

        // The switches: the board with the great breaker on it, racks of relays, a transformer humming in the corner.
        Show(b, SwitchRoom, "board", y, 17.86f, 12.2f, 18f, 13.62f, 0.4f, 2.6f, "lever_frame", 1.4f);
        Show(b, SwitchRoom, "board.2", y, 17.86f, 14.38f, 18f, 15.8f, 0.4f, 2.6f, "lever_frame", 1.4f);
        Show(b, SwitchRoom, "stripe", y, 17.95f, 13.62f, 18f, 14.38f, 0.4f, 2.6f, "hazard_stripes", 0.8f);
        Solid(b, SwitchRoom, "relays", y, 11.4f, 10f, 17f, 10.6f, 0f, 2.3f, "server_rack", 1.2f);
        Solid(b, SwitchRoom, "transformer", y, 13.4f, 16.7f, 16.6f, 17.8f, 0f, 1.9f, "boiler_grey", 1.6f);
        Show(b, SwitchRoom, "danger", y, 14.6f, 16.66f, 15.4f, 16.7f, 0.9f, 1.5f, "sign_danger", 0.8f);
        Show(b, CrossMiddle, "panel.plate", y, 1.2f, 26.4f, 2f, 26.43f, 0.95f, 1.85f, "metal_panel", 0.9f);

        // Three offices.
        Desk(StaffOne, "1", -20.2f, 22.4f);
        Solid(b, StaffOne, "files", y, -19.05f, 18.8f, -18.6f, 21.2f, 0f, 1.4f, "filing_cabinet", 1.4f);
        Solid(b, StaffOne, "books", y, -25.4f, 18.4f, -22.4f, 18.75f, 0f, 2.1f, "bookshelf", 1.8f);
        Desk(StaffTwo, "1", 0.4f, 35f);
        Desk(StaffTwo, "2", -7.6f, 35f);
        Solid(b, StaffTwo, "files", y, 1.55f, 31.2f, 2f, 33.8f, 0f, 1.4f, "filing_cabinet", 1.4f);
        Solid(b, Mess, "table", y, 14.9f, 34.3f, 17.6f, 35.3f, 0f, 0.76f, "wood_dark", 2f);
        for (int i = 0; i < 3; i++)
        {
            Show(b, Mess, $"plate.{i}", y, 15.2f + i * 0.85f, 34.6f, 15.5f + i * 0.85f, 34.9f, 0.76f, 0.78f, "place_setting", 0.3f);
        }

        Show(b, Mess, "bench.1", y, 15f, 33.7f, 17.5f, 34f, 0f, 0.44f, "wood_dark", 2f);
        Solid(b, Mess, "lockers", y, 20.55f, 31.2f, 21f, 34.8f, 0f, 1.9f, "lockers", 1.8f);
        Solid(b, Mess, "urn", y, 11f, 32f, 11.6f, 34f, 0f, 0.9f, "metal_panel");
        Show(b, Mess, "urn.pot", y, 11.1f, 32.4f, 11.45f, 32.75f, 0.9f, 1.4f, "gun_steel");

        // The works passages.
        b.Crate("link.crate.1", Link, new Vector3(-17.2f, y, 33f), new Vector3(-16.1f, y + 1.1f, 34.1f));
        b.Crate("link.crate.2", Link, new Vector3(-17f, y, 34.4f), new Vector3(-16.1f, y + 0.9f, 35.3f));
        Solid(b, South, "boiler.1", y, 18.6f, 40.2f, 21.6f, 41.4f, 0f, 2f, "boiler_grey", 1.8f);
        Solid(b, South, "boiler.2", y, -14.8f, 40.9f, -11.6f, 41.4f, 0f, 1.8f, "pump_gauges", 1.4f);
        Solid(b, South, "lockers", y, 4f, 41f, 8f, 41.4f, 0f, 1.9f, "lockers", 1.8f);
        Solid(b, CrossEast, "trolley", y, 22.6f, 29.6f, 24.4f, 30.3f, 0f, 0.9f, "metal_panel");
        Show(b, CrossWest, "notices", y, -15.6f, 30.35f, -14f, 30.4f, 1.1f, 2.1f, "notice_board", 1.6f);
        Show(b, StairFoot, "exit", y, 30.3f, 27.95f, 30.9f, 28f, 2.1f, 2.7f, "sign_exit", 0.6f);

        void Desk(string room, string id, float x, float z)
        {
            Solid(b, room, $"desk.{id}", y, x, z, x + 0.9f, z + 1.7f, 0f, 0.78f, "wood_dark", 2f);
            Show(b, room, $"desk.{id}.lamp", y, x + 0.2f, z + 0.25f, x + 0.24f, z + 0.29f, 0.78f, 1.05f, "gun_black");
            Show(b, room, $"desk.{id}.shade", y, x + 0.12f, z + 0.12f, x + 0.32f, z + 0.42f, 1.05f, 1.17f, "cloth_green");
            Show(b, room, $"desk.{id}.papers", y, x + 0.3f, z + 0.7f, x + 0.65f, z + 1.15f, 0.78f, 0.8f, "papers_loose", 0.45f);
            Show(b, room, $"desk.{id}.files", y, x + 0.25f, z + 1.25f, x + 0.6f, z + 1.6f, 0.78f, 1.05f, "box_files", 0.4f);
        }
    }

    private static void DressAbove(LevelBuilder b)
    {
        const float y = UpperY;

        // The delegates' lounge: tall windows on the river, two low sofas, and a bar.
        for (int i = 0; i < 6; i++)
        {
            float z = 29f + i * 2.1f;
            Show(b, DelegatesLounge, $"window.{i}", y, 41.95f, z, 42f, z + 1.8f, 0.4f, 3.2f, "window_dark", 1.8f);
        }

        Show(b, DelegatesLounge, "rug", y, 35f, 33.2f, 39.4f, 38f, 0f, 0.015f, "rug", 4.4f);
        foreach (float z in (float[])[33.6f, 36.7f])
        {
            Solid(b, DelegatesLounge, $"sofa.{z:0}", y, 35.8f, z, 38.6f, z + 0.9f, 0f, 0.45f, "cloth_teal");
            Solid(b, DelegatesLounge, $"sofa.{z:0}.back", y, 35.8f, z < 35f ? z : z + 0.65f, 38.6f, z < 35f ? z + 0.25f : z + 0.9f, 0.45f, 0.95f, "cloth_teal");
        }

        Solid(b, DelegatesLounge, "low", y, 36.4f, 35.1f, 38f, 35.8f, 0f, 0.4f, "wood_polished", 1.6f);
        Solid(b, DelegatesLounge, "bar", y, 32.4f, 40.2f, 37f, 40.8f, 0f, 1.08f, "wood_polished", 2f);
        Show(b, DelegatesLounge, "bar.top", y, 32.35f, 40.15f, 37.05f, 40.85f, 1.08f, 1.12f, "marble_dark", 1.6f);
        Solid(b, DelegatesLounge, "bottles", y, 32.4f, 41.65f, 37f, 42f, 0f, 2.3f, "wine_rack", 1.6f);

        // Along the back gallery, seats and pictures of nowhere in particular.
        foreach ((float x, string picture) in (ReadOnlySpan<(float, string)>)[(-18f, "painting_landscape"), (-9f, "painting_still"), (8f, "painting_landscape"), (17f, "picture")])
        {
            Solid(b, BackGallery, $"bench.{x:0}", y, x - 1f, 41.45f, x + 1f, 42f, 0f, 0.44f, "cloth_teal");
            Show(b, BackGallery, $"picture.{x:0}", y, x - 0.7f, 41.95f, x + 0.7f, 42f, 1.1f, 2.5f, picture, 1.4f);
        }

        // The wings: two rows of seats down each, broken in the middle, whose backs hide someone crouching.
        foreach (int side in (int[])[-1, 1])
        {
            string room = side < 0 ? WestWing : EastWing;
            foreach (float x in (float[])[22f, 24.4f])
            {
                foreach ((float z0, float z1) in (ReadOnlySpan<(float, float)>)[(17f, 21.8f), (23.4f, 29f)])
                {
                    // They look over the hall, so the back is on the side away from it.
                    float seat0 = side < 0 ? -x : x - 0.45f, back0 = side < 0 ? -x - 0.14f : x;
                    Solid(b, room, $"row.{x:0}.{z0:0}", y, seat0, z0, seat0 + 0.45f, z1, 0f, 0.44f, "cloth_sky");
                    Solid(b, room, $"row.{x:0}.{z0:0}.back", y, back0, z0, back0 + 0.14f, z1, 0f, 1f, "maple_pale", 2f);
                }
            }
        }

        // The broadcasters' booth: their desk under the window, and the machine the tape is in.
        Solid(b, Booth, "desk", y, 2f, 34.1f, 7f, 34.8f, 0f, 0.84f, "console", 1.2f);
        for (int i = 0; i < 3; i++)
        {
            Show(b, Booth, $"monitor.{i}", y, 2.3f + i * 1.5f, 34.3f, 2.8f + i * 1.5f, 34.7f, 0.84f, 1.25f, "monitors_dark", 0.5f);
        }

        Solid(b, Booth, "recorder", y, 7.9f, 34.1f, 10f, 35.1f, 0f, 0.84f, "metal_panel");
        Show(b, Booth, "reels", y, 9.94f, 34.6f, 10f, 36.4f, 0.9f, 2.4f, "tape_drive", 1.5f);

        // The records room: cabinets round the walls, a stack across it, and the machine at the far end.
        Solid(b, Records, "files.w", y, -8f, 42.8f, -7.5f, 49.6f, 0f, 1.4f, "filing_cabinet", 1.4f);
        Solid(b, Records, "files.e", y, 3.5f, 46f, 4f, 49.6f, 0f, 1.4f, "filing_cabinet", 1.4f);
        Solid(b, Records, "stack", y, -0.2f, 45.6f, 0.4f, 49f, 0f, 2.2f, "box_files", 1f);
        Solid(b, Records, "desk", y, 1.8f, 43.2f, 3.2f, 44.8f, 0f, 0.84f, "wood_dark", 2f);
        Solid(b, Records, "copier", y, -2.9f, 49f, -1.1f, 49.8f, 0f, 0.92f, "metal_panel", 1.8f);
        Show(b, Records, "copier.glass", y, -2.7f, 49.1f, -1.9f, 49.7f, 0.92f, 0.94f, "monitors", 0.8f);
        Show(b, Records, "copier.lid", y, -2.72f, 49.68f, -1.88f, 49.76f, 0.94f, 1.5f, "wall_office", 1f);
        Show(b, Records, "copier.tray", y, -1.1f, 49.1f, -0.75f, 49.7f, 0.62f, 0.68f, "gun_black", 1f);
        Show(b, Records, "copies", y, -1f, 48.9f, -0.5f, 49.4f, 0f, 0.5f, "papers_loose", 0.5f);
        Show(b, Records, "open", y, -7.45f, 45f, -7f, 45.6f, 0.75f, 1f, "box_files", 0.5f);
    }

    private static void DressHall(LevelBuilder b)
    {
        // The camera on its stand, and a lamp on a pole either side of the crew.
        float x = Lens.X, z = Lens.Z;
        b.Scenery("camera.body", Hall, new Vector3(x - 0.16f, 1.42f, z + 0.06f), new Vector3(x + 0.16f, 1.82f, z + 0.52f), "gun_black", 1f);
        b.Scenery("camera.reels", Hall, new Vector3(x - 0.08f, 1.82f, z + 0.1f), new Vector3(x + 0.08f, 2.06f, z + 0.5f), "gun_steel", 1f);
        b.Scenery("camera.stand", Hall, new Vector3(x - 0.05f, 0f, z + 0.24f), new Vector3(x + 0.05f, 1.42f, z + 0.34f), "gun_steel", 1f);
        foreach (float side in (float[])[-2.6f, 2.4f])
        {
            string id = side < 0f ? "light.w" : "light.e";
            b.Scenery(id + ".pole", Hall, new Vector3(x + side - 0.03f, 0f, z + 0.3f), new Vector3(x + side + 0.03f, 2.3f, z + 0.36f), "gun_black", 1f);
            b.Scenery(id + ".head", Hall, new Vector3(x + side - 0.22f, 2.3f, z + 0.18f), new Vector3(x + side + 0.22f, 2.62f, z + 0.42f), "gun_steel", 1f);
        }
    }
}