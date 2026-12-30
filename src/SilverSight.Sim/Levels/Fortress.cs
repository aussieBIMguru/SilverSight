using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// FORTRESS, Act Two's fourteenth mission (Gavin's own; R55): a walled villa on an island off Italy, taken by force at night. Up its
/// terraces from the sea, past guns that work themselves; the power cut; in beside an assault team; a hidden lift; a white laboratory full
/// of tanks that must not be hit; and all the way back to the boat.
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up. The sea is to the south and the ground goes up northwards in four steps to the villa. The laboratory lies
/// under it all, so its rooms share their places in plan with the house's. This file lays the terraces, <c>Fortress.Villa.cs</c> the house,
/// <c>Fortress.Lab.cs</c> what is underneath, <c>Fortress.People.cs</c> who is there, and <c>Fortress.Mission.cs</c> what there is to do.
/// </remarks>
public static partial class Fortress
{
    /// <summary>The bay name, and the pad the mission starts at.</summary>
    public const string Bay = "fortress", StartPad = "bay.fortress";

    /// <summary>The heights: the jetty, the four terraces, the laboratory, and the sea.</summary>
    public const float JettyY = 0f, GardenY = 2.8f, CourtY = 5.6f, MiddleY = 8.4f, VillaY = 11.2f, LabY = -14.8f, SeaY = -1.2f;

    /// <summary>Ids of what is under the sky, in the order it is come to. The edge is the part of the upper terrace that looks down on the middle one.</summary>
    public const string Landing = "landing", Garden = "garden", GateCourt = "court.gate", GunCourt = "court.guns", Middle = "terrace.middle", Upper = "terrace.upper", UpperEdge = "terrace.edge";

    /// <summary>The generator house, off the middle terrace.</summary>
    public const string Generators = "generators";

    /// <summary>The flights of steps, from the bottom: up from the jetty, to the guns, to the middle terrace, and the two to the villa.</summary>
    public const string SeaSteps = "steps.sea", GunSteps = "steps.guns", MiddleSteps = "steps.middle", WestSteps = "steps.west", EastSteps = "steps.east";

    /// <summary>The two iron gates at the foot of the last steps, as points in plan: held shut by the power.</summary>
    public static readonly Vector2 WestGate = new(6.8f, 40f), EastGate = new(33.2f, 40f);

    /// <summary>Steps to a flight, how deep each is and how high.</summary>
    private const int StepsToAFlight = 14;

    private const float Tread = 0.35f, Rise = 0.2f, FlightLong = StepsToAFlight * Tread;

    /// <summary>Where each piece of ground ends to the north, so that the flights between them meet it.</summary>
    private const float JettyNorth = 112f, GardenSouth = JettyNorth - FlightLong, GardenNorth = 86f, CourtSouth = GardenNorth - FlightLong, CourtNorth = 64f,
        MiddleSouth = CourtNorth - FlightLong, MiddleNorth = 40f, UpperSouth = MiddleNorth - FlightLong, VillaFront = 18f;

    private static readonly RoomLook Quay = new("sandstone_blocks", "sandstone_flags", "sandstone_blocks");
    private static readonly RoomLook Paved = new("sandstone_blocks", "sandstone_flags", "sandstone_blocks");
    private static readonly RoomLook Court = new("marble_wall", "floor_marble", "marble_wall");
    private static readonly RoomLook Plant = new("concrete_wall", "concrete_floor", "ceiling_panels");
    private static readonly RoomLook Stone = new("sandstone_blocks", "sandstone_flags", "sandstone_blocks");

