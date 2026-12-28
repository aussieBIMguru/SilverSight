namespace SilverSight.TextureGen;

/// <summary>Which way a texture is meant to repeat without a seam.</summary>
public enum Tiling
{
    /// <summary>Across and down: walls, floors.</summary>
    Both,
    /// <summary>Across only: rails, pipe runs, the sky.</summary>
    Across,
    /// <summary>Down only: ladders.</summary>
    Down,
    /// <summary>Not at all: doors, signs, faces.</summary>
    None,
}

/// <summary>One texture of the starter set.</summary>
/// <param name="Name">File name without <c>.png</c>; levels refer to it by this.</param>
/// <param name="Tiling">Which way it must tile.</param>
/// <param name="Paint">Draws it. All original designs.</param>
public sealed record TextureSpec(string Name, Tiling Tiling, Func<Canvas> Paint);

/// <summary>The starter set for the Halcyon rig (D-49). Every design here is our own.</summary>
public static class TextureCatalog
{
    /// <summary>Most colours any one texture may use, counting a hole as one.</summary>
    public const int MaxColours = 16;

    /// <summary>Every texture, in contact-sheet order.</summary>
    public static IReadOnlyList<TextureSpec> All { get; } =
    [
        // Metal
        new("hull_plate", Tiling.Both, MetalPainters.HullPlate),
        new("deck_plate", Tiling.Both, MetalPainters.DeckPlate),
        new("metal_panel", Tiling.Both, MetalPainters.MetalPanel),
        new("door_frame", Tiling.Both, MetalPainters.DoorFrame),
        new("hull_rust", Tiling.Both, MetalPainters.HullRust),
        new("grating", Tiling.Both, MetalPainters.Grating),
        new("pipes", Tiling.Across, MetalPainters.Pipes),
        new("railing", Tiling.Across, MetalPainters.Railing),
        new("ladder", Tiling.Down, MetalPainters.Ladder),
        new("hazard_stripes", Tiling.Both, MetalPainters.HazardStripes),

        // Building
        new("concrete_wall", Tiling.Both, BuildingPainters.ConcreteWall),
        new("concrete_floor", Tiling.Both, BuildingPainters.ConcreteFloor),
        new("floor_tiles", Tiling.Both, BuildingPainters.FloorTiles),
        new("ceiling_panels", Tiling.Both, BuildingPainters.CeilingPanels),
        new("glass", Tiling.Both, BuildingPainters.Glass),
        new("lamp_glow", Tiling.None, BuildingPainters.LampGlow),
        new("flame_glow", Tiling.None, RigPainters.FlameGlow),
        new("lifebelt", Tiling.None, RigPainters.Lifebelt),
        new("sign_halcyon", Tiling.None, RigPainters.SignHalcyon),
        new("notice_board", Tiling.None, RigPainters.NoticeBoard),
        new("key_board", Tiling.None, RigPainters.KeyBoard),
        new("sea", Tiling.Both, BuildingPainters.Sea),
        new("sky", Tiling.Across, BuildingPainters.Sky),

        // A camp in the snow
        new("snow", Tiling.Both, SnowPainters.Snow),
        new("snow_path", Tiling.Both, SnowPainters.SnowPath),
        new("fence_wire", Tiling.Across, SnowPainters.FenceWire),
        new("treeline", Tiling.Across, SnowPainters.Treeline),
        new("timber_wall", Tiling.Both, SnowPainters.TimberWall),
        new("window_lit", Tiling.None, SnowPainters.WindowLit),
        new("sign_wash", Tiling.None, SnowPainters.SignWash),
        new("sign_14", Tiling.None, SnowPainters.SignFourteen),
        new("church_window", Tiling.None, SnowPainters.ChurchWindow),
        new("window_pane", Tiling.None, SnowPainters.WindowPane),
        new("carriage_panel", Tiling.Across, SnowPainters.CarriagePanel),
        new("cobbles", Tiling.Both, SnowPainters.Cobbles),
        new("wood_dark", Tiling.Both, SnowPainters.WoodDark),
        new("bark", Tiling.Both, CampPainters.Bark),
        new("books", Tiling.Both, CampPainters.Books),
        new("blanket", Tiling.Both, CampPainters.Blanket),
        new("window_dark", Tiling.None, CampPainters.WindowDark),
        new("tyre", Tiling.Both, CampPainters.Tyre),
        new("toolboard", Tiling.None, CampPainters.ToolBoard),
        new("engine", Tiling.None, CampPainters.Engine),
        new("flag_garrison", Tiling.None, CampPainters.FlagGarrison),
        new("facade_town", Tiling.Across, SnowPainters.FacadeTown),
        new("foliage", Tiling.Both, SnowPainters.Foliage),
        new("cap_fur", Tiling.None, SnowPainters.CapFur),
        new("greatcoat", Tiling.None, SnowPainters.Greatcoat),

        // An old town (SAFEHOUSE)
        new("tenement", Tiling.Both, TownPainters.Tenement),
        new("stucco", Tiling.Both, TownPainters.Stucco),
        new("coal", Tiling.Both, TownPainters.Coal),
        new("floor_g", Tiling.None, () => TownPainters.FloorPlate(0)),
        new("floor_1", Tiling.None, () => TownPainters.FloorPlate(1)),
        new("floor_2", Tiling.None, () => TownPainters.FloorPlate(2)),
        new("floor_3", Tiling.None, () => TownPainters.FloorPlate(3)),
        // "cobbles" is VIENNA's painter above: one name, one picture.
        new("roof_felt", Tiling.Both, TownPainters.RoofFelt),
        new("wallpaper", Tiling.Across, TownPainters.Wallpaper),
        new("door_panel", Tiling.None, TownPainters.DoorPanel),
        new("joinery", Tiling.Both, TownPainters.Joinery),
        new("rug", Tiling.None, TownPainters.Rug),
        new("picture", Tiling.None, TownPainters.Picture),
        new("mailboxes", Tiling.None, TownPainters.Mailboxes),

        // The night express (TRAIN)
        new("livery", Tiling.Across, TrainPainters.Livery),
        // "coal" is SAFEHOUSE's painter above: one name, one picture.
        new("luggage", Tiling.None, TrainPainters.Luggage),
        new("floor_planks", Tiling.Both, TrainPainters.FloorPlanks),
        new("van_boards", Tiling.Across, TrainPainters.VanBoards),
        new("cab_plate", Tiling.Both, TrainPainters.CabPlate),
        new("tail_glow", Tiling.None, TrainPainters.TailGlow),
        new("paper", Tiling.None, TrainPainters.Paper),

        // Doors, crates and signs
        new("door_metal", Tiling.None, PropPainters.DoorMetal),
        new("door_blast", Tiling.None, PropPainters.DoorBlast),
        new("door_wood", Tiling.None, PropPainters.DoorWood),
        new("crate_wood", Tiling.None, PropPainters.CrateWood),
        new("crate_metal", Tiling.None, PropPainters.CrateMetal),
        new("drum", Tiling.Across, PropPainters.Drum),
        new("console", Tiling.Across, PropPainters.Console),
        new("sign_danger", Tiling.None, PropPainters.SignDanger),
        new("sign_exit", Tiling.None, PropPainters.SignExit),

        // People
        new("face_guard_a", Tiling.None, PeoplePainters.FaceGuardA),
        new("face_guard_b", Tiling.None, PeoplePainters.FaceGuardB),
        new("hair_dark", Tiling.Across, PeoplePainters.HairDark),
        new("hair_brown", Tiling.Across, PeoplePainters.HairBrown),
        new("cap_olive", Tiling.None, PeoplePainters.CapOlive),
        new("cap_grey", Tiling.None, PeoplePainters.CapGrey),
        new("uniform_olive", Tiling.None, PeoplePainters.UniformOlive),
        new("uniform_grey", Tiling.None, PeoplePainters.UniformGrey),
        new("cloth_olive", Tiling.Both, PeoplePainters.ClothOlive),
        new("cloth_grey", Tiling.Both, PeoplePainters.ClothGrey),
        new("skin", Tiling.Both, PeoplePainters.Skin),
        new("boot", Tiling.Both, PeoplePainters.Boot),

        // Crew, staff and civilians (LOOKS.md)
        new("face_woman_a", Tiling.None, PeoplePainters.FaceWomanA),
        new("face_woman_b", Tiling.None, PeoplePainters.FaceWomanB),
        new("hair_all_dark", Tiling.Both, PeoplePainters.HairAllDark),
        new("hair_all_brown", Tiling.Both, PeoplePainters.HairAllBrown),
        new("overalls_orange", Tiling.None, PeoplePainters.OverallsOrange),
        new("cloth_orange", Tiling.Both, PeoplePainters.ClothOrange),
        new("hat_hard", Tiling.None, PeoplePainters.HatHard),
        new("cloth_yellow", Tiling.Both, PeoplePainters.ClothYellow),
        new("coat_white", Tiling.None, PeoplePainters.CoatWhite),
        new("cloth_white", Tiling.Both, PeoplePainters.ClothWhite),
        new("dress_green", Tiling.None, PeoplePainters.DressGreen),
        new("cloth_green", Tiling.Both, PeoplePainters.ClothGreen),

        // A reception at a residence (EMBASSY)
        new("wall_damask", Tiling.Across, PartyPainters.WallDamask),
        new("parquet", Tiling.Both, PartyPainters.Parquet),
        new("ceiling_plaster", Tiling.Both, PartyPainters.CeilingPlaster),
        new("floor_marble", Tiling.Both, PartyPainters.FloorMarble),
        new("carpet_red", Tiling.Both, PartyPainters.CarpetRed),
        new("wall_stone", Tiling.Both, PartyPainters.WallStone),
        new("gravel", Tiling.Both, PartyPainters.Gravel),
        new("lawn", Tiling.Both, PartyPainters.Lawn),
        new("hedge", Tiling.Both, PartyPainters.Hedge),
        new("bookshelf", Tiling.Both, PartyPainters.Bookshelf),
        new("wine_rack", Tiling.Both, PartyPainters.WineRack),
        new("window_glow", Tiling.Both, PartyPainters.WindowGlow),
        new("brass", Tiling.Both, DressingPainters.Brass),
        new("wood_polished", Tiling.Both, DressingPainters.WoodPolished),
        new("painting_landscape", Tiling.None, DressingPainters.PaintingLandscape),
        new("painting_portrait", Tiling.None, DressingPainters.PaintingPortrait),
        new("painting_still", Tiling.None, DressingPainters.PaintingStill),
        // "door_panel" is SAFEHOUSE's painter above: one name, one picture.
        new("door_french", Tiling.None, DressingPainters.DoorFrench),
        new("flag_house", Tiling.None, ServicePainters.FlagHouse),
        new("door_baize", Tiling.None, ServicePainters.DoorBaize),
        new("wall_tiles", Tiling.Both, ServicePainters.WallTiles),
        new("range_front", Tiling.None, ServicePainters.RangeFront),
        new("filing_cabinet", Tiling.None, ServicePainters.FilingCabinet),
        new("place_setting", Tiling.None, ServicePainters.PlaceSetting),
        new("trellis", Tiling.Both, ServicePainters.Trellis),
        new("ivy", Tiling.Both, ServicePainters.Ivy),
        new("suit_evening", Tiling.None, PeoplePainters.SuitEvening),
        new("cloth_black", Tiling.Both, PeoplePainters.ClothBlack),
        new("dress_red", Tiling.None, PeoplePainters.DressRed),
        new("cloth_red", Tiling.Both, PeoplePainters.ClothRed),
        new("jacket_white", Tiling.None, PeoplePainters.JacketWhite),

        // The Registry at night (ARCHIVE)
        new("card_index", Tiling.Both, ArchivePainters.CardIndex),
        new("box_files", Tiling.Both, ArchivePainters.BoxFiles),
        new("sign_registry", Tiling.None, ArchivePainters.SignRegistry),
        new("vent_grille", Tiling.None, ArchivePainters.VentGrille),
        new("tower_night", Tiling.Both, ArchivePainters.TowerNight),
        new("monitors", Tiling.Both, ArchivePainters.Monitors),
        new("uniform_blue", Tiling.None, PeoplePainters.UniformBlue),
        new("cap_blue", Tiling.None, PeoplePainters.CapBlue),
        new("cloth_blue", Tiling.Both, PeoplePainters.ClothBlue),
        new("cloth_teal", Tiling.Both, PeoplePainters.ClothTeal),
        new("blouse_teal", Tiling.None, PeoplePainters.BlouseTeal),
        new("hair_red", Tiling.Across, PeoplePainters.HairRed),
        new("hair_all_red", Tiling.Both, PeoplePainters.HairAllRed),
        new("face_marsh", Tiling.None, PeoplePainters.FaceMarsh),

        // A quay in the rain (SHIPYARD)
        new("quay_concrete", Tiling.Both, DockPainters.QuayConcrete),
        new("shed_iron", Tiling.Both, DockPainters.ShedIron),
        new("container_red", Tiling.Both, DockPainters.ContainerRed),
        new("container_blue", Tiling.Both, DockPainters.ContainerBlue),
        new("container_green", Tiling.Both, DockPainters.ContainerGreen),
        new("container_rust", Tiling.Both, DockPainters.ContainerRust),
        new("crane_steel", Tiling.Both, DockPainters.CraneSteel),
        new("wagon_wood", Tiling.Both, DockPainters.WagonWood),
        new("ship_hull", Tiling.Both, DockPainters.ShipHull),
        new("ship_house", Tiling.Both, DockPainters.ShipHouse),
        new("crate_stencil", Tiling.None, DockPainters.CrateStencil),
        new("sign_harbour", Tiling.None, DockPainters.SignHarbour),
        new("gate_mesh", Tiling.Both, PortPainters.GateMesh),
        new("puddle", Tiling.None, PortPainters.Puddle),
        new("quay_paint", Tiling.Both, PortPainters.QuayPaint),
        new("quay_number", Tiling.None, PortPainters.QuayNumber),
        new("container_red_doors", Tiling.None, PortPainters.ContainerDoorsRed),
        new("container_blue_doors", Tiling.None, PortPainters.ContainerDoorsBlue),
        new("container_green_doors", Tiling.None, PortPainters.ContainerDoorsGreen),
        new("container_rust_doors", Tiling.None, PortPainters.ContainerDoorsRust),
        new("shipping_board", Tiling.None, PortPainters.ShippingBoard),
        new("rubber_tyre", Tiling.Both, PortPainters.RubberTyre),
        new("ship_boot", Tiling.Both, PortPainters.ShipBoot),
        new("town_far_glow", Tiling.Across, PortPainters.TownFarGlow),
        new("ship_lights_glow", Tiling.Both, PortPainters.ShipLightsGlow),
        new("lamp_white_glow", Tiling.None, PortPainters.LampWhiteGlow),
        new("lamp_red_glow", Tiling.None, PortPainters.LampRedGlow),
        new("lamp_green_glow", Tiling.None, PortPainters.LampGreenGlow),
        new("wheelhouse_glow", Tiling.Across, PortPainters.WheelhouseGlow),
        new("cloth_oilskin", Tiling.Both, PeoplePainters.ClothOilskin),
        new("souwester", Tiling.None, PeoplePainters.Souwester),
        new("cape_oilskin", Tiling.None, PeoplePainters.CapeOilskin),
        // Guns, marks, targets and buttons
        new("gun_steel", Tiling.Both, EffectPainters.GunSteel),
        new("gun_black", Tiling.Both, EffectPainters.GunBlack),
        new("gun_wood", Tiling.Both, EffectPainters.GunWood),
        new("gun_silver", Tiling.Both, EffectPainters.GunSilver),
        new("gun_tan", Tiling.Both, EffectPainters.GunTan),
        new("muzzle_flash", Tiling.None, EffectPainters.MuzzleFlash),
        new("decal_metal", Tiling.None, EffectPainters.DecalMetal),
        new("decal_concrete", Tiling.None, EffectPainters.DecalConcrete),
        new("decal_wood", Tiling.None, EffectPainters.DecalWood),
        new("decal_glass", Tiling.None, EffectPainters.DecalGlass),
        new("hit_mark", Tiling.None, EffectPainters.HitMark),
        new("target_board", Tiling.None, EffectPainters.TargetBoard),
        new("button_hurt", Tiling.None, EffectPainters.ButtonHurt),
        new("button_heal", Tiling.None, EffectPainters.ButtonHeal),
        new("button_armour", Tiling.None, EffectPainters.ButtonArmour),
        new("button_ammo", Tiling.None, EffectPainters.ButtonAmmo),

        // A river camp at first light (JUNGLE)
        new("jungle_floor", Tiling.Both, JunglePainters.JungleFloor),
        new("river_shallows", Tiling.Both, JunglePainters.RiverShallows),
        new("mud_track", Tiling.Both, JunglePainters.MudTrack),
        new("rock_wet", Tiling.Both, JunglePainters.RockWet),
        new("palisade", Tiling.Both, JunglePainters.Palisade),
        new("gate_timber", Tiling.None, JunglePainters.GateTimber),
        new("thatch", Tiling.Both, JunglePainters.Thatch),
        new("undergrowth", Tiling.Both, JunglePainters.Undergrowth),
        new("fern", Tiling.None, JunglePainters.Fern),
        new("jungle_wall", Tiling.Both, JunglePainters.JungleWall),
        new("jungle_canopy", Tiling.Across, JunglePainters.JungleCanopy),
        new("jungle_leaves", Tiling.Both, JunglePainters.JungleLeaves),
        new("vine", Tiling.Down, JunglePainters.Vine),
        new("waterfall", Tiling.Both, JunglePainters.Waterfall),
        new("sandbags", Tiling.Both, JunglePainters.Sandbags),
        new("camo_net", Tiling.Both, JunglePainters.CamoNet),
        new("plans_map", Tiling.None, JunglePainters.PlansMap),
        new("gun_mount", Tiling.None, JunglePainters.GunMount),
        new("mast_lattice", Tiling.None, JunglePainters.MastLattice),
        new("palm_frond", Tiling.None, JunglePainters.PalmFrond),
        new("liana", Tiling.Across, JunglePainters.Liana),
        new("river_foam", Tiling.Both, JunglePainters.RiverFoam),

        // A beach at night and the caverns behind it (CAVES)
        new("cave_rock", Tiling.Both, CavePainters.CaveRock),
        new("cave_floor", Tiling.Both, CavePainters.CaveFloor),
        new("black_sand", Tiling.Both, CavePainters.BlackSand),
        new("cave_water", Tiling.Both, CavePainters.CaveWater),
        new("crystal", Tiling.Both, CavePainters.Crystal),
        new("rockfall", Tiling.None, CavePainters.Rockfall),
        new("rope_rail", Tiling.Across, CavePainters.RopeRail),
        new("bridge_planks", Tiling.Both, CavePainters.BridgePlanks),
        new("stalactites", Tiling.Across, CavePainters.Stalactites),
        new("hatch_steel", Tiling.None, CavePainters.HatchSteel),
        new("manifest", Tiling.None, CavePainters.Manifest),
        new("hat_bush", Tiling.None, PeoplePainters.HatBush),
        new("helmet_steel", Tiling.None, PeoplePainters.HelmetSteel),
        new("cap_knit", Tiling.None, PeoplePainters.CapKnit),
        new("smock_plain", Tiling.None, PeoplePainters.SmockPlain),
        new("cloth_khaki", Tiling.Both, PeoplePainters.ClothKhaki),

        // The prison with no name (PRISON)
        new("uniform_black", Tiling.None, PeoplePainters.UniformBlack),
        new("cap_black", Tiling.None, PeoplePainters.CapBlack),
        new("prison_wall", Tiling.Across, PrisonPainters.BlockWall),
        new("prison_floor", Tiling.Both, PrisonPainters.BlockFloor),
        new("cell_bars", Tiling.None, PrisonPainters.CellBars),
        new("prison_office", Tiling.Across, PrisonPainters.OfficeWall),
        new("prison_lino", Tiling.Both, PrisonPainters.Lino),
        new("prison_brick", Tiling.Across, PrisonPainters.QuartersWall),
        new("prison_bay", Tiling.Both, PrisonPainters.BayFloor),
        new("prison_outer", Tiling.Both, PrisonPainters.OuterWall),

        // A city office tower at night (TOWER)
        new("glass_wall", Tiling.Across, TowerPainters.GlassWall),
        new("wall_panelled", Tiling.Across, TowerPainters.WallPanelled),
        new("wall_office", Tiling.Across, TowerPainters.WallOffice),
        new("carpet_grey", Tiling.Both, TowerPainters.CarpetGrey),
        new("marble_wall", Tiling.Both, TowerPainters.MarbleWall),
        new("ticker_board", Tiling.Both, TowerPainters.TickerBoard),
        new("lift_door", Tiling.None, TowerPainters.LiftDoor),
        new("asphalt", Tiling.Both, TowerPainters.Asphalt),
        new("car_paint", Tiling.Across, TowerPainters.CarPaint),
        new("tower_lit", Tiling.Both, TowerPainters.TowerLit),
        new("rock_snow", Tiling.Both, SummitPainters.RockSnow),
        new("snow_fresh", Tiling.Both, SummitPainters.SnowFresh),
        new("dome_white", Tiling.Both, SummitPainters.DomeWhite),

        // A missile silo under a volcano (COUNTDOWN)
        new("silo_wall", Tiling.Across, SiloPainters.SiloWall),
        new("silo_void", Tiling.Both, SiloPainters.SiloVoid),
        new("clear", Tiling.None, SiloPainters.Clear),
        new("missile_skin", Tiling.Across, SiloPainters.MissileSkin),
        new("missile_nose", Tiling.Across, SiloPainters.MissileNose),
        new("gantry_grate", Tiling.None, SiloPainters.GantryGrate),
        new("trench_wall", Tiling.Across, SiloPainters.TrenchWall),
        new("trench_floor", Tiling.Across, SiloPainters.TrenchFloor),
        new("launch_desk", Tiling.None, SiloPainters.LaunchDesk),
        new("launch_clock", Tiling.None, SiloPainters.LaunchClock),
        new("tape_drive", Tiling.None, SiloPainters.TapeDrive),
        new("fuel_tank", Tiling.Across, SiloPainters.FuelTank),
        new("hazard_door", Tiling.None, SiloPainters.HazardDoor),
        new("hat_on_hook", Tiling.None, SiloPainters.HatOnHook),

        // WORKSHOP: a railway arch, its yard and a signal cabin
        new("arch_brick", Tiling.Both, WorkshopPainters.ArchBrick),
        new("arch_vault", Tiling.Both, WorkshopPainters.ArchVault),
        new("yard_wall", Tiling.Across, WorkshopPainters.YardWall),
        new("cobbles_wet", Tiling.Both, WorkshopPainters.CobblesWet),
        new("bench_clutter", Tiling.None, WorkshopPainters.BenchClutter),
        new("blueprint", Tiling.None, WorkshopPainters.Blueprint),
        new("lathe_iron", Tiling.Both, WorkshopPainters.LatheIron),
        new("lever_frame", Tiling.Across, WorkshopPainters.LeverFrame),
        new("cabin_board", Tiling.Across, WorkshopPainters.CabinBoard),
        new("gate_iron", Tiling.None, WorkshopPainters.GateIron),
        new("train_side", Tiling.Across, WorkshopPainters.TrainSide),

        // A cargo ship at sea at night in a storm (FREIGHTER)
        new("ship_deck", Tiling.Both, FreighterPainters.ShipDeck),
        new("hold_ribs", Tiling.Both, FreighterPainters.HoldRibs),
        new("hold_floor", Tiling.Both, FreighterPainters.HoldFloor),
        new("hatch_tarp", Tiling.Both, FreighterPainters.HatchTarp),
        new("ship_cabin", Tiling.Across, FreighterPainters.ShipCabin),
        new("ship_lino", Tiling.Both, FreighterPainters.ShipLino),
        new("sea_storm", Tiling.Both, FreighterPainters.SeaStorm),
        new("wave_crest", Tiling.None, FreighterPainters.WaveCrest),
        new("funnel_band", Tiling.Across, FreighterPainters.FunnelBand),
        new("ship_chart", Tiling.None, FreighterPainters.ShipChart),
        new("load_mark", Tiling.None, FreighterPainters.LoadMark),
        new("cargo_case", Tiling.None, FreighterPainters.CargoCase),

        // A base inside a volcano (LAIR)
        new("lava", Tiling.Both, LairPainters.Lava),
        new("lava_rock", Tiling.Both, LairPainters.LavaRock),
        new("rail_bed", Tiling.Both, LairPainters.RailBed),
        new("monorail_beam", Tiling.Across, LairPainters.MonorailBeam),
        new("works_car", Tiling.None, LairPainters.WorksCar),
        new("lair_wall", Tiling.Across, LairPainters.LairWall),
        new("lair_floor", Tiling.Both, LairPainters.LairFloor),
        new("works_wall", Tiling.Across, LairPainters.WorksWall),
        new("reactor_pump", Tiling.None, LairPainters.ReactorPump),
        new("crater_wall", Tiling.Across, LairPainters.CraterWall),
        new("armoured_glass", Tiling.None, LairPainters.ArmouredGlass),
        new("dinner_plate", Tiling.None, LairPainters.DinnerPlate),
        new("cinema_screen", Tiling.None, LairPainters.CinemaScreen),
        new("boiler_grey", Tiling.None, PeoplePainters.BoilerGrey),
        new("lair_car", Tiling.Across, LairPainters.LairCar),

        // FREIGHTER, from its review (R34)
        new("deck_awash", Tiling.Both, FreighterPainters.DeckAwash),
        new("ship_wheel", Tiling.None, FreighterPainters.ShipWheel),
        new("boat_hull", Tiling.Across, FreighterPainters.BoatHull),
        new("ship_port", Tiling.None, FreighterPainters.ShipPort),

        // COUNTDOWN, from its review (R34)
        new("trench_rubble", Tiling.Both, SiloExtraPainters.TrenchRubble),
        new("blast_shield", Tiling.None, SiloExtraPainters.BlastShield),
        new("meridian_phone", Tiling.None, SiloExtraPainters.MeridianPhone),
        new("deck_three", Tiling.None, SiloExtraPainters.DeckThree),
        new("deck_two", Tiling.None, SiloExtraPainters.DeckTwo),
        new("deck_one", Tiling.None, SiloExtraPainters.DeckOne),
        new("deck_down", Tiling.None, SiloExtraPainters.DeckDown),
        new("pump_gauges", Tiling.None, SiloExtraPainters.PumpGauges),

        // LAIR, from its review (R34)
        new("car_glass", Tiling.Across, LairPainters.CarGlass),
        new("uniform_teal", Tiling.None, PeoplePainters.UniformTeal),
        new("cloth_lair_teal", Tiling.Both, PeoplePainters.ClothLairTeal),
        new("helmet_lair", Tiling.None, PeoplePainters.HelmetLair),

        // The ending's three scenes (R36)
        new("window_day_glow", Tiling.None, EndingPainters.WindowDay),
        new("sun_glow", Tiling.None, EndingPainters.Sun),
        new("birthday_card", Tiling.None, EndingPainters.BirthdayCard),
        new("postcard_vienna", Tiling.None, EndingPainters.PostcardVienna),
        new("matchbook", Tiling.None, EndingPainters.Matchbook),
        new("file_varrick", Tiling.None, EndingPainters.FileVarrick),
        new("file_sparrow", Tiling.None, EndingPainters.FileSparrow),
        new("file_plain", Tiling.None, EndingPainters.FilePlain),
        new("file_inside", Tiling.None, EndingPainters.FileInside),
        new("file_page", Tiling.None, EndingPainters.FilePage),
        new("stamp_written_off", Tiling.None, EndingPainters.StampWrittenOff),
        new("cufflink", Tiling.None, EndingPainters.Cufflink),
        new("face_grey", Tiling.None, PeoplePainters.FaceGrey),
        new("hair_grey", Tiling.Across, PeoplePainters.HairGrey),

        // SIEGE (R41)
        new("rubble", Tiling.Both, SiegePainters.Rubble),
        new("door_barred", Tiling.None, SiegePainters.DoorBarred),
        new("scorch", Tiling.None, SiegePainters.Scorch),
        new("papers_loose", Tiling.Both, SiegePainters.PapersLoose),
        new("paper_burnt", Tiling.None, SiegePainters.PaperBurnt),
        new("symbol_scratched", Tiling.None, SiegePainters.SymbolScratched),
        new("monitors_dark", Tiling.Both, SiegePainters.MonitorsDark),
        new("floor_plan", Tiling.None, SiegePainters.FloorPlan),
        new("face_balaclava", Tiling.None, PeoplePainters.FaceBalaclava),
        new("balaclava", Tiling.Both, PeoplePainters.Balaclava),
        new("shadow_smock", Tiling.None, PeoplePainters.ShadowSmock),
        new("shadow_plates", Tiling.None, PeoplePainters.ShadowPlates),
        new("helmet_visor", Tiling.None, PeoplePainters.HelmetVisor),

        // RAID (R43)
        new("lift_lattice", Tiling.Both, RaidPainters.LiftLattice),
        new("lift_panel", Tiling.Across, RaidPainters.LiftPanel),
        new("sign_harrow", Tiling.None, RaidPainters.SignHarrow),
        new("subway_car", Tiling.Across, SubwayPainters.SubwayCar),
        new("subway_windows_glow", Tiling.Across, SubwayPainters.SubwayWindows),
        new("subway_front", Tiling.None, SubwayPainters.SubwayFront),
        new("tunnel_dark", Tiling.Both, SubwayPainters.TunnelDark),
        new("tunnel_brick", Tiling.Both, SubwayPainters.TunnelBrick),
        new("live_rail", Tiling.Across, SubwayPainters.LiveRail),
        new("vent_open", Tiling.None, SubwayPainters.VentOpen),
        new("sign_first", Tiling.None, () => SubwaySigns.StationName("LANTERN ROW", 0x1C3A5E, old: false)),
        new("sign_junction", Tiling.None, () => SubwaySigns.StationName("CUTLERS CROSS", 0x6A2420, old: false)),
        new("sign_lost", Tiling.None, () => SubwaySigns.StationName("ORCHARD END", 0x2C4A38, old: true)),
        new("sign_tickets", Tiling.None, () => SubwaySigns.StationName("TICKETS", 0x1C3A5E, old: false)),
        new("subway_map", Tiling.None, SubwaySigns.SubwayMap),
        new("poster_seaside", Tiling.None, SubwaySigns.PosterSeaside),
        new("poster_tea", Tiling.None, SubwaySigns.PosterTea),
        new("poster_zoo", Tiling.None, SubwaySigns.PosterZoo),
        new("poster_band", Tiling.None, SubwaySigns.PosterBand),
        new("poster_umbrella", Tiling.None, SubwaySigns.PosterUmbrella),
        new("notice_staff", Tiling.None, () => SubwaySigns.Notice("STAFF ONLY", "BEYOND", "THIS POINT")),
        new("notice_shut", Tiling.None, () => SubwaySigns.Notice("LAST TRAIN", "HAS GONE", "STATION SHUT")),
        new("ticket_machine", Tiling.None, SubwaySigns.TicketMachine),
        new("ticket_gate", Tiling.None, SubwaySigns.TicketGate),
        new("handprint", Tiling.None, SubwaySigns.Handprint),
        new("brass_bell", Tiling.None, SubwaySigns.BrassBell),
        new("notice_wires", Tiling.None, () => SubwaySigns.Notice("PLEASE MIND", "THE WIRES", "THEY ARE", "ONLY TINS")),
        new("notice_pemberton", Tiling.None, () => SubwaySigns.Notice("PEMBERTON", "WIRES ARE NOT", "FOR DRYING", "SOCKS")),
        new("notice_kettle", Tiling.None, () => SubwaySigns.Notice("THIS KETTLE", "IS NOT A", "PROTOTYPE", "LEAVE IT BE")),
        new("notice_bell", Tiling.None, () => SubwaySigns.Notice("RING ONCE", "THEN STAND", "CLEAR OF", "THE VENTS")),
        new("vest_orange", Tiling.None, SubwaySigns.VestOrange),
        new("slat_timber", Tiling.Both, ChambersPainters.SlatTimber),
        new("sign_stair_down", Tiling.None, ChambersPainters.SignStairDown),
        new("gold_leaf", Tiling.Both, ChambersPainters.GoldLeaf),
        new("emblem_council", Tiling.None, ChambersPainters.EmblemCouncil),
        new("door_ornate", Tiling.None, ChambersPainters.DoorOrnate),
        new("marble_dark", Tiling.Both, ChambersPainters.MarbleDark),
        new("maple_pale", Tiling.Both, ChambersPainters.MaplePale),
        new("desk_green", Tiling.Across, ChambersPainters.DeskGreen),
        new("booth_glass", Tiling.Across, ChambersPainters.BoothGlass),
        new("carpet_sea", Tiling.Both, ChambersPainters.CarpetSea),
        new("deck_p1", Tiling.None, () => RaidPainters.DeckName(1)),
        new("deck_p2", Tiling.None, () => RaidPainters.DeckName(2)),
        new("bay_line", Tiling.Both, RaidPainters.BayLine),
        new("server_rack", Tiling.Across, RaidPainters.ServerRack),
        new("guest_list", Tiling.None, RaidPainters.GuestList),
        new("wall_clock", Tiling.None, RaidPainters.WallClock),
        new("lockers", Tiling.Across, RaidPainters.Lockers),

        // STREETS (R42)
        new("housefront_brick", Tiling.Both, StreetsPainters.FrontBrick),
        new("housefront_stone", Tiling.Both, StreetsPainters.FrontStone),
        new("housefront_slab", Tiling.Both, StreetsPainters.FrontSlab),
        new("housefront_office", Tiling.Both, StreetsPainters.FrontOffice),
        new("housefront_base", Tiling.Across, StreetsPainters.FrontBase),
        new("tarmac_wet", Tiling.Both, StreetsPainters.TarmacWet),
        new("paving_wet", Tiling.Both, StreetsPainters.PavingWet),
        new("bus_side", Tiling.Across, StreetsPainters.BusSide),
        new("bus_red", Tiling.Both, StreetsPainters.BusRed),
        new("van_side", Tiling.Across, StreetsPainters.VanSide),
        new("car_side", Tiling.Across, StreetsPainters.CarSide),
        new("car_cabin", Tiling.Across, StreetsPainters.CarCabin),
        new("park_trees", Tiling.Across, StreetsPainters.ParkTrees),
        new("leaves_plane", Tiling.Both, StreetsPainters.LeavesPlane),
        new("phone_box", Tiling.None, StreetsPainters.PhoneBox),
        new("produce", Tiling.Both, StreetsPainters.Produce),
        new("shelf_goods", Tiling.Both, StreetsPainters.ShelfGoods),
        new("shelf_medicine", Tiling.Both, StreetsPainters.ShelfMedicine),
        new("zebra", Tiling.Across, StreetsPainters.Zebra),
        new("helipad_mark", Tiling.None, StreetsPainters.HelipadMark),
        new("heli_side", Tiling.Across, StreetsPainters.HeliSide),
        new("iron_green", Tiling.Both, StreetsPainters.IronGreen),
        new("news_rack", Tiling.Across, StreetsPainters.NewsRack),
        new("face_agent", Tiling.None, PeoplePainters.FaceAgent),
        new("coat_agent", Tiling.None, PeoplePainters.CoatAgent),
        new("coat_mac", Tiling.None, PeoplePainters.CoatMac),
        new("coat_rust", Tiling.None, PeoplePainters.CoatRust),
        new("coat_sky", Tiling.None, PeoplePainters.CoatSky),
        new("coat_berry", Tiling.None, PeoplePainters.CoatBerry),
        new("cloth_agent", Tiling.Both, PeoplePainters.ClothAgent),
        new("cloth_mac", Tiling.Both, PeoplePainters.ClothMac),
        new("cloth_rust", Tiling.Both, PeoplePainters.ClothRust),
        new("cloth_sky", Tiling.Both, PeoplePainters.ClothSky),
        new("cloth_berry", Tiling.Both, PeoplePainters.ClothBerry),
        new("van_cab", Tiling.Across, StreetsPainters.VanCab),
        new("van_seat", Tiling.Both, StreetsPainters.VanSeat),
        new("van_under", Tiling.Both, StreetsPainters.VanUnder),
        new("car_wheel", Tiling.None, StreetsPainters.CarWheel),
        new("awning_red", Tiling.Across, () => StreetsPainters.Awning(0x7A2C2A)),
        new("awning_green", Tiling.Across, () => StreetsPainters.Awning(0x2C5040)),
        new("shop_books", Tiling.None, () => StreetsPainters.Shop("BOOKS", 0x24402E, 0xD8C078, StreetsPainters.Goods.Rows, 4301)),
        new("shop_bread", Tiling.None, () => StreetsPainters.Shop("BREAD", 0x8A5A2A, 0xF0E0B0, StreetsPainters.Goods.Rounds, 4302)),
        new("shop_tailor", Tiling.None, () => StreetsPainters.Shop("TAILOR", 0x26262E, 0xC8B070, StreetsPainters.Goods.Dummies, 4303)),
        new("shop_records", Tiling.None, () => StreetsPainters.Shop("RECORDS", 0x7A2438, 0xF0E8D8, StreetsPainters.Goods.Rows, 4304)),
        new("shop_travel", Tiling.None, () => StreetsPainters.Shop("TRAVEL", 0x2A5A84, 0xF4E890, StreetsPainters.Goods.Screens, 4305)),
        new("shop_shut", Tiling.None, () => StreetsPainters.Shop("TO LET", 0x6A6A64, 0x2A2A2A, StreetsPainters.Goods.Shutter, 4306)),
        new("shop_shoes", Tiling.None, () => StreetsPainters.Shop("SHOES", 0x5A3428, 0xE8D8B8, StreetsPainters.Goods.Rounds, 4307)),
        new("shop_tv", Tiling.None, () => StreetsPainters.Shop("TV HIRE", 0x2E3E5A, 0xE8E8E8, StreetsPainters.Goods.Screens, 4308)),
        new("shop_flowers", Tiling.None, () => StreetsPainters.Shop("FLOWERS", 0x3E6A4A, 0xF4D8D8, StreetsPainters.Goods.Rounds, 4309)),
        new("shop_hats", Tiling.None, () => StreetsPainters.Shop("HATS", 0x4A3A5C, 0xE8D898, StreetsPainters.Goods.Dummies, 4310)),
    ];
}

