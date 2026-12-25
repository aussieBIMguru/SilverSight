using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// TRAIN, the second mission (CAMPAIGN 2): a sleeper train of fourteen carriages at night, carrying the
/// dossier west. Soldiers board at both ends and ask for you by your seat. You wake in your berth in the
/// ninth carriage; the guard's van and the release that drops the rear are behind you, the engine is ahead.
/// </summary>
/// <remarks>
/// <para>
/// The train runs along X with the engine at the west end (low X); Z is across it, Y up, the carriage
/// floors at 0. It stands still: the land goes by (<see cref="LevelDef.Passing"/>). Each carriage is 20 m
/// with an open gangway of 1.2 m between it and the next, in two halves: the north half has the doors, the
/// south half the ladders to the roofs. A plank joins roof to roof over the north half. A footboard runs
/// along the south side of the sleepers and day coaches.
/// </para>
/// <para>
/// You cannot fall off: a roof's edge stops you as a wall would. The people and the mission are in
/// <c>Train.People.cs</c>.
/// </para>
/// </remarks>
public static partial class Train
{
    /// <summary>The pad the mission starts at: your berth.</summary>
    public const string StartPad = "bay.train";

    /// <summary>The bay name, and the level's one-word code name.</summary>
    public const string Bay = "train";

    /// <summary>How many carriages, how long each is, and the gangway between two, in metres.</summary>
    public const int Carriages = 14;

    /// <inheritdoc cref="Carriages"/>
    public const float CarLength = 20f, Gangway = 1.25f, Pitch = CarLength + Gangway;

    /// <summary>
    /// The width of one wall panel. Everything inside a carriage is set out on it, so that it lines up
    /// (Gavin, 24 Dec 2026: "aligned panels to windows, seating etc. should all line up neatly"): a
    /// carriage and its gangway are 25 panels, a window is two, a bay of seats is four from the next, a
    /// berth and its wall are five, and the wall's own pattern repeats every three.
    /// </summary>
    public const float Panel = 0.85f;

    /// <summary>How far along a sleeper its first berth starts, how long a berth is, and from one berth to the next.</summary>
    public const float FirstBerth = 1.425f, BerthLength = 3.95f, BerthPitch = Panel * 5f;

    /// <summary>How far along its sleeper a berth starts (0 is the westmost), and where its middle is.</summary>
    public static float BerthStart(int berth) => FirstBerth + berth * BerthPitch;

    /// <inheritdoc cref="BerthStart"/>
    public static float BerthMiddle(int berth) => BerthStart(berth) + BerthLength / 2f;

    /// <summary>How many bays of seats a carriage has each side; none for a carriage without seats.</summary>
    public static int Bays(int car) => car is Dining ? 4 : car is Saloon ? 3 : car is DayOne or DayTwo or Troop ? 5 : 0;

    /// <summary>
    /// How far along its carriage the middle of a bay is: the middle of its window, with a seat either
    /// side of it. Always a whole number of panels.
    /// </summary>
    public static float BayMiddle(int car, int bay) => car is Dining ? Panel * 8f + bay * Panel * 4f : car is Saloon ? Panel * 4f + bay * Panel * 5f : Panel * 4f + bay * Panel * 4f;

    /// <summary>The height of a roof, and of the footboards, above and below the carriage floors.</summary>
    public const float RoofY = 2.9f, FootboardY = -0.3f;

    /// <summary>Which carriage is which, counting from the engine at 0.</summary>
    public const int Engine = 0, Tender = 1, Flat = 2, Mail = 3, Baggage = 4, Dining = 5, Saloon = 6, SleeperOne = 7, SleeperTwo = 8, SleeperThree = 9,
        DayOne = 10, DayTwo = 11, Troop = 12, Van = 13;

    /// <summary>The first and last carriages with a footboard along their south side.</summary>
    public const int FirstFootboard = SleeperOne, LastFootboard = DayTwo;

    /// <summary>The id of the coupling release, and of the two ways off the train.</summary>
    public const string Coupling = "train.coupling", Cab = "car.0.cab";

