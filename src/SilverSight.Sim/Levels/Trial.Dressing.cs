using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What Quill has put in his rooms. A good deal of it has been met before, and most of that by Pemberton: the rucksack
// from RAID, the kettle from TRAIN, the opera glasses from EMBASSY, the Barnacle from SHIPYARD, the X-rays from VIENNA.
public static partial class Trial
{
    private static void DressHall(LevelBuilder b)
    {
        // The board with the times on it, facing whoever comes in, and the notice by the door they may not use.
        Show(b, Hall, "board.frame", 6.3f, 0.005f, 8.9f, 0.03f, 0.95f, 2.45f, "wood_dark");
        Show(b, Hall, "board", 6.4f, 0.01f, 8.8f, 0.05f, 1.05f, 2.35f, "trial_board", 2.4f);
        Show(b, Hall, "private", 9.95f, 3.1f, 9.99f, 4.1f, 1.1f, 2.1f, "notice_private", 1f);
        Show(b, Hall, "welcome", 2.6f, 0.01f, 3.6f, 0.05f, 1.1f, 2.1f, "notice_welcome", 1f);

        Solid(b, Hall, "bench", 0.1f, 2f, 0.9f, 6.4f, 0f, 0.9f, "bench_clutter", 1.6f);
        Show(b, Hall, "tools", 0.01f, 2f, 0.05f, 6.4f, 1.1f, 2.4f, "toolboard", 1.4f);
        for (int i = 0; i < 11; i++)
        {
            // Eleven clocks, for eleven locks. No two agree.
            float size = 0.3f + i * 5 % 4 * 0.09f, x = 0.5f + i * 0.84f;
            Show(b, Hall, $"clock.{i}", x, 7.95f, x + size, 7.99f, 1.5f + i * 7 % 3 * 0.38f, 1.5f + i * 7 % 3 * 0.38f + size, "wall_clock", size);
        }

        Show(b, Hall, "rug", 3f, 2.2f, 7f, 5.8f, 0f, 0.012f, "carpet_red", 2f);
        Solid(b, Hall, "tea", 8.2f, 6.6f, 9.4f, 7.4f, 0f, 0.7f, "crate_wood", 0.7f);
        Kettle(b, Hall, "kettle", 8.6f, 6.9f, 0.7f, "brass");
        Show(b, Hall, "coat.rail", 9.9f, 0.5f, 9.95f, 2.4f, 1.9f, 1.97f, "wood_dark");
        Show(b, Hall, "coat.pemberton", 9.72f, 0.7f, 9.94f, 1.35f, 0.5f, 1.9f, "coat_mac", 1.4f);
        Show(b, Hall, "coat.quill", 9.72f, 1.6f, 9.94f, 2.2f, 0.7f, 1.9f, "coat_rust", 1.2f);
        Solid(b, Hall, "rucksack", 8.9f, 2.6f, 9.4f, 3.1f, 0f, 0.62f, "cloth_khaki", 0.6f);
        Show(b, Hall, "rucksack.flap", 8.86f, 2.57f, 9.43f, 3.13f, 0.62f, 0.7f, "cloth_olive", 0.6f);
        Show(b, Hall, "rucksack.strap.n", 8.86f, 2.63f, 8.9f, 2.69f, 0.05f, 0.62f, "gun_black");
        Show(b, Hall, "rucksack.strap.s", 8.86f, 3.01f, 8.9f, 3.07f, 0.05f, 0.62f, "gun_black");
        Show(b, Hall, "rucksack.label", 8.87f, 2.7f, 8.9f, 3f, 0.28f, 0.58f, "notice_rucksack", 0.3f);
    }

    /// <summary>A kettle: a body, a lid, a spout, and a handle over the top.</summary>
    private static void Kettle(LevelBuilder b, string room, string id, float x, float z, float y, string texture)
    {
        Show(b, room, id, x, z, x + 0.34f, z + 0.34f, y, y + 0.22f, texture, 0.5f);
        Show(b, room, id + ".lid", x + 0.08f, z + 0.08f, x + 0.26f, z + 0.26f, y + 0.22f, y + 0.27f, "gun_black");
        Show(b, room, id + ".spout", x - 0.16f, z + 0.13f, x, z + 0.21f, y + 0.12f, y + 0.2f, texture, 0.5f);
        Show(b, room, id + ".handle", x + 0.02f, z + 0.15f, x + 0.32f, z + 0.19f, y + 0.34f, y + 0.38f, "gun_black");
        Show(b, room, id + ".handle.w", x + 0.02f, z + 0.15f, x + 0.05f, z + 0.19f, y + 0.22f, y + 0.34f, "gun_black");
        Show(b, room, id + ".handle.e", x + 0.29f, z + 0.15f, x + 0.32f, z + 0.19f, y + 0.22f, y + 0.34f, "gun_black");
    }