/// <summary>Colour helpers shared by the painters.</summary>
internal static class Paints
{
    /// <summary>A colour from a hex number such as 0x6E8288.</summary>
    public static Rgba C(int hex) => new((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex);

    /// <summary>Shades of one colour from dark to light: a palette for one material.</summary>
    public static Rgba[] Ramp(Rgba colour, int steps = 5, float dark = 0.55f, float light = 1.25f)
    {
        Rgba[] ramp = new Rgba[steps];
        for (int i = 0; i < steps; i++)
        {
            ramp[i] = colour.Scaled(dark + (light - dark) * i / MathF.Max(1, steps - 1));
        }

        return ramp;
    }

    /// <summary>Several ramps and loose colours joined into one palette.</summary>
    public static Rgba[] Join(params Rgba[][] parts) => [.. parts.SelectMany(part => part)];

    /// <summary>
    /// A colour made patchy by cloud noise: wear, staining, weathering. A little grain is mixed in so that,
    /// once snapped to a palette, patches break up into speckle at their edges instead of hard-edged blobs.
    /// </summary>
    public static Rgba Worn(Rgba colour, int x, int y, int size, int cell, int seed, float amount = 0.16f) =>
        colour.Scaled(1f
            + amount * (Noise.Cloud(x, y, size, cell, seed) - 0.5f) * 2f
            + amount * 0.6f * (Noise.Grain(x, y, size, seed + 101) - 0.5f));
}
