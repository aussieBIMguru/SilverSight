using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is only looked at and gives the town its outline: the upper floors and roofs of every block, the
// church with its tower, the town going on beyond the edge of the land, the canal's water and the
// tunnels it comes out of and goes into, the boats on it, and the two footbridges, each coming down a
// flight of steps onto the quay.
public static partial class Vienna
{
    /// <summary>The landing on the far bank: how far along the canal it runs, and how far out it comes.</summary>
    private const float LandingWest = 4f, LandingEast = 38f, LandingZ = 7.4f;

    private static void BuildSkyline(Site s)
    {
        LevelBuilder b = s.Builder;
        string anywhere = s.Anywhere;
        // Each block's upper floors are lit by the street beside it, so a front is one colour from the
        // pavement to the eaves and not bright below a line and dark above it.
        string Beside(float x, float z, float reach)
        {
            foreach ((float dx, float dz) in ((float, float)[])[(0f, -reach), (-reach, 0f), (0f, reach), (reach, 0f)])
            {
                if (s.Yard.At(x + dx, z + dz) is { Length: > 0 } street)
                {
                    return street;
                }
            }

            return anywhere;
        }

        foreach ((string id, float x0, float z0, float x1, float z1, string front) in Blocks)
        {
            string lit = Beside((x0 + x1) / 2f, (z0 + z1) / 2f, MathF.Max(x1 - x0, z1 - z0) / 2f + 2f);
            b.Scenery(id + ".upper", lit, new Vector3(x0, WallTop, z0), new Vector3(x1, RoofTop, z1), front, WallTop);
            b.Scenery(id + ".roof", anywhere, new Vector3(x0 - 0.5f, RoofTop, z0 - 0.5f), new Vector3(x1 + 0.5f, RoofTop + 0.3f, z1 + 0.5f), "roof_felt", 3f);
        }

        foreach ((string id, float x, float z, float width, float depth, float yaw, float top, string front) in Turned)
        {
            if (id == "church")
            {
                // The church is hollow now: its upper walls are four slabs round the nave, not one block through it.
                (float sin, float cos) = MathF.SinCos(yaw * MathF.PI / 180f);
                string lit = Beside(x, z, MathF.Max(width, depth) / 2f + 3f);
                const float Thick = 0.25f;
                (string Side, float X, float Z, float HalfX, float HalfZ)[] walls =
                [
                    ("north", 0f, -depth / 2f + Thick / 2f, width / 2f, Thick / 2f), ("south", 0f, depth / 2f - Thick / 2f, width / 2f, Thick / 2f),
                    ("west", -width / 2f + Thick / 2f, 0f, Thick / 2f, depth / 2f), ("east", width / 2f - Thick / 2f, 0f, Thick / 2f, depth / 2f),
                ];
                foreach ((string side, float wx, float wz, float halfX, float halfZ) in walls)
                {
                    Vector3 middle = new(x + wx * cos + wz * sin, 0f, z - wx * sin + wz * cos);
                    b.Scenery($"{id}.upper.{side}", lit, new Vector3(middle.X - halfX, WallTop, middle.Z - halfZ), new Vector3(middle.X + halfX, top, middle.Z + halfZ), front, WallTop, yaw);
                }

                b.Scenery(id + ".roof", anywhere, new Vector3(x - width / 2f - 0.5f, top, z - depth / 2f - 0.5f), new Vector3(x + width / 2f + 0.5f, top + 0.3f, z + depth / 2f + 0.5f), "roof_felt", 3f, yaw);
                continue;
            }

            b.Scenery(id + ".upper", Beside(x, z, MathF.Max(width, depth) / 2f + 3f), new Vector3(x - width / 2f, WallTop, z - depth / 2f), new Vector3(x + width / 2f, top, z + depth / 2f), front, WallTop, yaw);
            b.Scenery(id + ".roof", anywhere, new Vector3(x - width / 2f - 0.5f, top, z - depth / 2f - 0.5f), new Vector3(x + width / 2f + 0.5f, top + 0.3f, z + depth / 2f + 0.5f), "roof_felt", 3f, yaw);
        }

        b.Scenery("safehouse.upper", anywhere, new Vector3(127.7f, WallTop, 88f), new Vector3(142.3f, RoofTop, 100.3f), "facade_town", WallTop);

        // The town goes on past the edge of the land on every side, and over the water: one kind of
        // front to the north and east, the other to the south and west.
        b.Scenery("edge.north", anywhere, new Vector3(-4f, WallTop, -6f), new Vector3(LandX + 4f, RoofTop + 1f, 0f), "facade_town", WallTop);
        b.Scenery("edge.south", anywhere, new Vector3(-4f, WallTop, LandZ), new Vector3(LandX + 4f, RoofTop, LandZ + 6f), "tenement", WallTop);
        b.Scenery("edge.west", anywhere, new Vector3(-6f, WallTop, 0f), new Vector3(0f, RoofTop, LandZ), "tenement", WallTop);
        b.Scenery("edge.east", anywhere, new Vector3(LandX, WallTop, 0f), new Vector3(LandX + 6f, RoofTop, LandZ), "facade_town", WallTop);

        // The canal: water from a pavement's width off the far wall to the rail, a hand below the quay,
        // coming out of a dark arch at one end and going into one at the other.
        // Opposite the contact the far bank comes out in a landing, with a lamp on it: from the pavement behind it the man across
        // the water was a few dark pixels, and nobody would have seen a hat (Gavin, 31 Dec 2026).
        b.Scenery("canal.water.west", anywhere, new Vector3(0f, 0.02f, 3f), new Vector3(LandingWest, 0.05f, RailZ - 0.2f), "sea", 6f);
        b.Scenery("canal.water.landing", anywhere, new Vector3(LandingWest, 0.02f, LandingZ), new Vector3(LandingEast, 0.05f, RailZ - 0.2f), "sea", 6f);
        b.Scenery("canal.water", anywhere, new Vector3(LandingEast, 0.02f, 3f), new Vector3(LandX, 0.05f, RailZ - 0.2f), "sea", 6f);
        string landing = s.Yard.At(StrangerMark.X, StrangerMark.Z);
        b.Scenery("landing.kerb", landing, new Vector3(LandingWest, 0f, LandingZ - 0.3f), new Vector3(LandingEast, 0.14f, LandingZ), "wall_stone", 1.5f);
        const float PostX = 29.4f, PostZ = 5.4f;
        b.Lamp("landing.lamp", landing, new Vector3(PostX, 3.4f, PostZ), GasLamp, 8f);
        b.Scenery("landing.post", landing, new Vector3(PostX - 0.05f, 0f, PostZ - 0.05f), new Vector3(PostX + 0.05f, 2.6f, PostZ + 0.05f), "hull_rust");
        b.Scenery("landing.neck", s.Yard.At(150f, 117f), new Vector3(PostX - 0.025f, 2.6f, PostZ - 0.025f), new Vector3(PostX + 0.025f, 3.45f, PostZ + 0.025f), "gun_black");
        b.Scenery("landing.lantern", landing, new Vector3(PostX - 0.18f, 3.45f, PostZ - 0.18f), new Vector3(PostX + 0.18f, 3.65f, PostZ + 0.18f), "hull_rust");
        b.Scenery("canal.arch.west", anywhere, new Vector3(0f, 0.05f, 3.4f), new Vector3(0.12f, 2.8f, RailZ - 0.6f), "gun_black", 2f);
        b.Scenery("canal.arch.east", anywhere, new Vector3(LandX - 0.12f, 0.05f, 3.4f), new Vector3(LandX, 2.8f, RailZ - 0.6f), "gun_black", 2f);

        // Boats: four tied up along the far bank, three on this side under the rail.
        (float X, float Z, float Yaw)[] boats = [(52f, 4f, 2f), (40f, 4f, -3f), (92f, 4f, 2f), (136f, 4f, -2f), (62f, 9.2f, 1f), (100f, 9.2f, -1f), (126f, 9.2f, 2f)];
        for (int i = 0; i < boats.Length; i++)
        {
            (float x, float z, float yaw) = boats[i];
            b.Scenery($"boat.{i + 1}.hull", anywhere, new Vector3(x, 0.04f, z), new Vector3(x + 9f, 0.8f, z + 2.4f), "wood_dark", 1.6f, yaw);
            b.Scenery($"boat.{i + 1}.cabin", anywhere, new Vector3(x + 2f, 0.8f, z + 0.3f), new Vector3(x + 5.5f, 1.9f, z + 2.1f), "timber_wall", 1.6f, yaw);
            b.Scenery($"boat.{i + 1}.cover", anywhere, new Vector3(x + 5.8f, 0.8f, z + 0.3f), new Vector3(x + 8.6f, 1.1f, z + 2.1f), "cloth_grey", 1.2f, yaw);
        }

        // The footbridges. Each crosses from the far bank's houses, stands on two piers at the rail, and
        // comes down a flight of steps eastward along the quay. Their foot is chained off: this is not
        // a way across, and the man with the rifle is on the other side of it.
        foreach ((string id, float x) in new[] { ("west", BridgeX[0]), ("east", BridgeX[1]) })
        {
            const float Deck = 3.3f, Width = 2.4f, Landing = 14.6f;
            b.Scenery($"bridge.{id}.deck", anywhere, new Vector3(x, Deck, 0f), new Vector3(x + Width, Deck + 0.3f, Landing), "wall_stone", 3f);
            b.Scenery($"bridge.{id}.rail.w", anywhere, new Vector3(x, Deck + 0.3f, 0f), new Vector3(x + 0.1f, Deck + 1.3f, Landing), "railing", 1f);
            b.Scenery($"bridge.{id}.rail.e", anywhere, new Vector3(x + Width - 0.1f, Deck + 0.3f, 0f), new Vector3(x + Width, Deck + 1.3f, RailZ + 0.2f), "railing", 1f);
            b.Scenery($"bridge.{id}.rail.s", anywhere, new Vector3(x, Deck + 0.3f, Landing - 0.1f), new Vector3(x + Width, Deck + 1.3f, Landing), "railing", 1f);
            b.Scenery($"bridge.{id}.door", anywhere, new Vector3(x + 0.5f, Deck + 0.3f, -0.02f), new Vector3(x + 1.9f, Deck + 2.6f, 0.06f), "gun_black", 2f);

            // Eleven steps down to the east, each a slab on the one below, with a wall under them.
            for (int step = 0; step < 11; step++)
            {
                float top = Deck - step * 0.3f, from = x + Width + step * 0.45f;
                b.Scenery($"bridge.{id}.step.{step + 1}", anywhere, new Vector3(from, 0f, RailZ + 0.3f), new Vector3(from + 0.45f, top, Landing), "wall_stone", 3f);
            }

            b.Scenery($"bridge.{id}.chain", anywhere, new Vector3(x + Width + 4.95f, 0.75f, RailZ + 0.3f), new Vector3(x + Width + 5f, 0.85f, Landing), "hazard_stripes", 0.6f);
        }
    }
}
