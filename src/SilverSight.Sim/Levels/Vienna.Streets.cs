using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What stands in the streets and matters to someone trying not to be seen. Gas lamps on the quay's west
// end, the arcade street, the square and the east road, and none on the towpath, in the alley or down
// the lanes: a lit way and a dark way to everywhere. And places to hide that hide (Gavin: "low bushes
// you can duck behind or dark alleys or nooks you can hide in as they go past"): hedges hard against a
// wall, carts against walls, and nooks between pairs of buttresses, deep and narrow enough that a man
// walking by cannot look into one without stopping and turning. Measured in ViennaTests: dark only
// shortens how far you are seen; it is the thing between you and him that hides you.
public static partial class Vienna
{
    /// <summary>How deep a buttress nook is, how wide the gap a man stands in, and how thick each buttress. A man is 0.6 across.</summary>
    public const float NookDepth = 2.3f, NookGap = 0.9f, NookPier = 0.6f;

    /// <summary>How long a hedge is, how thick, and how wide the slot between it and the wall behind.</summary>
    public const float HedgeLength = 5f, HedgeThick = 1.4f, HedgeSlot = 0.9f;

    /// <summary>How tall the railings round each bridge's steps are: a jump is 0.62, and the top step is 3.3.</summary>
    public const float BridgeRailHeight = 4.4f;

    /// <summary>
    /// Every place made to hide in: its name ("nook." or "hedge." and where), the spot to crouch at, and
    /// which way the street lies from there (a unit step). The tests walk a policeman past each.
    /// </summary>
    public static IReadOnlyList<(string Id, Vector2 Spot, Vector2 Out)> Hides => _hides;

    private static (string Id, Vector2 Spot, Vector2 Out)[] _hides = [];