    private static void DressRange(LevelBuilder b)
    {
        // A mat and a tray of brass at each place along the counter.
        for (int i = 0; i < 3; i++)
        {
            float x = 2.6f + i * 4f;
            Show(b, Counter, $"place.{i}", x - 0.4f, -5.15f, x + 0.4f, -4.85f, CounterTop, CounterTop + 0.01f, "cloth_green");
            Show(b, Counter, $"brass.{i}", x + 0.55f, -5.1f, x + 0.8f, -4.9f, CounterTop, CounterTop + 0.06f, "brass", 0.4f);
            Show(b, Lane, $"stripe.{i}", x + 1.98f, -27.9f, x + 2.02f, -5.3f, 0f, 0.006f, "quay_paint", 1f);
        }

        Show(b, Line, "heads", 1f, -0.46f, 2f, -0.42f, 1.1f, 2.1f, "notice_heads", 1f);
        // One of them hung up indoors, where he can be looked in the face.
        Show(b, Line, "spare.body", 7.5f, -0.46f, 8.1f, -0.42f, 0.3f, 1.7f, "board_body_2", 1.4f);
        Show(b, Line, "spare.head", 7.55f, -0.47f, 8.05f, -0.42f, 1.7f, 2.2f, "board_face_4", 0.5f);
        Solid(b, Line, "crates", 0.2f, -1.6f, 1.2f, -0.6f, 0f, 0.8f, "crate_stencil", 0.8f);

        // Sandbags at the end, and boxes the boards stand behind: each hides the foot of one, and a man lying low.
        Solid(b, Lane, "butts.w", 0.1f, -27.9f, 7.9f, -27.1f, 0f, 1.6f, "sandbags", 1.6f);
        Solid(b, Lane, "butts.e", 10.1f, -27.9f, 15.9f, -27.1f, 0f, 1.6f, "sandbags", 1.6f);
        for (int i = 0; i < BoardPlaces.Count; i++)
        {
            (float x, float z, float slide) = BoardPlaces[i];
            float half = 0.55f + slide;
            Solid(b, Lane, $"box.{i}", x - half, z + 0.12f, x + half, z + 0.42f, 0f, 0.52f, i % 2 == 0 ? "crate_wood" : "sandbags", 0.8f);
        }

        Solid(b, Lane, "wall.1", 1f, -16.6f, 3f, -16.2f, 0f, 1.3f, "sandbags", 1.4f);
        Solid(b, Lane, "wall.2", 13f, -22.4f, 15f, -22f, 0f, 1.3f, "sandbags", 1.4f);
        Solid(b, Lane, "wall.3", 7f, -15.6f, 9f, -15.2f, 0f, 1.3f, "sandbags", 1.4f);
    }

