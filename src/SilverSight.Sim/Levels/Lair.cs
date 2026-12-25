using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// LAIR, mission 15 (R30): Varrick's base inside the volcano. You come in by the back door CAVES ended
/// at and go one way through the mountain beside the monorail: the lava tubes, the works, the living
/// quarters, each ended by a blast door that wants a card carried by someone in that stretch. The red
/// card opens the platform a car leaves from, across the open crater, with Corvane's car alongside; then
/// his dining room, and the duel; then the lift down to the silo.
/// </summary>
/// <remarks>
/// <para>
/// X runs east, Z south, Y up. The whole way is at one height (0) but for the monorail's bed (0.3 m
/// down), the lava (2.4 m down), the reactor pit (5 m down) and the dining room's two galleries (3.4 m
/// up). The monorail runs along the north side, in a bed three metres wide from Z 0 to 3, through all
/// three stretches; each stretch has its own length of it, shut off from the next by the rock the blast
/// door is in, so the line is no way round a door. A works car runs it on a clock and kills whoever is
/// on it (<see cref="RailCarDef"/>).
/// </para>
/// <para>
/// This file has the names and numbers and lays the tubes. The works and the quarters are in
/// <c>Lair.Works.cs</c>, the ride and the dining room in <c>Lair.Crater.cs</c>, what stands about in
/// <c>Lair.Dressing.cs</c>, and the people and the mission in <c>Lair.People.cs</c>. Every number is a
/// first guess: nobody has played it.
/// </para>
/// </remarks>
public static partial class Lair
{
    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "lair";

    /// <summary>The pad the mission starts at: inside the back door, facing down the tube.</summary>
    public const string StartPad = "bay.lair";

    /// <summary>
    /// Bays that start part-way along, for trying a stretch or taking a picture of it: beyond the blue
    /// door, beyond the amber, and stood in the car (which leaves at once). The mission cannot be
    /// finished from one: the red door's objective is behind you.
    /// </summary>
    public static IReadOnlyList<string> StageBays { get; } = ["lair.works", "lair.quarters", "lair.ride"];

    /// <summary>Heights: the floor everything is on, the monorail's bed, the lava, the reactor pit, the dining room's galleries.</summary>
    public const float FloorY = 0f, RailY = -0.3f, LavaY = -2.4f, PitY = -5f, GalleryY = 3.4f;

    /// <summary>The monorail's bed, from its north side to its south.</summary>
    public const float RailZ0 = 0f, RailZ1 = 3f;

    /// <summary>The west face of the rock each blast door is in (blue, amber, red), and how thick that rock is.</summary>
    public const float BlueX = 76f, AmberX = 156f, RedX = 230f, GateWall = 0.6f;

    /// <summary>The three blast doors, as points in plan on their doorways.</summary>
    public static readonly Vector2 BlueGate = new(BlueX + GateWall / 2f, 5.5f), AmberGate = new(AmberX + GateWall / 2f, 11.5f), RedGate = new(RedX + GateWall / 2f, 9f);

    /// <summary>The readers that open them.</summary>
    public const string BlueReader = "reader.blue", AmberReader = "reader.amber", RedReader = "reader.red";

    /// <summary>Rooms the tests and the mission name: the back door, the tubes, the works, the quarters.</summary>
    public const string BackDoor = "lair.backdoor", TubeWest = "tube.a", SideCave = "side.a", SidePassage = "side.b", TubeEast = "tube.b",
        WorksLobby = "works.lobby", PumpHall = "pump.hall", PipeGallery = "pipe.gallery", Control = "works.control", WorksEast = "works.east", Pit = "works.pit",
        QuartersLobby = "q.lobby", QuartersCorridor = "q.corridor", BunksWest = "q.bunks.a", BunksEast = "q.bunks.b", Armoury = "q.armoury",
        Mess = "q.mess", Cinema = "q.cinema", Landing = "q.landing";

    /// <summary>The monorail's bed in each stretch.</summary>
    public const string RailTubes = "rail.tubes", RailWorks = "rail.works", RailQuarters = "rail.quarters";

    /// <summary>The two slabs over the lava in the tubes: the only places it can be stepped into.</summary>
    public const string SlabWest = "slab.1", SlabEast = "slab.2";

    /// <summary>The side rooms the four technicians are locked in: one in the tubes, two in the works, one in the quarters.</summary>
    public static IReadOnlyList<string> Cells { get; } = ["cell.tubes", "cell.works.a", "cell.works.b", "cell.quarters"];

