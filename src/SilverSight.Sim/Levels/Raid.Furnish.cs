using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the rooms: first of all things to get behind.
public static partial class Raid
{
    /// <summary>Puts things in one room: places are the world's own X and Z, heights above its floor.</summary>
    private sealed partial class Fitter(LevelBuilder b, string room, float y)
    {
        /// <summary>The height of the room's floor.</summary>
        public float Y => y;

        /// <summary>Stands a box in the room: something to walk round, and to get behind.</summary>
        public Fitter Thing(string name, float x0, float z0, float x1, float z1, float top, string texture, float metres = 1f)
        {
            b.Prop($"{room}.{name}", room, new Vector3(x0, y, z0), new Vector3(x1, y + top, z1), texture, metres);
            return this;
        }

        /// <summary>The same, only looked at: a map on a wall, a thing on a desk.</summary>
        public Fitter Show(string name, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1f)
        {
            b.Scenery($"{room}.{name}", room, new Vector3(x0, y + bottom, z0), new Vector3(x1, y + top, z1), texture, metres);
            return this;
        }

        /// <summary>A wooden crate, which bursts.</summary>
        public Fitter Crate(string name, float x, float z, float size = 1.2f)
        {
            b.Crate($"{room}.{name}", room, new Vector3(x, y, z), new Vector3(x + size, y + size, z + size));
            return this;
        }

        /// <summary>A desk with something on it.</summary>
        public Fitter Desk(string name, float x, float z, float width, string on = "monitors", float depth = 0.9f)
        {
            Thing(name, x, z, x + width, z + depth, 0.78f, "joinery", 1.2f);
            return Show(name + ".on", x + width * 0.3f, z + 0.2f, x + width * 0.7f, z + depth - 0.2f, 0.78f, on == "paper" ? 0.82f : 1.2f, on, 0.6f);
        }

        /// <summary>A parked car, nose along X or along Z: its body, the glass and roof over the middle of it, and four wheels.</summary>
        public Fitter Car(string name, float x, float z, bool alongX)
        {
            const float length = 4.2f, wide = 1.8f, waist = 0.86f, top = 1.4f, wheel = 0.62f, thick = 0.02f, inset = 0.45f;
            (float w, float d) = alongX ? (length, wide) : (wide, length);
            Thing(name, x, z, x + w, z + d, waist, "car_side", waist);
            (float cx0, float cz0, float cx1, float cz1) = alongX ? (x + 0.9f, z + 0.12f, x + 3.4f, z + wide - 0.12f) : (x + 0.12f, z + 0.9f, x + wide - 0.12f, z + 3.4f);
            b.Prop($"{room}.{name}.cabin", room, new Vector3(cx0, y + waist, cz0), new Vector3(cx1, y + top, cz1), "car_cabin", top - waist);
            for (int i = 0; i < 4; i++)
            {
                float at = i < 2 ? inset : length - inset - wheel;
                bool far = i % 2 == 1;
                (float wx, float wz) = alongX ? (x + at, far ? z + wide : z - thick) : (far ? x + wide : x - thick, z + at);
                Show($"{name}.wheel.{i + 1}", wx, wz, wx + (alongX ? wheel : thick), wz + (alongX ? thick : wheel), 0f, wheel, "car_wheel", wheel);
            }

            return this;
        }
    }

    private static void Furnish(LevelBuilder b)
    {
        FurnishBelow(b);
        FurnishStops(b);
        FurnishTen(b);
        FurnishEleven(b);
        FurnishTwelve(b);
        FurnishThirteen(b);
        FurnishRoof(b);
    }

