using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes it a city at rush hour and not a plan of one: shop fronts under the arcade's glass, produce on
// the stalls, lamp posts and phone boxes, planes and a bandstand in the park, washing over the lanes and a
// railway bridge at the end of them, desks in the office, and the helicopter.
public static partial class Streets
{
    private const float Thin = 0.012f;

    private static void BuildDressing(City c)
    {
        DressStreets(c);
        DressIndoors(c.Builder);
        DressPark(c);
        DressLanes(c);
        DressBuilding(c.Builder);
    }

    private static void DressStreets(City c)
    {
        // Lamp posts at the kerb: a post, an arm over the road, and a light that is still on at eight.
        (float X, float Z, float Arm)[] posts =
        [
            (15f, 8.2f, 1f), (30f, 16.2f, -1f), (45.4f, 8.2f, 1f), (56f, 16.2f, -1f), (64f, 82f, 1f), (74f, 79f, -1f), (95.6f, 79f, 1f), (104f, 98.6f, -1f), (114f, 90f, 1f), (66f, 104f, -1f),
        ];
        for (int i = 0; i < posts.Length; i++)
        {
            (float x, float z, float arm) = posts[i];
            if (c.Near($"lamp.post.{i + 1}", x, z, 0.14f, 0.14f, 3.6f, "gun_steel") is not Vector2 at)
            {
                continue;
            }

            float north = MathF.Min(at.Y + 0.07f, at.Y + 0.07f + arm), south = MathF.Max(at.Y + 0.07f, at.Y + 0.07f + arm), tip = at.Y + 0.07f + arm;
            c.Slab($"lamp.top.{i + 1}", at.X + 0.02f, 3.6f, at.Y + 0.02f, at.X + 0.12f, 5f, at.Y + 0.12f, "gun_steel");
            c.Slab($"lamp.arm.{i + 1}", at.X + 0.03f, 5f, north, at.X + 0.11f, 5.08f, south, "gun_steel");
            c.Slab($"lamp.head.{i + 1}", at.X - 0.05f, 4.88f, tip - 0.25f, at.X + 0.19f, 5f, tip + 0.25f, "lamp_glow");
        }

        (float X, float Z)[] boxes = [(16.6f, 7.4f), (100f, 74.4f), (101.4f, 74.4f)];
        for (int i = 0; i < boxes.Length; i++)
        {
            c.Near($"phone.box.{i + 1}", boxes[i].X, boxes[i].Z, 0.9f, 0.9f, 2.4f, "phone_box", 2.4f);
        }

        // Where the side street is roped off, and why.
        c.Slab("rope.board", 26.3f, 0.55f, 5.1f, 30.7f, 0.85f, 5.16f, "hazard_stripes", 0.6f);
        c.Slab("rope.leg.1", 26.6f, 0f, 5.08f, 26.7f, 0.9f, 5.18f, "gun_wood");
        c.Slab("rope.leg.2", 30.3f, 0f, 5.08f, 30.4f, 0.9f, 5.18f, "gun_wood");
        c.Slab("crossing.1", 86f, 0.004f, 73.2f, 92f, 0.004f + Thin, 75.6f, "zebra", 2f);
        c.Slab("crossing.2", 98.2f, 0.004f, 95f, 105.8f, 0.004f + Thin, 97.4f, "zebra", 2f);
        c.Slab("crossing.3", 48.2f, 0.004f, 11.4f, 54.2f, 0.004f + Thin, 13.8f, "zebra", 2f);
    }

