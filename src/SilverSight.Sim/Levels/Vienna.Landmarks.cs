using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The things you find your way by. The church: arched windows with the lamps lit inside, a west door up
// two steps, a tower with a belfry and a cap. A row of market stalls under the church's south wall. And
// one thing in each of the six dark streets that the others have not, so that a lane is a particular
// lane: a tavern's window, a laundry's lines, a pump, a garage, a chemist's green lamp, an amber one.
public static partial class Vienna
{
    private static void BuildLandmarks(Site s)
    {
        LevelBuilder b = s.Builder;

        // The church stands turned; things on it are given in its own axes (x across, z along, from its middle).
        (_, float cx, float cz, float width, float depth, float yaw, _, _) = Turned[3];
        (float sin, float cos) = MathF.SinCos(yaw * MathF.PI / 180f);
        Vector3 Church(float x, float z, float y) => new(cx + x * cos + z * sin, y, cz - x * sin + z * cos);
        string square = s.Yard.At(62f, 66f) is { Length: > 0 } open ? open : s.Anywhere;
        void OnChurch(string id, float x, float z, float halfX, float halfZ, float bottom, float top, string texture, float metres)
        {
            Vector3 middle = Church(x, z, 0f);
            b.Scenery($"church.{id}", square, new Vector3(middle.X - halfX, bottom, middle.Z - halfZ), new Vector3(middle.X + halfX, top, middle.Z + halfZ), texture, metres, yaw);
        }

        float halfW = width / 2f, halfD = depth / 2f;
        // The door itself is a real one now (Vienna.Church.cs): what is drawn here is the stone round it and a worn sill.
        OnChurch("door.jamb.w", -1.25f, halfD + 0.04f, 0.35f, 0.04f, 0f, 4.2f, "wall_stone", 2f);
        OnChurch("door.jamb.e", 1.25f, halfD + 0.04f, 0.35f, 0.04f, 0f, 4.2f, "wall_stone", 2f);
        OnChurch("door.lintel", 0f, halfD + 0.04f, 0.9f, 0.04f, 2.8f, 4.2f, "wall_stone", 2f);
        OnChurch("step.1", 0f, halfD + 0.45f, 2f, 0.4f, 0f, 0.06f, "wall_stone", 2f);
        OnChurch("west.window", 0f, halfD + 0.05f, 1f, 0.05f, 5f, 9f, "church_window", 4f);
        foreach (float z in (float[])[-6.5f, -2.2f, 2.2f, 6.5f])
        {
            OnChurch($"window.w.{z:0.0}", -halfW - 0.05f, z, 0.05f, 1f, 2.6f, 8.6f, "church_window", 6f);
            OnChurch($"window.e.{z:0.0}", halfW + 0.05f, z, 0.05f, 1f, 2.6f, 8.6f, "church_window", 6f);
        }

        // The tower over the east end: a belfry with louvres on all four sides, a cap, and a short spire.
        const float TowerZ = -6.5f, TowerHalf = 3f;
        OnChurch("tower", 0f, TowerZ, TowerHalf, TowerHalf, 14f, 23f, "wall_stone", 3f);
        foreach ((float dx, float dz) in ((float, float)[])[(0f, TowerHalf + 0.04f), (0f, -TowerHalf - 0.04f), (TowerHalf + 0.04f, 0f), (-TowerHalf - 0.04f, 0f)])
        {
            bool side = dx != 0f;
            OnChurch($"belfry.{dx:0.0}.{dz:0.0}", dx, TowerZ + dz, side ? 0.04f : 1.1f, side ? 1.1f : 0.04f, 18.5f, 21.8f, "gun_black", 1.5f);
        }

        OnChurch("tower.cap", 0f, TowerZ, TowerHalf + 0.5f, TowerHalf + 0.5f, 23f, 23.4f, "roof_felt", 3f);
        OnChurch("tower.spire", 0f, TowerZ, 1.4f, 1.4f, 23.4f, 27f, "roof_felt", 3f);
        OnChurch("tower.tip", 0f, TowerZ, 0.5f, 0.5f, 27f, 30f, "roof_felt", 3f);
        Vector3 porch = Church(0f, halfD + 1.8f, 3.2f);
        s.Glow("church.porch.lamp", porch.X, porch.Y, porch.Z, 6f, ShopGlow);
        Vector3 beside = Church(3.4f, halfD + 1.6f, 0f);
        s.Person("church.a", beside.X, beside.Z, North, "coat_woman");

        // Market stalls along the south side of the square: a table, an awning on four posts, somebody selling.
        float[] stalls = [42f, 47f, 52f, 60f];
        for (int i = 0; i < stalls.Length; i++)
        {
            if (s.Stand($"stall.{i + 1}", stalls[i], 78.6f, 2.2f, 1f, 0.8f, "wood_dark", 0f, 1f, rings: 5) is not Vector3 stall)
            {
                continue;
            }

            s.Slab($"stall.{i + 1}.awning", new Vector3(stall.X - 0.3f, 2.2f, stall.Z - 0.6f), new Vector3(stall.X + 2.5f, 2.32f, stall.Z + 1.3f), i % 2 == 0 ? "cloth_yellow" : "cloth_red");
            s.Slab($"stall.{i + 1}.goods", new Vector3(stall.X + 0.2f, 0.8f, stall.Z + 0.15f), new Vector3(stall.X + 2f, 1f, stall.Z + 0.85f), i % 2 == 0 ? "cloth_orange" : "cloth_green", 0.6f);
            foreach ((float dx, float dz) in ((float, float)[])[(-0.3f, -0.6f), (2.4f, -0.6f), (-0.3f, 1.2f), (2.4f, 1.2f)])
            {
                s.Slab($"stall.{i + 1}.post.{dx:0.0}.{dz:0.0}", new Vector3(stall.X + dx, 0f, stall.Z + dz), new Vector3(stall.X + dx + 0.08f, 2.2f, stall.Z + dz + 0.08f), "wood_dark");
            }

            if (i % 2 == 0)
            {
                s.Person($"stall.{i + 1}.keeper", stall.X + 1.1f, stall.Z + 1.6f, North, i == 0 ? "clerk" : "coat_woman");
            }
        }

        // One landmark to each dark street.
        Vector3 dim = new(0.75f, 0.45f, 0.25f);

        // The lane behind the quay: a tavern.
        s.Slab("tavern.window", new Vector3(30f, 0.7f, 48f), new Vector3(32.6f, 2.4f, 48.04f), "window_lit", 1.7f);
        s.Slab("tavern.awning", new Vector3(29.8f, 2.55f, 48f), new Vector3(32.8f, 2.66f, 49.1f), "cloth_red");
        s.Slab("tavern.door", new Vector3(33.2f, 0f, 48f), new Vector3(34.3f, 2.1f, 48.04f), "door_panel", 2.1f);
        s.Glow("tavern.glow", 31.3f, 1.9f, 49f, 4.5f, dim);
        s.Person("tavern.man", 33.7f, 49.3f, South, "traveller");

        // The lane to the south-west: a laundry, with its lines across from house to house.
        foreach (float x in (float[])[12f, 15f, 18f])
        {
            s.Slab($"laundry.line.{x:0}", new Vector3(x, 2.5f, 81.1f), new Vector3(x + 0.04f, 3.3f, 87.9f), "cloth_white", 1.5f);
        }

        s.Glow("laundry.lamp", 14f, 2.3f, 87.3f, 4f, new Vector3(0.5f, 0.6f, 0.8f));
        s.Person("laundry.woman", 16.5f, 86.6f, West, "coat_woman");

        // The west lane: a pump and its trough.
        s.Against("pump.trough", 4.6f, 59f, 6f, 61f, 0.6f, "wall_stone", 1f);
        s.Slab("pump.post", new Vector3(5.55f, 0.6f, 59.85f), new Vector3(5.85f, 1.9f, 60.15f), "hull_rust");
        s.Slab("pump.arm", new Vector3(4.9f, 1.6f, 59.95f), new Vector3(5.6f, 1.72f, 60.05f), "hull_rust");
        s.Glow("pump.lamp", 5.2f, 2.4f, 61.6f, 4f, dim);

        // The south road: a garage's doors, and drums of oil beside them.
        s.Slab("garage.doors", new Vector3(14f, 0f, 114f), new Vector3(18.4f, 3f, 114.05f), "door_blast", 3f);
        s.Against("garage.drums", 19f, 114f, 21f, 115f, 1.1f, "wood_dark", 1f);
        s.Glow("garage.lamp", 16.2f, 3.2f, 114.8f, 4.5f, new Vector3(0.85f, 0.3f, 0.2f));
        s.Person("garage.man", 22.4f, 115.6f, West, "clerk");

        // The street south of the square: a chemist, under a green lamp.
        s.Slab("chemist.window", new Vector3(58f, 0.7f, 90.5f), new Vector3(58.04f, 2.4f, 93.1f), "window_lit", 1.7f);
        s.Slab("chemist.door", new Vector3(58f, 0f, 93.6f), new Vector3(58.04f, 2.1f, 94.7f), "door_panel", 2.1f);
        s.Glow("chemist.lamp", 58.8f, 2.6f, 92f, 4.5f, new Vector3(0.25f, 0.8f, 0.4f));

        // The street west of number 14's block: letter boxes under an amber lamp.
        s.Slab("post.boxes", new Vector3(123.94f, 0.9f, 90.6f), new Vector3(124f, 1.8f, 91.8f), "mailboxes", 1.2f);
        s.Glow("post.lamp", 123.3f, 2.4f, 91.2f, 4f, new Vector3(0.9f, 0.6f, 0.2f));

        // The dark quay and the wedge lane are not empty either.
        s.Person("quay.fisher", 70f, 13.3f, North, "traveller");
        s.Person("quay.couple.a", 108f, 14.2f, East, "traveller_woman");
        s.Person("quay.couple.b", 109.1f, 14.4f, West, "traveller");
        s.Person("wedge.man", 126f, 50f, East, "traveller");

        // Lamps on the far bank: one where the man with the rifle stands, set beside him so it lights
        // him and not the wall behind, and two more for the look of it.
        foreach ((float x, float z) in ((float, float)[])[(25.4f, 2.2f), (70f, 2.4f), (120f, 2.4f)])
        {
            if (s.Yard.At(x, z) is { Length: > 0 } bank)
            {
                b.Lamp($"farbank.lamp.{x:0}", bank, new Vector3(x, 3.9f, z), new Vector3(1.6f, 1.2f, 0.7f), 9f);
                b.Scenery($"farbank.post.{x:0}", bank, new Vector3(x - 0.05f, 0f, z - 0.05f), new Vector3(x + 0.05f, 3f, z + 0.05f), "hull_rust");
                b.Scenery($"farbank.neck.{x:0}", s.Anywhere, new Vector3(x - 0.025f, 3f, z - 0.025f), new Vector3(x + 0.025f, 3.95f, z + 0.025f), "gun_black");
            }
        }
    }
}
