using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is seen from the windows and the roof: a denser and much taller city than TOWER's, seen from half
// way up it. Only looked at.
public static partial class Raid
{
    /// <summary>The street the jump comes down over, on the east side.</summary>
    public const string Avenue = "avenue";

    /// <summary>What the parachute's pieces are called, and where they were built round.</summary>
    public const string CanopyPrefix = "canopy.";

    /// <inheritdoc cref="CanopyPrefix"/>
    public static readonly Vector3 CanopyAt = new(60f, 20f, -20f);

    private const float AvenueX0 = 47f, AvenueX1 = 73f, AvenueZ0 = -100f;

    /// <summary>
    /// The avenue under the edge of the roof: a road between two rows of lamps, with its traffic, and the
    /// parachute itself, which is folded away in the sim until it opens (<see cref="JumpDef"/>).
    /// </summary>
    private static void BuildAvenue(LevelBuilder b)
    {
        b.Box(Avenue, AvenueX0, AvenueZ0, AvenueX1, Depth, 0f, 0f, Tarmac, room => Open(room) with { LightCell = 3f, TextureMetres = 6f });
        b.Link(Air, Avenue);
        int count = 0;
        for (float z = 14f; z > AvenueZ0; z -= 18f)
        {
            foreach (float x in (float[])[51f, 69f])
            {
                float arm = x < 60f ? 1f : -1f;
                string id = $"avenue.lamp.{++count}";
                b.Scenery(id + ".post", Avenue, new Vector3(x - 0.08f, 0f, z - 0.08f), new Vector3(x + 0.08f, 8f, z + 0.08f), "gun_black", 1f);
                b.Scenery(id + ".head", Avenue, new Vector3(x + arm - 1f, 8f, z - 0.25f), new Vector3(x + arm + 1f, 8.25f, z + 0.25f), "lamp_glow", 1f);
                b.BareLamp(id, Avenue, new Vector3(x + arm, 7.2f, z), Sodium * 2.4f, 16f);
            }
        }

        // Traffic, standing at its lights: northbound shows its tail lamps, southbound its headlamps.
        foreach ((float x, float z, bool north) in ((float, float, bool)[])[(63f, 2f, true), (63f, -13f, true), (66f, -21f, true), (63f, -44f, true), (66f, -58f, true), (57f, -6f, false), (54f, -30f, false), (57f, -37f, false), (54f, -66f, false)])
        {
            string id = $"avenue.car.{++count}";
            string lamps = north ? "tail_glow" : "lamp_white_glow";
            b.Scenery(id + ".under", Avenue, new Vector3(x - 0.8f, 0f, z - 1.7f), new Vector3(x + 0.8f, 0.3f, z + 1.7f), "gun_black", 1f);
            b.Scenery(id, Avenue, new Vector3(x - 0.9f, 0.3f, z - 2.1f), new Vector3(x + 0.9f, 0.95f, z + 2.1f), "car_paint", 2f);
            b.Scenery(id + ".cabin", Avenue, new Vector3(x - 0.75f, 0.95f, z - 1f), new Vector3(x + 0.75f, 1.45f, z + 1.1f), "car_glass", 2f);
            foreach (float side in (float[])[-0.62f, 0.62f])
            {
                b.Scenery($"{id}.light{(side < 0f ? 1 : 2)}", Avenue, new Vector3(x + side - 0.18f, 0.6f, z + 2.1f), new Vector3(x + side + 0.18f, 0.8f, z + 2.16f), lamps, 1f);
            }
        }

        // The parachute: a round one, so that it is right whichever way it faces, and its lines.
        Vector3 at = CanopyAt;
        void Panel(string name, float half, float y0, float y1, float yaw, string texture) =>
            b.Scenery(CanopyPrefix + name, Avenue, new Vector3(at.X - half, at.Y + y0, at.Z - half), new Vector3(at.X + half, at.Y + y1, at.Z + half), texture, 1.5f, yaw);
        Panel("skirt.1", 2.5f, 6f, 6.5f, 0.5f, "cloth_white");
        Panel("skirt.2", 2.5f, 6.02f, 6.52f, 45f, "cloth_orange");
        Panel("crown.1", 1.8f, 5.96f, 7f, 22.5f, "cloth_white");
        Panel("crown.2", 0.8f, 5.92f, 7.3f, 0.5f, "cloth_orange");
        int line = 0;
        foreach ((float x, float z) in ((float, float)[])[(-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f), (0f, -1.4f), (0f, 1.4f), (-1.4f, 0f), (1.4f, 0f)])
        {
            // Boxes stand upright, so each line is three lengths of it, further out as it goes up.
            for (int part = 0; part < 3; part++)
            {
                float outward = 0.35f + 0.55f * part, y = 1.9f + 1.4f * part;
                Vector3 foot = new(at.X + x * outward, at.Y + y, at.Z + z * outward);
                b.Scenery($"{CanopyPrefix}line.{++line}", Avenue, foot - new Vector3(0.007f, 0f, 0.007f), foot + new Vector3(0.007f, 1.4f, 0.007f), "cloth_white", 1f, 0.5f);
            }
        }
    }

