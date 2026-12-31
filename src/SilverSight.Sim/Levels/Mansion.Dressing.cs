using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What the house looks like from the garden, what lights it, and what stands in the grounds.
public static partial class Mansion
{
    private static readonly Vector3 Warm = new(1.05f, 0.8f, 0.5f), Low = new(0.7f, 0.5f, 0.3f), Cool = new(0.8f, 0.88f, 0.95f), Moon = new(0.34f, 0.4f, 0.58f), Red = new(1.1f, 0.16f, 0.1f);

    private static void Dress(LevelBuilder b)
    {
        BuildFront(b);
        BuildRoof(b);
        BuildGardenSide(b);
        BuildGardens(b);
        LightHouse(b);
        LightBasement(b);
    }

    /// <summary>What stands against the garden front low down: the greenhouse's glass, the arbour, the folly's tower and the hide's tree. The rest of it is in <c>Mansion.Front.cs</c>.</summary>
    private static void BuildGardenSide(LevelBuilder b)
    {
        // The greenhouse under the leads: glass between white bars, with the arbour's trellis up the middle of it.
        b.Scenery("front.glass.w", GardenNorthWest, new Vector3(0f, 0f, 35.01f), new Vector3(5.2f, LeadsY, 35.05f), "glass_wall", 2.1f);
        b.Scenery("front.glass.e", GardenNorthWest, new Vector3(6.6f, 0f, 35.01f), new Vector3(12f, LeadsY, 35.05f), "glass_wall", 2.1f);
        foreach (float x in (float[])[4.6f, 6.8f])
        {
            b.Prop($"arbour.post.{x:0}", GardenNorthWest, new Vector3(x, 0f, 36.6f), new Vector3(x + 0.16f, 2.6f, 36.76f), "wood_dark", 1f);
        }

        // It stops short of the trellis, or whoever climbs meets it with their head.
        b.Scenery("arbour.roof", GardenNorthWest, new Vector3(4.5f, 2.6f, 36.1f), new Vector3(7.1f, 2.72f, 36.9f), "vine", 1.2f);
        b.Scenery("folly.tower", GardenNorthEast, new Vector3(49f, 0f, 37.7f), new Vector3(53f, 5f, 37.98f), "wall_stone", 2.4f);
        // Stone posts at the corners of each roof a marksman has, so that its low walls end in something.
        foreach ((string id, string room, float x, float front, float y) in ((string, string, float, float, float)[])
            [("rw.1", RoofWest, 0f, 32f, RoofY), ("rw.2", RoofWest, 4f, 32f, RoofY), ("re.1", RoofEast, 38f, 32f, RoofY), ("re.2", RoofEast, 42f, 32f, RoofY), ("f.1", Folly, 49f, 38f, 5f), ("f.2", Folly, 53f, 38f, 5f)])
        {
            b.Scenery($"front.pier.{id}", room, new Vector3(x - 0.3f, y - 0.05f, front - 0.5f), new Vector3(x + 0.3f, y + (room == Folly ? 3.15f : 2.15f), front + 0.05f), "wall_stone", 1.2f);
        }

        // The hide is up in a tree, not in the air: a trunk to the ground, boughs out under the boards, and a crown of leaves in
        // shelves, each smaller than the one below and turned against it.
        const float treeX = -8f, treeZ = 32.6f;
        b.Scenery("hide.trunk", GardenNorthWest, new Vector3(treeX - 0.55f, 0f, treeZ - 0.55f), new Vector3(treeX + 0.55f, 3.9f, treeZ + 0.55f), "bark", 1.1f);
        b.Scenery("hide.root", GardenNorthWest, new Vector3(treeX - 0.85f, 0f, treeZ - 0.85f), new Vector3(treeX + 0.85f, 0.7f, treeZ + 0.85f), "bark", 1.1f, 45f);
        b.Scenery("hide.bough.1", GardenNorthWest, new Vector3(treeX - 2.9f, 3.5f, treeZ - 0.2f), new Vector3(treeX + 2.9f, 3.9f, treeZ + 0.2f), "bark", 1.1f, 24f);
        b.Scenery("hide.bough.2", GardenNorthWest, new Vector3(treeX - 2.9f, 3.45f, treeZ - 0.2f), new Vector3(treeX + 2.9f, 3.85f, treeZ + 0.2f), "bark", 1.1f, -38f);
        (float Spread, float Low, float Thick)[] crown = [(4f, 7.1f, 1.1f), (3.5f, 7.9f, 1.3f), (2.6f, 8.9f, 1.4f), (1.5f, 10f, 1.3f)];
        for (int i = 0; i < crown.Length; i++)
        {
            (float spread, float low, float thick) = crown[i];
            b.Scenery($"hide.crown.{i + 1}", GardenNorthWest, new Vector3(treeX - spread, low, treeZ - spread), new Vector3(treeX + spread, low + thick, treeZ + spread), "jungle_leaves", 2.4f, 14f + i * 37f);
        }
    }

