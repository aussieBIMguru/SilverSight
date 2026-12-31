using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the castle: a stronghold with somebody else's machines moved into it. Each room holds what it is for, and the lights it is seen by.
public static partial class Escape
{
    /// <summary>Puts things in one room: places are the world's own X and Z, heights above its floor.</summary>
    internal sealed class Fitter(LevelBuilder b, string room)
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

        /// <summary>Something flat on one of the room's walls, <paramref name="at"/> along it to its middle.</summary>
        public Fitter Hang(int wall, float at, float wide, float from, float to, string texture, float metres = 0f, float thick = 0.05f)
        {
            Vector2 low = _room.Outline[0], high = _room.Outline[2];
            float size = metres > 0f ? metres : MathF.Max(wide, to - from), a = at - wide / 2f, z = at + wide / 2f;
            return wall switch
            {
                LevelBuilder.North => Show(a, low.Y, z, low.Y + thick, from, to, texture, size),
                LevelBuilder.South => Show(a, high.Y - thick, z, high.Y, from, to, texture, size),
                LevelBuilder.West => Show(low.X, a, low.X + thick, z, from, to, texture, size),
                _ => Show(high.X - thick, a, high.X, z, from, to, texture, size),
            };
        }

        /// <summary>A lamp in a cage under the ceiling.</summary>
        public Fitter Lamp(Vector3 colour, float reach, params (float X, float Z)[] at)
        {
            foreach ((float x, float z) in at)
            {
                b.Lamp($"{room}.lamp.{++_count}", room, new Vector3(x, _room.CeilingY - 0.15f, z), colour, reach);
            }

            return this;
        }

        /// <summary>A lamp let down on a rod from a roof a long way above it.</summary>
        public Fitter HungLamp(Vector3 colour, float reach, float up, params (float X, float Z)[] at)
        {
            foreach ((float x, float z) in at)
            {
                Show(x - 0.015f, z - 0.015f, x + 0.015f, z + 0.015f, up + 0.1f, _room.CeilingY - _room.FloorY, "gun_black", 0.5f).Show(x - 0.2f, z - 0.2f, x + 0.2f, z + 0.2f, up + 0.06f, up + 0.12f, "gun_black", 0.5f)
                    .Show(x - 0.1f, z - 0.1f, x + 0.1f, z + 0.1f, up - 0.1f, up + 0.06f, "lamp_glow", 0.3f).Glow(x, up - 0.15f, z, colour, reach);
            }

            return this;
        }

        /// <summary>A light with nothing drawn for it: what it shines from is put there by hand.</summary>
        public Fitter Glow(float x, float up, float z, Vector3 colour, float reach)
        {
            b.BareLamp($"{room}.glow.{++_count}", room, new Vector3(x, _room.FloorY + up, z), colour, reach);
            return this;
        }

        /// <summary>A basket of fire on legs.</summary>
        public Fitter Brazier(float x, float z) => Solid(x - 0.3f, z - 0.3f, x + 0.3f, z + 0.3f, 0.8f, "gun_black", 0.6f).Show(x - 0.24f, z - 0.24f, x + 0.24f, z + 0.24f, 0.8f, 0.9f, "coal", 0.6f)
            .Show(x - 0.2f, z - 0.01f, x + 0.2f, z + 0.01f, 0.86f, 1.35f, "flame_glow", 0.5f).Show(x - 0.01f, z - 0.2f, x + 0.01f, z + 0.2f, 0.86f, 1.35f, "flame_glow", 0.5f).Glow(x, 1.5f, z, FireLight, 9f);

