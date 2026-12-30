using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The island as it is seen: the terraces' faces down to the sea, the villa's front with its lights on, the mainland's lamps one way and
// the open sea the other. Then what stands on each terrace, which is also what there is to get behind.
public static partial class Fortress
{
    /// <summary>What goes dark with the power out of doors: every step and terrace but the jetty, and the generators' own house.</summary>
    private static string[] OutsideRooms =>
    [
        Garden, GateCourt, GunCourt, Middle, Generators, Upper, UpperEdge,
        .. ((string[])[SeaSteps, GunSteps, MiddleSteps, WestSteps, EastSteps]).SelectMany(flight => Enumerable.Range(1, StepsToAFlight).Select(step => $"{flight}.{step}")),
    ];

    /// <summary>Everything under the sky. Returns the ids of the villa's lit windows, which go dark with the power.</summary>
    private static string[] FurnishOutside(LevelBuilder b)
    {
        BuildIsland(b);
        FurnishTerraces(b);
        return BuildVillaFront(b);
    }

    private static void BuildIsland(LevelBuilder b)
    {
        int count = 0;
        void Block(string room, float x0, float z0, float x1, float z1, float y0, float y1, string texture, float metres = 3f) =>
            b.Scenery($"island.{++count}", room, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);

        // What the terraces stand on.
        const float foot = SeaY - 1f, clear = 0.02f;
        Block(Landing, 11.7f, 111.7f, 28.3f, 122.3f, foot, JettyY - clear, "sandstone_blocks");
        Block(Garden, -0.3f, GardenNorth, 40.3f, GardenSouth + 0.3f, foot, GardenY - clear, "sandstone_blocks");
        Block(Landing, 10f, 107.4f, 16.98f, 111.98f, foot, JettyY + 1.4f, "rock_wet", 4f);
        Block(Landing, 23.02f, 107.4f, 30f, 111.98f, foot, JettyY + 1.4f, "rock_wet", 4f);
        Block(Garden, 0f, CourtSouth + 0.3f, 31.9f, GardenNorth - 0.02f, foot, CourtY - 0.1f, "lawn");
        Block(Garden, 0f, CourtSouth, 31.9f, CourtSouth + 0.3f, CourtY, CourtTop, "sandstone_blocks");
        Block(Garden, 36.1f, CourtSouth, 40.3f, CourtSouth + 0.3f, GardenY, CourtTop, "sandstone_blocks");
        Block(Middle, -0.3f, MiddleNorth, 40.3f, MiddleSouth, foot, MiddleY - clear, "sandstone_blocks");
        Block(Upper, -0.3f, 0f, 40.3f, UpperSouth, foot, VillaY - clear, "sandstone_blocks");
        for (float x = 1f; x < 31f; x += 3.1f)
        {
            Block(Garden, x, CourtSouth + 1.2f, x + 2.2f, CourtSouth + 2.4f, CourtY - 0.1f, CourtY + 1.1f + (x * 7f % 5f) * 0.14f, "hedge", 1.6f);
        }

        // Rocks about the foot of it, and the generator house from outside.
        foreach ((float x, float z, float size, float up) in ((float, float, float, float)[])[(5f, 110f, 3f, 0.6f), (34f, 111f, 4f, 0.9f), (41f, 104f, 3.4f, 1.1f), (-3f, 101f, 3f, 0.5f), (9f, 116f, 2f, 0.1f), (31.5f, 117.6f, 1.8f, 0f), (-3.4f, 88f, 3f, 0.9f)])
        {
            Block(Landing, x - size / 2f, z - size / 2f, x + size / 2f, z + size / 2f, foot, up, "rock_wet", 3f);
        }

        const float roof = MiddleY + 3.6f;
        Block(Middle, 40.02f, 43.7f, 51.3f, 48.2f, foot, roof, "sandstone_blocks");
        Block(Middle, 40.02f, 49.8f, 51.3f, 54.3f, foot, roof, "sandstone_blocks");
        Block(Middle, 40.02f, 48.2f, 40.28f, 49.8f, MiddleY + 2.32f, roof, "sandstone_blocks");
        Block(Middle, 39.8f, 43.5f, 51.5f, 54.5f, roof, roof + 0.25f, "marble_wall");
        Block(Middle, 47f, 45f, 48f, 46f, roof, roof + 2.4f, "sandstone_blocks");

        // The mainland, from the south-east round to the north; nothing at all the other way.
        void Far(string id, string room, Vector3 min, Vector3 max, string texture, float metres) => b.Scenery($"far.{id}", room, min, max, texture, metres);
        foreach ((string tag, string room) in ((string, string)[])[("landing", Landing), ("garden", Garden), ("middle", Middle), ("upper", Upper)])
        {
            Far($"{tag}.shore", room, new Vector3(180f, SeaY + 0.1f, -120f), new Vector3(180.5f, SeaY + 13f, 190f), "town_far_glow", 13f);


            // Hills behind the town, up in steps and down again, so that nothing stops dead against the sky.
            float[] high = [15f, 19f, 24f, 30f, 27f, 33f, 28f, 22f, 18f, 15f];
            for (int i = 0; i < high.Length; i++)
            {
                Far($"{tag}.hills.{i + 1}", room, new Vector3(196f, SeaY, -150f + i * 34f), new Vector3(197f, SeaY + high[i], -116f + i * 34f), "tunnel_dark", 12f);
            }
        }

        // The boat that brought you, alongside.
        const float x0 = 15.6f, x1 = 24f, z0 = 122.5f, z1 = 125.2f, boards = JettyY - 0.35f, gunwale = JettyY + 0.35f;
        Block(Landing, x0, z0, x1, z1, foot, boards, "boat_hull", 1.15f);
        Block(Landing, x0, z0, x1, z0 + 0.12f, boards, gunwale, "boat_hull", 0.7f);
        Block(Landing, x0, z1 - 0.12f, x1, z1, boards, gunwale, "boat_hull", 0.7f);
        Block(Landing, x0, z0 + 0.12f, x0 + 0.12f, z1 - 0.12f, boards, gunwale, "boat_hull", 0.7f);
        Block(Landing, x1, z0 + 0.4f, x1 + 0.9f, z1 - 0.4f, foot, gunwale, "boat_hull", 1.15f);
        Block(Landing, x1 + 0.9f, z0 + 0.9f, x1 + 1.6f, z1 - 0.9f, foot, gunwale, "boat_hull", 1.15f);
        Block(Landing, x0 + 0.3f, z0 + 0.7f, x0 + 1.2f, z1 - 0.7f, boards, boards + 0.8f, "engine", 0.8f);
        Block(Landing, 19.6f, z0 + 0.5f, 20.6f, z1 - 0.5f, boards, boards + 1.15f, "console", 1.1f);
        Block(Landing, 20.6f, z0 + 0.5f, 20.64f, z1 - 0.5f, boards + 1.15f, boards + 1.7f, "glass", 1f);
    }