    /// <summary>Every room whose floor is lava.</summary>
    public static IReadOnlyList<string> LavaRooms { get; } = ["lava.a.w", "lava.a.e", "lava.b", "lava.c"];

    /// <summary>Where the works car stands in each stretch, as the X of its middle: at the tubes' platform, the works', the quarters'.</summary>
    public static IReadOnlyList<float> CarStops { get; } = [58f, 102f, 196f];

    /// <summary>
    /// The works car: how long and high it is, how fast it runs, how long it stands, and how often it
    /// comes. Gavin's 40 seconds. (R34: eight metres and eight seconds at a platform, where it was six
    /// and five: it is meant to be something to get behind, and five seconds was gone before anyone had.)
    /// </summary>
    public const float CarLength = 8f, CarHeight = 2.5f, CarSpeed = 20f, CarStandSeconds = 8f, CarEverySeconds = 40f, CarFirstSeconds = 16f;

    /// <summary>
    /// The far platforms: a dock on the other side of the rail at each stop, as long as the platform's
    /// opening and this deep (R34). Their people fire across the rail; while the car stands it is
    /// between you and them, and it is between you and the hall if you have crossed.
    /// </summary>
    public static IReadOnlyList<string> FarPlatforms { get; } = ["far.tubes", "far.works", "far.quarters"];

    /// <inheritdoc cref="FarPlatforms"/>
    public const float FarDepth = 3.6f, FarHalfLength = 5f;

    /// <summary>What the top of the screen calls the works car while it counts it in.</summary>
    public const string CarDue = "WORKS CAR";

    /// <summary>The height of the top of the beam the car rides on: what its underside clears.</summary>
    public const float BeamTopY = 0f;

    /// <summary>What the screen says of the car and the lava.</summary>
    public const string CarComing = "THE WORKS CAR IS COMING: GET OFF THE RAIL", CarStruck = "STRUCK BY THE WORKS CAR", LavaDeath = "THE LAVA HAS YOU";

    private const float Wall = 0.3f, TubeHead = 4.4f;
    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    // The mountain's own: ropy dark rock, and the light of what runs under it.
    private static readonly RoomLook Tube = new("lava_rock", "cave_floor", "lava_rock");
    private static readonly RoomLook TubeBed = new("lava_rock", "rail_bed", "lava_rock");
    private static readonly RoomLook LavaLook = new("lava_rock", "lava", "lava_rock");
    private static readonly RoomLook SlabLook = new("lava_rock", "grating", "lava_rock");

    // What Varrick built in it: pale panels with his teal band, studded floors, strip lights.
    private static readonly RoomLook Steel = new("lair_wall", "lair_floor", "ceiling_panels");
    private static readonly RoomLook Frame = new("door_frame", "lair_floor", "door_frame");

    // (R34: the rock's own light was 0.17, 0.125, 0.105 and its haze began at nine metres: away from the
    // lava nothing could be seen at all. It is still the darkest part of the level.)
    private static readonly Vector3 TubeDark = new(0.28f, 0.19f, 0.145f), LavaGlow = new(1.5f, 0.46f, 0.14f), CageLamp = new(1.1f, 0.86f, 0.55f);
    private static readonly Vector3 StripLamp = new(0.86f, 0.96f, 1f);
    private static readonly FogDef TubeFog = new(new Vector3(0.1f, 0.04f, 0.022f), 16f, 70f), Indoors = new(new Vector3(0.03f, 0.035f, 0.04f), 18f, 80f);

