using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// PLANE, the eleventh mission of Act Two (Gavin's own; R52): quietly through the hold of the Meridian's plane in flight, up
/// into its cabin, forward through three bays of men who fight from behind the seats, and on to a flight deck with nobody in it.
/// </summary>
/// <remarks>
/// X runs forward, to the nose; Z to starboard; Y up. The hold's floor is at 0 and the cabin's at <see cref="UpperY"/>. The stair
/// is under the middle of it: aft of its head is the cabin of whoever this belongs to, and forward of it are the three bays.
/// </remarks>
public static partial class Plane
{
    /// <summary>The bay name; the one where the player still has AIRPORT's grenade; and the pad the mission starts at.</summary>
    public const string Bay = "plane", GrenadeBay = "plane.grenade", StartPad = "bay.plane";

    /// <summary>How high the cabin's floor is over the hold's, and its ceiling.</summary>
    public const float UpperY = 4f, UpperTop = 6.5f;

    /// <summary>Ids of the rooms below, from the tail.</summary>
    public const string Ramp = "ramp", HoldAft = "hold.aft", RelayAft = "relay.aft", Waist = "hold.waist", HoldFore = "hold.fore", RelayFore = "relay.fore", StairFoot = "stair.foot", Avionics = "avionics";

    /// <summary>Ids of the rooms above, from the tail.</summary>
    public const string Bunks = "bunks", PassPort = "pass.port", PassStarboard = "pass.starboard", Cabin = "cabin", Crew = "crew", Landing = "landing",
        BayOne = "bay.one", Galley = "galley", BayTwo = "bay.two", Service = "service", BayThree = "bay.three", Vestibule = "vestibule", FlightDeck = "flight.deck";

    /// <summary>Half the width inside, above and below.</summary>
    private const float Half = 4.4f;

    /// <summary>Doors worked by something other than a hand, as points in plan.</summary>
    public static readonly Vector2 StairDoor = new(49.15f, 3.2f), DeckDoor = new(130.15f, 0f);

    /// <summary>The middle of the side door, on the floor, and half its width.</summary>
    public static readonly Vector3 SideDoor = new(114.5f, UpperY, Half);

    private const float SideDoorHalf = 0.95f;

    private static readonly RoomLook Freight = new("hold_ribs", "hold_floor", "hold_ribs");
    private static readonly RoomLook Cased = new("hull_plate", "hold_floor", "hull_plate");
    private static readonly RoomLook Seated = new("cabin_wall", "carpet_cabin", "cabin_roof");
    private static readonly RoomLook Stripped = new("cabin_wall", "hold_floor", "cabin_roof");
    private static readonly RoomLook Panelled = new("wall_panelled", "carpet_red", "joinery");
    private static readonly RoomLook Frame = new("door_frame", "deck_plate", "door_frame");
    private static readonly RoomLook Air = new("sky", "cloud_sea", "sky");

    private static readonly DoorDef Hatch = new(DoorKind.Slide, "hatch_steel", 0.6f, 3f);
    private static readonly DoorDef Panel = new(DoorKind.Swing, "door_panel", 0.6f, 3f);

    /// <summary>In the hold: red lamps, a few white, and room between them to be missed.</summary>
    private static RoomDef InHold(RoomDef room) => room with
    {
        Ambient = new Vector3(0.12f, 0.125f, 0.15f), Fog = new FogDef(new Vector3(0.025f, 0.03f, 0.04f), 14f, 70f), TextureMetres = 2.4f, LightCell = 1f, Echo = 0.35f, Hum = 0.8f, SceneryInside = true,
    };

    /// <summary>In the cabin: turned down for the night.</summary>
    private static RoomDef InCabin(RoomDef room) => room with
    {
        Ambient = new Vector3(0.3f, 0.29f, 0.31f), Fog = new FogDef(new Vector3(0.09f, 0.09f, 0.11f), 22f, 95f), TextureMetres = 2.5f, LightCell = 1.2f, Echo = 0.12f, Hum = 0.55f, SceneryInside = true,
    };

