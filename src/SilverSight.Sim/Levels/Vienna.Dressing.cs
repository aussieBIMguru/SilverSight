using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes the lit streets a town and not a plan of one (Gavin, 24 Dec 2026: "does this look convincing
// for this setting", "does this look sparse/underdetailed/underpopulated"): shop windows with the lamps
// on behind them and awnings over them, front doors, a café on the quay with its tables out, benches, a
// kiosk, the fountain, tram lines and a stop on the east road, two vans, and the people out at dusk.
// Almost all of it is only looked at; the tables, benches, kiosk and vans are things to get behind.
public static partial class Vienna
{
    private static readonly Vector3 ShopGlow = new(0.9f, 0.7f, 0.42f);

    private static void BuildDressing(Site s)
    {
        LevelBuilder b = s.Builder;

        // Shop windows down a front that faces east or west (a wall at one X), each with an awning and its own glow.
        void ShopsAlongZ(string id, float wallX, float outwards, string awning, params float[] at)
        {
            for (int i = 0; i < at.Length; i++)
            {
                float z = at[i], face = wallX + outwards * 0.04f;
                s.Slab($"{id}.window.{i + 1}", new Vector3(MathF.Min(wallX, face), 0.7f, z), new Vector3(MathF.Max(wallX, face), 2.4f, z + 2.6f), "window_lit", 1.7f);
                s.Slab($"{id}.awning.{i + 1}", new Vector3(MathF.Min(wallX, wallX + outwards * 1.2f), 2.55f, z - 0.2f), new Vector3(MathF.Max(wallX, wallX + outwards * 1.2f), 2.66f, z + 2.8f), awning);
                s.Glow($"{id}.glow.{i + 1}", wallX + outwards * 0.9f, 1.9f, z + 1.3f, 4.5f, ShopGlow);
            }
        }

        // The same for a front that faces north or south (a wall at one Z).
        void ShopsAlongX(string id, float wallZ, float outwards, string awning, params float[] at)
        {
            for (int i = 0; i < at.Length; i++)
            {
                float x = at[i], face = wallZ + outwards * 0.04f;
                s.Slab($"{id}.window.{i + 1}", new Vector3(x, 0.7f, MathF.Min(wallZ, face)), new Vector3(x + 2.6f, 2.4f, MathF.Max(wallZ, face)), "window_lit", 1.7f);
                s.Slab($"{id}.awning.{i + 1}", new Vector3(x - 0.2f, 2.55f, MathF.Min(wallZ, wallZ + outwards * 1.2f)), new Vector3(x + 2.8f, 2.66f, MathF.Max(wallZ, wallZ + outwards * 1.2f)), awning);
                s.Glow($"{id}.glow.{i + 1}", x + 1.3f, 1.9f, wallZ + outwards * 0.9f, 4.5f, ShopGlow);
            }
        }

        // The lit streets keep shop hours: the quay's café, both sides of the arcade street, the square's west side.
        ShopsAlongX("cafe", 22f, -1f, "cloth_orange", 9f, 14f, 21f, 26f, 31f);
        ShopsAlongZ("arcade", 38f, 1f, "cloth_green", 25f, 31f, 37f, 43f);
        ShopsAlongZ("arcade.east", 46.7f, -1f, "cloth_red", 24f, 38f);
        ShopsAlongZ("square.west", 32f, 1f, "cloth_orange", 58f, 64f, 70f, 76f);
        ShopsAlongX("south.west", 88f, -1f, "cloth_green", 36f, 50f);

        // Front doors, on the dark fronts too: people live here. (x, z, whether the wall runs along Z.)
        (float X, float Z, bool AlongZ)[] doors =
        [
            (18.4f, 22f, false), (6f, 30f, true), (22f, 48f, false),
            (6f, 62f, true), (6f, 74f, true), (20f, 55f, false), (20f, 81f, false),
            (12f, 88f, false), (58f, 96f, true), (40f, 114f, false), (52f, 114f, false),
            (124f, 100f, true), (124f, 108f, true), (146f, 104f, true), (146f, 110f, true),
        ];
        for (int i = 0; i < doors.Length; i++)
        {
            (float x, float z, bool alongZ) = doors[i];
            s.Slab(
                $"front.door.{i + 1}",
                alongZ ? new Vector3(x - 0.04f, 0f, z) : new Vector3(x, 0f, z - 0.04f),
                alongZ ? new Vector3(x + 0.04f, 2.1f, z + 1.1f) : new Vector3(x + 1.1f, 2.1f, z + 0.04f),
                "door_panel", 2.1f);
        }

        // The café: tables out on the quay under the awnings. Low enough to see over.
        (float X, float Z)[] tables = [(10f, 19.6f), (15f, 19.4f), (21.6f, 19.6f), (27f, 19.4f), (32f, 19.6f)];
        for (int i = 0; i < tables.Length; i++)
        {
            s.Stand($"cafe.table.{i + 1}", tables[i].X, tables[i].Z, 0.8f, 0.8f, 0.75f, "wood_polished", i * 17f, 0.8f, rings: 4);
        }

        // Benches: three on the quay facing the water, three in the square.
        (string Id, float X, float Z)[] benches =
        [
            ("quay.1", 17f, 14.6f), ("quay.2", 34f, 14.6f), ("quay.3", 52f, 14.6f),
            ("square.1", 44f, 71f), ("square.2", 62f, 60.4f), ("square.3", 86f, 79f),
        ];
        Dictionary<string, Vector3> benchAt = new(StringComparer.Ordinal);
        foreach ((string id, float x, float z) in benches)
        {
            if (s.Stand($"bench.{id}", x, z, 2f, 0.5f, 0.45f, "joinery", 0f, 1f, rings: 4) is Vector3 put)
            {
                benchAt[id] = put;
            }
        }

        // A newspaper kiosk in the square, with its lamp; the fountain's water, shaft and bowl.
        if (s.Stand("kiosk", 66f, 75f, 2f, 2f, 2.4f, "joinery", 12f, 1.2f) is Vector3 kiosk)
        {
            s.Slab("kiosk.roof", new Vector3(kiosk.X - 0.4f, 2.4f, kiosk.Z - 0.4f), new Vector3(kiosk.X + 2.4f, 2.55f, kiosk.Z + 2.4f), "cloth_green", 1.2f, 12f);
            s.Glow("kiosk.lamp", kiosk.X + 1f, 2.2f, kiosk.Z - 0.7f, 5f, ShopGlow);
        }

        s.Slab("fountain.water", new Vector3(54.3f, 1f, 66.3f), new Vector3(56.7f, 1.04f, 68.7f), "sea", 2f, 45f);
        s.Slab("fountain.shaft", new Vector3(55.2f, 1f, 67.2f), new Vector3(55.8f, 2.7f, 67.8f), "wall_stone", 1f, 45f);
        s.Slab("fountain.bowl", new Vector3(54.9f, 2.7f, 66.9f), new Vector3(56.1f, 2.9f, 68.1f), "wall_stone", 1f, 45f);

        // Tram lines down the east road, the wire over them on arms from posts at the kerb, and a stop.
        foreach (float x in (float[])[152.4f, 153.9f])
        {
            b.Scenery($"tram.rail.{x:0.0}", s.Anywhere, new Vector3(x, 0.005f, 23f), new Vector3(x + 0.1f, 0.03f, 113f), "gun_steel", 0.5f);
        }

        b.Scenery("tram.wire", s.Anywhere, new Vector3(153.15f, 5.2f, 23f), new Vector3(153.2f, 5.24f, 113f), "gun_black", 0.5f);
        foreach (float z in (float[])[30f, 54f, 78f, 102f])
        {
            s.Slab($"tram.post.{z:0}", new Vector3(159.5f, 0f, z), new Vector3(159.66f, 5.4f, z + 0.16f), "hull_rust");
            s.Slab($"tram.arm.{z:0}", new Vector3(153.1f, 5.24f, z + 0.04f), new Vector3(159.6f, 5.32f, z + 0.12f), "hull_rust");
        }

        if (s.Stand("tram.stop.bench", 156.6f, 62f, 0.5f, 2f, 0.45f, "joinery", 0f, 1f, rings: 4) is Vector3 stop)
        {
            foreach ((float dx, float dz) in ((float, float)[])[(-0.3f, -0.6f), (1.1f, -0.6f), (-0.3f, 2.5f), (1.1f, 2.5f)])
            {
                s.Slab($"tram.stop.post.{dx:0.0}.{dz:0.0}", new Vector3(stop.X + dx, 0f, stop.Z + dz), new Vector3(stop.X + dx + 0.1f, 2.4f, stop.Z + dz + 0.1f), "hull_rust");
            }

            s.Slab("tram.stop.roof", new Vector3(stop.X - 0.5f, 2.4f, stop.Z - 0.8f), new Vector3(stop.X + 1.4f, 2.52f, stop.Z + 2.8f), "cloth_green");
            s.Slab("tram.stop.sign", new Vector3(stop.X + 1.2f, 2.52f, stop.Z + 0.6f), new Vector3(stop.X + 1.26f, 3.1f, stop.Z + 1.4f), "sign_exit", 0.8f);
            s.Glow("tram.stop.lamp", stop.X + 0.4f, 2.2f, stop.Z + 1f, 5f, ShopGlow);
            s.Person("stop.a", stop.X - 0.8f, stop.Z + 0.4f, East, "coat_woman");
            s.Person("stop.b", stop.X - 0.9f, stop.Z + 1.6f, East, "traveller");
            b.Seated("stop.c", s.Yard.At(stop.X + 0.25f, stop.Z + 1f), new Vector3(stop.X + 0.25f, 0f, stop.Z + 1f), West, "traveller_woman");
        }

        // Two vans: a body, a cab with a windscreen, and wheels.
        foreach ((string id, float x, float z) in new[] { ("square.van", 34.4f, 74f), ("east.van", 157.2f, 44f) })
        {
            if (s.Stand(id, x, z, 2.2f, 4.2f, 2.1f, "metal_panel", 0f, 2f) is not Vector3 van)
            {
                continue;
            }

            s.Slab($"{id}.cab", new Vector3(van.X + 0.1f, 0.5f, van.Z - 1.5f), new Vector3(van.X + 2.1f, 1.7f, van.Z), "metal_panel", 2f);
            s.Slab($"{id}.screen", new Vector3(van.X + 0.25f, 1.15f, van.Z - 1.54f), new Vector3(van.X + 1.95f, 1.65f, van.Z - 1.5f), "glass", 1f);
            foreach ((float dx, float dz) in ((float, float)[])[(-0.08f, -1.2f), (2.08f, -1.2f), (-0.08f, 3f), (2.08f, 3f)])
            {
                s.Slab($"{id}.wheel.{dx:0.0}.{dz:0.0}", new Vector3(van.X + dx - 0.1f, 0f, van.Z + dz), new Vector3(van.X + dx + 0.1f, 0.7f, van.Z + dz + 0.7f), "gun_black", 0.7f);
            }
        }

        // People, where the lamps are: the quay, the café, the arcade street, the square, the east road.
        (string Id, float X, float Z, float Yaw, string Outfit)[] people =
        [
            ("quay.a", 14f, 14.4f, North, "traveller_woman"), ("quay.b", 15.2f, 14.6f, West, "traveller"),
            ("quay.c", 50f, 15f, East, "coat_woman"), ("quay.d", 36f, 20f, South, "traveller"),
            ("cafe.a", 12f, 20.6f, West, "traveller"), ("cafe.b", 13.4f, 20.9f, East, "traveller_woman"), ("cafe.waiter", 24.5f, 20.9f, West, "waiter"),
            ("cafe.c", 29.4f, 20.8f, North, "coat_woman"),
            ("arcade.a", 40f, 30f, East, "coat_woman"), ("arcade.b", 44.6f, 40f, West, "traveller"),
            ("arcade.c", 39.6f, 27f, West, "traveller_woman"), ("arcade.d", 39.8f, 39f, West, "traveller"),
            ("square.a", 48f, 61.6f, South, "traveller_woman"), ("square.b", 49.4f, 62f, West, "traveller"),
            ("square.c", 84f, 80f, North, "traveller"), ("square.d", 100f, 68f, West, "coat_woman"),
            ("square.e", 34f, 60f, West, "coat_woman"), ("square.f", 34.2f, 72f, West, "traveller"), ("square.g", 64f, 72f, South, "traveller_woman"),
            ("kiosk.man", 68.6f, 74f, West, "clerk"),
            ("east.a", 150f, 36f, South, "traveller"), ("east.b", 155f, 78f, North, "traveller_woman"),
            ("east.c", 154.5f, 30f, South, "traveller"), ("east.d", 149.6f, 96f, North, "coat_woman"),
        ];
        foreach ((string id, float x, float z, float yaw, string outfit) in people)
        {
            s.Person(id, x, z, yaw, outfit);
        }

        // Two on a bench by the water, one in the square.
        (string Id, string Bench, float Along, string Outfit)[] sitters = [("bench.a", "quay.2", 0.5f, "traveller"), ("bench.b", "quay.2", 1.5f, "traveller_woman"), ("bench.c", "square.1", 1f, "traveller")];
        foreach ((string id, string bench, float along, string outfit) in sitters)
        {
            if (benchAt.TryGetValue(bench, out Vector3 at) && s.Yard.At(at.X + along, at.Z + 0.25f) is { Length: > 0 } room)
            {
                b.Seated(id, room, new Vector3(at.X + along, 0f, at.Z + 0.25f), North, outfit);
            }
        }
    }
}