    private static void FurnishBelow(LevelBuilder b)
    {
        // The dock: two lorries backed up to it, and what has come off them.
        Fitter dock = new(b, Dock, 0f);
        dock.Thing("lorry.1", 13f, 28f, 20f, 30.6f, 3f, "van_side", 3f).Thing("lorry.2", 25f, 28f, 32f, 30.6f, 3f, "van_side", 3f)

            // Across the way in, up to the first lorry: a corner to look round, and a way behind it that nobody sees into.
            .Thing("screen", 3.6f, 26.8f, 13f, 27.8f, 2.4f, "crate_metal", 1.2f).Thing("screen.2", 20f, 28.6f, 25f, 29.6f, 2.4f, "crate_metal", 1.2f)
            .Thing("cases.1", 10f, 14f, 12.5f, 16.5f, 1.3f, "crate_metal", 1.3f).Thing("cases.2", 18f, 12f, 20.5f, 14f, 1.3f, "crate_metal", 1.3f)
            .Thing("cases.3", 30f, 18f, 32.5f, 20.5f, 2.2f, "crate_metal", 1.1f)
            .Crate("crate.1", 22f, 21f).Crate("crate.2", 23.4f, 21f).Crate("crate.3", 22f, 22.4f).Crate("crate.4", 35f, 24f).Crate("crate.5", 12.8f, 14.4f).Crate("crate.6", 2f, 20f);
        new Fitter(b, Yard, 0f).Car("car.1", 26f, 34.4f, alongX: true).Car("car.2", 14f, 34.4f, alongX: true).Crate("crate.1", 10.4f, 33.4f);
        new Fitter(b, Dispatch, 0f).Desk("desk", 2f, 3f, 3f, "paper").Thing("files", 0.05f, 0.6f, 0.65f, 4.6f, 1.5f, "filing_cabinet", 1.5f).Show("board", 5f, 0f, 6.8f, 0.04f, 1f, 2.2f, "shipping_board", 1.8f);

        // Cars nose in along the outside walls and round the solid middle, with the ramps' ends left clear. The lower deck has fewer.
        for (int deck = 1; deck <= 2; deck++)
        {
            float y = deck == 1 ? DeckOneY : DeckTwoY;
            Fitter west = new(b, Deck(deck, "w"), y), east = new(b, Deck(deck, "e"), y), north = new(b, Deck(deck, "n"), y), south = new(b, Deck(deck, "s"), y);
            foreach (float z in deck == 1 ? (float[])[13.2f, 16.4f, 22.8f] : [16.4f, 19.6f])
            {
                west.Car($"car.{z:0}", 0.4f, z, alongX: true);
                east.Car($"car.{z:0}", Width - 4.6f, z + (deck == 1 ? 0f : 3.2f), alongX: true);
            }

            west.Car("car.core", 10.6f, deck == 1 ? 17.6f : 20.6f, alongX: true);
            east.Car("car.core", 25.2f, deck == 1 ? 20.6f : 17.6f, alongX: true);
            north.Car("car.1", 16.2f, 8.6f, alongX: false).Car("car.2", 22f, 8.6f, alongX: false);
            south.Car("car.1", deck == 1 ? 19f : 16f, 23.2f, alongX: false).Car("car.2", 22f, 23.2f, alongX: false);
            foreach (float z in (float[])[12.6f, 26f])
            {
                west.Thing($"pillar.{z:0}", 5f, z, 5.6f, z + 0.6f, Ceiling, "concrete_wall", 1.5f);
                east.Thing($"pillar.{z:0}", 34.4f, z, 35f, z + 0.6f, Ceiling, "concrete_wall", 1.5f);
            }
        }

        new Fitter(b, Plant, DeckTwoY).Thing("pump", 28.7f, 0.8f, 29.9f, 3.6f, 1.4f, "pump_gauges", 1.4f);
        new Fitter(b, Control, DeckTwoY).Thing("relays.1", 14.02f, 0.2f, 14.7f, 2.4f, 2f, "tape_drive", 1.4f).Thing("relays.2", 14.02f, 5.6f, 14.7f, 7.9f, 2f, "tape_drive", 1.4f)
            .Thing("winding", 22.8f, 0.5f, 25.2f, 2.4f, 1.5f, "engine", 1.6f).Thing("desk", 17f, 7f, 21f, 7.9f, 1.1f, "console", 1.2f)
            .Show("controller", 14f, 3.4f, 14.04f, 4.6f, 0.6f, 2f, "lever_frame", 1.4f);
    }

