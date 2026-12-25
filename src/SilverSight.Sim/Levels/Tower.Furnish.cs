using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands on the top three floors and the roof: plant and a landing pad; the chairman's flat (a
// living room with a bar, a dining room, his study and bedroom); the executive floor's waiting room,
// secretaries, boardroom and partners' office; the reading room, the stacks and the strongroom. And the
// things the mission is about: the safe, the slip with its combination, the partners' terminal, the
// cheque, the guard room's guns. The trading floor, the lobby and the street are in Tower.Below.cs.
public static partial class Tower
{
    /// <summary>Puts things on one floor: places are in the world's own X and Z, heights above that floor.</summary>
    private sealed class Storeyed(LevelBuilder b, int floor)
    {
        public float Y { get; } = FloorY(floor);

        /// <summary>Stands a box in a room: something to walk round, and to get behind.</summary>
        public void Thing(string part, string name, float x0, float z0, float x1, float z1, float top, string texture, float metres = 1f)
        {
            string room = Room(floor, part);
            b.Prop($"{room}.{name}", room, new Vector3(x0, Y, z0), new Vector3(x1, Y + top, z1), texture, metres);
        }

        /// <summary>The same, only looked at: a picture, a rug, a thing on a desk.</summary>
        public void Show(string part, string name, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1f)
        {
            string room = Room(floor, part);
            b.Scenery($"{room}.{name}", room, new Vector3(x0, Y + bottom, z0), new Vector3(x1, Y + top, z1), texture, metres);
        }

        /// <summary>A desk with something on it: a screen, a typewriter, a blotter. Solid to the top of what is on it.</summary>
        public void Desk(string part, string name, float x, float z, float width, string on = "monitors", float depth = 0.8f)
        {
            Thing(part, name, x, z, x + width, z + depth, 0.78f, "wood_dark", 1.2f);
            Show(part, name + ".on", x + width * 0.3f, z + 0.15f, x + width * 0.7f, z + 0.55f, 0.78f, on == "paper" ? 0.82f : 1.2f, on, 0.6f);
        }

        /// <summary>A pillar from floor to ceiling: cover for someone standing.</summary>
        public void Pillar(string part, string name, float x, float z, float height, string texture, float half = 0.45f) =>
            Thing(part, name, x - half, z - half, x + half, z + half, height, texture, 1.5f);

        /// <summary>A plant in a stone tub: head high, and thick enough to stand behind.</summary>
        public void Planter(string part, string name, float x, float z)
        {
            Thing(part, name, x - 0.5f, z - 0.5f, x + 0.5f, z + 0.5f, 0.6f, "marble_wall", 1f);
            Thing(part, name + ".plant", x - 0.4f, z - 0.4f, x + 0.4f, z + 0.4f, 1.9f, "hedge", 1f);
        }

        /// <summary>A lamp in the ceiling.</summary>
        public void Light(string part, string name, float x, float z, Vector3 colour, float radius, float drop = 0.15f) =>
            b.Lamp($"{Room(floor, part)}.{name}", Room(floor, part), new Vector3(x, Y + (floor == Lobby && part == "b" ? LobbyCeiling : Ceiling) - drop, z), colour, radius);

        /// <summary>A lamp on a desk: small, warm, and breakable.</summary>
        public void DeskLight(string part, string name, float x, float z) =>
            b.BareLamp($"{Room(floor, part)}.{name}", Room(floor, part), new Vector3(x, Y + 1.15f, z), DeskLamp, 3.6f, breakable: true);

        /// <summary>
        /// The lift's surround in room A's back wall: a brass plate over the doors, a green lamp that says
        /// it is running, and a red one that comes on with the alarm, as the doors shut.
        /// </summary>
        public void Lift()
        {
            float middle = (LiftX0 + LiftX1) / 2f;
            Show("a", "lift.plate", LiftX0, ChainZ1 - 0.05f, LiftX1, ChainZ1, 2.25f, 2.5f, "brass", 0.5f);
            Show("a", "lift.call", LiftX1 + 0.25f, ChainZ1 - 0.05f, LiftX1 + 0.45f, ChainZ1, 1.05f, 1.35f, "brass", 0.3f);
            b.BareLamp($"f{floor}.lift.running", Room(floor, "a"), new Vector3(middle, Y + 2.6f, ChainZ1 - 0.25f), new Vector3(0.2f, 0.9f, 0.35f), 2.2f);
            b.MovingLight(new MovingLightDef
            {
                Id = $"f{floor}.lift.locked", Room = Room(floor, "a"), Position = new Vector3(middle, Y + 2.7f, ChainZ1 - 1.6f), Kind = MovingLightKind.Sweep,
                Colour = new Vector3(1.5f, 0.12f, 0.08f), Range = 7f, ConeDegrees = 70f, YawDegrees = 180f, PitchDegrees = -40f, SweepDegrees = 2f, PeriodSeconds = 6f, OnAlarm = true,
            });
        }
    }

