using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// COMMAND, Act Three's third mission (R69): the Meridian's training outpost beside the works, in the same hour as FACTORY and from Eagle's
/// side. In by the air vents, then loud through the school and the offices, doing Sparrow's favours on the way, to the mainframe and out by the front.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up, and every floor is at 0 but the vents', which is <see cref="VentY"/>, and the muster hall's, which is a little
/// under. The way goes north through the school, east across the offices, south past the muster hall to the mainframe, and west and south
/// to the front door, so that it ends beside where it began and nothing has to be walked twice.
/// </para>
/// <para>
/// The vents have no floor over a room: they run beside rooms with higher ceilings than most, and look down into them through grilles.
/// </para>
/// <para>
/// The vents and the training hall are in <c>Command.Vents.cs</c>; the school and the offices in <c>Command.School.cs</c>; the gallery, the
/// mainframe and the way out in <c>Command.Core.cs</c>; who is there in <c>Command.People.cs</c>; what there is to do in <c>Command.Mission.cs</c>.
/// </para>
/// </remarks>
public static partial class Command
{
    /// <summary>The level's one-word name, and the pad it starts at.</summary>
    public const string Bay = "command", StartPad = "bay.command";

    /// <summary>Bays that start part-way along, for trying a stretch: the same level.</summary>
    public static IReadOnlyList<string> StageBays { get; } = ["command.hall", "command.school", "command.offices", "command.gallery", "command.mainframe", "command.out"];

    /// <summary>The vents, in the order they are come to.</summary>
    public const string VentOne = "vent.1", VentTwo = "vent.2";

    /// <summary>The rooms the vents look into.</summary>
    public const string Canteen = "canteen", Armoury = "armoury", Bunks = "bunks", Training = "training";

    /// <summary>The passage behind the hall, and the school.</summary>
    public const string Passage = "passage", Briefing = "briefing", School = "school", Classroom = "classroom", Lockers = "lockers";

    /// <summary>The offices, and what is off them.</summary>
    public const string Offices = "offices", Breakout = "breakout", Records = "records";

    /// <summary>The way past the muster hall, and the hall.</summary>
    public const string Gallery = "gallery", Muster = "muster";

    /// <summary>The racks, the mainframe's own room, and where men come to it from.</summary>
    public const string Racks = "racks", Core = "core", Ready = "ready";

    /// <summary>The way out.</summary>
    public const string WayOut = "way", Security = "security", Lobby = "lobby", Front = "front";

    /// <summary>Heights, in metres: the vents' floor and ceiling, the rooms they look into, the hall, and the muster hall's floor.</summary>
    public const float VentY = 3f, VentTop = 4.3f, OverlookedHigh = 4.3f, HallHigh = 7f, MusterY = -1.2f;

    private const int North = LevelBuilder.North, East = LevelBuilder.East, South = LevelBuilder.South, West = LevelBuilder.West;
    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;
    private const string FromSecret = "secret", FromCovert = "covert";

    private static readonly RoomLook Graphite = new("command_wall", "command_floor", "command_ceiling"), Plain = new("command_wall", "floor_tiles", "ceiling_panels"), HallLook = new("command_wall", "concrete_floor", "clean_ceiling"),
        Tin = new("metal_panel", "metal_panel", "metal_panel"), OutLook = new("works_outside", "desert_ground", "works_outside"), Frame = new("door_frame", "command_floor", "door_frame");

    private static readonly Vector3 ScreenLamp = new(0.95f, 1.35f, 1.85f), WhiteLamp = new(1.3f, 1.4f, 1.55f), WarmLamp = new(1.1f, 0.86f, 0.56f), RedLamp = new(1.3f, 0.2f, 0.12f), HallLamp = new(1.05f, 1.02f, 0.95f);

    /// <summary>The same day in the same desert as FACTORY's.</summary>
    private static readonly Vector3 Day = new(0.9f, 0.86f, 0.78f), Overhead = new(0.16f, 0.36f, 0.68f), Horizon = new(0.8f, 0.76f, 0.68f);

