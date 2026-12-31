using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Everything that is not the hall: the back way in, the passages either side, the foyer; the basement under them;
// the lounge, the back gallery and the two wings of seats above; and the stairs between.
public static partial class Chambers
{
    /// <summary>The ground floor's rooms, from the back of the building to the front.</summary>
    public const string Street = "yard", Dock = "dock", Kitchen = "kitchen", Pantry = "pantry", ServiceTop = "service.top", WestPassage = "passage.w", EastPassage = "passage.e", Foyer = "foyer", EastLanding = "stair.ground";

    /// <summary>The basement's rooms.</summary>
    public const string ServiceFoot = "service.foot", CrossWest = "below.w", CrossMiddle = "below.m", CrossEast = "below.e", Link = "below.link", South = "below.south", CrisisRoom = "crisis", Supplies = "supplies", SwitchRoom = "switch",
        StaffOne = "staff.1", StaffTwo = "staff.2", Mess = "mess", StairFoot = "stair.foot";

    /// <summary>The upper floor's rooms.</summary>
    public const string StairTop = "stair.top", DelegatesLounge = "lounge", BackGallery = "gallery", WestWing = "wing.w", EastWing = "wing.e", WestEntry = "wing.w.entry", EastEntry = "wing.e.entry", Booth = "booth", Records = "records", WestTop = "west.top";

    /// <summary>Where each door that is let go stands, in plan: the crisis room's, the stair's up from below, and the foyer's two.</summary>
    public static readonly Vector2 CrisisDoor = new(0f, 26.2f), StairDoor = new(27.2f, 27.2f), FoyerDoorWest = new(-19.2f, 38f), FoyerDoorEast = new(19.2f, 38f);

    // Where the wings stop, short of the side doors under them; and the broadcasters' window, to one side of the great doors.
    private const float WingSouth = 30.6f, BoothX0 = 2f, BoothX1 = 10f;

    private static void BuildGround(LevelBuilder b)
    {
        b.Box(Street, -62f, 22f, -50.4f, 42f, GroundY, 5f, Yard, room => room with { OpenSky = true, Ambient = Night, LightCell = 2f, TextureMetres = 4f, Fog = new FogDef(City * 0.7f, 60f, 260f) });
        b.Box(Dock, -50f, 26f, -41.4f, 42f, GroundY, GroundTop, Works, Lit(0.24f));
        b.Box(Kitchen, -41f, 26f, -34.1f, 42f, GroundY, GroundTop, Kitchens, Lit(0.32f));
        b.Box(Pantry, -BlockX1, 27.6f, -BlockX0, 30.6f, GroundY, GroundTop, Kitchens, Lit(0.3f));
        b.Box(ServiceTop, -BlockX1, 16f, -BlockX0, 20f, GroundY, GroundTop, Service, Lit(0.28f));
        b.Box(WestPassage, -PassageX1, 10f, -PassageX0, 42f, GroundY, GroundTop, Marble, Lit(0.3f));
        b.Box(EastPassage, PassageX0, 10f, PassageX1, 42f, GroundY, GroundTop, Marble, Lit(0.3f));
        b.Box(Foyer, -19f, 34.4f, 19f, 42.4f, GroundY, GroundTop, Marble, Lit(0.3f));
        b.Box(EastLanding, BlockX0, 12.8f, BlockX1, 16.8f, GroundY, GroundTop, Service, Lit(0.28f));

        b.Pad(StartPad, Street, new Vector3(-58f, GroundY, 26f), 180f);
        b.Doorway(Street, Dock, new Vector2(-50.2f, 38f), 3f, 3f, Works, null);
        b.Doorway(Dock, Kitchen, new Vector2(-41.2f, 30f), 1.6f, 2.3f, Works, Steel with { Window = true });
        b.Doorway(Kitchen, Pantry, new Vector2(-33.9f, 29.1f), 1.4f, 2.3f, Kitchens, null);
        b.Doorway(Pantry, WestPassage, new Vector2(-27.2f, 29.1f), 1.4f, 2.3f, Service, Plain);
        b.Doorway(ServiceTop, WestPassage, new Vector2(-27.2f, 18f), 1.4f, 2.3f, Service, Steel);
        b.Doorway(WestPassage, Foyer, FoyerDoorWest, 2.2f, 2.6f, Marble, Held with { Texture = "door_panel" });
        b.Doorway(EastPassage, Foyer, FoyerDoorEast, 2.2f, 2.6f, Marble, Held with { Texture = "door_panel" });
        b.Doorway(EastLanding, EastPassage, new Vector2(27.2f, 14.8f), 1.4f, 2.3f, Service, Steel);

        Lamps(b, Dock, [-46f], [30f, 38f], GroundTop - 0.05f, Strip, 8f);
        Lamps(b, Kitchen, [-37.6f], [29f, 34f, 39f], GroundTop - 0.05f, Strip, 7f);
        Lamps(b, Pantry, [-30.6f], [29.1f], GroundTop - 0.05f, Strip, 5f);
        Lamps(b, ServiceTop, [-30.6f], [18f], GroundTop - 0.05f, Strip, 6f);
        Lamps(b, WestPassage, [-23.2f], [14f, 21f, 28f, 35f, 40f], GroundTop - 0.05f, Warm, 7f);
        Lamps(b, EastPassage, [23.2f], [14f, 21f, 28f, 35f, 40f], GroundTop - 0.05f, Warm, 7f);
        Lamps(b, Foyer, [-14f, -5f, 5f, 14f], [38.4f], GroundTop - 0.05f, Warm, 9f);
        Lamps(b, EastLanding, [30.6f], [14.8f], GroundTop - 0.05f, Strip, 6f);
        b.BareLamp("yard.lamp", Street, new Vector3(-51f, 3.6f, 38f), Warm, 13f, breakable: true);
    }

