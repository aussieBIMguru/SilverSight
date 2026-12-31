using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the public rooms: desks, seats, shops and signs, set out so that every way through is wide enough for a crowd
// that is running the other way.
public static partial class Airport
{
    private enum Wall
    {
        North, South, West, East,
    }

    /// <summary>Puts things in one room: places are the world's own X and Z, heights above its floor.</summary>
    /// <param name="b">The builder.</param>
    /// <param name="room">Which room.</param>
    /// <param name="tag">What sets these ids apart from another lot in the same room.</param>
    private sealed class Fitter(LevelBuilder b, string room, string tag = "fit")
    {
        private readonly RoomDef _room = b.RoomOf(room) ?? throw new InvalidOperationException($"no room '{room}' to furnish");
        private int _count;

        /// <summary>Something to walk round, and to get behind.</summary>
        public Fitter Solid(float x0, float z0, float x1, float z1, float high, string texture, float metres = 1f, float from = 0f)
        {
            b.Prop($"{room}.{tag}.{++_count}", room, new Vector3(x0, _room.FloorY + from, z0), new Vector3(x1, _room.FloorY + high, z1), texture, metres);
            return this;
        }

        /// <summary>Something only looked at.</summary>
        public Fitter Show(float x0, float z0, float x1, float z1, float from, float to, string texture, float metres = 1f)
        {
            b.Scenery($"{room}.{tag}.{++_count}", room, new Vector3(x0, _room.FloorY + from, z0), new Vector3(x1, _room.FloorY + to, z1), texture, metres);
            return this;
        }

        /// <summary>Something flat on a wall, <paramref name="at"/> along it to its middle.</summary>
        public Fitter Hang(Wall wall, float at, float wide, float from, float to, string texture, float metres = 0f, float thick = 0.04f)
        {
            Vector2 low = _room.Outline[0], high = _room.Outline[2];
            float size = metres > 0f ? metres : MathF.Max(wide, to - from), a = at - wide / 2f, z = at + wide / 2f;
            return wall switch
            {
                Wall.North => Show(a, low.Y, z, low.Y + thick, from, to, texture, size),
                Wall.South => Show(a, high.Y - thick, z, high.Y, from, to, texture, size),
                Wall.West => Show(low.X, a, low.X + thick, z, from, to, texture, size),
                _ => Show(high.X - thick, a, high.X, z, from, to, texture, size),
            };
        }

        /// <summary>A lit sign hung from the roof on two rods, a quarter as high as it is wide, read from both sides.</summary>
        public Fitter Sign(float x, float z, float wide, float from, string texture, bool alongX = true)
        {
            float half = wide / 2f, high = wide / 4f, roof = _room.CeilingY - _room.FloorY;
            const float thin = 0.06f, rod = 0.03f;
            foreach (float at in (float[])[-half + 0.2f, half - 0.2f])
            {
                float rx = alongX ? x + at : x, rz = alongX ? z : z + at;
                Show(rx - rod, rz - rod, rx + rod, rz + rod, from + high, roof, "metal_panel");
            }

            return alongX ? Show(x - half, z - thin, x + half, z + thin, from, from + high, texture, wide) : Show(x - thin, z - half, x + thin, z + half, from, from + high, texture, wide);
        }

        /// <summary>Tubes of light on the ceiling: the glass is drawn, the light is under it.</summary>
        public Fitter Strips(Vector3 colour, float reach, float drop, params (float X, float Z)[] at)
        {
            float roof = _room.CeilingY - _room.FloorY;
            foreach ((float x, float z) in at)
            {
                Show(x - 0.9f, z - 0.14f, x + 0.9f, z + 0.14f, roof - 0.07f, roof, "lamp_white_glow", 1.8f);
                b.BareLamp($"{room}.{tag}.lamp.{++_count}", room, new Vector3(x, _room.CeilingY - drop, z), colour, reach);
            }

            return this;
        }

        /// <summary>A row of seats along X, facing north or south: a rail, cushions and a low back.</summary>
        public Fitter Seats(float x0, float x1, float z, bool facingNorth, string cloth = "cloth_slate")
        {
            float back = facingNorth ? z + 0.22f : z - 0.3f;
            return Solid(x0, z - 0.24f, x1, z + 0.24f, 0.45f, cloth, 0.6f).Solid(x0, back, x1, back + 0.08f, 0.92f, cloth, 0.6f, 0.45f)
                .Show(x0 - 0.05f, z - 0.24f, x0, z + 0.24f, 0f, 0.66f, "metal_panel").Show(x1, z - 0.24f, x1 + 0.05f, z + 0.24f, 0f, 0.66f, "metal_panel");
        }