    private static readonly DoorDef Slides = new(DoorKind.Slide, "door_side", OpenSeconds: 0.5f, HoldSeconds: 4f), Swings = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.6f),
        FrontDoor = new(DoorKind.Slide, "door_side", OpenSeconds: 0.8f, HoldSeconds: 0f);

    /// <summary>The last grille, which is loose once the alarms are cut and is kicked out from inside: nobody climbs back.</summary>
    private static readonly DoorDef LooseGrille = new(DoorKind.Swing, "vent_grille", OpenSeconds: 0.25f, HoldSeconds: 0f, Locked: true);

    /// <summary>The way out of the mainframe's room, which is shut to everybody until the copy is made.</summary>
    private static readonly DoorDef Held = new(DoorKind.Slide, "door_blast", OpenSeconds: 1f, HoldSeconds: 0f, Locked: true);

    /// <summary>What every room's own light is multiplied by: the one number for a brighter place or a darker one. Up from 1, at which the offices could not be fought in.</summary>
    private const float Lift = 1.7f;

    /// <summary>Where those two are.</summary>
    public static Vector2 GrilleDoor => new(14f, -20.125f);

    /// <inheritdoc cref="GrilleDoor"/>
    public static Vector2 OutDoor => new(51.85f, -15.7f);

    /// <summary>The door from the gallery on to the racks, which is held while the squads leave.</summary>
    public static Vector2 RacksDoor => new(58.3f, -41.85f);

    /// <summary>Indoors: dim between the lamps, for a place lit by its screens, and light enough to fight in.</summary>
    /// <param name="light">How light it is against the rest of the place; <see cref="Lift"/> does the rest.</param>
    /// <param name="metres">What one repeat of its textures covers.</param>
    /// <param name="hum">How loud the building is in it.</param>
    private static Func<RoomDef, RoomDef> Inside(float light = 0.24f, float metres = 2.4f, float hum = 0.2f) => room => room with
    {
        Ambient = new Vector3(0.92f, 0.98f, 1.1f) * (light * Lift), Fog = new FogDef(new Vector3(0.14f, 0.17f, 0.22f), 30f, 150f), TextureMetres = metres, Hum = hum, SceneryInside = true,
    };

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        List<string> trouble = [];
        BuildVents(b, trouble);
        BuildHall(b, trouble);
        BuildSchool(b, trouble);
        BuildOffices(b, trouble);
        BuildGallery(b, trouble);
        BuildCore(b, trouble);
        BuildWayOut(b, trouble);
        BuildPeople(b);
        BuildThings(b);
        b.Mission = TheMission();

        problems = [.. b.Problems, .. trouble];
        LevelDef built = b.Build();
        return built with { Sky = new SkyDef(Overhead, Horizon, -0.06f, "desert_ground", built.Sky.SkyTexture) { Ridge = "desert_ridge" } };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>A way through a wall; said if it could not be cut.</summary>
    private static void Cut(LevelBuilder b, List<string> trouble, string from, string to, float x, float z, float wide = 1.2f, float high = 2.1f, DoorDef? door = null)
    {
        if (b.Doorway(from, to, new Vector2(x, z), wide, high, Frame, door).Count == 0)
        {
            trouble.Add($"No way could be cut from '{from}' to '{to}'.");
        }
    }

    /// <summary>A locker tall enough to shut somebody in, which its id says it is.</summary>
    private static void Locker(LevelBuilder b, string room, float x0, float z0, float x1, float z1, int number = 1) =>
        b.Prop($"{room}.locker.{number}", room, new Vector3(x0, 0f, z0), new Vector3(x1, 2f, z1), "lockers", 2f);

    /// <summary>Somebody's desk: a screen on it that lights what is round it, and enough of it to get behind.</summary>
    private static RoomFitter Desk(RoomFitter room, float x0, float z0, float x1, float z1) =>
        room.Solid(x0, z0, x1, z1, 1.1f, "command_desk", 1.1f).Show((x0 + x1) / 2f - 0.35f, (z0 + z1) / 2f - 0.05f, (x0 + x1) / 2f + 0.35f, (z0 + z1) / 2f + 0.05f, 1.1f, 1.55f, "monitors", 0.5f);
}
