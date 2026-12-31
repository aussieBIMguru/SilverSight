using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What people have left about the place (Gavin, 28 Dec 2026: "a bit light on decorations vs others so far"):
// chairs, coats, papers, pictures. Solid things keep off the ways through; at the lift's two stops, whose
// fights are measured, nothing is solid.
public static partial class Raid
{
    private sealed partial class Fitter
    {
        private const float SeatWide = 0.5f, SeatHigh = 0.46f, BackHigh = 0.95f, BackThick = 0.08f;

        /// <summary>A chair, its back to the north or to the south.</summary>
        public Fitter Chair(string name, float x, float z, bool backNorth, string cloth = "cloth_grey")
        {
            Thing(name, x, z, x + SeatWide, z + SeatWide, SeatHigh, cloth, 0.6f);
            float back = backNorth ? z : z + SeatWide - BackThick;
            return Show(name + ".back", x, back, x + SeatWide, back + BackThick, SeatHigh, BackHigh, cloth, 0.6f);
        }

        /// <summary>Something green in a pot.</summary>
        public Fitter Plant(string name, float x, float z)
        {
            const float pot = 0.45f, potHigh = 0.42f, leaves = 0.12f, high = 1.55f;
            return Thing(name, x, z, x + pot, z + pot, potHigh, "wood_dark", 0.6f).Show(name + ".leaves", x - leaves, z - leaves, x + pot + leaves, z + pot + leaves, potHigh, high, "hedge", 0.8f);
        }

        /// <summary>A water cooler, with its bottle on top.</summary>
        public Fitter Cooler(string name, float x, float z) =>
            Thing(name, x, z, x + 0.36f, z + 0.36f, 1f, "cloth_white", 0.8f).Show(name + ".bottle", x + 0.05f, z + 0.05f, x + 0.31f, z + 0.31f, 1f, 1.42f, "cloth_sky", 0.5f);

        /// <summary>A waste bin.</summary>
        public Fitter Bin(string name, float x, float z) => Show(name, x, z, x + 0.28f, z + 0.28f, 0f, 0.34f, "gun_steel", 0.5f);

        /// <summary>A picture, a notice or a map flat on the wall to the north of the room (<paramref name="north"/>) or the south, whose face is at <paramref name="wall"/>.</summary>
        public Fitter Hang(string name, bool north, float wall, float x0, float x1, float bottom, float top, string texture, float metres) =>
            Show(name, x0, north ? wall : wall - Thin, x1, north ? wall + Thin : wall, bottom, top, texture, metres);

        /// <summary>The same on a wall to the west or the east.</summary>
        public Fitter HangSide(string name, bool west, float wall, float z0, float z1, float bottom, float top, string texture, float metres) =>
            Show(name, west ? wall : wall - Thin, z0, west ? wall + Thin : wall, z1, bottom, top, texture, metres);

        /// <summary>Something flat on the floor.</summary>
        public Fitter Lay(string name, float x0, float z0, float x1, float z1, string texture, float metres) => Show(name, x0, z0, x1, z1, 0f, 0.012f, texture, metres);

        /// <summary>A telephone on something so high.</summary>
        public Fitter Phone(string name, float x, float z, float on) => Show(name, x, z, x + 0.26f, z + 0.2f, on, on + 0.1f, "gun_black", 0.5f);
    }

    private static void Detail(LevelBuilder b)
    {
        DetailBelow(b);
        DetailStops(b);
        DetailTen(b);
        DetailEleven(b);
        DetailTwelve(b);
        DetailThirteen(b);
        DetailRoof(b);
    }

