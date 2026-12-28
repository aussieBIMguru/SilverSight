using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The house: the ground floor, the upper floor and the attic, and the Meridian's rooms under it.
public static partial class Mansion
{
    /// <summary>Ids of the ground floor.</summary>
    public const string Foyer = "foyer", FoyerWest = "foyer.w", FoyerEast = "foyer.e", Vestibule = "vestibule", Study = "study", Morning = "morning",
        Greenhouse = "greenhouse", Gallery = "gallery", Kitchen = "kitchen", Salon = "salon", RingNorth = "g.ring.n", RingSouth = "g.ring.s", RingWest = "g.ring.w", RingEast = "g.ring.e";

    /// <summary>Ids of the upper floor and the attic.</summary>
    public const string UpperNorth = "u.ring.n", UpperSouth = "u.ring.s", UpperWest = "u.ring.w", UpperEast = "u.ring.e", BedNorth = "u.bed.1", BedWest = "u.bed.2", UpperStore = "u.store",
        Master = "u.master", Security = "u.security", Guest = "u.guest", Linen = "u.linen", AtticFoot = "u.attic.foot", AtticNorth = "attic.n", Attic = "attic.s";

    /// <summary>Ids of what is underneath.</summary>
    public const string BehindBooks = "b.top", StairFoot = "b.foot", Cellar = "b.cellar", Spine = "b.spine", Crates = "b.crates", Operations = "b.operations", Stores = "b.stores",
        Quarters = "b.quarters", TableRoom = "b.table", WayBelow = "b.way";

    /// <summary>Where the bookcase stands, in plan: the door it is.</summary>
    public static readonly Vector2 Bookcase = new(-0.15f, 5.5f);

    /// <summary>Every room of the ground floor whose boards are wired.</summary>
    public static string[] Wired => [Foyer, FoyerWest, FoyerEast, Vestibule, Study, Morning, Greenhouse, Gallery, Kitchen, Salon, RingNorth, RingSouth, RingWest, RingEast];

    /// <summary>Where each of the study's windows starts along its north wall.</summary>
    private static readonly float[] StudyWindows = [2.4f, 6.6f];

    private const float Ceiling = 3.6f, UpperCeiling = 7.2f, AtticCeiling = 10.2f, BaseCeiling = -0.6f;

    private static readonly RoomLook Marble = new("wall_panelled", "floor_marble", "ceiling_plaster");
    private static readonly RoomLook Panelled = new("wall_panelled", "parquet", "ceiling_plaster");
    private static readonly RoomLook Carpeted = new("wall_damask", "carpet_red", "ceiling_plaster");
    private static readonly RoomLook Papered = new("wallpaper", "carpet_grey", "ceiling_plaster");
    private static readonly RoomLook Scullery = new("wall_tiles", "floor_tiles", "ceiling_plaster");
    private static readonly RoomLook Glasshouse = new("glass_wall", "floor_tiles", "glass_wall");
    private static readonly RoomLook Rafters = new("timber_wall", "floor_planks", "timber_wall");
    private static readonly RoomLook Vault = new("arch_brick", "cobbles", "arch_brick");
    private static readonly RoomLook Works = new("concrete_wall", "concrete_floor", "ceiling_panels");
    private static readonly RoomLook Hewn = new("cave_rock", "cave_floor", "cave_rock");
    private static readonly RoomLook Frame = new("door_frame", "parquet", "door_frame");