    /// <summary>The gardens: clipped hedges to go from one to the next behind, beds, a statue, and lanterns with the dark between them.</summary>
    private static void BuildGardens(LevelBuilder b)
    {
        int count = 0;
        void Hedge(string room, float x0, float z0, float x1, float z1, float high = 1.6f) =>
            b.Prop($"hedge.{++count}", room, new Vector3(x0, 0f, z0), new Vector3(x1, high, z1), "hedge", 1.6f);

        // Fallen trunks along the front of the rise, where the ground drops away.
        b.Prop("rise.log.w", Rise, new Vector3(4f, RiseY, 92.05f), new Vector3(15.9f, RiseY + 0.45f, 92.5f), "bark", 1.4f);
        b.Prop("rise.log.e", Rise, new Vector3(28.1f, RiseY, 92.05f), new Vector3(40f, RiseY + 0.45f, 92.5f), "bark", 1.4f);

        // The wall the gate is in, either side of the path.
        b.Prop("wall.w", GardenSouth, new Vector3(12f, 0f, 79.6f), new Vector3(18.6f, 2.8f, 80f), "wall_stone", 2.4f);
        b.Prop("wall.e", GardenSouth, new Vector3(25.4f, 0f, 79.6f), new Vector3(32f, 2.8f, 80f), "wall_stone", 2.4f);
        b.Prop("wall.far.w", GardenSouthWest, new Vector3(-12f, 0f, 79.6f), new Vector3(12f, 2.8f, 80f), "wall_stone", 2.4f);
        b.Prop("wall.far.e", GardenSouthEast, new Vector3(32f, 0f, 79.6f), new Vector3(56f, 2.8f, 80f), "wall_stone", 2.4f);

        // Just inside the gate: something to get behind before anything else.
        Hedge(GardenSouth, 19f, 76.4f, 25f, 77.4f);

        // South of the water: two rows of hedges with the path between them.
        Hedge(GardenSouth, 14f, 73f, 19.5f, 74.2f);
        Hedge(GardenSouth, 24.5f, 73f, 30f, 74.2f);
        Hedge(GardenSouth, 14f, 65.5f, 19.5f, 66.7f);
        Hedge(GardenSouth, 24.5f, 65.5f, 30f, 66.7f);
        Hedge(GardenSouthWest, 2f, 66f, 3.2f, 75f);
        Hedge(GardenSouthWest, -6f, 69f, -1f, 70.2f);
        Hedge(GardenSouthEast, 38f, 66f, 39.2f, 75f);
        Hedge(GardenSouthEast, 44f, 69f, 50f, 70.2f);

        // North of it: a parterre before the terrace, and thicker planting towards the arbour.
        Hedge(GardenNorth, 14f, 52f, 19.5f, 53.2f);
        Hedge(GardenNorth, 24.5f, 52f, 30f, 53.2f);
        Hedge(GardenNorth, 14f, 43f, 19.5f, 44.2f, 1.1f);
        Hedge(GardenNorth, 24.5f, 43f, 30f, 44.2f, 1.1f);
        Hedge(GardenNorthWest, 6f, 50f, 7.2f, 56f);
        Hedge(GardenNorthWest, -4f, 48f, 2f, 49.2f);
        Hedge(GardenNorthWest, 2f, 40f, 3.2f, 45f);
        Hedge(GardenNorthWest, 8.6f, 40f, 9.8f, 44f);
        Hedge(GardenNorthEast, 37f, 50f, 38.2f, 56f);
        Hedge(GardenNorthEast, 42f, 45f, 48f, 46.2f);
        b.Prop("statue.foot", GardenNorth, new Vector3(21.2f, 0f, 47.2f), new Vector3(22.8f, 1.1f, 48.8f), "wall_stone", 1f);
        b.Prop("statue", GardenNorth, new Vector3(21.7f, 1.1f, 47.7f), new Vector3(22.3f, 3f, 48.3f), "marble_dark", 1f);

        // Two flat bridges over the canal, for the men who have to keep their boots dry.
        foreach ((string id, float x) in ((string, float)[])[("w", 21f), ("e", 43f)])
        {
            b.Prop($"bridge.{id}", Canal, new Vector3(x, -CanalDeep, 58f), new Vector3(x + 2f, 0f, 61f), "bridge_planks", 1.5f);
        }

        (string Id, string Room, float X, float Z)[] lanterns = [("s", GardenSouth, 22f, 70f), ("n", GardenNorth, 22f, 55f), ("ne", GardenNorthEast, 45f, 52f), ("se", GardenSouthEast, 41f, 64f), ("t.e", TerraceEast, 36f, 32.6f), ("t.w", TerraceWest, 17.4f, 32.6f)];
        foreach ((string id, string room, float x, float z) in lanterns)
        {
            b.Scenery($"lantern.{id}.post", room, new Vector3(x - 0.05f, 0f, z - 0.05f), new Vector3(x + 0.05f, 2.3f, z + 0.05f), "gun_black", 1f);
            b.Scenery($"lantern.{id}.glass", room, new Vector3(x - 0.13f, 2.3f, z - 0.13f), new Vector3(x + 0.13f, 2.62f, z + 0.13f), "lamp_glow", 0.4f);
            b.BareLamp($"lantern.{id}", room, new Vector3(x, 2.4f, z), Warm, 9f, breakable: true);
        }
    }