    private static void Furnish(LevelBuilder b)
    {
        FurnishRoof(b);
        FurnishPenthouse(b, new Storeyed(b, Penthouse));
        FurnishExecutive(b, new Storeyed(b, Executive));
        FurnishRecords(b, new Storeyed(b, Records));
        FurnishTrading(b, new Storeyed(b, Trading));
        FurnishLobby(b, new Storeyed(b, Lobby));
        FurnishStreet(b);

        // The landings: a lamp over each, and the floor's number by the door.
        for (int floor = Lobby; floor <= Penthouse; floor++)
        {
            float top = FloorY(floor) + Ceiling - 0.15f;
            string sign = floor switch { Lobby => "floor_g", Trading => "floor_1", Records => "floor_2", Executive => "floor_3", _ => "sign_exit" };
            b.Lamp($"f{floor}.west.lamp", Landing(floor, true), new Vector3(1.8f, top, 3f), StairLamp, 6f);
            b.Scenery($"f{floor}.west.sign", Landing(floor, true), new Vector3(WestX1 - 0.04f, FloorY(floor) + 1.5f, 4.2f), new Vector3(WestX1, FloorY(floor) + 2f, 4.8f), sign, 0.6f);
            if (floor != Lobby)
            {
                b.Lamp($"f{floor}.east.lamp", Landing(floor, false), new Vector3(Width - 1.8f, top, 3f), StairLamp, 6f);
                b.Scenery($"f{floor}.east.sign", Landing(floor, false), new Vector3(EastX0, FloorY(floor) + 1.5f, 4.2f), new Vector3(EastX0 + 0.04f, FloorY(floor) + 2f, 4.8f), sign, 0.6f);
            }
        }
    }

