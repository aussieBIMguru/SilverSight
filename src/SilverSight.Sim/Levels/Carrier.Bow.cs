using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The opening climb, the room the chain comes in to, and the engine room behind it with its catwalk.
public static partial class Carrier
{
    /// <summary>The chain that is climbed, and the searchlight that crosses it.</summary>
    public const string Chain = "chain.climb", Searchlight = "bow.searchlight";

    /// <summary>Seconds the light takes over one sweep there and back, and how wide it swings, in degrees: the gap between is the time there is to get past. First guesses.</summary>
    public const float SearchlightSeconds = 16f, SearchlightSwings = 78f;

    /// <summary>How fast the chain is climbed, as a share of a ladder: hand over hand, and wet. At a ladder's speed the whole climb was six seconds. A first guess.</summary>
    public const float ChainSpeed = 0.5f;

    private static void BuildBow(LevelBuilder b, List<string> trouble)
    {
        // The boat, the water beside it, and the gallery the lookout stands on. Only the boat is stood in; the rest is looked across.
        RoomLook sea = new("haze_grey", "sea_storm", "haze_grey"), boards = new("haze_grey", "belt_rubber", "haze_grey");
        RoomDef Side(RoomDef room) => Open(room) with { LightCell = 1f, TextureMetres = 3f, EdgeTextures = [null, null, "haze_grey"], Ambient = Night * 0.62f };
        b.Box(Boat, -1.3f, -254f, 1.3f, Hull, BoatY, 0.9f, boards, room => Side(room) with { RailEdges = [North, East, West], TextureMetres = 1.4f });
        b.Box(Water, 1.3f, -254f, 5f, Hull, SeaY, 0.9f, sea, room => Side(room) with { RailEdges = [North, East, West], FloorFlow = new Vector2(0.3f, 1.6f), TextureMetres = 8f });
        b.Box(Lookout, 5f, -252.4f, 8.6f, Hull, LowY, 0.9f, new RoomLook("haze_grey", "grating", "haze_grey"), room => Side(room) with { RailEdges = [North, East, West], RailTexture = "railing" });
        b.Link(Boat, Water, fence: true);
        b.Link(Water, Lookout, fence: true);

        // An inflatable: two fat tubes, a bow, and its engine.
        b.Scenery("boat.tube.w", Boat, new Vector3(-1.3f, BoatY, -253.6f), new Vector3(-0.92f, BoatY + 0.4f, Hull - 0.1f), "cloth_black", 0.8f);
        b.Scenery("boat.tube.e", Boat, new Vector3(0.92f, BoatY, -253.6f), new Vector3(1.3f, BoatY + 0.4f, Hull - 0.1f), "cloth_black", 0.8f);
        b.Scenery("boat.bow", Boat, new Vector3(-1.3f, BoatY, -254f), new Vector3(1.3f, BoatY + 0.5f, -253.56f), "cloth_black", 0.8f);

        // The chain: links by turns flat and on edge, and the strip of it that is climbed.
        // It lies close to the plates, since what stands out from them keeps whoever climbs it that far off, and it stops at the lip.
        const float wide = 0.24f, pitch = 0.5f;
        int link = 0;
        for (float y = BoatY - 1f; y < LowY - 0.1f; y += pitch, link++)
        {
            bool flat = link % 2 == 0;
            b.Scenery($"chain.link.{link}", Boat, new Vector3(flat ? -wide : -0.07f, y, Hull - (flat ? 0.12f : 0.17f)), new Vector3(flat ? wide : 0.07f, MathF.Min(y + pitch + 0.1f, LowY - 0.02f), Hull - (flat ? 0.03f : 0.01f)), "chain_steel", 0.6f);
        }

        b.Ladder(new LadderDef(Chain, Boat, new Vector2(-0.45f, Hull), new Vector2(0.45f, Hull), BoatY, LowY, "clear") { Speed = ChainSpeed, Holds = true });
        b.Box(Hawse, -1f, Hull, 1f, -247f, LowY, LowY + 2.1f, new RoomLook("hull_rust", "hull_rust", "hull_rust"), room => Below(0.16f)(room) with { EdgeTextures = ["haze_grey"] });
        b.Link(Boat, Hawse);
        b.Scenery("hawse.lip", Boat, new Vector3(-1.25f, LowY - 0.25f, Hull - 0.12f), new Vector3(1.25f, LowY, Hull), "hull_rust", 1f);
        b.Scenery("hawse.brow", Boat, new Vector3(-1.25f, LowY + 2.1f, Hull - 0.12f), new Vector3(1.25f, LowY + 2.4f, Hull), "hull_rust", 1f);

        // The rest of her bow, going away to either side, and the lip of the flight deck over it all.
        foreach (float side in (float[])[-1f, 1f])
        {
            for (int i = 0; i < 5; i++)
            {
                float near = side > 0f ? 8.6f + i * 3.2f : -1.3f - i * 4.6f, far = side > 0f ? near + 3.2f : near - 4.6f, back = Hull + i * i * 0.55f;
                b.Scenery($"bow.{side:0}.{i}", Boat, new Vector3(MathF.Min(near, far), SeaY - 1f, back), new Vector3(MathF.Max(near, far), 0.9f, back + 3f), "haze_grey", 3f);
            }
        }

        b.Scenery("bow.lip", Boat, new Vector3(-HalfWide, 0.1f, -251.6f), new Vector3(HalfWide, 0.95f, Hull), "haze_grey", 3f);
        b.Scenery("bow.number", Boat, new Vector3(-7.4f, -7f, Hull - 0.03f), new Vector3(-2f, -2.6f, Hull), "hull_number", 5.4f);

        b.MovingLight(new MovingLightDef
        {
            Id = Searchlight, Room = Lookout, Position = new Vector3(5.5f, LowY + 1.6f, -252.1f), Kind = MovingLightKind.Sweep, Colour = new Vector3(2.1f, 2f, 1.7f), Range = 26f, ConeDegrees = 21f,
            YawDegrees = 107f, PitchDegrees = -50f, SweepDegrees = SearchlightSwings, PeriodSeconds = SearchlightSeconds, Spotlight = true,
        });
        b.Prop("bow.light.post", Lookout, new Vector3(5.32f, LowY, -252.28f), new Vector3(5.68f, LowY + 1.35f, -251.92f), "gun_steel", 0.5f);
        b.BareLamp("bow.red", Lookout, new Vector3(8f, LowY + 2.2f, Hull - 0.2f), RedLamp * 0.7f, 5f);
        b.Button("alarm.bow", Lookout, new Vector3(7.4f, LowY + 1.3f, Hull - 0.03f), ButtonAction.Alarm, "button_hurt");

        // Where the chain comes in: round one of two windlasses, and down into its locker.
        b.Box(ChainRoom, -9f, -246.7f, 9f, -234f, LowY, LowTop, WorksLook, Below(0.13f, 0.2f));
        Cut(b, trouble, Hawse, ChainRoom, 0f, -246.85f, 1.6f, 1.9f);
        RoomFitter chain = new(b, ChainRoom);
        foreach (float x in (float[])[-4.4f, 4.4f])
        {
            chain.Solid(x - 1.3f, -243.2f, x + 1.3f, -240.6f, 1.5f, "haze_grey", 1.6f).Show(x - 0.85f, -243.5f, x + 0.85f, -240.3f, 0.5f, 1.9f, "hull_rust", 1.2f).Show(x - 1.55f, -242.5f, x + 1.55f, -241.3f, 0.35f, 1.15f, "gun_steel", 1f)
                .Show(x - 0.16f, -246.7f, x + 0.16f, -243f, 0.02f, 0.2f, "chain_steel", 0.6f).Show(x - 0.5f, -239.9f, x + 0.5f, -238.9f, 0f, 0.05f, "silo_void");
        }

        chain.Show(-0.16f, -246.7f, 0.16f, -242.6f, 0.02f, 0.2f, "chain_steel", 0.6f).Show(-3.1f, -242.8f, 0.16f, -242.5f, 0.02f, 0.2f, "chain_steel", 0.6f)
            .Solid(7.6f, -236.6f, 8.9f, -234.2f, 1.1f, "crate_stencil", 1.2f).Solid(6.6f, -235.2f, 7.5f, -234.2f, 0.9f, "drum", 0.9f)
            .Hang(North, -5.6f, 3f, 1.4f, 2.1f, "pipes", 1.2f, 0.2f).Hang(North, 5.6f, 3f, 1.4f, 2.1f, "pipes", 1.2f, 0.2f).Hang(South, 3.6f, 1f, 1.3f, 1.9f, "notice_board", 1f).Hang(West, -241f, 1f, 1.1f, 1.8f, "lifebelt", 0.8f)
            .Lamp(WhiteLamp * 0.7f, 8f, (4.4f, -238.4f)).Lamp(RedLamp, 6f, (-3f, -235f)).Beacon(8.6f, 2.7f, -234.4f);
        Locker(b, ChainRoom, -9f, -237.6f, -8.3f, -234.9f);

        // Across the room from the man at work in it: two steps from him, and no dart could have been quick enough.
        b.Button("alarm.chain", ChainRoom, new Vector3(-8.97f, LowY + 1.3f, -243.5f), ButtonAction.Alarm, "button_hurt");
    }

