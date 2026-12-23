using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is in the carriages, who is aboard, and what you are there to do. The soldiers came on at both
// ends: the troop coach at the rear is theirs, and more are working back from the mail van. Passengers
// sit in their seats and on their bunks; the steward, the guard, the driver and the fireman are at their work.
public static partial class Train
{
    private const float West = 90f, East = -90f, North = 0f, South = 180f;

    /// <summary>How far out from the middle of the carriage the inner and the window place of a double seat are.</summary>
    private const float AisleSeat = 0.95f, WindowSeat = 1.5f;

    /// <summary>A place in a carriage: so far along it from its west end, and so far across.</summary>
    private static Vector3 At(int car, float along, float z, float y = 0f) => new(Span(car).X0 + along, y, z);

    /// <summary>
    /// A double seat against one side of a carriage, with its back: two places, the aisle is left clear.
    /// Returns how far along the carriage its middle is, to sit someone on it.
    /// </summary>
    /// <param name="facingEast">True for a seat whose back is to the engine.</param>
    private static float Seat(LevelBuilder b, int car, string id, float along, bool south, bool facingEast)
    {
        float near = south ? 0.6f : -In + 0.05f, far = south ? In - 0.05f : -0.6f;
        float back = facingEast ? along - 0.12f : along + 0.5f;
        b.Prop($"car.{car}.seat.{id}", Inside(car), At(car, along, near), At(car, along + 0.5f, far, 0.45f), "cloth_green", 1f);
        b.Prop($"car.{car}.seat.{id}.back", Inside(car), At(car, back, near), At(car, back + 0.12f, far, 1.15f), "cloth_green", 1f);

        // Its two places, by the window and by the aisle: free ones are yours to take.
        float side = south ? 1f : -1f, yaw = facingEast ? East : West;
        b.Seat($"car.{car}.seat.{id}.window", Inside(car), At(car, along + 0.25f, WindowSeat * side), yaw);
        b.Seat($"car.{car}.seat.{id}.aisle", Inside(car), At(car, along + 0.25f, AisleSeat * side), yaw);
        return along + 0.25f;
    }

    /// <summary>
    /// A bay: two double seats facing each other across knee room, against one side. Returns where the
    /// west one (facing east) and the east one (facing west) are along the carriage.
    /// </summary>
    private static (float FacingEast, float FacingWest) SeatBay(LevelBuilder b, int car, string id, float middle, bool south) =>
        (Seat(b, car, id + ".w", middle - SeatFromMiddle - 0.5f, south, facingEast: true), Seat(b, car, id + ".e", middle + SeatFromMiddle, south, facingEast: false));

    /// <summary>How far from the middle of its bay a seat's front edge is: one panel, so the seats stand either side of the window.</summary>
    private const float SeatFromMiddle = Panel;