    /// <summary>
    /// The roof: the pad you were put down on, plant in steel housings, the lift's motor room, tanks, a
    /// mast, and over the stair head a lit sign that says which way is down.
    /// </summary>
    private static void FurnishRoof(LevelBuilder b)
    {
        float y = FloorY(Roof);
        (string Name, float X0, float Z0, float X1, float Z1, float Top, string Skin)[] plant =
        [
            ("plant.1", 24f, 2f, 28f, 5f, 2.1f, "metal_panel"), ("plant.2", 17f, 15f, 22f, 18.4f, 2.4f, "metal_panel"),
            ("plant.3", 29f, 16.4f, 33f, 19f, 1.9f, "metal_panel"), ("tank", 11f, 17f, 13.8f, 19.8f, 2.8f, "hull_plate"),
            ("tank.2", 14.4f, 17.6f, 16.4f, 19.6f, 2.2f, "hull_plate"), ("duct.1", 16f, 3f, 22f, 3.9f, 0.9f, "vent_grille"),
            ("duct.2", 22f, 9.4f, 22.9f, 15f, 0.9f, "vent_grille"), ("duct.3", 6f, 19.6f, 10.4f, 20.4f, 0.9f, "vent_grille"),
            ("liftroom", 4.4f, 12.4f, 8.4f, 16.6f, 3f, "concrete_wall"), ("skylight", 12f, 6f, 15f, 9f, 0.5f, "window_glow"),
            ("vents", 9f, 2f, 10.6f, 3.6f, 1.3f, "vent_grille"),
        ];
        foreach ((string name, float x0, float z0, float x1, float z1, float top, string skin) in plant)
        {
            b.Prop($"roof.{name}", RoofMain, new Vector3(x0, y, z0), new Vector3(x1, y + top, z1), skin, 1.6f);
        }

        // The pad, painted on the felt at the east end, with a lamp at each corner.
        const float PadX0 = 35f, PadZ0 = 6f, PadSize = 9f;
        foreach ((string side, float x0, float z0, float x1, float z1) in new[]
        {
            ("n", PadX0, PadZ0, PadX0 + PadSize, PadZ0 + 0.4f), ("s", PadX0, PadZ0 + PadSize - 0.4f, PadX0 + PadSize, PadZ0 + PadSize),
            ("w", PadX0, PadZ0, PadX0 + 0.4f, PadZ0 + PadSize), ("e", PadX0 + PadSize - 0.4f, PadZ0, PadX0 + PadSize, PadZ0 + PadSize),
        })
        {
            b.Scenery($"roof.pad.{side}", RoofMain, new Vector3(x0, y, z0), new Vector3(x1, y + 0.02f, z1), "hazard_stripes", 0.8f);
        }

        b.Scenery("roof.pad.bar.1", RoofMain, new Vector3(37.6f, y, 8.4f), new Vector3(38.2f, y + 0.02f, 12.6f), "cloth_white", 1f);
        b.Scenery("roof.pad.bar.2", RoofMain, new Vector3(40.8f, y, 8.4f), new Vector3(41.4f, y + 0.02f, 12.6f), "cloth_white", 1f);
        b.Scenery("roof.pad.bar.3", RoofMain, new Vector3(38.2f, y, 10.2f), new Vector3(40.8f, y + 0.02f, 10.8f), "cloth_white", 1f);
        b.BareLamp("roof.pad.lamp.1", RoofMain, new Vector3(PadX0, y + 0.3f, PadZ0), new Vector3(0.3f, 0.5f, 1f), 3.5f);
        b.BareLamp("roof.pad.lamp.2", RoofMain, new Vector3(PadX0, y + 0.3f, PadZ0 + PadSize), new Vector3(0.3f, 0.5f, 1f), 3.5f);

        // The mast, with its red lamp; the motor room's own lamp; and the stair head.
        b.Scenery("roof.mast", RoofMain, new Vector3(5.6f, y + 3f, 14.2f), new Vector3(6.4f, y + 9f, 15f), "mast_lattice", 6f);
        b.BareLamp("roof.beacon", RoofMain, new Vector3(6f, y + 9.2f, 14.6f), new Vector3(1.2f, 0.2f, 0.15f), 10f);
        b.BareLamp("roof.liftroom.lamp", RoofMain, new Vector3(8.3f, y + 2.4f, 14.4f), StairLamp, 6f);
        b.Prop("roof.stair.post", RoofMain, new Vector3(3.7f, y, 6.2f), new Vector3(3.9f, y + 2.6f, 6.4f), "railing", 1f);
        b.Scenery("roof.stair.sign", RoofMain, new Vector3(3.92f, y + 1.9f, 5.7f), new Vector3(3.96f, y + 2.5f, 6.9f), "sign_exit", 1.2f);
        b.BareLamp("roof.stair.lamp", Landing(Roof, true), new Vector3(1.8f, y + 2.2f, 0.3f), StairLamp, 7f);
        b.BareLamp("roof.stair.lamp.2", RoofMain, new Vector3(4.2f, y + 2.7f, 6.3f), new Vector3(0.3f, 1f, 0.4f), 5f);
    }

