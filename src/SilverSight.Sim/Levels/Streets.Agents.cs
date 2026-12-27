using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The Meridian's agents and their three vans; the park's locked gate; and what the shops have for you.
public static partial class Streets
{
    /// <summary>The two men with newspapers who follow you up Registry Street.</summary>
    public static readonly string[] Tails = ["tail.1", "tail.2"];

    /// <summary>The comms vans, by the prop a charge takes away: in the delivery yard, across the exit street, and in the last lane.</summary>
    public static readonly string[] Vans = ["van.1", "van.2", "van.3"];

    /// <summary>Where a charge goes on each.</summary>
    public static readonly string[] VanCharges = ["van.1.charge", "van.2.charge", "van.3.charge"];

    /// <summary>The logbook on the second van's seat: the mission's hidden evidence, lost if the van goes first.</summary>
    public const string Logbook = "streets.logbook";

    /// <summary>The padlock on the park's west gate, and its key, which hangs in the bandstand.</summary>
    public const string GateLock = "park.lock", GateKey = "park.key";

    /// <summary>Who comes in by the office's windows, down the first stair, and (from Secret Agent) down the second.</summary>
    public const int WindowWave = 31, StairWave = 32, UpperStairWave = 33;

    /// <summary>How many men there are to send. Fewer than a whole run may need: the fallen are used again once out of sight.</summary>
    private const int PoolMen = 18;

    /// <summary>The three who wait on the helipad, whatever the clearance (Gavin). Above <see cref="Posted"/>, which is made from it.</summary>
    public static readonly string[] PadMen = ["post.pad.1", "post.pad.2", "post.pad.3"];

    /// <summary>
    /// The men who hold the last building and are there from the start, from the hall up to the roof (Gavin,
    /// after playing it): the first <see cref="PostedOnAgent"/> on Agent, all of them from Secret Agent.
    /// </summary>
    public static readonly string[] Posted = ["post.hall.1", "post.office.1", "post.stair.2", .. PadMen, "post.hall.2", "post.stair.1", "post.office.2"];

    /// <summary>How many of <see cref="Posted"/> are there on Agent.</summary>
    public const int PostedOnAgent = 6;

    /// <summary>How far off a shot or blast brings one of them, in metres: a floor or so, and never the van in the lane outside. A first guess.</summary>
    private const float PostedAnswerMetres = 12f;

    /// <summary>The same for the three on the helipad: less than the drop to the office, so that they are still there when the player comes up. A first guess.</summary>
    private const float PadAnswerMetres = 6f;

    private const string VanSeat = "van.2.seat";

    /// <summary>How deep the open cab is, in metres.</summary>
    private const float SeatDeep = 0.4f;

    private const string AgentOutfit = "long_coat", FromSecret = "secret";

    private static readonly DoorDef ParkGate = new(DoorKind.Swing, "door_metal", OpenSeconds: 0.7f, Locked: true);

    /// <summary>Where men may arrive: round a corner, or in a street already left. A pad's id, where it is, and its room if it is indoors.</summary>
    private static readonly (string Id, float X, float Z, string? Room)[] WaysIn =
    [
        ("in.street.west", 13.4f, 31.2f, null), ("in.street.mid", 40f, 12f, null), ("in.street.east", 60f, 14f, null), ("in.arcade", 49.4f, 42f, Arcade),
        ("in.market.west", 25.4f, 60f, "market.west.end"), ("in.market.south", 51.6f, 65.6f, "market.south.end"), ("in.bay", 89.4f, 38.8f, "bay.end"),
        ("in.yard", 71f, 65f, null), ("in.square.west", 52f, 75f, null), ("in.square.east", 126f, 101.6f, null), ("in.square.south", 64f, 104.4f, null),
        ("in.exit", 104.8f, 103f, null), ("in.park.south", 94.6f, 177f, null), ("in.park.east", 124f, 162f, null), ("in.park.west", 60f, 164f, null),
        ("in.lane.north", 50f, 131f, null), ("in.lane.west", 3.7f, 149f, null), ("in.lane.court", 27.5f, 151f, null), ("in.lane.bend", 24f, 139.8f, null), ("in.lane.end", 13.6f, 132f, null),
    ];

    /// <summary>The ids of those places.</summary>
    public static IEnumerable<string> WaysInIds => WaysIn.Select(way => way.Id);