    private static void DressIndoors(LevelBuilder b)
    {
        // The arcade: a front every 3.2 m down both sides, but for the chemist's own door.
        const float first = 18.5f, wide = 3.15f;
        for (int i = 0; i < 8; i++)
        {
            float z = first + i * wide;
            b.Scenery($"arcade.shop.w{i + 1}", Arcade, new Vector3(48.01f, 0f, z), new Vector3(48.07f, WallTop, z + wide), Shops[i * 3 % Shops.Length], StoreyMetres);
            if (z + wide < 30.7f || z > 32.3f)
            {
                b.Scenery($"arcade.shop.e{i + 1}", Arcade, new Vector3(53.93f, 0f, z), new Vector3(53.99f, WallTop, z + wide), Shops[(i * 3 + 5) % Shops.Length], StoreyMetres);
            }
        }

        // The chemist's and the hardware shop's walls.
        b.Prop("chemist.shelves", Chemist, new Vector3(60.6f, 0f, 28.4f), new Vector3(60.98f, 2.2f, 33.4f), "shelf_medicine", 1.6f);
        b.Prop("chemist.shelves.2", Chemist, new Vector3(55.2f, 0f, 28.02f), new Vector3(58f, 2.2f, 28.4f), "shelf_medicine", 1.6f);
        b.Scenery("hardware.tools", Hardware, new Vector3(82.42f, 0.9f, 104f), new Vector3(82.48f, 2.5f, 106.6f), "toolboard", 1.6f);
        b.Scenery("hardware.tools.2", Hardware, new Vector3(97.52f, 0.9f, 104f), new Vector3(97.58f, 2.5f, 110.4f), "toolboard", 1.6f);
        b.Prop("back.crates.1", HardwareBack, new Vector3(90f, 0f, 114.2f), new Vector3(91.4f, 1.2f, 115.6f), "crate_wood", 1.2f);
        b.Prop("back.crates.2", HardwareBack, new Vector3(88f, 0f, 119.6f), new Vector3(89.2f, 1.2f, 120.8f), "crate_wood", 1.2f);

        // The café's tables.
        b.Prop("cafe.table.1", Cafe, new Vector3(45.8f, 0f, 154.6f), new Vector3(46.7f, 0.74f, 155.5f), "joinery", 0.9f);
        b.Prop("cafe.table.2", Cafe, new Vector3(43f, 0f, 155.4f), new Vector3(43.9f, 0.74f, 156.3f), "joinery", 0.9f);
        b.Scenery("cafe.shelves", Cafe, new Vector3(39.6f, 1.2f, 150.02f), new Vector3(43.6f, 2.4f, 150.2f), "shelf_goods", 1.2f);

        // Over every other stall an awning; on all of them something to sell.
        int stalls = 0;
        foreach (PropDef stall in b.PropsOf(Market).Where(prop => prop.Id.StartsWith("market.stall.", StringComparison.Ordinal)))
        {
            Vector3 min = stall.Min, max = stall.Max;
            b.Scenery(stall.Id + ".goods", Market, new Vector3(min.X + 0.08f, max.Y, min.Z + 0.08f), new Vector3(max.X - 0.08f, max.Y + 0.14f, max.Z - 0.08f), "produce", 1.6f);
            if (stalls++ % 2 == 0)
            {
                b.Scenery(stall.Id + ".post.1", Market, new Vector3(min.X, max.Y, max.Z - 0.06f), new Vector3(min.X + 0.06f, 2.5f, max.Z), "gun_wood");
                b.Scenery(stall.Id + ".post.2", Market, new Vector3(max.X - 0.06f, max.Y, max.Z - 0.06f), new Vector3(max.X, 2.5f, max.Z), "gun_wood");
                b.Scenery(stall.Id + ".awning", Market, new Vector3(min.X - 0.15f, 2.5f, min.Z - 0.3f), new Vector3(max.X + 0.15f, 2.6f, max.Z + 0.1f), stalls % 4 == 1 ? "awning_red" : "awning_green", 1.2f);
            }
        }
    }

