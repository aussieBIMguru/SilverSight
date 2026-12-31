using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What tonight has left about the building: a sitting broken up in the middle, people gone in a hurry, hired men
// making themselves at home, and the broadcasters' gear (Gavin, 28 Dec 2026: "a hostile review could probably find
// a need for some more decorations"). Scenery over 0.4 m high stops people as a solid thing does, so whatever
// stands clear of a wall or a table here is lower than that, or is meant to be walked round.
public static partial class Chambers
{
    private static void DressTonight(LevelBuilder b)
    {
        TonightOnTheGround(b);
        TonightBelow(b);
        TonightAbove(b);
    }

    private static void Papers(LevelBuilder b, string room, float y, float x0, float z0, float x1, float z1, float metres = 2f) =>
        Show(b, room, "papers.floor", y, x0, z0, x1, z1, 0f, 0.012f, "papers_loose", metres);

    private static void TonightOnTheGround(LevelBuilder b)
    {
        const float y = GroundY;

        // A nation's gift at the end of each passage, and not the same one.
        Show(b, WestPassage, "gift", y, -24.5f, 41.95f, -21.9f, 42f, 0.9f, 3.5f, "rug", 2.6f);
        Show(b, EastPassage, "gift", y, 21.9f, 41.95f, 24.5f, 42f, 0.9f, 3.5f, "painting_landscape", 2.6f);

        // Left behind on the way out.
        Papers(b, WestPassage, y, -24.4f, 23.2f, -22.4f, 25.2f);
        Show(b, WestPassage, "case", y, -26.3f, 23.4f, -25.7f, 23.75f, 0f, 0.38f, "luggage", 0.6f);
        Papers(b, EastPassage, y, 24f, 26f, 26f, 28f);
        Show(b, EastPassage, "case", y, 25.6f, 29.2f, 26.2f, 29.55f, 0f, 0.38f, "luggage", 0.6f);

        // The front of the building: glass on the plaza, and sandbags under it.
        Show(b, Foyer, "windows", y, -5.4f, 42.35f, 5.4f, 42.4f, 0.2f, 3.8f, "window_dark", 1.8f);
        Solid(b, Foyer, "bags.w", y, -5.4f, 41.6f, -2.4f, 42.2f, 0f, 0.9f, "sandbags", 1.2f);
        Solid(b, Foyer, "bags.e", y, 2.4f, 41.6f, 5.4f, 42.2f, 0f, 0.9f, "sandbags", 1.2f);

        // The broadcasters came in by the front: their cable runs from there to the camera.
        Show(b, Foyer, "cable", y, 0.9f, 34.4f, 0.96f, 42.3f, 0f, 0.03f, "gun_black");
        Show(b, Hall, "cable", y, 0.9f, 9.2f, 0.96f, 34f, 0f, 0.03f, "gun_black");
        Papers(b, Hall, y, -1.1f, 21f, 0.8f, 22.9f, 1.9f);
        Show(b, Hall, "case", y, -9.6f, 26.2f, -9.1f, 26.55f, 0f, 0.36f, "luggage", 0.5f);
        Solid(b, Dock, "cases", y, -42.1f, 33f, -41.4f, 35.4f, 0f, 1.7f, "cargo_case", 0.85f);

        // The washing up, stopped half way.
        Solid(b, Kitchen, "sinks", y, -39.4f, 26f, -35.6f, 26.6f, 0f, 0.9f, "metal_panel", 1.2f);
        Show(b, Kitchen, "china.1", y, -39f, 26.1f, -38.7f, 26.4f, 0.9f, 1.15f, "cloth_white");
        Show(b, Kitchen, "china.2", y, -38.4f, 26.1f, -38.1f, 26.4f, 0.9f, 1.05f, "cloth_white");
        Show(b, Kitchen, "spill", y, -39.7f, 35f, -38.7f, 36f, 0f, 0.012f, "puddle");
    }

