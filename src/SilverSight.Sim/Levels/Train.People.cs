using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is aboard, and what you are there to do. The soldiers came on at both ends: the troop coach at the
// rear is theirs, and more are working back from the mail van. Passengers sit in their seats and on
// their bunks; the steward, the guard, the driver and the fireman are at their work.
public static partial class Train
{
    private const float West = 90f, East = -90f, North = 0f, South = 180f;

    /// <summary>The ids of the two papers that say who sold your route: the officers' list, and the telegram in the guard's van.</summary>
    public const string PassengerList = "train.list", Telegram = "train.telegram";

    /// <summary>The id of the rule that you must not be seen for what you are inside the train while the troop coach is still coupled on.</summary>
    public const string Unmade = "unmade";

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

        // The rear: the troop coach is theirs. Five stay in it; two work forward through the day coaches
        // and along the third sleeper's corridor, berth by berth. They keep to one side of the aisle.
        Man("troop.officer", Inside(Troop), Troop, 0.9f, 0.3f, West, Officer(Post("post.troop.w", Inside(Troop), Troop, 0.9f, 0.3f, West), Post("post.troop.e", Inside(Troop), Troop, 19f, 0.3f, East)));

        // Men off watch sit in the bays, here and up the train among the passengers. They look like
        // furniture until they notice you; then they are on their feet with a rifle. Each one's post,
        // where he goes back to stand, is in the aisle beside his bay: the bay itself may have a table
        // in it (the dining car's did, and he stood up into it).
        void SitsArmed(string id, int car, int bay, bool south, bool facingEast, bool window = true)
        {
            float middle = BayMiddle(car, bay), side = south ? 1f : -1f, z = (window ? WindowSeat : AisleSeat) * side;
            float along = facingEast ? middle - SeatFromMiddle - 0.25f : middle + SeatFromMiddle + 0.25f;
            string post = Post($"post.{id}", Inside(car), car, middle, 0.3f * side, facingEast ? East : West);
            b.Guard(id, Inside(car), At(car, along, z), facingEast ? East : West, new GuardDef(GuardKind.Soldier, [post]) { Seated = true }, "sentry");
        }

        SitsArmed("troop.1", Troop, 1, south: false, facingEast: true);
        SitsArmed("troop.3", Troop, 3, south: false, facingEast: false);
        SitsArmed("troop.4", Troop, 2, south: true, facingEast: false, window: false);
        SitsArmed("seat.day2", DayTwo, 4, south: true, facingEast: false);
        SitsArmed("seat.day1", DayOne, 2, south: false, facingEast: true, window: false);
        SitsArmed("seat.saloon", Saloon, 2, south: true, facingEast: false);
        SitsArmed("seat.dining", Dining, 3, south: false, facingEast: false, window: false);

        // The troop coach is the fullest carriage on the train: four more of them off watch.
        SitsArmed("troop.5", Troop, 0, south: false, facingEast: true);
        SitsArmed("troop.6", Troop, 2, south: false, facingEast: true, window: false);
        SitsArmed("troop.7", Troop, 3, south: true, facingEast: true);
        SitsArmed("troop.8", Troop, 1, south: true, facingEast: false);
        Man("troop.2", Inside(Troop), Troop, 10f, -0.3f, East, Soldier(Post("post.troop.2", Inside(Troop), Troop, 10f, -0.3f, East), Post("post.troop.2b", Inside(Troop), Troop, 16.5f, -0.3f, West)));

        // The searchers. They are going through the train looking for one passenger, and look hard at
        // anyone on their feet near them: sat down you are furniture, in a berth with the door shut you
        // are not there (Gavin, 24 Dec 2026: "take a seat when guards haven't seen you and they can walk
        // by you"). One comes through your own sleeper inside the first minute: they have your berth.
        // In a sleeper's corridor a man keeps to the window side, so there is room to pass him.
        Man("search.rear.1", Inside(DayTwo), DayTwo, 16f, 0.25f, West, Soldier(
            Post("post.day2.e", Inside(DayTwo), DayTwo, 16f, 0.25f, West), Post("post.day2.w", Inside(DayTwo), DayTwo, 3f, 0.25f, West), Post("post.day1.e", Inside(DayOne), DayOne, 16f, 0.25f, West)) with { ChecksFaces = true });
        Man("search.rear.2", Inside(DayOne), DayOne, 4f, -0.25f, West, Soldier(
            Post("post.day1.w", Inside(DayOne), DayOne, 4f, -0.25f, West), Post("post.s3.e", Inside(SleeperThree), SleeperThree, 17f, CorridorPostZ, West), Post("post.s3.w", Inside(SleeperThree), SleeperThree, 2.5f, CorridorPostZ, West),
            Post("post.s2.e", Inside(SleeperTwo), SleeperTwo, 17f, CorridorPostZ, West), Post("post.s2.w", Inside(SleeperTwo), SleeperTwo, 2.5f, CorridorPostZ, East)) with { ChecksFaces = true });