    private static void LightHouse(LevelBuilder b)
    {
        // Moonlight through windows, and the few lamps left on: a man walking his round goes from one to the next.
        b.BareLamp("foyer.chandelier", Foyer, Chandelier, Warm, 12f, breakable: true);
        b.Lamp("foyer.stair.low", "stair.6", new Vector3(22f, UpperCeiling - 0.2f, 17.6f), Low, 8f);
        b.Lamp("foyer.stair.high", "stair.16", new Vector3(22f, UpperCeiling - 0.2f, 20.6f), Low, 7f);
        b.BareLamp("foyer.newel.w", Foyer, new Vector3(19.75f, 1.85f, 15.6f), Low, 5f, breakable: true);
        b.BareLamp("foyer.newel.e", Foyer, new Vector3(24.25f, 1.85f, 15.6f), Low, 5f, breakable: true);
        foreach ((string id, string low, string high, float x, float z) in ((string, string, string, float, float)[])
        [
            ("nw", RingNorth, UpperNorth, 14f, 6.2f), ("se", RingSouth, UpperSouth, 30f, 23.8f), ("sw", RingSouth, UpperSouth, 14f, 23.8f), ("e", RingEast, UpperEast, 30f, 12f),
        ])
        {
            b.Lamp($"ring.{id}.g", low, new Vector3(x, Ceiling - 0.2f, z), Low, 6.5f);
            b.Lamp($"ring.{id}.u", high, new Vector3(x, UpperCeiling - 0.2f, z), Low, 6.5f);
        }

        foreach ((string id, string room, Vector3 at) in FloorLamps)
        {
            b.Lamp(id, room, at, Red, 4.5f, breakable: false);
        }

        b.Lamp("vestibule.lamp", Vestibule, new Vector3(22f, Ceiling - 0.2f, 2f), Low, 5f);
        b.BareLamp("study.lamp", Study, new Vector3(5.8f, 1.35f, 6.2f), Warm, 7.5f, breakable: true);
        b.BareLamp("morning.moon", Morning, new Vector3(2f, 2.9f, 17f), Moon, 9f);
        b.BareLamp("greenhouse.moon", Greenhouse, new Vector3(6f, 3.2f, 29f), Moon * 1.6f, 12f);
        b.Lamp("gallery.lamp.1", Gallery, new Vector3(35.5f, Ceiling - 0.2f, 4f), Low, 7f);
        b.Lamp("gallery.lamp.2", Gallery, new Vector3(41f, Ceiling - 0.2f, 7f), Low, 7f);
        b.Lamp("dining.lamp", Dining, new Vector3(38.6f, Ceiling - 0.2f, 15.4f), Low, 7f);
        b.Lamp("pantry.lamp", Pantry, new Vector3(34.6f, Ceiling - 0.2f, 22f), Warm, 5.5f);
        b.Lamp("servants.lamp", Servants, new Vector3(34.8f, Ceiling - 0.2f, 28.4f), Low, 6f);
        b.Lamp("kitchen.lamp", Kitchen, new Vector3(40.5f, Ceiling - 0.2f, 25f), Cool, 7.5f);
        b.Lamp("cloakroom.lamp", Cloakroom, new Vector3(14.8f, Ceiling - 0.2f, 2f), Low, 5f);
        b.Lamp("gunroom.lamp", GunRoom, new Vector3(29f, Ceiling - 0.2f, 2f), Low, 5f);
        b.BareLamp("salon.moon", Salon, new Vector3(22f, 2.9f, 30.8f), Moon, 11f);

        b.Lamp("security.lamp", Security, new Vector3(38f, UpperCeiling - 0.2f, 6f), Cool, 9f);
        b.BareLamp("bed.1.moon", BedNorth, new Vector3(1.5f, UpperY + 2.6f, 5f), Moon, 9f);
        b.BareLamp("bed.1.lamp", BedNorth, new Vector3(0.8f, UpperY + 1.2f, 5.2f), Warm, 6f, breakable: true);
        b.BareLamp("bed.2.moon", BedWest, new Vector3(1.5f, UpperY + 2.6f, 17f), Moon, 9f);
        b.BareLamp("bath.w.moon", BathWest, new Vector3(1.2f, UpperY + 2.6f, 11f), Moon * 1.2f, 7f);
        b.Lamp("dressing.lamp", Dressing, new Vector3(9.4f, UpperCeiling - 0.2f, 10f), Warm, 5f);
        b.Lamp("sitting.lamp", Sitting, new Vector3(6f, UpperCeiling - 0.2f, 23.6f), Low, 7f);
        b.Lamp("store.lamp", UpperStore, new Vector3(5f, UpperCeiling - 0.2f, 29.5f), Low, 6f);
        b.BareLamp("master.lamp", Master, new Vector3(12.8f, UpperY + 1.3f, 28.9f), Warm, 6.5f, breakable: true);
        b.BareLamp("master.desk", Master, new Vector3(16.6f, UpperY + 1.25f, 30.8f), Warm, 5f, breakable: true);
        b.BareLamp("bath.m.moon", MasterBath, new Vector3(30.6f, UpperY + 2.6f, 31f), Moon * 1.3f, 8f);
        b.BareLamp("guest.lamp", Guest, new Vector3(43.2f, UpperY + 1.2f, 14.3f), Warm, 7f, breakable: true);
        b.Lamp("bath.e.lamp", GuestBath, new Vector3(35.6f, UpperCeiling - 0.2f, 20.6f), Low, 5f);
        b.Lamp("wash.lamp", UpperWash, new Vector3(23.4f, UpperCeiling - 0.2f, 2.4f), Low, 5f);
        b.Lamp("maid.lamp", MaidCloset, new Vector3(29f, UpperCeiling - 0.2f, 2.2f), Low, 4.5f);
        b.Lamp("linen.lamp", Linen, new Vector3(38f, UpperCeiling - 0.2f, 27f), Low, 7f);
        b.Lamp("attic.foot.lamp", AtticFoot, new Vector3(13.5f, UpperCeiling - 0.2f, 2.4f), Low, 6f);
        b.Lamp("attic.lamp.n", AtticNorth, new Vector3(26f, AtticCeiling - 0.2f, 6f), Low, 8f);
        b.BareLamp("attic.moon", Attic, new Vector3(6.5f, AtticY + 1.6f, 30.6f), Moon * 1.5f, 10f);
        b.Lamp("attic.lamp.s", Attic, new Vector3(27f, AtticCeiling - 0.2f, 18f), Low, 9f);
    }