        /// <summary>A square column to the roof, with a skirting.</summary>
        public Fitter Column(float x, float z, float half = 0.45f, string texture = "marble_wall") =>
            Solid(x - half, z - half, x + half, z + half, _room.CeilingY - _room.FloorY, texture, 2f).Show(x - half - 0.03f, z - half - 0.03f, x + half + 0.03f, z + half + 0.03f, 0f, 0.18f, "marble_dark", 1f);

        /// <summary>A plant in a pot.</summary>
        public Fitter Plant(float x, float z) => Solid(x - 0.24f, z - 0.24f, x + 0.24f, z + 0.24f, 0.5f, "marble_dark", 0.6f).Show(x - 0.42f, z - 0.42f, x + 0.42f, z + 0.42f, 0.5f, 1.7f, "fern", 0.9f);

        /// <summary>A bin.</summary>
        public Fitter Bin(float x, float z) => Solid(x - 0.2f, z - 0.2f, x + 0.2f, z + 0.2f, 0.8f, "metal_panel", 0.8f);

        /// <summary>A small table with a cloth of light on it.</summary>
        public Fitter Table(float x, float z, float half = 0.4f, string top = "wood_polished") => Solid(x - half, z - half, x + half, z + half, 0.74f, top, 0.9f, 0.68f).Show(x - 0.06f, z - 0.06f, x + 0.06f, z + 0.06f, 0f, 0.68f, "metal_panel");

        /// <summary>A stool or plain chair to sit on.</summary>
        public Fitter Chair(float x, float z, string cloth = "cloth_red") => Solid(x - 0.23f, z - 0.23f, x + 0.23f, z + 0.23f, 0.45f, cloth, 0.6f);

        /// <summary>Half the width and depth of a kind of bag, how tall it is, and what it looks like.</summary>
        public static (float W, float D, float H, string Texture) BagOf(int kind) => kind switch
        {
            0 => (0.34f, 0.22f, 0.48f, "luggage_blue"), 1 => (0.3f, 0.24f, 0.4f, "luggage"), 2 => (0.36f, 0.2f, 0.56f, "luggage_grey"), _ => (0.3f, 0.26f, 0.44f, "luggage_green"),
        };

        /// <summary>Bags in a heap, or on a belt.</summary>
        public Fitter Bags(float from, params (float X, float Z, int Kind)[] at)
        {
            foreach ((float x, float z, int kind) in at)
            {
                (float w, float d, float h, string texture) = BagOf(kind);
                Solid(x - w, z - d, x + w, z + d, from + h, texture, w * 2f, from);
            }

            return this;
        }
    }

