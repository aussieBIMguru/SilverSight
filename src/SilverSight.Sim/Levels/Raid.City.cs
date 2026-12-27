using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is seen from the windows and the roof: a denser and much taller city than TOWER's, seen from half
// way up it. Only looked at.
public static partial class Raid
{
    private static void BuildCity(LevelBuilder b)
    {
        // The podium's own roof, seen from above.
        b.Scenery("city.podium", RoofMain, new Vector3(-RampOut, PodiumY - 0.4f, Depth + 0.4f), new Vector3(Width + RampOut, PodiumY, PodiumZ1), "roof_felt", 6f);

        // Every other lot has something on it that goes past the thirteenth floor, so that there are walls of lit windows on a level with you.
        (float X, float Z, float W, float D, float H, string Skin)[] lots =
        [
            (-22f, 58f, 18f, 16f, 62f, "tower_lit"), (0f, 62f, 16f, 18f, 88f, "tower_lit"), (20f, 58f, 22f, 14f, 44f, "tower_lit"), (46f, 60f, 16f, 18f, 104f, "tower_lit"),
            (-30f, 86f, 20f, 18f, 118f, "tower_night"), (-4f, 92f, 18f, 18f, 58f, "tower_night"), (18f, 88f, 18f, 18f, 132f, "tower_night"), (44f, 92f, 20f, 18f, 74f, "tower_night"),
            (-40f, 30f, 16f, 20f, 92f, "tower_lit"), (-44f, 4f, 18f, 20f, 48f, "tower_lit"), (-42f, -24f, 18f, 20f, 76f, "tower_lit"), (-70f, 40f, 18f, 24f, 66f, "tower_night"),
            (-72f, 6f, 20f, 22f, 126f, "tower_night"), (-68f, -30f, 18f, 22f, 60f, "tower_night"), (74f, 34f, 18f, 18f, 70f, "tower_lit"), (76f, 6f, 16f, 20f, 112f, "tower_lit"),
            (74f, -22f, 20f, 18f, 54f, "tower_lit"), (102f, 24f, 18f, 24f, 136f, "tower_night"), (104f, -10f, 20f, 22f, 82f, "tower_night"), (-12f, -44f, 20f, 16f, 66f, "tower_lit"),
            (14f, -48f, 18f, 18f, 98f, "tower_lit"), (40f, -42f, 18f, 16f, 40f, "tower_lit"), (0f, -80f, 22f, 18f, 120f, "tower_night"), (30f, -78f, 20f, 18f, 72f, "tower_night"),
        ];
        for (int i = 0; i < lots.Length; i++)
        {
            (float x, float z, float w, float d, float h, string skin) = lots[i];
            b.Scenery($"city.{i + 1}", RoofMain, new Vector3(x, -0.3f, z), new Vector3(x + w, h, z + d), skin, skin == "tower_lit" ? 24f : 12f);
        }
    }
}