    /// <summary>Where the chandelier hangs in the foyer.</summary>
    private static readonly Vector3 Chandelier = new(22f, 5.4f, 12f);

    /// <summary>The joints of the wired tiles, faintly alight in every room downstairs until the floor is off (Gavin, 29 Dec 2026: "maybe the ground floor glows red in tiles sutbley").</summary>
    private static string[] LayLiveFloor(LevelBuilder b)
    {
        List<string> sheets = [];
        foreach (string id in Wired)
        {
            RoomDef room = b.RoomOf(id)!;
            Vector2 low = room.Outline[0], high = room.Outline[2];
            sheets.Add("live." + id);
            b.Staged(sheets[^1], id, new Vector3(low.X, room.FloorY + 0.004f, low.Y), new Vector3(high.X, room.FloorY + 0.01f, high.Y), "floor_live_glow", 2f);
        }

        return [.. sheets];
    }

    /// <summary>The red lamps that say the ground floor is live: at the head of the stair, round the foot of it, and in every room with a door.</summary>
    private static readonly (string Id, string Room, Vector3 At)[] FloorLamps =
    [
        ("warn.landing", UpperSouth, new Vector3(22f, UpperCeiling - 0.2f, 23.4f)), ("warn.n", RingNorth, new Vector3(22f, Ceiling - 0.2f, 7.2f)), ("warn.w", RingWest, new Vector3(14f, Ceiling - 0.2f, 10f)),
        ("warn.vestibule", Vestibule, new Vector3(20f, Ceiling - 0.2f, 3f)), ("warn.study", Study, new Vector3(10.6f, Ceiling - 0.2f, 10f)), ("warn.morning", Morning, new Vector3(10.6f, Ceiling - 0.2f, 17f)),
        ("warn.greenhouse", Greenhouse, new Vector3(10.6f, Ceiling - 0.2f, 24f)), ("warn.gallery", Gallery, new Vector3(33.6f, Ceiling - 0.2f, 9.5f)), ("warn.dining", Dining, new Vector3(33.6f, Ceiling - 0.2f, 14f)),
        ("warn.pantry", Pantry, new Vector3(35f, Ceiling - 0.2f, 20.6f)), ("warn.kitchen", Kitchen, new Vector3(38.8f, Ceiling - 0.2f, 28.5f)), ("warn.servants", Servants, new Vector3(33.3f, Ceiling - 0.2f, 29f)),
        ("warn.sw", RingSouth, new Vector3(18f, Ceiling - 0.2f, 24.6f)), ("warn.e", RingEast, new Vector3(30f, Ceiling - 0.2f, 19f)), ("warn.salon", Salon, new Vector3(15f, Ceiling - 0.2f, 30.6f)),
    ];

