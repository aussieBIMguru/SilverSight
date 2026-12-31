using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// MANSION, the eighth mission of Act Two (Gavin's own; R49): the house where the Meridian meets, by night. Its marksmen
/// from a rise outside the wall, its gardens past torches and dogs, up a trellis to the attic, down through every floor,
/// and behind the study's bookcase to what is underneath.
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up. The house is x 0 to 44, z 0 to 31.7, with its garden front to the south. Each floor is a ring
/// of corridor round the foyer, which is two floors high, with rooms outside the ring. This file lays the grounds;
/// <c>Mansion.House.cs</c> the house and what is under it.
/// </remarks>
public static partial class Mansion
{
    /// <summary>The bay name, and the pad the mission starts at.</summary>
    public const string Bay = "mansion", StartPad = "bay.mansion";

    /// <summary>The heights: the rise, and the floors of the house.</summary>
    public const float RiseY = 6f, GroundY = 0f, UpperY = 4f, AtticY = 7.6f, BaseY = -4f, RoofY = 10.6f, LeadsY = 4.2f;

    /// <summary>How deep the canal is, in metres: a step down, and a wade.</summary>
    public const float CanalDeep = 0.35f;

    /// <summary>Ids of the grounds.</summary>
    public const string Rise = "rise", Slope = "rise.slope", Canal = "canal", GardenNorthWest = "garden.nw", GardenNorth = "garden.n", GardenNorthEast = "garden.ne",
        GardenSouthWest = "garden.sw", GardenSouth = "garden.s", GardenSouthEast = "garden.se", TerraceWest = "terrace.w", Terrace = "terrace.m", TerraceEast = "terrace.e",
        Leads = "leads", Ledge = "ledge", Balcony = "balcony", RoofWest = "roof.w", RoofEast = "roof.e", Folly = "folly", Hide = "hide", BankWest = "bank.w", BankEast = "bank.e";

    /// <summary>Every piece of ground that holds a scent: all of the gardens but the water.</summary>
    public static string[] ScentGround => [GardenNorthWest, GardenNorth, GardenNorthEast, GardenSouthWest, GardenSouth, GardenSouthEast, TerraceWest, Terrace, TerraceEast];

    private static readonly RoomLook Lawn = new("hedge", "lawn", "hedge");
    private static readonly RoomLook Woods = new("wood_dark", "undergrowth", "wood_dark");
    private static readonly RoomLook Flags = new("wall_stone", "floor_marble", "wall_stone");
    private static readonly RoomLook Lead = new("wall_stone", "roof_felt", "wall_stone");
    private static readonly RoomLook Water = new("cave_rock", "cave_water", "cave_rock");

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildGrounds(b);
        BuildHouse(b);
        BuildBasement(b);
        JoinOutside(b);
        Furnish(b);
        Dress(b);
        BuildDevices(b);
        BuildPeople(b);
        b.Mission = Mission(b);

        problems = b.Problems;
        NightTuning night = NightTuning.Default;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            Dogs = Kennel,
            Sky = new SkyDef(night.Zenith, night.Horizon, BaseY - 6f, "undergrowth", built.Sky.SkyTexture),
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>Under the night sky, with enough of a moon to walk by.</summary>
    private static RoomDef Night(RoomDef room) => room with
    {
        OpenSky = true, Ambient = NightTuning.Default.OutdoorAmbient * 4.6f, LightCell = 3f, SceneryCell = 8f, TextureMetres = 3f,
        Fog = new FogDef(NightTuning.Default.Horizon, 30f, 150f),
    };

    /// <summary>In the wood outside the wall, which stays darker than the gardens: marksmen look for what is lit, and nobody up here is until they fire.</summary>
    private static RoomDef Wooded(RoomDef room) => Night(room) with { Ambient = NightTuning.Default.OutdoorAmbient * 3.4f };