    /// <summary>The penthouse, which is the chairman's flat: a living room with a bar behind it, a dining room, his study, his bedroom.</summary>
    private static void FurnishPenthouse(LevelBuilder b, Storeyed s)
    {
        // The living room: two sofas and chairs round a low table on a rug, a piano by the glass, books.
        s.Show("a", "rug", 8f, 4f, 15.4f, 10f, 0f, 0.02f, "rug", 3f);
        s.Thing("a", "sofa.1", 9f, 8.6f, 12.6f, 9.6f, 0.8f, "cloth_red");
        s.Thing("a", "sofa.2", 9f, 4.4f, 12.6f, 5.4f, 0.8f, "cloth_red");
        s.Thing("a", "chair.1", 13.6f, 6.4f, 14.6f, 7.6f, 0.8f, "cloth_green");
        s.Thing("a", "table", 9.6f, 6.4f, 12f, 7.6f, 0.45f, "wood_polished", 1.5f);
        s.Thing("a", "piano", 12.2f, 0.9f, 14.6f, 2.9f, 1f, "wood_polished", 2f);
        s.Thing("a", "books", 9f, ChainZ1 - 0.45f, 12f, ChainZ1 - 0.02f, 2.3f, "bookshelf", 2.3f);
        s.Thing("a", "cabinet", 14f, ChainZ1 - 0.55f, 17.4f, ChainZ1 - 0.02f, 1f, "wood_polished", 1.4f);
        s.Show("a", "picture.1", 14.2f, ChainZ1 - 0.05f, 17.2f, ChainZ1, 1.2f, 2.5f, "painting_landscape", 2.4f);
        s.Show("a", "picture.2", AX0, 6f, AX0 + 0.05f, 9f, 1.1f, 2.5f, "painting_still", 2.4f);
        s.Planter("a", "palm.1", 16.8f, 1.2f);
        s.Planter("a", "palm.2", 4.8f, 11f);
        s.Lift();
        s.Light("a", "lamp", 11f, 7f, OfficeLamp * 0.75f, 10f);
        s.Light("a", "lamp.2", 6f, 3f, OfficeLamp * 0.5f, 7f);
        s.DeskLight("a", "table.lamp", 15.6f, 13.2f);
        s.DeskLight("a", "table.lamp.2", 10.8f, 7f);

        // The bar.
        s.Thing("a.bar", "counter", 9.4f, 17.6f, 15.4f, 18.3f, 1.05f, "wood_polished", 1.5f);
        s.Thing("a.bar", "back", 17.1f, 15f, 17.55f, 20f, 2.2f, "wine_rack", 1.4f);
        for (int i = 0; i < 4; i++)
        {
            s.Thing("a.bar", $"stool.{i + 1}", 9.9f + i * 1.4f, 18.9f, 10.3f + i * 1.4f, 19.3f, 0.7f, "brass", 0.5f);
        }

        s.Light("a.bar", "lamp", 12.4f, 17f, DeskLamp * 0.9f, 7f);

        // The dining room: a long table laid for ten, a sideboard, the family on the wall.
        s.Thing("b", "table", 20.6f, 5.6f, 26.4f, 7.4f, 0.78f, "wood_polished", 2f);
        s.Show("b", "settings", 20.8f, 5.8f, 26.2f, 7.2f, 0.78f, 0.81f, "place_setting", 0.9f);
        for (int i = 0; i < 5; i++)
        {
            float x = 20.9f + i * 1.15f;
            s.Thing("b", $"chair.s{i + 1}", x, 4.9f, x + 0.5f, 5.4f, 0.5f, "joinery", 0.6f);
            s.Thing("b", $"chair.n{i + 1}", x, 7.6f, x + 0.5f, 8.1f, 0.5f, "joinery", 0.6f);
        }

        s.Thing("b", "sideboard", 20f, ChainZ1 - 0.6f, 24f, ChainZ1 - 0.02f, 1f, "wood_polished", 1.4f);
        s.Show("b", "portrait.1", 20.4f, ChainZ1 - 0.05f, 21.8f, ChainZ1, 1.2f, 2.6f, "painting_portrait", 1.4f);
        s.Show("b", "portrait.2", 22.4f, ChainZ1 - 0.05f, 23.8f, ChainZ1, 1.2f, 2.6f, "painting_portrait", 1.4f);
        s.Show("b", "landscape", 25f, ChainZ1 - 0.05f, 28.2f, ChainZ1, 1.2f, 2.5f, "painting_landscape", 2.6f);
        s.Planter("b", "palm", 27.9f, 1.2f);
        s.Light("b", "lamp", 23.5f, 6.5f, DeskLamp * 0.95f, 9f, 0.5f);
        s.Light("b", "lamp.2", 23.5f, 11.6f, OfficeLamp * 0.5f, 7f);

        // The chairman's study: his desk square to the glass, his books, and his own picture, with a side table under it.
        s.Show("c", "rug", 32f, 3.4f, 39f, 9f, 0f, 0.02f, "rug", 3f);
        s.Thing("c", "desk", 34f, 5f, 37.4f, 6.4f, 0.8f, "wood_polished", 1.6f);
        s.Show("c", "blotter", 35f, 5.3f, 36.4f, 6.1f, 0.8f, 0.83f, "paper", 0.8f);
        s.Thing("c", "chair", 35.3f, 6.8f, 36.1f, 7.6f, 0.6f, "cloth_red", 0.6f);
        s.Thing("c", "books.1", FX1 - 0.45f, 6f, FX1 - 0.02f, 12.4f, 2.4f, "bookshelf", 2.4f);
        s.Thing("c", "books.2", 36f, ChainZ1 - 0.45f, 41.2f, ChainZ1 - 0.02f, 2.4f, "bookshelf", 2.4f);
        s.Thing("c", "side", 30.6f, ChainZ1 - 0.6f, 32.4f, ChainZ1 - 0.05f, 0.8f, "wood_dark", 1f);
        s.Show("c", "chairman", 30.8f, ChainZ1 - 0.05f, 32.2f, ChainZ1, 1.1f, 2.5f, "painting_portrait", 1.4f);
        s.Thing("c", "sofa", 30f, 5f, 31f, 8.4f, 0.8f, "cloth_green");
        b.Item(Cheque, Room(Penthouse, "c"), new Vector3(31.5f, s.Y + 0.86f, ChainZ1 - 0.4f), ItemKind.Quest);
        s.Light("c", "lamp", 35.6f, 6f, OfficeLamp * 0.7f, 9f);
        s.Light("c", "lamp.2", 32f, 11.6f, DeskLamp * 0.7f, 6f);
        s.DeskLight("c", "desk.lamp", 36.9f, 5.4f);

        // His bedroom.
        s.Thing("c.private", "bed", 37f, 17f, 39.4f, 19.4f, 0.55f, "blanket", 1.2f);
        s.Thing("c.private", "bedhead", 39.4f, 17f, 39.6f, 19.4f, 1.2f, "wood_polished", 1.2f);
        s.Thing("c.private", "wardrobe", 30f, 14.2f, 33f, 14.9f, 2.2f, "wood_dark", 1.6f);
        s.Thing("c.private", "dresser", 30f, 18f, 30.6f, 20f, 0.9f, "wood_polished", 1f);
        s.Show("c.private", "rug", 34f, 16.4f, 37f, 20f, 0f, 0.02f, "rug", 2.4f);
        s.Light("c.private", "lamp", 35.6f, 18f, DeskLamp * 0.8f, 7.5f);
    }

