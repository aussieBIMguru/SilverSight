using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is in the airport: security and customs, who are staff and never fight; three couriers; people waiting to go somewhere;
// the men who load the bags; and the Meridian's own, in the same yellow as anybody who works on the field.
public static partial class Airport
{
    /// <summary>The three couriers, in the order they are come for. The last of them runs.</summary>
    public static IReadOnlyList<string> Couriers { get; } = ["courier.one", "courier.two", "courier.three"];

    /// <summary>The three marked bags in baggage.</summary>
    public static IReadOnlyList<string> Bags { get; } = ["bag.1", "bag.2", "bag.3"];

    /// <summary>
    /// Who the first two may be, a different one each time (Gavin, 29 Dec 2026): men for the first, who is called sir, and women for
    /// the second. All of them stand about in the public rooms past customs, with their faces to the room.
    /// </summary>
    private static readonly string[] FirstAmong = [Couriers[0], "hall.board.1", "hall.phone", "books.reads", "north.stands", "south.stands"],
        SecondAmong = [Couriers[1], "hats.looks", "hall.board.2", "hall.window", "north.other", "south.other"];

    /// <summary>Who the third may be. None of them is there until the first two are known.</summary>
    private static readonly string[] ThirdAmong = [Couriers[2], "late.2", "late.3", "late.4"];

    /// <summary>Who takes the tray, and who says goodbye.</summary>
    public const string TrayOfficer = "customs.tray", Greeter = "customs.desk";

    /// <summary>The waves: those who break cover, by where.</summary>
    private const int CanteenParty = SiegeDef.FirstWave, BagsParty = CanteenParty + 1, FarBagsParty = CanteenParty + 2, BayParty = CanteenParty + 3, ApronParty = CanteenParty + 4, FarBagsLater = CanteenParty + 5;

    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    private const string FromSecret = "secret", FromCovert = "covert", SecurityOutfit = "airport_security", CustomsOutfit = "customs_officer", Handler = "baggage_handler", InYellow = "ground_agent";

    /// <summary>Everybody whose job puts metal on them: what the radar cannot tell from a courier.</summary>
    private static readonly string[] SecurityStaff = ["security.1", "security.2", "customs.3", "customs.4", "security.5", "security.6", "security.7", "security.8", "security.9"];

    private static string Pad(LevelBuilder b, string id, string room, float x, float z, float yaw)
    {
        b.Pad(id, room, new Vector3(x, b.RoomOf(room)?.FloorY ?? 0f, z), yaw);
        return id;
    }

    private static void Stands(LevelBuilder b, string id, string room, float x, float z, float yaw, string outfit) =>
        b.Person(id, room, new Vector3(x, b.RoomOf(room)?.FloorY ?? 0f, z), yaw, outfit, FigureRole.Civilian, follows: false);

    private static void Sits(LevelBuilder b, string id, string room, float x, float z, float yaw, string outfit) =>
        b.Seated(id, room, new Vector3(x, b.RoomOf(room)?.FloorY ?? 0f, z), yaw, outfit);

    private static void Strolls(LevelBuilder b, string id, string room, string outfit, params (float X, float Z, float Yaw)[] round)
    {
        List<string> pads = [];
        for (int i = 0; i < round.Length; i++)
        {
            pads.Add(Pad(b, $"{id}.{i}", room, round[i].X, round[i].Z, round[i].Yaw));
        }

        b.Stroller(id, room, new Vector3(round[0].X, 0f, round[0].Z), round[0].Yaw, outfit, [.. pads]);
    }

    /// <summary>One of theirs, stood about like anybody else until his party is told to break cover; 0 for one who has done with pretending.</summary>
    private static void Agent(LevelBuilder b, string id, string room, float x, float z, float yaw, int wave = 0, string from = "agent", GuardKind kind = GuardKind.Soldier) =>
        b.Guard(id, room, new Vector3(x, b.RoomOf(room)?.FloorY ?? 0f, z), yaw, new GuardDef(kind, Wave: wave) { From = from }, InYellow);