    private static void DetailBelow(LevelBuilder b)
    {
        const float south = PodiumZ1, tall = 5f;
        Fitter dock = new(b, Dock, 0f);

        // The lorries have wheels and cabs; pipes run under the ceiling; oil has got on the floor.
        foreach ((string lorry, float x) in (ReadOnlySpan<(string, float)>)[("lorry.1", 13f), ("lorry.2", 25f)])
        {
            foreach (float along in (ReadOnlySpan<float>)[0.6f, 4.4f, 5.5f])
            {
                dock.Show($"{lorry}.wheel.{along:0.0}", x + along, 27.96f, x + along + 0.9f, 28f, 0f, 0.9f, "car_wheel", 0.9f);
            }
        }

        dock.Show("pipes.n", 0f, PodiumZ0, Width, PodiumZ0 + 0.3f, tall - 0.7f, tall, "pipes", 1f)
            .Lay("oil.1", 15.6f, 25.8f, 17.6f, 27.4f, "puddle", 2f).Lay("oil.2", 27f, 25.4f, 28.8f, 27.2f, "puddle", 1.8f)
            .Hang("vent.1", true, PodiumZ0, 9f, 11f, 2.8f, 4f, "vent_grille", 1.2f).Hang("vent.2", true, PodiumZ0, 22f, 24f, 2.8f, 4f, "vent_grille", 1.2f)
            .Hang("orders", true, PodiumZ0, 6.4f, 7.6f, 1f, 2.2f, "manifest", 1.2f).Hang("boxes.sign", true, PodiumZ0, 25f, 29f, 2f, 2.9f, "sign_harrow", 4f)
            .Show("drums.1", 0.2f, 9f, 0.8f, 9.6f, 0f, 0.9f, "drum", 0.9f).Show("drums.2", 0.9f, 8.9f, 1.5f, 9.5f, 0f, 0.9f, "drum", 0.9f).Show("drums.3", 0.4f, 9.7f, 1f, 10.3f, 0f, 0.9f, "drum", 0.9f)
            .Show("tyres", 38.8f, south - 0.9f, 39.7f, south - 0.05f, 0f, 0.8f, "tyre", 0.6f);

        new Fitter(b, Dispatch, 0f).Chair("chair", 3.2f, 2.3f, backNorth: true).HangSide("keys", true, 0f, 5.2f, 6.4f, 1.2f, 2f, "key_board", 1.2f).HangSide("coat", true, 0f, 6.8f, 7.5f, 0.9f, 2f, "coat_mac", 1.1f)
            .Hang("clock", true, 0f, 2.6f, 3.2f, 1.8f, 2.4f, "wall_clock", 0.6f).Phone("phone", 4.4f, 3.2f, 0.78f).Bin("bin", 5.2f, 3.4f)
            .Thing("parcels", 5.6f, 0.1f, 6.9f, 0.9f, 0.7f, "crate_stencil", 0.7f).Show("parcels.top", 5.8f, 0.2f, 6.4f, 0.8f, 0.7f, 1f, "luggage", 0.6f)
            .HangSide("rota", false, 7f, 3f, 5.4f, 1f, 2.2f, "notice_board", 2.4f);

        for (int deck = 1; deck <= 2; deck++)
        {
            // Pipes round the solid middle, oil where cars have stood, and the way out over the ramp.
            float y = deck == 1 ? DeckOneY : DeckTwoY;
            Fitter west = new(b, Deck(deck, "w"), y), east = new(b, Deck(deck, "e"), y), north = new(b, Deck(deck, "n"), y), under = new(b, Deck(deck, "s"), y);
            west.Show("pipes", CoreX0 - 0.35f, PodiumZ0, CoreX0, PodiumZ1, Ceiling - 0.5f, Ceiling, "pipes", 1f).Lay("oil.1", 1.4f, 20f, 3.2f, 21.6f, "puddle", 1.8f).Lay("oil.2", 7f, 23f, 8.6f, 24.4f, "puddle", 1.6f)
                .Hang("rules", true, PodiumZ0, 6f, 8.4f, 1f, 2.2f, "notice_board", 2.4f).HangSide("danger", true, 0f, 27f, 27.8f, 1.3f, 2.1f, "sign_danger", 0.8f);
            east.Show("pipes", CoreX1, PodiumZ0, CoreX1 + 0.35f, PodiumZ1, Ceiling - 0.5f, Ceiling, "pipes", 1f).Lay("oil.1", 36.6f, 24f, 38.4f, 25.6f, "puddle", 1.8f).Lay("oil.2", 30f, 15.4f, 31.6f, 16.8f, "puddle", 1.6f)
                .HangSide("danger", false, Width, 27f, 27.8f, 1.3f, 2.1f, "sign_danger", 0.8f);
            north.Hang("vent", true, PodiumZ0, 19.2f, 20.8f, 1.7f, 2.5f, "vent_grille", 0.8f);
            under.Hang("vent", false, south, 19.2f, 20.8f, 1.7f, 2.5f, "vent_grille", 0.8f).Hang("name", true, CoreZ1, 19.1f, 20.9f, 0.95f, 2.75f, $"deck_p{deck}", 1.8f);
        }

        new Fitter(b, Plant, DeckTwoY).Show("pipes", 26.3f, 0f, 30f, 0.3f, 2f, 2.8f, "pipes", 0.8f).HangSide("danger", true, 26.3f, 5.6f, 6.4f, 1.3f, 2.1f, "sign_danger", 0.8f)
            .Thing("boiler", 29.2f, 4.8f, 29.98f, 7f, 1.9f, "boiler_grey", 1.2f).Lay("leak", 27.6f, 2.4f, 28.6f, 3.4f, "puddle", 1f);
        new Fitter(b, Control, DeckTwoY).HangSide("clock", false, 26f, 6.2f, 6.8f, 1.8f, 2.4f, "wall_clock", 0.6f).Hang("tools", true, 0f, 15.4f, 17.2f, 1f, 2.5f, "toolboard", 1.8f)
            .Lay("stripe", 19f, 0f, 21f, 0.7f, "hazard_stripes", 0.7f).Chair("chair", 17.6f, 6.4f, backNorth: true).Show("desk.log", 18.4f, 7.2f, 18.8f, 7.6f, 1.1f, 1.11f, "file_page", 0.4f).Phone("phone", 20.2f, 7.3f, 1.1f)
            .Hang("notices", false, 8f, 18.6f, 21f, 1.35f, 2.55f, "notice_board", 2.4f).Lay("oil", 21.4f, 1.4f, 22.6f, 2.6f, "puddle", 1.2f).HangSide("vent", false, 26f, 0.6f, 2f, 1.8f, 2.5f, "vent_grille", 0.7f);
    }