    private static void DressGrid(LevelBuilder b)
    {
        Show(b, Mat, "mat", 11.2f, -32.8f, 13.8f, -30f, 0f, 0.015f, "rug", 1.4f);
        Show(b, Mat, "notice", 13.95f, -29.6f, 13.99f, -28.6f, 1.1f, 2.1f, "notice_beams", 1f);
        Solid(b, Mat, "table", 12.2f, -34.2f, 13.6f, -33.2f, 0f, 0.85f, "joinery", 1.2f);
        Solid(b, Mat, "cabinet", 4.1f, -32f, 4.7f, -29.4f, 0f, 1.8f, "lockers", 1.8f);
        for (int i = 0; i < 4; i++)
        {
            // Footprints, for somebody who will not read the notice.
            Show(b, Grid, $"stripe.{i}", 15.2f + i * 0.5f, -32.8f, 15.4f + i * 0.5f, -30f, 0f, 0.006f, "hazard_stripes", 0.8f);
        }

        // The posts the beams come out of, down both walls.
        foreach (float x in (float[])[18f, 24.4f, 32f, 34.8f])
        {
            Show(b, Grid, FormattableString.Invariant($"post.n.{x:0}"), x - 0.09f, -35.39f, x + 0.09f, -35.26f, 0f, 2.6f, "gun_steel");
            Show(b, Grid, FormattableString.Invariant($"post.s.{x:0}"), x - 0.09f, -28.54f, x + 0.09f, -28.41f, 0f, 2.6f, "gun_steel");
        }

        Show(b, Grid, "rail.floor.1", 26.94f, -33.1f, 27.06f, -29.1f, 0f, 0.03f, "gun_steel");
        Show(b, Grid, "rail.floor.2", 29.34f, -34.7f, 29.46f, -30.7f, 0f, 0.03f, "gun_steel");
        Show(b, Tray, "button.plate", 38.41f, -33.35f, 38.45f, -32.65f, 0.9f, 1.6f, "hazard_stripes", 0.7f);

        // The tray, on a table, with two shapes marked out for what lies on it; and things that did not go well.
        Solid(b, Tray, "table", 39.4f, -35.2f, 42.6f, -33.9f, 0f, 0.85f, "joinery", 1.4f);
        Show(b, Tray, "tray", 39.7f, -34.8f, 42f, -34f, 0.85f, 0.88f, "gun_silver");
        Show(b, Tray, "shape.1", 40.02f, -34.55f, 40.38f, -34.25f, 0.88f, 0.883f, "gun_black");
        Show(b, Tray, "shape.2", 41.22f, -34.55f, 41.58f, -34.25f, 0.88f, 0.883f, "gun_black");
        Show(b, Tray, "button.sign", 38.41f, -33.35f, 38.45f, -32.65f, 1.66f, 1.94f, "sign_beams_glow", 0.7f);
        Show(b, Tray, "notice", 43.0f, -35.38f, 44f, -35.34f, 1.1f, 2.1f, "notice_tray", 1f);
        Show(b, Tray, "xray", 44.34f, -33.6f, 44.38f, -32.2f, 1f, 2.4f, "trial_xray", 1.4f);
        Solid(b, Tray, "lost", 43.4f, -31.6f, 44.3f, -30.2f, 0f, 0.7f, "crate_wood", 0.7f);
        Show(b, Tray, "lost.label", 43.37f, -31.4f, 43.4f, -30.8f, 0.05f, 0.65f, "notice_lost", 0.6f);
        Show(b, Tray, "lost.sleeve", 43.6f, -31.3f, 43.8f, -30.6f, 0.7f, 0.84f, "cloth_mac");
        Show(b, Tray, "lost.glove", 43.62f, -30.6f, 43.78f, -30.42f, 0.7f, 0.82f, "cloth_black");
    }

    private static void DressParlour(LevelBuilder b)
    {
        // A sitting room, laid out as things to be behind: a bookcase facing the way in, two more that make an aisle
        // down the far wall, a sofa, a piano, a dresser. A folding
        // screen hides the door from the room, and not from the camera over it. What is left is the step from one to the other.
        Solid(b, Parlour, "books.1", 38.4f, -25.2f, 44.4f, -24.6f, 0f, 2.2f, "bookshelf", 1.1f);
        Show(b, Parlour, "books.notice", 40.9f, -25.25f, 41.9f, -25.21f, 0.95f, 1.95f, "notice_shelf", 1f);
        Show(b, Parlour, "camera.sign", 35.55f, -10.05f, 36.45f, -10.01f, 2.25f, 2.61f, "sign_smile_glow", 0.9f);
        Solid(b, Parlour, "books.2", 30.1f, -20.4f, 33.4f, -19.8f, 0f, 2.2f, "bookshelf", 1.1f);
        Solid(b, Parlour, "books.3", 44.6f, -23.4f, 45.1f, -20.2f, 0f, 2.2f, "bookshelf", 1.1f);
        Solid(b, Parlour, "books.4", 44.6f, -18.8f, 45.1f, -14.8f, 0f, 2.2f, "bookshelf", 1.1f);
        Solid(b, Parlour, "sofa", 40.4f, -21.8f, 43f, -20.8f, 0f, 1.15f, "carpet_red", 1.4f);
        Solid(b, Parlour, "piano", 35.4f, -22.4f, 37.2f, -21.6f, 0f, 1.3f, "joinery", 1.2f);
        Show(b, Parlour, "piano.keys", 35.5f, -21.6f, 37.1f, -21.35f, 0.72f, 0.78f, "cloth_white");
        Solid(b, Parlour, "dresser", 40.6f, -13.9f, 44.6f, -13.2f, 0f, 1.5f, "shelf_goods", 1.5f);
        for (int i = 0; i < 6; i++)
        {
            float x = 36f + i * 0.7f, z = -12.3f + i % 2 * 0.1f;
            Solid(b, Parlour, $"screen.{i}", x, z, x + 0.7f, z + 0.08f, 0f, 1.95f, i % 2 == 0 ? "cloth_teal" : "carpet_red", 1.4f);
            Show(b, Parlour, $"screen.rail.{i}", x, z - 0.02f, x + 0.7f, z + 0.1f, 1.95f, 2f, "wood_polished", 1f);
        }
        Solid(b, Parlour, "chair", 31.6f, -14.8f, 32.8f, -13.6f, 0f, 0.5f, "cloth_green", 1.2f);
        Solid(b, Parlour, "chair.back", 31.6f, -14.8f, 31.85f, -13.6f, 0.5f, 1.15f, "cloth_green", 1.2f);
        Solid(b, Parlour, "chair.arm.n", 31.85f, -14.8f, 32.8f, -14.6f, 0.5f, 0.72f, "cloth_olive", 1.2f);
        Solid(b, Parlour, "chair.arm.s", 31.85f, -13.8f, 32.8f, -13.6f, 0.5f, 0.72f, "cloth_olive", 1.2f);
        Show(b, Parlour, "rug", 36.4f, -20.4f, 41f, -15f, 0f, 0.012f, "carpet_red", 2f);
        Solid(b, Parlour, "stove", 47f, -23f, 47.9f, -22f, 0f, 0.9f, "range_front", 0.92f);
        Kettle(b, Parlour, "kettle", 47.3f, -22.7f, 0.9f, "gun_steel");
        Show(b, Parlour, "kettle.notice", 47.95f, -21.8f, 47.99f, -20.8f, 1.1f, 2.1f, "notice_kettle", 1f);
        Show(b, Parlour, "wedding", 47.95f, -17.2f, 47.99f, -15.8f, 0.95f, 2.35f, "trial_wedding", 1.4f);
        Show(b, Parlour, "still", 30.01f, -25.6f, 30.05f, -24.2f, 1f, 2.4f, "painting_still", 1.4f);
        Show(b, Parlour, "gas", 32f, -10.05f, 33f, -10.01f, 1.1f, 2.1f, "notice_eyes", 1f);

        // The passage, and a door that is only the picture of one.
        Show(b, Passage, "arrow", 34.01f, -4f, 34.05f, -3f, 1.1f, 2.1f, "notice_last", 1f);
        Solid(b, Last, "door", 34.8f, 8.88f, 37.2f, 8.99f, 0f, 2.4f, "trial_door", 2.4f);
        Solid(b, Last, "table", 34.1f, 7.8f, 34.74f, 8.8f, 0f, 0.75f, "joinery", 1f);
    }