    /// <summary>The id of the emergency brake in the cab, and of the snow beside the line where you get off once it has stopped.</summary>
    public const string Brake = "train.brake", Trackside = "trackside";

    /// <summary>
    /// Half the width of a carriage inside. 1.9 since Gavin's note of 23 Dec 2026 ("cars with people
    /// should be a bit wider, with seating and people in the seats either side"): room for a pair of
    /// seats each side of an aisle a man can pass another in.
    /// </summary>
    public const float In = 1.9f;

    /// <summary>
    /// The outside of a carriage's side wall, where its doors are across the train, and where a sleeper's
    /// corridor and berths meet. The corridor is 1.4 m wide: at 1.1 a soldier stood in it was a wall, and
    /// nobody could pass him (first review, 24 Dec 2026). The berths gave up the 0.3 m.
    /// </summary>
    public const float Out = In + 0.3f, DoorZ = -1.35f, CorridorZ = -0.5f, BerthZ = -0.2f;

    /// <summary>Where a man keeps to in a sleeper's corridor: its north side, leaving room to pass on the other.</summary>
    public const float CorridorPostZ = -1.55f;

    private const float EndWall = 0.3f, Ceiling = Panel * 3f;

    private static readonly RoomLook Panelled = new("carriage_panel", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Plain = new("cab_plate", "deck_plate", "cab_plate");
    private static readonly RoomLook Outside = new("metal_panel", "deck_plate", "hull_plate");
    private static readonly RoomLook Frame = new("door_frame", "deck_plate", "door_frame");
    private static readonly RoomLook Bellows = new("hull_plate", "deck_plate", "hull_plate");

    private static readonly Vector3 WarmLamp = new(1f, 0.74f, 0.45f);
    private static readonly Vector3 DimLamp = new(0.55f, 0.4f, 0.25f);
    private static readonly Vector3 Night = new(0.11f, 0.13f, 0.17f);

    /// <summary>The light on open snow beside the line: what the ground going by is drawn at. A first guess, matched by eye.</summary>
    private static readonly Vector3 SnowLight = new(0.42f, 0.46f, 0.56f);
    private static readonly Vector3 Haze = new(0.035f, 0.045f, 0.07f);

    private static readonly DoorDef EndDoor = new(DoorKind.Slide, "door_metal") { Window = true };
    private static readonly DoorDef BerthDoor = new(DoorKind.Slide, "door_panel", OpenSeconds: 0.5f);
    private static readonly DoorDef LockedEnd = new(DoorKind.Slide, "door_metal") { Locked = true, HoldSeconds = 8f };

    /// <summary>Where a carriage starts and ends along the train.</summary>
    public static (float X0, float X1) Span(int car) => (car * Pitch, car * Pitch + CarLength);

    /// <summary>The id of an open carriage's one room, or of a sleeper's corridor.</summary>
    public static string Inside(int car) => IsSleeper(car) ? $"car.{car}.corridor" : car == Engine ? Cab : $"car.{car}";

    /// <summary>The id of one of a sleeper's four compartments, 0 at its west end.</summary>
    public static string Compartment(int car, int index) => $"car.{car}.c{index + 1}";

    /// <summary>The ids of the two halves of the gangway behind a carriage: doors to the north, ladders to the south.</summary>
    public static string GangwayNorth(int car) => $"gap.{car}.n";

    /// <inheritdoc cref="GangwayNorth"/>
    public static string GangwaySouth(int car) => $"gap.{car}.s";

    /// <summary>The id of a carriage's roof, of the plank from it to the next, and of its footboard.</summary>
    public static string Roof(int car) => $"roof.{car}";

    /// <inheritdoc cref="Roof"/>
    public static string Plank(int car) => $"plank.{car}";

    /// <inheritdoc cref="Roof"/>
    public static string Footboard(int car) => $"foot.{car}";

    private static bool IsSleeper(int car) => car is SleeperOne or SleeperTwo or SleeperThree;

    private static bool HasRoof(int car) => car >= Mail;

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(Bay);
        for (int car = 0; car < Carriages; car++)
        {
            BuildCarriage(b, car);
        }

        for (int car = 0; car < Carriages - 1; car++)
        {
            BuildGangway(b, car);
        }

        Furnish(b);
        Dress(b);
        BuildPeople(b);
        BuildPassengers(b);
        BuildLand(b);
        BuildOutside(b);
        BuildMission(b);

        problems = b.Problems;
        NightTuning night = NightTuning.Default;
        LevelDef built = b.Build();
        return built.Armed(soldiers: Weapons.Arsenal.Krieg.Id) with
        {
            // The ground beside the line: snow, a little below the wheels, going by.
            Sky = new SkyDef(night.Zenith, Haze, -1.6f, "snow", built.Sky.SkyTexture),
            Passing = new PassingDef(LandSpeed, -LandBefore, Carriages * Pitch + LandBefore * 2f)
            {
                // Two signal gantries on the stretch: one comes over about every nine seconds.
                Bars = Gantries, BarClearY = GantryClearY, BarDamage = 40f,
            },
        };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);