    /// <summary>The two rooms the lift is stopped at: walls and table tops only, so that neither fight is changed.</summary>
    private static void DetailStops(LevelBuilder b)
    {
        Fitter bunks = new(b, Bunks, FloorY(StopOne));
        bunks.Hang("rota", false, 12f, 18.8f, 21.2f, 1.1f, 2.3f, "notice_board", 2.4f).Hang("map", false, 12f, 24f, 27f, 1f, 2.4f, "ship_chart", 3f).Hang("clock", false, 12f, 21.6f, 22.2f, 1.8f, 2.4f, "wall_clock", 0.6f)
            .Show("table.cards", 19.2f, 7.4f, 19.8f, 7.9f, 0.85f, 0.86f, "papers_loose", 0.6f).Show("table.plate.1", 20f, 7.4f, 20.35f, 7.75f, 0.85f, 0.87f, "dinner_plate", 0.35f).Show("table.plate.2", 20.6f, 7.4f, 20.95f, 7.75f, 0.85f, 0.87f, "dinner_plate", 0.35f)
            .Lay("rug", 17.8f, 6.4f, 22.2f, 8.8f, "rug", 4.4f);
        for (int side = 0; side < 2; side++)
        {
            // Coats and mailboxes on the end walls, either side of the doors.
            bool west = side == 0;
            float wall = west ? 10f : 30f;
            for (int i = 0; i < 4; i++)
            {
                bunks.HangSide($"coat.{(west ? "w" : "e")}{i + 1}", west, wall, 1f + i * 0.9f, 1.7f + i * 0.9f, 0.9f, 2f, i % 2 == 0 ? "greatcoat" : "coat_mac", 1.1f);
            }

            bunks.HangSide($"post.{(west ? "w" : "e")}", west, wall, 9.4f, 11f, 0.9f, 2.1f, "mailboxes", 1.6f);
        }

        foreach ((int bunk, float x) in (ReadOnlySpan<(int, float)>)[(1, 11f), (2, 19f), (3, 23f), (4, 27f)])
        {
            bunks.Show($"kit.{bunk}", x + 0.15f, 10.9f, x + 0.85f, 11.4f, 1.6f, 1.85f, "luggage", 0.7f);
        }

        new Fitter(b, "s1.wash", FloorY(StopOne)).Hang("basins", false, 17f, 17f, 24f, 0.7f, 1f, "marble_wall", 1f).Show("pipes", 14f, 16.7f, 26f, 17f, 2.5f, Ceiling, "pipes", 1f);

        Fitter stores = new(b, Shelves, FloorY(StopTwo));
        stores.Hang("orders", false, 13f, 13f, 15.4f, 1.1f, 2.3f, "notice_board", 2.4f).Hang("list", false, 13f, 24.6f, 25.8f, 1f, 2.2f, "manifest", 1.2f).Hang("tools", false, 13f, 26.6f, 29.8f, 0.8f, 2.4f, "toolboard", 1.6f)
            .Show("pipes.w", 9f, 0f, 9.3f, 13f, 2.4f, Ceiling, "pipes", 1f).Show("pipes.e", 30.7f, 0f, 31f, 13f, 2.4f, Ceiling, "pipes", 1f).Lay("oil", 19.2f, 8.4f, 21f, 10f, "puddle", 1.8f)
            .Show("cases.list", 19.4f, 10.7f, 19.8f, 11.1f, 1.2f, 1.21f, "file_page", 0.4f).Show("cases.top", 20.2f, 10.6f, 21f, 11.2f, 1.2f, 1.55f, "crate_stencil", 0.8f)
            .HangSide("danger.w", true, 9f, 6.8f, 7.6f, 1.3f, 2.1f, "sign_danger", 0.8f).HangSide("danger.e", false, 31f, 6.8f, 7.6f, 1.3f, 2.1f, "sign_danger", 0.8f);
        foreach ((int rack, float x, float z) in (ReadOnlySpan<(int, float, float)>)[(1, 11.8f, 5f), (2, 26.4f, 5f), (3, 13.8f, 9f), (4, 24.6f, 9f)])
        {
            stores.Show($"rack.{rack}.top", x, z + 0.05f, x + 1.6f, z + 0.65f, 2.1f, 2.6f, "cargo_case", 0.8f);
        }
    }

