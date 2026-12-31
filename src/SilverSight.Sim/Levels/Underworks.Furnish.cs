using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the finished rooms: a shelter for a few hundred people who have paid for it, half moved into. Each room holds
// what it is for, and what says who built it.
public static partial class Underworks
{
    /// <summary>Puts things in one room: places are the world's own X and Z, heights above its floor.</summary>
    private sealed class Fitter(LevelBuilder b, string room)
    {
        private readonly RoomDef _room = b.RoomOf(room) ?? throw new InvalidOperationException($"no room '{room}' to furnish");
        private int _count;

        /// <summary>Something to walk round, and to get behind.</summary>
        public Fitter Solid(float x0, float z0, float x1, float z1, float high, string texture, float metres = 1f, float from = 0f)
        {
            b.Prop($"{room}.fit.{++_count}", room, new Vector3(x0, _room.FloorY + from, z0), new Vector3(x1, _room.FloorY + high, z1), texture, metres);
            return this;
        }

        /// <summary>Something only looked at.</summary>
        public Fitter Show(float x0, float z0, float x1, float z1, float from, float to, string texture, float metres = 1f)
        {
            b.Scenery($"{room}.fit.{++_count}", room, new Vector3(x0, _room.FloorY + from, z0), new Vector3(x1, _room.FloorY + to, z1), texture, metres);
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

        /// <summary>Tubes of light on the ceiling: the glass is drawn, the light is just under it.</summary>
        public Fitter Strips(Vector3 colour, float reach, params (float X, float Z)[] at)
        {
            foreach ((float x, float z) in at)
            {
                float roof = _room.CeilingY - _room.FloorY;
                Show(x - 0.6f, z - 0.1f, x + 0.6f, z + 0.1f, roof - 0.07f, roof, "lamp_white_glow", 1.2f);
                b.BareLamp($"{room}.strip.{++_count}", room, new Vector3(x, _room.CeilingY - 0.45f, z), colour, reach);
            }

            return this;
        }

        /// <summary>Two beds, one over the other, their heads to the north or the south: made, and nobody in them.</summary>
        public Fitter Bunk(float x, float z, bool headNorth)
        {
            const float wide = 0.95f, length = 2f, post = 0.06f;
            foreach (float low in (float[])[0.32f, 1.36f])
            {
                Solid(x, z, x + wide, z + length, low + 0.16f, "blanket", 1f, low);
                float pillow = headNorth ? z + 0.08f : z + length - 0.48f;
                Show(x + 0.12f, pillow, x + wide - 0.12f, pillow + 0.4f, low + 0.16f, low + 0.26f, "cloth_white", 0.6f);
            }

            foreach ((float px, float pz) in ((float, float)[])[(x - post, z - post), (x + wide, z - post), (x - post, z + length), (x + wide, z + length)])
            {
                Show(px, pz, px + post, pz + post, 0f, 1.8f, "iron_green", 0.6f);
            }

            return this;
        }

        /// <summary>A desk with things on it.</summary>
        public Fitter Desk(float x0, float z0, float x1, float z1, string top = "bench_clutter") =>
            Solid(x0, z0, x1, z1, 0.74f, "desk_green", 1f).Show(x0 - 0.03f, z0 - 0.03f, x1 + 0.03f, z1 + 0.03f, 0.74f, 0.79f, "metal_panel", 1f).Show(x0 + 0.15f, z0 + 0.1f, x1 - 0.15f, z1 - 0.1f, 0.79f, 0.8f, top, 0.8f);

        /// <summary>A chair: a seat on a post, and a back along one side.</summary>
        public Fitter Chair(float x, float z, Wall back)
        {
            Solid(x - 0.22f, z - 0.22f, x + 0.22f, z + 0.22f, 0.46f, "cloth_slate", 0.6f);
            return back switch
            {
                Wall.North => Show(x - 0.22f, z - 0.22f, x + 0.22f, z - 0.16f, 0.46f, 0.95f, "cloth_slate", 0.6f),
                Wall.South => Show(x - 0.22f, z + 0.16f, x + 0.22f, z + 0.22f, 0.46f, 0.95f, "cloth_slate", 0.6f),
                Wall.West => Show(x - 0.22f, z - 0.22f, x - 0.16f, z + 0.22f, 0.46f, 0.95f, "cloth_slate", 0.6f),
                _ => Show(x + 0.16f, z - 0.22f, x + 0.22f, z + 0.22f, 0.46f, 0.95f, "cloth_slate", 0.6f),
            };
        }

        /// <summary>A bench of seedlings in trays, and the light they live by hung over it.</summary>
        public Fitter Trays(float x0, float z0, float x1, float z1)
        {
            float middle = (z0 + z1) / 2f, roof = _room.CeilingY - _room.FloorY;
            Solid(x0, z0, x1, z1, 0.85f, "metal_panel", 1.2f).Show(x0 + 0.05f, z0 + 0.05f, x1 - 0.05f, z1 - 0.05f, 0.85f, 1.12f, "seedlings", 1.2f).Show(x0 + 0.4f, middle - 0.09f, x1 - 0.4f, middle + 0.09f, 2f, 2.08f, "lamp_white_glow", 1f);
            for (float x = x0 + 0.8f; x < x1; x += 3.4f)
            {
                Show(x - 0.02f, middle - 0.02f, x + 0.02f, middle + 0.02f, 2.08f, roof, "metal_panel", 0.4f);
                b.BareLamp($"{room}.grow.{++_count}", room, new Vector3(x + 0.8f, _room.FloorY + 1.8f, middle), GrowLight, 5f);
            }

            return this;
        }

        /// <summary>A row of racks, their faces to the west and the east.</summary>
        public Fitter Racks(float x0, float z0, float z1) =>
            Solid(x0, z0, x0 + 0.9f, z1, 2.2f, "metal_panel", 1.2f).Show(x0 - 0.02f, z0 + 0.04f, x0, z1 - 0.04f, 0.06f, 2.14f, "server_rack", 2.08f).Show(x0 + 0.9f, z0 + 0.04f, x0 + 0.92f, z1 - 0.04f, 0.06f, 2.14f, "server_rack", 2.08f);

        /// <summary>A wooden box that bursts.</summary>
        public Fitter Crate(float x, float z, float size, float yaw = 0f, float from = 0f)
        {
            b.Crate($"{room}.crate.{++_count}", room, new Vector3(x, _room.FloorY + from, z), new Vector3(x + size, _room.FloorY + from + size, z + size), yaw);
            return this;
        }
    }