    /// <summary>The two rooms the lift is stopped at. What is here is cover for them: the player's is the car's own front wall.</summary>
    private static void FurnishStops(LevelBuilder b)
    {
        new Fitter(b, Bunks, FloorY(StopOne)).Thing("lockers.1", 12.6f, 4.4f, 15.6f, 5f, 1.2f, "metal_panel", 1.2f).Thing("lockers.2", 24.4f, 4.4f, 27.4f, 5f, 1.2f, "metal_panel", 1.2f)
            .Thing("table", 18.8f, 7.2f, 21.2f, 8f, 0.85f, "wood_dark", 1.2f)
            .Thing("bunk.1", 11f, 9.8f, 12f, 11.8f, 1.6f, "blanket", 0.8f).Thing("bunk.2", 19f, 9.8f, 20f, 11.8f, 1.6f, "blanket", 0.8f).Thing("bunk.3", 23f, 9.8f, 24f, 11.8f, 1.6f, "blanket", 0.8f).Thing("bunk.4", 27f, 9.8f, 28f, 11.8f, 1.6f, "blanket", 0.8f);
        new Fitter(b, Shelves, FloorY(StopTwo)).Thing("rack.1", 11.6f, 5f, 15.6f, 5.7f, 2.1f, "crate_metal", 1f).Thing("rack.2", 24.4f, 5f, 28.4f, 5.7f, 2.1f, "crate_metal", 1f)
            .Thing("rack.3", 11.6f, 9f, 15.6f, 9.7f, 2.1f, "crate_metal", 1f).Thing("rack.4", 24.4f, 9f, 28.4f, 9.7f, 2.1f, "crate_metal", 1f)
            .Crate("crate.1", 17.4f, 7.6f).Crate("crate.2", 21.4f, 7.6f).Thing("cases", 18.8f, 10.4f, 21.2f, 11.4f, 1.2f, "crate_metal", 1.2f);
    }

    private static void FurnishTen(LevelBuilder b)
    {
        float y = FloorY(Offices);
        new Fitter(b, LiftHall, y).Thing("desk", 22.4f, 4f, 25.2f, 4.9f, 1.05f, "wood_polished", 1.4f).Thing("sofa", 14.1f, 2.6f, 15f, 5.6f, 0.8f, "cloth_grey").Thing("plant", 15f, 7.6f, 16f, 8.6f, 1.7f, "hedge");
        Fitter open = new(b, OpenPlan, y);
        foreach (float x in (float[])[3f, 9f, 15f, 23f, 29f])
        {
            // Two desks back to back with a screen between them: head high to someone kneeling.
            open.Desk($"desk.n{x:0}", x, 13.4f, 2.6f).Thing($"screen.n{x:0}", x - 0.2f, 14.3f, x + 2.8f, 14.4f, 1.35f, "carpet_grey", 1.4f).Desk($"desk.s{x:0}", x, 18.4f, 2.6f).Thing($"screen.s{x:0}", x - 0.2f, 19.3f, x + 2.8f, 19.4f, 1.35f, "carpet_grey", 1.4f);
        }

        open.Thing("files", 26f, 9.35f, 30.6f, 9.95f, 1.5f, "filing_cabinet", 1.5f).Thing("shelves", 2f, FrontZ0 + 0.02f, 6f, FrontZ0 + 0.42f, 2.1f, "box_files", 2.1f);
        new Fitter(b, Records, y).Desk("desk", 0.8f, 4f, 2.4f, "console").Thing("files", 2.6f, 0.05f, 7.4f, 0.65f, 1.5f, "filing_cabinet", 1.5f).Show("map", 2f, BackZ1 - 0.04f, 6f, BackZ1, 1f, 2.6f, "plans_map", 4f);
        new Fitter(b, TenEast, y).Thing("table", 28.4f, 3.2f, 31.6f, 4.8f, 0.78f, "wood_dark", 1.4f).Thing("copier", 26.5f, 7.4f, 27.4f, 8.6f, 1.2f, "metal_panel");
    }