    /// <summary>The executive floor: a waiting room, the secretaries, the boardroom behind them, the two partners' office.</summary>
    private static void FurnishExecutive(LevelBuilder b, Storeyed s)
    {
        // The waiting room, and the pantry behind it.
        s.Thing("a", "reception", 8.4f, 5.6f, 11.6f, 6.5f, 1.05f, "wood_polished", 1.4f);
        s.Thing("a", "sofa.1", 4.2f, 5.4f, 5.1f, 8.8f, 0.8f, "cloth_green");
        s.Thing("a", "sofa.2", 6.4f, 10.4f, 9.6f, 11.3f, 0.8f, "cloth_green");
        s.Thing("a", "table", 6.2f, 6.6f, 7.4f, 7.8f, 0.45f, "wood_polished", 1f);
        s.Show("a", "picture", AX0, 5f, AX0 + 0.05f, 9.4f, 1.3f, 2.5f, "painting_landscape", 2.4f);
        s.Planter("a", "palm.1", 13f, 1.1f);
        s.Planter("a", "palm.2", 12.9f, 12.9f);
        s.Lift();
        s.Light("a", "lamp", 8.8f, 6.5f, OfficeLamp * 0.75f, 9.5f);
        s.DeskLight("a", "desk.lamp", 11.2f, 6f);
        s.Thing("a.pantry", "counter", 8.6f, 20.6f, 13.2f, 21.3f, 0.9f, "cloth_white", 1f);
        s.Thing("a.pantry", "fridge", 8.5f, 14.4f, 9.4f, 15.2f, 1.8f, "metal_panel", 1f);
        s.Light("a.pantry", "lamp", 10.8f, 18f, OfficeLamp * 0.5f, 6f);

        // The secretaries: two rows of three desks, a bank of cabinets down the middle to stand behind.
        for (int i = 0; i < 3; i++)
        {
            s.Desk("b", $"desk.s{i + 1}", 16f + i * 3.8f, 4.6f, 2f, "paper");
            s.Desk("b", $"desk.n{i + 1}", 16f + i * 3.8f, 9.6f, 2f, "paper");
        }

        s.Thing("b", "cabinets.1", 16.4f, 7f, 20.4f, 7.6f, 1.5f, "filing_cabinet", 1.5f);
        s.Thing("b", "cabinets.2", 22.4f, 7f, 26.4f, 7.6f, 1.5f, "filing_cabinet", 1.5f);
        s.Thing("b", "copier", 14.3f, 1f, 15.3f, 1.9f, 1.2f, "metal_panel", 1f);
        s.Show("b", "calendar", 15.4f, ChainZ1 - 0.05f, 18.6f, ChainZ1, 1.2f, 2.4f, "notice_board", 2f);
        s.Show("b", "partners", 23.6f, ChainZ1 - 0.05f, 27.4f, ChainZ1, 1.3f, 2.5f, "painting_still", 2f);
        s.Light("b", "lamp", 18f, 6.5f, OfficeLamp * 0.7f, 9f);
        s.Light("b", "lamp.2", 24.5f, 6.5f, OfficeLamp * 0.7f, 9f);
        s.DeskLight("b", "desk.lamp", 17.6f, 5f);
        s.DeskLight("b", "desk.lamp.2", 25.2f, 10f);

        // The boardroom behind them: one long table, six chairs a side, the partners on the wall.
        s.Thing("b.boardroom", "table", 17.4f, 17.2f, 27f, 19f, 0.78f, "wood_polished", 2.4f);
        for (int i = 0; i < 6; i++)
        {
            float x = 17.8f + i * 1.55f;
            s.Thing("b.boardroom", $"chair.s{i + 1}", x, 16.5f, x + 0.5f, 17f, 0.5f, "joinery", 0.6f);
            s.Thing("b.boardroom", $"chair.n{i + 1}", x, 19.2f, x + 0.5f, 19.7f, 0.5f, "joinery", 0.6f);
        }

        s.Show("b.boardroom", "partner.1", 29.95f, 15.4f, 30f, 16.8f, 1.1f, 2.5f, "painting_portrait", 1.4f);
        s.Show("b.boardroom", "partner.2", 29.95f, 17.4f, 30f, 18.8f, 1.1f, 2.5f, "painting_portrait", 1.4f);
        s.Show("b.boardroom", "partner.3", 29.95f, 19.4f, 30f, 20.8f, 1.1f, 2.5f, "painting_portrait", 1.4f);
        s.Show("b.boardroom", "map", 14.4f, 15.4f, 14.45f, 20.6f, 1f, 2.6f, "plans_map", 4f);
        s.Light("b.boardroom", "lamp", 22.2f, 18.1f, DeskLamp * 0.9f, 9f, 0.5f);

        // The partners. One desk has the terminal the ledger is kept on; the other has the slip.
        s.Show("c", "rug", 30f, 4f, 41f, 10f, 0f, 0.02f, "rug", 3.4f);
        s.Desk("c", "desk.1", 30.6f, 6f, 2.8f, "console", 1.3f);
        s.Desk("c", "desk.2", 36.6f, 6f, 2.8f, "paper", 1.3f);
        s.Thing("c", "cabinets", 29f, ChainZ1 - 0.6f, 33f, ChainZ1 - 0.05f, 1.5f, "filing_cabinet", 1.5f);
        s.Show("c", "map", 34f, ChainZ1 - 0.05f, 38.6f, ChainZ1, 1f, 2.6f, "plans_map", 3.6f);
        s.Thing("c", "books", FX1 - 0.45f, 7f, FX1 - 0.02f, 12.4f, 2.3f, "bookshelf", 2.3f);
        s.Thing("c", "sofa", 33.4f, 11f, 37f, 12f, 0.8f, "cloth_red");
        s.Planter("c", "palm", 28.9f, 1.1f);
        b.Device(new DeviceDef { Id = LedgerSpot, Room = Room(Executive, "c"), Position = new Vector3(32f, s.Y + 1f, 5.97f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Copier, Holds = Ledger });
        b.Item(Combination, Room(Executive, "c"), new Vector3(38f, s.Y + 0.86f, 6.12f), ItemKind.Code);
        s.Light("c", "lamp", 35f, 5.4f, OfficeLamp * 0.75f, 10f);
        s.DeskLight("c", "desk.lamp", 39f, 6.6f);
        s.DeskLight("c", "desk.lamp.2", 31f, 6.9f);
    }

    /// <summary>The records floor: a reading room, the stacks with the guard room and the sorting room behind them, the strongroom.</summary>
    private static void FurnishRecords(LevelBuilder b, Storeyed s)
    {
        s.Thing("a", "table.1", 5.5f, 4.6f, 8f, 5.8f, 0.78f, "wood_dark", 1.4f);
        s.Thing("a", "table.2", 9.4f, 4.6f, 11.9f, 5.8f, 0.78f, "wood_dark", 1.4f);
        s.Thing("a", "table.3", 7.4f, 9f, 9.9f, 10.2f, 0.78f, "wood_dark", 1.4f);
        s.Thing("a", "index", 7.4f, ChainZ1 - 0.5f, 13.4f, ChainZ1 - 0.02f, 1.4f, "card_index", 1.4f);
        s.Thing("a", "counter", 12f, 7f, 12.7f, 12f, 1.05f, "wood_dark", 1.4f);
        s.Lift();
        s.Light("a", "lamp", 8.8f, 6f, OfficeLamp * 0.9f, 10f);
        s.DeskLight("a", "lamp.table", 10.6f, 5.2f);

        // The stacks: six bays of shelving in two blocks, with an aisle across the middle and one at each end.
        for (int i = 0; i < 6; i++)
        {
            float x = 16.4f + i * 2.35f;
            string skin = i % 2 == 0 ? "box_files" : "bookshelf";
            s.Thing("b", $"stack.s{i + 1}", x, 1.6f, x + 0.7f, 5.8f, 2.3f, skin, 2.3f);
            s.Thing("b", $"stack.n{i + 1}", x, 7.8f, x + 0.7f, 12.4f, 2.3f, skin, 2.3f);
        }

        s.Thing("b", "trolley", 14.4f, 12f, 15.2f, 12.6f, 0.9f, "box_files", 0.9f);
        s.Light("b", "lamp", 19f, 6.8f, OfficeLamp * 0.8f, 9f);
        s.Light("b", "lamp.2", 26.6f, 6.8f, OfficeLamp * 0.8f, 9f);
        s.Light("b", "lamp.3", 22.6f, 1f, OfficeLamp * 0.5f, 7f);
        s.Light("b", "lamp.4", 22.6f, 12.8f, OfficeLamp * 0.5f, 7f);

        // The guard room: a table, lockers, and what is kept in them.
        s.Thing("b.guardroom", "table", 15.6f, 19f, 18.4f, 20f, 0.78f, "metal_panel", 1.2f);
        s.Thing("b.guardroom", "lockers", 22.8f, 15f, 23.6f, 19f, 1.9f, "metal_panel", 1f);
        s.Thing("b.guardroom", "cot", 15.3f, 15f, 17.3f, 15.9f, 0.45f, "blanket", 1f);
        b.Weapon("tower.rifle", Room(Records, "b.guardroom"), new Vector3(16.4f, s.Y, 17.8f), "kolt_varga_74");
        b.Weapon("tower.shotgun", Room(Records, "b.guardroom"), new Vector3(17.8f, s.Y, 17.8f), "harrow12");
        b.Item("tower.armour", Room(Records, "b.guardroom"), new Vector3(21.6f, s.Y, 17f), ItemKind.Armour);
        s.Light("b.guardroom", "lamp", 19.4f, 18f, OfficeLamp * 0.9f, 7f);

        // The sorting room: where the post for the files comes up.
        s.Thing("b.sorting", "pigeonholes", 24.65f, 15f, 25.2f, 20f, 1.6f, "mailboxes", 1.4f);
        s.Thing("b.sorting", "table", 26f, 17f, 29f, 18.2f, 0.78f, "wood_dark", 1.4f);
        s.Light("b.sorting", "lamp", 27.6f, 18f, OfficeLamp * 0.6f, 6.5f);

        // The strongroom: deed boxes down both sides, a table, and the safe in the back wall.
        s.Thing("c", "boxes.1", 31.2f, 1.6f, 31.9f, 9f, 2.1f, "box_files", 2f);
        s.Thing("c", "boxes.2", FX1 - 0.7f, 6.4f, FX1 - 0.02f, 13f, 2.1f, "box_files", 2f);
        s.Thing("c", "boxes.3", 33f, 0.4f, 39f, 1f, 2.1f, "box_files", 2f);
        s.Thing("c", "table", 35f, 6f, 38f, 7.4f, 0.78f, "metal_panel", 1.2f);
        s.Thing("c", "cage", 39f, 3.4f, 39.2f, 9f, 2.1f, "fence_wire", 1.4f);
        s.Thing("c", "safe", 36f, ChainZ1 - 0.75f, 37.4f, ChainZ1 - 0.05f, 1.8f, "door_blast", 1.8f);
        b.Device(new DeviceDef
        {
            Id = Safe, Room = Room(Records, "c"), Position = new Vector3(36.7f, s.Y + 1.2f, ChainZ1 - 0.78f), Kind = DeviceKind.Safe, Combination = SafeNumbers, Key = Combination,
            Holds = MoneyTrail, Needed = true,
        });
        s.Light("c", "lamp", 36.6f, 7f, new Vector3(0.75f, 0.85f, 0.95f), 10f);
        FurnishVaultSecurity(b, s);
    }

    /// <summary>Where the strongroom's three beams cross it, west to east, in metres along X: between its door and its safe.</summary>
    public static IReadOnlyList<float> VaultBeamX { get; } = [32.6f, 33.8f, 34.9f];

    /// <summary>
    /// The strongroom's security (Gavin, 25 Dec 2026: "Maybe implement a device as we hadnt had any for a
    /// while"; he chose "security on the strongroom"). Three beams from the front of the room to the back,
    /// between the door and the safe: one to step over, one to duck, one that rides up and down. A camera
    /// in the back corner that sees the safe and the door. Either is the alarm, which brings the armed
    /// response up before the safe is open. A terminal in the guard room switches all of it off; the
    /// camera can be shot out from the door; the beams can be got past by hand. Every number is a first guess.
    /// </summary>
    private static void FurnishVaultSecurity(LevelBuilder b, Storeyed s)
    {
        string vault = Room(Records, "c"), guardRoom = Room(Records, "b.guardroom");
        const float Front = 1.05f, Back = ChainZ1 - 0.05f;
        LaserDef Across(int index, float height) => new()
        {
            Id = VaultBeams[index], Room = vault, From = new Vector3(VaultBeamX[index], s.Y + height, Front), To = new Vector3(VaultBeamX[index], s.Y + height, Back),
        };

        b.Laser(Across(0, 0.3f));
        b.Laser(Across(1, 1.5f));
        b.Laser(Across(2, 0.3f) with { Pattern = LaserPattern.Sweep, Travel = new Vector3(0f, 1.4f, 0f), PeriodSeconds = 5f });

        // The beams' posts at the back wall, so there is something they come out of.
        for (int i = 0; i < VaultBeamX.Count; i++)
        {
            s.Show("c", $"beam.post.{i + 1}", VaultBeamX[i] - 0.06f, Back - 0.02f, VaultBeamX[i] + 0.06f, Back + 0.04f, 0.1f, 1.9f, "metal_panel", 1f);
        }

        b.Device(new DeviceDef
        {
            Id = VaultCamera, Room = vault, Position = new Vector3(FX1 - 0.25f, s.Y + 2.7f, 12.6f), Kind = DeviceKind.Camera,
            YawDegrees = 90f, SweepDegrees = 22f, RangeMetres = 12.5f, ConeDegrees = 24f, PeriodSeconds = 7f,
        });

        // The switch for it: a console against the guard room's back wall, behind whoever is at the lockers.
        s.Thing("b.guardroom", "console", 19.6f, 21.3f, 21.4f, Depth - 0.05f, 1.1f, "console", 1.2f);
        b.BareLamp("f2.guardroom.screens", guardRoom, new Vector3(20.5f, s.Y + 1.7f, 20.9f), new Vector3(0.5f, 0.85f, 0.65f), 4f);
        b.Device(new DeviceDef
        {
            Id = VaultTerminal, Room = guardRoom, Position = new Vector3(20.5f, s.Y + 1.25f, 21.26f), Kind = DeviceKind.Terminal, Links = [.. VaultBeams, VaultCamera],
            Menu =
            [
                new TerminalEntry("STRONGROOM CAMERA", TerminalAction.WatchCamera, VaultCamera),
                new TerminalEntry("STRONGROOM BEAMS AND CAMERA", TerminalAction.SwitchPower),
            ],
        });
    }
}