    private static void Furnish(LevelBuilder b)
    {
        FurnishUpper(b);
        FurnishMachines(b);
        FurnishLower(b);
        FurnishWorks(b);
        FurnishBigRooms(b);
        FurnishOutside(b);
    }

    /// <summary>What says that people are still building here: what has been delivered, what has been dug out, and what runs from one end to the other.</summary>
    private static void FurnishWorks(LevelBuilder b)
    {
        // The next room's walls, in the first cavern; and a case that nobody has opened, under a sheet.
        new Fitter(b, FirstEast).Solid(46.2f, 15.4f, 48.6f, 16.4f, 1.1f, "shelter_wall", 1.1f);
        new Fitter(b, "first.nook").Solid(36.6f, 17.5f, 37.9f, 18.9f, 1.4f, "cargo_case", 1.4f).Show(36.5f, 17.4f, 37.98f, 18.95f, 1.4f, 1.48f, "hatch_tarp", 1.4f);

        // The way down: what was cut to make it, and the pipe from the pumps.
        new Fitter(b, $"{Slope}.top").Solid(143.05f, 34.6f, 144.1f, 36.4f, 0.55f, Stone, 1.6f).Solid(143.05f, 34.9f, 143.7f, 35.9f, 0.85f, Stone, 1.4f, 0.55f).Show(148.6f, 31.4f, 148.95f, 36.9f, 2.75f, 3.05f, "pipes", 1f).Hang(Wall.West, 33f, 0.8f, 1.3f, 2.1f, "sign_danger");
        new Fitter(b, PumpHole).Show(122.1f, 64.6f, 129.9f, 64.95f, 2.6f, 2.9f, "pipes", 1f).Solid(126.6f, 64.3f, 128.6f, 64.98f, 0.5f, Stone, 1.6f).Solid(127f, 64.5f, 128f, 64.98f, 0.8f, Stone, 1.4f, 0.5f);

        // The tunnel is propped, and the generators' lines go through it.
        Fitter tunnel = new Fitter(b, Tunnel).Show(174.1f, 62.25f, 181.9f, 62.55f, 2.7f, 3f, "pipes", 1f);
        foreach (float x in (float[])[175.9f, 179.9f])
        {
            tunnel.Show(x, 62f, x + 0.25f, 62.25f, 0f, 3.35f, "slat_timber", 1f).Show(x, 66.75f, x + 0.25f, 67f, 0f, 3.35f, "slat_timber", 1f).Show(x, 62f, x + 0.25f, 67f, 3.35f, 3.6f, "slat_timber", 1f);
        }

        // On both rims of the great cavern, what came this far and has still to go across, or on.
        new Fitter(b, GreatNear).Solid(184.6f, 70.2f, 186.2f, 71.6f, 1.4f, "cargo_case", 1.4f).Solid(186.4f, 78.6f, 189.6f, 79.4f, 0.9f, "slat_timber", 1f);
        new Fitter(b, GreatFar).Solid(222.3f, 72.4f, 223.7f, 73.8f, 1.4f, "cargo_case", 1.4f);
    }