    private static void FurnishEleven(LevelBuilder b)
    {
        float y = FloorY(Operations);
        new Fitter(b, Room(Operations, "ante"), y).Thing("desk", 28f, 4.6f, 30.4f, 5.5f, 1.05f, "joinery", 1.2f);
        Fitter ops = new(b, Ops, y);
        ops.Thing("table", 19f, 14.4f, 26f, 17f, 0.9f, "metal_panel", 1.4f).Show("table.map", 19.2f, 14.6f, 25.8f, 16.8f, 0.9f, 0.92f, "plans_map", 4f)
            .Thing("consoles.1", 16.4f, 19.8f, 22f, 20.6f, 1.1f, "console", 1.1f).Thing("consoles.2", 25f, 19.8f, 31f, 20.6f, 1.1f, "console", 1.1f)
            .Thing("consoles.3", 30f, 13.6f, 30.8f, 17.4f, 1.1f, "console", 1.1f).Thing("consoles.4", 15f, 13.4f, 15.8f, 16.6f, 1.1f, "console", 1.1f)
            .Show("wall.map", 15f, Depth - 0.04f, 33f, Depth, 0.8f, 2.8f, "ship_chart", 6f).Show("wall.screens", FX1 - 0.04f, 10f, FX1, 16f, 1f, 2.6f, "monitors", 1.6f);
        Fitter servers = new(b, Servers, y);
        foreach ((string name, float x) in (ReadOnlySpan<(string, float)>)[("rack.1", 15.4f), ("rack.2", 18f), ("rack.3", 21.2f)])
        {
            // Each with its console on a stand at the end nearest the door: three racks, three to ruin.
            servers.Thing(name, x, 1.2f, x + 0.8f, 6.6f, 2.1f, "server_rack", 2.1f).Thing(name + ".stand", x + 0.1f, 6.6f, x + 0.7f, 6.86f, 0.95f, "metal_panel", 1.2f);
        }

        servers.Thing("cooler", 23.8f, 1.2f, 24.8f, 4.2f, 1.7f, "engine", 1.6f);

        new Fitter(b, Room(Operations, "hall"), y).Thing("files.1", 7f, 13f, 10f, 13.6f, 1.5f, "filing_cabinet", 1.5f).Thing("files.2", 5.6f, 21f, 8.6f, 21.6f, 1.5f, "filing_cabinet", 1.5f);
        new Fitter(b, Room(Operations, "back"), y).Thing("table", 9.6f, 3f, 12.4f, 4.2f, 0.78f, "joinery", 1.2f);
        new Fitter(b, Cables, y).Thing("frame", 0.05f, 15f, 0.7f, 22f, 2.2f, "tape_drive", 1.4f);
        new Fitter(b, Booth, y).Thing("projector", 38f, 19.4f, 39f, 20.8f, 1.2f, "gun_black");
    }

    private static void FurnishTwelve(LevelBuilder b)
    {
        float y = FloorY(VaultFloor);
        new Fitter(b, Room(VaultFloor, "entry"), y).Thing("desk", 10.4f, 3.4f, 12.8f, 4.3f, 1.05f, "joinery", 1.2f);
        new Fitter(b, Armoury, y).Thing("rack.1", 11.4f, 10.6f, 12f, 16.6f, 2.1f, "toolboard", 2f).Thing("rack.2", 13.8f, 12f, 14.4f, 17.6f, 2.1f, "toolboard", 2f)
            .Thing("bench", 5.6f, 13.4f, 7.4f, 16.6f, 0.95f, "metal_panel", 1.2f).Thing("cases", 4f, 18f, 5.2f, 20.4f, 1.2f, "crate_metal", 1.2f);
        new Fitter(b, Range, y).Thing("targets", 0.05f, 15.6f, 2.3f, 15.7f, 2.1f, "target_board", 2.1f).Thing("rail", 0.9f, 20.4f, 2.7f, 20.8f, 1f, "wood_dark");
        new Fitter(b, VaultLobby, y).Thing("block.1", 16.5f, 13f, 17.7f, 14.2f, 1.2f, "metal_panel", 1.2f).Thing("block.2", 20.6f, 21.4f, 21.8f, 22.6f, 1.2f, "metal_panel", 1.2f);
        new Fitter(b, Vault, y).Thing("safe", 35.42f, 15.5f, FX1 - 0.02f, 17f, 1.9f, "door_blast", 1.9f).Thing("boxes.1", 31.4f, 11.02f, 36f, 11.6f, 2.1f, "box_files", 2f).Thing("boxes.2", 31.4f, 21.4f, 36f, 21.98f, 2.1f, "box_files", 2f)
            .Thing("table", 32.6f, 18.6f, 34.2f, 19.8f, 0.78f, "metal_panel", 1.2f);
        new Fitter(b, TwelveEast, y).Thing("cases.1", 23.4f, 2.2f, 25.6f, 4.4f, 1.2f, "crate_metal", 1.2f).Thing("cases.2", 29f, 2.4f, 30.8f, 4f, 1.2f, "crate_metal", 1.2f).Crate("crate.1", 16.4f, 1.4f);

        // The beams' posts, so that there is something they come out of.
        Fitter beams = new(b, Beams, y);
        foreach (float x in BeamXs)
        {
            beams.Show($"post.n{x:0.0}", x - 0.06f, BeamsZ0, x + 0.06f, BeamsZ0 + 0.05f, 0.05f, 2.3f, "metal_panel").Show($"post.s{x:0.0}", x - 0.06f, BeamsZ1 - 0.05f, x + 0.06f, BeamsZ1, 0.05f, 2.3f, "metal_panel");
        }
    }