    private static void BuildPeople(LevelBuilder b)
    {
        // A person's voice goes by their place in this list: everybody who speaks is named before anybody who does not.
        Stands(b, TrayOfficer, CustomsNear, 38.2f, 29.8f, FaceNorth, CustomsOutfit);
        Stands(b, Greeter, CustomsFar, 48f, 29.4f, FaceWest, "customs_woman");
        Stands(b, "security.1", HallWest, 62f, 19f, FaceEast, SecurityOutfit);
        Stands(b, "security.2", HallWest, 63.3f, 19f, FaceWest, SecurityOutfit);
        Stands(b, "customs.3", HallWest, 52.6f, 31f, FaceEast, CustomsOutfit);
        Stands(b, "customs.4", HallWest, 52.6f, 32.6f, FaceEast, CustomsOutfit);
        Stands(b, "security.5", HallEast, 86f, 29f, FaceSouth, SecurityOutfit);
        Stands(b, "security.6", HallEast, 87.4f, 29f, FaceSouth, SecurityOutfit);
        Stands(b, "security.7", CheckIn, 27.6f, 22.6f, FaceWest, SecurityOutfit);
        Stands(b, "security.8", CustomsFar, 42.6f, 22.6f, FaceWest, SecurityOutfit);
        Stands(b, "security.9", LoungeSouth, 102f, 41f, FaceNorth, SecurityOutfit);
        // Turned to the room, as a face is what is scanned: with their backs to it there was one square metre to do it from.
        Stands(b, Couriers[0], LoungeNorth, 112f, 11f, FaceSouth, "traveller");
        Stands(b, Couriers[1], ShopHats, 72.6f, 49.2f, FaceNorth, "commuter_berry");
        Stands(b, Couriers[2], HallEast, 97f, 40.4f, FaceWest, "commuter_mac");
        Stands(b, ThirdAmong[1], HallEast, 86.4f, 35.6f, FaceWest, "guest_dark");
        Stands(b, ThirdAmong[2], LoungeSouth, 104f, 33.6f, FaceWest, "commuter_rust");
        Stands(b, ThirdAmong[3], HallWest, 60f, 41.4f, FaceNorth, "traveller");
        BuildCrowd(b);

        // Those who run go out the way they came in, and the men downstairs go where the lorries do.
        Pad(b, "out.road", Forecourt, 15f, 44f, FaceSouth);
        Pad(b, "out.sorting", Sorting, 144f, 75f, FaceNorth);
        Pad(b, "out.hold", Hold, 166f, 28.4f, FaceSouth);
        Pad(b, "taken.away", CustomsOffice, 45.5f, 40f, FaceNorth);

        Pad(b, "run.lobby", Lobby, 96.6f, 48f, FaceEast);
        Pad(b, "run.canteen", Canteen, 109.6f, 57f, FaceEast);
        Pad(b, "run.lost", LostProperty, 123f, 52f, FaceNorth);
        Pad(b, "run.back", BackEast, 128.4f, 48f, FaceEast);
        Pad(b, "run.bags", BagsWest, 157.6f, 49.4f, FaceEast);
        Pad(b, "run.far", BagsEast, 181.6f, 50f, FaceEast);
        Pad(b, "run.bay", Loading, 201f, 50f, FaceEast);
        Pad(b, "run.apron", Apron, 226f, 66f, FaceSouth);

        BuildHandlers(b);
        BuildAgents(b);
    }