    private static void FurnishPublic(LevelBuilder b)
    {
        Fitter At(string room) => new(b, room);

        // The road: a taxi rank, a kerb, and the sign over the doors.
        At(Forecourt).Show(0f, 40.02f, 30f, 41.8f, 0f, 0.03f, "paving_wet", 2f).Show(10f, 41.75f, 20f, 41.85f, 0f, 0.05f, "bay_line", 1f)
            .Hang(Wall.North, 15f, 7.2f, 2.75f, 3.35f, "sign_airport_glow", 2.4f, 0.1f)
            .Solid(3f, 44.4f, 7.2f, 46.2f, 0.95f, "car_side", 4.2f, 0.25f).Solid(4f, 44.6f, 6.4f, 46f, 1.5f, "car_glass", 2.4f, 0.95f).Show(3.4f, 44.35f, 4f, 46.25f, 0f, 0.6f, "tyre", 0.6f).Show(6.2f, 44.35f, 6.8f, 46.25f, 0f, 0.6f, "tyre", 0.6f)
            .Solid(23f, 44.4f, 27.4f, 46.2f, 0.95f, "car_side", 4.2f, 0.25f).Solid(24f, 44.6f, 26.4f, 46f, 1.5f, "car_glass", 2.4f, 0.95f).Show(23.4f, 44.35f, 24f, 46.25f, 0f, 0.6f, "tyre", 0.6f).Show(26.4f, 44.35f, 27f, 46.25f, 0f, 0.6f, "tyre", 0.6f)
            .Bin(12f, 41f).Bin(18.2f, 41f)
            .Column(10.4f, 41.4f, 0.22f, "concrete_wall").Column(19.6f, 41.4f, 0.22f, "concrete_wall")
            .Show(4.8f, 44.9f, 5.6f, 45.1f, 1.5f, 1.7f, "sign_taxi_glow", 0.8f).Show(24.8f, 44.9f, 25.6f, 45.1f, 1.5f, 1.7f, "sign_taxi_glow", 0.8f)
            .Show(7.2f, 44.55f, 7.23f, 44.85f, 0.55f, 0.75f, "lamp_white_glow", 0.3f).Show(7.2f, 45.75f, 7.23f, 46.05f, 0.55f, 0.75f, "lamp_white_glow", 0.3f).Show(22.97f, 44.55f, 23f, 44.85f, 0.55f, 0.75f, "lamp_red_glow", 0.3f).Show(22.97f, 45.75f, 23f, 46.05f, 0.55f, 0.75f, "lamp_red_glow", 0.3f)

            // The road goes under the building at both ends, behind a barrier; the car park opposite has its lights on.
            .Hang(Wall.West, 45.4f, 6.4f, 0f, 2.9f, "gun_black", 2f).Hang(Wall.East, 45.4f, 6.4f, 0f, 2.9f, "gun_black", 2f)
            .Show(0.1f, 42.4f, 0.25f, 48.4f, 0.8f, 1f, "hazard_stripes", 0.8f).Show(29.75f, 42.4f, 29.9f, 48.4f, 0.8f, 1f, "hazard_stripes", 0.8f).Hang(Wall.South, 15f, 27f, 0.5f, 3.2f, "terminal_night_glow", 2.7f);

        // The hall with the tickets.
        Fitter desks = At(CheckIn);
        for (int i = 0; i < 5; i++)
        {
            float x = 2.5f + i * 4.6f;
            desks.Solid(x, 16.6f, x + 3.2f, 17.4f, 1.1f, "marble_dark", 1.6f).Show(x, 16.55f, x + 3.2f, 17.45f, 1.1f, 1.15f, "wood_polished", 1f).Show(x + 0.3f, 16.8f, x + 0.75f, 17.1f, 1.15f, 1.5f, "monitors_dark", 0.5f)
                .Show(x + 3.25f, 15.6f, x + 4.25f, 17.4f, 0f, 0.35f, "belt_rubber", 1f).Sign(x + 1.6f, 17f, 2.4f, 2.7f, "sign_checkin_glow");
        }

        desks.Show(0.4f, 14.05f, 29.6f, 14.1f, 0f, 1f, "metal_panel", 2f).Hang(Wall.North, 15f, 6.6f, 3.7f, 5.9f, "board_flights_glow", 2.2f, 0.1f)
            .Column(8f, 28f).Column(22f, 28f).Seats(4.5f, 11.5f, 36.6f, true).Seats(18.6f, 25.6f, 36.6f, true)
            .Solid(0.76f, 24.6f, 1.24f, 31.4f, 0.45f, "cloth_slate", 0.6f).Solid(0.62f, 24.6f, 0.76f, 31.4f, 0.92f, "cloth_slate", 0.6f, 0.45f)
            .Sign(26f, 25.4f, 3.2f, 2.9f, "sign_customs_glow", alongX: false).Hang(Wall.East, 25.4f, 3.6f, 3f, 3.9f, "sign_customs_glow", 3.6f)
            .Hang(Wall.West, 20f, 1.4f, 1.1f, 2.5f, "poster_seaside").Hang(Wall.West, 34f, 1.4f, 1.1f, 2.5f, "poster_zoo").Hang(Wall.East, 33f, 1.6f, 1f, 2.6f, "poster_haven").Hang(Wall.East, 19f, 1f, 1.5f, 2.5f, "wall_clock")
            .Plant(1f, 22f).Plant(29.2f, 28.4f).Plant(29.2f, 30.6f).Plant(1f, 38.8f).Bin(12.4f, 36.6f).Bin(28f, 20.4f)
            .Bags(0f, (3.4f, 19.6f, 0), (14.2f, 20.4f, 1), (23.3f, 19.2f, 2), (23.4f, 19.9f, 3), (5.4f, 37.8f, 1), (20f, 37.8f, 0));
        for (int i = 0; i < 4; i++)
        {
            // Ropes to queue between.
            float x = 1.9f + i * 4.6f + 4.2f;
            desks.Show(x - 0.03f, 18.4f, x + 0.03f, 18.46f, 0f, 1f, "brass", 0.3f).Show(x - 0.03f, 21f, x + 0.03f, 21.06f, 0f, 1f, "brass", 0.3f).Show(x - 0.02f, 18.46f, x + 0.02f, 21f, 0.86f, 0.92f, "cloth_red", 0.5f);
        }

        // Customs. The belt runs through the machine in the wall, too low to crawl through and too full to try.
        const string steel = "metal_panel";
        At(CustomsNear).Solid(36.2f, 27.2f, 40f, 28.4f, BeltHigh - 0.02f, steel, 1f).Show(36.2f, 27.35f, 40f, 28.25f, BeltHigh - 0.02f, BeltHigh, "belt_rubber", 1f)
            .Solid(38.7f, 27f, 40f, 28.6f, 1.95f, steel, 1.6f, 1.45f).Solid(38.7f, 27f, 40f, 27.2f, 1.45f, steel, 1f).Solid(38.7f, 28.4f, 40f, 28.6f, 1.45f, steel, 1f)
            .Show(38.66f, 27.2f, 38.7f, 28.4f, 1.06f, 1.45f, "cloth_black", 0.6f).Solid(35.4f, 30.8f, 38.6f, 31.6f, 0.9f, "marble_dark", 1.4f).Show(37f, 31f, 37.7f, 31.5f, 0.9f, 1.4f, "trial_xray", 0.7f)
            .Hang(Wall.East, 21.4f, 1.8f, 1.1f, 2.9f, "notice_customs").Hang(Wall.North, 35f, 1.8f, 1.1f, 2.9f, "notice_customs").Sign(36.6f, 25.4f, 2.8f, 2.75f, "sign_departures_glow", alongX: false)
            .Hang(Wall.South, 34f, 1.4f, 1f, 2.4f, "poster_umbrella").Plant(31f, 18.8f).Plant(31f, 33.2f)
            .Show(33f, 23.6f, 39.4f, 23.64f, 0.86f, 0.92f, "cloth_red", 0.5f).Show(33f, 23.59f, 33.06f, 23.65f, 0f, 1f, "brass", 0.3f).Show(36.2f, 23.59f, 36.26f, 23.65f, 0f, 1f, "brass", 0.3f).Show(39.4f, 23.59f, 39.46f, 23.65f, 0f, 1f, "brass", 0.3f);

        // The arch, stood out from the wall so that it looks like one; trays waiting at the head of the belt, and where to stand to use them.
        At(CustomsNear).Solid(39.2f, 24.35f, 39.8f, 24.65f, 2.3f, steel, 1.2f).Solid(39.2f, 26.15f, 39.8f, 26.45f, 2.3f, steel, 1.2f).Show(39.2f, 24.35f, 39.8f, 26.45f, 2.3f, 2.62f, "gun_steel", 1.2f)
            .Show(39.15f, 25.1f, 39.2f, 25.7f, 2.38f, 2.54f, "lamp_green_glow", 0.6f).Show(36.24f, 27.45f, 36.8f, 28.15f, BeltHigh, BeltHigh + 0.05f, steel).Show(36.27f, 27.48f, 36.77f, 28.12f, BeltHigh + 0.06f, BeltHigh + 0.11f, steel).Show(36.24f, 27.45f, 36.8f, 28.15f, BeltHigh + 0.12f, BeltHigh + 0.17f, steel)
            .Show(34.9f, 27.2f, 36.1f, 28.4f, 0f, 0.012f, "hazard_stripes", 0.6f);
        At("customs.belt").Solid(40f, 27f, 40.8f, 28.6f, BeltHigh, steel, 1f).Solid(40f, 27f, 40.8f, 28.6f, 2f, steel, 1.6f, 1.45f);
        At(CustomsFar).Solid(40.8f, 27.2f, 45.6f, 28.4f, BeltHigh - 0.02f, steel, 1f).Show(40.8f, 27.35f, 45.6f, 28.25f, BeltHigh - 0.02f, BeltHigh, "belt_rubber", 1f)
            .Solid(40.8f, 27f, 42f, 28.6f, 1.95f, steel, 1.6f, 1.45f).Solid(40.8f, 27f, 42f, 27.2f, 1.45f, steel, 1f).Solid(40.8f, 28.4f, 42f, 28.6f, 1.45f, steel, 1f).Show(42f, 27.2f, 42.04f, 28.4f, 1.06f, 1.45f, "cloth_black", 0.6f)
            .Solid(45.6f, 30.4f, 49.4f, 31.2f, 0.95f, "marble_dark", 1.4f).Hang(Wall.East, 26f, 2.8f, 2.7f, 3.4f, "sign_departures_glow", 2.8f).Hang(Wall.South, 48.4f, 1.2f, 1.1f, 2.3f, "notice_no_entry")
            .Hang(Wall.North, 46f, 1.6f, 1f, 2.6f, "poster_seaside").Solid(43f, 18.4f, 48f, 18.9f, 0.45f, "cloth_slate", 0.6f).Bin(49.4f, 19f);

        // Where the couriers are taken: four chairs and a clock.
        At(CustomsOffice).Hang(Wall.East, 40.6f, 1.6f, 1f, 2.6f, "notice_customs").Hang(Wall.West, 40f, 2f, 1.2f, 2.4f, "notice_board").Show(43.7f, 41.4f, 44.2f, 41.8f, 0.74f, 1.1f, "monitors_dark", 0.5f).Hang(Wall.North, 42.6f, 2.4f, 0f, 2.2f, "box_files", 1.4f, 0.4f).Bags(0f, (49.2f, 42.4f, 1))
            .Table(44f, 41.6f, 0.6f, "desk_green").Chair(42.6f, 41.6f).Chair(48.6f, 36f).Chair(48.6f, 37f).Chair(48.6f, 38f).Hang(Wall.West, 37f, 0.7f, 1.7f, 2.4f, "wall_clock").Hang(Wall.South, 47f, 2f, 0f, 2f, "filing_cabinet", 1f, 0.5f);

        FurnishHall(b);
        FurnishShops(b);
        FurnishLounges(b);
    }

