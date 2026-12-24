using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes the quay a working dock and not a floor with boxes on it: lamps on posts with dark between
// them, bollards, pallets and reels on the apron, rails under the goods vans, the cranes' houses and
// jibs, doors and windows on the sheds, the harbour office's screens and switchboard, and what is in
// the two open containers. Also the yard's cameras and their breakers, and the things to be found.
public static partial class Shipyard
{
    private static void BuildDressing(Site s)
    {
        LevelBuilder b = s.Builder;

        // Something standing on the quay. It must lie in one piece of ground, or bodies and shots in
        // the next piece would miss it: said if it does not.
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

        // Something only looked at, filed under the ground at a point.
        void Show(string id, float gx, float gz, Vector3 min, Vector3 max, string texture, float metres = 1f) =>
            b.Scenery(id, s.Ground(gx, gz), min, max, texture, metres);

        // The apron's lamps: a post every twenty-six metres along the water, a pool of light under each
        // and dark between. The dark is the way along; the pools are what the nests watch.
        float[] posts = [20f, 46f, 72f, 98f, 124f, 150f, 176f];
        for (int i = 0; i < posts.Length; i++)
        {
            float x = posts[i];
            Stand($"apron.post.{i + 1}", x - 0.08f, 54.5f, x + 0.08f, 54.66f, 5f, "hull_rust");
            Stand($"apron.post.{i + 1}.arm", x - 0.06f, 53.5f, x + 0.06f, 54.5f, 5f, "hull_rust", 1f, 4.86f);
            b.Lamp($"apron.lamp.{i + 1}", s.Ground(x, 53.6f), new Vector3(x, 4.72f, 53.7f), SodiumLamp, 15f);
        }

        // Bollards along the edge, and a coil of line by every other one.
        for (int i = 0; i < 16; i++)
        {
            float x = 14f + i * 12f;
            if (x is > 6f and < 13f or > 194f and < 201f)
            {
                continue;
            }

            Stand($"bollard.{i + 1}", x - 0.22f, 55.1f, x + 0.22f, 55.54f, 0.55f, "hull_rust", 0.6f);
            if (i % 2 == 0)
            {
                Stand($"line.{i + 1}", x + 0.6f, 54.9f, x + 1.5f, 55.6f, 0.22f, "cloth_grey", 0.5f);
            }
        }

        // Lamps on the long shed's face, over its doors: the road under them is lit in four places.
        float[] doors = [60f, 100f, 140f, 180f];
        for (int i = 0; i < doors.Length; i++)
        {
            float x = doors[i];
            Show($"shed.door.{i + 1}", x, 8.5f, new Vector3(x - 2.2f, 0f, 8.01f), new Vector3(x + 2.2f, 2.55f, 8.06f), "door_metal", 2.2f);
            Show($"shed.number.{i + 1}", x, 8.5f, new Vector3(x - 0.5f, 2.9f, 8.01f), new Vector3(x + 0.5f, 3.6f, 8.05f), "hazard_stripes", 0.7f);
            b.Lamp($"shed.lamp.{i + 1}", s.Ground(x, 8.6f), new Vector3(x, 4.1f, 8.2f), WarmLamp * 1.4f, 10f);
        }

        // The warehouse: a loading door and a rank of windows on its south face, and on its roof, where
        // you start, skylights, a ventilator and a tank to lie up behind.
        Show("warehouse.door", 20f, 36.5f, new Vector3(24f, 0f, 36.01f), new Vector3(30f, 2.55f, 36.06f), "door_metal", 2.4f);
        for (int i = 0; i < 5; i++)
        {
            float x = 8f + i * 6f;
            Show($"warehouse.window.{i + 1}", 20f, 36.5f, new Vector3(x, 4.6f, 36.01f), new Vector3(x + 2.4f, 6.4f, 36.05f), i == 3 ? "window_glow" : "glass", 1.8f);
        }

        b.Lamp("warehouse.lamp", s.Ground(27f, 36.6f), new Vector3(27f, 3.2f, 36.2f), WarmLamp, 9f);
        b.Prop("roof.tank", WarehouseRoof, new Vector3(24f, WarehouseRoofY, 12f), new Vector3(27.5f, WarehouseRoofY + 2.2f, 15.5f), "hull_rust", 2f);
        b.Prop("roof.vent.1", WarehouseRoof, new Vector3(12f, WarehouseRoofY, 20f), new Vector3(13.4f, WarehouseRoofY + 1.1f, 21.4f), "hull_plate", 1f);
        b.Prop("roof.vent.2", WarehouseRoof, new Vector3(31f, WarehouseRoofY, 23f), new Vector3(32.2f, WarehouseRoofY + 1.1f, 24.2f), "hull_plate", 1f);
        for (int i = 0; i < 3; i++)
        {
            float z = 9f + i * 8f;
            b.Prop($"roof.skylight.{i + 1}", WarehouseRoof, new Vector3(8f, WarehouseRoofY, z), new Vector3(10.5f, WarehouseRoofY + 0.4f, z + 4f), i == 1 ? "window_glow" : "glass", 2f);
        }

        // Your case, open where you unpacked it, and the rope you came up by.
        b.Prop("roof.case", WarehouseRoof, new Vector3(28.4f, WarehouseRoofY, 31.4f), new Vector3(29.6f, WarehouseRoofY + 0.18f, 31.9f), "crate_metal", 1.2f);
        b.Prop("roof.rope", WarehouseRoof, new Vector3(19.4f, WarehouseRoofY, 34.8f), new Vector3(20.2f, WarehouseRoofY + 0.2f, 35.5f), "cloth_grey", 0.5f);

        // The shed's roof, the high road: a ventilator every so often to be behind when the light comes round.
        for (int i = 0; i < 9; i++)
        {
            float x = 54f + i * 17f;
            b.Prop($"shed.vent.{i + 1}", ShedRoof, new Vector3(x, ShedRoofY, 2.6f + i % 2 * 1.8f), new Vector3(x + 1.3f, ShedRoofY + 1.2f, 3.9f + i % 2 * 1.8f), "hull_plate", 1f);
            if (i % 3 == 1)
            {
                b.Prop($"shed.skylight.{i + 1}", ShedRoof, new Vector3(x + 6f, ShedRoofY, 1.2f), new Vector3(x + 9f, ShedRoofY + 0.4f, 2.6f), "glass", 2f);
            }
        }

        // The cranes: a machinery house on each cab, a jib out over the water from it, and a lamp under the cab.
        foreach ((string cab, string id, float x) in ((string, string, float)[])[(CraneWest, "crane.west", 61f), (CraneEast, "crane.east", 167f)])
        {
            b.Prop(id + ".house", cab, new Vector3(x + 3.4f, CabY, 38.6f), new Vector3(x + 5.6f, CabY + 2.3f, 40.6f), "crane_steel", 2f);
            b.Scenery(id + ".jib", cab, new Vector3(x + 4.2f, CabY + 2.3f, 39.6f), new Vector3(x + 4.8f, CabY + 2.9f, 66f), "crane_steel", 2f);
            b.Scenery(id + ".jib.back", cab, new Vector3(x + 4.2f, CabY + 2.3f, 30f), new Vector3(x + 4.8f, CabY + 2.9f, 39.6f), "crane_steel", 2f);
            b.Scenery(id + ".weight", cab, new Vector3(x + 3.6f, CabY + 1.1f, 30f), new Vector3(x + 5.4f, CabY + 2.3f, 32f), "hull_rust", 1.5f);
            b.Scenery(id + ".hook", cab, new Vector3(x + 4.42f, CabY - 5f, 60f), new Vector3(x + 4.58f, CabY + 2.3f, 60.16f), "hull_rust", 1f);
            b.Scenery(id + ".block", cab, new Vector3(x + 4.1f, CabY - 6f, 59.7f), new Vector3(x + 4.9f, CabY - 5f, 60.5f), "hazard_stripes", 0.8f);
            b.Lamp(id + ".lamp", s.Ground(x + 3f, 37.6f), new Vector3(x + 3f, 2.35f, 37.85f), CoolLamp, 8f);
            b.Weapon(id + ".rounds", cab, new Vector3(x + 2.6f, CabY, 42.6f), "longacre");
            b.Prop(id + ".box", cab, new Vector3(x + 3.4f, CabY, 42.2f), new Vector3(x + 4.4f, CabY + 0.4f, 42.9f), "crate_metal", 0.8f);
        }

        // The rail yard: two tracks under the goods vans, buffer stops at their west ends.
        (string Id, float Z)[] tracks = [("north", RowZ[1]), ("south", RowZ[2])];
        foreach ((string id, float z) in tracks)
        {
            for (float x = 92f; x < 148f; x += 4f)
            {
                // A rail is laid in pieces, each inside one piece of ground, where no van stands over it.
                foreach (float rail in (float[])[z + 0.45f, z + 1.95f])
                {
                    string ground = s.Yard.At(x + 2f, rail);
                    if (ground.Length > 0 && s.Yard.At(x + 0.05f, rail) == ground && s.Yard.At(x + 3.95f, rail + 0.1f) == ground)
                    {
                        b.Scenery($"track.{id}.{x:0}.{(rail < z + 1f ? "n" : "s")}", ground, new Vector3(x, 0f, rail), new Vector3(x + 4f, 0.04f, rail + 0.1f), "hull_rust", 2f);
                    }
                }
            }
        }

        Stand("buffer.north", 92.3f, RowZ[1] + 0.3f, 92.7f, RowZ[1] + 2.2f, 0.3f, "hull_rust", 1f);
        Stand("buffer.south", 92.3f, RowZ[2] + 0.3f, 92.7f, RowZ[2] + 2.2f, 0.3f, "hull_rust", 1f);

        // What is left about on the apron and the road: pallets of crates, drums, cable reels, a skip.
        // Each is cover between two pools of lamplight.
        (string Id, float X, float Z, float W, float D, float H, string Texture)[] loose =
        [
            ("pallet.1", 38.5f, 46f, 2.2f, 1.6f, 1.2f, "crate_wood"), ("pallet.2", 40.9f, 46.2f, 1.2f, 1.2f, 0.8f, "crate_metal"),
            ("reel.1", 56f, 47f, 1.6f, 1.6f, 1.5f, "crate_wood"), ("drums.1", 58.2f, 47.2f, 1.7f, 0.8f, 1.1f, "drum"),
            ("pallet.3", 84f, 45.5f, 2.4f, 1.8f, 1.4f, "crate_wood"), ("pallet.4", 86.6f, 45.6f, 1.4f, 1.4f, 0.9f, "crate_metal"),
            ("skip.1", 108f, 46f, 3.2f, 1.8f, 1.3f, "hull_rust"), ("drums.2", 111.6f, 46.3f, 1.7f, 0.8f, 1.1f, "drum"),
            ("pallet.5", 136f, 46.5f, 2.2f, 1.6f, 1.2f, "crate_wood"), ("reel.2", 138.6f, 46.4f, 1.6f, 1.6f, 1.5f, "crate_wood"),
            ("pallet.6", 160.5f, 47f, 2.4f, 1.8f, 1.4f, "crate_wood"), ("pallet.7", 163.2f, 47.2f, 1.2f, 1.2f, 0.8f, "crate_metal"),
            ("pallet.8", 186f, 46f, 2.2f, 1.6f, 1.2f, "crate_wood"), ("drums.3", 188.6f, 46.2f, 1.7f, 0.8f, 1.1f, "drum"),
            ("road.pallet.1", 52f, 8.4f, 2.2f, 1.4f, 1.2f, "crate_wood"), ("road.drums.1", 78f, 8.4f, 1.7f, 0.8f, 1.1f, "drum"),
            ("road.pallet.2", 118f, 8.4f, 2.4f, 1.4f, 1.3f, "crate_wood"), ("road.skip", 158f, 8.4f, 3.2f, 1.6f, 1.3f, "hull_rust"),
            ("road.pallet.3", 188f, 8.4f, 2.2f, 1.4f, 1.2f, "crate_metal"),
            ("yard.sleepers", 132f, 18.6f, 3f, 1.2f, 0.7f, "crate_wood"), ("yard.drums", 100f, 30f, 1.7f, 0.8f, 1.1f, "drum"),
            ("yard.pallet", 144f, 18.7f, 2.2f, 1.6f, 1.2f, "crate_wood"), ("lane.pallet", 38f, 14f, 2.2f, 1.6f, 1.2f, "crate_wood"),
            ("east.pallet.1", 201f, 16.6f, 2.2f, 1.6f, 1.2f, "crate_wood"), ("east.pallet.2", 201f, 39.2f, 2.4f, 1.8f, 1.4f, "crate_metal"),
            ("gangway.hut", 201.2f, 20.65f, 2.4f, 2.2f, 2.3f, "wagon_wood"),
        ];
        foreach ((string id, float x, float z, float w, float d, float h, string texture) in loose)
        {
            Stand(id, x, z, x + w, z + d, h, texture, MathF.Max(0.8f, h));
        }

        // A fork-lift left by the first rows, and a lorry on the road by the rail yard: a body, a cab and a bed.
        Stand("forklift.body", 68.5f, 33.2f, 70.7f, 34.6f, 1.2f, "hazard_stripes", 1.2f);
        Stand("forklift.mast", 70.7f, 33.5f, 71f, 34.3f, 2.4f, "hull_rust", 1f);
        Stand("lorry.cab", 134f, 9.4f, 136.2f, 11.6f, 2.3f, "metal_panel", 2f);
        Stand("lorry.bed", 136.3f, 9.4f, 142f, 11.6f, 1.2f, "crate_wood", 1.6f);

        // The harbour office: its sign and lit windows outside; the screens, a desk and a stove in the
        // front room; the switchboard, lockers and a table in the back.
        Show("office.sign", 124f, 35.5f, new Vector3(122.5f, 2.05f, 35.95f), new Vector3(125.5f, 2.5f, 35.99f), "sign_harbour", 3f);
        Show("office.window.n", 127f, 35.5f, new Vector3(126f, 1f, 35.95f), new Vector3(128.4f, 1.9f, 35.99f), "window_glow", 1.5f);
        Show("office.window.s", 124f, 44.5f, new Vector3(121f, 1f, 44.01f), new Vector3(123.4f, 1.9f, 44.05f), "window_glow", 1.5f);
        b.Prop("office.desk", OfficeFront, new Vector3(118.4f, 0f, 40.2f), new Vector3(119.1f, 0.78f, 43.4f), "joinery", 1.6f);
        b.Prop("office.screens", OfficeFront, new Vector3(118.4f, 0.78f, 40.5f), new Vector3(118.75f, 1.5f, 43.1f), "monitors", 1.2f);
        b.Prop("office.cabinet", OfficeFront, new Vector3(122.6f, 0f, 36.5f), new Vector3(123.7f, 1.5f, 37.1f), "door_metal", 0.8f);
        b.Prop("office.stove", OfficeFront, new Vector3(122.9f, 0f, 42.8f), new Vector3(123.6f, 0.9f, 43.5f), "hull_rust", 0.8f);
        b.Prop("office.table", OfficeBack, new Vector3(126f, 0f, 38.4f), new Vector3(127.8f, 0.75f, 39.6f), "joinery", 1.6f);
        b.Prop("office.lockers", OfficeBack, new Vector3(124.5f, 0f, 42.8f), new Vector3(127.2f, 1.9f, 43.5f), "door_metal", 0.6f);
        b.Prop("office.board", OfficeBack, new Vector3(129.45f, 0.9f, 37.8f), new Vector3(129.68f, 1.9f, 42.2f), "console", 1f);
        b.Device(new DeviceDef { Id = "office.breaker.cameras", Room = OfficeBack, Position = new Vector3(129.42f, 1.4f, 38.8f), Kind = DeviceKind.BreakerBox, Links = [.. Cameras] });
        b.Device(new DeviceDef { Id = "office.breaker.lights", Room = OfficeBack, Position = new Vector3(129.42f, 1.4f, 41.2f), Kind = DeviceKind.BreakerBox, Links = [.. Spotlights] });

        // The yard's cameras: on the shed's face over the rail yard, on the office's north wall, and on
        // the end of the east rows looking at the gangway.
        b.Device(new DeviceDef
        {
            Id = Cameras[0], Room = s.Ground(108f, 8.5f), Position = new Vector3(108f, 2.45f, 8.06f), Kind = DeviceKind.Camera,
            YawDegrees = FaceSouth, SweepDegrees = 80f, PeriodSeconds = 9f, RangeMetres = 16f, ConeDegrees = 50f,
        });
        b.Device(new DeviceDef
        {
            Id = Cameras[1], Room = s.Ground(119.5f, 35.5f), Position = new Vector3(119.5f, 2.45f, 35.94f), Kind = DeviceKind.Camera,
            YawDegrees = FaceNorth, SweepDegrees = 90f, PeriodSeconds = 8f, RangeMetres = 14f, ConeDegrees = 50f,
        });
        b.Device(new DeviceDef
        {
            Id = Cameras[2], Room = s.Ground(194.5f, 30.7f), Position = new Vector3(194.06f, 2.45f, 30.7f), Kind = DeviceKind.Camera,
            YawDegrees = FaceEast, SweepDegrees = 70f, PeriodSeconds = 8f, RangeMetres = 14f, ConeDegrees = 50f,
        });

        // The container with the dead drop: sacks, a crate, and on the crate the rifle's silencer, fitted to a second rifle.
        (float dx, float dz) = (WestStackX[2], RowZ[3]);
        b.Prop("box.drop.crate", DropBox, new Vector3(dx + 0.4f, 0f, dz + 0.35f), new Vector3(dx + 1.4f, 0.8f, dz + 2.15f), "crate_wood", 1f);
        b.Prop("box.drop.sacks", DropBox, new Vector3(dx + 0.45f, 0.8f, dz + 0.5f), new Vector3(dx + 1.35f, 1.15f, dz + 2f), "cloth_grey", 0.8f);
        b.Prop("box.drop.drum", DropBox, new Vector3(dx + 1.5f, 0f, dz + 0.35f), new Vector3(dx + 2.2f, 1.1f, dz + 1.05f), "drum", 1.1f);
        b.Weapon(Silencer, DropBox, new Vector3(dx + 3f, 0f, dz + 1.4f), Weapons.Arsenal.LongacreQuiet.Id);

        // The cargo: long crates stencilled as machine parts, one with its lid off.
        (float cx, float cz) = (EastStackX[2], RowZ[2]);
        b.Prop("box.cargo.crate.1", CargoBox, new Vector3(cx + 6f, 0f, cz + 0.4f), new Vector3(cx + 10.5f, 0.9f, cz + 1.2f), "crate_stencil", 1.5f);
        b.Prop("box.cargo.crate.2", CargoBox, new Vector3(cx + 6.4f, 0.9f, cz + 0.4f), new Vector3(cx + 10.1f, 1.6f, cz + 1.2f), "crate_stencil", 1.5f);
        b.Prop("box.cargo.crate.3", CargoBox, new Vector3(cx + 3f, 0f, cz + 1.5f), new Vector3(cx + 5.6f, 0.7f, cz + 2.15f), "crate_stencil", 1.5f);
        b.Prop("box.cargo.part", CargoBox, new Vector3(cx + 3.3f, 0.7f, cz + 1.65f), new Vector3(cx + 5.3f, 0.95f, cz + 2f), "hull_plate", 0.6f);
        b.Device(new DeviceDef
        {
            Id = CargoSpot, Room = CargoBox, Position = new Vector3(cx + 4.3f, 1f, cz + 1.6f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Camera, Holds = CargoPhoto, Needed = true,
        });

        // Dropped by a man in a hurry, under the last lamp before the east stair: a matchbook.
        b.Item(Matchbook, s.Ground(178f, 54f), new Vector3(178f, 0f, 53.9f), ItemKind.Quest);
    }
}