    // A blast door has no window: what is beyond it is not seen until it is open.
    private static readonly DoorDef Gate = new(DoorKind.Slide, "door_blast", OpenSeconds: 1.1f, HoldSeconds: 0f, Locked: true);
    private static readonly DoorDef Plain = new(DoorKind.Slide, "door_metal", OpenSeconds: 0.6f);
    private static readonly DoorDef Wooden = new(DoorKind.Swing, "door_panel", OpenSeconds: 0.6f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        BuildTubes(b);
        BuildWorks(b);
        BuildQuarters(b);
        BuildCrater(b);
        BuildDressing(b);
        BuildRock(b);
        BuildPeople(b);
        BuildMission(b);

        problems = b.Problems;
        LevelDef built = b.Build();
        return built.Armed(officers: Weapons.Arsenal.OpusMagnum.Id) with
        {
            // The crater, seen only from the car that crosses it: smoke overhead, a red haze at the rim,
            // and far below a lake of the stuff, which is what the "sea" is here.
            Sky = new SkyDef(CraterZenith, CraterSky, LakeY, "lava", built.Sky.SkyTexture) { SeaFlow = new Vector2(0.5f, 0.2f), SeaTint = new Vector3(1.25f, 1.1f, 1f) },
            Passing = new PassingDef(-RideSpeed, PassingFrom, PassingSpan) { Light = CraterLight },
            RailCar = BuildCar(),
            DeadlyFloors = new DeadlyFloorDef([.. LavaRooms]) { Message = LavaDeath },
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>The works car's line: one car, the three stretches and back, every forty seconds.</summary>
    private static RailCarDef BuildCar() => new()
    {
        Rooms = [RailTubes, RailWorks, RailQuarters],
        Ghosts = ["car.moving.tubes", "car.moving.works", "car.moving.quarters"],
        FromX = 2f,
        ToX = RedX + 4f,
        Z0 = RailZ0 + 0.35f,
        Z1 = RailZ1 - 0.35f,
        FloorY = RailY,
        Length = CarLength,
        Height = CarHeight + BeamTopY - RailY,
        Speed = CarSpeed,
        Stops = [.. CarStops.Select((x, i) => new RailStopDef(x, $"car.stood.{i + 1}"))],
        StopSeconds = CarStandSeconds,
        PeriodSeconds = CarEverySeconds,
        FirstSeconds = CarFirstSeconds,
        WarnMessage = CarComing,
        StruckMessage = CarStruck,
        Shutters = [.. new[] { RailTubes, RailWorks, RailQuarters }.SelectMany(rail => new[] { rail + ".shutter.w", rail + ".shutter.e" })],
        DueLabel = CarDue,
    };

    /// <summary>Rock under the mountain: dark, red from below, and close.</summary>
    private static RoomDef InRock(RoomDef room) => room with
    {
        Ambient = TubeDark, Fog = TubeFog, LightCell = 2f, TextureMetres = 3f, RailHeight = 1f, RailTexture = "railing", Echo = 0.85f,
    };

    /// <summary>A room of the base: lit, panelled, humming.</summary>
    private static RoomDef InBase(RoomDef room) => room with { Ambient = new Vector3(0.15f, 0.16f, 0.17f), Fog = Indoors, TextureMetres = 3f, Hum = 0.35f };

    /// <summary>Lava: its own light, and a floor that runs.</summary>
    private static RoomDef Molten(RoomDef room) => InRock(room) with
    {
        Ambient = new Vector3(0.8f, 0.36f, 0.14f), FloorFlow = new Vector2(0.22f, 0.04f), TextureMetres = 4f,
    };

    /// <summary>A length of the monorail's bed: the beam down its middle, and the car's two selves.</summary>
    /// <param name="b">The level.</param>
    /// <param name="id">The bed's room.</param>
    /// <param name="ghost">The id of the scenery that is the car while it moves through here.</param>
    /// <param name="x0">Its west end.</param>
    /// <param name="x1">Its east end.</param>
    /// <param name="look">How it is drawn.</param>
    /// <param name="lit">Rock or base.</param>
    private static void BuildRail(LevelBuilder b, string id, string ghost, float x0, float x1, RoomLook look, Func<RoomDef, RoomDef> lit)
    {
        b.Box(id, x0, RailZ0, x1, RailZ1, RailY, TubeHead, look, room => lit(room) with { TextureMetres = 3f, Hum = 0.5f });

        // The beam: low enough to step over, and what the car rides.
        b.Prop(id + ".beam", id, new Vector3(x0, RailY, 1.2f), new Vector3(x1, BeamTopY, 1.8f), "monorail_beam", 2f);

        // The car in motion is only looked at (the sim knows where it is and whom it has reached): one
        // for each length of bed, drawn where the car is while it is in that length.
        b.Scenery(ghost, id, new Vector3(x0, BeamTopY, RailZ0 + 0.35f), new Vector3(x0 + CarLength, BeamTopY + CarHeight, RailZ1 - 0.35f), "works_car", CarLength, 0.01f);

        // The mouths it comes and goes by: shutters that open for it and for nothing else. (Props, not
        // scenery: scenery is drawn from the crater's car whenever the sky is in view, wherever it is.)
        // They go up as the car comes and down behind it (RailCarDef.Shutters), and behind each is the
        // dark of the tunnel it goes into. (R34: they were painted on, and the car went through them.)
        foreach ((string end, float dark, float shutter) in new[] { ("w", x0, x0 + 0.08f), ("e", x1 - 0.05f, x1 - 0.14f) })
        {
            b.Prop($"{id}.mouth.{end}", id, new Vector3(dark, RailY, RailZ0 + 0.1f), new Vector3(dark + 0.05f, BeamTopY + CarHeight + 0.5f, RailZ1 - 0.1f), "gun_black", 2f);
            b.Prop($"{id}.shutter.{end}", id, new Vector3(shutter, BeamTopY, RailZ0 + 0.2f), new Vector3(shutter + 0.06f, BeamTopY + CarHeight + 0.3f, RailZ1 - 0.2f), "hazard_stripes", 1f);
        }
    }

    /// <summary>
    /// The far platform at a stop: a dock across the rail from the platform, a step up from the bed,
    /// with sandbags along its edge and a lamp. Returns its id.
    /// </summary>
    private static string BuildFarPlatform(LevelBuilder b, int stop, string rail, RoomLook look, Func<RoomDef, RoomDef> lit, Vector3 lamp)
    {
        float x = CarStops[stop];
        string far = b.Box(FarPlatforms[stop], x - FarHalfLength, RailZ0 - FarDepth, x + FarHalfLength, RailZ0, FloorY, TubeHead, look, lit);
        b.Link(far, rail);
        b.Prop(far + ".line", far, new Vector3(x - FarHalfLength, FloorY, RailZ0 - 0.3f), new Vector3(x + FarHalfLength, FloorY + 0.02f, RailZ0), "hazard_stripes", 0.6f);
        b.Prop(far + ".bags.w", far, new Vector3(x - 3.4f, FloorY, RailZ0 - 1.5f), new Vector3(x - 1.2f, FloorY + 1f, RailZ0 - 0.9f), "sandbags", 1f);
        b.Prop(far + ".bags.e", far, new Vector3(x + 1.6f, FloorY, RailZ0 - 1.5f), new Vector3(x + 3.8f, FloorY + 1f, RailZ0 - 0.9f), "sandbags", 1f);
        b.Crate(far + ".crate", far, new Vector3(x - 4.8f, FloorY, RailZ0 - 3.4f), new Vector3(x - 3.7f, FloorY + 1f, RailZ0 - 2.3f));
        b.Lamp(far + ".lamp", far, new Vector3(x, TubeHead - 0.15f, RailZ0 - FarDepth / 2f), lamp, 8f);
        return far;
    }

    /// <summary>The car stood at a platform: there only while it stands (<see cref="RailStopDef.Prop"/>), and then as solid as a wall.</summary>
    private static void BuildStop(LevelBuilder b, int stop, string rail)
    {
        float x = CarStops[stop];
        b.Barrier($"car.stood.{stop + 1}", rail, new Vector3(x - CarLength / 2f, BeamTopY, RailZ0 + 0.35f), new Vector3(x + CarLength / 2f, BeamTopY + CarHeight, RailZ1 - 0.35f), "works_car", CarLength);
    }

    /// <summary>
    /// The lava tubes. From the back door a ledge runs east beside the rail with the lava channel on its
    /// other side; thirty metres on the ledge ends in rock, and the way goes over a slab to the side
    /// cave, along it, and back over a second slab to the ledge again, the tubes' platform, and the blue
    /// door. The rail itself runs straight through: the short way, for anyone who will chance the car.
    /// </summary>
    private static void BuildTubes(LevelBuilder b)
    {
        // Behind the back door: one lit steel room, as CAVES left it.
        string start = b.Box(BackDoor, 0f, 4f, 5.4f, 9f, FloorY, 3.2f, Steel, InBase);
        b.Lamp("backdoor.lamp", start, new Vector3(2.7f, 3.05f, 6.5f), StripLamp, 8f);

        string west = b.Box(TubeWest, 6f, RailZ1, 30f, 8f, FloorY, TubeHead, Tube, InRock);
        b.Doorway(start, west, new Vector2(5.7f, 6.2f), 3f, 2.8f, Frame);
        BuildRail(b, RailTubes, "car.moving.tubes", 6f, BlueX, TubeBed, InRock);
        b.Link(west, RailTubes);

        // The channel beside the ledge, with one slab across it.
        string lavaWest = b.Box(LavaRooms[0], 6f, 8f, 21f, 12f, LavaY, TubeHead, LavaLook, Molten);
        string slab = b.Box(SlabWest, 21f, 8f, 23.6f, 12f, FloorY, TubeHead, SlabLook, InRock);
        string lavaEast = b.Box(LavaRooms[1], 23.6f, 8f, 30f, 12f, LavaY, TubeHead, LavaLook, Molten);
        b.Link(west, lavaWest, fence: true);
        b.Link(west, slab);
        b.Link(west, lavaEast, fence: true);

        // No rail on a slab: step off either side and it is the lava.
        b.Link(slab, lavaWest);
        b.Link(slab, lavaEast);

        string side = b.Box(SideCave, 10f, 12f, 38f, 22f, FloorY, 5.6f, Tube, InRock);
        b.Link(lavaWest, side, fence: true);
        b.Link(slab, side);
        b.Link(lavaEast, side, fence: true);

        string cell = b.Box(Cells[0], 13f, 22.3f, 18.5f, 26.5f, FloorY, 3f, Steel, InBase);
        b.Doorway(side, cell, new Vector2(15.75f, 22.15f), 1.1f, 2.1f, Frame, CellDoor);
        LockCell(b, 0, side, new Vector2(15.75f, 22.15f), new Vector3(16.6f, FloorY + 1.2f, 21.97f));
        BuildWayOut(b, 0, side, 20f, 22.3f, new Vector2(20.8f, 22.15f));

        string passage = b.Box(SidePassage, 38f, 13f, 47f, 17.5f, FloorY, 3.6f, Tube, InRock);
        b.Link(side, passage);

        // The second slab, back over the channel to the ledge.
        string lavaMid = b.Box(LavaRooms[2], 40f, 8f, 44.6f, 13f, LavaY, TubeHead, LavaLook, Molten);
        string slabEast = b.Box(SlabEast, 44.6f, 8f, 47f, 13f, FloorY, TubeHead, SlabLook, InRock);
        b.Link(passage, lavaMid, fence: true);
        b.Link(passage, slabEast);
        b.Link(slabEast, lavaMid);

        string east = b.Box(TubeEast, 44f, RailZ1, BlueX, 8f, FloorY, TubeHead, Tube, InRock);
        b.Link(slabEast, east);
        b.Link(east, RailTubes);
        BuildStop(b, 0, RailTubes);
        BuildFarPlatform(b, 0, RailTubes, Tube, InRock, CageLamp);

        // The channel goes on beside the platform, railed off: seen, and felt.
        string lavaFar = b.Box(LavaRooms[3], 48f, 8f, 72f, 12f, LavaY, TubeHead, LavaLook, Molten);
        b.Link(east, lavaFar, fence: true);

        // What lights it: the lava from below, and a caged lamp every so often.
        (string Room, float X, float Z)[] glows =
        [
            (lavaWest, 10f, 10f), (lavaWest, 17f, 10f), (lavaEast, 27f, 10f), (lavaMid, 42.3f, 10.5f), (lavaFar, 52f, 10f), (lavaFar, 60f, 10f), (lavaFar, 68f, 10f),
        ];
        for (int i = 0; i < glows.Length; i++)
        {
            b.BareLamp($"lava.glow.{i + 1}", glows[i].Room, new Vector3(glows[i].X, LavaY + 0.9f, glows[i].Z), LavaGlow, 13f);
        }

        (string Room, float X, float Z, float Y)[] lamps =
        [
            (west, 12f, 5.5f, TubeHead), (west, 25f, 5.5f, TubeHead), (side, 16f, 17f, 5.6f), (side, 30f, 17f, 5.6f), (passage, 42.5f, 15.2f, 3.6f),
            (east, 52f, 5.5f, TubeHead), (east, 63f, 5.5f, TubeHead), (east, 73f, 5.5f, TubeHead), (RailTubes, 37f, 1.5f, TubeHead), (cell, 15.75f, 24.4f, 3f),
        ];
        for (int i = 0; i < lamps.Length; i++)
        {
            b.Lamp($"tube.lamp.{i + 1}", lamps[i].Room, new Vector3(lamps[i].X, lamps[i].Y - 0.15f, lamps[i].Z), i == lamps.Length - 1 ? StripLamp : CageLamp, 9f);
        }

        // The blue door, and the reader beside it in a steel case.
        b.Doorway(east, WorksLobbyBox(b), BlueGate, 2.4f, 2.6f, Frame, Gate);
        b.Device(new DeviceDef
        {
            Id = BlueReader, Room = east, Position = new Vector3(BlueX - 0.03f, FloorY + 1.3f, 7.3f), Kind = DeviceKind.CardReader, Card = CardLevel.Blue, Door = BlueGate, Needed = true, Armoured = true,
        });
    }
}