    private static void FurnishHall(LevelBuilder b)
    {
        Fitter west = new(b, HallWest), east = new(b, HallEast);
        foreach ((Fitter hall, float x0, float x1) in ((Fitter, float, float)[])[(west, 54f, 61f), (west, 65.6f, 72.6f), (east, 77.4f, 84.4f), (east, 88.4f, 95.4f)])
        {
            // Back to back, one row for the window and one for the board.
            hall.Seats(x0, x1, 13f, true).Seats(x0, x1, 14f, false).Bin(x0 - 0.7f, 13.5f);
        }

        // A banner down each column, a colour to each half.
        foreach ((Fitter hall, float x, string cloth) in ((Fitter, float, string)[])[(west, 57f, "cloth_teal"), (west, 69f, "cloth_teal"), (east, 81f, "cloth_berry"), (east, 93f, "cloth_berry")])
        {
            foreach (float z in (float[])[21f, 36f])
            {
                hall.Show(x - 0.34f, z - 0.5f, x + 0.34f, z + 0.5f, 3f, 5.8f, cloth, 1.4f);
            }
        }

        west.Column(57f, 21f).Column(69f, 21f).Column(57f, 36f).Column(69f, 36f)
            .Solid(60f, 28.4f, 64f, 29.2f, 1.05f, "marble_dark", 1.6f).Show(59.95f, 28.35f, 64.05f, 29.25f, 1.05f, 1.1f, "wood_polished", 1f).Show(60.6f, 28.6f, 61.1f, 29f, 1.1f, 1.45f, "monitors_dark", 0.5f)
            .Sign(62f, 28.8f, 3.2f, 3f, "sign_information_glow").Sign(74f, 32f, 4f, 3.5f, "sign_lounges_glow", alongX: false)
            .Show(70.2f, 26f, 75f, 26.2f, 3.9f, 6.3f, "board_flights_glow", 2.4f).Show(70f, 25.96f, 75f, 26.24f, 6.3f, 7f, "metal_panel", 1f)
            .Solid(50.5f, 16.4f, 51.5f, 17.8f, 0.95f, "gate_mesh", 0.95f).Solid(50.5f, 18.1f, 51.5f, 19.5f, 0.95f, "gate_mesh", 0.95f)
            .Hang(Wall.West, 38f, 1.8f, 1f, 2.8f, "poster_haven").Hang(Wall.West, 14f, 1.8f, 1f, 2.8f, "poster_zoo").Hang(Wall.West, 26f, 2.4f, 3.1f, 3.7f, "sign_customs_glow", 2.4f)
            .Hang(Wall.South, 57.5f, 3.6f, 2.85f, 3.75f, "sign_books_glow", 3.6f, 0.08f).Hang(Wall.South, 69.5f, 3.6f, 2.85f, 3.75f, "sign_hats_glow", 3.6f, 0.08f)
            .Plant(51.2f, 22.4f).Plant(51.2f, 29.6f).Plant(63.6f, 43f).Plant(51.2f, 42.8f).Solid(66f, 40.4f, 68f, 41.4f, 1.5f, "news_rack", 1.5f)
            .Bags(0f, (59.6f, 11.9f, 0), (55.6f, 12.1f, 2), (66.6f, 15.2f, 1), (71.2f, 30.2f, 3), (63.2f, 27.2f, 0));
        east.Column(81f, 21f).Column(93f, 21f).Column(81f, 36f).Column(93f, 36f)
            .Show(75f, 26f, 77.4f, 26.2f, 3.9f, 6.3f, "board_flights_glow", 2.4f).Show(75f, 25.96f, 77.6f, 26.24f, 6.3f, 7f, "metal_panel", 1f)

            // A stall for people who have forgotten something.
            .Solid(88f, 37f, 90.4f, 38.4f, 1.05f, "wood_polished", 1.2f).Show(88f, 37.1f, 90.4f, 38.3f, 1.05f, 1.45f, "news_rack", 1.2f).Show(87.8f, 36.8f, 90.6f, 38.6f, 2.4f, 2.8f, "cloth_red", 0.8f)
            .Show(88f, 37f, 88.08f, 37.08f, 1.05f, 2.4f, "brass", 0.3f).Show(90.32f, 37f, 90.4f, 37.08f, 1.05f, 2.4f, "brass", 0.3f).Show(88f, 38.32f, 88.08f, 38.4f, 1.05f, 2.4f, "brass", 0.3f).Show(90.32f, 38.32f, 90.4f, 38.4f, 1.05f, 2.4f, "brass", 0.3f)
            .Hang(Wall.East, 17f, 3.6f, 3.2f, 4.1f, "sign_lounges_glow", 3.6f).Hang(Wall.East, 35f, 3.6f, 3.2f, 4.1f, "sign_lounges_glow", 3.6f)
            .Hang(Wall.South, 94f, 2.4f, 2.45f, 3.05f, "sign_staff_only", 2.4f).Hang(Wall.South, 97.2f, 1.2f, 1.1f, 2.3f, "notice_staff").Hang(Wall.East, 26f, 1f, 2.4f, 3.4f, "wall_clock").Hang(Wall.East, 10f, 1.6f, 1f, 2.6f, "poster_tea")
            .Hang(Wall.South, 91.2f, 0.9f, 0.6f, 2f, "phone_box", 1.4f, 0.25f).Hang(Wall.South, 89.9f, 0.9f, 0.6f, 2f, "phone_box", 1.4f, 0.25f)
            .Hang(Wall.South, 82.5f, 3.6f, 2.85f, 3.75f, "sign_cafe_glow", 3.6f, 0.08f).Plant(99.2f, 21f).Plant(99.2f, 31f).Plant(99.2f, 42.8f).Solid(97.6f, 27f, 99.4f, 28f, 1.9f, "ticket_machine", 1.9f)
            .Bags(0f, (78.4f, 11.9f, 1), (83f, 15.2f, 2), (92f, 12f, 0), (77.4f, 30.4f, 1), (90.6f, 41.9f, 3));
    }