    private static void Furnish(LevelBuilder b)
    {
        for (int car = Mail; car < Carriages; car++)
        {
            (float x0, _) = Span(car);
            if (IsSleeper(car))
            {
                b.Lamp($"car.{car}.lamp.1", Inside(car), At(car, 5f, -1.35f, Ceiling - 0.12f), DimLamp, 6f);
                b.Lamp($"car.{car}.lamp.2", Inside(car), At(car, 15f, -1.35f, Ceiling - 0.12f), DimLamp, 6f);
                for (int i = 0; i < 4; i++)
                {
                    float from = BerthStart(i);
                    string berth = Compartment(car, i);
                    b.Lamp($"{berth}.lamp", berth, At(car, BerthMiddle(i), 0.7f, Ceiling - 0.12f), DimLamp, 3.6f);
                    b.Prop($"{berth}.bunk.w", berth, new Vector3(x0 + from + 0.1f, 0f, -0.3f), new Vector3(x0 + from + 0.9f, 0.45f, 1.8f), "cloth_grey", 1f);
                    b.Prop($"{berth}.bunk.e", berth, new Vector3(x0 + from + BerthLength - 0.9f, 0f, -0.3f), new Vector3(x0 + from + BerthLength - 0.1f, 0.45f, 1.8f), "cloth_grey", 1f);
                }

                // A wash basin at the east end of each sleeper's corridor: somewhere to fill a kettle.
                b.Device(new DeviceDef { Id = $"car.{car}.tap", Room = Inside(car), Position = At(car, 18.6f, -In + 0.03f, 1f), Kind = DeviceKind.Tap });
            }
            else
            {
                b.Lamp($"car.{car}.lamp.1", Inside(car), At(car, 5f, 0f, Ceiling - 0.12f), WarmLamp, 7f);
                b.Lamp($"car.{car}.lamp.2", Inside(car), At(car, 15f, 0f, Ceiling - 0.12f), WarmLamp, 7f);
            }
        }

        // The cab: the firebox glowing in the front wall, the regulator beside it, and the brake by the side door.
        b.Lamp("cab.lamp", Cab, At(Engine, 16.6f, 0f, Ceiling - 0.12f), new Vector3(1.2f, 0.5f, 0.2f), 5.5f);
        b.Prop("cab.firebox", Cab, At(Engine, 14.05f, -0.7f), At(Engine, 14.5f, 0.7f, 1.3f), "hull_rust", 0.8f);
        b.Prop("cab.controls", Cab, At(Engine, 14.05f, -In + 0.1f), At(Engine, 14.6f, -1f, 1.2f), "console", 0.8f);
        b.Device(new DeviceDef
        {
            Id = Brake, Room = Cab, Position = At(Engine, 18.6f, In - 0.03f, 1.2f), Kind = DeviceKind.Brake,
            Door = new Vector2(Span(Engine).X0 + 17f, In + EndWall / 2f),
        });

        // The tender: coal either side of a way through. The flat wagon: crates lashed down, which burst.
        b.Prop("tender.coal.n", Inside(Tender), At(Tender, 2f, -In + 0.1f), At(Tender, 18f, -0.6f, 1.2f), "hull_rust", 1.5f);
        b.Prop("tender.coal.s", Inside(Tender), At(Tender, 2f, 0.6f), At(Tender, 18f, In - 0.1f, 1.2f), "hull_rust", 1.5f);
        (float Along, float Z, float Yaw)[] lashed = [(3f, -1.5f, 8f), (6.4f, 0.3f, -14f), (9.6f, -1.6f, 20f), (13f, 0.3f, 5f), (16f, -1.5f, -9f)];
        for (int i = 0; i < lashed.Length; i++)
        {
            (float along, float z, float yaw) = lashed[i];
            b.Crate($"flat.crate.{i + 1}", Inside(Flat), At(Flat, along, z), At(Flat, along + 1.2f, z + 1.2f, 1.2f), yaw);
        }

        // The mail van: sacks, and a cage across its west end with the registered mail.
        b.Prop("mail.cage", Inside(Mail), At(Mail, 1f, 0.4f), At(Mail, 4.5f, In - 0.1f, 1.9f), "grating", 1f);
        b.Prop("mail.sacks.1", Inside(Mail), At(Mail, 8f, 0.7f), At(Mail, 10.4f, In - 0.1f, 0.8f), "cloth_olive", 1f);
        b.Prop("mail.sacks.2", Inside(Mail), At(Mail, 13f, -In + 0.1f), At(Mail, 15.6f, -0.8f, 0.7f), "cloth_olive", 1f);

        // The baggage car: trunks and crates, and what Hask's man left at the last station.
        (float Along, float Z, float Size, float Yaw)[] trunks = [(2f, 0.6f, 1f, 6f), (4.6f, -1.7f, 0.9f, -8f), (8f, 0.6f, 1.1f, 12f), (11.5f, -1.7f, 1f, 0f), (14.4f, 0.7f, 1f, -5f), (16.8f, -1.6f, 0.9f, 15f)];
        for (int i = 0; i < trunks.Length; i++)
        {
            (float along, float z, float size, float yaw) = trunks[i];
            b.Crate($"baggage.trunk.{i + 1}", Inside(Baggage), At(Baggage, along, z), At(Baggage, along + size, z + size, size), yaw);
        }

        b.Weapon("drop.baggage.gun", Inside(Baggage), At(Baggage, 9.6f, -0.2f), "harrow12");
        b.Weapon("drop.baggage.grenades", Inside(Baggage), At(Baggage, 10.4f, -0.2f), "grenade");
        b.Item("baggage.armour", Inside(Baggage), At(Baggage, 6.6f, -0.2f), ItemKind.Armour);

        // The dining car: four bays down each side with a table between the seats, the galley at the west end.
        for (int i = 0; i < 4; i++)
        {
            foreach (bool south in (bool[])[false, true])
            {
                string id = $"{(south ? "s" : "n")}{i + 1}";
                float middle = BayMiddle(Dining, i);
                SeatBay(b, Dining, id, middle, south);
                float near = south ? 0.75f : -In + 0.1f, far = south ? In - 0.1f : -0.75f;
                b.Prop($"dining.table.{id}", Inside(Dining), At(Dining, middle - 0.45f, near), At(Dining, middle + 0.45f, far, 0.75f), "crate_wood", 1.4f);
            }
        }

        b.Prop("dining.galley", Inside(Dining), At(Dining, 1.4f, 0.7f), At(Dining, 4.4f, In - 0.1f, 0.9f), "console", 1.2f);
        b.Device(new DeviceDef { Id = "dining.tap", Room = Inside(Dining), Position = At(Dining, 2.9f, In - 0.03f, 1.15f), Kind = DeviceKind.Tap });
        b.Item("train.steward_key", Inside(Dining), At(Dining, 4.8f, 0.2f), ItemKind.Key);
        b.Item("train.list", Inside(Dining), At(Dining, BayMiddle(Dining, 1), 0f), ItemKind.Quest);
        b.Button("alarm.dining", Inside(Dining), At(Dining, 19.67f, 1.2f, 1.3f), ButtonAction.Alarm, "button_hurt");
        b.Device(new DeviceDef { Id = "mail.lock", Room = GangwayNorth(Mail), Position = new Vector3(Span(Mail).X1 + 0.03f, 1.2f, -0.5f), Kind = DeviceKind.KeyLock, Key = "train.steward_key", Door = new Vector2(Span(Mail).X1 - EndWall / 2f, DoorZ) });

        // The saloon: bays of armchairs, a bar at the east end with a tap behind it.
        for (int i = 0; i < 3; i++)
        {
            SeatBay(b, Saloon, $"n{i + 1}", BayMiddle(Saloon, i), south: false);
            SeatBay(b, Saloon, $"s{i + 1}", BayMiddle(Saloon, i), south: true);
        }

        b.Prop("saloon.bar", Inside(Saloon), At(Saloon, 15.4f, -In + 0.1f), At(Saloon, 18.4f, -1f, 1f), "crate_wood", 1.4f);
        b.Device(new DeviceDef { Id = "saloon.tap", Room = Inside(Saloon), Position = At(Saloon, 17f, -In + 0.03f, 1.25f), Kind = DeviceKind.Tap });
        b.Button("alarm.sleeper", Inside(SleeperOne), At(SleeperOne, 0.33f, -1.6f, 1.3f), ButtonAction.Alarm, "button_hurt");

        // The day coaches and the troop coach: five bays each side, an aisle down the middle.
        foreach (int car in (int[])[DayOne, DayTwo, Troop])
        {
            for (int i = 0; i < 5; i++)
            {
                SeatBay(b, car, $"n{i + 1}", BayMiddle(car, i), south: false);
                SeatBay(b, car, $"s{i + 1}", BayMiddle(car, i), south: true);
            }
        }

        b.Button("alarm.day", Inside(DayOne), At(DayOne, 0.33f, 1.2f, 1.3f), ButtonAction.Alarm, "button_hurt");

        // The guard's van: his desk and stool, the telegram on its board, and nothing behind it but the night.
        // Panelled like the coaches, and fitted out as a guard's office rather than a shed with a table in
        // it (Gavin, 24 Dec 2026): a joinery desk built in under his south lookout with a lamp on it, a
        // padded seat with a back, a cupboard of pigeonholes beside it with the telegram, the handbrake
        // on its column, a stove with its flue, and parcels and sacks up the other end.
        float office = VanOffice;
        b.Prop("van.desk", Inside(Van), At(Van, office - Panel * 1.5f, 1.2f), At(Van, office + Panel * 1.5f, In - 0.05f, 0.8f), "door_wood", 1.2f);
        b.Prop("van.desk.lamp", Inside(Van), At(Van, office + 0.8f, In - 0.4f, 0.8f), At(Van, office + 0.95f, In - 0.25f, 1.05f), "lamp_glow", 0.3f);
        b.Lamp("van.desk.light", Inside(Van), At(Van, office + 0.87f, In - 0.5f, 1.2f), WarmLamp, 3.5f);
        b.Prop("van.seat", Inside(Van), At(Van, office - 0.3f, 0.35f), At(Van, office + 0.3f, 0.85f, 0.45f), "cloth_green", 1f);
        b.Prop("van.seat.back", Inside(Van), At(Van, office - 0.3f, 0.23f), At(Van, office + 0.3f, 0.35f, 1.05f), "cloth_green", 1f);
        b.Prop("van.rack", Inside(Van), At(Van, office - Panel * 3f, In - 0.4f), At(Van, office - Panel * 2f, In - 0.05f, WindowHead), "door_wood", 0.6f);
        b.Prop("van.brake.column", Inside(Van), At(Van, 17.6f, In - 0.45f), At(Van, 17.72f, In - 0.33f, 1.1f), "hull_rust", 0.5f);
        b.Prop("van.brake.wheel", Inside(Van), At(Van, 17.4f, In - 0.65f, 1.1f), At(Van, 17.92f, In - 0.13f, 1.16f), "hull_rust", 0.5f);
        b.Prop("van.stove", Inside(Van), At(Van, 18.4f, -In + 0.1f), At(Van, 19.2f, -1f, 1.1f), "hull_rust", 1f);
        b.Prop("van.stove.flue", Inside(Van), At(Van, 18.7f, -In + 0.3f, 1.1f), At(Van, 18.9f, -In + 0.5f, Ceiling), "pipes", 0.6f);
        b.Prop("van.parcels.1", Inside(Van), At(Van, 2.2f, -In + 0.1f), At(Van, 4.4f, -0.9f, 0.9f), "crate_wood", 1.1f);
        b.Prop("van.parcels.2", Inside(Van), At(Van, 4.6f, -In + 0.1f), At(Van, 5.7f, -1f, 0.55f), "crate_wood", 1.1f);
        b.Prop("van.sacks", Inside(Van), At(Van, 6.5f, 1f), At(Van, 8.3f, In - 0.1f, 0.6f), "cloth_grey", 1f);
        b.Item("train.telegram", Inside(Van), At(Van, office - Panel * 2.5f, In - 0.8f), ItemKind.Quest);

        // The release that drops the rear: inside the second day coach, by its rear door. Everything
        // behind that door goes, the gangway included, so the door opens onto the night and the coaches
        // falling away into it.
        string[] behind = [$"car.{Troop}", $"car.{Van}", $"roof.{Troop}", $"roof.{Van}", $"gap.{DayTwo}.", $"gap.{Troop}.", $"plank.{DayTwo}", $"plank.{Troop}", $"door.car.{Troop}.", $"door.car.{Van}."];
        string[] rear = [.. b.RoomIds.Where(id => behind.Any(prefix => id.StartsWith(prefix, StringComparison.Ordinal)))];
        b.Device(new DeviceDef
        {
            Id = Coupling, Room = Inside(DayTwo), Position = At(DayTwo, 19.1f, -In + 0.03f, 1.1f), Kind = DeviceKind.Coupling, Links = rear,
        });

        // Your berth, and under the pillow what all of this is about.
        Vector3 berthMiddle = At(SleeperTwo, BerthMiddle(2), 0.7f);
        b.Pad(StartPad, Compartment(SleeperTwo, 2), berthMiddle, North);
        b.Pad(HalcyonRig.StartPad, Compartment(SleeperTwo, 2), berthMiddle, North);
        b.Item("train.dossier", Compartment(SleeperTwo, 2), berthMiddle, ItemKind.Quest);
    }