    private static void BuildBasement(LevelBuilder b)
    {
        b.Box(ServiceFoot, -BlockX1, 27.2f, -BlockX0, 31f, BaseY, BaseTop, Service, Lit(0.24f));
        b.Box(CrossWest, -27f, 26.4f, -10.4f, 30.4f, BaseY, BaseTop, Service, Lit(0.24f));
        b.Box(CrossMiddle, -10f, 26.4f, 10f, 30.4f, BaseY, BaseTop, Service, Lit(0.24f));
        b.Box(CrossEast, 10.4f, 26.4f, 27f, 30.4f, BaseY, BaseTop, Service, Lit(0.24f));
        b.Box(Link, -20f, 30.8f, -16f, 38f, BaseY, BaseTop, Works, Lit(0.18f));
        b.Box(South, -20f, 38.4f, 22f, 41.4f, BaseY, BaseTop, Works, Lit(0.18f));
        b.Box(CrisisRoom, -10f, 10f, 10f, 26f, BaseY, BaseTop, Crisis, Lit(0.26f));
        b.Box(Supplies, -18f, 10f, -10.4f, 18f, BaseY, BaseTop, Service, Lit(0.24f));
        b.Box(SwitchRoom, 10.4f, 10f, 18f, 18f, BaseY, BaseTop, Works, Lit(0.22f));
        b.Box(StaffOne, -26f, 18.4f, -18.6f, 26f, BaseY, BaseTop, Office, Lit(0.26f));
        b.Box(StaffTwo, -8f, 30.8f, 2f, 38f, BaseY, BaseTop, Office, Lit(0.26f));
        b.Box(Mess, 11f, 30.8f, 21f, 38f, BaseY, BaseTop, Office, Lit(0.26f));
        b.Box(StairFoot, BlockX0, 24f, BlockX1, 28f, BaseY, BaseTop, Service, Lit(0.24f));

        b.Doorway(ServiceFoot, CrossWest, new Vector2(-27.2f, 29f), 1.4f, 2.3f, Service, Steel with { Window = true });
        b.Doorway(CrossWest, CrossMiddle, new Vector2(-10.2f, 28.4f), 1.8f, 2.4f, Service, Steel with { Window = true });
        b.Doorway(CrossMiddle, CrossEast, new Vector2(10.2f, 28.4f), 1.8f, 2.4f, Service, Steel with { Window = true });
        b.Doorway(CrossMiddle, CrisisRoom, CrisisDoor, 1.8f, 2.4f, Service, Steel with { Locked = true, Texture = "door_blast" });
        b.Doorway(CrisisRoom, Supplies, new Vector2(-10.2f, 14f), 1.4f, 2.3f, Crisis, Steel);
        b.Doorway(CrisisRoom, SwitchRoom, new Vector2(10.2f, 14f), 1.4f, 2.3f, Crisis, Steel);
        b.Doorway(CrossWest, StaffOne, new Vector2(-22f, 26.2f), 1.2f, 2.2f, Office, Plain);
        b.Doorway(CrossMiddle, StaffTwo, new Vector2(-3f, 30.6f), 1.2f, 2.2f, Office, Plain);
        b.Doorway(CrossEast, Mess, new Vector2(16f, 30.6f), 1.2f, 2.2f, Office, Plain);
        b.Doorway(CrossWest, Link, new Vector2(-18f, 30.6f), 1.4f, 2.3f, Works, Steel);
        b.Doorway(Link, South, new Vector2(-18f, 38.2f), 1.8f, 2.4f, Works, null);
        b.Doorway(StaffTwo, South, new Vector2(-3f, 38.2f), 1.2f, 2.2f, Works, Plain);
        b.Doorway(Mess, South, new Vector2(16f, 38.2f), 1.2f, 2.2f, Works, Plain);
        b.Doorway(CrossEast, StairFoot, StairDoor, 1.4f, 2.3f, Service, Held);

        float up = BaseTop - 0.05f;
        Lamps(b, ServiceFoot, [-30.6f], [29f], up, Strip, 6f);
        Lamps(b, CrossWest, [-24f, -18f, -12.6f], [28.4f], up, Strip, 6f);
        Lamps(b, CrossMiddle, [-6f, 0f, 6f], [28.4f], up, Strip, 6f);
        Lamps(b, CrossEast, [13f, 19f, 24f], [28.4f], up, Strip, 6f);
        Lamps(b, Link, [-18f], [34.4f], up, Strip, 6f);
        Lamps(b, South, [-12f, 2f, 16f], [39.9f], up, Strip, 7f);
        Lamps(b, CrisisRoom, [-6f, 0f, 6f], [13f, 18f, 23f], up, Strip, 6.5f);
        Lamps(b, Supplies, [-14.2f], [12.4f, 15.8f], up, Strip, 6f);
        Lamps(b, SwitchRoom, [14.2f], [14f], up, Strip, 8f);
        Lamps(b, StaffOne, [-22.3f], [20.4f, 24f], up, Strip, 6f);
        Lamps(b, StaffTwo, [-5.4f, -0.6f], [34.4f], up, Strip, 6f);
        Lamps(b, Mess, [13.4f, 18.6f], [34.4f], up, Warm, 6f);
        Lamps(b, StairFoot, [30.6f], [26f], up, Strip, 6f);
    }