        /// <summary>A red beacon that turns while the bells ring.</summary>
        public Fitter Beacon(float x, float up, float z)
        {
            Show(x - 0.09f, z - 0.09f, x + 0.09f, z + 0.09f, up - 0.1f, up + 0.08f, "lamp_red_glow", 0.4f);
            b.MovingLight(new MovingLightDef
            {
                Id = $"{room}.beacon.{++_count}", Room = room, Position = new Vector3(x, _room.FloorY + up, z), Kind = MovingLightKind.Spin, Colour = new Vector3(1.5f, 0.12f, 0.08f),
                Range = 15f, ConeDegrees = 80f, PitchDegrees = -22f, PeriodSeconds = 1.5f + 0.11f * (_count % 5), OnAlarm = true,
            });
            return this;
        }

        /// <summary>Two beds, one over the other, along Z.</summary>
        public Fitter Bunk(float x, float z)
        {
            foreach (float low in (float[])[0.32f, 1.36f])
            {
                Solid(x, z, x + 0.95f, z + 2f, low + 0.16f, "blanket", 1f, low).Show(x + 0.12f, z + 0.08f, x + 0.83f, z + 0.46f, low + 0.16f, low + 0.26f, "cloth_white", 0.6f);
            }

            foreach ((float px, float pz) in ((float, float)[])[(x - 0.06f, z - 0.06f), (x + 0.95f, z - 0.06f), (x - 0.06f, z + 2f), (x + 0.95f, z + 2f)])
            {
                Show(px, pz, px + 0.06f, pz + 0.06f, 0f, 1.8f, "iron_green", 0.6f);
            }

            return this;
        }

        /// <summary>A table on a slab, with something spread on it.</summary>
        public Fitter Table(float x0, float z0, float x1, float z1, string top, float high = 0.78f) =>
            Solid(x0, z0, x1, z1, high, "oak_beams", 1.2f).Show(x0 + 0.1f, z0 + 0.1f, x1 - 0.1f, z1 - 0.1f, high, high + 0.015f, top, 1f);

        /// <summary>A rack of machines, its lights to the west and the east.</summary>
        public Fitter Rack(float x0, float z0, float z1) =>
            Solid(x0, z0, x0 + 0.9f, z1, 2.2f, "metal_panel", 1.2f).Show(x0 - 0.02f, z0 + 0.04f, x0, z1 - 0.04f, 0.06f, 2.14f, "server_rack", 2.08f).Show(x0 + 0.9f, z0 + 0.04f, x0 + 0.92f, z1 - 0.04f, 0.06f, 2.14f, "server_rack", 2.08f);