    private static void FurnishShops(LevelBuilder b)
    {
        new Fitter(b, ShopBooks).Hang(Wall.South, 59.5f, 6f, 0.2f, 2.4f, "bookshelf", 2.2f, 0.35f).Hang(Wall.East, 48.6f, 6f, 0.2f, 2.4f, "bookshelf", 2.2f, 0.35f)
            .Solid(52.4f, 49.8f, 56f, 50.5f, 1f, "marble_dark", 1.4f).Solid(56.6f, 47.6f, 59.6f, 48.4f, 1.3f, "news_rack", 1.3f).Hang(Wall.West, 47f, 3f, 0.4f, 2.2f, "news_rack", 1.6f, 0.3f);
        new Fitter(b, ShopHats).Hang(Wall.South, 71f, 6.3f, 0.2f, 2.3f, "shelf_hats", 2.1f, 0.4f).Hang(Wall.East, 47f, 4.2f, 0.2f, 2.3f, "shelf_hats", 2.1f, 0.35f).Solid(64.4f, 49.8f, 68f, 50.5f, 1f, "marble_dark", 1.4f)
            .Table(69.4f, 48.9f, 0.6f).Show(69.1f, 48.6f, 69.7f, 49.2f, 0.74f, 1.02f, "hat_bush", 0.6f).Hang(Wall.West, 47f, 1f, 0.5f, 2.2f, "window_pane", 1.8f).Plant(74.2f, 52.2f);
        new Fitter(b, Cafe).Solid(79f, 50.2f, 88f, 50.9f, 1.1f, "wood_polished", 1.4f).Show(79f, 50.15f, 88f, 50.95f, 1.1f, 1.15f, "marble_wall", 1.4f).Hang(Wall.South, 84f, 7f, 1f, 2.4f, "shelf_bar", 1.4f, 0.3f).Table(82.4f, 48f).Chair(81.45f, 48f).Chair(83.35f, 48f).Plant(76.6f, 52.4f)
            .Show(80f, 50.3f, 81f, 50.8f, 1.15f, 1.55f, "brass", 0.6f).Show(84.4f, 50.3f, 86f, 50.8f, 1.15f, 1.35f, "produce", 0.8f)
            .Table(78.4f, 47.5f).Chair(78.4f, 46.55f).Chair(78.4f, 48.45f).Table(86.4f, 47.5f).Chair(86.4f, 46.55f).Chair(86.4f, 48.45f).Hang(Wall.West, 48f, 1.6f, 1f, 2.6f, "poster_tea").Hang(Wall.East, 48f, 1.6f, 1f, 2.6f, "painting_still");
    }