    private static void DetailTen(LevelBuilder b)
    {
        float y = FloorY(Offices);
        new Fitter(b, LiftHall, y).Chair("chair", 23.5f, 5.1f, backNorth: false).Phone("desk.phone", 23f, 4.3f, 1.05f).Lay("rug", 16.4f, 2.4f, 21.6f, 6.4f, "rug", 5.2f)
            .Thing("low", 15.6f, 3.4f, 16.2f, 4.8f, 0.4f, "wood_polished", 1.2f).Show("low.papers", 15.7f, 3.7f, 16.1f, 4.3f, 0.4f, 0.41f, "papers_loose", 0.6f)
            .Hang("picture.2", true, 0f, 22.2f, 23.8f, 1.3f, 2.3f, "painting_landscape", 1.6f).Hang("picture.3", true, 0f, 15.6f, 17.2f, 1.3f, 2.3f, "painting_still", 1.6f).HangSide("notices", false, 26f, 5.4f, 7.8f, 1f, 2.2f, "notice_board", 2.4f)
            .HangSide("clock", false, 26f, 3.4f, 4f, 1.8f, 2.4f, "wall_clock", 0.6f).Plant("plant.2", 25.2f, 0.4f).Plant("plant.3", 14.4f, 0.4f);

        Fitter open = new(b, OpenPlan, y);
        int desk = 0;
        foreach (float x in (ReadOnlySpan<float>)[3f, 9f, 15f, 23f, 29f])
        {
            // Everybody's own things: a chair, a telephone, a bin, and something on the screen or the desk.
            float screen = 14.3f, other = 19.3f;
            open.Chair($"chair.n{x:0}", x + 1f, 12.75f, backNorth: true, desk % 2 == 0 ? "cloth_blue" : "cloth_grey").Chair($"chair.s{x:0}", x + 1.2f, 17.75f, backNorth: true, desk % 2 == 0 ? "cloth_grey" : "cloth_blue")
                .Phone($"phone.n{x:0}", x + 2.1f, 13.6f, 0.78f).Phone($"phone.s{x:0}", x + 0.2f, 18.6f, 0.78f).Bin($"bin.n{x:0}", x + 2.7f, 13.6f).Bin($"bin.s{x:0}", x - 0.4f, 18.7f)
                .Show($"pinned.n{x:0}", x + 0.2f, screen - 0.02f, x + 0.6f, screen, 0.9f, 1.3f, desk % 2 == 0 ? "postcard_vienna" : "file_page", 0.4f)
                .Show($"pinned.s{x:0}", x + 2f, other - 0.02f, x + 2.4f, other, 0.9f, 1.3f, desk % 2 == 0 ? "birthday_card" : "manifest", 0.4f);
            desk++;
        }

        open.Plant("plant.1", 0.5f, 23f).Plant("plant.2", 35.1f, 23f).Plant("plant.3", 21.2f, 13.7f).Cooler("water", 17.4f, 9.4f).Hang("ships", true, FrontZ0, 6.8f, 9.8f, 1f, 2.4f, "ship_chart", 3f)
            .Hang("picture", true, FrontZ0, 21.3f, 22.9f, 1.2f, 2.2f, "painting_landscape", 1.6f).HangSide("prices", false, FX1, 13f, 16f, 1f, 2.5f, "ticker_board", 1.5f).HangSide("notices.3", false, FX1, 18f, 20.4f, 1f, 2.2f, "notice_board", 2.4f)
            .Show("files.top", 27f, 9.4f, 28f, 9.9f, 1.5f, 1.8f, "box_files", 0.5f).Hang("mail", true, FrontZ0, 18.2f, 19f, 0.9f, 2.1f, "mailboxes", 1.2f);

        new Fitter(b, Passage, y).HangSide("picture.1", false, 13.7f, 1f, 2.6f, 1.2f, 2.2f, "painting_landscape", 1.6f).HangSide("notices", false, 13.7f, 3.4f, 5.8f, 1f, 2.2f, "notice_board", 2.4f).Hang("fire", true, 0f, 10.2f, 11.6f, 1f, 2.4f, "floor_plan", 1.4f)
            .Thing("files", 12f, 0.05f, 13.65f, 0.65f, 1.5f, "filing_cabinet", 1.5f).Plant("plant", 8.7f, 0.4f).Cooler("water", 13.2f, 6.8f).HangSide("coats", true, 8.3f, 6f, 6.7f, 0.9f, 2f, "coat_mac", 1.1f);
        new Fitter(b, Records, y).Chair("chair", 1.4f, 3.3f, backNorth: true).Bin("bin", 0.3f, 4.2f).HangSide("shelf", false, 8f, 0.7f, 3.4f, 0.1f, 2.3f, "box_files", 2.2f).Thing("index", 6f, 8.4f, 7.9f, 8.95f, 1.5f, "card_index", 1.5f)
            .Show("files.boxes", 3f, 0.1f, 4.4f, 0.6f, 1.5f, 1.9f, "box_files", 0.7f).Show("desk.papers", 0.9f, 4.1f, 1.3f, 4.5f, 0.78f, 0.79f, "papers_loose", 0.6f).Lay("dropped", 4.4f, 5.2f, 5.2f, 6f, "papers_loose", 0.8f);
        Fitter side = new(b, TenEast, y);
        foreach (float x in (ReadOnlySpan<float>)[28.8f, 30.6f])
        {
            side.Chair($"chair.n{x:0.0}", x, 2.55f, backNorth: true).Chair($"chair.s{x:0.0}", x, 4.95f, backNorth: false).Show($"plate.{x:0.0}", x + 0.05f, 3.35f, x + 0.4f, 3.7f, 0.78f, 0.8f, "dinner_plate", 0.35f);
        }

        side.Show("table.papers", 29.6f, 4f, 30.2f, 4.6f, 0.78f, 0.79f, "news_rack", 0.6f).Thing("counter", 28.4f, 0.05f, 32f, 0.65f, 0.95f, "joinery", 1.2f).Show("counter.urn", 28.8f, 0.15f, 29.2f, 0.55f, 0.95f, 1.45f, "gun_silver", 0.5f)
            .Show("counter.food", 30.4f, 0.15f, 31.2f, 0.55f, 0.95f, 1.1f, "produce", 0.8f).Hang("rack", true, 0f, 33f, 34.6f, 0.9f, 2.1f, "news_rack", 1.6f).HangSide("picture", true, 26.3f, 3f, 4.6f, 1.2f, 2.2f, "painting_still", 1.6f)
            .Cooler("water", 35.6f, 5.2f).Plant("plant", 35.2f, 8.2f);
    }