    private static void BuildEngines(LevelBuilder b, List<string> trouble)
    {
        Func<RoomDef, RoomDef> works = Below(0.17f, 1f);
        b.Box(EnginesFore, -12f, -233.7f, 4f, -228f, LowY, LowTop, GratingLook, works);
        b.Box(Engines, -10f, -228f, 13.5f, -209f, EngineY, LowTop, WorksLook, room => works(room) with { Echo = 0.7f });
        b.Box(Catwalk, -12f, -228f, -10f, -209f, LowY, LowTop, GratingLook, works);
        b.Box(EnginesAft, -12f, -209f, 4f, -203.3f, LowY, LowTop, GratingLook, works);
        b.Box(EnginesForeFoot, 11.2f, -233.7f, 13.5f, -228f, EngineY, LowTop, WorksLook, works);
        b.Box(EnginesAftFoot, 11.2f, -209f, 13.5f, -203.3f, EngineY, LowTop, WorksLook, works);
        IReadOnlyList<string> down = b.Steps("engines.fore.stair", new Vector2(4f, -233.7f), Vector2.UnitX, Vector2.UnitY, 2f, 24, 0.3f, LowY, -0.2f, LowTop, GratingLook, works);
        IReadOnlyList<string> up = b.Steps("engines.aft.stair", new Vector2(11.2f, -205.3f), -Vector2.UnitX, Vector2.UnitY, 2f, 24, 0.3f, EngineY, 0.2f, LowTop, GratingLook, works);
        b.Link(EnginesFore, down[0]);
        b.Link(down[^1], EnginesForeFoot);
        b.Link(EnginesForeFoot, Engines);
        b.Link(Engines, EnginesAftFoot);
        b.Link(EnginesAftFoot, up[0]);
        b.Link(up[^1], EnginesAft);
        b.Link(EnginesFore, Catwalk);
        b.Link(Catwalk, EnginesAft);
        b.Link(EnginesFore, Engines, fence: true);
        b.Link(Catwalk, Engines, fence: true);
        b.Link(EnginesAft, Engines, fence: true);
        Cut(b, trouble, ChainRoom, EnginesFore, -2f, -233.85f, door: SteelDoor);

        // Two turbines down the middle, each in a casing as tall as a house, with its steam pipe over it.
        RoomFitter hall = new(b, Engines);
        foreach (float x in (float[])[-6.2f, 3f])
        {
            hall.Solid(x, -224.6f, x + 4f, -212.6f, 2.5f, "engine", 3f).Solid(x + 0.5f, -223.6f, x + 3.5f, -213.6f, 3.6f, "haze_grey", 2f, 2.5f).Show(x - 0.14f, -221f, x + 4.14f, -220.4f, 0f, 3.1f, "gun_steel", 1f).Show(x - 0.14f, -216.8f, x + 4.14f, -216.2f, 0f, 3.1f, "gun_steel", 1f)
                .Show(x + 1.6f, -228f, x + 2.4f, -209f, 5.4f, 6.2f, "pipes", 1.2f).Show(x + 1.75f, -218.9f, x + 2.25f, -218.4f, 3.6f, 5.5f, "pipes", 0.8f);
        }

        hall.Solid(12.5f, -215.4f, 13.5f, -211.8f, 1.05f, "haze_grey", 1f).Hang(East, -213.6f, 3.4f, 1.1f, 2.2f, "pump_gauges", 1.4f, 0.16f).Show(12.5f, -215.2f, 12.9f, -212f, 1.05f, 1.1f, "console", 1f)
            .Solid(-10f, -214.5f, -9.1f, -211f, 2f, "junction_box", 1.2f).Solid(-10f, -226.4f, -8.8f, -223.4f, 1.3f, "fuel_tank", 1.4f).Solid(8.4f, -227.8f, 10f, -226.4f, 1.25f, "crate_stencil", 1.2f).Solid(-0.6f, -219.6f, 1.2f, -218.2f, 1.2f, "haze_grey", 1f)
            .Hang(North, -3f, 1.4f, 5.6f, 6.4f, "sign_danger", 1.4f).Hang(West, -218f, 8f, 0.6f, 2.6f, "pipes", 1.6f, 0.3f)
            .Lamp(WhiteLamp, 13f, (-8f, -225f), (1f, -218f), (10f, -222f)).Lamp(WarmLamp, 9f, (11f, -212f)).Beacon(1f, 6.9f, -210.4f);
        foreach ((string room, float x, float z) in ((string, float, float)[])[(Catwalk, -11f, -223f), (Catwalk, -11f, -214f), (EnginesFore, -8f, -231f), (EnginesAft, -8f, -206f)])
        {
            b.Lamp($"{room}.lamp.{z:0}", room, new Vector3(x, LowTop - 0.15f, z), RedLamp, 6.5f);
        }

        // On the catwalk: a fuse cabinet to get behind, half-way, where whoever walks it turns.
        new RoomFitter(b, Catwalk).Solid(-12f, -219.4f, -11.2f, -217.8f, 2f, "junction_box", 1.2f);
        new RoomFitter(b, EnginesFore).Solid(-11.9f, -233.6f, -10.6f, -232f, 1.2f, "crate_stencil", 1.2f).Hang(North, 2f, 1.1f, 1f, 1.8f, "fire_point", 1f);
        new RoomFitter(b, EnginesAft).Solid(2.2f, -209f, 3.6f, -208.1f, 1.15f, "crate_stencil", 1.2f).Beacon(3.6f, 2.8f, -203.8f);
        Locker(b, EnginesAft, -4.6f, -204.1f, -3.2f, -203.3f);
        Locker(b, Engines, -10f, -222f, -9.3f, -220.2f);

        // On the landing at the fore end, a run of the whole hall from the men at the other: at the aft end it was an arm's length from the watchman there, and nobody could have stopped him.
        b.Button("alarm.engines", EnginesFore, new Vector3(-11.97f, LowY + 1.3f, -230f), ButtonAction.Alarm, "button_hurt");

        // The stores: shelves to go between, and the list on the desk at the back.
        b.Box(Stores, 13.8f, -226f, 19f, -215f, EngineY, EngineY + 2.9f, RoomsLook, Below(0.16f, 0.6f));
        Cut(b, trouble, Engines, Stores, 13.65f, -218.4f, door: SteelDoor);
        new RoomFitter(b, Stores).Solid(15.2f, -221.4f, 17.6f, -220.7f, 2.1f, "shelf_stores", 2f).Solid(15.2f, -223.9f, 17.6f, -223.2f, 2.1f, "shelf_stores", 2f).Solid(18.1f, -218.6f, 19f, -215.2f, 2f, "shelf_goods", 2f)
            .Table(17.2f, -226f, 18.9f, -225.1f, "papers_loose", "desk_green").Hang(East, -222f, 1.6f, 1.2f, 2f, "shipping_board", 1.6f).Lamp(WhiteLamp * 0.8f, 7f, (16.4f, -217f)).Lamp(WarmLamp * 0.7f, 4.5f, (17.6f, -224.8f));
        DressChainRoom(b);
        DressEngines(b);
    }
}
