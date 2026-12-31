using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The lift: four cars, all alike, one over another; and the two floors it is stopped at on the way, which are
// only ever seen, and shot into, from inside it.
public static partial class Raid
{
    /// <summary>The four cars, from the bottom.</summary>
    public static readonly string[] Cars = ["lift.0", "lift.1", "lift.2", "lift.3"];

    /// <summary>The heights of their floors.</summary>
    public static readonly float[] CarHeights = [DeckTwoY, FloorY(StopOne), FloorY(StopTwo), FloorY(Offices)];

    /// <summary>The room at each caged stop.</summary>
    public const string Bunks = "s1.bunks", Shelves = "s2.stores";

    /// <summary>The car in plan, and its doorway: narrower than the car, so there is a panel either side to stand behind.</summary>
    public const float CarX0 = 18.7f, CarX1 = 21.3f, CarZ0 = -2.64f, DoorX0 = 19.2f, DoorX1 = 20.8f;

    /// <summary>
    /// How deep the sill is between the doors and the gate on the floor's side of them. As thin as it can be:
    /// someone pressed against the gate has then not got a foot in the doors, and they can still shut
    /// (<see cref="Doors.SecureMargin"/>).
    /// </summary>
    public const float SillDeep = 0.04f;

    /// <summary>How far across the car its trolley of cases reaches, and how high: it hides somebody crouched from the room, but not from a man who comes up to the gate and looks over it.</summary>
    public const float TrolleyX1 = 19.8f, TrolleyTop = 0.95f, TrolleyBed = 0.35f;

    /// <summary>How many bullets each of the cases on it takes before it bursts. A first guess.</summary>
    public const int CaseShots = 5;

    /// <summary>A point in plan on the doors: the same for every car.</summary>
    public static readonly Vector2 LiftDoor = new((DoorX0 + DoorX1) / 2f, -SillDeep);

    private const float CarHigh = 2.4f, DoorHigh = 2.2f;

    /// <summary>The folding gate that keeps you in: seen and shot through.</summary>
    private const string Lattice = "lift_lattice";

    private static void BuildLift(LevelBuilder b)
    {
        BuildStopOne(b);
        BuildStopTwo(b);
        BuildCar(b, 0, Control, caged: false);
        BuildCar(b, 1, Bunks, caged: true);
        BuildCar(b, 2, Shelves, caged: true);
    }

    /// <summary>
    /// One car. Nothing in here may differ from one to the next: the player is moved between them with the
    /// doors shut and must not be able to tell. The gate is on the floor's side of the doors for that reason.
    /// </summary>
    private static void BuildCar(LevelBuilder b, int stop, string onto, bool caged)
    {
        float y = CarHeights[stop];
        RoomDef Alike(RoomDef room) => room with
        {
            Ambient = new Vector3(0.3f, 0.3f, 0.29f), TextureMetres = CarHigh, RailTexture = Lattice, RailHeight = DoorHigh,
        };
        string car = b.Box(Cars[stop], CarX0, CarZ0, CarX1, -SillDeep, y, y + CarHigh, Car, Alike);
        string sill = b.Box(Cars[stop] + ".sill", DoorX0, -SillDeep, DoorX1, 0f, y, y + DoorHigh, Frame, Alike);
        b.Link(car, sill, LiftDoors);
        b.Link(sill, onto, fence: caged);

        // A goods trolley on the west side with two wooden cases on it, waist high: something to duck behind,
        // until it has been shot away. The panels beside the doors are no shelter from a man well off to one side
        // (measured, R43), and steel ones made every second of the ride safe (the hostile review).
        const float west = CarX0 + 0.05f, middle = (west + TrolleyX1) / 2f;
        b.Prop(car + ".trolley", car, new Vector3(west, y, -1f), new Vector3(TrolleyX1, y + TrolleyBed, -0.5f), "crate_metal", TrolleyTop);
        b.Crate(car + ".case.1", car, new Vector3(west, y + TrolleyBed, -1f), new Vector3(middle - 0.01f, y + TrolleyTop, -0.5f), shots: CaseShots);
        b.Crate(car + ".case.2", car, new Vector3(middle + 0.01f, y + TrolleyBed, -1f), new Vector3(TrolleyX1, y + TrolleyTop, -0.5f), shots: CaseShots);

        // Not to be shot out: a dark car would be followed by a lit one.
        b.Lamp(car + ".lamp", car, new Vector3((CarX0 + CarX1) / 2f, y + CarHigh - 0.1f, (CarZ0 - SillDeep) / 2f), Strip, 5f, breakable: false);
    }

    /// <summary>Stop 1, on the fourth floor: where the men sleep. A passage at either end and a wash-room behind, each with a door.</summary>
    private static void BuildStopOne(LevelBuilder b)
    {
        float y = FloorY(StopOne), top = y + Ceiling;
        b.Box(Bunks, 10f, 0f, 30f, 12f, y, top, Barrack, Lit(0.3f, Lattice, DoorHigh));
        b.Box("s1.west", 5f, 0f, 9.7f, 12f, y, top, Barrack, Lit(0.2f));
        b.Box("s1.east", 30.3f, 0f, 35f, 12f, y, top, Barrack, Lit(0.2f));
        b.Box("s1.wash", 14f, 12.3f, 26f, 17f, y, top, Stores, Lit(0.24f));
        b.Doorway(Bunks, "s1.west", new Vector2(9.85f, 7.5f), 1.4f, 2.2f, Frame, OfficeDoor);
        b.Doorway(Bunks, "s1.east", new Vector2(30.15f, 7.5f), 1.4f, 2.2f, Frame, OfficeDoor);
        b.Doorway(Bunks, "s1.wash", new Vector2(16f, 12.15f), 1.4f, 2.2f, Frame, OfficeDoor);
        Lamps(b, Bunks, [14f, 20f, 26f], [6f], top - 0.1f, Strip * 1.4f, 9f);
        b.Pad("rally.1", Bunks, new Vector3(20f, y, 6f), 0f);
        b.Pad("gate.1", Bunks, new Vector3(20.4f, y, 0.7f), 0f);
    }

    /// <summary>Stop 2, on the seventh floor: stores, with two ways in on either side.</summary>
    private static void BuildStopTwo(LevelBuilder b)
    {
        float y = FloorY(StopTwo), top = y + Ceiling;
        b.Box(Shelves, 9f, 0f, 31f, 13f, y, top, Stores, Lit(0.26f, Lattice, DoorHigh));
        foreach ((string side, float x0, float x1, float doorX) in ((string, float, float, float)[])[("w", 4f, 8.7f, 8.85f), ("e", 31.3f, 36f, 31.15f)])
        {
            b.Box($"s2.n{side}", x0, 0f, x1, 6.3f, y, top, Stores, Lit(0.18f));
            b.Box($"s2.s{side}", x0, 6.6f, x1, 13f, y, top, Stores, Lit(0.18f));
            b.Doorway(Shelves, $"s2.n{side}", new Vector2(doorX, 4f), 1.4f, 2.2f, Frame, FireDoor);
            b.Doorway(Shelves, $"s2.s{side}", new Vector2(doorX, 11f), 1.4f, 2.2f, Frame, FireDoor);
        }

        Lamps(b, Shelves, [13f, 20f, 27f], [6.5f], top - 0.1f, Sodium * 1.5f, 9f);
        b.Pad("rally.2", Shelves, new Vector3(20f, y, 6.5f), 0f);
        b.Pad("gate.2", Shelves, new Vector3(20.4f, y, 0.7f), 0f);
    }
}