    private static void DetailEleven(LevelBuilder b)
    {
        float y = FloorY(Operations);
        new Fitter(b, Room(Operations, "ante"), y).Chair("chair", 29f, 3.9f, backNorth: true, "cloth_black").Show("desk.set", 28.4f, 4.8f, 29f, 5.2f, 1.05f, 1.4f, "monitors", 0.6f).Phone("desk.phone", 29.6f, 4.9f, 1.05f)
            .Hang("map", true, 0f, 27.4f, 31f, 1f, 2.7f, "ship_chart", 3.6f).Hang("clock", true, 0f, 31.6f, 32.2f, 1.8f, 2.4f, "wall_clock", 0.6f).HangSide("coat.1", true, 26.3f, 1f, 1.7f, 0.9f, 2f, "greatcoat", 1.1f).HangSide("coat.2", true, 26.3f, 1.9f, 2.6f, 0.9f, 2f, "coat_mac", 1.1f)
            .HangSide("orders", true, 26.3f, 3.6f, 6f, 1f, 2.2f, "notice_board", 2.4f).Thing("lockers", 33.6f, 0.05f, 36f, 0.6f, 1.9f, "lockers", 1.9f).Hang("danger", false, BackZ1, 32.4f, 33.2f, 1.3f, 2.1f, "sign_danger", 0.8f);

        Fitter ops = new(b, Ops, y);
        foreach ((string name, float x) in (ReadOnlySpan<(string, float)>)[("1", 19.6f), ("2", 20.9f), ("3", 26f), ("4", 29.8f)])
        {
            ops.Chair($"chair.{name}", x, 20.9f, backNorth: false, "cloth_black");
        }

        // Screens along the consoles, and what the night shift has left on the map.
        foreach ((string name, float x) in (ReadOnlySpan<(string, float)>)[("1", 16.8f), ("2", 18.8f), ("3", 20.6f), ("4", 25.4f), ("5", 27.4f), ("6", 29.6f)])
        {
            ops.Show($"screen.{name}", x, 19.9f, x + 0.8f, 20.3f, 1.1f, 1.55f, "monitors", 0.8f);
        }

        ops.Hang("clock", true, FrontZ0, 26.6f, 27.2f, 1.8f, 2.4f, "wall_clock", 0.6f);

        ops.HangSide("files", true, 12.3f, 13f, 18f, 0.05f, 2.2f, "box_files", 2.15f).Show("table.phone.1", 19.5f, 15.4f, 19.8f, 15.6f, 0.92f, 1.02f, "meridian_phone", 0.3f).Show("table.phone.2", 25.2f, 15.8f, 25.5f, 16f, 0.92f, 1.02f, "meridian_phone", 0.3f)
            .Show("table.papers", 23.8f, 16f, 24.6f, 16.6f, 0.92f, 0.93f, "papers_loose", 0.8f).Show("table.file", 21.2f, 14.8f, 21.6f, 15.2f, 0.92f, 0.94f, "file_page", 0.4f).Cooler("water", 17.2f, 9.4f)
            .Bin("bin.1", 22.2f, 20f).Bin("bin.2", 31.2f, 20f).HangSide("wall.board", false, FX1, 19.4f, 22.6f, 0.9f, 2.5f, "ticker_board", 1.6f);
        new Fitter(b, Servers, y).Hang("vent.1", true, 0f, 16.6f, 17.8f, 1.7f, 2.5f, "vent_grille", 0.8f).Hang("vent.2", true, 0f, 22.2f, 23.4f, 1.7f, 2.5f, "vent_grille", 0.8f).HangSide("plan", true, 14f, 6.8f, 8.4f, 1f, 2.2f, "blueprint", 1.6f)
            .HangSide("danger", false, 26f, 5f, 5.8f, 1.3f, 2.1f, "sign_danger", 0.8f).Show("reels", 24.9f, 6.4f, 25.95f, 8f, 0f, 1.6f, "tape_drive", 1.4f);

        new Fitter(b, Room(Operations, "hall"), y).HangSide("notices", true, AX0, 10.6f, 13f, 1f, 2.2f, "notice_board", 2.4f).HangSide("map", false, 12f, 11.4f, 15.2f, 0.9f, 2.6f, "plans_map", 3.8f).Hang("clock", true, FrontZ0, 9f, 9.6f, 1.8f, 2.4f, "wall_clock", 0.6f)
            .Show("files.1.boxes", 7.4f, 13.05f, 8.8f, 13.55f, 1.5f, 1.9f, "box_files", 0.7f).Show("files.2.case", 6f, 21.05f, 6.9f, 21.55f, 1.5f, 1.85f, "luggage", 0.9f).Plant("plant", 11.3f, 23.1f).Cooler("water", 4f, 9.5f).Lay("dropped", 8.4f, 14f, 9.4f, 15f, "papers_loose", 1f);
        new Fitter(b, Room(Operations, "back"), y).Chair("chair.1", 10f, 2.4f, backNorth: true, "cloth_black").Chair("chair.2", 11.4f, 4.3f, backNorth: false, "cloth_black").Show("table.plate", 10.1f, 3.2f, 10.45f, 3.55f, 0.78f, 0.8f, "dinner_plate", 0.35f)
            .Show("table.cards", 11.2f, 3.4f, 11.8f, 3.9f, 0.78f, 0.79f, "papers_loose", 0.6f).Hang("rota", true, 0f, 9.6f, 12f, 1f, 2.2f, "notice_board", 2.4f).Hang("news", true, 0f, 6.4f, 8f, 0.9f, 2.1f, "news_rack", 1.6f)
            .Thing("lockers", 9.4f, 8.4f, 13f, 8.95f, 1.9f, "lockers", 1.9f).HangSide("coat.1", false, 13.7f, 2f, 2.7f, 0.9f, 2f, "greatcoat", 1.1f).HangSide("coat.2", false, 13.7f, 3f, 3.7f, 0.9f, 2f, "greatcoat", 1.1f).HangSide("coat.3", false, 13.7f, 4f, 4.7f, 0.9f, 2f, "coat_mac", 1.1f);
        new Fitter(b, Cables, y).Show("pipes.w", 0f, WellZ1 + Wall, 0.3f, Depth, 2.4f, Ceiling, "pipes", 1f).Show("pipes.e", 3.3f, WellZ1 + Wall, WestX1, Depth, 2.4f, Ceiling, "pipes", 1f).Show("reel.1", 2.8f, 20.6f, 3.5f, 21.3f, 0f, 0.7f, "tyre", 0.7f)
            .HangSide("plan", false, WestX1, 15.2f, 16.8f, 1f, 2.2f, "blueprint", 1.6f).HangSide("danger", false, WestX1, 19.2f, 20f, 1.3f, 2.1f, "sign_danger", 0.8f);
        new Fitter(b, Booth, y).HangSide("reels", false, Width, 14.8f, 18.8f, 0.1f, 2.3f, "box_files", 2.2f).HangSide("notice", true, EastX0, 20.4f, 21.6f, 1f, 2.2f, "manifest", 1.2f).Bin("bin", 39.5f, 21.4f).Lay("rug", 36.6f, 20.9f, 39.4f, 23.7f, "rug", 2.8f);
    }