        // Over your head: the roofs are watched from end to end, a man to every three or four carriages.
        // They know the line and keep low for the gantries; you have to learn it.
        (string Id, int From, int To)[] roofs = [("rear", Troop, Van), ("days", DayOne, DayTwo), ("sleepers", SleeperOne, SleeperThree), ("front", Mail, Dining)];
        foreach ((string id, int from, int to) in roofs)
        {
            Man($"roof.{id}", Roof(to), to, 15f, 0.5f, West, Soldier(Post($"post.roof.{id}.e", Roof(to), to, 15f, 0.5f, West, RoofY), Post($"post.roof.{id}.w", Roof(from), from, 5f, 0.5f, East, RoofY)), RoofY);
        }

        // The front: one checking the first sleeper, one in the saloon, and two officers stood over a
        // table in the dining car with the passenger list on it; then the mail van's and the wagon's.
        Man("search.front.1", Inside(SleeperOne), SleeperOne, 3f, CorridorPostZ, East, Soldier(
            Post("post.s1.w", Inside(SleeperOne), SleeperOne, 3f, CorridorPostZ, East), Post("post.s1.e", Inside(SleeperOne), SleeperOne, 17f, CorridorPostZ, West)) with { ChecksFaces = true });
        Man("search.front.2", Inside(Saloon), Saloon, 10f, -0.25f, East, Soldier(Post("post.saloon.mid", Inside(Saloon), Saloon, 10f, -0.25f, East), Post("post.saloon.w", Inside(Saloon), Saloon, 1.2f, -0.25f, East)) with { ChecksFaces = true });
        Man("dining.officer.1", Inside(Dining), Dining, BayMiddle(Dining, 1) - 0.8f, -0.42f, East, Officer(Post("post.dining.1", Inside(Dining), Dining, BayMiddle(Dining, 1) - 0.8f, -0.42f, East)) with { ChatsWith = "dining.officer.2" });
        Man("dining.officer.2", Inside(Dining), Dining, BayMiddle(Dining, 1) + 0.8f, -0.42f, West, Officer(Post("post.dining.2", Inside(Dining), Dining, BayMiddle(Dining, 1) + 0.8f, -0.42f, West), Post("post.dining.door", Inside(Dining), Dining, 18.6f, -0.3f, East)) with { ChatsWith = "dining.officer.1" });
        Man("mail.1", Inside(Mail), Mail, 12f, 0f, East, Soldier(Post("post.mail.1", Inside(Mail), Mail, 12f, 0f, East), Post("post.mail.w", Inside(Mail), Mail, 6f, -0.2f, West)));
        Man("baggage.1", Inside(Baggage), Baggage, 13f, 0f, West, Soldier(Post("post.baggage.e", Inside(Baggage), Baggage, 13f, 0f, West), Post("post.baggage.w", Inside(Baggage), Baggage, 1.4f, 0f, East)));
        Man("flat.1", Inside(Flat), Flat, 11f, 1.5f, East, Soldier(Post("post.flat.e", Inside(Flat), Flat, 11f, 1.5f, East), Post("post.flat.w", Inside(Flat), Flat, 1.5f, 1.5f, East)));