    private static void BuildCrowd(LevelBuilder b)
    {
        // At the desks: five who work there, and those waiting to be told that there is a delay.
        for (int i = 0; i < 5; i++)
        {
            Stands(b, $"desk.{i + 1}", CheckIn, 4.1f + i * 4.6f, 15.5f, FaceSouth, i % 2 == 0 ? "desk_woman" : "desk_man");
        }

        Stands(b, "queue.1", CheckIn, 4.1f, 18.9f, FaceNorth, "commuter_sky");
        Stands(b, "queue.2", CheckIn, 13.3f, 18.9f, FaceNorth, "traveller");
        Stands(b, "queue.3", CheckIn, 13.5f, 20.3f, FaceNorth, "traveller_woman");
        Stands(b, "queue.4", CheckIn, 22.5f, 18.9f, FaceNorth, "commuter_rust");
        Strolls(b, "checkin.stroll", CheckIn, "commuter_mac", (19f, 32f, FaceNorth), (26f, 27.4f, FaceEast), (11f, 34f, FaceWest));
        Sits(b, "checkin.sit", CheckIn, 1f, 28f, FaceEast, "traveller_woman");
        Stands(b, "customs.queue", CustomsNear, 34f, 21.4f, FaceEast, "commuter_berry");
        Stands(b, "customs.next", CustomsFar, 46.8f, 20.6f, FaceNorth, "traveller");

        // Departures. Nobody here has slept.
        Sits(b, "wait.1", HallWest, 55f, 13f, FaceNorth, "traveller");
        Sits(b, "wait.2", HallWest, 58.4f, 13f, FaceNorth, "traveller_woman");
        Sits(b, "wait.3", HallWest, 68f, 14f, FaceSouth, "guest");
        Sits(b, "wait.4", HallEast, 79f, 13f, FaceNorth, "traveller_woman");
        Sits(b, "wait.5", HallEast, 82f, 14f, FaceSouth, "traveller");
        Sits(b, "wait.6", HallEast, 91f, 13f, FaceNorth, "guest_dark");
        Stands(b, "hall.board.1", HallWest, 71.8f, 29.6f, FaceNorth, "commuter_rust");
        Stands(b, "hall.board.2", HallEast, 76.6f, 29.8f, FaceNorth, "commuter_sky");
        Stands(b, "hall.info", HallWest, 62f, 30f, FaceNorth, "desk_woman");
        Stands(b, "hall.asks", HallWest, 62.4f, 27.4f, FaceSouth, "commuter_mac");
        Stands(b, "hall.window", HallEast, 86.8f, 9.4f, FaceSouth, "commuter_berry");
        Stands(b, "hall.phone", HallEast, 91.8f, 42.6f, FaceWest, "guest");
        Strolls(b, "hall.stroll.1", HallWest, "guest_dark", (54.6f, 39f, FaceEast), (72.6f, 39.6f, FaceNorth), (66f, 24f, FaceWest));
        Strolls(b, "hall.stroll.2", HallEast, "traveller_woman", (79f, 38f, FaceSouth), (96f, 24f, FaceEast), (84f, 18.6f, FaceNorth));
        Strolls(b, "hall.cleaner", HallEast, "cleaner", (89f, 22f, FaceWest), (77.6f, 21f, FaceWest), (95f, 33f, FaceSouth));

        Stands(b, "books.clerk", ShopBooks, 54f, 51.6f, FaceNorth, "desk_man");
        Stands(b, "books.reads", ShopBooks, 60.6f, 48.8f, FaceEast, "commuter_mac");
        Stands(b, "hats.clerk", ShopHats, 66f, 51.6f, FaceNorth, "desk_woman");
        Stands(b, "hats.looks", ShopHats, 71.2f, 46.4f, FaceSouth, "commuter_sky");
        Stands(b, "cafe.clerk", Cafe, 82f, 51.8f, FaceNorth, "waiter");
        Sits(b, "cafe.1", Cafe, 78.4f, 46.55f, FaceSouth, "traveller");
        Sits(b, "cafe.2", Cafe, 78.4f, 48.45f, FaceNorth, "traveller_woman");
        Sits(b, "cafe.3", Cafe, 86.4f, 46.55f, FaceSouth, "guest");

        Sits(b, "north.1", LoungeNorth, 105f, 14f, FaceNorth, "traveller_woman");
        Sits(b, "north.2", LoungeNorth, 109.4f, 14f, FaceNorth, "guest");
        Sits(b, "north.3", LoungeNorth, 107f, 19.6f, FaceNorth, "traveller");
        Stands(b, "north.stands", LoungeNorth, 103.6f, 22.6f, FaceNorth, "commuter_rust");
        Stands(b, "north.other", LoungeNorth, 104.2f, 10.4f, FaceEast, "commuter_sky");
        Sits(b, "south.1", LoungeSouth, 106f, 31f, FaceNorth, "guest_dark");
        Sits(b, "south.2", LoungeSouth, 110.6f, 31f, FaceNorth, "traveller_woman");
        Sits(b, "south.3", LoungeSouth, 104.8f, 36.6f, FaceNorth, "traveller");
        Stands(b, "south.stands", LoungeSouth, 113.4f, 40f, FaceWest, "commuter_mac");
        Stands(b, "south.other", LoungeSouth, 108f, 40.6f, FaceNorth, "commuter_berry");
    }