    private static readonly DoorDef Panel = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f);
    private static readonly DoorDef Shut = Panel with { Locked = true };
    private static readonly DoorDef Books = new(DoorKind.Slide, "bookshelf", OpenSeconds: 2.5f) { Locked = true };
    private static readonly DoorDef Steel = new(DoorKind.Slide, "door_metal", OpenSeconds: 0.8f);
    private static readonly FogDef Indoors = new(new Vector3(0.02f, 0.02f, 0.03f), 16f, 80f);

    /// <summary>The house asleep: dark, with moonlight enough to see a doorway by. The lamps left on do the rest.</summary>
    private static RoomDef Sleeping(RoomDef room) => room with { Ambient = new Vector3(0.19f, 0.195f, 0.24f), Fog = Indoors, TextureMetres = 3.2f };

    private static RoomDef Working(RoomDef room) => room with { Ambient = new Vector3(0.22f, 0.225f, 0.24f), Fog = Indoors, Hum = 0.25f };

    private static void BuildHouse(LevelBuilder b)
    {
        string Ground(string id, float x0, float z0, float x1, float z1, RoomLook look, float top = Ceiling) => b.Box(id, x0, z0, x1, z1, GroundY, top, look, Sleeping);
        string Upper(string id, float x0, float z0, float x1, float z1, RoomLook look) => b.Box(id, x0, z0, x1, z1, UpperY, UpperCeiling, look, Sleeping);

        // The foyer, two floors high, with the stair rising out of the middle of it.
        Ground(Foyer, 16f, 8f, 28f, 16f, Marble, UpperCeiling);
        Ground(FoyerWest, 16f, 16f, 20f, 22f, Marble, UpperCeiling);
        Ground(FoyerEast, 24f, 16f, 28f, 22f, Marble, UpperCeiling);
        IReadOnlyList<string> stair = b.Steps("stair", new Vector2(20f, 16f), Vector2.UnitY, Vector2.UnitX, 4f, 20, 0.3f, GroundY, 0.2f, UpperCeiling, Marble with { Floor = "carpet_red" }, Sleeping);
        b.Link(Foyer, FoyerWest);
        b.Link(Foyer, FoyerEast);
        b.Link(Foyer, stair[0]);
        foreach (string step in stair)
        {
            // Open on both sides, with a rail: the stair stands in the hall and not in a shaft.
            b.Link(step, FoyerWest, fence: true);
            b.Link(step, FoyerEast, fence: true);
        }

        // The ring round it on each floor: arches below, and a rail to look over above.
        (string Id, float X0, float Z0, float X1, float Z1)[] ring = [("ring.n", 12f, 4.5f, 32f, 8f), ("ring.s", 12f, 22f, 32f, 25.5f), ("ring.w", 12f, 8f, 16f, 22f), ("ring.e", 28f, 8f, 32f, 22f)];
        foreach ((string id, float x0, float z0, float x1, float z1) in ring)
        {
            Ground("g." + id, x0, z0, x1, z1, Panelled);
            Upper("u." + id, x0, z0, x1, z1, Carpeted);
        }

        foreach (string floor in (string[])["g.", "u."])
        {
            foreach (string end in (string[])["ring.n", "ring.s"])
            {
                b.Link(floor + end, floor + "ring.w");
                b.Link(floor + end, floor + "ring.e");
            }
        }

        b.Link(Foyer, RingNorth);
        b.Link(FoyerWest, RingSouth);
        b.Link(FoyerEast, RingSouth);
        b.Link(stair[^1], UpperSouth);
        foreach ((string low, string high) in ((string, string)[])[(Foyer, UpperNorth), (Foyer, UpperWest), (Foyer, UpperEast), (FoyerWest, UpperWest), (FoyerEast, UpperEast), (FoyerWest, UpperSouth), (FoyerEast, UpperSouth)])
        {
            b.Link(low, high, fence: true);
        }

        // Round the ring on the ground floor.
        Ground(Vestibule, 18f, 0f, 26f, 4.2f, Marble);
        Ground(Study, 0f, 0f, 11.7f, 12f, Panelled);
        Ground(Morning, 0f, 12.3f, 11.7f, 22f, Carpeted);
        Ground(Greenhouse, 0f, 22.3f, 11.7f, 34.7f, Glasshouse);
        Ground(Gallery, 32.3f, 0f, 44f, 16f, Marble);
        Ground(Kitchen, 32.3f, 16.3f, 44f, 31.7f, Scullery);
        Ground(Salon, 12f, 25.8f, 32f, 31.7f, Carpeted);
        b.Doorway(RingNorth, Vestibule, new Vector2(22f, 4.35f), 2.4f, 2.6f, Frame);
        b.Doorway(RingWest, Study, new Vector2(11.85f, 10f), 1.2f, 2.2f, Frame, Panel);
        b.Doorway(RingWest, Morning, new Vector2(11.85f, 17f), 1.2f, 2.2f, Frame, Panel);
        b.Doorway(RingSouth, Greenhouse, new Vector2(11.85f, 24f), 1.2f, 2.2f, Frame, Panel);
        b.Doorway(Morning, Greenhouse, new Vector2(6f, 22.15f), 1.2f, 2.2f, Frame);
        b.Doorway(RingEast, Gallery, new Vector2(32.15f, 12f), 1.8f, 2.4f, Frame);
        b.Doorway(RingEast, Kitchen, new Vector2(32.15f, 20f), 1.2f, 2.2f, Frame, Panel);
        b.Doorway(Gallery, Kitchen, new Vector2(40f, 16.15f), 1.2f, 2.2f, Frame, Panel);
        b.Doorway(RingSouth, Salon, new Vector2(22f, 25.65f), 2f, 2.4f, Frame);
        b.Doorway(Salon, TerraceWest, new Vector2(15f, 31.85f), 1.8f, 2.4f, Frame, Shut with { Texture = "door_french" });

        // The study's north windows. Men come in by them if the house has been woken.
        for (int i = 0; i < StudyWindows.Length; i++)
        {
            b.BreachWindow($"pane.study.{i + 1}", Study, LevelBuilder.North, StudyWindows[i], StudyWindows[i] + 1.6f, 0.9f, 2.8f, Lawn, Night);
        }

        // Round it upstairs.
        Upper(BedNorth, 0f, 0f, 11.7f, 10f, Papered);
        Upper(BedWest, 0f, 10.3f, 11.7f, 20f, Papered);
        Upper(UpperStore, 0f, 20.3f, 11.7f, 31.7f, Papered with { Floor = "floor_planks" });
        Upper(Master, 12f, 25.8f, 32f, 31.7f, Carpeted);
        Upper(Security, 32.3f, 0f, 44f, 12f, Works);
        Upper(Guest, 32.3f, 12.3f, 44f, 22f, Papered);
        Upper(Linen, 32.3f, 22.3f, 44f, 31.7f, Papered with { Floor = "floor_planks" });
        Upper(AtticFoot, 12f, 0f, 15f, 4.2f, Papered);
        b.Doorway(UpperWest, BedNorth, new Vector2(11.85f, 9f), 1.1f, 2.2f, Frame, Panel);
        b.Doorway(UpperWest, BedWest, new Vector2(11.85f, 15f), 1.1f, 2.2f, Frame, Panel);
        b.Doorway(UpperSouth, UpperStore, new Vector2(11.85f, 23.7f), 1.1f, 2.2f, Frame, Panel);
        b.Doorway(UpperSouth, Master, new Vector2(22f, 25.65f), 1.4f, 2.2f, Frame, Panel);
        b.Doorway(Master, Balcony, new Vector2(22f, 31.85f), 1.6f, 2.2f, Frame, Panel with { Texture = "door_french" });
        b.Doorway(UpperEast, Security, new Vector2(32.15f, 10f), 1.1f, 2.2f, Frame, Panel);
        b.Doorway(UpperEast, Guest, new Vector2(32.15f, 17f), 1.1f, 2.2f, Frame, Panel);
        b.Doorway(UpperSouth, Linen, new Vector2(32.15f, 24f), 1.1f, 2.2f, Frame, Panel);
        b.Doorway(UpperNorth, AtticFoot, new Vector2(13.5f, 4.35f), 1.1f, 2.2f, Frame, Panel);

        // The attic: in at its window, across the boards, and down its own narrow stair.
        IReadOnlyList<string> narrow = b.Steps("attic.stair", new Vector2(15f, 0f), Vector2.UnitX, Vector2.UnitY, 2.4f, 18, 0.3f, UpperY, 0.2f, AtticCeiling, Rafters, Sleeping);
        b.Box(AtticNorth, 20.4f, 0f, 32f, 12f, AtticY, AtticCeiling, Rafters, Sleeping);
        b.Box(Attic, 0f, 12.3f, 44f, 31.7f, AtticY, AtticCeiling, Rafters, Sleeping);
        b.Link(AtticFoot, narrow[0]);
        b.Link(narrow[^1], AtticNorth);
        b.Doorway(AtticNorth, Attic, new Vector2(26f, 12.15f), 1.4f, 2.1f, Frame);
        b.Doorway(Attic, Ledge, new Vector2(6.5f, 31.85f), 1.4f, 1.9f, Frame);
    }

    /// <summary>Behind the bookcase: a stair down outside the west wall, the old cellar, and what the Meridian has made of the rest.</summary>
    private static void BuildBasement(LevelBuilder b)
    {
        string Below(string id, float x0, float z0, float x1, float z1, RoomLook look) => b.Box(id, x0, z0, x1, z1, BaseY, BaseCeiling, look, Working);

        b.Box(BehindBooks, -3.5f, 4f, -0.3f, 7f, GroundY, 2.8f, Vault, Working);
        IReadOnlyList<string> down = b.Steps("b.stair", new Vector2(-3.5f, 7f), Vector2.UnitY, Vector2.UnitX, 3.2f, 20, 0.3f, GroundY, -0.2f, 2.8f, Vault, Working);
        Below(StairFoot, -3.5f, 13f, -0.3f, 16f, Vault);
        Below(Cellar, 0f, 10f, 13.7f, 22f, Vault);
        Below(Crates, 0f, 22.3f, 13.7f, 31.7f, Works);
        Below(Spine, 14f, 4f, 17f, 31.7f, Works);
        Below(Operations, 17.3f, 4f, 31f, 14f, Works);
        Below(Stores, 17.3f, 14.3f, 31f, 23f, Works);
        Below(Quarters, 31.3f, 4f, 44f, 23f, Works);
        Below(TableRoom, 17.3f, 23.3f, 37f, 31.7f, Panelled with { Floor = "carpet_red" });
        Below(WayBelow, 37.3f, 23.3f, 44f, 31.7f, Hewn);

        b.Doorway(Study, BehindBooks, Bookcase, 1.4f, 2.4f, Frame, Books);
        b.Link(BehindBooks, down[0]);
        b.Link(down[^1], StairFoot);
        b.Doorway(StairFoot, Cellar, new Vector2(-0.15f, 14.5f), 1.4f, 2.2f, Frame);
        b.Doorway(Cellar, Spine, new Vector2(13.85f, 18f), 1.4f, 2.2f, Frame, Steel);
        b.Doorway(Cellar, Crates, new Vector2(5f, 22.15f), 1.4f, 2.2f, Frame, Steel);
        b.Doorway(Crates, Spine, new Vector2(13.85f, 28f), 1.4f, 2.2f, Frame, Steel);
        b.Doorway(Spine, Operations, new Vector2(17.15f, 9f), 1.4f, 2.2f, Frame, Steel);
        b.Doorway(Spine, Stores, new Vector2(17.15f, 18.5f), 1.4f, 2.2f, Frame, Steel);
        b.Doorway(Operations, Quarters, new Vector2(31.15f, 9f), 1.4f, 2.2f, Frame, Steel);
        b.Doorway(Stores, Quarters, new Vector2(31.15f, 18.5f), 1.4f, 2.2f, Frame, Steel);
        b.Doorway(Stores, TableRoom, new Vector2(24f, 23.15f), 1.8f, 2.4f, Frame, Panel);
        b.Doorway(Spine, TableRoom, new Vector2(17.15f, 28f), 1.4f, 2.2f, Frame, Shut);
        b.Doorway(TableRoom, WayBelow, new Vector2(37.15f, 27.5f), 1.6f, 2.4f, Frame, Steel);
    }
}
