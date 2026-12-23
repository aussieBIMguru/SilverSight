using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes the streets a town and not a plan of one (Gavin, 24 Dec 2026: "does this look convincing
// for this setting", "does this look sparse/underdetailed/underpopulated"): shop windows with the lamps
// on behind them and awnings over them, front doors, a café on the quay with its tables out, benches,
// a kiosk, the fountain's water, tram lines down the east road, boats on the canal, a door and lit
// windows on the church, and more people. Almost all of it is only looked at; the tables, benches and
// kiosk are things to get behind.
public static partial class Vienna
{
    private static readonly Vector3 ShopGlow = new(0.9f, 0.7f, 0.42f);

    private static void BuildDressing(LevelBuilder b, Yard yard, List<string> trouble)
    {
        string anywhere = yard.At(3f, 17f);

        // Stands something on the street, looking a little way round where it was asked for until it
        // sits in one piece of ground. Returns where it went, or null if nowhere would take it.
        Vector3? Stand(string id, float x, float z, float w, float d, float h, string texture, float yaw = 0f, float metres = 1.2f)
        {
            float reach = MathF.Max(w, d) / 2f + 0.15f;
            for (int ring = 0; ring <= 6; ring++)
            {
                for (int step = 0; step < (ring == 0 ? 1 : 8); step++)
                {
                    (float sin, float cos) = MathF.SinCos(step * MathF.PI / 4f);
                    float px = x + cos * ring * 0.5f, pz = z + sin * ring * 0.5f, cx = px + w / 2f, cz = pz + d / 2f;
                    string room = yard.Holding(cx - reach, cz - reach, cx + reach, cz + reach);
                    if (room.Length > 0)
                    {
                        b.Prop(id, room, new Vector3(px, 0f, pz), new Vector3(px + w, h, pz + d), texture, metres, yaw);
                        return new Vector3(px, 0f, pz);
                    }
                }
            }

            trouble.Add($"'{id}' at ({x}, {z}) does not sit in one piece of street.");
            return null;
        }

        void Glow(string id, float x, float y, float z, float radius)
        {
            string room = yard.At(x, z);
            if (room.Length > 0)
            {
                b.Lamp(id, room, new Vector3(x, y, z), ShopGlow, radius);
            }
        }

        // Shop windows down a street front that faces east or west (a wall at one X), each with an awning and its own glow.
        void ShopsAlongZ(string id, float wallX, float outwards, string awning, params float[] at)
        {
            for (int i = 0; i < at.Length; i++)
            {
                float z = at[i], face = wallX + outwards * 0.04f;
                b.Scenery($"{id}.window.{i + 1}", anywhere, new Vector3(MathF.Min(wallX, face), 0.7f, z), new Vector3(MathF.Max(wallX, face), 2.4f, z + 2.6f), "window_lit", 1.7f);
                b.Scenery($"{id}.awning.{i + 1}", anywhere, new Vector3(MathF.Min(wallX, wallX + outwards * 1.2f), 2.55f, z - 0.2f), new Vector3(MathF.Max(wallX, wallX + outwards * 1.2f), 2.66f, z + 2.8f), awning, 1.2f);
                Glow($"{id}.glow.{i + 1}", wallX + outwards * 0.9f, 1.9f, z + 1.3f, 4.5f);
            }
        }

        // The same for a front that faces north or south (a wall at one Z).
        void ShopsAlongX(string id, float wallZ, float outwards, string awning, params float[] at)
        {
            for (int i = 0; i < at.Length; i++)
            {
                float x = at[i], face = wallZ + outwards * 0.04f;
                b.Scenery($"{id}.window.{i + 1}", anywhere, new Vector3(x, 0.7f, MathF.Min(wallZ, face)), new Vector3(x + 2.6f, 2.4f, MathF.Max(wallZ, face)), "window_lit", 1.7f);
                b.Scenery($"{id}.awning.{i + 1}", anywhere, new Vector3(x - 0.2f, 2.55f, MathF.Min(wallZ, wallZ + outwards * 1.2f)), new Vector3(x + 2.8f, 2.66f, MathF.Max(wallZ, wallZ + outwards * 1.2f)), awning, 1.2f);
                Glow($"{id}.glow.{i + 1}", x + 1.3f, 1.9f, wallZ + outwards * 0.9f, 4.5f);
            }
        }

        // A front door in a wall: one that faces east or west if alongZ, north or south if not.
        void FrontDoor(string id, float x, float z, bool alongZ) => b.Scenery(
            id, anywhere,
            alongZ ? new Vector3(x - 0.04f, 0f, z) : new Vector3(x, 0f, z - 0.04f),
            alongZ ? new Vector3(x + 0.04f, 2.1f, z + 1.1f) : new Vector3(x + 1.1f, 2.1f, z + 0.04f),
            "door_panel", 2.1f);

        // The lit streets keep shop hours: the quay's café, the arcade street, and the square's west side.
        ShopsAlongX("cafe", 22f, -1f, "cloth_orange", 9f, 14f, 21f, 26f, 31f);
        ShopsAlongZ("arcade", 38f, 1f, "cloth_green", 25f, 31f, 37f, 43f);
        ShopsAlongZ("square.west", 32f, 1f, "cloth_orange", 58f, 64f, 70f, 76f);
        ShopsAlongX("south.west", 88f, -1f, "cloth_green", 36f, 44f, 50f);

        // Front doors on the dark fronts too: people live here.
        (float X, float Z, bool AlongZ)[] doors =
        [
            (18.4f, 22f, false), (6f, 30f, true), (6f, 42f, true), (22f, 48f, false),
            (6f, 62f, true), (6f, 74f, true), (16f, 55f, false), (20f, 81f, false),
            (12f, 88f, false), (28f, 88f, false), (58f, 96f, true), (58f, 106f, true), (30f, 114f, false), (48f, 114f, false),
            (124f, 96f, true), (124f, 108f, true), (146f, 94f, true), (146f, 106f, true),
        ];
        for (int i = 0; i < doors.Length; i++)
        {
            FrontDoor($"front.door.{i + 1}", doors[i].X, doors[i].Z, doors[i].AlongZ);
        }

        // The café: tables out on the quay under the awnings. Low enough to see over, enough to crouch behind.
        (float X, float Z)[] tables = [(10f, 19.6f), (15f, 19.4f), (21.6f, 19.6f), (27f, 19.4f), (32f, 19.6f)];
        for (int i = 0; i < tables.Length; i++)
        {
            Stand($"cafe.table.{i + 1}", tables[i].X, tables[i].Z, 0.8f, 0.8f, 0.75f, "timber_wall", i * 17f, 0.8f);
        }

        // Benches: three on the quay facing the water, three in the square.
        (string Id, float X, float Z, float W, float D)[] benches =
        [
            ("quay.1", 17f, 14.6f, 2f, 0.5f), ("quay.2", 34f, 14.6f, 2f, 0.5f), ("quay.3", 52f, 14.6f, 2f, 0.5f),
            ("square.1", 44f, 71f, 2f, 0.5f), ("square.2", 62f, 60.4f, 2f, 0.5f), ("square.3", 86f, 79f, 2f, 0.5f),
        ];
        Dictionary<string, Vector3> benchAt = new(StringComparer.Ordinal);
        foreach ((string id, float x, float z, float w, float d) in benches)
        {
            if (Stand($"bench.{id}", x, z, w, d, 0.45f, "timber_wall", 0f, 1f) is Vector3 put)
            {
                benchAt[id] = put;
            }
        }

        // A newspaper kiosk in the square, with its lamp; the fountain's shaft and its water.
        if (Stand("kiosk", 66f, 75f, 2f, 2f, 2.4f, "timber_wall", 12f, 1.2f) is Vector3 kiosk)
        {
            b.Scenery("kiosk.roof", anywhere, new Vector3(kiosk.X - 0.4f, 2.4f, kiosk.Z - 0.4f), new Vector3(kiosk.X + 2.4f, 2.55f, kiosk.Z + 2.4f), "cloth_green", 1.2f, 12f);
            Glow("kiosk.lamp", kiosk.X + 1f, 2.2f, kiosk.Z - 0.7f, 5f);
        }

        b.Scenery("fountain.shaft", anywhere, new Vector3(55.2f, 1f, 67.2f), new Vector3(55.8f, 2.7f, 67.8f), "concrete_wall", 1f, 45f);
        b.Scenery("fountain.bowl", anywhere, new Vector3(54.9f, 2.7f, 66.9f), new Vector3(56.1f, 2.9f, 68.1f), "concrete_wall", 1f, 45f);

        // Tram lines down the east road, and the wire over them on its posts.
        foreach (float x in (float[])[151.2f, 152.7f])
        {
            b.Scenery($"tram.rail.{x:0}", anywhere, new Vector3(x, 0.005f, 23f), new Vector3(x + 0.1f, 0.03f, 113f), "gun_steel", 0.5f);
        }

        b.Scenery("tram.wire", anywhere, new Vector3(151.95f, 5.2f, 23f), new Vector3(152f, 5.24f, 113f), "gun_black", 0.5f);
        foreach (float z in (float[])[30f, 54f, 78f, 102f])
        {
            b.Scenery($"tram.post.{z:0}", anywhere, new Vector3(158.6f, 0f, z), new Vector3(158.76f, 5.4f, z + 0.16f), "hull_rust");
            b.Scenery($"tram.arm.{z:0}", anywhere, new Vector3(151.9f, 5.24f, z + 0.04f), new Vector3(158.7f, 5.32f, z + 0.12f), "hull_rust");
        }

        // Boats tied up along the far bank: a hull, a cabin, and a riding light on one.
        (float X, float Yaw)[] boats = [(14f, 2f), (40f, -3f), (92f, 2f), (136f, -2f)];
        for (int i = 0; i < boats.Length; i++)
        {
            float x = boats[i].X;
            b.Scenery($"boat.{i + 1}.hull", anywhere, new Vector3(x, 0.04f, 4f), new Vector3(x + 9f, 0.8f, 6.4f), "crate_wood", 1.6f, boats[i].Yaw);
            b.Scenery($"boat.{i + 1}.cabin", anywhere, new Vector3(x + 2f, 0.8f, 4.3f), new Vector3(x + 5.5f, 1.9f, 6.1f), "timber_wall", 1.6f, boats[i].Yaw);
        }

        // The church: a west door under a lit window, and three tall windows down each long side.
        (float sinC, float cosC) = MathF.SinCos(18f * MathF.PI / 180f);
        Vector3 Church(float x, float z, float y) => new(76f + x * cosC + z * sinC, y, 68f - x * sinC + z * cosC);
        void OnChurch(string id, float x, float z, float halfX, float halfZ, float bottom, float top, string texture, float metres)
        {
            Vector3 middle = Church(x, z, 0f);
            b.Scenery(id, anywhere, new Vector3(middle.X - halfX, bottom, middle.Z - halfZ), new Vector3(middle.X + halfX, top, middle.Z + halfZ), texture, metres, 18f);
        }

        OnChurch("church.door", 0f, 10.05f, 1.1f, 0.05f, 0f, 3f, "door_panel", 3f);
        OnChurch("church.rose", 0f, 10.05f, 1.2f, 0.05f, 5f, 7.4f, "window_lit", 2.4f);
        foreach (float z in (float[])[-6f, 0f, 6f])
        {
            OnChurch($"church.window.w.{z:0}", -7.05f, z, 0.05f, 0.8f, 3.6f, 8f, "window_lit", 2.2f);
            OnChurch($"church.window.e.{z:0}", 7.05f, z, 0.05f, 0.8f, 3.6f, 8f, "window_lit", 2.2f);
        }

        Vector3 porch = Church(0f, 11.4f, 2.6f);
        Glow("church.porch.lamp", porch.X, porch.Y, porch.Z, 5f);

        // The bridges' piers, either side of the quay: the darkest places on it, and something solid to stand behind.
        foreach (float x in (float[])[78.1f, 83.1f, 118.1f, 123.1f])
        {
            Stand($"bridge.pier.{x:0}.n", x, 12.5f, 0.8f, 0.9f, 3.3f, "concrete_wall");
            Stand($"bridge.pier.{x:0}.s", x, 18.4f, 0.8f, 0.9f, 3.3f, "concrete_wall");
        }

        // Nooks: pairs of buttresses against the dark fronts, a man's width apart (Gavin: "dark alleys or
        // nooks you can hide in as they go past").
        (string Id, float X, float Z, bool AlongX)[] nooks =
        [
            ("lane.west", 18f, 48f, true), ("lane.courts", 68f, 44.3f, true), ("lane2.west", 18f, 86.5f, true), ("lane2.mid", 42f, 86.5f, true),
            ("westlane", 4.5f, 34f, false), ("alley", 93.3f, 38f, false), ("westlane.south", 4.5f, 98f, false), ("southroad", 30f, 114f, true),
        ];
        foreach ((string id, float x, float z, bool alongX) in nooks)
        {
            for (int side = 0; side < 2; side++)
            {
                float along = side * 2.1f;
                Stand($"nook.{id}.{side + 1}", alongX ? x + along : x, alongX ? z : z + along, alongX ? 0.6f : 1.5f, alongX ? 1.5f : 0.6f, 3.4f, "concrete_wall");
            }
        }

        // Lamps on the far bank: where the man with the rifle stands, and two more for the look of it.
        foreach (float x in (float[])[27f, 70f, 120f])
        {
            if (yard.At(x, 2.4f) is { Length: > 0 } bank)
            {
                b.Lamp($"farbank.lamp.{x:0}", bank, new Vector3(x, 3.4f, 2.4f), new Vector3(1.6f, 1.2f, 0.7f), 8f);
                b.Scenery($"farbank.post.{x:0}", bank, new Vector3(x - 0.06f, 0f, 2.34f), new Vector3(x + 0.06f, 3.3f, 2.46f), "hull_rust");
            }
        }

        // More people, where the lamps are: the café, the benches, the kiosk, the shop windows.
        (string Id, float X, float Z, float Yaw, string Outfit)[] people =
        [
            ("cafe.a", 12f, 20.6f, West, "traveller"), ("cafe.b", 13.4f, 20.9f, East, "traveller_woman"), ("cafe.waiter", 24.5f, 20.9f, West, "crew"),
            ("cafe.c", 29.4f, 20.8f, North, "coat_woman"),
            ("arcade.c", 39.6f, 27f, West, "traveller_woman"), ("arcade.d", 39.8f, 39f, West, "traveller"),
            ("square.e", 34f, 60f, West, "coat_woman"), ("square.f", 34.2f, 72f, West, "traveller"), ("square.g", 70f, 72f, South, "traveller_woman"),
            ("kiosk.man", 68.6f, 74f, West, "clerk"), ("church.a", 80f, 80.4f, North, "coat_woman"),
            ("east.c", 154.5f, 30f, South, "traveller"), ("east.d", 149.6f, 96f, North, "coat_woman"),
        ];
        foreach ((string id, float x, float z, float yaw, string outfit) in people)
        {
            string room = yard.At(x, z);
            if (room.Length > 0)
            {
                b.Person(id, room, new Vector3(x, 0f, z), yaw, outfit, FigureRole.Civilian, follows: false);
            }
        }

        // Two on a bench by the water, one in the square.
        (string Id, string Bench, float Along, float Yaw, string Outfit)[] sitters =
        [
            ("bench.a", "quay.2", 0.5f, North, "traveller"), ("bench.b", "quay.2", 1.5f, North, "traveller_woman"), ("bench.c", "square.1", 1f, North, "traveller"),
        ];
        foreach ((string id, string bench, float along, float yaw, string outfit) in sitters)
        {
            if (benchAt.TryGetValue(bench, out Vector3 at) && yard.At(at.X + along, at.Z + 0.25f) is { Length: > 0 } room)
            {
                b.Seated(id, room, new Vector3(at.X + along, 0f, at.Z + 0.25f), yaw, outfit);
            }
        }
    }
}