    private static void BuildStreets(Site s)
    {
        LevelBuilder b = s.Builder;

        // The lamp hangs well clear of the top of its post. In the first build it sat a hand above a
        // solid post and threw a black square at its own foot: the darkest place in a lit street.
        (float X, float Z)[] lamps =
        [
            (10f, 19f), (26f, 19f), (42f, 19f), (58f, 19f),
            (45.6f, 30f), (45.6f, 42f),
            (40f, 58f), (56f, 78f), (62f, 56f), (92f, 58f), (98f, 78f), (50f, 70f), (70f, 80f), (100f, 68f),
            (149.4f, 24f), (149.4f, 34f), (149.4f, 44f), (149.4f, 54f), (149.4f, 64f), (149.4f, 74f), (149.4f, 84f),
            (136f, 85f), (112f, 85f),
        ];
        for (int i = 0; i < lamps.Length; i++)
        {
            (float x, float z) = lamps[i];
            string room = s.Yard.At(x, z);
            if (room.Length == 0)
            {
                s.Trouble.Add($"Street lamp {i + 1} at ({x}, {z}) is not in a street.");
                continue;
            }

            b.Lamp($"street.lamp.{i + 1}", room, new Vector3(x, 3.9f, z), GasLamp, 13f);
            b.Scenery($"street.post.{i + 1}", room, new Vector3(x - 0.05f, 0f, z - 0.05f), new Vector3(x + 0.05f, 3f, z + 0.05f), "hull_rust");

            // A thin neck joins post and lantern (BARRACKS' way): filed under ground far off, so it throws no shadow at the lamp's foot.
            b.Scenery($"street.neck.{i + 1}", room == s.Anywhere ? s.Yard.At(150f, 117f) : s.Anywhere, new Vector3(x - 0.025f, 3f, z - 0.025f), new Vector3(x + 0.025f, 3.95f, z + 0.025f), "gun_black");
            b.Scenery($"street.lantern.{i + 1}", room, new Vector3(x - 0.18f, 3.95f, z - 0.18f), new Vector3(x + 0.18f, 4.15f, z + 0.18f), "hull_rust");
        }

        // Hedges: five metres long, chest high, standing a man's width off a dark front and along it.
        // Down in the slot between hedge and wall you are seen only by someone who walks the slot.
        // (id, where the wall is, where the hedge starts along it, which way the street lies.)
        (string Id, float Wall, float Along, int Out)[] hedges =
        [
            ("lane.1", 48f, 12f, 2), ("lane.2", 55f, 10f, 0), ("lane.3", 44.3f, 60f, 2), ("lane2", 88f, 24f, 0),
            ("s5", 124f, 108f, 3), ("west", 0f, 64f, 1), ("quay", 22f, 60f, 0), ("south", 120f, 96f, 0), ("east", 160f, 74f, 3),
        ];
        foreach ((string id, float wall, float along, int outwards) in hedges)
        {
            bool alongX = outwards is 0 or 2;
            float sign = outwards is 0 or 3 ? -1f : 1f, a = wall + sign * HedgeSlot, c = wall + sign * (HedgeSlot + HedgeThick);
            float near = MathF.Min(a, c), far = MathF.Max(a, c);

            // The quay's is trimmed a hand: a seam in the ground runs just beyond it.
            near = id == "quay" ? MathF.Max(near, 19.72f) : near;
            bool stood = alongX
                ? s.Against($"hedge.{id}", along, near, along + HedgeLength, far, 1.2f, "hedge")
                : s.Against($"hedge.{id}", near, along, far, along + HedgeLength, 1.2f, "hedge");
            if (stood)
            {
                float middle = along + HedgeLength / 2f, slot = wall + sign * HedgeSlot / 2f;
                s.Hides.Add(("hedge." + id, alongX ? new Vector2(middle, slot) : new Vector2(slot, middle), alongX ? new Vector2(0f, sign) : new Vector2(sign, 0f)));
            }
        }

        // Hard against a wall, so there is no gap behind: (id, x0, z0, x1, z1, height, texture). These hide
        // you from one side only.
        (string Id, float X0, float Z0, float X1, float Z1, float H, string Texture)[] against =
        [
            ("lane.cart", 72f, 44.3f, 74.4f, 45.5f, 1.1f, "crate_wood"), ("south.bins", 58f, 100f, 59f, 102.4f, 1.2f, "crate_metal"),
            ("s5.cart", 122.8f, 104f, 124f, 106.4f, 1.1f, "crate_wood"), ("west.cart", 4.8f, 40f, 6f, 42.4f, 1.1f, "crate_wood"),
            ("quay.nets", 88f, 20.6f, 91f, 22f, 1.1f, "cloth_grey"), ("quay.barrels", 104f, 12.05f, 106f, 13.05f, 1.1f, "wood_dark"),
            ("alley.bins", 93.3f, 46f, 94.3f, 48.4f, 1.2f, "crate_metal"),
        ];
        foreach ((string id, float x0, float z0, float x1, float z1, float h, string texture) in against)
        {
            s.Against(id, x0, z0, x1, z1, h, texture);
        }

        // Nooks: a pair of buttresses against a dark front. (id, where the wall is, a point along it, and
        // which way the street lies: 0 north, 1 east, 2 south, 3 west.)
        (string Id, float Wall, float Along, int Out)[] nooks =
        [
            ("lane.west", 48f, 24f, 2), ("lane.courts", 44.3f, 52f, 2), ("lane2.west", 88f, 18f, 0), ("lane2.mid", 88f, 46f, 0),
            ("southroad", 114f, 30f, 2), ("quay.east", 22f, 66.5f, 0), ("westlane", 6f, 34f, 3), ("westlane.south", 6f, 98f, 3),
            ("alley", 93.3f, 38f, 1), ("s4", 58f, 108f, 1), ("s5", 124f, 96f, 3),
        ];
        foreach ((string id, float wall, float along, int outwards) in nooks)
        {
            bool alongX = outwards is 0 or 2;
            float sign = outwards is 0 or 3 ? -1f : 1f, near = MathF.Min(wall, wall + sign * NookDepth), far = MathF.Max(wall, wall + sign * NookDepth);
            bool stood = true;
            for (int pier = 0; pier < 2; pier++)
            {
                float from = along + pier * (NookPier + NookGap);
                stood &= alongX
                    ? s.Against($"nook.{id}.{pier + 1}", from, near, from + NookPier, far, 3.4f, "wall_stone", 1.7f)
                    : s.Against($"nook.{id}.{pier + 1}", near, from, far, from + NookPier, 3.4f, "wall_stone", 1.7f);
            }

            if (stood)
            {
                float middle = along + NookPier + NookGap / 2f, back = wall + sign * 0.45f;
                s.Hides.Add(("nook." + id, alongX ? new Vector2(middle, back) : new Vector2(back, middle), alongX ? new Vector2(0f, sign) : new Vector2(sign, 0f)));
            }
        }

        // Out in the open, where it sits in one piece of ground: (id, x, z, width, depth, height, texture, yaw).
        (string Id, float X, float Z, float W, float D, float H, string Texture, float Yaw)[] loose =
        [
            ("quay.crates", 66f, 18f, 1.2f, 1.2f, 1.2f, "crate_wood", 20f),
            ("square.planter.1", 46f, 64f, 4f, 1.6f, 1.2f, "hedge", 0f), ("square.planter.2", 58f, 74f, 1.6f, 4f, 1.2f, "hedge", 0f),
            ("square.planter.3", 90f, 74f, 4f, 1.6f, 1.2f, "hedge", 20f), ("square.planter.4", 96f, 62f, 1.6f, 4f, 1.2f, "hedge", 0f),
            ("square.fountain", 54f, 66f, 3f, 3f, 1f, "wall_stone", 45f),
            ("wedge.cart", 120f, 50.5f, 2.4f, 1.2f, 1.1f, "crate_wood", 14f), ("wedge.bins", 130f, 52f, 1f, 2.4f, 1.2f, "crate_metal", 0f),
            ("wedge.crates", 138f, 50f, 1.2f, 1.2f, 1.2f, "crate_wood", 0f),
        ];
        foreach ((string id, float x, float z, float w, float d, float h, string texture, float yaw) in loose)
        {
            s.Stand(id, x, z, w, d, h, texture, yaw);
        }

        // Mooring bollards along the rail, a boat's length apart, but not under the bridges' steps.
        for (float x = 6f; x < 156f; x += 12f)
        {
            if (x is (> 78f and < 90f) or (> 116f and < 128f))
            {
                continue;
            }

            s.Against($"quay.bollard.{x:0}", x, 12.05f, x + 0.3f, 12.35f, 0.6f, "hull_rust", 0.6f);
        }

        // Under each bridge: two piers at the rail, and the solid of the steps beside them.
        foreach (float x in BridgeX)
        {
            s.Against($"bridge.pier.{x:0}.w", x + 0.1f, 12.05f, x + 0.7f, 12.9f, 3.3f, "wall_stone", 1.7f);
            s.Against($"bridge.pier.{x:0}.e", x + 1.7f, 12.05f, x + 2.3f, 12.9f, 3.3f, "wall_stone", 1.7f);
            s.Against($"bridge.steps.{x:0}.high", x + 2.4f, 12.3f, x + 5.55f, 14.6f, 1.2f, "wall_stone", 1.7f);
            s.Against($"bridge.steps.{x:0}.low", x + 5.55f, 12.3f, x + 6.45f, 14.6f, 0.6f, "wall_stone", 1.7f);

            // Iron railings down the open side of the flight and a gate across its foot, well over head
            // height: the steps could be jumped up to the deck, where an unseen wall stopped you (third
            // review). What stops you now is something you can see.
            s.Against($"bridge.rail.{x:0}.side", x + 2.4f, 14.6f, x + 7.5f, 14.7f, BridgeRailHeight, "railing", 1f);
            s.Against($"bridge.rail.{x:0}.gate", x + 7.4f, 12.3f, x + 7.5f, 14.6f, BridgeRailHeight, "railing", 1f);
        }

        // The spare magazine nobody asked about: in the dark on the quay, behind the first bridge's steps.
        b.Weapon("drop.quay", s.Yard.At(89f, 13.4f), new Vector3(89f, 0f, 13.4f), "halden_s");

        Vector3 start = new(8f, 0f, 17f);
        b.Pad(StartPad, s.Yard.At(start.X, start.Z), start, -90f);
        b.Pad(HalcyonRig.StartPad, s.Yard.At(start.X, start.Z), start, -90f);
    }
}