    /// <summary>The men who load the bags: some with their hands up already, as he came through with a gun before you, and some who will run.</summary>
    private static void BuildHandlers(LevelBuilder b)
    {
        void HandsUp(string id, string room, float x, float z, float yaw) =>
            b.Surrendered(id, room, new Vector3(x, b.RoomOf(room)?.FloorY ?? 0f, z), yaw, Handler);
        HandsUp("handler.1", BagsWest, 139f, 58f, FaceNorth);
        HandsUp("handler.2", BagsWest, 154.4f, 38.4f, FaceSouth);
        HandsUp("handler.3", BagsEast, 180f, 63f, FaceNorth);
        HandsUp("handler.4", Loading, 187f, 60f, FaceNorth);

        // In the lobby, which nobody fights in: one behind the counter in the canteen was in the line of every shot there.
        HandsUp("lobby.porter", Lobby, 92.8f, 51.4f, FaceNorth);
        Stands(b, "handler.5", BagsWest, 144f, 49.6f, FaceWest, Handler);
        Stands(b, "handler.6", BagsWest, 151.4f, 57.6f, FaceNorth, Handler);
        Stands(b, "handler.7", BagsEast, 166.4f, 48.8f, FaceWest, Handler);
        Stands(b, "handler.8", BagsEast, 172.6f, 59f, FaceNorth, Handler);
    }

    private static void BuildAgents(LevelBuilder b)
    {
        // Behind the terminal.
        Agent(b, "canteen.1", Canteen, 107.4f, 54.6f, FaceWest, CanteenParty);
        Agent(b, "canteen.2", Canteen, 103f, 59.6f, FaceNorth, CanteenParty, FromSecret);
        Agent(b, "lost.1", LostProperty, 116.4f, 58.6f, FaceWest);
        Agent(b, "back.1", BackEast, 126.6f, 47.2f, FaceWest);
        Agent(b, "office.1", Office, 120f, 40f, FaceSouth, from: FromSecret);

        // Baggage: they are the ones who aren't frightened.
        Agent(b, "bags.1", BagsWest, 150f, 46.2f, FaceWest, BagsParty);
        Agent(b, "bags.2", BagsWest, 146.4f, 60.6f, FaceNorth, BagsParty);
        Agent(b, "bags.3", BagsWest, 156.6f, 42.8f, FaceWest, BagsParty, FromSecret);
        Agent(b, "bags.4", BagsWest, 155f, 63f, FaceWest, BagsParty, FromCovert);
        Agent(b, "sorting.1", Sorting, 153f, 73f, FaceNorth);
        Agent(b, "far.1", BagsEast, 170.6f, 44.6f, FaceWest, FarBagsParty);
        Agent(b, "far.2", BagsEast, 176f, 56.6f, FaceWest, FarBagsParty);
        Agent(b, "far.3", BagsEast, 180f, 39.4f, FaceWest, FarBagsLater);
        Agent(b, "far.4", BagsEast, 180.6f, 58.6f, FaceNorth, FarBagsLater, FromCovert);
        Agent(b, "hold.1", Hold, 173.6f, 29f, FaceSouth, from: FromSecret);

        // The bay, and the last of them on the field, who are there to see that nobody follows him.
        Agent(b, "bay.1", Loading, 194f, 42.6f, FaceWest, BayParty);
        Agent(b, "bay.2", Loading, 199f, 57f, FaceWest, BayParty);
        Agent(b, "bay.3", Loading, 191.6f, 56.4f, FaceWest, BayParty, FromCovert);
        Agent(b, "apron.1", Apron, 215f, 40f, FaceWest, ApronParty);
        Agent(b, "apron.2", Apron, 233f, 58f, FaceWest, ApronParty);
        Agent(b, "apron.3", Apron, 213f, 66f, FaceNorth, ApronParty, FromSecret);
        Agent(b, "apron.4", Apron, 240f, 48f, FaceWest, ApronParty, FromCovert);
    }
}
