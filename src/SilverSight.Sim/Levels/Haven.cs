using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// HAVEN, Act Two's sixteenth mission and its last (Gavin's own; R57): down through the Meridian's shelter against a clock, to a missile at
/// each of three storeys; the lowest chamber, and Stroud; and all the way back up against another clock, to a plane.
/// </summary>
/// <remarks>
/// X runs east, Z south, Y up, and 0 is the ground outside. In the middle is the <b>well</b>, one room 34 m tall with trees at the bottom. A
/// single turn of landings, terraces and stairs goes round it, 7 m lower at each corner: north-east at the top, then south-east, south-west,
/// north-west, and north-east again at the bottom. Nothing in the turn is over anything else that is seen, so it can be looked down into from
/// any terrace. On the way down only the first side of it is open. The way from each corner to the next is out along a corridor, down through
/// a launch cylinder, and back in one storey lower. On the way up the cylinders have burnt out and the shutters have failed, and the way is
/// the turn itself, but for the west side, which has come down: there it is through the residences.
/// <para>
/// This file has the names and the numbers; <c>Haven.Atrium.cs</c> the well and what is round it, <c>Haven.Cylinders.cs</c> the corridors and
/// the missiles, <c>Haven.Airfield.cs</c> the plane and the ground it leaves from, <c>Haven.Furnish.cs</c> what stands in it all,
/// <c>Haven.Wreck.cs</c> what the launch does to it, <c>Haven.People.cs</c> who is there, and <c>Haven.Mission.cs</c> what there is to do.
/// </para>
/// </remarks>
public static partial class Haven
{
    /// <summary>The bay name, and the pad the mission starts at.</summary>
    public const string Bay = "haven", StartPad = "bay.haven";

    /// <summary>How far down each of the four storeys below the top is.</summary>
    public const float First = -7f, Second = -14f, Third = -21f, Bottom = -28f;

    /// <summary>Half the width of the well, and from its middle to the outside of the turn round it; from a floor to its ceiling; and the well's own ceiling.</summary>
    public const float In = 12f, Out = 17f, High = 3.4f, Dome = 6f;

    // A step of a flight: 0.2 down on a tread of 0.3, and so many to a storey.
    private const float Rise = 0.2f, Tread = 0.3f;
    private const int Risers = 35;

    /// <summary>Just inside the doors the mission before ended at; the top of the turn; and the well.</summary>
    public const string Lock = "lock", Lobby = "lobby", Well = "well";

    /// <summary>The four corners below the top, in the order they are come to.</summary>
    public const string CornerOne = "corner.se", CornerTwo = "corner.sw", CornerThree = "corner.nw", CornerFour = "corner.ne";

    /// <summary>The terraces that look into the well, and the pieces of them that don't.</summary>
    public const string TerraceEast = "terrace.e", TerraceSouth = "terrace.s", TerraceSouthEnd = "terrace.s.end", TerraceWest = "terrace.w", TerraceWestEnd = "terrace.w.end", TerraceNorth = "terrace.n", TerraceNorthEnd = "terrace.n.end";

    /// <summary>The way into the well's floor.</summary>
    public const string Foot = "foot";

    /// <summary>The three booths, the passage behind them, and the three rooms men come in from.</summary>
    public const string BoothOne = "booth.1", BoothTwo = "booth.2", BoothThree = "booth.3", RunEast = "run.e", RunSouth = "run.s", RunWest = "run.w", ReadyNorth = "ready.n", ReadySouth = "ready.s", ReadyWest = "ready.w";

    /// <summary>The residences the climb goes round by, low and high.</summary>
    public const string ResidenceLow = "home.low", ResidenceHigh = "home.high";

    /// <summary>The first corridor, off the south-east corner, and what is off it.</summary>
    public const string HallOne = "one.hall", Offices = "one.offices", Mess = "one.mess", StubOne = "one.stub", BackOneA = "one.back.a", BackOneB = "one.back.b";

    /// <summary>The second, off the south-west.</summary>
    public const string HallTwo = "two.hall", Garden = "two.garden", StubTwo = "two.stub", BackTwoA = "two.back.a", BackTwoB = "two.back.b";

    /// <summary>The third, off the north-west.</summary>
    public const string HallThree = "three.hall", Plant = "three.plant", Laboratory = "three.lab", StubThree = "three.stub", TunnelTop = "three.tunnel.top", TunnelFoot = "three.tunnel.foot", BackThreeA = "three.back.a", BackThreeB = "three.back.b";

    /// <summary>The doors in plan that let go, or shut, as things are done.</summary>
    public static Vector2 OutOfOne => new(-5.75f, 40.9f);

    /// <inheritdoc cref="OutOfOne"/>
    public static Vector2 OutOfTwo => new(-39.25f, -4.3f);