    private static void DressPark(City c)
    {
        // Planes: a trunk you can stand behind, and a crown over the wall's height, turned a little each.
        (float X, float Z)[] trees = [(98f, 139f), (110f, 146f), (75f, 147f), (88f, 157f), (105f, 154f), (68f, 137f), (66f, 164f), (92f, 164f), (112f, 132f), (84f, 130f)];
        for (int i = 0; i < trees.Length; i++)
        {
            if (c.Near($"plane.{i + 1}", trees[i].X, trees[i].Z, 0.5f, 0.5f, 3.6f, "bark") is not Vector2 at)
            {
                continue;
            }

            float x = at.X + 0.25f, z = at.Y + 0.25f, wide = 1.7f + Chance(i, 21) * 0.5f;
            c.Slab($"plane.crown.{i + 1}", x - wide, 3.2f, z - wide, x + wide, 6f, z + wide, "leaves_plane", 2.4f, Chance(i, 22) * 80f);
            c.Slab($"plane.crown.top.{i + 1}", x - wide * 0.65f, 5.8f, z - wide * 0.65f, x + wide * 0.65f, 7.4f, z + wide * 0.65f, "leaves_plane", 2.4f, 30f + Chance(i, 23) * 80f);
        }

        // The bandstand: eight iron posts, a rail and a roof in two steps.
        const float x0 = 83.3f, x1 = 88.7f, z0 = 143.3f, z1 = 148.7f, floor = 0.3f, eaves = 3.1f;
        for (int i = 0; i < 9; i++)
        {
            float x = x0 + i % 3 * (x1 - x0) / 2f, z = z0 + i / 3 * (z1 - z0) / 2f;
            if (i != 4)
            {
                c.Slab($"bandstand.post.{i + 1}", x - 0.06f, floor, z - 0.06f, x + 0.06f, eaves, z + 0.06f, "iron_green", 1f);
            }
        }

        c.Slab("bandstand.roof.1", x0 - 0.5f, eaves, z0 - 0.5f, x1 + 0.5f, eaves + 0.35f, z1 + 0.5f, "iron_green", 1.6f);
        c.Slab("bandstand.roof.2", x0 + 0.9f, eaves + 0.35f, z0 + 0.9f, x1 - 0.9f, eaves + 0.95f, z1 - 0.9f, "iron_green", 1.6f);

        // The pond, in front of whoever is feeding the ducks.
        if (c.Stand("park.pond", 62.6f, 150.4f, 70f, 153.4f, 0.42f, "wall_stone", 1.2f).Length > 0)
        {
            c.Slab("park.water", 62.9f, 0.42f, 150.7f, 69.7f, 0.42f + Thin, 153.1f, "river_shallows", 2.4f);
        }

        c.Near("park.bench.1", 91f, 147.4f, 0.5f, 1.8f, 0.45f, "joinery");
        c.Near("park.bench.2", 72f, 144f, 1.8f, 0.5f, 0.45f, "joinery");
    }

    private static void DressLanes(City c)
    {
        // The railway goes over the last lane, before the building: a green iron deck between brick parapets.
        c.Slab("bridge.deck", 9.6f, 3.3f, 116.4f, 14.9f, 3.75f, 121.4f, "iron_green", 1.2f);
        c.Slab("bridge.north", 9.6f, 3.75f, 116.4f, 14.9f, 4.9f, 116.6f, "arch_brick", 1.2f);
        c.Slab("bridge.south", 9.6f, 3.75f, 121.2f, 14.9f, 4.9f, 121.4f, "arch_brick", 1.2f);

        // Washing, out in the rain: a line across, and what is on it.
        (float X, float Z, bool AlongX, string[] Hung)[] lines =
        [
            (34f, 152f, true, ["cloth_white", "cloth_sky", "cloth_white"]), (34f, 146.6f, true, ["cloth_berry", "cloth_white"]), (20f, 138f, false, ["cloth_white", "cloth_mac", "cloth_white"]),
            (31f, 138f, false, ["cloth_rust", "cloth_white"]),
        ];
        for (int i = 0; i < lines.Length; i++)
        {
            (float x, float z, bool alongX, string[] hung) = lines[i];
            const float reach = 3.5f, y = 3.2f;
            c.Slab($"washing.{i + 1}", x, y, z, alongX ? x + reach : x + 0.02f, y + 0.02f, alongX ? z + 0.02f : z + reach, "paper");
            for (int j = 0; j < hung.Length; j++)
            {
                float at = 0.4f + j * 0.95f, drop = 0.6f + Chance(i * 5 + j, 24) * 0.4f;
                c.Slab($"washing.{i + 1}.{j + 1}", alongX ? x + at : x, y - drop, alongX ? z : z + at, alongX ? x + at + 0.7f : x + 0.02f, y, alongX ? z + 0.02f : z + at + 0.7f, hung[j]);
            }
        }
    }