    private static void FurnishUpper(LevelBuilder b)
    {
        // The stair's head: the back of the way down from the house. And the post at its foot, just left.
        new Fitter(b, Landing).Hang(Wall.West, 2.5f, 1.4f, 0f, 2.3f, "door_metal", 2.3f, 0.06f).Hang(Wall.North, 3f, 0.7f, 1.3f, 2f, "symbol_scratched");
        new Fitter(b, Entry).Strips(StripLight, 9f, (15f, 3f), (22f, -0.5f), (22f, 6.5f))
            .Desk(17.6f, 5.2f, 18.6f, 7.8f).Show(17.7f, 5.5f, 18f, 7.5f, 0.8f, 1.35f, "monitors", 1f).Chair(16.9f, 6.5f, Wall.West)
            .Solid(20.4f, -2.9f, 21.2f, 0.4f, 1.1f, "sandbags", 1.1f).Solid(20.4f, 5.4f, 21.2f, 8.9f, 1.1f, "sandbags", 1.1f)
            .Solid(13f, -2.98f, 17.4f, -2.5f, 1.9f, "lockers", 1.9f).Hang(Wall.South, 15f, 1.3f, 1.1f, 2.5f, "poster_haven").Hang(Wall.East, 6.4f, 1.8f, 1.6f, 3.4f, "symbol_meridian")
            .Hang(Wall.North, 23.4f, 0.5f, 3f, 3.5f, "vent_grille", 0.5f, 0.3f).Hang(Wall.South, 23.4f, 0.5f, 3f, 3.5f, "vent_grille", 0.5f, 0.3f).Crate(23.8f, -2.6f, 1.1f, 8f).Crate(24.2f, 7f, 1f, -6f);

        // The corridor, and what a shelter has in it.
        new Fitter(b, HallNorth).Strips(StripLight, 7f, (58.3f, 5.5f), (58.3f, 11f)).Hang(Wall.North, 58.3f, 1.4f, 0.9f, 2.4f, "symbol_meridian").Show(56.35f, 3.1f, 56.6f, 14f, 2.75f, 3f, "pipes", 1f);
        new Fitter(b, HallSouth).Strips(StripLight, 7f, (58.3f, 17f), (58.3f, 23f), (58.3f, 29f)).Solid(56.35f, 17f, 56.8f, 20.6f, 0.45f, "slat_timber", 1f).Hang(Wall.West, 18.8f, 1.3f, 1f, 2.4f, "poster_haven")
            .Hang(Wall.South, 58.3f, 1.2f, 1.2f, 2.3f, "floor_plan").Solid(59.8f, 21.6f, 60.28f, 24.6f, 1.9f, "lockers", 1.9f).Show(56.35f, 14f, 56.6f, 32.9f, 2.75f, 3f, "pipes", 1f);

        Fitter bunks = new Fitter(b, Bunks).Strips(StripLight * 0.8f, 7.5f, (64f, 7.5f), (70f, 7.5f)).Desk(72.9f, 3.1f, 73.9f, 4.4f, "papers_loose").Chair(72.4f, 3.7f, Wall.West).Hang(Wall.East, 10f, 1.3f, 1f, 2.4f, "poster_haven")
            .Solid(73.5f, 5.4f, 73.98f, 8.4f, 1.9f, "lockers", 1.9f);
        foreach (float x in (float[])[61.2f, 63.1f, 65f, 68.2f, 70.1f])
        {
            bunks.Bunk(x, 3.1f, headNorth: true);
        }

        foreach (float x in (float[])[62f, 63.9f, 65.8f, 67.7f])
        {
            bunks.Bunk(x, 9.92f, headNorth: false);
        }

        new Fitter(b, Stores).Strips(StripLight, 7.5f, (64f, 17f), (70.6f, 17f)).Solid(62.8f, 14.8f, 68.6f, 15.6f, 2.1f, "crate_stencil", 0.7f).Solid(63.4f, 12.34f, 69.2f, 12.9f, 2.1f, "shelf_medicine", 1.05f).Solid(62.4f, 20.9f, 69.4f, 21.46f, 2.1f, "shelf_medicine", 1.05f)
            .Crate(72.6f, 15f, 1.1f, 5f).Crate(72.7f, 16.3f, 0.9f, -7f).Crate(70.2f, 20.3f, 1f, 4f);

        // The first relay: the cabinet the device is on the front of, a desk, and somebody's mug.
        new Fitter(b, RelayRoom).Strips(StripLight, 7f, (52.5f, 26f)).Solid(49.02f, 24.8f, 49.95f, 27.2f, 2.3f, "metal_panel", 1.2f).Show(49.95f, 24.84f, 49.97f, 27.16f, 0.08f, 2.26f, "relay_front", 2.2f)
            .Desk(51.4f, 22.1f, 54.4f, 22.9f).Show(51.8f, 22.12f, 54f, 22.4f, 0.8f, 1.4f, "monitors", 1.1f).Chair(53f, 23.5f, Wall.South).Hang(Wall.North, 53f, 1.4f, 1.5f, 2.7f, "plans_map").Solid(50f, 29.4f, 53f, 29.95f, 1.9f, "lockers", 1.9f);

        new Fitter(b, Growing).Trays(62.6f, 22.8f, 73f, 24f).Trays(62.6f, 25.3f, 71.6f, 26.5f).Trays(64f, 31.5f, 75f, 32.7f).Strips(StripLight * 0.5f, 6f, (69f, 29f), (76f, 27f)).Hang(Wall.East, 23.6f, 1.3f, 1f, 2.4f, "poster_haven")
            .Solid(76.6f, 29.4f, 77.5f, 32.4f, 1.6f, "fuel_tank", 1.6f);

        // Cells: a bed, a bucket, and marks on a wall.
        new Fitter(b, CellBlock).Strips(StripLight * 0.75f, 7f, (122f, 25.5f), (129f, 25.5f), (135f, 25.5f)).Solid(133.4f, 27.3f, 135.4f, 27.95f, 0.76f, "metal_panel", 1f).Hang(Wall.North, 135.6f, 1f, 1.1f, 2.1f, "manifest")
            .Show(118.4f, 27.6f, 137.9f, 27.95f, 2.75f, 3.05f, "pipes", 1f).Solid(120f, 27.5f, 122.6f, 27.95f, 0.45f, "slat_timber", 1f).Hang(Wall.South, 124f, 0.6f, 1.9f, 2.5f, "wall_clock");
        foreach ((string room, float x) in ((string, float)[])[(Cell, 122f), ("cell.empty", 128f)])
        {
            new Fitter(b, room).Strips(StripLight * 0.5f, 5f, (x + 2.5f, 20.4f)).Solid(x + 0.05f, 19.8f, x + 0.95f, 21.8f, 0.5f, "blanket", 1f).Solid(x + 4.3f, 17.7f, x + 4.7f, 18.1f, 0.4f, "metal_panel", 0.5f).Hang(Wall.East, 20.6f, 0.7f, 1.1f, 1.7f, "symbol_scratched");
        }

        new Fitter(b, GuardRoom).Strips(StripLight, 7.5f, (126.5f, 31.6f)).Desk(121.6f, 34f, 123.6f, 34.9f, "papers_loose").Desk(127.2f, 33.9f, 129.8f, 34.8f).Show(127.6f, 34.4f, 129.4f, 34.75f, 0.8f, 1.4f, "monitors", 1.1f).Chair(128.4f, 33.4f, Wall.North)
            .Solid(131.5f, 28.8f, 131.98f, 32.2f, 1.9f, "lockers", 1.9f).Hang(Wall.West, 31.6f, 1.2f, 1.1f, 2.1f, "key_board");

        // The white room. One lamp over whoever is kept there, a steel table, a drain, and a chair by the wall for somebody to watch from: nothing is shown being used.
        new Fitter(b, Lab).Strips(StripLight * 1.2f, 8f, (141.6f, 24f), (145f, 28.6f)).Show(LabSeat.X - 0.7f, LabSeat.Z - 0.4f, LabSeat.X + 0.1f, LabSeat.Z + 0.4f, 3.05f, 3.2f, "lamp_white_glow", 0.8f)
            .Solid(143.2f, 19.6f, 145.6f, 20.6f, 0.86f, "metal_panel", 1.2f).Show(143.5f, 19.8f, 145.3f, 20.4f, 0.86f, 0.88f, "bench_clutter", 1f).Solid(140f, 17.62f, 144.4f, 18.1f, 2f, "shelf_medicine", 1f)
            .Show(146.8f, 21.2f, 147.6f, 22f, 0.005f, 0.02f, "vent_grille", 0.8f).Hang(Wall.North, 146.4f, 1f, 1.2f, 2f, "trial_xray").Solid(151f, 25f, 151.95f, 28.4f, 1f, "metal_panel", 1f).Solid(150.9f, 18f, 151.6f, 18.8f, 1.5f, "monitors_dark", 1.5f).Chair(148.4f, 28.8f, Wall.South);
        b.BareLamp("lab.over", Lab, LabSeat + new Vector3(-0.3f, 2.7f, 0f), new Vector3(1.6f, 1.6f, 1.5f), 6f);
    }

