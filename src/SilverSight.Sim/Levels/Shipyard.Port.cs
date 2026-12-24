using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes the quay a port (R29's review: "a wide, flat, empty slab", "the sky is black and there is
// nothing beyond the level", "dark red planks with nothing in them"). On the ground: the cranes' rails,
// the painted edge, berth numbers, standing water, a container under each crane and a tractor with its
// trailer. On the containers: doors and boards. Along the water: the quay's wall, tyres hung as fenders,
// piles. And beyond: the town's lamps across the harbour, ships lying off, buoys, a breakwater's light,
// a gasholder and chimneys behind the sheds. None of what is beyond can be got to.
public static partial class Shipyard
{
    private static readonly string[] ContainerColours = ["container_red", "container_blue", "container_green", "container_rust"];

    private static void BuildPort(Site s)
    {
        LevelBuilder b = s.Builder;

        // Something standing on the quay, in one piece of ground: said if it is not.
        void Stand(string id, float x0, float z0, float x1, float z1, float top, string texture, float metres = 1f, float bottom = 0f)
        {
            string room = s.Yard.At((x0 + x1) / 2f, (z0 + z1) / 2f);
            bool whole = room.Length > 0 && s.Yard.At(x0, z0) == room && s.Yard.At(x1, z0) == room && s.Yard.At(x0, z1) == room && s.Yard.At(x1, z1) == room;
            if (!whole)
            {
                s.Trouble.Add($"'{id}' at ({x0}, {z0}) to ({x1}, {z1}) does not stand on one piece of ground.");
                return;
            }

            b.Prop(id, room, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture, metres);
        }

        // Something painted or lying on the quay's surface: looked at, walked over. Left out where there is no ground under its middle.
        void Flat(string id, float x0, float z0, float x1, float z1, string texture, float metres, float lift = 0.012f)
        {
            if (s.Yard.At((x0 + x1) / 2f, (z0 + z1) / 2f) is { Length: > 0 } ground)
            {
                b.Scenery(id, ground, new Vector3(x0, lift - 0.008f, z0), new Vector3(x1, lift, z1), texture, metres);
            }
        }

        // Something far off or out of reach, only looked at: filed under the apron's ground.
        string apron = s.Ground(100f, 50f), road = s.Ground(100f, 12f);
        void Far(string id, Vector3 min, Vector3 max, string texture, float metres, string? under = null) => b.Scenery(id, under ?? apron, min, max, texture, metres);

        // The cranes' rails, the length of the apron, and the yellow line along the water's edge.
        for (float x = 40f; x < 198f; x += 6f)
        {
            Flat($"rail.north.{x:0}", x, 37.5f, x + 6f, 37.66f, "hull_rust", 2f, 0.05f);
            Flat($"rail.south.{x:0}", x, 44.34f, x + 6f, 44.5f, "hull_rust", 2f, 0.05f);
        }

        for (float x = 12f; x < 194f; x += 6f)
        {
            Flat($"edge.line.{x:0}", x, 54.2f, x + 6f, 54.5f, "quay_paint", 1f);
        }

        // The road's dashes, and a number at each berth.
        for (float x = 46f; x < 198f; x += 6f)
        {
            Flat($"road.dash.{x:0}", x, 11.9f, x + 3f, 12.1f, "quay_paint", 1f);
        }

        float[] berths = [20f, 46f, 72f, 98f, 124f, 150f, 176f];
        for (int i = 0; i < berths.Length; i++)
        {
            Flat($"berth.{i + 1}", berths[i] - 3.4f, 50.6f, berths[i] - 1.4f, 52.6f, "quay_number", 2f);
        }

        // Standing water: it is raining.
        (float X, float Z, float Size)[] pools =
        [
            (30f, 49f, 3f), (52f, 51f, 2.4f), (64f, 47.4f, 2f), (79f, 52f, 3.2f), (94f, 48.5f, 2.6f), (114f, 51.6f, 3f), (133f, 50f, 2.4f),
            (146f, 47f, 2.8f), (158f, 52f, 3f), (172f, 50.6f, 2.2f), (190f, 51f, 3f), (56f, 13f, 2.4f), (84f, 10.5f, 2f), (112f, 13.5f, 2.8f),
            (150f, 11f, 2.2f), (176f, 13f, 2.6f), (75f, 35f, 2.4f), (104f, 36f, 2.2f), (140f, 36.5f, 2.6f), (182f, 35f, 2.4f), (40f, 40f, 3f),
            (24f, 42f, 2.2f), (100f, 22.5f, 1.8f), (125f, 29f, 2f), (59.5f, 26f, 1.6f), (165.5f, 21f, 1.6f),
        ];
        for (int i = 0; i < pools.Length; i++)
        {
            (float x, float z, float size) = pools[i];
            Flat($"puddle.{i + 1}", x - size / 2f, z - size / 2f, x + size / 2f, z + size / 2f, "puddle", size, 0.02f);
        }

        // A container set down on the apron under each crane, a second on the first's; and a spreader on each hook.
        (string Id, float X, string Low, string High)[] landed = [("west", 68.6f, "container_blue", "container_rust"), ("east", 173.5f, "container_green", "container_red")];
        foreach ((string id, float x, string low, string high) in landed)
        {
            Stand($"landed.{id}.1", x, 46f, x + StackLong, 46f + StackDeep, WallTop, low, WallTop);
            Stand($"landed.{id}.2", x + 0.3f, 46.05f, x + 6.3f, 46f + StackDeep - 0.05f, WallTop * 2f, high, WallTop, WallTop);
            b.Scenery($"landed.{id}.doors", s.Ground(x - 0.4f, 47.2f), new Vector3(x - 0.03f, 0.02f, 46.02f), new Vector3(x - 0.005f, WallTop - 0.02f, 46f + StackDeep - 0.02f), low + "_doors", WallTop);
            b.Scenery($"landed.{id}.doors.e", s.Ground(x + StackLong + 0.4f, 47.2f), new Vector3(x + StackLong + 0.005f, 0.02f, 46.02f), new Vector3(x + StackLong + 0.03f, WallTop - 0.02f, 46f + StackDeep - 0.02f), low + "_doors", WallTop);
        }

        foreach ((string cab, string id, float x) in ((string, string, float)[])[(CraneWest, "crane.west", 61f), (CraneEast, "crane.east", 167f)])
        {
            b.Scenery(id + ".spreader", cab, new Vector3(x + 1.5f, CabY - 6.5f, 59.4f), new Vector3(x + 7.5f, CabY - 6.1f, 60.8f), "crane_steel", 2f);
            b.Scenery(id + ".warning", cab, new Vector3(x + 4.3f, CabY + 2.9f, 65.4f), new Vector3(x + 4.7f, CabY + 3.3f, 65.8f), "lamp_red_glow", 0.4f);
            b.Scenery(id + ".warning.top", cab, new Vector3(x + 4.3f, CabY + 2.9f, 39f), new Vector3(x + 4.7f, CabY + 3.3f, 39.4f), "lamp_red_glow", 0.4f);
            b.Scenery(id + ".window.w", cab, new Vector3(x + 3.36f, CabY + 0.9f, 38.8f), new Vector3(x + 3.39f, CabY + 1.9f, 40.4f), "wheelhouse_glow", 1f);
            b.Scenery(id + ".window.s", cab, new Vector3(x + 3.6f, CabY + 0.9f, 40.61f), new Vector3(x + 5.4f, CabY + 1.9f, 40.64f), "wheelhouse_glow", 1f);
            b.Scenery(id + ".flood", cab, new Vector3(x + 0.4f, CabY - 0.5f, 43.7f), new Vector3(x + 1.6f, CabY - 0.1f, 44.05f), "lamp_white_glow", 0.6f);

            // The legs' feet on the rails: bogies, wider than the tower.
            b.Scenery(id + ".bogie.nw", s.Ground(x + 0.5f, 37.6f), new Vector3(x - 0.6f, 0f, 37.3f), new Vector3(x + 1.6f, 0.5f, 37.98f), "hull_rust", 1f);
            b.Scenery(id + ".bogie.ne", s.Ground(x + 5.5f, 37.6f), new Vector3(x + 4.4f, 0f, 37.3f), new Vector3(x + 6.6f, 0.5f, 37.98f), "hull_rust", 1f);
            b.Scenery(id + ".bogie.sw", s.Ground(x + 0.5f, 44.4f), new Vector3(x - 0.6f, 0f, 44.02f), new Vector3(x + 1.6f, 0.5f, 44.7f), "hull_rust", 1f);
            b.Scenery(id + ".bogie.se", s.Ground(x + 5.5f, 44.4f), new Vector3(x + 4.4f, 0f, 44.02f), new Vector3(x + 6.6f, 0.5f, 44.7f), "hull_rust", 1f);
        }

        // A yard tractor and its trailer by the rail yard, with a container aboard.
        Stand("tractor.cab", 98f, 46.2f, 100.1f, 48f, 2.3f, "metal_panel", 2f);
        Stand("tractor.bed", 100.2f, 46.3f, 106.6f, 47.9f, 1.05f, "deck_plate", 1.6f);
        Stand("tractor.load", 100.4f, 46.35f, 106.4f, 47.85f, 1.05f + WallTop, "container_red", WallTop, 1.05f);
        b.Scenery("tractor.lamp", s.Ground(97.5f, 47f), new Vector3(97.95f, 1f, 46.5f), new Vector3(97.985f, 1.35f, 47.7f), "lamp_white_glow", 0.4f);

        // Empty pallets stacked, drums, and wheel chocks about the apron and by the gates.
        (string Id, float X, float Z, float W, float D, float H, string Texture)[] loose =
        [
            ("apron.pallets.1", 26f, 46.5f, 1.2f, 1f, 1.5f, "crate_wood"), ("apron.pallets.2", 27.4f, 46.6f, 1.2f, 1f, 0.9f, "crate_wood"),
            ("apron.drums.1", 48.5f, 45.2f, 1.7f, 0.8f, 1.1f, "drum"), ("apron.crate.1", 92.5f, 52f, 1.6f, 1.2f, 1f, "crate_metal"),
            ("apron.pallets.3", 120.5f, 46f, 1.2f, 1f, 1.5f, "crate_wood"), ("apron.crate.2", 142f, 51.6f, 2f, 1.4f, 1.2f, "crate_wood"),
            ("apron.pallets.4", 152.5f, 45.4f, 1.2f, 1f, 1.2f, "crate_wood"), ("apron.crate.3", 191.5f, 48.6f, 1.6f, 1.2f, 1f, "crate_metal"),
            ("gate.crate.1", 84.5f, 36.4f, 2f, 1.2f, 1.2f, "crate_wood"), ("gate.crate.2", 94f, 44.6f, 1.6f, 1.2f, 1f, "crate_metal"),
            ("gate.crate.3", 143.4f, 34.2f, 2f, 1.2f, 1.2f, "crate_wood"), ("gate.crate.4", 152.5f, 41.4f, 1.6f, 1.2f, 1f, "crate_metal"),
            ("gate.crate.5", 190.4f, 34.4f, 2f, 1.2f, 1.2f, "crate_wood"), ("mid.drums.1", 46f, 38.6f, 1.7f, 0.8f, 1.1f, "drum"),
            ("mid.pallets.1", 108f, 38.4f, 1.2f, 1f, 1.5f, "crate_wood"), ("mid.pallets.2", 176.4f, 34.6f, 1.2f, 1f, 1.5f, "crate_wood"),
        ];
        foreach ((string id, float x, float z, float w, float d, float h, string texture) in loose)
        {
            Stand(id, x, z, x + w, z + d, h, texture, MathF.Max(0.8f, h));
        }

        // The containers: a door end on each, and a shipping line's board on the sides that face the road and the rails.
        for (int side = 0; side < 2; side++)
        {
            float[] starts = side == 0 ? WestStackX : EastStackX;
            for (int row = 0; row < RowZ.Length; row++)
            {
                for (int column = 0; column < starts.Length; column++)
                {
                    float x = starts[column], z = RowZ[row];
                    string tag = $"{(side == 0 ? "w" : "e")}.{row + 1}.{column + 1}";
                    string low = ContainerColours[(row + column * 3 + side) % ContainerColours.Length], high = ContainerColours[(row + column + side * 2 + 1) % ContainerColours.Length];
                    bool dropBox = side == 0 && row == 3 && column == 2, cargoBox = side == 1 && row == 2 && column == 2;
                    bool two = !(dropBox || cargoBox) && (row * 2 + column + side) % 3 != 0;
                    foreach ((string end, float face, float out_) in ((string, float, float)[])[("w", x, -1f), ("e", x + StackLong, 1f)])
                    {
                        // The two that stand open have a real door in one end.
                        if ((dropBox && end == "e") || (cargoBox && end == "w") || s.Yard.At(face + out_ * 0.4f, z + StackDeep / 2f) is not { Length: > 0 } ground)
                        {
                            continue;
                        }

                        float near = MathF.Min(face + out_ * 0.005f, face + out_ * 0.03f), far = MathF.Max(face + out_ * 0.005f, face + out_ * 0.03f);
                        b.Scenery($"doors.{tag}.{end}", ground, new Vector3(near, 0.02f, z + 0.02f), new Vector3(far, WallTop - 0.02f, z + StackDeep - 0.02f), low + "_doors", WallTop);
                        if (two)
                        {
                            b.Scenery($"doors.{tag}.{end}.up", ground, new Vector3(near, WallTop + 0.02f, z + 0.02f), new Vector3(far, WallTop * 2f - 0.07f, z + StackDeep - 0.02f), high + "_doors", WallTop);
                        }
                    }

                    if ((row == 0 || row == RowZ.Length - 1) && column != 1)
                    {
                        float face = row == 0 ? z - 0.03f : z + StackDeep + 0.005f;
                        string ground = s.Ground(x + 6f, row == 0 ? z - 0.5f : z + StackDeep + 0.5f);
                        b.Scenery($"board.{tag}", ground, new Vector3(x + 4.4f, 0.9f, face), new Vector3(x + 7.6f, 2.1f, face + 0.025f), "shipping_board", 3.2f);
                    }
                }
            }
        }

        // The quay's wall down to the water, weed along its foot, tyres hung on it, and piles standing off it.
        foreach ((float x0, float x1) in ((float, float)[])[(0f, 8f), (11f, 196f), (199f, LandX)])
        {
            Far($"quay.wall.{x0:0}", new Vector3(x0, SeaY - 1.5f, LandZ + 0.01f), new Vector3(x1, -0.02f, LandZ + 0.3f), "concrete_wall", WallTop);
            Far($"quay.weed.{x0:0}", new Vector3(x0, SeaY - 0.3f, LandZ + 0.3f), new Vector3(x1, SeaY + 0.7f, LandZ + 0.34f), "ship_boot", 1f);
        }

        for (float x = 16f; x < 194f; x += 8f)
        {
            Far($"fender.{x:0}", new Vector3(x, -1.5f, LandZ + 0.3f), new Vector3(x + 1f, -0.5f, LandZ + 0.55f), "rubber_tyre", 1f);
            if ((int)x % 16 == 0)
            {
                Far($"pile.{x:0}", new Vector3(x + 3f, SeaY - 1.5f, LandZ + 0.8f), new Vector3(x + 3.4f, 0.6f, LandZ + 1.2f), "wood_dark", 1f);
            }
        }

        // Across the harbour: the town's lamps, a breakwater and its light, two ships lying off, the channel's buoys.
        Far("town.south", new Vector3(-80f, SeaY + 0.2f, 150f), new Vector3(290f, SeaY + 20.2f, 150.5f), "town_far_glow", 20f);
        Far("town.east", new Vector3(300f, SeaY + 0.2f, -40f), new Vector3(300.5f, SeaY + 20.2f, 150f), "town_far_glow", 20f);
        Far("breakwater", new Vector3(-40f, SeaY - 1f, 118f), new Vector3(96f, SeaY + 1.3f, 121f), "concrete_wall", 3f);
        Far("breakwater.tower", new Vector3(93f, SeaY + 1.3f, 118.4f), new Vector3(95.4f, SeaY + 9f, 120.6f), "concrete_wall", 3f);
        Far("breakwater.light", new Vector3(93.5f, SeaY + 9f, 118.8f), new Vector3(94.9f, SeaY + 10f, 120.2f), "lamp_green_glow", 1f);

        (string Id, float X0, float X1, float Z)[] ships = [("one", 118f, 186f, 104f), ("two", 10f, 66f, 96f)];
        foreach ((string id, float x0, float x1, float z) in ships)
        {
            float house = x0 + (x1 - x0) * 0.68f;
            Far($"ship.off.{id}.hull", new Vector3(x0, SeaY - 1f, z), new Vector3(x1, SeaY + 3.4f, z + 9f), "ship_hull", 3f);
            Far($"ship.off.{id}.boot", new Vector3(x0 + 0.5f, SeaY - 0.1f, z - 0.04f), new Vector3(x1 - 0.5f, SeaY + 0.9f, z), "ship_boot", 1f);
            Far($"ship.off.{id}.house", new Vector3(house, SeaY + 3.4f, z + 1f), new Vector3(house + 11f, SeaY + 8.6f, z + 8f), "ship_hull", 3f);
            Far($"ship.off.{id}.ports", new Vector3(house + 0.4f, SeaY + 4f, z + 0.95f), new Vector3(house + 10.6f, SeaY + 8f, z + 0.99f), "ship_lights_glow", 4f);
            Far($"ship.off.{id}.bridge", new Vector3(house + 1f, SeaY + 8.6f, z + 2f), new Vector3(house + 7f, SeaY + 10.6f, z + 7f), "ship_hull", 3f);
            Far($"ship.off.{id}.glass", new Vector3(house + 1.2f, SeaY + 9.1f, z + 1.95f), new Vector3(house + 6.8f, SeaY + 10.2f, z + 1.99f), "wheelhouse_glow", 1.1f);
            Far($"ship.off.{id}.funnel", new Vector3(house + 7.6f, SeaY + 8.6f, z + 3f), new Vector3(house + 10.2f, SeaY + 13f, z + 6f), "hull_rust", 2f);
            Far($"ship.off.{id}.mast", new Vector3(x0 + 9f, SeaY + 3.4f, z + 4.3f), new Vector3(x0 + 9.3f, SeaY + 15f, z + 4.6f), "hull_rust", 1f);
            Far($"ship.off.{id}.masthead", new Vector3(x0 + 8.8f, SeaY + 15f, z + 4.1f), new Vector3(x0 + 9.5f, SeaY + 15.6f, z + 4.8f), "lamp_white_glow", 0.6f);
            Far($"ship.off.{id}.port", new Vector3(house + 1.2f, SeaY + 10.6f, z + 2.1f), new Vector3(house + 1.8f, SeaY + 11.1f, z + 2.7f), "lamp_red_glow", 0.5f);
        }

        (float X, float Z, bool Green)[] buoys = [(44f, 78f, true), (88f, 84f, false), (132f, 80f, true), (176f, 92f, false)];
        for (int i = 0; i < buoys.Length; i++)
        {
            (float x, float z, bool green) = buoys[i];
            Far($"buoy.{i + 1}", new Vector3(x - 0.6f, SeaY - 0.4f, z - 0.6f), new Vector3(x + 0.6f, SeaY + 1.2f, z + 0.6f), green ? "container_green" : "container_red", 1.6f);
            Far($"buoy.{i + 1}.top", new Vector3(x - 0.15f, SeaY + 1.2f, z - 0.15f), new Vector3(x + 0.15f, SeaY + 2.6f, z + 0.15f), "hull_rust", 1f);
            Far($"buoy.{i + 1}.light", new Vector3(x - 0.3f, SeaY + 2.6f, z - 0.3f), new Vector3(x + 0.3f, SeaY + 3.1f, z + 0.3f), green ? "lamp_green_glow" : "lamp_red_glow", 0.5f);
        }

        // Behind the long shed and the warehouse: a gasholder, two chimneys, a grain silo, and the lamps of the streets.
        Far("town.north", new Vector3(-80f, SeaY, -70.5f), new Vector3(300f, SeaY + 24f, -70f), "town_far_glow", 24f, road);
        Far("town.west", new Vector3(-80.5f, SeaY, -70f), new Vector3(-80f, SeaY + 24f, 150f), "town_far_glow", 24f, road);
        Far("gasholder", new Vector3(62f, SeaY, -44f), new Vector3(88f, 22f, -18f), "hull_rust", 5f, road);
        Far("gasholder.frame", new Vector3(61f, 22f, -45f), new Vector3(89f, 23f, -17f), "crane_steel", 3f, road);
        Far("gasholder.light", new Vector3(74.6f, 23f, -18.4f), new Vector3(75.4f, 23.7f, -17.6f), "lamp_red_glow", 0.7f, road);
        Far("chimney.1", new Vector3(118f, SeaY, -30f), new Vector3(121f, 34f, -27f), "concrete_wall", 3f, road);
        Far("chimney.1.light", new Vector3(118.9f, 34f, -29.1f), new Vector3(120.1f, 34.9f, -27.9f), "lamp_red_glow", 0.9f, road);
        Far("chimney.2", new Vector3(132f, SeaY, -38f), new Vector3(134.6f, 28f, -35.4f), "concrete_wall", 3f, road);
        Far("chimney.2.light", new Vector3(132.8f, 28f, -37.2f), new Vector3(133.8f, 28.8f, -36.2f), "lamp_red_glow", 0.8f, road);
        Far("silo", new Vector3(156f, SeaY, -34f), new Vector3(192f, 26f, -14f), "concrete_wall", 4f, road);
        Far("silo.head", new Vector3(168f, 26f, -30f), new Vector3(180f, 33f, -18f), "shed_iron", 3f, road);
        Far("silo.windows", new Vector3(170f, 28.5f, -17.98f), new Vector3(178f, 31f, -17.94f), "window_glow", 2.5f, road);
        Far("silo.lamp", new Vector3(173.6f, 33f, -24.4f), new Vector3(174.4f, 33.7f, -23.6f), "lamp_red_glow", 0.7f, road);
        Far("depot", new Vector3(-36f, SeaY, 2f), new Vector3(-8f, 13f, 44f), "shed_iron", 3f);
        Far("depot.windows", new Vector3(-7.98f, 6f, 8f), new Vector3(-7.94f, 9f, 38f), "window_glow", 3f);

        // The rail yard: a signal at each end of the sidings, a stack of sleepers, a hand trolley, a water crane.
        foreach ((string id, float x, float z) in ((string, float, float)[])[("west", 93.4f, 28.4f), ("east", 144.6f, 19.2f)])
        {
            Stand($"signal.{id}.post", x, z, x + 0.16f, z + 0.16f, 4.2f, "hull_rust");
            b.Scenery($"signal.{id}.arm", s.Ground(x, z), new Vector3(x - 0.9f, 3.5f, z + 0.03f), new Vector3(x + 0.16f, 3.8f, z + 0.13f), "hazard_stripes", 0.6f);
            b.Scenery($"signal.{id}.lamp", s.Ground(x, z), new Vector3(x - 0.05f, 3.85f, z - 0.05f), new Vector3(x + 0.21f, 4.15f, z + 0.21f), "lamp_red_glow", 0.3f);
        }

        // The sidings' ballast under the two tracks, and two yard lamps on posts over them.
        foreach (float z in (float[])[RowZ[1], RowZ[2]])
        {
            for (float x = 92f; x < 148f; x += 4f)
            {
                if (s.Yard.At(x + 0.1f, z + 0.1f) is { Length: > 0 } a && s.Yard.At(x + 3.9f, z + 2.4f) == a)
                {
                    Flat($"ballast.{z:0}.{x:0}", x, z + 0.1f, x + 4f, z + 2.4f, "gravel", 2f, 0.03f);
                }
            }
        }

        foreach ((string id, float x, float z) in ((string, float, float)[])[("west", 109f, 31.6f), ("east", 126f, 17.4f)])
        {
            Stand($"yard.lamp.{id}.post", x, z, x + 0.16f, z + 0.16f, 5f, "hull_rust");
            b.Lamp($"yard.lamp.{id}", s.Ground(x, z - 0.6f), new Vector3(x + 0.08f, 4.75f, z - 0.5f), SodiumLamp * 0.8f, 11f);
            b.Scenery($"yard.lamp.{id}.arm", s.Ground(x, z), new Vector3(x + 0.02f, 4.86f, z - 0.7f), new Vector3(x + 0.14f, 5f, z), "hull_rust", 1f);
        }
        Stand("yard.sleepers.2", 106f, 30.2f, 108.6f, 31.4f, 0.9f, "crate_wood", 1f);
        Stand("yard.trolley", 118f, 29.8f, 119.6f, 30.7f, 0.5f, "deck_plate", 1f);
        Stand("yard.watercrane", 124.4f, 30.4f, 124.8f, 30.8f, 3.6f, "hull_rust");
        b.Scenery("yard.watercrane.arm", s.Ground(124.6f, 30.6f), new Vector3(124.5f, 3.3f, 28.4f), new Vector3(124.7f, 3.5f, 30.4f), "hull_rust", 1f);
        // The freighter: red along her waterline, a wheelhouse with its windows lit, a mainmast and two
        // derrick booms over the hatches, her lights.
        Far("ship.boot", new Vector3(ShipWest - 0.07f, SeaY - 0.2f, 0f), new Vector3(ShipWest - 0.03f, SeaY + 1f, LandZ), "ship_boot", 1.2f, ShipDeck);
        b.Prop("ship.wheelhouse", ShipBridge, new Vector3(220.5f, BridgeY, 41f), new Vector3(227.5f, BridgeY + 2.4f, 45.4f), "ship_hull", 3f);
        b.Scenery("ship.wheelhouse.glass.w", ShipBridge, new Vector3(220.46f, BridgeY + 1.1f, 41.3f), new Vector3(220.49f, BridgeY + 2f, 45.1f), "wheelhouse_glow", 0.9f);
        b.Scenery("ship.wheelhouse.glass.n", ShipBridge, new Vector3(220.8f, BridgeY + 1.1f, 40.96f), new Vector3(227.2f, BridgeY + 2f, 40.99f), "wheelhouse_glow", 0.9f);
        b.Scenery("ship.wheelhouse.top", ShipBridge, new Vector3(223.8f, BridgeY + 2.4f, 42.9f), new Vector3(224.1f, BridgeY + 5.4f, 43.2f), "hull_rust", 1f);
        b.Scenery("ship.masthead", ShipBridge, new Vector3(223.6f, BridgeY + 5.4f, 42.7f), new Vector3(224.3f, BridgeY + 6f, 43.4f), "lamp_white_glow", 0.6f);
        b.Scenery("ship.port.light", ShipBridge, new Vector3(220.2f, BridgeY + 2.4f, 41.2f), new Vector3(220.7f, BridgeY + 2.8f, 41.7f), "lamp_red_glow", 0.5f);
        b.Prop("ship.mast.main", ShipDeck, new Vector3(219.8f, DeckY, 37f), new Vector3(220.2f, DeckY + 10f, 37.4f), "hull_rust", 1f);
        b.Scenery("ship.boom.fore", ShipDeck, new Vector3(219.9f, DeckY + 4.4f, 7.4f), new Vector3(220.1f, DeckY + 4.65f, 19f), "hull_rust", 1f);
        b.Scenery("ship.boom.main", ShipDeck, new Vector3(219.9f, DeckY + 4.4f, 25f), new Vector3(220.1f, DeckY + 4.65f, 37f), "hull_rust", 1f);
        b.Scenery("ship.mast.flood.fore", ShipDeck, new Vector3(219.6f, DeckY + 6f, 7.42f), new Vector3(220.4f, DeckY + 6.4f, 7.7f), "lamp_white_glow", 0.5f);
        b.Scenery("ship.mast.flood.main", ShipDeck, new Vector3(219.6f, DeckY + 6f, 36.7f), new Vector3(220.4f, DeckY + 6.4f, 36.98f), "lamp_white_glow", 0.5f);
        b.Scenery("ship.name", ShipDeck, new Vector3(ShipWest - 0.07f, DeckY - 1.6f, 4f), new Vector3(ShipWest - 0.03f, DeckY - 0.6f, 9f), "shipping_board", 5f);
    }
}