    /// <inheritdoc cref="OutOfOne"/>
    public static Vector2 OutOfThree => new(9.05f, -35.5f);

    /// <inheritdoc cref="OutOfOne"/>
    public static Vector2 ShutterSouth => new(In, 14.5f);

    /// <inheritdoc cref="OutOfOne"/>
    public static Vector2 ShutterNorth => new(-In, -14.5f);

    /// <inheritdoc cref="OutOfOne"/>
    public static Vector2 FootDoor => new(In, -9.75f);

    /// <inheritdoc cref="OutOfOne"/>
    public static Vector2 HomeLowDoor => new(-26f, -12.35f);

    /// <inheritdoc cref="OutOfOne"/>
    public static Vector2 HomeStairDoor => new(-26f, 5.5f);

    /// <inheritdoc cref="OutOfOne"/>
    public static Vector2 FrontDoors => new(29.15f, -12f);

    /// <summary>The three blast doors, one to a booth, in the order Stroud is behind them.</summary>
    public static IReadOnlyList<Vector2> BlastDoors { get; } = [new(12.15f, 6.7f), new(-6.7f, 12.15f), new(-12.15f, -6.7f)];

    private static readonly RoomLook White = new("lab_panel", "terrazzo", "lab_ceiling"), Warm = new("wall_panelled", "parquet", "lab_ceiling"), Raw = new("concrete_wall", "concrete_floor", "concrete_wall"),
        Steel = new("silo_wall", "gantry_grate", "silo_wall"), Frame = new("door_frame", "deck_plate", "door_frame"), Stone = new("lair_wall", "lair_floor", "lair_wall");

    private static readonly DoorDef Slides = new(DoorKind.Slide, "door_side", OpenSeconds: 0.5f, HoldSeconds: 4f), Swings = new(DoorKind.Swing, "door_side", OpenSeconds: 0.5f),
        Shutter = new(DoorKind.Lift, "door_blast", OpenSeconds: 1.6f, HoldSeconds: 0f, Locked: true), Hazard = new(DoorKind.Lift, "hazard_door", OpenSeconds: 1.2f, HoldSeconds: 0f, Locked: true);

    private static readonly Vector3 DayLamp = new(1.05f, 1f, 0.9f), WarmLamp = new(1.2f, 0.88f, 0.52f), WorkLamp = new(1f, 0.78f, 0.46f), RedLamp = new(1.3f, 0.2f, 0.12f), ColdLamp = new(0.8f, 1f, 1.15f), FireGlow = new(1.6f, 0.62f, 0.18f);

    private static readonly Vector3 Zenith = new(0.05f, 0.08f, 0.2f), Horizon = new(0.5f, 0.36f, 0.34f), Haze = new(0.3f, 0.3f, 0.4f), Twilight = new(0.33f, 0.38f, 0.5f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildAtrium(b);
        BuildLowestChamber(b);
        BuildResidences(b);
        BuildCorridors(b);
        BuildCylinders(b);
        BuildAirfield(b);
        Furnish(b);
        BuildHatches(b);
        BuildWreck(b);
        DroneGunDef[] guns = BuildGuns(b);
        BuildPeople(b);
        BuildThings(b);
        b.Mission = Mission(b, guns);
        b.Pad(StartPad, Lock, new Vector3(27.4f, 0f, -12f), FaceWest);

        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            // The same noon as SURFACE's: a sun that never quite comes up.
            Sky = new SkyDef(Zenith, Horizon, -0.4f, "snow", built.Sky.SkyTexture) { SeaTint = new Vector3(0.42f, 0.45f, 0.6f), Aurora = new Vector3(0.1f, 0.62f, 0.36f) },
            Blizzard = new BlizzardDef { FirstSeconds = Prison.NoWhiteout, SnowsIn = Apron },
            RoundsLeave = true,
            WaysRoundSolidFirst = true,
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    /// <summary>White rooms, lit as if it were always ten in the morning.</summary>
    private static RoomDef Clean(RoomDef room) => room with
    {
        Ambient = new Vector3(0.44f, 0.44f, 0.45f), Fog = new FogDef(new Vector3(0.34f, 0.36f, 0.38f), 30f, 120f), LightCell = 1.5f, SceneryInside = true, TextureMetres = 2.4f, RailTexture = "glass_wall", RailHeight = 1.1f,
    };

    /// <summary>Old concrete and steel, which the white was built round.</summary>
    private static RoomDef Rough(RoomDef room) => room with
    {
        Ambient = new Vector3(0.22f, 0.22f, 0.24f), Fog = new FogDef(new Vector3(0.07f, 0.07f, 0.08f), 16f, 80f), LightCell = 1.5f, SceneryInside = true, TextureMetres = 3f, RailTexture = "railing", RailHeight = 1.1f, Echo = 0.6f, Hum = 0.3f,
    };
}