    private static void DetailTwelve(LevelBuilder b)
    {
        float y = FloorY(VaultFloor);
        new Fitter(b, Room(VaultFloor, "entry"), y).Chair("chair", 11.4f, 2.7f, backNorth: true, "cloth_black").Show("desk.set", 10.8f, 3.6f, 11.6f, 4f, 1.05f, 1.45f, "monitors", 0.8f).Phone("desk.phone", 12.2f, 3.7f, 1.05f)
            .Hang("watch", true, 0f, 9.8f, 12.4f, 1f, 2.3f, "monitors", 1.3f).HangSide("keys", false, 13.7f, 2.4f, 3.6f, 1.2f, 2f, "key_board", 1.2f).HangSide("orders", false, 13.7f, 4.6f, 7f, 1f, 2.2f, "notice_board", 2.4f)
            .Hang("danger", false, BackZ1, 10f, 10.8f, 1.3f, 2.1f, "sign_danger", 0.8f).Hang("plan", true, 0f, 5.6f, 7.2f, 0.9f, 2.5f, "floor_plan", 1.6f).Lay("stripe", 8.2f, 8.1f, 9.8f, BackZ1, "hazard_stripes", 0.9f);
        Fitter armoury = new(b, Armoury, y);
        armoury.HangSide("rifles.2", false, 16f, 11f, 18.2f, 0.7f, 2.5f, "toolboard", 1.8f).Show("bench.work", 5.8f, 13.8f, 7.2f, 15.2f, 0.95f, 0.97f, "bench_clutter", 1.4f).Show("bench.case", 5.9f, 15.6f, 6.9f, 16.2f, 0.95f, 1.2f, "luggage", 1f)
            .Thing("shells", 12.6f, 9.36f, 15.6f, 9.9f, 1.6f, "crate_stencil", 0.8f).Thing("sacks", 14.8f, 22.9f, 15.9f, 23.9f, 0.9f, "sandbags", 1f).Show("cases.top", 4.2f, 18.4f, 5f, 19.6f, 1.2f, 1.6f, "cargo_case", 0.8f)
            .Hang("list", true, FrontZ0, 6f, 7.2f, 1f, 2.2f, "manifest", 1.2f).HangSide("danger", true, AX0, 10.4f, 11.2f, 1.3f, 2.1f, "sign_danger", 0.8f);
        new Fitter(b, Range, y).Show("sacks.w", 0f, 16.2f, 0.4f, 19.6f, 0f, 1f, "sandbags", 1f).HangSide("scores", true, 0f, 21f, 22.2f, 1f, 2.2f, "manifest", 1.2f).Hang("danger", false, Depth, 1.4f, 2.2f, 1.3f, 2.1f, "sign_danger", 0.8f)
            .Lay("line", 0f, 20.9f, WestX1, 21.05f, "bay_line", 0.8f).Show("spent", 1.1f, 20.45f, 1.7f, 20.75f, 1f, 1.12f, "brass", 0.4f);
        new Fitter(b, VaultLobby, y).HangSide("watch", true, 16.3f, 10.2f, 12.6f, 1f, 2.2f, "monitors", 1.2f).HangSide("orders", true, 16.3f, 15.4f, 17.8f, 1f, 2.2f, "notice_board", 2.4f).Hang("vent", false, Depth, 18.4f, 19.8f, 1.8f, 2.5f, "vent_grille", 0.7f)
            .HangSide("clock", false, 22f, 11.6f, 12.2f, 1.8f, 2.4f, "wall_clock", 0.6f).Show("block.2.log", 21f, 21.7f, 21.4f, 22.1f, 1.2f, 1.21f, "file_page", 0.4f).HangSide("danger.2", false, 22f, 19.4f, 20.2f, 1.3f, 2.1f, "sign_danger", 0.8f);

        // The wall of small locked boxes either side of the safe, and a building's plan that isn't this one's.
        new Fitter(b, Vault, y).HangSide("deposits.1", false, FX1, 11.7f, 15.2f, 0.1f, 2.4f, "mailboxes", 1.15f).HangSide("deposits.2", false, FX1, 17.3f, 21.3f, 0.1f, 2.4f, "mailboxes", 1.15f).HangSide("plan", true, 31.3f, 18.6f, 20.4f, 0.8f, 2.6f, "floor_plan", 1.8f)
            .Show("case", 31.5f, 12.2f, 32.5f, 12.9f, 0f, 0.5f, "luggage", 1f).Show("case.2", 31.6f, 12.3f, 32.3f, 12.8f, 0.5f, 0.85f, "cargo_case", 0.7f).Lay("stripe", 34.3f, 15.3f, 35.42f, 17.2f, "hazard_stripes", 0.9f);
        new Fitter(b, TwelveEast, y).Thing("lockers", 18.2f, 0.05f, 22.4f, 0.6f, 1.9f, "lockers", 1.9f).Thing("shelf", 31.4f, 0.05f, 34.4f, 0.6f, 1.6f, "crate_stencil", 0.8f).Hang("map", true, 0f, 24.4f, 28.4f, 0.9f, 2.6f, "ship_chart", 4f)
            .Hang("orders", false, BackZ1, 22f, 24.4f, 1f, 2.2f, "notice_board", 2.4f).Hang("tools", false, BackZ1, 25.4f, 29f, 0.7f, 2.5f, "toolboard", 1.8f).Hang("plan", false, BackZ1, 30.4f, 32.2f, 0.8f, 2.4f, "blueprint", 1.8f)
            .Show("cases.1.top", 23.8f, 2.6f, 25f, 3.8f, 1.2f, 1.6f, "cargo_case", 0.8f).Show("cases.2.top", 29.3f, 2.7f, 30.1f, 3.5f, 1.2f, 1.7f, "crate_stencil", 0.8f)
            .HangSide("coat.1", true, 14f, 3f, 3.7f, 0.9f, 2f, "greatcoat", 1.1f).HangSide("coat.2", true, 14f, 4f, 4.7f, 0.9f, 2f, "greatcoat", 1.1f).HangSide("clock", true, 14f, 6f, 6.6f, 1.8f, 2.4f, "wall_clock", 0.6f);
    }