    private static void BuildAgents(City c)
    {
        LevelBuilder b = c.Builder;
        foreach ((string id, float x, float z, string? room) in WaysIn)
        {
            if (room is null)
            {
                c.Pad(id, x, z);
            }
            else
            {
                b.Pad(id, room, new Vector3(x, 0f, z), 0f);
            }
        }

        void Man(string id, int wave, string room, float x, float y, float z, float yaw, bool hidden = true, string from = "agent") =>
            b.Guard(id, room, new Vector3(x, y, z), yaw, new GuardDef(Wave: wave, Hidden: hidden) { From = from }, AgentOutfit);

        // Two men reading the paper between the parked car and the news stand. They are nobody's wave.
        Man(Tails[0], 0, c.Ground(17f, 16.8f, Tails[0]), 17f, 0f, 16.8f, FaceNorth, hidden: false);
        Man(Tails[1], 0, c.Ground(19.6f, 16.2f, Tails[1]), 19.6f, 0f, 16.2f, FaceNorth, hidden: false);

        // The pool waits in the roped side street, where nobody goes; they are not there until they are sent.
        for (int i = 0; i < PoolMen; i++)
        {
            float x = 32f + i % 6 * 1.2f, z = -9.4f + i / 6 * 1f;
            Man($"agent.{i + 1}", PursuitDef.Wave, c.Ground(x, z, $"agent.{i + 1}"), x, 0f, z, FaceSouth);
        }

        // The building: a pair behind the first floor's store door, one more on the third (two on Covert), and two on ropes.
        Man("stair.1", StairWave, "b.store.1", 11f, FloorMetres, 98.3f, FaceWest);
        Man("stair.2", StairWave, "b.store.1", 12.6f, FloorMetres, 98.3f, FaceWest);
        Man("stair.3", UpperStairWave, "b.store.3", 15.4f, FloorMetres * 3f, 98.3f, FaceEast, from: FromSecret);
        Man("stair.4", UpperStairWave, "b.store.3", 13.8f, FloorMetres * 3f, 98.3f, FaceEast, from: "covert");
        Man("rope.1", WindowWave, Office, 5.6f, OfficeY, 104f, FaceEast);
        Man("rope.2", WindowWave, Office, 5.6f, OfficeY, 108f, FaceEast);
        BuildPosted(b);
        for (int i = 0; i < 2; i++)
        {
            float z = 104f + i * 4f;
            b.BreachWindow($"pane.office.{i + 1}", Office, LevelBuilder.West, z - 0.8f, z + 0.8f, OfficeY + 0.7f, OfficeY + 2.6f, Frame,
                room => room with { Ambient = Morning, Fog = new FogDef(Haze, 30f, 160f), LightCell = 1f });
            b.Pad($"land.office.{i + 1}", Office, new Vector3(BuildingWest + 2.6f, OfficeY, z), FaceEast);
        }

        BuildVans(c);
        BuildSupplies(c);
    }

    private static void BuildPosted(LevelBuilder b)
    {
        const float turn = FloorMetres / 2f;
        (string Room, float X, float Y, float Z, float Yaw)[] places =
        [
            (Hall, 16.9f, 0f, 106.6f, FaceSouth), (Office, 15f, OfficeY, 106.8f, FaceWest), ("b.east.2.half", 19f, OfficeY + turn, 93.2f, FaceSouth),
            (Helipad, 9.6f, RoofY, 101.6f, FaceEast), (Helipad, 9.8f, RoofY, 104.8f, FaceEast), (Helipad, 9.4f, RoofY, 108.8f, FaceEast),
            (Hall, 8f, 0f, 103f, FaceEast), ("b.west.1.half", 5f, FloorMetres + turn, 93.2f, FaceSouth), (Office, 20.6f, OfficeY, 110f, FaceWest),
        ];
        for (int i = 0; i < Posted.Length; i++)
        {
            (string room, float x, float y, float z, float yaw) = places[i];
            b.Guard(Posted[i], room, new Vector3(x, y, z), yaw, new GuardDef { From = i < PostedOnAgent ? "agent" : FromSecret, AnswersWithin = room == Helipad ? PadAnswerMetres : PostedAnswerMetres, AnswersOwnFloor = room == Helipad }, AgentOutfit);
        }
    }

    private static void BuildVans(City c)
    {
        Van(c, 0, 77.6f, 52.4f, 82.8f, 54.5f, chargeNorth: false);
        Van(c, 1, 99.4f, 109.5f, 104.6f, 111.6f, chargeNorth: true);
        Van(c, 2, 10.2f, 123f, 12.3f, 128.2f, chargeNorth: false);

        // The second van's near door is open, and the driver's logbook is on the seat.
        const float seat = 0.9f;
        string street = c.Ground(99.6f, 110.6f, Logbook);
        c.Builder.Barrier(VanSeat, street, new Vector3(99.4f, 0f, 110.1f), new Vector3(99.4f + SeatDeep, seat, 111f), "van_seat", 0.9f);
        c.Builder.Item(Logbook, street, new Vector3(99.4f + SeatDeep / 2f, seat, 110.55f), ItemKind.Quest);
    }