        // What an alarm brings: three more out of the troop coach, if it is still coupled on, then three out of the mail van.
        for (int i = 0; i < 3; i++)
        {
            Man($"reserve.rear.{i + 1}", Inside(Troop), Troop, 9.5f + i * 1.1f, 0f, West, new GuardDef(i == 1 ? GuardKind.Officer : GuardKind.Soldier, Wave: 1, Hidden: true));
            Man($"reserve.front.{i + 1}", Inside(Mail), Mail, 16.4f + i * 1.1f, 0.1f, East, new GuardDef(Wave: 2, Hidden: true));
        }
    }

    /// <summary>
    /// Passengers and crew. None of them is your enemy. Each sits where a bay of seats or a bunk puts
    /// them, in travelling clothes: the first build had some in orange overalls and hard hats.
    /// </summary>
    private static void BuildPassengers(LevelBuilder b)
    {
        void Sits(string id, int car, float along, float z, bool facingEast, string outfit, string? room = null) =>
            b.Seated(id, room ?? Inside(car), At(car, along, z), facingEast ? East : West, outfit);

        // The bays are laid out by Furnish from the same middles: a seat is half a metre deep, a panel out from the middle.
        float FacingEast(float middle) => middle - SeatFromMiddle - 0.25f;
        float FacingWest(float middle) => middle + SeatFromMiddle + 0.25f;

        // The steward in his white jacket at the galley; the guard at his desk; the driver and the
        // fireman in dark coats, the fireman at the firebox and out of the way of the side door.
        b.Person("steward", Inside(Dining), At(Dining, 4.9f, 1.3f), East, "coat_man", FigureRole.Civilian);
        // (The telegram is on the guard's own desk, so putting him to sleep for it is fair, as with BARRACKS' clerk: Gavin, 31 Dec 2026.)
        b.Seated("guard", Inside(Van), At(Van, VanOffice, 0.6f), South, "clerk", mayBeStunned: true);
        b.Person("driver", Cab, At(Engine, 15.2f, -1f), West, "hired_hat", FigureRole.Civilian);
        b.Person("fireman", Cab, At(Engine, 15.3f, 1.25f), West, "hired", FigureRole.Civilian);

        // (carriage, bay, south side, facing east, window seat): man, woman, man, woman down the list.
        (int Car, int Bay, bool South, bool East, bool Window)[] seated =
        [
            (Dining, 0, true, true, true), (Dining, 0, true, false, true), (Dining, 2, false, true, true), (Dining, 2, false, false, true),
            (Dining, 2, true, true, false), (Dining, 3, true, false, true),
            (Saloon, 0, true, true, true), (Saloon, 1, false, false, true), (Saloon, 0, false, true, false), (Saloon, 1, true, false, true),
            (DayOne, 0, true, true, true), (DayOne, 1, false, false, true), (DayOne, 1, false, true, false), (DayOne, 3, true, false, true),
            (DayOne, 4, false, true, true), (DayOne, 0, false, false, true), (DayOne, 2, true, true, true), (DayOne, 3, false, true, false),
            (DayOne, 4, true, false, false),
            (DayTwo, 0, false, true, true), (DayTwo, 2, true, true, true), (DayTwo, 2, true, false, false), (DayTwo, 3, false, false, true),
            (DayTwo, 1, true, false, true), (DayTwo, 1, false, true, true), (DayTwo, 3, true, true, false), (DayTwo, 0, true, false, true),

            // Fuller day coaches: a third of the seats taken, not a fifth.
            (DayOne, 2, false, false, true), (DayOne, 4, true, true, true), (DayOne, 3, false, false, true), (DayOne, 0, true, false, false), (DayOne, 1, true, true, true),
            (DayTwo, 4, false, true, true), (DayTwo, 2, false, false, true), (DayTwo, 0, false, false, false), (DayTwo, 3, true, false, true), (DayTwo, 1, false, false, false),
            (Saloon, 2, false, true, true), (Saloon, 1, true, true, false),
        ];
        for (int i = 0; i < seated.Length; i++)
        {
            (int car, int bay, bool south, bool east, bool window) = seated[i];
            float middle = BayMiddle(car, bay), across = (window ? WindowSeat : AisleSeat) * (south ? 1f : -1f);
            Sits($"car.{car}.passenger.{i + 1}", car, east ? FacingEast(middle) : FacingWest(middle), across, east, i % 2 == 0 ? "traveller" : "traveller_woman");
        }

        // On their bunks in the sleepers, facing across the berth.
        float Bunk(int berth, bool westBunk) => BerthStart(berth) + (westBunk ? 0.5f : BerthLength - 0.5f);
        Sits("sleeper1.a", SleeperOne, Bunk(0, true), 0.7f, true, "traveller", Compartment(SleeperOne, 0));
        Sits("sleeper1.b", SleeperOne, Bunk(2, false), 0.9f, false, "traveller_woman", Compartment(SleeperOne, 2));
        Sits("sleeper1.c", SleeperOne, Bunk(3, true), 1.1f, true, "traveller", Compartment(SleeperOne, 3));
        Sits("sleeper2.a", SleeperTwo, Bunk(1, true), 0.5f, true, "traveller_woman", Compartment(SleeperTwo, 1));
        Sits("sleeper2.b", SleeperTwo, Bunk(1, false), 1.1f, false, "traveller", Compartment(SleeperTwo, 1));
        Sits("sleeper2.c", SleeperTwo, Bunk(3, false), 0.8f, false, "traveller_woman", Compartment(SleeperTwo, 3));
        Sits("sleeper3.a", SleeperThree, Bunk(0, false), 0.7f, false, "traveller_woman", Compartment(SleeperThree, 0));
        Sits("sleeper3.b", SleeperThree, Bunk(3, true), 0.7f, true, "traveller", Compartment(SleeperThree, 3));
        Sits("sleeper3.c", SleeperThree, Bunk(1, true), 1f, true, "traveller", Compartment(SleeperThree, 1));

        // It is twenty past three in the morning: some of them are asleep on their bunks, heads to the window.
        (string Id, int Car, int Berth, bool WestBunk)[] sleepers =
        [
            ("sleeper1.d", SleeperOne, 1, true), ("sleeper2.d", SleeperTwo, 0, false), ("sleeper3.d", SleeperThree, 2, true), ("sleeper3.e", SleeperThree, 3, false),
        ];
        for (int i = 0; i < sleepers.Length; i++)
        {
            (string id, int car, int berth, bool westBunk) = sleepers[i];
            b.Asleep(id, Compartment(car, berth), At(car, Bunk(berth, westBunk), SleeperLiesZ, 0.45f), SleeperYaw, i % 2 == 0 ? "traveller" : "traveller_woman");
        }

        // A man at the saloon's bar, and the sleeping-car attendant at the end of your corridor.
        b.Person("saloon.barfly", Inside(Saloon), At(Saloon, 16.4f, -0.42f), North, "traveller", FigureRole.Civilian, follows: false);
        b.Person("attendant", Inside(SleeperTwo), At(SleeperTwo, 19f, -0.82f), West, "clerk", FigureRole.Civilian, follows: false);
    }

    /// <summary>
    /// Where on a bunk someone asleep is laid, across the train, and the way they face. Someone lying
    /// down lies behind where their feet were, so facing the corridor puts the head to the window and
    /// the whole of them on the bunk. Facing the window, as they did, the head and shoulders lay through
    /// the corridor wall (Gavin, 24 Dec 2026: "sleeping ones heads stick out into corridor walls").
    /// </summary>
    private const float SleeperLiesZ = 0.42f, SleeperYaw = North;

    /// <summary>The rooms, and the families of rooms by the start of their ids, where a passenger would be out of place.</summary>
    private static readonly string[] NotForPassengers =
    [
        $"car.{Troop}", $"car.{Van}", $"car.{Mail}", $"car.{Baggage}", $"car.{Tender}", $"car.{Flat}", "car.0", "roof", "plank", "foot", Trackside,
    ];

    /// <summary>Every room of one carriage, by its number: where something about it is noticed.</summary>
    private static string[] CarRooms(LevelBuilder b, int carriage) =>
        [.. b.RoomIds.Where(id => id == $"car.{carriage}" || id.StartsWith($"car.{carriage}.", StringComparison.Ordinal))];

    private static void BuildMission(LevelBuilder b) => b.Mission = new MissionDef("Train")
    {
        Place = "The night express, westbound",
        When = "0320 hours. Snow on the line",
        Briefing =
        [
            "You are carrying the dossier west on the night express. She was stopped at the last halt, and soldiers came aboard at both ends with a coach of their own coupled on behind. They are not searching the train. They are asking for you, by your berth.",
            "Keep the dossier, be rid of their coach, stop her where you choose and be gone before they know which field you are in. The passengers are not yours to spend.",
        ],
        Notes =
        [
            new DossierNote("ellery", "I am told the line was to have been clear. I shall find out why it was not. Do not let that folder out of your coat for anyone, Sparrow, in any uniform. E."),
            new DossierNote("hask", "Somebody gave them your berth, and I should like to know who. Gun away and you are a passenger like the rest, as far forward as the diners. The men searching look hardest at anyone on his feet. Further forward, or outside, you are nobody's passenger. H."),
            new DossierNote("marsh", "The Chief had me type your travel plans twice. One for the file. She does like a spare. If a paper aboard says who had the other, I should like to read it. Wrap up warm."),
            new DossierNote("quill", "The Travelling Kettle: take it in hand like a pistol and pull the trigger, and the carriage fills with steam. Refill at any tap. Do not make tea in it. Pemberton made tea in it."),
        ],
        Cues =
        [
            new RadioCueDef("Three ways along: the corridor, the roofs, the footboard") { Rooms = CarRooms(b, SleeperThree), NotBefore = 3f, Seen = true },
            new RadioCueDef("A free seat or a shut berth door, and a searcher walks by") { Rooms = CarRooms(b, SleeperTwo), Seen = true },
            new RadioCueDef("The coupling release is by this coach's rear door") { Rooms = CarRooms(b, DayTwo), Seen = true },
            new RadioCueDef("The guard's van goes with the rear: fetch from it first") { Rooms = CarRooms(b, DayTwo), Seen = true },
            new RadioCueDef("The steward keeps the mail van's key at his counter") { Rooms = CarRooms(b, Dining), Seen = true },
            new RadioCueDef("Signal gantries over the line: get down for them") { Rooms = [.. b.RoomIds.Where(id => id.StartsWith("roof.", StringComparison.Ordinal))], Seen = true },
        ],
        Loadout = [new LoadoutItem("halden_s"), new LoadoutItem("knife"), new LoadoutItem("kettle")],

        // You are a passenger with a ticket, until they know your face. No passenger has business in
        // the vans, the troop coach, the engine, on the wagons, or outside.
        PassengerCover = true,
        CrowdCover = true,
        Restricted = [.. b.RoomIds.Where(id => NotForPassengers.Any(prefix => id == prefix || id.StartsWith(prefix + ".", StringComparison.Ordinal)))],
        Kit = [ItemKind.Kettle],

        // A first guess: nobody has played it to the end.
        TargetSeconds = 360f,
        Objectives =
        [
            new ObjectiveDef("dossier", ObjectiveKind.Collect, "Keep the dossier") { Targets = ["train.dossier"] },
            new ObjectiveDef("uncouple", ObjectiveKind.Use, "Uncouple the rear") { Targets = [Coupling], Radio = "That's their coach gone. Now come forward." },

            // Both papers: the list alone says they had your berth; the telegram says who sent it. The
            // telegram is behind the release, so it has to be fetched before the rear is dropped.
            new ObjectiveDef("route", ObjectiveKind.Collect, "Find who sold your route: the officers' list and the guard's telegram") { Targets = [PassengerList, Telegram], From = "secret" },
            // Until the rear is dropped the troop coach is still on the train: let one of them see you
            // for what you are and the whole coach is roused. A man alone on a roof can tell nobody
            // until he gets down (Gavin, 24 Dec 2026). A first guess, not played.
            new ObjectiveDef(Unmade, ObjectiveKind.Avoid, "Don't be made inside the train before the rear is dropped")
            {
                Rule = AvoidRule.Made, Until = "uncouple", From = "secret",
                ExceptRooms = [.. b.RoomIds.Where(id => id.StartsWith("roof.", StringComparison.Ordinal) || id.StartsWith("plank.", StringComparison.Ordinal))],
            },
            new ObjectiveDef("passengers", ObjectiveKind.Avoid, "Minimise civilian casualties") { Rule = AvoidRule.CivilianDeaths, Allowed = [5, 3, 0] },
            new ObjectiveDef("brake", ObjectiveKind.Use, "Stop the train") { Targets = [Brake], Radio = "She's stopping. The side door, the moment you are done aboard." },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Get off and away") { Targets = [Trackside] },
        ],
    };
}