    private static void BuildPeople(LevelBuilder b)
    {
        GuardDef Soldier(params string[] route) => new(GuardKind.Soldier, route);
        GuardDef Officer(params string[] route) => new(GuardKind.Officer, route);
        string Post(string id, string room, int car, float along, float z, float yaw, float y = 0f)
        {
            b.Pad(id, room, At(car, along, z, y), yaw);
            return id;
        }

        void Man(string id, string room, int car, float along, float z, float yaw, GuardDef guard, float y = 0f) =>
            b.Guard(id, room, At(car, along, z, y), yaw, guard, guard.Kind == GuardKind.Officer ? "officer_coat" : "sentry");

        // The rear: the troop coach is theirs. Four stay in it; two work forward through the day coaches
        // and along the third sleeper's corridor, berth by berth. They keep to one side of the aisle.
        Man("troop.officer", Inside(Troop), Troop, 0.9f, 0.3f, West, Officer(Post("post.troop.w", Inside(Troop), Troop, 0.9f, 0.3f, West), Post("post.troop.e", Inside(Troop), Troop, 19f, 0.3f, East)));
        // Men off watch sit in the bays, here and up the train among the passengers. They look like
        // furniture until they notice you; then they are on their feet with a rifle.
        void SitsArmed(string id, int car, int bay, bool south, bool facingEast, bool window = true)
        {
            float middle = BayMiddle(car, bay), z = (window ? WindowSeat : AisleSeat) * (south ? 1f : -1f);
            float along = facingEast ? middle - SeatFromMiddle - 0.25f : middle + SeatFromMiddle + 0.25f;
            string post = Post($"post.{id}", Inside(car), car, middle + (facingEast ? -0.3f : 0.3f), z, facingEast ? East : West);
            b.Guard(id, Inside(car), At(car, along, z), facingEast ? East : West, new GuardDef(GuardKind.Soldier, [post]) { Seated = true }, "sentry");
        }

        SitsArmed("troop.1", Troop, 1, south: false, facingEast: true);
        SitsArmed("troop.3", Troop, 3, south: false, facingEast: false);
        SitsArmed("troop.4", Troop, 2, south: true, facingEast: false, window: false);
        SitsArmed("seat.day2", DayTwo, 4, south: true, facingEast: false);
        SitsArmed("seat.day1", DayOne, 2, south: false, facingEast: true, window: false);
        SitsArmed("seat.saloon", Saloon, 2, south: true, facingEast: false);
        SitsArmed("seat.dining", Dining, 3, south: false, facingEast: false);
        Man("troop.2", Inside(Troop), Troop, 10f, -0.3f, East, Soldier(Post("post.troop.2", Inside(Troop), Troop, 10f, -0.3f, East), Post("post.troop.2b", Inside(Troop), Troop, 16.5f, -0.3f, West)));

        Man("search.rear.1", Inside(DayTwo), DayTwo, 16f, 0.25f, West, Soldier(
            Post("post.day2.e", Inside(DayTwo), DayTwo, 16f, 0.25f, West), Post("post.day2.w", Inside(DayTwo), DayTwo, 3f, 0.25f, West), Post("post.day1.e", Inside(DayOne), DayOne, 16f, 0.25f, West)));
        Man("search.rear.2", Inside(DayOne), DayOne, 4f, -0.25f, West, Soldier(
            Post("post.day1.w", Inside(DayOne), DayOne, 4f, -0.25f, West), Post("post.s3.e", Inside(SleeperThree), SleeperThree, 17f, -1.35f, West), Post("post.s3.w", Inside(SleeperThree), SleeperThree, 2.5f, -1.35f, East)));

        // Over your head: the roofs are watched from end to end, a man to every three or four carriages.
        // They know the line and keep low for the gantries; you have to learn it.
        (string Id, int From, int To)[] roofs = [("rear", Troop, Van), ("days", DayOne, DayTwo), ("sleepers", SleeperOne, SleeperThree), ("front", Mail, Dining)];
        foreach ((string id, int from, int to) in roofs)
        {
            Man($"roof.{id}", Roof(to), to, 15f, 0.5f, West, Soldier(Post($"post.roof.{id}.e", Roof(to), to, 15f, 0.5f, West, RoofY), Post($"post.roof.{id}.w", Roof(from), from, 5f, 0.5f, East, RoofY)), RoofY);
        }

        // The front: one checking the first sleeper, one in the saloon, and two officers stood over a
        // table in the dining car with the passenger list between them; then the mail van's and the wagon's.
        Man("search.front.1", Inside(SleeperOne), SleeperOne, 3f, -1.35f, East, Soldier(
            Post("post.s1.w", Inside(SleeperOne), SleeperOne, 3f, -1.35f, East), Post("post.s1.e", Inside(SleeperOne), SleeperOne, 17f, -1.35f, West)));
        Man("search.front.2", Inside(Saloon), Saloon, 10f, -0.25f, East, Soldier(Post("post.saloon.mid", Inside(Saloon), Saloon, 10f, -0.25f, East), Post("post.saloon.w", Inside(Saloon), Saloon, 1.2f, -0.25f, East)));
        Man("dining.officer.1", Inside(Dining), Dining, BayMiddle(Dining, 1) - 0.8f, -0.35f, East, Officer(Post("post.dining.1", Inside(Dining), Dining, BayMiddle(Dining, 1) - 0.8f, -0.35f, East)) with { ChatsWith = "dining.officer.2" });
        Man("dining.officer.2", Inside(Dining), Dining, BayMiddle(Dining, 1) + 0.8f, -0.35f, West, Officer(Post("post.dining.2", Inside(Dining), Dining, BayMiddle(Dining, 1) + 0.8f, -0.35f, West), Post("post.dining.door", Inside(Dining), Dining, 18.6f, -0.3f, East)) with { ChatsWith = "dining.officer.1" });
        Man("mail.1", Inside(Mail), Mail, 12f, -0.2f, East, Soldier(Post("post.mail.1", Inside(Mail), Mail, 12f, -0.2f, East), Post("post.mail.w", Inside(Mail), Mail, 6f, -0.4f, West)));
        Man("baggage.1", Inside(Baggage), Baggage, 13f, 0f, West, Soldier(Post("post.baggage.e", Inside(Baggage), Baggage, 13f, 0f, West), Post("post.baggage.w", Inside(Baggage), Baggage, 1.4f, 0f, East)));
        Man("flat.1", Inside(Flat), Flat, 11f, 1.5f, East, Soldier(Post("post.flat.e", Inside(Flat), Flat, 11f, 1.5f, East), Post("post.flat.w", Inside(Flat), Flat, 1.5f, 1.5f, East)));

        // What an alarm brings: three more out of the troop coach, if it is still coupled on, then three out of the mail van.
        for (int i = 0; i < 3; i++)
        {
            Man($"reserve.rear.{i + 1}", Inside(Troop), Troop, 9.5f + i * 1.1f, 0f, West, new GuardDef(i == 1 ? GuardKind.Officer : GuardKind.Soldier, Wave: 1, Hidden: true));
            Man($"reserve.front.{i + 1}", Inside(Mail), Mail, 16f + i * 1.2f, -0.2f, East, new GuardDef(Wave: 2, Hidden: true));
        }

        // Passengers and crew. None of them is your enemy. Each sits where a bay of seats or a bunk puts them.
        void Sits(string id, int car, float along, float z, bool facingEast, string outfit, string? room = null) =>
            b.Seated(id, room ?? Inside(car), At(car, along, z), facingEast ? East : West, outfit);

        // The bays are laid out by Furnish from the same middles: a seat is half a metre deep, a panel out from the middle.
        float FacingEast(float middle) => middle - SeatFromMiddle - 0.25f;
        float FacingWest(float middle) => middle + SeatFromMiddle + 0.25f;

        b.Person("steward", Inside(Dining), At(Dining, 4.9f, 1.3f), East, "coat_man", FigureRole.Civilian);
        b.Seated("guard", Inside(Van), At(Van, VanOffice, 0.6f), South, "clerk");
        b.Person("driver", Cab, At(Engine, 15.2f, -1f), West, "crew", FigureRole.Civilian);
        b.Person("fireman", Cab, At(Engine, 16.4f, 1f), West, "crew", FigureRole.Civilian);

        Sits("dining.a", Dining, FacingEast(BayMiddle(Dining, 0)), WindowSeat, true, "traveller");
        Sits("dining.b", Dining, FacingWest(BayMiddle(Dining, 0)), WindowSeat, false, "traveller_woman");
        Sits("saloon.a", Saloon, FacingEast(BayMiddle(Saloon, 0)), WindowSeat, true, "traveller_woman");
        Sits("saloon.b", Saloon, FacingWest(BayMiddle(Saloon, 1)), -WindowSeat, false, "traveller");

        // On their bunks in the sleepers, facing across the berth.
        float Bunk(int berth, bool westBunk) => BerthStart(berth) + (westBunk ? 0.5f : BerthLength - 0.5f);
        Sits("sleeper1.a", SleeperOne, Bunk(0, true), 0.6f, true, "traveller", Compartment(SleeperOne, 0));
        Sits("sleeper1.b", SleeperOne, Bunk(2, false), 0.9f, false, "traveller_woman", Compartment(SleeperOne, 2));
        Sits("sleeper2.a", SleeperTwo, Bunk(1, true), 0.4f, true, "crew_woman", Compartment(SleeperTwo, 1));
        Sits("sleeper2.b", SleeperTwo, Bunk(1, false), 1.1f, false, "traveller", Compartment(SleeperTwo, 1));
        Sits("sleeper3.a", SleeperThree, Bunk(0, false), 0.7f, false, "traveller_woman", Compartment(SleeperThree, 0));
        Sits("sleeper3.b", SleeperThree, Bunk(3, true), 0.7f, true, "traveller_woman", Compartment(SleeperThree, 3));

        // In the day coaches, scattered through the bays on both sides.
        (int Car, int Bay, bool South, bool East, bool Window, string Outfit)[] seated =
        [
            (DayOne, 0, true, true, true, "traveller"), (DayOne, 1, false, false, true, "crew_woman"), (DayOne, 1, false, true, false, "crew"),
            (DayOne, 3, true, false, true, "traveller_woman"), (DayOne, 4, false, true, true, "traveller"),
            (DayTwo, 0, false, true, true, "crew"), (DayTwo, 2, true, true, true, "traveller_woman"), (DayTwo, 2, true, false, false, "traveller"),
            (DayTwo, 3, false, false, true, "crew_woman"),
        ];
        for (int i = 0; i < seated.Length; i++)
        {
            (int car, int bay, bool south, bool east, bool window, string outfit) = seated[i];
            float start = BayMiddle(car, bay), across = (window ? WindowSeat : AisleSeat) * (south ? 1f : -1f);
            Sits($"car.{car}.passenger.{i + 1}", car, east ? FacingEast(start) : FacingWest(start), across, east, outfit);
        }
    }