    /// <summary>How fast the land goes by, in metres a second, and how far beyond each end of the train it is drawn.</summary>
    public const float LandSpeed = 24f, LandBefore = 70f;

    /// <summary>
    /// The height of the underside of the gantries over the line: above a man crouching on a roof, below
    /// one standing. The roof is the quiet way; this is what it costs (Gavin, 24 Dec 2026: "no penalty to
    /// just taking the roof the full way").
    /// </summary>
    public const float GantryClearY = RoofY + 1.35f;

    /// <summary>Where the gantries start along the stretch of land.</summary>
    public static float[] Gantries { get; } = [-LandBefore + 20f, -LandBefore + 20f + (Carriages * Pitch + LandBefore * 2f) / 2f];

    private static RoomDef Lit(RoomDef room) => room with
    {
        Ambient = new Vector3(0.08f, 0.07f, 0.07f), Hum = 0.45f, RailTexture = "window_pane", RailHeight = WindowHead - WindowSill, TextureMetres = Panel * 3f,
    };

    /// <summary>The height of a window's sill and of its head above the carriage floor, and how wide one is.</summary>
    public const float WindowSill = 1f, WindowHead = 1.9f, WindowWidth = Panel * 2f;

    /// <summary>How far south the hatch over a gangway's ladders reaches: beyond it the gap between two roofs is covered.</summary>
    private const float LadderHatch = 1.15f;

    /// <summary>How far along the guard's van the middle of his office is: on the panel grid, under his lookout windows.</summary>
    private const float VanOffice = Panel * 18f;

    /// <summary>
    /// A window in a carriage's side: an opening with a pane across it, onto a sliver of open air, so the
    /// night and the land going by are seen from the seats. Nothing passes through it but a look and a bullet.
    /// </summary>
    /// <param name="room">The room it lights: a carriage, a corridor or a berth.</param>
    /// <param name="middle">Where its middle is along the train.</param>
    /// <param name="south">Which side wall it is in.</param>
    /// <param name="footboard">
    /// The footboard that runs past it outside, if one does: the window is then a window from there too,
    /// so a man on the footboard can be seen from the seats and can see in (it used to be a blank wall).
    /// </param>
    private static void Window(LevelBuilder b, string room, string id, float middle, bool south, string? footboard = null)
    {
        float near = south ? In : -In - 0.25f, far = south ? (footboard is null ? In + 0.25f : Out) : -In;
        string air = b.Box(id, middle - WindowWidth / 2f, near, middle + WindowWidth / 2f, far, WindowSill, WindowSill, Outside, def => Open(def) with
        {
            RailTexture = "window_pane", RailHeight = WindowHead - WindowSill, Hum = 0f,
        });
        b.Link(room, air, fence: true, head: WindowHead);
        if (footboard is not null)
        {
            b.Link(footboard, air, fence: true, head: WindowHead);
        }
    }