    /// <summary>
    /// A van: a body and a cab that only a blast shifts, a dish on the roof, and under them the chassis, which
    /// is what is left. It lies along whichever way its footprint is longer, its cab at the low end.
    /// </summary>
    private static void Van(City c, int index, float x0, float z0, float x1, float z1, bool chargeNorth)
    {
        const float clear = 0.35f, top = 2.5f, cabTop = 1.9f, cab = 1.5f;
        LevelBuilder b = c.Builder;
        string id = Vans[index], room = c.Holding(x0, z0, x1, z1, id);
        if (room.Length == 0)
        {
            return;
        }

        bool alongX = x1 - x0 > z1 - z0;
        float door = index == 1 ? SeatDeep : 0f;
        b.Barrier(id, room, new Vector3(alongX ? x0 + cab : x0, clear, alongX ? z0 : z0 + cab), new Vector3(x1, top, z1), "van_side", top - clear);
        b.Barrier(id + ".cab", room, new Vector3(x0 + door, clear, z0), new Vector3(alongX ? x0 + cab : x1, cabTop, alongX ? z1 : z0 + cab), "van_cab", cabTop - clear);
        b.Prop(id + ".chassis", room, new Vector3(x0 + 0.12f + door, 0f, z0 + 0.12f), new Vector3(x1 - 0.12f, clear + 0.08f, z1 - 0.12f), "van_under", 1f);
        c.Wheels(id, room, new Vector3(x0 + door, 0f, z0), new Vector3(x1, clear, z1), 0.7f, 0.5f);
        Vector2 dish = alongX ? new Vector2(x1 - 1.4f, (z0 + z1) / 2f) : new Vector2((x0 + x1) / 2f, z1 - 1.4f);
        b.Staged(id + ".dish", room, new Vector3(dish.X - 0.55f, top, dish.Y - 0.55f), new Vector3(dish.X + 0.55f, top + 0.5f, dish.Y + 0.55f), "metal_panel", 1f);

        // On the side towards whoever comes to it.
        Vector3 at = alongX ? new Vector3((x0 + x1) / 2f + 0.6f, 1.1f, chargeNorth ? z0 - 0.04f : z1 + 0.04f) : new Vector3(x1 + 0.04f, 1.1f, (z0 + z1) / 2f + 0.6f);
        b.Device(new DeviceDef { Id = VanCharges[index], Room = room, Position = at, Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f, Needed = true });
    }

    /// <summary>What there is to take: a vest at the chemist's, rounds at the hardware shop and the café, and the key to the park's gate.</summary>
    private static void BuildSupplies(City c)
    {
        LevelBuilder b = c.Builder;
        b.Item("streets.vest", Chemist, new Vector3(60.2f, 0f, 30f), ItemKind.Armour);
        b.Weapon("streets.rounds.1", Hardware, new Vector3(83.6f, 0f, 110.6f), Weapons.Arsenal.Krieg.Id);
        b.Weapon("streets.rounds.2", Hardware, new Vector3(94.8f, 0f, 105.4f), Weapons.Arsenal.Krieg.Id);
        b.Weapon("streets.rounds.3", Kitchen, new Vector3(41.2f, 0f, 148.6f), Weapons.Arsenal.Krieg.Id);

        b.Item(GateKey, c.Ground(86f, 146f, GateKey), new Vector3(86f, 0.3f, 146f), ItemKind.Key);
        b.Device(new DeviceDef
        {
            Id = GateLock, Room = c.Ground(56.4f, 157.6f, GateLock), Position = new Vector3(56.06f, 1.2f, 157.7f), Kind = DeviceKind.KeyLock, Key = GateKey, Door = new Vector2(55.85f, 159f),
            ShotOpens = true, Needed = true,
        });
    }

    /// <summary>
    /// The stages, and what each sends (Agent and Secret Agent raised after Gavin
    /// found them dull). The building has its own men, and only on Covert does anybody come in after you.
    /// </summary>
    private static PursuitDef Pursuit() => new(
    [
        new("market", [24f, 18.25f, 92.5f, 68.2f], ["in.street.west", "in.street.mid", "in.street.east", "in.arcade", "in.market.west", "in.market.south", "in.bay"])
        {
            Out = [86f, 68f], Men = [4, 6, 4], FirstSeconds = 6f, EndedBy = Vans[0],
        },
        new("street", [-1f, -14f, 63f, 38.5f], ["in.street.west", "in.arcade"]) { Men = [2, 4, 2], FirstSeconds = 8f },
        new("crossroads", [55.9f, 68.2f, 132.5f, 124.2f], ["in.yard", "in.square.west", "in.square.east", "in.square.south", "in.exit"]) { Out = [100.6f, 124f], Men = [6, 8, 6], FirstSeconds = 1.5f, EndedBy = Vans[1] },
        new("park", [55.9f, 124.2f, 130.5f, 180.5f], ["in.exit", "in.park.south", "in.park.east"]) { Out = [56f, 159f], Men = [6, 8, 6], FirstSeconds = 1.5f },
        new("building", [3f, 91f, 23f, 111.8f], ["in.lane.end", "in.lane.bend"]) { Men = [0, 0, 2], MostUp = [0, 0, 2], FirstSeconds = 20f, EverySeconds = [24f, 24f, 24f] },
        new("lanes", [-2.5f, 111.8f, 55.9f, 168.5f], ["in.park.west", "in.lane.north", "in.lane.west", "in.lane.court", "in.lane.bend", "in.lane.end"]) { Out = [12.2f, 112f], Men = [4, 6, 4], FirstSeconds = 1.5f, EndedBy = Vans[2] },
    ])
    {
        Tails = Tails, TailsFrom = [28f, -14f, 62f, 18.2f], LooseRooms = [Arcade], LooseCall = "THE MEN BEHIND YOU ARE RUNNING",
    };
}