    private static void FurnishLounges(LevelBuilder b)
    {
        new Fitter(b, LoungeNorth).Seats(103.4f, 110.8f, 14f, true, "cloth_teal").Seats(103.4f, 110.8f, 19.6f, true, "cloth_teal").Table(107f, 16.8f, 0.5f)
            .Solid(112.6f, 20.4f, 115.4f, 21.2f, 1.05f, "marble_dark", 1.4f).Hang(Wall.East, 21.4f, 4.2f, 1.6f, 3f, "board_flights_glow", 1.4f, 0.1f).Hang(Wall.East, 17.2f, 1.6f, 0f, 2.3f, "door_metal", 2.3f, 0.06f).Hang(Wall.East, 17.2f, 2f, 2.45f, 2.95f, "sign_gate_one_glow", 2f).Hang(Wall.South, 107f, 2.4f, 0.9f, 2.7f, "painting_landscape").Hang(Wall.East, 14f, 1.6f, 1f, 2.6f, "poster_umbrella")
            .Plant(101f, 24.2f).Plant(115.2f, 24.2f).Plant(115.2f, 9.9f).Bags(0f, (105.6f, 13.1f, 2), (108.2f, 18.6f, 0));
        new Fitter(b, LoungeSouth).Seats(103.4f, 112f, 31f, true, "cloth_berry").Seats(103.4f, 110f, 36.6f, true, "cloth_berry").Table(107f, 33.8f, 0.5f).Solid(114.4f, 30f, 115.4f, 38f, 1.1f, "wood_polished", 1.4f)
            .Hang(Wall.East, 34f, 7f, 1.3f, 2.7f, "wine_rack", 1.4f, 0.3f).Hang(Wall.South, 106f, 2.4f, 0.9f, 2.7f, "painting_landscape").Hang(Wall.North, 107f, 3.2f, 1.2f, 2.8f, "board_flights_glow", 1.6f, 0.1f).Hang(Wall.South, 112f, 1.6f, 0f, 2.3f, "door_metal", 2.3f, 0.06f).Hang(Wall.South, 112f, 2f, 2.45f, 2.95f, "sign_gate_two_glow", 2f)
            .Sign(114.2f, 34f, 2f, 2.6f, "sign_bar_glow", alongX: false).Chair(113.7f, 31.4f).Chair(113.7f, 32.8f).Chair(113.7f, 35.2f).Chair(113.7f, 36.6f)
            .Plant(101f, 27.9f).Plant(115.2f, 42.2f).Bags(0f, (106.8f, 30.1f, 1), (105.6f, 35.8f, 3));
    }
}