    private static void DetailThirteen(LevelBuilder b)
    {
        float y = FloorY(Directors);
        new Fitter(b, Ante, y).Lay("rug", 25.4f, 2.4f, 30.2f, 7.2f, "rug", 4.8f).Thing("low", 25.4f, 3.4f, 26.2f, 5.2f, 0.42f, "wood_polished", 1.2f).Show("low.papers", 25.5f, 3.9f, 26.1f, 4.5f, 0.42f, 0.43f, "news_rack", 0.6f)
            .Chair("chair", 31.6f, 7.8f, backNorth: true, "cloth_red").Phone("desk.phone", 31f, 8.9f, 1.05f).Show("desk.papers", 32f, 8.8f, 32.5f, 9.3f, 1.05f, 1.06f, "file_page", 0.5f)
            .Hang("portrait.3", true, 0f, 32.6f, 34f, 1.1f, 2.5f, "painting_portrait", 1.4f).HangSide("landscape", true, 22.3f, 3f, 5.4f, 1f, 2.5f, "painting_landscape", 2.4f).Hang("still", false, 12f, 29.6f, 31.8f, 1f, 2.4f, "painting_still", 2.2f)
            .Thing("side", 23f, 11.4f, 25.8f, 11.95f, 0.95f, "wood_polished", 1.4f).Show("side.silver", 24f, 11.5f, 24.5f, 11.85f, 0.95f, 1.35f, "gun_silver", 0.5f).HangSide("clock", false, FX1, 6f, 6.6f, 1.8f, 2.4f, "wall_clock", 0.6f)
            .Plant("plant.2", 22.7f, 0.4f).Plant("plant.3", 35.3f, 0.4f);

        Fitter board = new(b, Board, y);
        for (int i = 0; i < 5; i++)
        {
            // A place laid for each of them: a chair either side, a paper to read and nobody there to read it.
            float x = 15.5f + i * 1.95f;
            board.Chair($"chair.n{i + 1}", x, 16f, backNorth: true, "cloth_black").Chair($"chair.s{i + 1}", x, 18.5f, backNorth: false, "cloth_black")
                .Show($"place.n{i + 1}", x + 0.05f, 16.7f, x + 0.4f, 17f, 0.8f, 0.81f, "file_plain", 0.35f).Show($"place.s{i + 1}", x + 0.05f, 18f, x + 0.4f, 18.3f, 0.8f, 0.81f, "file_plain", 0.35f);
        }

        // Curtains drawn back at every window the men come in by, and the founders along the inside wall.
        for (int i = 0; i < BoardWindows.Length; i++)
        {
            float x = BoardWindows[i];
            board.Hang($"curtain.{i + 1}.w", false, Depth, x - 0.6f, x - 0.02f, 0.1f, 2.9f, "cloth_red", 0.6f).Hang($"curtain.{i + 1}.e", false, Depth, x + BoardWindowWide + 0.02f, x + BoardWindowWide + 0.6f, 0.1f, 2.9f, "cloth_red", 0.6f);
        }

        board.Lay("rug", 17.1f, 14.6f, 22.9f, 20.4f, "rug", 5.8f).Hang("portrait.1", true, 12.3f, 14f, 15.4f, 1.1f, 2.5f, "painting_portrait", 1.4f).Hang("portrait.2", true, 12.3f, 17.3f, 18.7f, 1.1f, 2.5f, "painting_portrait", 1.4f)
            .Hang("portrait.3", true, 12.3f, 20.8f, 22.2f, 1.1f, 2.5f, "painting_portrait", 1.4f).Hang("landscape", true, 12.3f, 23.4f, 25.8f, 1f, 2.5f, "painting_landscape", 2.4f).Show("side.silver", 16.4f, 12.45f, 17f, 12.85f, 1f, 1.4f, "gun_silver", 0.5f)
            .Show("side.glasses", 18.6f, 12.45f, 19.6f, 12.85f, 1f, 1.2f, "glass", 0.4f).Show("table.phone", 19.8f, 17.3f, 20.2f, 17.6f, 0.8f, 0.92f, "meridian_phone", 0.4f).Plant("plant.1", 10.8f, 22.9f).Plant("plant.2", 29f, 22.9f);

        new Fitter(b, ThirteenWest, y).Lay("rug", 12.4f, 3f, 17.4f, 8f, "rug", 5f).Chair("chair", 14.8f, 3.2f, backNorth: true, "cloth_red").Phone("desk.phone", 14f, 4.4f, 0.8f).Show("desk.papers", 15.2f, 4.3f, 15.8f, 4.9f, 0.8f, 0.81f, "papers_loose", 0.6f)
            .Hang("portrait.1", true, 0f, 6f, 7.4f, 1.1f, 2.5f, "painting_portrait", 1.4f).Hang("map", true, 0f, 18.2f, 21f, 0.9f, 2.4f, "ship_chart", 2.8f).HangSide("landscape", false, 22f, 4f, 6.4f, 1f, 2.5f, "painting_landscape", 2.4f)
            .Thing("bar", 15f, 11.4f, 18f, 11.95f, 1f, "wood_polished", 1.4f).Show("bar.bottles", 15.4f, 11.5f, 17.4f, 11.9f, 1f, 1.5f, "wine_rack", 0.6f).Hang("still", false, 12f, 6f, 8.2f, 1f, 2.4f, "painting_still", 2.2f)
            .Thing("low", 19f, 5.2f, 21f, 5.9f, 0.42f, "wood_polished", 1.2f).Show("low.papers", 19.6f, 5.3f, 20.2f, 5.8f, 0.42f, 0.43f, "news_rack", 0.6f).Plant("plant.1", 21.1f, 0.4f).Plant("plant.2", 21.1f, 11.1f);
    }