    private static void FurnishThirteen(LevelBuilder b)
    {
        float y = FloorY(Directors);
        new Fitter(b, Ante, y).Thing("sofa", 23.4f, 2.6f, 24.4f, 6f, 0.8f, "cloth_red").Thing("desk", 30.6f, 8.6f, 33f, 9.5f, 1.05f, "wood_polished", 1.4f).Thing("plant", 34.8f, 10.6f, 35.8f, 11.6f, 1.7f, "hedge");
        new Fitter(b, Board, y).Thing("table", 15f, 16.6f, 25f, 18.4f, 0.8f, "wood_polished", 2.4f).Thing("side.1", 16f, 12.35f, 20f, 12.95f, 1f, "wood_polished", 1.4f)
            .Show("mark", 10.3f, 16.2f, 10.34f, 18.8f, 0.6f, 2.7f, "symbol_scratched", 2.6f);
        new Fitter(b, ThirteenWest, y).Thing("desk", 13.6f, 4f, 16.6f, 5.2f, 0.8f, "wood_polished", 1.6f).Thing("books", 9f, 0.05f, 14f, 0.5f, 2.3f, "bookshelf", 2.3f).Thing("sofa", 18.6f, 6.4f, 21.6f, 7.4f, 0.8f, "cloth_red");
    }

    private static void FurnishRoof(LevelBuilder b)
    {
        Fitter roof = new(b, RoofMain, FloorY(Roof));
        roof.Thing("plant.1", 10f, 3f, 13f, 6f, 2.1f, "metal_panel", 1.6f).Thing("plant.2", 17f, 15.4f, 20f, 18.4f, 2.1f, "metal_panel", 1.6f).Thing("plant.3", 26f, 5f, 29f, 8f, 1.9f, "vent_grille", 1.6f)
            .Thing("plant.4", 30f, 16f, 33f, 19f, 2.4f, "metal_panel", 1.6f).Thing("duct", 21f, 8.4f, 21.9f, 10.8f, 0.9f, "vent_grille", 1f);
        foreach ((float x, float z) in RoofLamps)
        {
            roof.Thing($"post.{x:0}", x - 0.06f, z - 0.06f, x + 0.06f, z + 0.06f, 2.75f, "gun_steel", 1f).Show($"head.{x:0}", x - 0.35f, z - 0.16f, x + 0.35f, z + 0.16f, 2.75f, 2.88f, "gun_black", 1f);
        }
    }

    /// <summary>
    /// Where along X the vault's beams cross the passage: one to duck, one that rides up and down, and two that take
    /// turns. None at your feet: "theyre too hard to get right in first person" (Gavin, 28 Dec 2026), who also asked for more room between them.
    /// </summary>
    public static readonly float[] BeamXs = [24f, 25.8f, 27.6f, 29.4f];

    /// <summary>The ids of the vault's beams.</summary>
    public static readonly string[] BeamIds = [.. BeamXs.Select((_, i) => $"vault.beam.{i + 1}")];

    private static void BuildBeams(LevelBuilder b)
    {
        float y = FloorY(VaultFloor);
        LaserDef Across(int n, float height) => new() { Id = BeamIds[n], Room = Beams, From = new Vector3(BeamXs[n], y + height, BeamsZ0 + 0.05f), To = new Vector3(BeamXs[n], y + height, BeamsZ1 - 0.05f) };
        b.Laser(Across(0, 1.5f));
        b.Laser(Across(1, 0.8f) with { Pattern = LaserPattern.Sweep, Travel = new Vector3(0f, 1f, 0f), PeriodSeconds = 5f });
        b.Laser(Across(2, 1f) with { Pattern = LaserPattern.Switch, PeriodSeconds = 3.4f });
        b.Laser(Across(3, 1f) with { Pattern = LaserPattern.Switch, PeriodSeconds = 3.4f, Phase = 0.5f });
    }
}