    /// <summary>Where along a carriage its windows are, by their middles: the same on both sides. None for a carriage without any.</summary>
    public static float[] WindowsOf(int car) =>
        car == Engine ? [17f]
        : car == Van ? [VanOffice]
        : IsSleeper(car) ? [BerthMiddle(0), BerthMiddle(1), BerthMiddle(2), BerthMiddle(3)]
        : [.. Enumerable.Range(0, Bays(car)).Select(bay => BayMiddle(car, bay))];

    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, Ambient = Night, Fog = new FogDef(Haze, 16f, 90f), LightCell = 2f, Hum = 0.7f,
    };

    /// <summary>One carriage's rooms: its inside, its roof, and its footboard if it has one.</summary>
    private static void BuildCarriage(LevelBuilder b, int car)
    {
        (float x0, float x1) = Span(car);

        // The footboard is laid before the windows are cut: they open onto it.
        if (car is >= FirstFootboard and <= LastFootboard)
        {
            b.Box(Footboard(car), x0, Out, x1, Out + 0.8f, FootboardY, RoofY, Painted, room => Open(room) with { RailEdges = [LevelBuilder.South], RailHeight = 0.5f, TextureMetres = RoofY - FootboardY });
        }

        switch (car)
        {
            case Engine:
                // The cab at the back of the locomotive, shut in like any carriage: a doorway from the
                // tender behind, a window, and a side door that stays locked until the train has been
                // braked. The boiler ahead of it is only looked at.
                b.Box(Cab, x0 + 14f, -In, x1 - EndWall, In, 0f, Ceiling, Plain, room => Lit(room) with { Hum = 1f });
                Window(b, Cab, "car.0.win.n", x0 + 17f, south: false);

                // Three steps down from the side door to the snow, 1.2 m below the footplate: without
                // them, stepping down was for good.
                RoomLook snow = new("metal_panel", "snow", "snow");
                string above = Cab;
                for (int step = 0; step < CabSteps; step++)
                {
                    float z = Out + step * 0.4f, y = -(step + 1) * 0.3f;
                    string tread = b.Box($"car.0.step.{step + 1}", x0 + 16.3f, z, x0 + 17.7f, z + 0.4f, y, y, new RoomLook("metal_panel", "deck_plate", "deck_plate"), Open);
                    if (step == 0)
                    {
                        b.Doorway(Cab, tread, new Vector2(x0 + 17f, In + EndWall / 2f), 1f, 2f, Frame, LockedEnd);
                    }
                    else
                    {
                        b.Link(above, tread);
                    }

                    above = tread;
                }

                // Lit as the snow beside the line is, so it is not a dark pad on a pale field.
                b.Box(Trackside, x0 + 13f, Out + CabSteps * 0.4f, x0 + 21f, Out + 6f, -1.2f, -1.2f, snow, room => Open(room) with { Ambient = SnowLight });
                b.Link(above, Trackside);
                break;

            case Tender:
                b.Box(Inside(car), x0, -In, x1, In, 0f, 1.4f, Bellows, Open);
                break;

            case Flat:
                // An open wagon with a rail down each side.
                b.Box(Inside(car), x0, -In, x1, In, 0f, 1.1f, Outside, room => Open(room) with { RailEdges = [LevelBuilder.North, LevelBuilder.South] });
                break;

            default:
                if (IsSleeper(car))
                {
                    b.Box(Inside(car), x0 + EndWall, -In, x1 - EndWall, CorridorZ, 0f, Ceiling, Panelled, Lit);
                    for (int i = 0; i < 4; i++)
                    {
                        float from = x0 + BerthStart(i), middle = x0 + BerthMiddle(i);
                        string berth = b.Box(Compartment(car, i), from, BerthZ, from + BerthLength, In, 0f, Ceiling, Panelled, room => Lit(room) with { Ambient = new Vector3(0.1f, 0.09f, 0.085f) });
                        b.Doorway(Inside(car), berth, new Vector2(middle, (CorridorZ + BerthZ) / 2f), 0.9f, 2f, Frame, BerthDoor);
                        Window(b, berth, $"car.{car}.win.s{i + 1}", middle, south: true, Footboard(car));
                        Window(b, Inside(car), $"car.{car}.win.n{i + 1}", middle, south: false);
                    }
                }
                else
                {
                    // The vans are boarded inside; the troop coach is a third-class carriage, panelled like the rest.
                    b.Box(Inside(car), x0 + EndWall, -In, x1 - EndWall, In, 0f, Ceiling, car is Mail or Baggage ? Boarded : Panelled, Lit);

                    // A window beside every bay of seats, both sides. The vans have none.
                    string? outside = car is >= FirstFootboard and <= LastFootboard ? Footboard(car) : null;
                    for (int i = 0; i < Bays(car); i++)
                    {
                        float middle = x0 + BayMiddle(car, i);
                        Window(b, Inside(car), $"car.{car}.win.n{i + 1}", middle, south: false);
                        Window(b, Inside(car), $"car.{car}.win.s{i + 1}", middle, south: true, outside);
                    }

                    // The guard's van has one pair, his lookouts, either side of his desk.
                    if (car == Van)
                    {
                        Window(b, Inside(car), $"car.{car}.win.n", x0 + VanOffice, south: false);
                        Window(b, Inside(car), $"car.{car}.win.s", x0 + VanOffice, south: true);
                    }
                }

                break;
        }

        if (HasRoof(car))
        {
            // A roof has no walls to speak of: a lip, which still stops you at its edge.
            // As wide as the carriage is outside, so nothing of the inside shows past its edge from above.
            b.Box(Roof(car), x0, -Out, x1, Out, RoofY, RoofY + 0.08f, Outside, room => Open(room) with { HeardBelow = true });
        }

    }

    /// <summary>How many steps go down from the cab's side door to the snow.</summary>
    private const int CabSteps = 3;

    private static readonly RoomLook Boarded = new("van_boards", "floor_planks", "ceiling_panels");
    private static readonly RoomLook Painted = new("livery", "deck_plate", "hull_plate");

    /// <summary>
    /// The gangway behind a carriage: a north half with the doors into the carriages either side, a south
    /// half with a ladder up to each roof, and over the north half a plank from roof to roof.
    /// </summary>
    private static void BuildGangway(LevelBuilder b, int car)
    {
        (_, float x1) = Span(car);
        float far = x1 + Gangway;
        bool footboards = car >= FirstFootboard - 1 && car <= LastFootboard;
        // Dark plate all round, as the bellows between two carriages are, and a cover over the half
        // with the doors: the ladders' half is open to the sky.
        string north = b.Box(GangwayNorth(car), x1, -In + 0.1f, far, -0.2f, 0f, Ceiling, Bellows, Open);
        string south = b.Box(GangwaySouth(car), x1, -0.2f, far, footboards ? Out + 0.8f : In - 0.1f, 0f, Ceiling, Bellows, room => Open(room) with { RailEdges = [LevelBuilder.South] });
        b.Scenery($"gap.{car}.hood", north, new Vector3(x1, Ceiling, -In + 0.1f), new Vector3(far, Ceiling + 0.06f, -0.2f), "hull_plate", 1.5f);
        b.Link(north, south);

        // Into the carriage ahead and the one behind. Open wagons have no end wall to cut a door in.
        foreach ((int side, float edge) in new[] { (car, x1), (car + 1, far) })
        {
            bool ahead = side == car;
            if (side is Tender or Flat)
            {
                b.Link(north, Inside(side));
                b.Link(south, Inside(side));
            }
            else
            {
                // The mail van's rear door is kept locked: the steward has the key.
                DoorDef? door = side == Mail && ahead ? LockedEnd : side == Engine ? null : EndDoor;
                b.Doorway(Inside(side), north, new Vector2(edge + (ahead ? -EndWall / 2f : EndWall / 2f), DoorZ), 0.9f, 2f, Frame, door);
            }

            if (HasRoof(side))
            {
                b.Link(south, Roof(side));
                b.Ladder($"ladder.{car}.{(ahead ? "west" : "east")}", south, new Vector2(edge, 0.3f), new Vector2(edge, 0.9f), 0f, RoofY, "ladder");
            }

            if (side is >= FirstFootboard and <= LastFootboard)
            {
                b.Link(south, Footboard(side));
            }
        }

        if (HasRoof(car) && HasRoof(car + 1))
        {
            string plank = b.Box(Plank(car), x1, -Out, far, -0.4f, RoofY, RoofY + 0.08f, Outside, Open);
            b.Link(plank, Roof(car));
            b.Link(plank, Roof(car + 1));

            // The bellows between the two: a cover over the rest of the gap and a wall down each side,
            // so that from a roof the gangway shows only through the hatch the ladders come up in
            // (Gavin, 24 Dec 2026: "you can still see gaps in the roof").
            b.Scenery($"gap.{car}.cover", Roof(car), new Vector3(x1, RoofY - 0.12f, LadderHatch), new Vector3(far, RoofY, Out), "hull_plate", 1.5f);
            b.Scenery($"gap.{car}.bellows.n", Roof(car), new Vector3(x1, -0.6f, -Out), new Vector3(far, RoofY, -Out + 0.1f), "hull_plate", 1.5f);
            if (!footboards)
            {
                b.Scenery($"gap.{car}.bellows.s", Roof(car), new Vector3(x1, -0.6f, Out - 0.1f), new Vector3(far, RoofY, Out), "hull_plate", 1.5f);
            }
        }

        b.Lamp($"gap.{car}.lamp", north, new Vector3(x1 + Gangway / 2f, 2.3f, -1f), DimLamp, 4f);
    }

    /// <summary>
    /// What stands in the open beside the line and goes by: telegraph poles, firs and the gantries. All
    /// of it is only looked at.
    /// </summary>
    private static void BuildLand(LevelBuilder b)
    {
        string seenFrom = Roof(SleeperTwo);
        float length = Carriages * Pitch + LandBefore * 2f;
        for (int i = 0; i < 13; i++)
        {
            float x = -LandBefore + i * length / 13f;
            b.Passing($"land.pole.n{i}", seenFrom, new Vector3(x, -1.6f, -6.2f), new Vector3(x + 0.2f, 5.2f, -6f), "timber_wall");
            b.Passing($"land.pole.n{i}.arm", seenFrom, new Vector3(x - 0.1f, 4.6f, -6.9f), new Vector3(x + 0.3f, 4.75f, -5.3f), "timber_wall");
            b.Passing($"land.pole.s{i}", seenFrom, new Vector3(x + 17f, -1.6f, 8f), new Vector3(x + 17.2f, 5.2f, 8.2f), "timber_wall");

            // Firs in ones and twos, further off, on both sides.
            float off = 11f + i % 4 * 4.5f;
            foreach ((string side, float z) in new[] { ("n", -off - 4f), ("s", off + 3f) })
            {
                float at = x + (side == "n" ? 9f : 25f);
                b.Passing($"land.fir.{side}{i}.trunk", seenFrom, new Vector3(at - 0.25f, -1.6f, z - 0.25f), new Vector3(at + 0.25f, 1f, z + 0.25f), "timber_wall");
                for (int tier = 0; tier < 3; tier++)
                {
                    float half = 2f - tier * 0.6f, low = 0.2f + tier * 1.5f;
                    b.Passing($"land.fir.{side}{i}.boughs{tier}", seenFrom, new Vector3(at - half, low, z - half), new Vector3(at + half, low + 1.7f, z + half), "foliage", 1.6f, 20f + tier * 30f + i * 11f);
                }
            }


        }

        // The gantries: two posts and a beam over the line, low enough to take a standing man off a roof.
        for (int i = 0; i < Gantries.Length; i++)
        {
            float x = Gantries[i];
            b.Passing($"land.gantry.{i}.beam", seenFrom, new Vector3(x - 0.15f, GantryClearY, -5.2f), new Vector3(x + 0.15f, GantryClearY + 0.35f, 5.2f), "hazard_stripes", 0.7f);
            b.Passing($"land.gantry.{i}.north", seenFrom, new Vector3(x - 0.15f, -1.6f, -5.4f), new Vector3(x + 0.15f, GantryClearY + 0.35f, -5.1f), "hull_rust");
            b.Passing($"land.gantry.{i}.south", seenFrom, new Vector3(x - 0.15f, -1.6f, 5.1f), new Vector3(x + 0.15f, GantryClearY + 0.35f, 5.4f), "hull_rust");
        }

    }
}