    private static void BuildGrounds(LevelBuilder b)
    {
        const float hedge = 3f, west = -12f, east = 56f;

        // The rise outside the wall, and the bank down from it to the gate.
        b.Box(Rise, 4f, 92f, 40f, 104f, RiseY, RiseY + 7f, Woods, Wooded);
        const int pieces = 6;
        const float deep = 12f / pieces, slope = RiseY / 12f;
        for (int i = 0; i < pieces; i++)
        {
            float z = 80f + deep * i;
            b.Box($"{Slope}.{i + 1}", 16f, z, 28f, z + deep, slope * deep * i, RiseY + 7f, Woods, room => Wooded(room) with { FloorGradient = new Vector2(0f, slope) });
        }

        // Either side of the path the ground falls away under the trees: looked and shot over, and never walked on.
        b.Box(BankWest, west, 80f, 16f, 92f, 0f, RiseY + 7f, Woods, Night);
        b.Box(BankEast, 28f, 80f, east, 92f, 0f, RiseY + 7f, Woods, Night);

        // The tops of the firs: one row of them behind the dark of the wood on every side, on boards one tile high, so that no
        // tree stands on another (Gavin, 29 Dec 2026: "not trees just randomly stacked").
        const float treesFoot = RiseY + 2f, treesTop = RiseY + 13f, thick = 0.2f, off = 0.4f;
        void Firs(string id, string room, float x0, float z0, float x1, float z1) =>
            b.Scenery("firs." + id, room, new Vector3(x0, treesFoot, z0), new Vector3(x1, treesTop, z1), "treeline", treesTop - treesFoot);
        Firs("south", Rise, 4f - off, 104f + off, 40f + off, 104f + off + thick);
        Firs("rise.w", Rise, 4f - off - thick, 92f + off, 4f - off, 104f + off);
        Firs("rise.e", Rise, 40f + off, 92f + off, 40f + off + thick, 104f + off);
        Firs("bank.w", BankWest, west - off, 92f + off, 4f - off, 92f + off + thick);
        Firs("bank.e", BankEast, 40f + off, 92f + off, east + off, 92f + off + thick);
        Firs("end.w", BankWest, west - off - thick, 80f, west - off, 92f + off);
        Firs("end.e", BankEast, east + off, 80f, east + off + thick, 92f + off);

        // The gardens in six, three either side of the canal that lies across them.
        b.Box(GardenSouthWest, west, 61f, 12f, 80f, 0f, hedge, Lawn, Night);
        b.Box(GardenSouth, 12f, 61f, 32f, 80f, 0f, hedge, Lawn, Night);
        b.Box(GardenSouthEast, 32f, 61f, east, 80f, 0f, hedge, Lawn, Night);
        b.Box(Canal, west, 58f, east, 61f, -CanalDeep, hedge, Water, Night);
        b.Box(GardenNorthWest, west, 35f, 12f, 58f, 0f, hedge, Lawn, Night);
        b.Box(GardenNorth, 12f, 38f, 32f, 58f, 0f, hedge, Lawn, Night);
        b.Box(GardenNorthEast, 32f, 38f, east, 58f, 0f, hedge, Lawn, Night);

        // The terrace along the garden front, set back under the balcony, and the flat lead roof over the greenhouse.
        b.Box(TerraceWest, 12f, 32f, 18f, 38f, 0f, hedge, Flags, Night);
        b.Box(Terrace, 18f, 33.6f, 26f, 38f, 0f, hedge, Flags, Night);
        b.Box(TerraceEast, 26f, 32f, 44f, 38f, 0f, hedge, Flags, Night);
        b.Box(Balcony, 18f, 32f, 26f, 33.6f, UpperY, UpperY + 3f, Flags, Night);
        b.Box(Leads, 0f, 32.9f, 12f, 35f, LeadsY, LeadsY + 3f, Lead, Night);
        b.Box(Leads + ".w", 0f, 32f, 5f, 32.9f, LeadsY, LeadsY + 3f, Lead, Night);
        b.Box(Leads + ".e", 8f, 32f, 12f, 32.9f, LeadsY, LeadsY + 3f, Lead, Night);
        b.Box(Ledge, 5f, 32f, 8f, 32.9f, AtticY, AtticY + 2.5f, Lead, Night);

        // Where the marksmen stand: two on the roof, one on a folly in the east, one in a hide up a tree in the west.
        b.Box(RoofWest, 0f, 28f, 4f, 32f, RoofY, RoofY + 2f, Lead, Night);
        b.Box(RoofEast, 38f, 28f, 42f, 32f, RoofY, RoofY + 2f, Lead, Night);
        b.Box(Folly, 49f, 34f, 53f, 38f, 5f, 8f, Flags, Night);
        b.Box(Hide, -10f, 31f, -6f, 35f, 4f, 7f, Lead with { Floor = "floor_planks", Wall = "timber_wall" }, Night);

        b.Pad(StartPad, Rise, new Vector3(22f, RiseY, 98f), 0f);
    }

    private static void JoinOutside(LevelBuilder b)
    {
        b.Link(Rise, Slope + ".6", sloping: true);
        for (int i = 1; i < 6; i++)
        {
            b.Link($"{Slope}.{i}", $"{Slope}.{i + 1}", sloping: true);
        }

        b.Link(Slope + ".1", GardenSouth);
        foreach ((string a, string c) in ((string, string)[])
        [
            (GardenSouthWest, GardenSouth), (GardenSouth, GardenSouthEast), (GardenSouthWest, Canal), (GardenSouth, Canal), (GardenSouthEast, Canal),
            (Canal, GardenNorthWest), (Canal, GardenNorth), (Canal, GardenNorthEast), (GardenNorthWest, GardenNorth), (GardenNorth, GardenNorthEast),
            (GardenNorthWest, TerraceWest), (GardenNorth, TerraceWest), (GardenNorth, Terrace), (GardenNorth, TerraceEast), (GardenNorthEast, TerraceEast),
            (TerraceWest, Terrace), (Terrace, TerraceEast), (GardenNorthWest, Leads), (Leads, Leads + ".w"), (Leads, Leads + ".e"), (Leads, Ledge), (Leads + ".w", Ledge),
            (Leads + ".e", Ledge), (TerraceWest, Leads), (TerraceWest, Leads + ".e"), (Terrace, Balcony), (TerraceWest, Balcony), (TerraceEast, Balcony),
            (Leads + ".w", RoofWest), (TerraceEast, RoofEast), (GardenNorthEast, Folly), (GardenNorthWest, Hide),
        ])
        {
            b.Link(a, c);
        }

        foreach (string ground in (string[])[Rise, GardenSouthWest])
        {
            b.Hatch(BankWest, ground, RiseY + 7f);
        }

        foreach (string ground in (string[])[Rise, GardenSouthEast])
        {
            b.Hatch(BankEast, ground, RiseY + 7f);
        }

        // Up the arbour's trellis to the leads, and from there up the ivy to the attic's window.
        b.Ladder("trellis", GardenNorthWest, new Vector2(5.4f, 35f), new Vector2(6.4f, 35f), 0f, LeadsY, "trellis");
        b.Ladder("ivy", Leads, new Vector2(6f, 32.9f), new Vector2(7f, 32.9f), LeadsY, AtticY, "ivy");
    }
}