    private static void FurnishMachines(LevelBuilder b)
    {
        // The pumps, on blocks poured straight on the rock, and the pipes they feed.
        Fitter pumps = new(b, Pumps);
        foreach ((float x, float z) in ((float, float)[])[(134.6f, 57f), (134.6f, 64.4f), (142.6f, 64.4f)])
        {
            pumps.Solid(x - 0.3f, z - 0.3f, x + 3.9f, z + 3.1f, 0.25f, "concrete_floor", 2f).Solid(x, z, x + 3.6f, z + 2.8f, 2.3f, "boiler_grey", 2.3f, 0.25f).Show(x + 0.4f, z + 2.8f, x + 3.2f, z + 2.84f, 0.6f, 2f, "pump_gauges", 1.4f)
                .Solid(x + 1.5f, z + 1.1f, x + 2.1f, z + 1.7f, 9f, "boiler_grey", 1.2f, 2.3f);
        }

        pumps.Solid(149.4f, 60.2f, 151.6f, 61.2f, 1.2f, "crate_metal", 1.2f).Solid(152f, 64f, 153f, 66f, 1.2f, "crate_metal", 1.2f).Crate(142.4f, 55.6f, 1.2f, 12f).Crate(148.8f, 72f, 1.1f, -9f).Solid(140.4f, 69.6f, 142.6f, 70.4f, 1.1f, "sandbags", 1.1f);

        Fitter generators = new(b, Generators);
        foreach ((float x, float z) in ((float, float)[])[(161f, 58.6f), (161f, 70.4f), (168.4f, 69.6f)])
        {
            generators.Solid(x, z, x + 4f, z + 2.4f, 2f, "engine", 2f).Show(x + 0.6f, z + 2.4f, x + 1.8f, z + 2.44f, 0.8f, 1.7f, "pump_gauges", 0.9f).Solid(x + 3.2f, z + 0.9f, x + 3.7f, z + 1.4f, 7f, "boiler_grey", 1.2f, 2f);
        }

        generators.Solid(157.4f, 60f, 158.4f, 62f, 1.2f, "crate_metal", 1.2f).Solid(171f, 58f, 173.4f, 60f, 1.7f, "fuel_tank", 1.7f).Solid(166.4f, 66.4f, 168.4f, 67.2f, 1.1f, "sandbags", 1.1f);
        new Fitter(b, PumpHole).Crate(123f, 60.6f, 1.1f, 6f);
    }