    private static void DressBuilding(LevelBuilder b)
    {
        // The hall: a lift that is out, and says so.
        b.Scenery("hall.lift", Hall, new Vector3(BuildingEast - 0.07f, 0f, 104f), new Vector3(BuildingEast - 0.01f, 2.2f, 106f), "lift_door", 2.2f);
        b.Scenery("hall.lift.tape", Hall, new Vector3(BuildingEast - 0.12f, 1f, 103.9f), new Vector3(BuildingEast - 0.07f, 1.16f, 106.1f), "hazard_stripes", 0.5f);
        b.Prop("hall.desk", Hall, new Vector3(15.4f, 0f, 107.6f), new Vector3(18.4f, 1.05f, 108.4f), "joinery", 1.05f);

        // The office: two rows of desks, which are the cover from its windows.
        for (int i = 0; i < 6; i++)
        {
            float x = 9.6f + i % 3 * 3.6f, z = i < 3 ? 104.6f : 108.2f;
            b.Prop($"office.desk.{i + 1}", Office, new Vector3(x, OfficeY, z), new Vector3(x + 1.7f, OfficeY + 0.76f, z + 0.8f), "joinery", 0.9f);
            b.Prop($"office.screen.{i + 1}", Office, new Vector3(x + 0.6f, OfficeY + 0.76f, z + 0.2f), new Vector3(x + 1.05f, OfficeY + 1.14f, z + 0.6f), "monitors_dark", 0.4f);
        }

        b.Prop("office.files", Office, new Vector3(21.8f, OfficeY, 104f), new Vector3(22.35f, OfficeY + 1.4f, 107.6f), "filing_cabinet", 1.4f);

        // Two housings on the roof: what cover there is between the stair's head and the three men by the helicopter.
        b.Prop("roof.housing.1", RoofNear, new Vector3(14.6f, RoofY, 101.2f), new Vector3(16.2f, RoofY + 1.15f, 102.8f), "boiler_grey", 1.2f);
        b.Prop("roof.housing.2", RoofNear, new Vector3(14.6f, RoofY, 108.2f), new Vector3(16.2f, RoofY + 1.15f, 109.8f), "boiler_grey", 1.2f);

        // The helicopter, along the pad's west side with its nose to the north and its blades still.
        const float x0 = 6.2f, x1 = 7.9f, middle = (x0 + x1) / 2f, skid = RoofY + 0.45f, roof = RoofY + 2.05f;
        b.Scenery("helipad.mark", Helipad, new Vector3(4.4f, RoofY, 102.6f), new Vector3(10.4f, RoofY + Thin, 108.6f), "helipad_mark", 6f);
        b.Prop("heli.body", Helipad, new Vector3(x0, skid, 103.6f), new Vector3(x1, roof, 106.9f), "heli_side", 1.6f);
        b.Prop("heli.nose", Helipad, new Vector3(x0 + 0.12f, skid + 0.1f, 102.4f), new Vector3(x1 - 0.12f, roof - 0.35f, 103.6f), "car_glass", 1.2f);
        b.Scenery("heli.boom", Helipad, new Vector3(middle - 0.17f, roof - 0.65f, 106.9f), new Vector3(middle + 0.17f, roof - 0.2f, 110.8f), "cloth_blue", 1f);
        b.Scenery("heli.fin", Helipad, new Vector3(middle - 0.05f, roof - 0.6f, 110.3f), new Vector3(middle + 0.05f, roof + 0.7f, 111f), "cloth_blue", 1f);
        b.Scenery("heli.mast", Helipad, new Vector3(middle - 0.12f, roof, 105.1f), new Vector3(middle + 0.12f, roof + 0.45f, 105.4f), "gun_steel");
        b.Scenery("heli.blade.1", Helipad, new Vector3(middle - 3.7f, roof + 0.45f, 105.15f), new Vector3(middle + 3.7f, roof + 0.49f, 105.4f), "gun_black", 1f, 28f);
        b.Scenery("heli.blade.2", Helipad, new Vector3(middle - 3.7f, roof + 0.45f, 105.15f), new Vector3(middle + 3.7f, roof + 0.49f, 105.4f), "gun_black", 1f, -62f);
        foreach (float x in (float[])[x0, x1 - 0.08f])
        {
            b.Prop($"heli.skid.{x:0}", Helipad, new Vector3(x, RoofY, 102.7f), new Vector3(x + 0.08f, RoofY + 0.08f, 107f), "gun_steel");
            b.Scenery($"heli.strut.{x:0}.1", Helipad, new Vector3(x, RoofY + 0.08f, 103.9f), new Vector3(x + 0.08f, skid, 104f), "gun_steel");
            b.Scenery($"heli.strut.{x:0}.2", Helipad, new Vector3(x, RoofY + 0.08f, 106.3f), new Vector3(x + 0.08f, skid, 106.4f), "gun_steel");
        }
    }
}