    private static void BuildCity(LevelBuilder b)
    {
        // The podium's own roof, seen from above, down to the dock's ceiling.
        b.Scenery("city.podium", RoofMain, new Vector3(-RampOut, 5f, Depth + 0.4f), new Vector3(Width + RampOut, PodiumY, PodiumZ1), "roof_felt", 6f);

        // Every other lot has something on it that goes past the thirteenth floor, so that there are walls of lit windows on a level with you.
        (float X, float Z, float W, float D, float H, string Skin)[] lots =
        [
            (-22f, 58f, 18f, 16f, 62f, "tower_lit"), (0f, 62f, 16f, 18f, 88f, "tower_lit"), (20f, 58f, 22f, 14f, 44f, "tower_lit"), (46f, 60f, 16f, 18f, 104f, "tower_lit"),
            (-30f, 86f, 20f, 18f, 118f, "tower_night"), (-4f, 92f, 18f, 18f, 58f, "tower_night"), (18f, 88f, 18f, 18f, 132f, "tower_night"), (44f, 92f, 20f, 18f, 74f, "tower_night"),
            (-40f, 30f, 16f, 20f, 92f, "tower_lit"), (-44f, 4f, 18f, 20f, 48f, "tower_lit"), (-42f, -24f, 18f, 20f, 76f, "tower_lit"), (-70f, 40f, 18f, 24f, 66f, "tower_night"),
            (-72f, 6f, 20f, 22f, 126f, "tower_night"), (-68f, -30f, 18f, 22f, 60f, "tower_night"), (74f, 34f, 18f, 18f, 70f, "tower_lit"), (76f, 6f, 16f, 20f, 112f, "tower_lit"),
            (74f, -22f, 20f, 18f, 54f, "tower_lit"), (102f, 24f, 18f, 24f, 136f, "tower_night"), (104f, -10f, 20f, 22f, 82f, "tower_night"), (-12f, -44f, 20f, 16f, 66f, "tower_lit"),
            (12f, -48f, 18f, 18f, 98f, "tower_lit"), (31f, -42f, 15f, 16f, 40f, "tower_lit"), (0f, -80f, 22f, 18f, 120f, "tower_night"), (28f, -78f, 18f, 18f, 72f, "tower_night"),

            // Down the avenue, on both sides and across the end of it: what the jump comes down between.
            (28f, -112f, 18f, 24f, 56f, "tower_lit"), (75f, -60f, 18f, 26f, 90f, "tower_night"), (75f, -96f, 18f, 26f, 48f, "tower_lit"), (50f, -160f, 20f, 18f, 110f, "tower_lit"),
        ];
        for (int i = 0; i < lots.Length; i++)
        {
            (float x, float z, float w, float d, float h, string skin) = lots[i];
            b.Scenery($"city.{i + 1}", RoofMain, new Vector3(x, -0.3f, z), new Vector3(x + w, h, z + d), skin, skin == "tower_lit" ? 24f : 12f);
        }
    }
}