    private static void FurnishLower(LevelBuilder b)
    {
        // Low walls of sandbags on the ledge over the great cavern, and what holds the spans to the rock.
        new Fitter(b, GreatLedge).Solid(201.6f, 43.4f, 204.4f, 43.95f, 0.95f, "sandbags", 1f).Solid(209.6f, 43.4f, 212.4f, 43.95f, 0.95f, "sandbags", 1f);

        // Where visitors would be met, if any were expected.
        new Fitter(b, Lobby).Strips(StripLight, 8f, (227.4f, 62f), (227.4f, 70f), (233f, 66f)).Solid(229.4f, 63.6f, 230.4f, 68.4f, 1.05f, "wood_polished", 1.4f).Hang(Wall.East, 64f, 2.2f, 0.7f, 2.9f, "symbol_meridian")
            .Solid(231f, 73.1f, 234f, 73.95f, 0.45f, "cloth_slate", 1f).Show(231f, 73.75f, 234f, 73.95f, 0.45f, 0.95f, "cloth_slate", 1f).Hang(Wall.South, 232.5f, 1.3f, 1.2f, 2.6f, "poster_haven").Hang(Wall.North, 226.6f, 1.3f, 1.1f, 2.5f, "poster_haven")
            .Solid(224.8f, 58.4f, 225.3f, 58.9f, 0.45f, "marble_dark", 0.6f)
            // Somebody to meet them, the first of their luggage, and a carpet from the door.
            .Chair(231.2f, 66f, Wall.East).Show(229.9f, 67f, 230.3f, 67.9f, 1.05f, 1.5f, "monitors", 0.9f).Solid(224.5f, 70.2f, 225.3f, 71.6f, 0.9f, "luggage", 0.9f).Show(225.4f, 64.4f, 229f, 67.6f, 0f, 0.015f, "carpet_sea", 1.6f);

        // The plant is two leaves of it crossed: as a box, its lid was drawn too, a line in the air over it.
        foreach ((string leaf, float yaw) in ((string, float)[])[("a", 35f), ("b", 125f)])
        {
            b.Scenery($"lobby.plant.{leaf}", Lobby, new Vector3(224.6f, LowerY + 0.4f, 58.63f), new Vector3(225.5f, LowerY + 1.3f, 58.67f), "fern", 0.9f, yaw);
        }

        new Fitter(b, RelayTwoRoom).Strips(StripLight, 7f, (230f, 53f)).Solid(228.8f, 48.02f, 231.2f, 48.95f, 2.3f, "metal_panel", 1.2f).Show(228.84f, 48.95f, 231.16f, 48.97f, 0.08f, 2.26f, "relay_front", 2.2f)
            .Desk(224.4f, 51f, 225.2f, 54f).Show(224.42f, 51.4f, 224.7f, 53.6f, 0.8f, 1.4f, "monitors", 1.1f).Chair(225.8f, 52.4f, Wall.East).Solid(234.9f, 50f, 235.95f, 54f, 1.9f, "lockers", 1.9f)
            .Solid(231.9f, 48.05f, 234.3f, 48.7f, 1.9f, "tape_drive", 1.4f).Show(224.35f, 57.3f, 235.9f, 57.65f, 2.9f, 3.2f, "pipes", 1f).Show(228.6f, 49.1f, 231.4f, 50f, 0f, 0.012f, "hazard_stripes", 0.8f).Hang(Wall.West, 55.6f, 1.4f, 1f, 2.2f, "plans_map");

        // The planning room: a table with the airport on it, an airliner made of card, and the plans on the wall behind.
        Fitter planning = new Fitter(b, Planning).Strips(StripLight, 8f, (241f, 62f), (241f, 69f), (248f, 62f), (248f, 69f)).Solid(241f, 63.4f, 247f, 66.4f, 0.82f, "wood_polished", 1.4f).Show(241.3f, 63.6f, 245f, 66.2f, 0.82f, 0.84f, "plans_airport", 2.6f)
            .Hang(Wall.North, 243f, 2.6f, 0.8f, 2.7f, "plans_airport", 2.6f).Hang(Wall.North, 248f, 1.6f, 0.9f, 2.4f, "plans_map").Solid(238f, 73.3f, 244f, 73.95f, 1.35f, "filing_cabinet", 1.35f)
            .Solid(248f, 73.3f, 251f, 73.95f, 0.8f, "desk_green", 1f).Hang(Wall.South, 249.5f, 1.4f, 1.1f, 2.5f, "poster_haven").Hang(Wall.East, 66f, 2f, 0.9f, 2.7f, "symbol_meridian");
        planning.Show(245.7f, 64.8f, 246.9f, 64.96f, 0.92f, 1.08f, "cloth_white", 0.8f).Show(246.2f, 64.1f, 246.5f, 65.66f, 0.95f, 0.98f, "cloth_white", 0.8f).Show(245.7f, 64.86f, 245.85f, 64.9f, 1.08f, 1.32f, "cloth_red", 0.4f).Show(246.27f, 64.84f, 246.33f, 64.92f, 0.82f, 0.95f, "brass", 0.3f);
        foreach (float x in (float[])[242f, 244f, 246f])
        {
            planning.Chair(x, 62.8f, Wall.North).Chair(x, 67f, Wall.South);
        }

        // The racks. The one the plans are on is the one with every light lit, in rows along the side it is worked from.
        Fitter servers = new(b, Servers);
        foreach (float up in (float[])[0.4f, 0.75f, 1.55f, 1.9f])
        {
            for (float z = 64.6f; z < 67.4f; z += 0.35f)
            {
                servers.Show(262f, z, 262.03f, z + 0.16f, up, up + 0.05f, "lamp_green_glow", 0.4f);
            }
        }

        servers.Strips(StripLight * new Vector3(0.8f, 0.95f, 1.1f), 8f, (254f, 60f), (260f, 66f), (265.6f, 60f), (265.6f, 71f), (254f, 72f)).Racks(255.4f, 64f, 73f).Racks(258.4f, 57.4f, 62.4f).Racks(258.4f, 69f, 73f).Racks(262.05f, 57.4f, 62.4f)
            .Racks(262.05f, 64.4f, 67.6f).Racks(262.05f, 69.6f, 73f).Solid(266.9f, 57f, 267.95f, 63f, 0.78f, "metal_panel", 1f).Show(267.4f, 57.4f, 267.9f, 62.6f, 0.78f, 1.4f, "monitors", 1.1f);
        b.BareLamp("server.glow", Servers, ServerAt + new Vector3(-0.8f, 0.4f, 0f), new Vector3(0.3f, 1.2f, 0.6f), 3.6f);
        new Fitter(b, ServersBack).Strips(StripLight * 0.6f, 6f, (260f, 79f)).Crate(261.1f, 80.7f, 1.1f, 5f).Crate(262.6f, 80.4f, 1.2f, -8f)
            .Solid(263.1f, 77f, 263.95f, 79.4f, 2.2f, "server_rack", 2.2f).Show(256.05f, 81.6f, 263.95f, 81.95f, 2.9f, 3.2f, "pipes", 1f);

        // The last room before Sparrow: what the guards draw their kit from.
        new Fitter(b, Ready).Strips(StripLight, 7.5f, (273f, 63.4f), (273f, 69f)).Solid(271.4f, 60.4f, 277f, 61.4f, 0.93f, "metal_panel", 1f).Hang(Wall.North, 274.2f, 3f, 1.2f, 2.4f, "toolboard", 1.4f).Solid(269.6f, 71.4f, 276.4f, 71.95f, 1.9f, "lockers", 1.9f)
            .Solid(271f, 68.4f, 275f, 68.9f, 0.45f, "slat_timber", 1f).Hang(Wall.East, 69.4f, 1.6f, 0.9f, 2.5f, "symbol_meridian");
    }