    /// <summary>The house over its terrace: two storeys of stucco with marble about the windows, and a square tower at one end.</summary>
    private static string[] BuildVillaFront(LevelBuilder b)
    {
        List<string> litWindows = [];
        int count = 0;
        const float wall = VillaFront - 0.28f, face = VillaFront - 0.02f, top = VillaY + 8f;
        void Stone(float x0, float x1, float y0, float y1, float z0 = wall, float z1 = face, string texture = "stucco", float metres = 3f) =>
            b.Scenery($"front.{++count}", Upper, new Vector3(x0, y0, z0), new Vector3(x1, y1, z1), texture, metres);

        Stone(-0.3f, 40.3f, VillaY + 3f, top);
        Stone(-0.5f, 40.5f, top, top + 0.35f, VillaFront - 1f, VillaFront + 0.35f, "marble_wall");
        Stone(-0.3f, 40.3f, VillaY + 3.7f, VillaY + 3.95f, face, VillaFront + 0.1f, "marble_wall");
        Stone(-0.3f, 40.3f, top + 0.35f, top + 1.15f, VillaFront - 0.3f, VillaFront - 0.2f, "balustrade", 0.8f);

        // The tower, over the west end, and a lamp in the top of it that stays on nobody's account.
        Stone(1.5f, 8.5f, top + 0.35f, top + 7f, VillaFront - 6f, VillaFront - 0.4f);
        Stone(1.1f, 8.9f, top + 7f, top + 7.4f, VillaFront - 6.4f, VillaFront, "marble_wall");
        foreach (float x in (float[])[1.6f, 4.6f, 7.8f])
        {
            Stone(x, x + 0.6f, top + 7.4f, top + 9.6f, VillaFront - 1f, VillaFront - 0.4f, "marble_wall");
        }

        Stone(1.1f, 8.9f, top + 9.6f, top + 10f, VillaFront - 6.4f, VillaFront, "roof_slate", 2f);

        void Window(float x, float y, float high, bool lit)
        {
            Vector3 min = new(x - 0.6f, y, VillaFront + 0.005f), max = new(x + 0.6f, y + high, VillaFront + 0.05f);
            string id = $"front.window.{++count}";
            b.Staged(id, Upper, min, max, "sash_window", high);
            if (lit)
            {
                b.Staged(id + ".lit", Upper, min, max with { Z = max.Z + 0.01f }, "sash_window_glow", high);
                litWindows.Add(id + ".lit");
            }

            Stone(x - 0.75f, x + 0.75f, y - 0.14f, y, VillaFront, VillaFront + 0.18f, "marble_wall");
            Stone(x - 0.8f, x + 0.8f, y + high, y + high + 0.16f, VillaFront, VillaFront + 0.2f, "marble_wall");
        }

        float[] bays = [2.6f, 9.4f, 13.2f, 26.8f, 30.6f, 37.4f];
        for (int i = 0; i < bays.Length; i++)
        {
            Window(bays[i], VillaY + 0.7f, 2f, lit: i != 1);
        }

        float[] above = [2.6f, 6f, 9.4f, 13.2f, 17f, 20f, 23f, 26.8f, 30.6f, 34f, 37.4f];
        for (int i = 0; i < above.Length; i++)
        {
            Window(above[i], VillaY + 4.6f, 2.1f, lit: i % 3 != 1);
        }

        // Pillars either side of the doors, and what they hold up.
        foreach (float x in (float[])[17.6f, 22.4f])
        {
            Stone(x - 0.3f, x + 0.3f, VillaY, VillaY + 3.3f, VillaFront, VillaFront + 0.4f, "marble_wall", 1.6f);
        }

        Stone(17.1f, 22.9f, VillaY + 3.3f, VillaY + 3.75f, VillaFront, VillaFront + 0.55f, "marble_wall");
        Stone(19.4f, 20.6f, VillaY + 3.75f, VillaY + 4.35f, VillaFront, VillaFront + 0.3f, "marble_wall");
        return [.. litWindows];
    }