    private static void DressOffice(LevelBuilder b)
    {
        // Glass from the gallery, and a mirror to anybody in the office. The wall it is set in stops at the waist.
        b.Add(new PropDef("window.pane", Window, new Vector3(15.18f, 0.85f, 0.5f), new Vector3(15.22f, 2.5f, 5.5f), "glass", 1f, Glass: true) { OneWay = true });
        Solid(b, Gallery, "console", 14.2f, 1f, 14.9f, 5f, 0f, 0.8f, "console", 1.2f);
        Solid(b, Gallery, "stool", 12.8f, 2.8f, 13.3f, 3.3f, 0f, 0.55f, "wood_dark", 0.6f);
        Show(b, Gallery, "button.plate", 14.95f, 5.6f, 14.99f, 6.12f, 0.95f, 1.55f, "hazard_stripes", 0.6f);
        Show(b, Gallery, "notice", 13.4f, 0.01f, 14.4f, 0.05f, 1.1f, 2.1f, "notice_mirror", 1f);
        Show(b, Gallery, "button.sign", 14.95f, 5.6f, 14.99f, 6.12f, 1.6f, 1.81f, "sign_guns_glow", 0.52f);

        Solid(b, Office, "desk", 18.6f, 6.2f, 20f, 7.8f, 0f, 0.85f, "desk_green", 1.4f);
        Show(b, Office, "desk.radio", 19.4f, 6.4f, 19.9f, 7f, 0.85f, 1.2f, "tape_drive", 0.6f);
        Show(b, Office, "desk.papers", 18.8f, 7.1f, 19.3f, 7.7f, 0.85f, 0.87f, "papers_loose", 0.6f);
        Solid(b, Office, "cabinet", 23.3f, 1.4f, 23.95f, 2.2f, 0f, 1.4f, "filing_cabinet", 1.4f);
        Show(b, Office, "maps", 17f, 0.01f, 21f, 0.05f, 0.9f, 2.4f, "blueprint", 1.5f);
        Show(b, Office, "monitors", 17f, 7.95f, 20f, 7.99f, 1f, 2.4f, "monitors", 1.5f);
        Show(b, Office, "rug", 17f, 2f, 22f, 6f, 0f, 0.012f, "carpet_red", 2f);
    }
}
