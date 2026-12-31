using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The loud half (R29's review: "the loud half has nothing to hide behind and no room to fight in"). The
// trading floor is one hall of dealing desks between pillars and price boards, with a raised gallery
// along its back; the lobby is a marble hall two storeys high behind a glass front; and the street
// has a pavement, lamps, parked cars and the vans the armed response came in.
public static partial class Tower
{
    /// <summary>The pillars of the trading hall, in plan: each is cover for someone standing.</summary>
    public static IReadOnlyList<Vector2> HallPillars { get; } =
    [
        new(15f, 5f), new(21.5f, 5f), new(28f, 5f), new(34f, 5f), new(15f, 12.5f), new(21.5f, 12.5f), new(28f, 12.5f), new(34f, 12.5f),
    ];

    /// <summary>The standing price boards on the trading floor, as west, front, east, back: tall, and thick enough to stop a bullet.</summary>
    public static IReadOnlyList<(float X0, float Z0, float X1, float Z1)> PriceBoards { get; } =
    [
        (17f, 11f, 20f, 11.3f), (23f, 4f, 26f, 4.3f), (29.5f, 11f, 32.5f, 11.3f), (12f, 3.6f, 15f, 3.9f),
    ];

    /// <summary>How tall a price board and a pillar's worth of cover is, in metres: over a standing man's head.</summary>
    public const float StandingCover = 2.3f;

    /// <summary>The trading floor: the lift lobby, the hall, the gallery along its back, the east lobby.</summary>
    private static void FurnishTrading(LevelBuilder b, Storeyed s)
    {
        float y = s.Y;
        string hall = Room(Trading, "b"), gallery = Room(Trading, "b.gallery");

        // The lift lobby.
        s.Thing("a", "bench", 4.2f, 5f, 4.9f, 8f, 0.5f, "wood_polished", 1.4f);
        s.Planter("a", "palm", 9f, 1.1f);
        s.Show("a", "board", AX0, 9f, AX0 + 0.05f, 12.6f, 1.1f, 2.5f, "ticker_board", 1.6f);
        s.Lift();
        s.Light("a", "lamp", 7f, 6f, OfficeLamp, 9f);

        // The hall: pillars, four rows of dealing desks, price boards standing among them.
        for (int i = 0; i < HallPillars.Count; i++)
        {
            s.Pillar("b", $"pillar.{i + 1}", HallPillars[i].X, HallPillars[i].Y, Ceiling, "marble_wall");
        }

        float[] rows = [1.8f, 7.6f, 9.2f, 14.6f];
        for (int row = 0; row < rows.Length; row++)
        {
            for (int i = 0; i < 6; i++)
            {
                // The chief dealer's glass box stands where the back row's fourth desk would.
                if (row == 3 && i == 3)
                {
                    continue;
                }

                s.Desk("b", $"desk.{row + 1}.{i + 1}", 12f + i * 4.2f, rows[row], 2.4f);
            }
        }

        for (int i = 0; i < PriceBoards.Count; i++)
        {
            (float x0, float z0, float x1, float z1) = PriceBoards[i];
            s.Thing("b", $"board.{i + 1}", x0, z0, x1, z1, StandingCover, "ticker_board", 1.6f);
        }

        s.Show("b", "wallboard.w", 10.17f, 1.6f, 10.22f, 8.6f, 1.1f, 2.7f, "ticker_board", 1.6f);
        s.Show("b", "wallboard.e", 37.78f, 6f, 37.83f, 16f, 1.1f, 2.7f, "ticker_board", 1.6f);
        s.Thing("b", "cabinets.e", 36.9f, 7f, 37.7f, 12f, 1.5f, "filing_cabinet", 1.5f);
        s.Thing("b", "cabinets.w", 10.3f, 12.4f, 11f, 16.4f, 1.5f, "filing_cabinet", 1.5f);
        s.Thing("b", "copier", 36.6f, 14f, 37.6f, 15.2f, 1.2f, "metal_panel", 1f);

        // The chief dealer's box: glass on three sides. It goes with the first burst.
        b.Glass("f1.b.glass.1", hall, new Vector3(23.4f, y, 13.4f), new Vector3(23.46f, y + 2.2f, 16.4f));
        b.Glass("f1.b.glass.2", hall, new Vector3(27.4f, y, 13.4f), new Vector3(27.46f, y + 2.2f, 16.4f));
        b.Glass("f1.b.glass.3", hall, new Vector3(23.46f, y, 13.4f), new Vector3(27.4f, y + 2.2f, 13.46f));
        s.Desk("b", "chief", 24.4f, 14.6f, 2.2f);

        (float X, float Z)[] hallLamps = [(15.5f, 3f), (24.5f, 3f), (33f, 3f), (15.5f, 9.6f), (24.5f, 9.6f), (33f, 9.6f), (18f, 15.6f), (31f, 15.6f)];
        for (int i = 0; i < hallLamps.Length; i++)
        {
            s.Light("b", $"lamp.{i + 1}", hallLamps[i].X, hallLamps[i].Z, OfficeLamp, 9f);
        }

        // The gallery: a low wall along its edge in three lengths, analysts' desks, the machine racks at its ends.
        float up = y + GalleryRise;
        foreach ((string name, float x0, float x1) in new[] { ("w", 13.3f, 18.4f), ("m", 20.6f, 27.4f), ("e", 29.6f, 34.7f) })
        {
            b.Prop($"{gallery}.wall.{name}", gallery, new Vector3(x0, up, GalleryZ0 + 0.05f), new Vector3(x1, up + 1.05f, GalleryZ0 + 0.3f), "marble_wall", 1.4f);
        }

        for (int i = 0; i < 4; i++)
        {
            float x = 15.4f + i * 4.6f;
            b.Prop($"{gallery}.desk.{i + 1}", gallery, new Vector3(x, up, 20.6f), new Vector3(x + 2.2f, up + 0.78f, 21.4f), "wood_dark", 1.2f);
            b.Scenery($"{gallery}.desk.{i + 1}.on", gallery, new Vector3(x + 0.6f, up + 0.78f, 20.8f), new Vector3(x + 1.6f, up + 1.2f, 21.2f), "monitors", 0.6f);
        }

        b.Prop($"{gallery}.rack.w", gallery, new Vector3(10.3f, up, 20.8f), new Vector3(12.4f, up + 2f, 21.8f), "console", 1.4f);
        b.Prop($"{gallery}.rack.e", gallery, new Vector3(35.6f, up, 20.8f), new Vector3(37.7f, up + 2f, 21.8f), "console", 1.4f);
        b.Change(gallery, def => def with { Hum = 0.5f });
        for (int i = 0; i < 3; i++)
        {
            b.Lamp($"{gallery}.lamp.{i + 1}", gallery, new Vector3(14f + i * 10f, y + Ceiling - 0.15f, 20.4f), new Vector3(0.6f, 0.8f, 0.95f), 7f);
        }

        // The east lobby.
        s.Thing("c", "cooler", 41.4f, 6f, 42f, 6.6f, 1.3f, "metal_panel", 1f);
        s.Thing("c", "bench", 41.2f, 8f, 41.9f, 11.6f, 0.5f, "wood_polished", 1.4f);
        s.Planter("c", "palm", 39f, 12.8f);
        s.Light("c", "lamp", 40.2f, 6f, OfficeLamp, 8f);
    }

    /// <summary>The pillars of the lobby's hall, in plan.</summary>
    public static IReadOnlyList<Vector2> LobbyPillars { get; } =
    [
        new(15.5f, 5f), new(21f, 5f), new(36f, 5f), new(41.5f, 5f), new(15.5f, 14f), new(21.5f, 14f), new(34.5f, 14f), new(40.5f, 14f),
    ];

    /// <summary>The lobby: the lift hall, the great hall with its desk, pillars and planters, the night desk's office.</summary>
    private static void FurnishLobby(LevelBuilder b, Storeyed s)
    {
        string hall = Room(Lobby, "b");

        // The lift hall.
        s.Show("a", "directory", AX0, 5f, AX0 + 0.05f, 9f, 1f, 2.5f, "key_board", 1.6f);
        s.Thing("a", "bench", 6f, 0.4f, 9.6f, 1.1f, 0.5f, "wood_polished", 1.4f);
        s.Planter("a", "palm.1", 11f, 1.2f);
        s.Planter("a", "palm.2", 11f, 12.8f);
        s.Lift();
        s.Light("a", "lamp", 7.8f, 6.6f, OfficeLamp, 10f);

        // The great hall.
        for (int i = 0; i < LobbyPillars.Count; i++)
        {
            s.Pillar("b", $"pillar.{i + 1}", LobbyPillars[i].X, LobbyPillars[i].Y, LobbyCeiling, "marble_wall", 0.55f);
        }

        s.Thing("b", "reception", 25f, 15f, 32f, 16.2f, 1.15f, "marble_wall", 1.6f);
        s.Thing("b", "reception.w", 25f, 16.2f, 25.5f, 18.4f, 1.15f, "marble_wall", 1.6f);
        s.Thing("b", "reception.e", 31.5f, 16.2f, 32f, 18.4f, 1.15f, "marble_wall", 1.6f);
        s.Show("b", "reception.screens", 27f, 15.4f, 30f, 15.9f, 1.15f, 1.5f, "monitors", 1f);
        s.Show("b", "name", 23.5f, Depth - 0.06f, 33.5f, Depth - 0.01f, 3.2f, 4.4f, "brass", 2f);
        s.Show("b", "art.w", 14f, Depth - 0.06f, 20f, Depth - 0.01f, 1.4f, 4.6f, "painting_landscape", 4f);
        s.Show("b", "art.e", 37f, Depth - 0.06f, 43f, Depth - 0.01f, 1.4f, 4.6f, "painting_still", 4f);
        s.Show("b", "runner", 23f, 1f, 34f, 14.6f, 0f, 0.02f, "carpet_red", 3f);
        foreach ((string name, float x, float z) in new[]
        {
            ("1", 19f, 1.3f), ("2", 38.4f, 1.3f), ("3", 44.8f, 1.3f), ("4", 44.8f, 10f), ("5", 44.8f, 20.6f), ("6", 18f, 20.6f), ("7", 36f, 20.6f), ("8", 13.2f, 12f),
        })
        {
            s.Planter("b", $"palm.{name}", x, z);
        }

        s.Thing("b", "bench.w", 16.4f, 9.2f, 20f, 10f, 0.5f, "wood_polished", 1.4f);
        s.Thing("b", "bench.e", 37f, 9.2f, 40.6f, 10f, 0.5f, "wood_polished", 1.4f);
        s.Thing("b", "barrier", 13.4f, 1.6f, 13.8f, 4.6f, 1.15f, "marble_wall", 1.6f);

        // The revolving door between the two that slide: glass leaves in a brass drum, locked for the night.
        b.Glass("f0.b.drum.1", hall, new Vector3(27.6f, 0f, 1.17f), new Vector3(29.4f, 2.3f, 1.23f));
        b.Glass("f0.b.drum.2", hall, new Vector3(28.47f, 0f, 0.3f), new Vector3(28.53f, 2.3f, 2.1f));
        s.Show("b", "drum.top", 27.5f, 0.2f, 29.5f, 2.2f, 2.3f, 2.5f, "brass", 1f);
        s.Show("b", "exit.1", 24.25f, 0.02f, 24.95f, 0.06f, 2.6f, 2.95f, "sign_exit", 0.7f);
        s.Show("b", "exit.2", 32.05f, 0.02f, 32.75f, 0.06f, 2.6f, 2.95f, "sign_exit", 0.7f);

        (float X, float Z)[] lobbyLamps = [(19f, 6f), (29f, 6f), (39.5f, 6f), (19f, 16.5f), (29f, 12f), (39.5f, 16.5f)];
        for (int i = 0; i < lobbyLamps.Length; i++)
        {
            s.Light("b", $"lamp.{i + 1}", lobbyLamps[i].X, lobbyLamps[i].Z, OfficeLamp * 1.1f, 13f);
        }

        s.DeskLight("b", "desk.lamp.1", 26f, 15.6f);
        s.DeskLight("b", "desk.lamp.2", 31f, 15.6f);

        // The night desk's office, behind the lifts.
        s.Thing("a.post", "desk", 5f, 18.4f, 8.6f, 19.3f, 1.05f, "wood_dark", 1.4f);
        s.Show("a.post", "screens", 5.4f, 18.6f, 8.2f, 19.1f, 1.05f, 1.5f, "monitors", 1f);
        s.Thing("a.post", "sorting", 4.2f, 21.3f, 9f, 21.9f, 1.3f, "mailboxes", 1.3f);
        s.Light("a.post", "lamp", 7.8f, 19f, OfficeLamp * 0.8f, 7f);
    }

    /// <summary>A parked car, nose along the street: a body, a cabin, and its wheels. Solid, and cover.</summary>
    private static void Car(LevelBuilder b, string id, float x, float z, float length = 4.3f, float height = 1.45f, string paint = "car_paint")
    {
        const float Wide = 1.75f;
        float cabin = length > 4.6f ? length - 1.4f : length * 0.5f;
        b.Prop(id, Street, new Vector3(x, 0.28f, z), new Vector3(x + length, height > 1.6f ? height : 0.95f, z + Wide), paint, 1.6f);
        if (height <= 1.6f)
        {
            b.Prop(id + ".cabin", Street, new Vector3(x + length * 0.28f, 0.95f, z + 0.12f), new Vector3(x + length * 0.28f + cabin, height, z + Wide - 0.12f), "window_dark", 1.2f);
        }
        else
        {
            b.Scenery(id + ".screen", Street, new Vector3(x + length - 0.03f, 1.2f, z + 0.15f), new Vector3(x + length + 0.02f, height - 0.2f, z + Wide - 0.15f), "window_dark", 1.2f);
        }

        foreach ((string wheel, float wx) in new[] { ("f", x + length - 1.1f), ("r", x + 0.5f) })
        {
            b.Scenery($"{id}.wheel.{wheel}.1", Street, new Vector3(wx, 0f, z - 0.03f), new Vector3(wx + 0.62f, 0.62f, z + 0.2f), "tyre", 0.62f);
            b.Scenery($"{id}.wheel.{wheel}.2", Street, new Vector3(wx, 0f, z + Wide - 0.2f), new Vector3(wx + 0.62f, 0.62f, z + Wide + 0.03f), "tyre", 0.62f);
        }
    }

    /// <summary>The street: a pavement under a canopy, lamps on posts, parked cars, two vans, the shops opposite.</summary>
    private static void FurnishStreet(LevelBuilder b)
    {
        // The pavement and the kerb, the line down the road, the shop windows across it.
        b.Scenery("street.pavement", Street, new Vector3(-10f, 0f, -4.6f), new Vector3(Width + 10f, 0.05f, -Wall), "floor_tiles", 1.5f);
        b.Scenery("street.kerb", Street, new Vector3(-10f, 0f, -4.8f), new Vector3(Width + 10f, 0.12f, -4.6f), "concrete_wall", 1.5f);
        b.Scenery("street.far.pavement", Street, new Vector3(-10f, 0f, -18f), new Vector3(Width + 10f, 0.05f, -15.6f), "floor_tiles", 1.5f);
        for (int i = 0; i < 9; i++)
        {
            b.Scenery($"street.line.{i + 1}", Street, new Vector3(-8f + i * 7.4f, 0f, -10.3f), new Vector3(-5f + i * 7.4f, 0.02f, -10.1f), "cloth_white", 1f);
        }

        b.Scenery("street.shops", Street, new Vector3(-10f, 0.4f, -17.98f), new Vector3(Width + 10f, 3.4f, -17.93f), "window_lit", 3f);

        // The entrance: a canopy on two posts, the firm's name over the doors, lamps under it.
        b.Scenery("street.canopy", Street, new Vector3(22.4f, 3.3f, -3.4f), new Vector3(34.6f, 3.55f, -Wall), "metal_panel", 1.6f);
        b.Prop("street.canopy.post.w", Street, new Vector3(22.5f, 0f, -3.4f), new Vector3(22.75f, 3.3f, -3.15f), "brass", 1f);
        b.Prop("street.canopy.post.e", Street, new Vector3(34.25f, 0f, -3.4f), new Vector3(34.5f, 3.3f, -3.15f), "brass", 1f);
        b.Scenery("street.name", Street, new Vector3(24f, 3.7f, -Wall - 0.08f), new Vector3(33f, 4.6f, -Wall - 0.02f), "brass", 2f);
        b.Lamp("street.canopy.lamp.w", Street, new Vector3(25.4f, 3.1f, -1.8f), DeskLamp, 8f, breakable: false);
        b.Lamp("street.canopy.lamp.e", Street, new Vector3(31.6f, 3.1f, -1.8f), DeskLamp, 8f, breakable: false);

        // Street lamps: a post, an arm, a lamp.
        float[] posts = [-4f, 12f, 40f, 52f];
        for (int i = 0; i < posts.Length; i++)
        {
            float x = posts[i];
            b.Prop($"street.post.{i + 1}", Street, new Vector3(x - 0.1f, 0f, -4.5f), new Vector3(x + 0.1f, 5.4f, -4.3f), "metal_panel", 1f);
            b.Scenery($"street.post.{i + 1}.arm", Street, new Vector3(x - 0.06f, 5.3f, -6.2f), new Vector3(x + 0.06f, 5.42f, -4.3f), "metal_panel", 1f);
            b.Scenery($"street.post.{i + 1}.head", Street, new Vector3(x - 0.2f, 5.1f, -6.5f), new Vector3(x + 0.2f, 5.3f, -5.9f), "lamp_glow", 0.5f);
            b.Lamp($"street.lamp.{i + 1}", Street, new Vector3(x, 5f, -6.2f), new Vector3(1f, 0.8f, 0.5f), 15f);
        }

        // Parked along the kerb, and across the road; and the two vans they came in, drawn up in the road.
        Car(b, "street.car.1", 3f, -6.7f);
        Car(b, "street.car.2", 14.5f, -6.7f);
        Car(b, "street.car.3", 43f, -6.7f);
        Car(b, "street.car.4", 8f, -15.4f);
        Car(b, "street.car.5", 30f, -15.4f);
        Car(b, "street.van.1", 20f, -10f, 5.4f, 2.2f, "metal_panel");
        Car(b, "street.van.2", 33.5f, -9.4f, 5.4f, 2.2f, "metal_panel");
    }
}