    private static void LightBasement(LevelBuilder b)
    {
        b.Lamp("b.lamp.top", BehindBooks, new Vector3(-1.9f, 2.6f, 5.5f), Low, 6f);
        b.Lamp("b.lamp.foot", StairFoot, new Vector3(-1.9f, BaseCeiling - 0.2f, 14.6f), Low, 6f);
        b.Lamp("b.lamp.cellar.1", Cellar, new Vector3(3f, BaseY + 2.2f, 12f), Warm, 7f);
        b.Lamp("b.lamp.cellar.2", Cellar, new Vector3(11.5f, BaseY + 2.2f, 19f), Warm, 7f);
        b.Lamp("b.lamp.crates", Crates, new Vector3(7f, BaseCeiling - 0.2f, 27f), Cool, 9f);
        b.Lamp("b.lamp.spine.1", Spine, new Vector3(15.5f, BaseCeiling - 0.2f, 8f), Cool, 7f);
        b.Lamp("b.lamp.spine.2", Spine, new Vector3(15.5f, BaseCeiling - 0.2f, 18f), Cool, 7f);
        b.Lamp("b.lamp.spine.3", Spine, new Vector3(15.5f, BaseCeiling - 0.2f, 28f), Red, 6f);
        b.Lamp("b.lamp.ops", Operations, new Vector3(21f, BaseCeiling - 0.2f, 9f), Cool, 9f);
        b.Lamp("b.lamp.ops.2", Operations, new Vector3(27.4f, BaseCeiling - 0.2f, 9f), Cool, 9f);
        b.Lamp("b.lamp.stores", Stores, new Vector3(24f, BaseCeiling - 0.2f, 18.5f), Cool, 9f);
        b.Lamp("b.lamp.quarters", Quarters, new Vector3(35.4f, BaseCeiling - 0.2f, 15.6f), Cool, 10f);
        b.Lamp("b.lamp.bunks", Quarters, new Vector3(41f, BaseCeiling - 0.2f, 9f), Low, 8f);
        b.Lamp("b.lamp.signals", Signals, new Vector3(6f, BaseCeiling - 0.2f, 6.8f), Cool, 9f);
        b.Lamp("b.lamp.table", TableRoom, new Vector3(27f, BaseCeiling - 0.7f, 27.5f), Warm, 8.5f);
        b.Lamp("b.lamp.way", WayBelow, new Vector3(41f, BaseCeiling - 0.3f, 27.5f), Red, 7f);
    }
}