    private static void TonightBelow(LevelBuilder b)
    {
        const float y = BaseY;

        // Delegates' pigeonholes, and the post out of them.
        Solid(b, CrossWest, "post", y, -19.6f, 26.4f, -15.6f, 26.8f, 0f, 1.8f, "mailboxes", 0.9f);
        Papers(b, CrossWest, y, -19f, 26.9f, -17f, 28.9f);

        // A post covering the crisis room's door, and the fire plan beside it.
        Solid(b, CrossMiddle, "bags", y, 4.2f, 29.8f, 6.6f, 30.4f, 0f, 0.95f, "sandbags", 1.2f);
        Show(b, CrossMiddle, "plan", y, -2.6f, 26.4f, -1.4f, 26.44f, 1.1f, 2.3f, "floor_plan", 1.2f);

        // They have been sleeping here.
        Solid(b, CrossEast, "cot", y, 17.2f, 26.4f, 19.2f, 27f, 0f, 0.45f, "blanket");
        Show(b, CrossEast, "blankets", y, 22.8f, 29.7f, 23.5f, 30.2f, 0.9f, 1.15f, "blanket");
        Show(b, Mess, "bedroll", y, 20.2f, 35.6f, 20.95f, 37.5f, 0f, 0.12f, "cloth_khaki");
        Solid(b, Mess, "ammunition", y, 11f, 35.8f, 11.8f, 37f, 0f, 0.7f, "crate_stencil", 0.7f);
        Show(b, Mess, "cards", y, 15.9f, 34.95f, 16.3f, 35.25f, 0.76f, 0.77f, "papers_loose", 0.4f);
        Show(b, South, "bed", y, -9.4f, 38.45f, -7.5f, 39.05f, 0f, 0.12f, "cloth_khaki");
        Show(b, South, "supper", y, -7.3f, 38.55f, -6.85f, 39f, 0f, 0.02f, "place_setting", 0.45f);
        Show(b, South, "vent", y, 10f, 41.36f, 11.4f, 41.4f, 1.8f, 2.5f, "vent_grille", 0.7f);

        // Somebody got up from the west desk in a hurry.
        foreach (float z in (float[])[16.6f, 18.1f])
        {
            Solid(b, CrisisRoom, $"chair.{z:0}", y, -6.2f, z, -5.7f, z + 0.5f, 0f, 0.45f, "cloth_black");
            Show(b, CrisisRoom, $"chair.{z:0}.back", y, -6.2f, z, -6.14f, z + 0.5f, 0.45f, 0.95f, "cloth_black");
        }

        Show(b, CrisisRoom, "chair.over", y, -6.7f, 19.7f, -5.8f, 20.2f, 0f, 0.38f, "cloth_black");

        // "What photographs?" A sheet hung behind her, and a lamp turned on it.
        Show(b, StaffTwo, "sheet", y, -8f, 31.6f, -7.96f, 34.4f, 0.4f, 2.6f, "cloth_white");
        Show(b, StaffTwo, "lamp.pole", y, -4.73f, 34.97f, -4.67f, 35.03f, 0f, 2f, "gun_black");
        Show(b, StaffTwo, "lamp.head", y, -4.9f, 34.85f, -4.5f, 35.15f, 2f, 2.3f, "gun_steel");
        Show(b, StaffOne, "coats", y, -20.8f, 25.95f, -20.1f, 26f, 0.9f, 2f, "coat_mac", 1.1f);
    }

    private static void TonightAbove(LevelBuilder b)
    {
        const float y = UpperY;

        // The lounge: a big picture, and a counter of telephones with one off its hook.
        Show(b, DelegatesLounge, "picture", y, 35f, 28.4f, 37.4f, 28.45f, 0.8f, 3.2f, "painting_landscape", 2.4f);
        Solid(b, DelegatesLounge, "counter", y, 27.4f, 32.4f, 28.1f, 35.4f, 0f, 0.8f, "wood_polished", 2f);
        foreach (float z in (float[])[32.8f, 33.8f, 34.8f])
        {
            Show(b, DelegatesLounge, $"telephone.{z:0}", y, 27.6f, z, 27.86f, z + 0.2f, 0.8f, 0.92f, "gun_black");
        }

        Show(b, DelegatesLounge, "receiver", y, 27.9f, 33.7f, 27.98f, 33.95f, 0.8f, 0.86f, "gun_black");
        foreach ((float x, float z, float on) in (ReadOnlySpan<(float, float, float)>)[(36.7f, 35.3f, 0.4f), (37.5f, 35.5f, 0.4f), (35.4f, 40.4f, 1.12f), (36.1f, 40.5f, 1.12f)])
        {
            Show(b, DelegatesLounge, $"glass.{x:0.0}", y, x, z, x + 0.1f, z + 0.1f, on, on + 0.12f, "cloth_white");
        }

        // The marksmen have been up here for hours.
        Show(b, WestWing, "mat", y, -20.9f, 24.9f, -20.1f, 26.6f, 0f, 0.06f, "blanket");
        Show(b, EastWing, "mat", y, 20.1f, 25.4f, 20.9f, 27.1f, 0f, 0.06f, "blanket");
        Show(b, WestWing, "rifle.case", y, -21.98f, 24.6f, -21.6f, 25.8f, 0.44f, 0.6f, "gun_black");
        Show(b, EastWing, "rifle.case", y, 21.6f, 26.4f, 21.98f, 27.6f, 0.44f, 0.6f, "gun_black");

        // Earphones for visitors on one side; on the other a picture, and programmes dropped on the floor.
        Solid(b, WestEntry, "counter", y, -27f, 32.6f, -26.4f, 35.6f, 0f, 1f, "maple_pale");
        foreach (float z in (float[])[32.9f, 33.6f, 34.3f, 35f])
        {
            Show(b, WestEntry, $"earphone.{z:0.0}", y, -26.8f, z, -26.6f, z + 0.2f, 1f, 1.08f, "gun_black");
        }

        Show(b, EastEntry, "picture", y, 26.95f, 33f, 27f, 34.4f, 1.1f, 2.5f, "painting_still", 1.4f);
        Papers(b, EastEntry, y, 23.6f, 32f, 25.2f, 33.6f, 1.6f);

        // What they came for, on its way out; and the broadcasters' cases, rack and running order.
        Papers(b, BackGallery, y, -3.4f, 39.2f, -1.4f, 41.2f);
        Papers(b, Records, y, -3.2f, 46.4f, -1.2f, 48.4f);
        Solid(b, Records, "crates", y, 1.2f, 49.2f, 2.7f, 50f, 0f, 0.8f, "crate_stencil", 0.8f);
        Solid(b, BackGallery, "cases", y, 8.2f, 38f, 10.2f, 38.6f, 0f, 0.75f, "cargo_case", 0.75f);
        Solid(b, Booth, "rack", y, 2f, 36.8f, 3.6f, 37.6f, 0f, 1.9f, "server_rack", 1.2f);
        Show(b, Booth, "clock", y, 7.2f, 37.55f, 7.8f, 37.6f, 2f, 2.6f, "wall_clock", 0.6f);
        Show(b, Booth, "order", y, 8.2f, 37.55f, 9f, 37.6f, 1.2f, 2f, "guest_list", 0.8f);
    }
}