    private static void DetailRoof(LevelBuilder b)
    {
        // Boxes that hum, the pipes between them, and rain that has stood since the afternoon.
        Fitter roof = new(b, RoofMain, FloorY(Roof));
        roof.Show("pipe.1", 13f, 4.2f, 26f, 4.5f, 0.1f, 0.4f, "pipes", 0.6f).Show("pipe.2", 18.2f, 18.4f, 18.5f, 23.9f, 0f, 0.3f, "pipes", 0.6f).Show("pipe.feet", 19.4f, 4.25f, 19.6f, 4.45f, 0f, 0.1f, "concrete_wall", 0.4f)
            .Show("plant.1.vent", 10.4f, 6f, 12.6f, 6.04f, 0.5f, 1.7f, "vent_grille", 1.2f).Show("plant.2.vent", 17.4f, 15.36f, 19.6f, 15.4f, 0.5f, 1.7f, "vent_grille", 1.2f).Show("plant.4.danger", 31.1f, 15.96f, 31.9f, 16f, 1f, 1.8f, "sign_danger", 0.8f)
            .Lay("wet.1", 13f, 12f, 16f, 14.6f, "puddle", 3f).Lay("wet.2", 27f, 11.6f, 29.4f, 13.8f, "puddle", 2.4f).Lay("wet.3", 34f, 3.4f, 36f, 5.2f, "puddle", 2f);
    }
}