    /// <summary>Where the door at the head of the west stair is.</summary>
    public static readonly Vector2 WestTopDoor = new(-27.2f, 40f);

    private static void BuildUpper(LevelBuilder b)
    {
        b.Box(StairTop, BlockX0, 24f, BlockX1, 28f, UpperY, UpperTop, Service, Lit(0.26f));
        b.Box(DelegatesLounge, BlockX0, 28.4f, 42f, 42f, UpperY, UpperTop, Lounge, Lit(0.3f));
        b.Box(BackGallery, -27f, 38f, 27f, 42f, UpperY, UpperTop, Gallery, Lit(0.26f));
        b.Box(WestWing, -27f, 16f, -19f, WingSouth, UpperY, 10f, Gallery, room => Lit(0.24f)(room) with { RailTexture = "maple_pale", RailHeight = 0.95f });
        b.Box(EastWing, 19f, 16f, 27f, WingSouth, UpperY, 10f, Gallery, room => Lit(0.24f)(room) with { RailTexture = "maple_pale", RailHeight = 0.95f });
        // The way into each wing stands clear of the hall, over the side doors: a wall has one opening at any place along it.
        b.Box(WestEntry, -27f, WingSouth, -19.4f, 37.6f, UpperY, UpperTop, Gallery, Lit(0.24f));
        b.Box(EastEntry, 19.4f, WingSouth, 27f, 37.6f, UpperY, UpperTop, Gallery, Lit(0.24f));
        b.Link(WestWing, WestEntry);
        b.Link(EastWing, EastEntry);
        b.Box(Booth, BoothX0, 34f, BoothX1, 37.6f, UpperY, UpperTop, Crisis, room => Lit(0.24f)(room) with { RailTexture = "metal_panel", RailHeight = 1f });
        b.Box(Records, -8f, 42.4f, 4f, 50f, UpperY, UpperTop, Office, Lit(0.28f));
        b.Box(WestTop, -BlockX1, 37.8f, -BlockX0, 42f, UpperY, UpperTop, Service, Lit(0.26f));

        b.Doorway(StairTop, DelegatesLounge, new Vector2(30.6f, 28.2f), 1.8f, 2.4f, Service, Steel with { Window = true });
        b.Doorway(DelegatesLounge, BackGallery, new Vector2(27.2f, 40f), 1.8f, 2.4f, Lounge, Plain);
        b.Doorway(BackGallery, EastEntry, new Vector2(23f, 37.8f), 1.6f, 2.4f, Gallery, Plain);
        b.Doorway(BackGallery, WestEntry, new Vector2(-23f, 37.8f), 1.6f, 2.4f, Gallery, Plain);
        b.Doorway(BackGallery, Booth, new Vector2(6f, 37.8f), 1.2f, 2.3f, Gallery, Plain);
        b.Doorway(BackGallery, Records, new Vector2(-2f, 42.2f), 1.2f, 2.3f, Gallery, Plain);

        // Held shut by the building's power until it goes: not a way up from the kitchens, but one there and back after that.
        b.Doorway(BackGallery, WestTop, WestTopDoor, 1.4f, 2.3f, Gallery, Held);

        Lamps(b, StairTop, [30.6f], [26f], UpperTop - 0.05f, Strip, 6f);
        Lamps(b, DelegatesLounge, [31f, 38f], [32f, 38.4f], UpperTop - 0.05f, Warm, 8f);
        Lamps(b, BackGallery, [-22f, -13f, -4f, 5f, 14f, 22f], [40f], UpperTop - 0.05f, Warm, 7f);
        Lamps(b, WestWing, [-24f], [19.4f, 27f], 9.95f, Warm, 9f);
        Lamps(b, WestEntry, [-23f], [34f], UpperTop - 0.05f, Warm, 7f);
        Lamps(b, EastWing, [24f], [19.4f, 27f], 9.95f, Warm, 9f);
        Lamps(b, EastEntry, [23f], [34f], UpperTop - 0.05f, Warm, 7f);
        Lamps(b, Booth, [6f], [36f], UpperTop - 0.05f, Strip, 6f);
        Lamps(b, Records, [-5f, 1f], [46.2f], UpperTop - 0.05f, Strip, 7f);
        Lamps(b, WestTop, [-30.6f], [40f], UpperTop - 0.05f, Strip, 6f);
    }