    private static RoomDef Outside(RoomDef room) => room with
    {
        OpenSky = true, Ambient = new Vector3(0.42f, 0.42f, 0.55f), Fog = new FogDef(new Vector3(0.36f, 0.3f, 0.36f), 120f, 390f), TextureMetres = 24f, LightCell = 20f,
    };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    /// <param name="problems">Whatever went wrong.</param>
    /// <param name="grenade">Whether the player still has the grenade they were handed in AIRPORT.</param>
    public static LevelDef Build(out IReadOnlyList<string> problems, bool grenade = false)
    {
        LevelBuilder b = new(Bay);
        BuildBelow(b);
        BuildAbove(b);
        List<CoverPostDef> posts = [];
        FurnishBelow(b);
        FurnishAbove(b);
        FurnishBays(b, posts);
        BuildPeople(b);
        BuildThings(b);
        BuildLights(b);
        b.Mission = Mission([.. posts], grenade);
        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            Sky = new SkyDef(new Vector3(0.015f, 0.03f, 0.1f), new Vector3(0.62f, 0.36f, 0.3f), CloudY + 0.3f, "cloud_sea", built.Sky.SkyTexture)
            {
                // Just over the ground of the rooms outside, and going by: near enough under the nose to be seen from the flight deck.
                SeaFlow = new Vector2(-CloudSpeed, 0f),

                // Lit from in front, pale and warm: any darker and it is a sea.
                SeaTint = new Vector3(1.75f, 1.5f, 1.4f),
            },
        };
    }

    /// <summary>Builds the level as it is without the grenade.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>How far under the plane the cloud is, in metres, and how fast it goes by, in metres a second. First guesses: skimming it, so that there is something to see out of the front.</summary>
    private const float CloudY = -7f, CloudSpeed = 32f;

    private static void BuildBelow(LevelBuilder b)
    {
        // The way in is shut behind you: the ramp, as AIRPORT left it, and then a hold wider than it.
        b.Box(Ramp, 0f, -2.6f, 9f, 2.6f, 0f, 2.9f, Freight, InHold);
        foreach (string bay in (string[])[Bay, GrenadeBay])
        {
            b.Pad("bay." + bay, Ramp, new Vector3(1.4f, 0f, 0f), FaceFore);
        }

        b.Box(HoldAft, 9f, -Half, 24f, Half, 0f, 3.4f, Freight, InHold);
        b.Link(Ramp, HoldAft);

        // Between the holds: the way through the middle, and a locker full of wiring that is another way round it.
        b.Box(Waist, 24.3f, -1.3f, 29f, 1f, 0f, 2.7f, Cased, InHold);
        b.Box(RelayAft, 24.3f, 1.3f, 29f, Half, 0f, 2.7f, Cased, InHold);
        b.Box(HoldFore, 29.3f, -Half, 44f, Half, 0f, 3.4f, Freight, InHold);
        b.Doorway(HoldAft, Waist, new Vector2(24.15f, -0.15f), 1.5f, 2.2f, Frame);
        b.Doorway(Waist, HoldFore, new Vector2(29.15f, -0.15f), 1.5f, 2.2f, Frame);
        b.Doorway(HoldAft, RelayAft, new Vector2(24.15f, 3.1f), 1.1f, 2.1f, Frame, Hatch);
        b.Doorway(RelayAft, HoldFore, new Vector2(29.15f, 3.1f), 1.1f, 2.1f, Frame, Hatch);

        b.Box(RelayFore, 44.3f, -Half, 49f, -1.4f, 0f, 2.7f, Cased, InHold);
        b.Box(StairFoot, 44.3f, -1.1f, 49f, Half, 0f, 2.7f, Cased, InHold);
        b.Box(Avionics, 49.3f, -Half, 56f, 0.4f, 0f, 2.7f, Cased, InHold);
        b.Doorway(HoldFore, RelayFore, new Vector2(44.15f, -3f), 1.1f, 2.1f, Frame, Hatch);
        // A hatch here too: what is done at the foot of the stair is not done in front of the man in the hold.
        b.Doorway(HoldFore, StairFoot, new Vector2(44.15f, 1.6f), 1.2f, 2.1f, Frame, Hatch);
        b.Doorway(StairFoot, Avionics, new Vector2(49.15f, -0.4f), 1.1f, 2.1f, Frame, Hatch);
    }

    private static void BuildAbove(LevelBuilder b)
    {
        // Up from the hold: a steep stair in its own shaft, with a door at the foot that somebody has to let go.
        IReadOnlyList<string> up = b.Steps("stair", new Vector2(49.3f, 2f), Vector2.UnitX, Vector2.UnitY, 2.4f, 16, 0.3f, 0f, UpperY / 16f, UpperTop, Cased, InHold);
        b.Doorway(StairFoot, up[0], StairDoor, 1.2f, 2.1f, Frame, Hatch with { Locked = true });
        b.Box(Landing, 54.1f, -Half, 62f, Half, UpperY, UpperTop, Seated, InCabin);
        b.Link(up[^1], Landing);

        // Aft: whoever this plane belongs to has the tail of it. A door to port and one to starboard, and his men's bunks behind.
        b.Box(Crew, 48.3f, -Half, 54.1f, 1.7f, UpperY, UpperTop, Seated, InCabin);
        b.Link(Crew, Landing);
        b.Box(Cabin, 36f, -2.7f, 48f, 2.7f, UpperY, UpperTop, Panelled, InCabin);
        b.Box(PassPort, 36f, -Half, 48f, -3f, UpperY, UpperTop, Seated, InCabin);
        b.Box(PassStarboard, 36f, 3f, 48f, Half, UpperY, UpperTop, Seated, InCabin);
        b.Box(Bunks, 28f, -Half, 35.7f, Half, UpperY, UpperTop, Stripped, InCabin);
        b.Doorway(Crew, PassPort, new Vector2(48.15f, -3.7f), 1.1f, 2.1f, Frame);
        b.Doorway(PassPort, Bunks, new Vector2(35.85f, -3.7f), 1.1f, 2.1f, Frame, Panel);
        b.Doorway(PassStarboard, Bunks, new Vector2(35.85f, 3.7f), 1.1f, 2.1f, Frame, Panel);
        b.Doorway(PassPort, Cabin, new Vector2(42.4f, -2.85f), 1.2f, 2.1f, Frame, Panel);
        b.Doorway(Cabin, PassStarboard, new Vector2(42.4f, 2.85f), 1.2f, 2.1f, Frame, Panel);

        // Forward: three bays, with a galley and a service bay between them, and two aisles all the way.
        b.Box(BayOne, 62.3f, -Half, 80f, Half, UpperY, UpperTop, Seated, InCabin);
        b.Box(Galley, 80.3f, -Half, 85f, Half, UpperY, UpperTop, Cased with { Floor = "floor_tiles" }, InCabin);
        b.Box(BayTwo, 85.3f, -Half, 102f, Half, UpperY, UpperTop, Seated with { Floor = "carpet_sea" }, InCabin);
        b.Box(Service, 102.3f, -Half, 106.5f, Half, UpperY, UpperTop, Cased with { Floor = "floor_tiles" }, InCabin);
        b.Box(BayThree, 106.8f, -Half, 126f, Half, UpperY, UpperTop, Stripped, InCabin);
        foreach ((string aft, string fore, float x) in ((string, string, float)[])[(Landing, BayOne, 62.15f), (BayOne, Galley, 80.15f), (Galley, BayTwo, 85.15f), (BayTwo, Service, 102.15f), (Service, BayThree, 106.65f)])
        {
            b.Doorway(aft, fore, new Vector2(x, -Aisle), 1.2f, 2.15f, Frame);
            b.Doorway(aft, fore, new Vector2(x, Aisle), 1.2f, 2.15f, Frame);
        }

        b.Box(Vestibule, 126.3f, -2.4f, 130f, 2.4f, UpperY, UpperTop, Cased, InCabin);
        b.Doorway(BayThree, Vestibule, new Vector2(126.15f, 0f), 1.4f, 2.15f, Frame);
        b.Box(FlightDeck, 130.3f, -2.4f, 136f, 2.4f, UpperY, UpperTop, Cased, InCabin);
        b.Doorway(Vestibule, FlightDeck, DeckDoor, 1.2f, 2.1f, Frame, Hatch with { Locked = true, HoldSeconds = 0f });

        // What is outside: from the flight deck, and through the side door when it goes.
        b.Box("glass.front", 136f, -2.2f, 136.3f, 2.2f, UpperY + 1.05f, UpperY + 2.1f, Frame, InCabin);
        b.Hatch(FlightDeck, "glass.front", UpperY + 2.1f);
        b.Box("air.front", 136.3f, -110f, 340f, 110f, CloudY, CloudY, Air, Outside);
        b.Hatch("glass.front", "air.front", UpperY + 2.1f);
        b.Glass("glass.front.pane", "glass.front", new Vector3(136.13f, UpperY + 1.05f, -2.2f), new Vector3(136.17f, UpperY + 2.1f, 2.2f));
        b.Box("side.frame", SideDoor.X - SideDoorHalf, Half, SideDoor.X + SideDoorHalf, Half + 0.35f, UpperY, UpperY + 2.1f, Frame, InCabin);
        b.Hatch(BayThree, "side.frame", UpperY + 2.1f);
        b.Box("air.side", 40f, Half + 0.35f, 136f, 200f, CloudY, CloudY, Air, Outside);
        b.Hatch("side.frame", "air.side", UpperY + 2.1f);
        b.Staged(SideDoorProp, "side.frame", new Vector3(SideDoor.X - SideDoorHalf - 0.02f, UpperY, Half + 0.1f), new Vector3(SideDoor.X + SideDoorHalf + 0.02f, UpperY + 2.12f, Half + 0.2f), "door_side", 2.1f);
    }

    /// <summary>The prop that is the side door.</summary>
    public const string SideDoorProp = "side.door";
}