    /// <summary>The rooms, and the families of rooms by the start of their ids, where a passenger would be out of place.</summary>
    private static readonly string[] NotForPassengers =
    [
        $"car.{Troop}", $"car.{Van}", $"car.{Mail}", $"car.{Baggage}", $"car.{Tender}", $"car.{Flat}", "car.0", "roof", "plank", "foot", Trackside,
    ];

    private static void BuildMission(LevelBuilder b) => b.Mission = new MissionDef("Train")
    {
        Place = "The night express, westbound",
        When = "0320 hours. Snow on the line",
        Briefing =
        [
            "You are carrying the dossier west by the night express. The train has been stopped and soldiers are aboard at both ends. They are asking for you by your berth.",
            "Their own coach is coupled on behind. Go back, drop it and the men in it, then come forward to the engine. Pull the brake in the cab, and get off when it stops.",
            "There are passengers in every carriage. They are not yours to spend.",
        ],
        Notes =
        [
            new DossierNote("hask", "Three ways along: the corridor, over the roofs, or the footboard on the south side. Gun away and you are a passenger: take a free seat and they walk by. On the roof, get down for the gantries. The release is by the rear door of the second day coach. H."),
            new DossierNote("marsh", "The Chief had me type your travel plans twice. One for the file. She does like a spare. Wrap up warm."),
            new DossierNote("quill", "The Travelling Kettle: take it in hand like a pistol and pull the trigger, and the carriage fills with steam. Refill at any tap. Do not make tea in it. Pemberton made tea in it."),
        ],
        Loadout = [new LoadoutItem("halden_s"), new LoadoutItem("knife"), new LoadoutItem("kettle")],

        // You are a passenger with a ticket, until they know your face. No passenger has business in
        // the vans, the troop coach, the engine, on the wagons, or outside.
        PassengerCover = true,
        Restricted = [.. b.RoomIds.Where(id => NotForPassengers.Any(prefix => id == prefix || id.StartsWith(prefix + ".", StringComparison.Ordinal)))],
        Kit = [ItemKind.Kettle],

        // A first guess: nobody has played it.
        TargetSeconds = 780f,
        Objectives =
        [
            new ObjectiveDef("dossier", ObjectiveKind.Collect, "Keep the dossier") { Targets = ["train.dossier"] },
            new ObjectiveDef("uncouple", ObjectiveKind.Use, "Uncouple the rear") { Targets = [Coupling], Radio = "That's their coach gone. Now come forward." },
            new ObjectiveDef("route", ObjectiveKind.Collect, "Find who sold your route") { Targets = ["train.list"], From = "secret" },
            new ObjectiveDef("passengers", ObjectiveKind.Avoid, "Minimise civilian casualties") { Rule = AvoidRule.CivilianDeaths, Allowed = [5, 3, 0] },
            new ObjectiveDef("brake", ObjectiveKind.Use, "Stop the train") { Targets = [Brake], Radio = "She's stopping. Off you get, before they work out why." },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Get off and away") { Targets = [Trackside] },
        ],
    };
}