    private static readonly DoorDef Gate = new(DoorKind.Swing, "gate_iron", 0.9f, 0f, Locked: true, Window: true);
    private static readonly DoorDef Steel = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f);

    /// <summary>The light on pale stone on a warm clear night, and what the distance fades to. First guesses.</summary>
    public static readonly Vector3 Night = new(0.32f, 0.34f, 0.46f);

    private static readonly Vector3 NightAir = new(0.045f, 0.055f, 0.1f), LampLight = new(1.25f, 0.9f, 0.5f), WorkLight = new(0.95f, 1.0f, 0.9f), RedLight = new(3.2f, 0.42f, 0.24f);

    /// <summary>Under the sky.</summary>
    private static RoomDef Outside(RoomDef room) => room with
    {
        OpenSky = true, Ambient = Night, Fog = new FogDef(NightAir, 60f, 620f), LightCell = 2.4f, SceneryCell = 8f, TextureMetres = 3f, RailTexture = "balustrade", RailHeight = 1.05f, SeenFromAbove = true,
    };

    /// <summary>Under the sky, with a balustrade along some sides.</summary>
    private static Func<RoomDef, RoomDef> Overlooking(params int[] rails) => room => Outside(room) with { RailEdges = rails };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildTerraces(b);
        BuildVilla(b);
        BuildLab(b);
        string[] litWindows = FurnishOutside(b);
        FurnishHouse(b);
        PanelMusicRoom(b);
        FurnishLab(b);
        BuildFilmSets(b);
        BuildEmergencyLamps(b);
        BuildThings(b);
        BuildPeople(b);
        DroneGunDef[] guns = BuildGuns(b);

        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            Mission = Mission(guns, [.. litWindows, DeskLampLit], b.RoomIds),
            Speedboats = [new SpeedboatDef(Boat, 90f)],
            Sky = new SkyDef(new Vector3(0.025f, 0.035f, 0.085f), NightAir, SeaY, "sea", built.Sky.SkyTexture) { SeaTint = new Vector3(0.2f, 0.25f, 0.4f) },
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    private static void BuildTerraces(LevelBuilder b)
    {
        const float west = 0f, east = 40f;

        // The jetty, and the steps up from it through the sea wall.
        // Its south side is three edges: a rail with a way cut in it is a wall for all the rest of its length, so the gap for the plank is an
        // edge of its own.
        b.Box(Landing, 12f, JettyNorth, 28f, JettySouth, JettyY, GardenY, Quay, room => Outside(room) with
        {
            Outline = [new(12f, JettyNorth), new(28f, JettyNorth), new(28f, JettySouth), new(PlankEast, JettySouth), new(PlankWest, JettySouth), new(12f, JettySouth)], RailEdges = [1, 2, 4, 5],
        });
        b.Pad(StartPad, Landing, new Vector3(20f, JettyY, 119f), 0f);
        Flight(b, SeaSteps, 17f, JettyNorth, 6f, JettyY, Landing, Garden, () =>
            b.Box(Garden, west, GardenNorth, east, GardenSouth, GardenY, CourtY, Paved, room => Outside(room) with
            {
                // As the jetty: the head of the steps is an edge of its own, between two lengths of balustrade.
                Outline = [new(west, GardenNorth), new(east, GardenNorth), new(east, GardenSouth), new(23f, GardenSouth), new(17f, GardenSouth), new(west, GardenSouth)], RailEdges = [1, 2, 4, 5],
            }));

        // The guns' two courts, walled as high as a house: one gun by itself first, and then the rest of them.
        Flight(b, GunSteps, 32f, GardenNorth, 4f, GardenY, Garden, GateCourt, () => b.Box(GateCourt, 28f, 72f, east, CourtSouth, CourtY, CourtTop, Court, Outside));
        b.Box(GunCourt, 2f, CourtNorth, 27.7f, CourtSouth, CourtY, CourtTop, Court, Outside);
        b.Doorway(GateCourt, GunCourt, new Vector2(27.85f, 75f), 2.6f, 3f, Court);

        // The middle terrace, with the generator house off the end of it.
        Flight(b, MiddleSteps, 4f, CourtNorth, 4f, CourtY, GunCourt, Middle, () =>
            b.Box(Middle, west, MiddleNorth, east, MiddleSouth, MiddleY, VillaY, Paved, Overlooking(LevelBuilder.West)));
        b.Box(Generators, 40.3f, 44f, 51f, 54f, MiddleY, MiddleY + 3.4f, Plant, room => room with
        {
            Ambient = new Vector3(0.24f, 0.25f, 0.24f), Fog = new FogDef(NightAir, 16f, 80f), Hum = 0.8f, SceneryInside = true, LightCell = 1.5f,
        });
        b.Doorway(Middle, Generators, new Vector2(40.15f, 49f), 1.5f, 2.3f, Stone, Steel);

        // The villa's own terrace, with a flight at either end behind an iron gate.
        b.Box(Upper, west, VillaFront, east, UpperSouth, VillaY, VillaY + 3f, Paved, Overlooking(LevelBuilder.East, LevelBuilder.West));
        // Between the two flights, with the thickness of their walls left at either side.
        b.Box(UpperEdge, 8f + WallClear * 2f + WallThick, UpperSouth, 32f - WallClear * 2f - WallThick, MiddleNorth, VillaY, VillaY + 1f, Paved, Outside);
        b.Link(Upper, UpperEdge);
        b.Link(Middle, UpperEdge, fence: true);
        Flight(b, WestSteps, 5.6f, MiddleNorth, 2.4f, MiddleY, Middle, Upper, null, Gate);
        Flight(b, EastSteps, 32f, MiddleNorth, 2.4f, MiddleY, Middle, Upper, null, Gate);
    }

    /// <summary>How high the guns' courts are walled: above the heads of anybody on the terrace behind.</summary>
    private const float CourtTop = MiddleY + 2.4f;

    /// <summary>
    /// A flight of steps going up northwards from one piece of ground to the next.
    /// </summary>
    /// <param name="from">The ground it goes up from, which is there already.</param>
    /// <param name="onto">The ground it comes out on: laid by <paramref name="lay"/>, or there already where that is null.</param>
    /// <param name="gate">A door across the foot of it, or null.</param>
    private static void Flight(LevelBuilder b, string id, float x, float z, float width, float baseY, string from, string onto, Action? lay, DoorDef? gate = null)
    {
        IReadOnlyList<string> steps = b.Steps(id, new Vector2(x, z), -Vector2.UnitY, Vector2.UnitX, width, StepsToAFlight, Tread, baseY, Rise, baseY + StepsToAFlight * Rise + 1f, Stone, Outside);
        lay?.Invoke();
        b.Link(from, steps[0], gate);
        b.Link(steps[^1], onto);
    }
}