        /// <summary>A wooden box that bursts.</summary>
        public Fitter Crate(float x, float z, float size, float yaw = 0f, float from = 0f)
        {
            b.Crate($"{room}.crate.{++_count}", room, new Vector3(x, _room.FloorY + from, z), new Vector3(x + size, _room.FloorY + from + size, z + size), yaw);
            return this;
        }
    }

    internal static void Furnish(LevelBuilder b)
    {
        FurnishCells(b);

        // The rope is put where it is while whoever is on it has no height at all, and is drawn by itself, since it comes and goes. And the
        // two doors at the ends of the gantry, which nobody comes to here: RESCUE goes in by one and out by the other.
        b.Staged(Rope, CellAcross, new Vector3(CellDoor.X - 0.02f, 1.75f, 15.03f), new Vector3(CellDoor.X + 0.02f, 7f, 15.07f), "gun_black", 0.5f);
        new Fitter(b, GantryWest).Hang(LevelBuilder.West, GantryIn.Y, GantryInWide, 0f, 2.2f, "door_oak", 2.2f);
        new Fitter(b, GantryOut).Hang(LevelBuilder.East, 16.4f, 1.6f, 0f, 2.3f, "door_frame", 2.3f);
        FurnishWalls(b);
        FurnishKeep(b);
        FurnishBelow(b);
        FurnishOutside(b);
    }

    internal static void FurnishCells(LevelBuilder b)
    {
        // Yours: a cot, a bucket, somebody else's scratches on the wall, and what light comes in with the snow.
        new Fitter(b, Cell).Solid(1.02f, 6f, 1.95f, 8f, 0.42f, "blanket", 1f).Show(1.1f, 6.06f, 1.86f, 6.44f, 0.42f, 0.52f, "cloth_white", 0.6f).Solid(5.35f, 5.15f, 5.7f, 5.5f, 0.32f, "gun_steel", 0.5f)
            .Hang(LevelBuilder.East, 7.4f, 0.7f, 1.1f, 1.6f, "symbol_scratched").Glow(3.5f, 2f, 5.9f, new Vector3(0.3f, 0.38f, 0.55f), 4.5f)

            // What the corridor's lamps send under the door, which is where the box comes in.
            .Glow(3.5f, 0.4f, 9.2f, new Vector3(2f, 1.4f, 0.74f), 3f);
        foreach (string id in OtherCells)
        {
            RoomDef cell = b.RoomOf(id)!;
            float x = cell.Outline.Min(point => point.X), z = cell.Outline.Min(point => point.Y);
            bool north = z < 10f;
            new Fitter(b, id == CellAcross ? CellAcrossBack : id).Solid(x + 4.05f, north ? z + 0.1f : z + 2.6f, x + 4.98f, north ? z + 2.1f : z + 4.6f, 0.42f, "blanket", 1f).Solid(x + 0.2f, north ? z + 0.2f : z + 4.2f, x + 0.55f, north ? z + 0.55f : z + 4.55f, 0.32f, "gun_steel", 0.5f)
                .Glow(x + 2.5f, 2.6f, z + 2.4f, new Vector3(0.35f, 0.27f, 0.16f), 5f);
        }

        // A lamp low at the back of the cell across, so that whoever hangs in front of it is a shape against a lit wall.
        new Fitter(b, CellAcrossBack).Glow(3.5f, 1.6f, 18.2f, new Vector3(1.25f, 0.9f, 0.5f), 4.5f).Hang(LevelBuilder.South, 2.2f, 0.24f, 2f, 2.3f, "lamp_glow");
        FurnishGantry(b);
        new Fitter(b, Block).HungLamp(OldLamp, 8f, 3.25f, (5.2f, 12f), (14f, 12f), (24f, 12f)).Beacon(9f, 3.2f, 12f).Beacon(21f, 3.2f, 12f).Solid(28.6f, 10.05f, 29.7f, 10.7f, 0.8f, "oak_beams", 1f).Hang(LevelBuilder.East, 13.5f, 0.6f, 1.3f, 1.9f, "duty_board");

        new Fitter(b, Wash).Lamp(ColdLamp, 9f, (35f, 10f)).Beacon(37.6f, 2.9f, 12.6f).Solid(31f, 14.1f, 39.4f, 14.98f, 0.85f, "wall_tiles", 1f).Show(31.1f, 14.2f, 39.3f, 14.85f, 0.85f, 0.87f, "metal_panel", 1f).Show(31f, 14.9f, 39.4f, 14.98f, 1.2f, 1.3f, "pipes", 1f)
            .Solid(38.8f, 5.05f, 39.9f, 6.9f, 1f, "cloth_white", 1f);
        new Fitter(b, KitchenYard).Solid(30.35f, -3f, 31.4f, 2f, 1.3f, "wagon_wood", 1f).Solid(38.4f, -1f, 39.9f, 1f, 1.1f, "crate_wood", 1f).Glow(35f, 2.9f, 3.9f, OldLamp, 8f).Hang(LevelBuilder.South, 35f, 0.4f, 2.75f, 3f, "lamp_glow")
            .Hang(LevelBuilder.North, 35f, 4f, 0f, 3.4f, "gate_timber", 2f);
        Fitter linen = new Fitter(b, Linen).Lamp(OldLamp, 7f, (43.6f, 9.5f));
        LinenShelf(linen, 40.8f, 46.4f, 6.02f, 6.6f, facesSouth: true);
        LinenShelf(linen, 40.8f, 46.4f, 12.4f, 12.98f, facesSouth: false);
        new Fitter(b, StairFoot).Glow(48.3f, 2.4f, 6.5f, OldLamp, 6f).Hang(LevelBuilder.North, 48.3f, 0.24f, 2.2f, 2.5f, "lamp_glow");
        new Fitter(b, StairTurn).Glow(49.4f, 2.4f, 14f, OldLamp, 7f).Hang(LevelBuilder.South, 49.4f, 0.24f, 2.2f, 2.5f, "lamp_glow");
        new Fitter(b, StairTop).Glow(51f, 2.4f, 5.5f, OldLamp, 6f).Hang(LevelBuilder.North, 51f, 0.24f, 2.2f, 2.5f, "lamp_glow").Beacon(52.4f, 2.7f, 8.4f);
    }

    /// <summary>The gantry: its rails, the board that works the cells, and light enough to see who is on it.</summary>
    internal static void FurnishGantry(LevelBuilder b)
    {
        new Fitter(b, Gantry).Show(6f, 13.9f, 30f, 14.02f, -0.35f, 0f, "metal_panel", 1f).Solid(BoardAt.X - 0.9f, 14.1f, BoardAt.X + 0.9f, 14.6f, 1f, "console", 1f).Show(BoardAt.X - 0.75f, 14.25f, BoardAt.X - 0.6f, 14.35f, 1f, 1.06f, "lamp_red_glow", 0.4f)
            .Show(BoardAt.X + 0.6f, 14.25f, BoardAt.X + 0.75f, 14.35f, 1f, 1.06f, "lamp_red_glow", 0.4f).Glow(BoardAt.X, 1.6f, 15.4f, new Vector3(0.55f, 0.75f, 0.6f), 4f).HungLamp(OldLamp, 6.5f, 2.5f, (9f, 16.8f), (21f, 16.8f), (28f, 16.8f))
            .Solid(17f, 18.2f, 19.4f, 18.98f, 1.9f, "lockers", 1.9f).Solid(24f, 18.3f, 25.2f, 18.98f, 0.9f, "crate_metal", 0.9f);
        new Fitter(b, GantryWest).Show(1f, WellZ - 0.1f, 6f, WellZ + 0.02f, -0.6f, 0f, "metal_panel", 1f).Solid(1.1f, 17.2f, 1.9f, 18.8f, 1.1f, "crate_metal", 1.1f).HungLamp(OldLamp, 5f, 2.5f, (3.4f, 17.6f));
        new Fitter(b, GantryOut).HungLamp(OldLamp, 5f, 2.5f, (32f, 16.4f));
    }

    internal static void FurnishWalls(LevelBuilder b)
    {
        // A lantern over each way in and out, which is what you run from and to.
        new Fitter(b, WallNorth).Glow(54.2f, 2.7f, 7.2f, OldLamp, 8f).Hang(LevelBuilder.West, 7.2f, 0.26f, 2.6f, 2.95f, "lamp_glow").Glow(92.4f, 3.1f, 7.2f, OldLamp, 10f).Hang(LevelBuilder.East, 7.2f, 0.26f, 3f, 3.35f, "lamp_glow");
        new Fitter(b, WallEast).Glow(97.6f, 3.1f, 12.8f, OldLamp, 9f).Hang(LevelBuilder.North, 97.6f, 0.26f, 3f, 3.35f, "lamp_glow").Glow(97.6f, 3.1f, 50.8f, OldLamp, 10f).Hang(LevelBuilder.South, 97.6f, 0.26f, 3f, 3.35f, "lamp_glow");
        new Fitter(b, WallSouth).Glow(92.4f, 3.1f, 56f, OldLamp, 9f).Hang(LevelBuilder.East, 56f, 0.26f, 3f, 3.35f, "lamp_glow").Glow(54.3f, 2.8f, 56f, OldLamp, 11f).Hang(LevelBuilder.West, 56f, 0.26f, 2.7f, 3.05f, "lamp_glow");
        new Fitter(b, TurretNorth).Brazier(100.2f, 5f).Beacon(97.6f, 3.6f, 7.4f).Solid(100f, 8.6f, 101.5f, 9.9f, 1f, "crate_wood", 1f);
        new Fitter(b, TurretSouth).Brazier(95.2f, 58.8f).Beacon(97.6f, 3.6f, 56f).Solid(100.4f, 55.4f, 101.5f, 56.6f, 1.1f, "crate_wood", 1.1f);
    }

    /// <summary>What a linen shelf is stacked with, along each of its boards.</summary>
    private static readonly string[] Folded = ["cloth_white", "blanket", "cloth_white", "cloth_grey"];

    /// <summary>A long shelf of folded sheets and blankets against a wall, facing north or south.</summary>
    internal static void LinenShelf(Fitter room, float x0, float x1, float z0, float z1, bool facesSouth)
    {
        const float board = 0.55f, deep = 0.12f;
        room.Solid(x0, facesSouth ? z0 : z0 + deep, x1, facesSouth ? z1 - deep : z1, 2.2f, "oak_beams", 1.4f);
        float front = facesSouth ? z1 - deep : z0;
        for (int shelf = 0; shelf < 4; shelf++)
        {
            float up = 0.06f + shelf * board;
            room.Show(x0, front, x1, front + deep, up - 0.05f, up, "oak_beams", 1.4f);
            for (int pile = 0; x0 + 0.1f + pile * 0.7f + 0.55f < x1; pile++)
            {
                float x = x0 + 0.1f + pile * 0.7f;
                room.Show(x, front + 0.01f, x + 0.55f, front + deep - 0.01f, up, up + 0.26f + (pile * 3 + shelf) % 3 * 0.07f, Folded[(pile + shelf * 3) % Folded.Length], 0.6f);
            }
        }
    }

    internal static void FurnishKeep(LevelBuilder b)
    {
        // The guard room: a fire, a table with a hand of something left on it, and the register nobody meant you to see.
        new Fitter(b, GuardRoom).Show(46.6f, 50f, 49.4f, 50.3f, 0f, 1.9f, "wall_stone", 1.4f).Show(47.2f, 50.3f, 48.8f, 50.34f, 0.1f, 1.2f, "flame_glow", 1.2f).Glow(48f, 1f, 51f, FireLight, 9f).Table(45.6f, 53.2f, 48.2f, 54.4f, "papers_loose")
            .Table(43.1f, 50.2f, 44.8f, 51.5f, "duty_board").Table(50.9f, 58.7f, 52.8f, 59.9f, "bench_clutter").Hang(LevelBuilder.South, 47f, 2.4f, 1f, 2.4f, "map_routes").Hang(LevelBuilder.West, 53f, 1.8f, 0.2f, 1.9f, "hat_on_hook", 0.9f).Lamp(OldLamp, 8f, (48f, 56.5f));

        // The gallery: whoever used to live here, all the way along it, and somewhere to get behind every few paces.
        Fitter gallery = new Fitter(b, Gallery).Show(38.9f, 25f, 40.8f, 59.4f, 0f, 0.015f, "carpet_red", 1.6f).Solid(37.02f, 51.6f, 37.9f, 53.4f, 0.95f, "wood_polished", 1f).Solid(41.8f, 42.6f, 42.68f, 44.8f, 0.95f, "wood_polished", 1f)
            .Solid(37.02f, 35.4f, 37.9f, 37.6f, 0.95f, "wood_polished", 1f).Solid(41.7f, 30.6f, 42.68f, 32.4f, 1.3f, "cargo_case", 1.3f).Beacon(39.8f, 3.8f, 41f).Beacon(39.8f, 3.8f, 27f);
        string[] pictures = ["painting_portrait", "painting_landscape", "painting_still"];
        for (int i = 0; i < 8; i++)
        {
            float z = 27.4f + i * 4f;
            gallery.Hang(LevelBuilder.East, z, 1.5f, 1.5f, 2.7f, pictures[i % 3], 1.5f);
            if (z > 31f)
            {
                gallery.Hang(LevelBuilder.West, z + 1.6f, 1.2f, 1.5f, 2.9f, pictures[(i + 1) % 3], 1.4f);
            }
        }

        gallery.Lamp(OldLamp, 8f, (39.8f, 56f), (39.8f, 47f), (39.8f, 34f), (39.8f, 28f));

        // The great hall: pillars, one long table, a fire you could stand in, and their own mark hung where somebody's arms were.
        Fitter hall = new(b, Hall);
        foreach ((float x, float z) in ((float, float)[])[(13f, 27.6f), (19f, 27.6f), (25f, 27.6f), (13f, 40f), (19f, 40f), (25f, 40f)])
        {
            hall.Solid(x - 0.55f, z - 0.55f, x + 0.55f, z + 0.55f, 8.4f, "wall_ashlar", 1.6f).Show(x - 0.75f, z - 0.75f, x + 0.75f, z + 0.75f, 0f, 0.35f, "wall_ashlar", 1.5f);
        }

        hall.Table(13.6f, 33.2f, 22.4f, 34.7f, "place_setting").Solid(14f, 32.3f, 22f, 32.7f, 0.46f, "oak_beams").Solid(14f, 35.2f, 22f, 35.6f, 0.46f, "oak_beams").Show(8f, 32.2f, 8.7f, 36.6f, 0f, 3.2f, "wall_stone", 1.6f)
            .Show(8.7f, 33f, 8.75f, 36f, 0f, 1.5f, "flame_glow", 1.5f).Glow(10f, 1.4f, 34.4f, FireLight, 13f).Hang(LevelBuilder.West, 34.4f, 2.2f, 4.2f, 6.4f, "symbol_meridian").Hang(LevelBuilder.South, 21f, 1.6f, 3f, 6.6f, "flag_house", 3f).Hang(LevelBuilder.South, 26f, 1.6f, 3f, 6.6f, "flag_house", 3f)
            .Hang(LevelBuilder.North, 15f, 2.6f, 2.4f, 6.4f, "church_window", 3.8f).Hang(LevelBuilder.North, 23f, 2.6f, 2.4f, 6.4f, "church_window", 3.8f).Crate(27f, 35.6f, 1.2f).Crate(27.2f, 37f, 1.2f, 12f).Crate(27.1f, 36.2f, 0.8f, 20f, 1.2f).Solid(23.6f, 23.2f, 25.6f, 24.2f, 1.1f, "cargo_case", 1.1f)
            .Glow(18f, 5.6f, 28f, OldLamp, 11f).Glow(18f, 5.6f, 40f, OldLamp, 11f).Glow(27.4f, 4.4f, 30f, OldLamp, 9f).Show(17.2f, 27.9f, 18.8f, 28.1f, 5.8f, 6f, "lamp_glow", 0.8f).Show(17.2f, 39.9f, 18.8f, 40.1f, 5.8f, 6f, "lamp_glow", 0.8f).Beacon(16f, 4.6f, 34f)

            // Along the north side: the night through the coloured glass, a sideboard under it, and their colours between.
            .Glow(15f, 3.2f, 24.2f, new Vector3(0.5f, 0.62f, 0.95f), 8f).Glow(23f, 3.2f, 24.2f, new Vector3(0.5f, 0.62f, 0.95f), 8f).Hang(LevelBuilder.North, 19f, 1.6f, 3f, 6.6f, "flag_house", 3f).Hang(LevelBuilder.North, 27.4f, 1.6f, 3f, 6.6f, "flag_house", 3f)
            .Hang(LevelBuilder.North, 10.6f, 1.6f, 3f, 6.6f, "flag_house", 3f).Solid(17.2f, 22.02f, 20.8f, 22.6f, 1f, "wood_polished", 1f).Show(17.6f, 22.1f, 20.4f, 22.5f, 1f, 1.02f, "place_setting", 1f).Solid(9f, 22.02f, 12.2f, 22.5f, 0.46f, "oak_beams");

        // The map room, and what it is all for in the middle of it.
        new Fitter(b, MapRoom).Table(12.2f, 52f, 15.8f, 54f, "blueprint", 0.86f).Hang(LevelBuilder.South, 14f, 4f, 0.9f, 2.9f, "plans_map", 4f).Hang(LevelBuilder.East, 52f, 3f, 1f, 2.6f, "map_routes", 3f).Solid(16.6f, 46.35f, 19.9f, 46.9f, 2.2f, "bookshelf", 1.6f).Solid(8.05f, 53f, 8.6f, 56.6f, 2.2f, "filing_cabinet", 1.4f)
            .Lamp(OldLamp, 8f, (14f, 53f)).Show(13f, 52.9f, 15f, 53.1f, 1.9f, 2.02f, "lamp_glow", 1f).Glow(14f, 1.75f, 53f, new Vector3(1.1f, 0.9f, 0.6f), 4.5f).Beacon(10f, 3.3f, 49f);
    }

    internal static void FurnishBelow(LevelBuilder b)
    {
        // The chapel: racks where the pews were, and the desk that works the doors where the altar was.
        Fitter chapel = new Fitter(b, Chapel).Rack(-7f, 43.4f, 48f).Rack(-12.9f, 43.4f, 48f).Rack(-7f, 52.8f, 57f).Rack(-16.4f, 51.6f, 54f).Solid(-19.98f, 47.4f, -19.1f, 52.6f, 0.95f, "console", 1f).Show(-19.96f, 47.6f, -19.9f, 49.2f, 1.3f, 2.3f, "monitors", 1.6f)
            .Show(-19.96f, 50.8f, -19.9f, 52.4f, 1.3f, 2.3f, "monitors", 1.6f).Hang(LevelBuilder.West, 50f, 3.6f, 2.8f, 6.8f, "church_window", 4f).Glow(-18f, 1.7f, 50f, new Vector3(0.4f, 1f, 0.75f), 8f).Glow(-3f, 5f, 50f, OldLamp, 11f).Glow(-10f, 3f, 50f, ColdLamp, 9f)
            .Beacon(-9f, 5f, 50f).Show(-12f, 49.6f, -2f, 50.4f, 6.4f, 6.6f, "pipes", 1f).Solid(-3.4f, 46.2f, -2.2f, 47.4f, 1.2f, "cargo_case", 1.2f);
        foreach (float x in (float[])[-1f, -9.6f, -17.6f])
        {
            chapel.Show(x - 0.35f, 42f, x + 0.35f, 42.5f, 0f, 7.4f, "wall_ashlar", 1.4f).Show(x - 0.35f, 57.5f, x + 0.35f, 58f, 0f, 7.4f, "wall_ashlar", 1.4f);
        }

        // Where they sleep.
        new Fitter(b, Passage).Lamp(OldLamp, 7f, (-12.2f, 62f), (-12.2f, 68f)).Beacon(-12.2f, 2.8f, 65f).Hang(LevelBuilder.West, 63f, 1.4f, 1f, 2f, "duty_board").Solid(-13.98f, 66f, -13.4f, 68f, 0.45f, "oak_beams");
        Fitter bunks = new Fitter(b, Bunks).Lamp(OldLamp, 7f, (-7f, 65f), (0f, 65f)).Beacon(-3.4f, 2.8f, 65f).Solid(-0.4f, 69.4f, 1.6f, 69.98f, 1.9f, "lockers", 1.9f).Table(-4f, 60.3f, -2.6f, 61.2f, "papers_loose").Hang(LevelBuilder.East, 62.4f, 1.2f, 1.2f, 2.1f, "poster_band");
        foreach ((float x, float z) in ((float, float)[])[(-9.6f, 67.9f), (-6.8f, 67.9f), (-4f, 67.9f), (-9.6f, 60.1f), (-6.8f, 60.1f)])
        {
            bunks.Bunk(x, z);
        }

        // Where their coats dry, and where the keys hang.
        Fitter drying = new(b, Drying);
        foreach ((float x0, float z, float x1) in ((float, float, float)[])[(5.6f, 62.4f, 9.6f), (5.6f, 63.4f, 9.6f), (9.4f, 67.4f, 11.2f)])
        {
            // A row of them on a rail with a foot at each end: you can see a man's legs past them, and no more of him.
            for (float x = x0; x < x1 - 0.1f; x += 1.8f)
            {
                drying.Show(x, z, MathF.Min(x + 1.8f, x1), z + 0.02f, 0.25f, 1.95f, "coat_rail", 1.8f);
            }

            drying.Solid(x0 - 0.08f, z - 0.05f, x0, z + 0.07f, 2f, "oak_beams").Solid(x1, z - 0.05f, x1 + 0.08f, z + 0.07f, 2f, "oak_beams").Solid(x0, z - 0.03f, x1, z + 0.05f, 2f, "oak_beams", 1f, 1.92f);
        }

        drying.Hang(LevelBuilder.North, 12f, 1.2f, 1.1f, 2f, "key_board").Solid(11.4f, 60.02f, 12.98f, 60.5f, 0.85f, "oak_beams")
            .Solid(12.2f, 68.6f, 12.98f, 69.6f, 1.1f, "gun_black", 1f).Show(12.18f, 68.8f, 12.2f, 69.4f, 0.3f, 0.7f, "flame_glow", 0.6f).Glow(11.6f, 0.7f, 69f, FireLight, 7f).Lamp(OldLamp, 7f, (8.4f, 65.4f)).Beacon(6f, 2.8f, 68f);
        new Fitter(b, StoreWay).Lamp(OldLamp, 6f, (16.6f, 64.2f));
        new Fitter(b, Store).Lamp(ColdLamp, 8f, (24f, 64f)).Table(26.4f, 66.2f, 27.95f, 67.9f, "cloth_khaki", 0.84f).Table(26.4f, 59.7f, 27.95f, 61f, "cloth_khaki", 0.76f).Solid(21f, 59.02f, 25.6f, 59.6f, 2.2f, "shelf_lost", 1.8f).Solid(21f, 68.4f, 25.6f, 68.98f, 2.2f, "shelf_lost", 1.8f)
            .Hang(LevelBuilder.East, 64f, 1.4f, 1.1f, 2.1f, "duty_board");

        // The shed.
        new Fitter(b, Shed).Lamp(ColdLamp, 11f, (-10f, 86f), (0f, 82f), (0f, 92f), (9f, 86f)).Beacon(-4f, 4.6f, 86f).Beacon(8f, 4.6f, 80f).Solid(-6f, 96.2f, 3f, 96.98f, 0.9f, "oak_beams", 1.2f).Hang(LevelBuilder.South, -1.5f, 5f, 1.1f, 2.6f, "toolboard", 1.5f)
            .Crate(0.6f, 85f, 1.3f).Crate(0.9f, 86.6f, 1.1f, 15f).Solid(9.4f, 82.2f, 11f, 83.6f, 1.3f, "cargo_case", 1.3f).Solid(-4.4f, 82.4f, -2.8f, 83.6f, 1.2f, "crate_metal", 1.2f).Solid(12.6f, 86f, 13.98f, 90f, 1.9f, "lockers", 1.9f).Hang(LevelBuilder.West, 91.4f, 1.2f, 1.2f, 1.9f, "sign_danger");
    }
}
