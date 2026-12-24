using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands on each floor: the penthouse's lounge, boardroom and chairman's office; the partners'
// office, the secretaries' desks and the waiting room; the reading room, the stacks and the strongroom;
// the trading floor's rows of desks and screens; the lobby. And the things the mission is about: the
// safe, the slip with its combination, the partners' terminal, the cheque, the guard room's guns.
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

        /// <summary>A lamp in the ceiling.</summary>
        public void Light(string part, string name, float x, float z, Vector3 colour, float radius) =>
            b.Lamp($"{Room(floor, part)}.{name}", Room(floor, part), new Vector3(x, Y + Ceiling - 0.15f, z), colour, radius);

        /// <summary>A lamp on a desk: small, warm, and breakable.</summary>
        public void DeskLight(string part, string name, float x, float z) =>
            b.BareLamp($"{Room(floor, part)}.{name}", Room(floor, part), new Vector3(x, Y + 1.15f, z), DeskLamp, 3.2f, breakable: true);

        /// <summary>The lifts, in the back wall of room A: two pairs of steel doors and a call plate. Shut for the night.</summary>
        public void Lifts()
        {
            Show("a", "lift.1", 9.5f, ChainZ1 - 0.06f, 10.9f, ChainZ1, 0f, 2.2f, "door_metal", 1.4f);
            Show("a", "lift.2", 11.1f, ChainZ1 - 0.06f, 12.5f, ChainZ1, 0f, 2.2f, "door_metal", 1.4f);
            Show("a", "lift.plate", 10.93f, ChainZ1 - 0.05f, 11.07f, ChainZ1, 1.05f, 1.3f, "brass", 0.3f);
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

        // The landings: a lamp over each, and the floor's number by the door.
        for (int floor = Lobby; floor <= Penthouse; floor++)
        {
            float top = FloorY(floor) + Ceiling - 0.15f;
            b.Lamp($"f{floor}.west.lamp", Landing(floor, true), new Vector3(1.8f, top, 3f), StairLamp, 6f);
            b.Lamp($"f{floor}.east.lamp", Landing(floor, false), new Vector3(Width - 1.8f, top, 3f), StairLamp, 6f);
            string sign = floor switch { Lobby => "floor_g", Trading => "floor_1", Records => "floor_2", Executive => "floor_3", _ => "sign_exit" };
            b.Scenery($"f{floor}.west.sign", Landing(floor, true), new Vector3(WestX1 - 0.04f, FloorY(floor) + 1.5f, 4.2f), new Vector3(WestX1, FloorY(floor) + 2f, 4.8f), sign, 0.6f);
            b.Scenery($"f{floor}.east.sign", Landing(floor, false), new Vector3(EastX0, FloorY(floor) + 1.5f, 4.2f), new Vector3(EastX0 + 0.04f, FloorY(floor) + 2f, 4.8f), sign, 0.6f);
        }
    }

    /// <summary>The roof: plant in steel housings, a tank, ducts. Cover, and something to be put down behind.</summary>
    private static void FurnishRoof(LevelBuilder b)
    {
        float y = FloorY(Roof);
        (string Name, float X0, float Z0, float X1, float Z1, float Top, string Skin)[] plant =
        [
            ("plant.1", 24f, 2f, 27f, 4.4f, 1.9f, "metal_panel"), ("plant.2", 17f, 9.6f, 21f, 12.4f, 2.2f, "metal_panel"),
            ("tank", 11f, 10.6f, 13.4f, 13f, 2.6f, "hull_plate"), ("duct.1", 18f, 3f, 22f, 3.8f, 0.9f, "vent_grille"),
            ("duct.2", 6f, 11.4f, 9.4f, 12.2f, 0.9f, "vent_grille"), ("liftroom", 9.2f, 0.4f, 12.8f, 3.2f, 2.6f, "concrete_wall"),
        ];
        foreach ((string name, float x0, float z0, float x1, float z1, float top, string skin) in plant)
        {
            b.Prop($"roof.{name}", RoofMain, new Vector3(x0, y, z0), new Vector3(x1, y + top, z1), skin, 1.6f);
        }

        b.BareLamp("roof.beacon", RoofMain, new Vector3(11f, y + 2.9f, 1.8f), new Vector3(1.1f, 0.2f, 0.15f), 7f);
        b.BareLamp("roof.stair.lamp", Landing(Roof, true), new Vector3(1.8f, y + 2.2f, 0.3f), StairLamp, 6f);
    }

    /// <summary>The penthouse: a lounge with a bar behind it, the boardroom, the chairman's office and his private room.</summary>
    private static void FurnishPenthouse(LevelBuilder b, Storeyed s)
    {
        // The lounge.
        s.Thing("a", "sofa.1", 5f, 6.2f, 7.6f, 7.1f, 0.8f, "cloth_red");
        s.Thing("a", "sofa.2", 8.6f, 6.2f, 11.2f, 7.1f, 0.8f, "cloth_red");
        s.Thing("a", "table", 6.6f, 4.5f, 9.6f, 5.3f, 0.45f, "wood_polished", 1.5f);
        s.Show("a", "rug", 5f, 4f, 11.2f, 7.4f, 0f, 0.02f, "rug", 3f);
        s.Show("a", "picture", 4.6f, ChainZ1 - 0.05f, 6.2f, ChainZ1, 1.2f, 2.2f, "painting_landscape", 1.6f);
        s.Lifts();
        s.Light("a", "lamp", 8.3f, 5f, OfficeLamp * 0.6f, 7f);
        s.DeskLight("a", "table.lamp", 8.1f, 4.9f);

        // The bar.
        s.Thing("a.bar", "counter", 4.6f, 11.4f, 8.2f, 12f, 1.05f, "wood_polished", 1.5f);
        s.Show("a.bar", "bottles", 4.4f, Depth - 0.3f, 8.4f, Depth - 0.02f, 0.6f, 2f, "wine_rack", 1.4f);
        s.Light("a.bar", "lamp", 6.4f, 12f, DeskLamp * 0.7f, 4.5f);

        // The boardroom: one long table, four chairs a side, the partners on the wall.
        s.Thing("b", "table", 14.6f, 3.6f, 19.4f, 5.6f, 0.78f, "wood_polished", 2f);
        for (int i = 0; i < 4; i++)
        {
            float x = 14.9f + i * 1.2f;
            s.Thing("b", $"chair.s{i + 1}", x, 3f, x + 0.45f, 3.45f, 0.45f, "joinery", 0.6f);
            s.Thing("b", $"chair.n{i + 1}", x, 5.75f, x + 0.45f, 6.2f, 0.45f, "joinery", 0.6f);
        }

        s.Show("b", "partner.1", 14.4f, ChainZ1 - 0.05f, 15.6f, ChainZ1, 1.1f, 2.4f, "painting_portrait", 1.3f);
        s.Show("b", "partner.2", 16.4f, ChainZ1 - 0.05f, 17.6f, ChainZ1, 1.1f, 2.4f, "painting_portrait", 1.3f);
        s.Show("b", "partner.3", 18.4f, ChainZ1 - 0.05f, 19.6f, ChainZ1, 1.1f, 2.4f, "painting_portrait", 1.3f);
        s.Light("b", "lamp", 17f, 4.6f, OfficeLamp * 0.6f, 7f);

        // The chairman's office: his desk, his books, and his own picture, with a side table under it.
        s.Thing("c", "desk", 24f, 4f, 27f, 5.2f, 0.8f, "wood_polished", 1.6f);
        s.Show("c", "blotter", 24.9f, 4.3f, 26.1f, 4.9f, 0.8f, 0.83f, "paper", 0.8f);
        s.Thing("c", "chair", 25.2f, 5.5f, 25.8f, 6.1f, 0.5f, "cloth_red", 0.6f);
        s.Thing("c", "books", 29.6f, 5.2f, 30.05f, 9.2f, 2.2f, "bookshelf", 2.2f);
        s.Thing("c", "side", 22.4f, 9.25f, 23.8f, ChainZ1 - 0.05f, 0.8f, "wood_dark", 1f);
        s.Show("c", "chairman", 22.5f, ChainZ1 - 0.05f, 23.7f, ChainZ1, 1.1f, 2.4f, "painting_portrait", 1.3f);
        b.Item(Cheque, Room(Penthouse, "c"), new Vector3(23.1f, s.Y + 0.86f, 9.4f), ItemKind.Quest);
        s.Light("c", "lamp", 25.6f, 5f, OfficeLamp * 0.6f, 7f);
        s.DeskLight("c", "desk.lamp", 26.5f, 4.5f);

        // His private room.
        s.Thing("c.private", "daybed", 24f, 12.6f, 26.2f, 13.6f, 0.5f, "blanket", 1f);
        s.Thing("c.private", "wardrobe", 28.6f, 10.6f, 29.6f, 12.4f, 2.1f, "wood_dark", 1.6f);
        s.Light("c.private", "lamp", 26.6f, 12f, DeskLamp * 0.6f, 4.5f);
    }

    /// <summary>The executive floor: the two partners' office, the secretaries, a waiting room.</summary>
    private static void FurnishExecutive(LevelBuilder b, Storeyed s)
    {
        // The partners. One desk has the terminal the ledger is kept on; the other has the slip.
        s.Desk("c", "desk.1", 23f, 5f, 2.4f, "console", 1.2f);
        s.Desk("c", "desk.2", 26.4f, 5f, 2.4f, "paper", 1.2f);
        s.Thing("c", "cabinets", 22f, 9.25f, 24.4f, ChainZ1 - 0.05f, 1.5f, "filing_cabinet", 1.5f);
        s.Show("c", "map", 25.4f, ChainZ1 - 0.05f, 28.4f, ChainZ1, 1.1f, 2.5f, "plans_map", 3f);
        b.Device(new DeviceDef { Id = LedgerSpot, Room = Room(Executive, "c"), Position = new Vector3(24.2f, s.Y + 1f, 4.97f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Copier, Holds = Ledger });
        b.Item(Combination, Room(Executive, "c"), new Vector3(27.6f, s.Y + 0.86f, 4.9f), ItemKind.Code);
        s.Light("c", "lamp", 25.6f, 4f, OfficeLamp * 0.6f, 7f);
        s.DeskLight("c", "desk.lamp", 28.4f, 5.6f);

        // The secretaries.
        s.Desk("b", "desk.1", 14.6f, 4.4f, 1.6f, "paper");
        s.Desk("b", "desk.2", 17.4f, 4.4f, 1.6f, "paper");
        s.Desk("b", "desk.3", 18.1f, 8.6f, 1.6f, "paper");
        s.Thing("b", "cabinets", 20.2f, 7.4f, 20.8f, 9.4f, 1.5f, "filing_cabinet", 1.5f);
        s.Light("b", "lamp", 17f, 5f, OfficeLamp * 0.6f, 7f);
        s.DeskLight("b", "desk.lamp", 18.6f, 4.8f);

        // The files behind them.
        for (int i = 0; i < 3; i++)
        {
            s.Thing("b.files", $"shelf.{i + 1}", 14f + i * 2.2f, 11.2f, 14.6f + i * 2.2f, 13.6f, 2.1f, "box_files", 2f);
        }

        s.Light("b.files", "lamp", 17f, 12f, OfficeLamp * 0.4f, 5f);

        // The waiting room, and the pantry behind it.
        s.Thing("a", "reception", 8f, 5f, 10.4f, 5.8f, 1.05f, "wood_polished", 1.4f);
        s.Thing("a", "sofa", 4.1f, 5.2f, 4.9f, 8.2f, 0.8f, "cloth_green");
        s.Show("a", "picture", 4.6f, ChainZ1 - 0.05f, 8.4f, ChainZ1, 1.4f, 2.4f, "painting_still", 1.4f);
        s.Lifts();
        s.Light("a", "lamp", 8.3f, 5f, OfficeLamp * 0.6f, 7f);
        s.Thing("a.pantry", "counter", 4.4f, 13f, 8.4f, 13.7f, 0.9f, "cloth_white", 1f);
        s.Light("a.pantry", "lamp", 6.4f, 12f, OfficeLamp * 0.4f, 4.5f);
    }

    /// <summary>The records floor: a reading room, the stacks with the guard room behind them, the strongroom.</summary>
    private static void FurnishRecords(LevelBuilder b, Storeyed s)
    {
        s.Thing("a", "table.1", 5.5f, 4.6f, 8f, 5.6f, 0.78f, "wood_dark", 1.4f);
        s.Thing("a", "table.2", 9f, 4.6f, 11.5f, 5.6f, 0.78f, "wood_dark", 1.4f);
        s.Thing("a", "index", 4.2f, 9.25f, 8.6f, ChainZ1 - 0.05f, 1.3f, "card_index", 1.3f);
        s.Lifts();
        s.Light("a", "lamp", 8.3f, 5f, OfficeLamp * 0.8f, 8f);

        // The stacks: three rows of shelving across the room, with the way through at either end.
        for (int i = 0; i < 3; i++)
        {
            float x = 14.6f + i * 1.9f;
            s.Thing("b", $"stack.{i + 1}", x, 3.9f, x + 0.6f, 6.3f, 2.2f, i == 1 ? "bookshelf" : "box_files", 2.2f);
        }

        s.Light("b", "lamp", 17f, 7.8f, OfficeLamp * 0.7f, 7.5f);
        s.Light("b", "lamp.2", 17f, 2f, OfficeLamp * 0.6f, 6f);

        // The guard room: a table, lockers, and what is kept in them.
        s.Thing("b.guardroom", "table", 14.2f, 12.6f, 16.6f, 13.5f, 0.78f, "metal_panel", 1.2f);
        s.Thing("b.guardroom", "lockers", 19.6f, 10.5f, 20.3f, 11.6f, 1.9f, "metal_panel", 1f);
        b.Weapon("tower.rifle", Room(Records, "b.guardroom"), new Vector3(15f, s.Y, 11.6f), "kolt_varga_74");
        b.Weapon("tower.shotgun", Room(Records, "b.guardroom"), new Vector3(16.2f, s.Y, 11.6f), "harrow12");
        b.Item("tower.armour", Room(Records, "b.guardroom"), new Vector3(18.4f, s.Y, 11.2f), ItemKind.Armour);
        s.Light("b.guardroom", "lamp", 17f, 12f, OfficeLamp * 0.8f, 5.5f);

        // The strongroom: deed boxes, a table, and the safe in the back wall.
        s.Thing("c", "boxes", 22f, 9.25f, 24.4f, ChainZ1 - 0.05f, 2f, "box_files", 2f);
        s.Thing("c", "table", 23.6f, 3.8f, 25.8f, 4.8f, 0.78f, "metal_panel", 1.2f);
        s.Thing("c", "safe", 25f, 9.2f, 26.2f, ChainZ1 - 0.05f, 1.7f, "door_blast", 1.7f);
        b.Device(new DeviceDef
        {
            Id = Safe, Room = Room(Records, "c"), Position = new Vector3(25.6f, s.Y + 1.2f, 9.17f), Kind = DeviceKind.Safe, Combination = SafeNumbers, Key = Combination,
            Holds = MoneyTrail, Needed = true,
        });
        s.Light("c", "lamp", 25.6f, 5f, new Vector3(0.75f, 0.85f, 0.95f), 8f);
    }

    /// <summary>The trading floor: rows of desks with screens on them, glass between, a server room and a kitchen behind.</summary>
    private static void FurnishTrading(LevelBuilder b, Storeyed s)
    {
        foreach (string part in (string[])["a", "b", "c"])
        {
            float x0 = part switch { "a" => 5f, "b" => 14.2f, _ => 22.4f };
            for (int row = 0; row < 2; row++)
            {
                for (int i = 0; i < 2; i++)
                {
                    // Clear of the lifts' wall in room A, and of the doors at z 2.6 and 7.4.
                    s.Desk(part, $"desk.{row + 1}.{i + 1}", x0 + i * 3f, 4.4f + row * 1.3f, 2.2f);
                }
            }

            s.Light(part, "lamp", x0 + 2.6f, 3f, OfficeLamp, 9f);
            s.Light(part, "lamp.2", x0 + 2.6f, 8f, OfficeLamp * 0.8f, 7f);
        }

        // Glass between the dealers and the way through: it goes with the first burst.
        b.Glass("f1.b.glass.1", Room(Trading, "b"), new Vector3(14.2f, s.Y, 8f), new Vector3(16.4f, s.Y + 2.2f, 8.06f));
        b.Glass("f1.b.glass.2", Room(Trading, "b"), new Vector3(17.2f, s.Y, 8f), new Vector3(19.4f, s.Y + 2.2f, 8.06f));
        b.Glass("f1.c.glass", Room(Trading, "c"), new Vector3(22.4f, s.Y, 8f), new Vector3(27.6f, s.Y + 2.2f, 8.06f));
        s.Show("a", "board", 4.4f, ChainZ1 - 0.05f, 8.8f, ChainZ1, 1.1f, 2.5f, "notice_board", 2.2f);
        s.Lifts();

        for (int i = 0; i < 3; i++)
        {
            s.Thing("b.server", $"rack.{i + 1}", 14f + i * 2.2f, 11.4f, 14.7f + i * 2.2f, 13.6f, 2f, "console", 1.4f);
        }

        b.Change(Room(Trading, "b.server"), def => def with { Hum = 0.7f });
        s.Light("b.server", "lamp", 17f, 12f, new Vector3(0.5f, 0.8f, 0.95f), 5f);
        s.Thing("c.kitchen", "counter", 24f, 13f, 29.4f, 13.7f, 0.9f, "cloth_white", 1f);
        s.Light("c.kitchen", "lamp", 26.6f, 12f, OfficeLamp * 0.7f, 5f);
    }

    /// <summary>The lobby: the night desk, the hall with its reception, the doors.</summary>
    private static void FurnishLobby(LevelBuilder b, Storeyed s)
    {
        s.Thing("a", "desk", 6f, 5f, 9f, 5.9f, 1.05f, "wood_dark", 1.4f);
        s.Show("a", "screens", 6.4f, 5.2f, 8.6f, 5.7f, 1.05f, 1.5f, "monitors", 1f);
        s.Lifts();
        s.Light("a", "lamp", 8.3f, 5f, OfficeLamp, 9f);
        s.Thing("a.post", "sorting", 4.4f, 13f, 8.4f, 13.7f, 1.2f, "mailboxes", 1.2f);
        s.Light("a.post", "lamp", 6.4f, 12f, OfficeLamp * 0.6f, 4.5f);

        s.Thing("b", "reception", 15.4f, 4.6f, 18.6f, 5.6f, 1.05f, "wood_polished", 1.6f);
        s.Thing("b", "planter.1", 13.6f, 8.6f, 14.6f, 9.6f, 0.9f, "hedge", 1f);
        s.Thing("b", "planter.2", 19.4f, 8.6f, 20.4f, 9.6f, 0.9f, "hedge", 1f);
        s.Show("b", "name", 15.4f, ChainZ1 - 0.05f, 18.6f, ChainZ1, 1.6f, 2.6f, "brass", 1f);
        s.Light("b", "lamp", 17f, 3f, OfficeLamp, 9f);
        s.Light("b", "lamp.2", 17f, 8f, OfficeLamp * 0.8f, 7f);

        s.Thing("c", "bench.1", 22f, 8.8f, 25f, 9.5f, 0.5f, "wood_polished", 1.4f);
        s.Thing("c", "bench.2", 26.4f, 8.8f, 29.4f, 9.5f, 0.5f, "wood_polished", 1.4f);
        s.Thing("c", "pillar.1", 23.2f, 3.6f, 24f, 4.4f, Ceiling, "wall_stone", 1.2f);
        s.Thing("c", "pillar.2", 27.2f, 3.6f, 28f, 4.4f, Ceiling, "wall_stone", 1.2f);
        s.Show("c", "exit", 25.2f, 0.02f, 26f, 0.06f, 2.4f, 2.7f, "sign_exit", 0.8f);
        s.Light("c", "lamp", 25.6f, 5f, OfficeLamp, 9f);
    }
}