    private static void FurnishTerraces(LevelBuilder b)
    {
        new RoomFitter(b, Landing).Lantern(13f, 113f, LampLight, 11f).Lantern(27f, 113f, LampLight, 11f).Solid(24f, 118f, 25.4f, 119.2f, 0.9f, "crate_wood").Solid(24.2f, 116.6f, 25f, 117.4f, 0.6f, "crate_wood").Solid(13.4f, 119.4f, 13.8f, 119.8f, 0.6f, "gun_black").Solid(26.4f, 121.2f, 26.8f, 121.6f, 0.6f, "gun_black");

        new RoomFitter(b, Garden).Hedge(3f, 101f, 14f, 102.2f).Hedge(26f, 101f, 29.6f, 102.2f).Hedge(25f, 88f, 29.6f, 89.2f).Hedge(4f, 92.4f, 10f, 93.6f).Hedge(35f, 98.4f, 38f, 99.6f)
            .Cypress(12.5f, 105.8f, 5f).Cypress(27.5f, 105.8f, 5f).Cypress(1.4f, 97f, 4.4f).Cypress(38.8f, 102f, 4.6f).Cypress(30.4f, 87f, 4.2f)
            .Lantern(15.6f, 105.6f, LampLight, 11f).Lantern(24.4f, 105.6f, LampLight, 11f).Lantern(8f, 98.6f, LampLight, 11f).Lantern(37.8f, 87f, LampLight, 11f).Lantern(14.6f, 88.4f, LampLight, 11f)

            // A fountain, dry at this hour.
            .Solid(17.6f, 89.6f, 22.4f, 94.4f, 0.55f, "marble_wall", 1.6f).Show(17.9f, 89.9f, 22.1f, 94.1f, 0.55f, 0.57f, "cave_water", 2f).Solid(19.6f, 91.6f, 20.4f, 92.4f, 2.1f, "marble_wall", 1.2f, 0.55f).Show(19f, 91f, 21f, 93f, 1.5f, 1.66f, "marble_wall", 1.2f)
            .Rug(17f, 95.4f, 23f, 107f, "gravel", 2f).Rug(23f, 95.4f, 36f, 98f, "gravel", 2f).Rug(32f, 86.1f, 36f, 95.4f, "gravel", 2f);

        new RoomFitter(b, GateCourt).Column(32.2f, 77.4f, 5f).Column(36f, 77.4f, 5f).Lantern(39.2f, 80.4f, LampLight, 11f).Lantern(28.8f, 80.4f, LampLight, 11f).Hang(LevelBuilder.East, 76.5f, 2f, 1f, 3f, "ivy", 2f);
        new RoomFitter(b, GunCourt).Column(23.4f, 72.4f, 5f).Column(23.4f, 67.4f, 5f).Column(18.4f, 74.6f, 5f).Column(18.4f, 66.4f, 5f).Column(12.8f, 73.6f, 5f).Column(8.6f, 77f, 5f).Column(8.8f, 69.6f, 5f)
            .Solid(20f, 70.2f, 21.6f, 71f, 1.1f, "marble_dark", 1.2f).Solid(11f, 69f, 11.8f, 70.6f, 1.1f, "marble_dark", 1.2f)
            .Lantern(27f, 78.8f, LampLight, 11f).Lantern(15f, 80.4f, LampLight, 11f).Lantern(3f, 80.2f, LampLight, 11f).Lantern(27f, 65f, LampLight, 11f).Lantern(10.4f, 64.7f, LampLight, 11f);

        new RoomFitter(b, Middle).Solid(17f, 46.6f, 23f, 49.6f, 0.5f, "marble_wall", 1.6f).Show(17.3f, 46.9f, 22.7f, 49.3f, 0.5f, 0.52f, "cave_water", 2f)
            .Hedge(14.4f, 54f, 19f, 55.1f, 1.15f).Hedge(22f, 53f, 26f, 54.1f, 1.15f).Hedge(33f, 46.6f, 35.4f, 47.7f, 1.15f).Hedge(7f, 47f, 11f, 48.1f, 1.15f).Hedge(1.6f, 51f, 3.4f, 55f, 1.15f).Hedge(26f, 41.2f, 30f, 42.2f, 1.15f)
            .Cypress(1.2f, 58f, 3.6f).Cypress(10f, 58f, 3.6f).Cypress(38.8f, 41.2f, 3.6f)
            .Lantern(9f, 56.4f, LampLight, 11f).Lantern(20f, 57.6f, LampLight, 11f).Lantern(38.8f, 46.4f, LampLight, 11f).Lantern(20f, 41f, LampLight, 11f).Lantern(2f, 41.6f, LampLight, 11f);

        new RoomFitter(b, Generators).Solid(43.8f, 46.8f, 48.4f, 48.2f, 1.7f, "engine", 1.7f).Solid(44.4f, 51f, 48.4f, 52.6f, 1.7f, "engine", 1.7f).Show(44.4f, 47.1f, 44.8f, 47.5f, 1.7f, 3.4f, "pipes").Show(45f, 51.4f, 45.4f, 51.8f, 1.7f, 3.4f, "pipes")
            .Solid(50.3f, 44.4f, 51f, 47.6f, 2.1f, "junction_box", 1.6f).Solid(50.3f, 50.4f, 51f, 53.6f, 2.1f, "junction_box", 1.6f).Hang(LevelBuilder.East, 49f, 1.3f, 0.7f, 2f, "metal_panel")
            .Solid(41f, 44.2f, 42.4f, 44.9f, 1.2f, "drum").Hang(LevelBuilder.North, 45.5f, 1f, 1.2f, 2f, "sign_danger").Lamp(WorkLight, 8f, (45.6f, 49.4f), (42f, 46f), (49.6f, 52f));

        new RoomFitter(b, Upper).Hedge(6f, 29f, 10f, 30.1f, 1.15f).Hedge(13.6f, 26.4f, 17f, 27.5f, 1.15f).Hedge(23f, 26.4f, 26.4f, 27.5f, 1.15f).Hedge(30f, 29f, 34f, 30.1f, 1.15f).Cypress(11.6f, 18.8f, 3.8f).Cypress(28.4f, 18.8f, 3.8f).Cypress(1.2f, 33f, 3.8f).Cypress(38.8f, 33f, 3.8f)
            .Lantern(15.6f, 23f, LampLight, 12f).Lantern(24.6f, 23f, LampLight, 12f).Lantern(3f, 26f, LampLight, 11f).Lantern(37f, 26f, LampLight, 11f);
        new RoomFitter(b, UpperEdge).Hedge(17f, 36.6f, 23f, 37.6f, 1.15f);
    }
}