    /// <summary>Where the ladder comes up: a wood beyond the mansion's wall, at night.</summary>
    private static void FurnishOutside(LevelBuilder b)
    {
        new Fitter(b, Shaft).Show(285.62f, 121.9f, 287f, 121.96f, 0f, 8f, "ivy", 1.4f);
        Fitter wood = new(b, Light);
        int trees = 0;
        foreach ((float x, float z, float high) in ((float, float, float)[])[(284f, 125f, 3.4f), (291.6f, 124f, 4.1f), (285.4f, 129.6f, 3.8f), (290.4f, 129f, 3.2f)])
        {
            wood.Solid(x - 0.22f, z - 0.22f, x + 0.22f, z + 0.22f, 3f, "bark", 1f);

            // A crown over each, in two turned pieces, over the hedge and meeting the next one's.
            trees++;
            float foot = LightY + 2.6f, turn = trees * 23f;
            b.Scenery($"wood.crown.{trees}.low", Light, new Vector3(x - 1.9f, foot, z - 1.9f), new Vector3(x + 1.9f, foot + high * 0.55f, z + 1.9f), "leaves_plane", 1.6f, turn);
            b.Scenery($"wood.crown.{trees}.top", Light, new Vector3(x - 1.3f, foot + high * 0.5f, z - 1.3f), new Vector3(x + 1.3f, foot + high, z + 1.3f), "leaves_plane", 1.6f, turn + 40f);
        }
    }
}