    private static void BuildStairs(LevelBuilder b)
    {
        Vector2 north = -Vector2.UnitY, south = Vector2.UnitY, east = Vector2.UnitX;

        // Down from the kitchens' end to the basement.
        Flight(b, "service", new Vector2(-BlockX1, 20f), south, GroundY - 0f, -Rise, GroundTop, ServiceTop, ServiceFoot);

        // Up from the basement in the east, by way of the ground, to the upper floor.
        Flight(b, "public.1", new Vector2(BlockX0, 24f), north, BaseY, Rise, GroundTop, StairFoot, EastLanding);
        Flight(b, "public.2", new Vector2(BlockX1 - StairWide, 16.8f), south, GroundY, Rise, UpperTop, EastLanding, StairTop);

        // And down again in the west, by the pantry.
        Flight(b, "west", new Vector2(-BlockX0 - StairWide, 30.6f), south, GroundY, Rise, UpperTop, Pantry, WestTop);

        void Flight(LevelBuilder to, string id, Vector2 corner, Vector2 along, float baseY, float rise, float ceiling, string from, string onto)
        {
            IReadOnlyList<string> steps = to.Steps(id, corner, along, east, StairWide, StairSteps, Tread, baseY, rise, ceiling, Service, Lit(0.22f));
            to.Link(from, steps[0]);
            to.Link(steps[^1], onto);
            Vector2 middle = corner + along * (StairRun / 2f) + east * (StairWide / 2f);
            to.Lamp($"{id}.lamp", steps[StairSteps / 2], new Vector3(middle.X, ceiling - 0.05f, middle.Y), Strip, 8f);
        }
    }
}