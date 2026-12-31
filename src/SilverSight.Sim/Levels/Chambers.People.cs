using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// Who is in the building: hired men in black, the few of the staff who were working late, and the hall. Every
// number of men is a first guess, not yet played.
public static partial class Chambers
{
    /// <summary>The men who come with torches when the lights go, and those who answer an alarm in two waves.</summary>
    public const int TorchParty = 3, AlarmFirst = 1, AlarmSecond = 2;

    /// <summary>The marksmen in the wings, two a side; the second of each is there from Secret Agent up.</summary>
    public static readonly string[] Snipers = ["sniper.w1", "sniper.e1", "sniper.w2", "sniper.e2"];

    /// <summary>The men in the rows; the last two are for the harder clearances.</summary>
    public static readonly string[] RowMen = ["row.1", "row.2", "row.3", "row.4", "row.5", "row.6"];

    /// <summary>The men on the stage beside their leader.</summary>
    public static readonly string[] StageMen = ["stage.1", "stage.2", "stage.3", "stage.4", "stage.5"];

    /// <summary>The hostages in the hall. One of them is not frightened, and nothing says which.</summary>
    public static readonly string[] Hostages = ["hostage.1", "hostage.2", "hostage.3", "hostage.4", "hostage.5", "hostage.6"];

    /// <summary>The staff held in two offices below.</summary>
    public static readonly string[] Staff = ["staff.clerk", "staff.porter", "staff.typist"];

    /// <summary>The camera crew, hired for the evening and sorry they came.</summary>
    public static readonly string[] CameraCrew = ["crew.camera", "crew.sound"];

    private const string Pistol = "crimson8", HiredMan = "contractor", HiredWoman = "contractor_woman", FromSecret = "secret", FromCovert = "covert";

    /// <summary>A man at a place, walking on to others and back if he has any.</summary>
    private static void Man(LevelBuilder b, string id, string room, float y, (float X, float Z) at, float yaw, GuardDef guard, string outfit, params (string Room, float X, float Z, float Yaw)[] round)
    {
        List<string> route = [];
        if (round.Length > 0)
        {
            b.Pad($"{id}.0", room, new Vector3(at.X, y, at.Z), yaw);
            route.Add($"{id}.0");
            for (int i = 0; i < round.Length; i++)
            {
                b.Pad($"{id}.{i + 1}", round[i].Room, new Vector3(round[i].X, y, round[i].Z), round[i].Yaw);
                route.Add($"{id}.{i + 1}");
            }
        }

        b.Guard(id, room, new Vector3(at.X, y, at.Z), yaw, route.Count > 0 ? guard with { Route = [.. route] } : guard, outfit);
    }

    private static void Man(LevelBuilder b, string id, string room, float y, (float X, float Z) at, float yaw, string from = "agent", params (string Room, float X, float Z, float Yaw)[] round) =>
        Man(b, id, room, y, at, yaw, new GuardDef { From = from }, HiredMan, round);

    private static void Waits(LevelBuilder b, int wave, int number, string room, float y, float x, float z, float yaw, bool torch, string from = "agent") =>
        b.Guard($"wave.{wave}.{number}", room, new Vector3(x, y, z), yaw, new GuardDef(Wave: wave, Hidden: true) { From = from, Torch = torch }, HiredMan);

    private static void BuildPeople(LevelBuilder b)
    {
        PeopleOnTheGround(b);
        PeopleBelow(b);
        PeopleAbove(b);
        PeopleInTheHall(b);
    }

    private static void PeopleOnTheGround(LevelBuilder b)
    {
        // Inside, and never in sight of where the player begins: a moment to breathe first (Gavin, 28 Dec 2026).
        Man(b, "yard.1", Dock, GroundY, (-44.4f, 35f), FaceEast, "agent", (Dock, -48.4f, 38f, FaceWest));
        Man(b, "dock.1", Dock, GroundY, (-46f, 29f), FaceSouth, FromSecret);
        Man(b, "kitchen.1", Kitchen, GroundY, (-36f, 39.6f), FaceNorth, "agent", (Kitchen, -39.6f, 28f, FaceSouth));
        Man(b, "west.1", WestPassage, GroundY, (-23f, 36f), FaceNorth, "agent", (WestPassage, -23f, 14f, FaceSouth));
        Man(b, "west.2", WestPassage, GroundY, (-21f, 12f), FaceSouth, FromCovert);
        Man(b, "east.1", EastPassage, GroundY, (23f, 22f), FaceSouth, "agent", (EastPassage, 23f, 38f, FaceNorth));
        Man(b, "foyer.1", Foyer, GroundY, (-8f, 38f), FaceEast, "agent", (Foyer, 10f, 38f, FaceWest));
        Man(b, "foyer.2", Foyer, GroundY, (0f, 41f), FaceNorth, FromSecret);
        for (int i = 0; i < 3; i++)
        {
            Waits(b, AlarmFirst, i + 1, WestPassage, GroundY, -25.6f, 11f + i * 1.4f, FaceSouth, false, i == 2 ? FromSecret : "agent");
            Waits(b, AlarmSecond, i + 1, WestPassage, GroundY, -20.8f, 11f + i * 1.4f, FaceSouth, false, i == 2 ? FromSecret : "agent");
        }
    }

    private static void PeopleBelow(LevelBuilder b)
    {
        Man(b, "below.1", CrossWest, BaseY, (-13f, 28.4f), FaceWest, "agent", (CrossWest, -20f, 28.4f, FaceEast));
        Man(b, "below.2", CrossMiddle, BaseY, (6f, 28.4f), FaceEast, "agent", (CrossMiddle, -7f, 28.4f, FaceEast));
        Man(b, "below.3", CrossEast, BaseY, (13f, 28.4f), FaceEast, "agent", (CrossEast, 24f, 28.4f, FaceWest));
        Man(b, "below.4", South, BaseY, (-10f, 40f), FaceEast, FromSecret, (South, 14f, 40f, FaceWest));
        Man(b, "mess.1", Mess, BaseY, (14f, 35.4f), FaceEast);
        Man(b, "mess.2", Mess, BaseY, (18.6f, 35.6f), FaceWest, FromSecret);
        Man(b, "crisis.1", CrisisRoom, BaseY, (-5f, 13f), FaceNorth);
        Man(b, "crisis.2", CrisisRoom, BaseY, (6f, 20f), FaceNorth, "agent", (CrisisRoom, 6f, 12f, FaceWest));
        Man(b, "crisis.3", CrisisRoom, BaseY, (-7.4f, 22.4f), FaceEast, FromSecret);
        Man(b, "switch.1", SwitchRoom, BaseY, (14f, 12f), FaceSouth, FromCovert);

        // They come up the stair the moment its door lets go, and look where the light went.
        Waits(b, TorchParty, 1, StairFoot, BaseY, 30.6f, 25f, FaceWest, true);
        Waits(b, TorchParty, 2, StairFoot, BaseY, 31.8f, 27f, FaceWest, true);
        Waits(b, TorchParty, 3, StairFoot, BaseY, 32.6f, 25.4f, FaceWest, true, FromSecret);
        Waits(b, TorchParty, 4, CrossWest, BaseY, -26f, 27.2f, FaceEast, true, FromCovert);

        Man(b, "keeper.1", StaffOne, BaseY, (-21f, 20f), FaceWest);
        Man(b, "keeper.2", StaffTwo, BaseY, (-0.6f, 33f), FaceWest);
        Captive(Staff[0], StaffOne, (-24.4f, 20f), FaceEast, "commuter_sky", "keeper.1", "MISS LINDQVIST", "They wanted somebody upstairs, to work the copying machine. We none of us would.");
        Captive(Staff[1], StaffOne, (-24.4f, 22f), FaceEast, "steward", "keeper.1", "MR OKORO", "Go on. I'll bolt it after you.");
        Captive(Staff[2], StaffTwo, (-6f, 33f), FaceEast, "traveller_woman", "keeper.2", "MISS ABARA", "They keep saying it's nearly time for the photographs. What photographs?");

        void Captive(string id, string room, (float X, float Z) at, float yaw, string outfit, string keeper, string name, string says) =>
            b.Held(id, room, new Vector3(at.X, BaseY, at.Z), yaw, outfit, keeper, new HeldDef(name) { Stays = true, Says = says });
    }

    private static void PeopleAbove(LevelBuilder b)
    {
        // They carry pistols up here, so that whoever has to be quiet from now on can stay in rounds.
        Man(b, "lounge.1", DelegatesLounge, UpperY, (31f, 33f), FaceSouth, new GuardDef { Torch = true, Gun = Pistol }, HiredMan, (DelegatesLounge, 39f, 39f, FaceWest));
        Man(b, "lounge.2", DelegatesLounge, UpperY, (39f, 31f), FaceWest, new GuardDef { From = FromSecret, Gun = Pistol }, HiredMan);
        Man(b, "gallery.1", BackGallery, UpperY, (18f, 40f), FaceWest, new GuardDef { Torch = true, Gun = Pistol }, HiredMan, (BackGallery, 7f, 40f, FaceEast));
        Man(b, "gallery.2", BackGallery, UpperY, (-9f, 40f), FaceWest, new GuardDef { Gun = Pistol }, HiredWoman, (BackGallery, -22f, 40f, FaceEast));
        Man(b, "records.1", Records, UpperY, (-5.6f, 47f), FaceNorth, new GuardDef { Gun = Pistol }, HiredMan);
        Man(b, "booth.1", Booth, UpperY, (4.4f, 35.4f), FaceNorth, new GuardDef { Gun = Pistol }, HiredMan);
        (float X, float Z, float Yaw, string Room)[] posts = [(-20f, 24f, FaceEast, WestWing), (20f, 28f, FaceWest, EastWing), (-20f, 18.4f, FaceEast, WestWing), (20f, 20f, FaceWest, EastWing)];
        for (int i = 0; i < Snipers.Length; i++)
        {
            Man(b, Snipers[i], posts[i].Room, UpperY, (posts[i].X, posts[i].Z), posts[i].Yaw, new GuardDef { From = i < 2 ? "agent" : FromSecret, Gun = "longacre" }, HiredMan);
        }
    }

    private static void PeopleInTheHall(LevelBuilder b)
    {
        // In the rows: down the aisles, and along between one row of desks and the next.
        static float BetweenRows(int row) => FirstRow + row * RowPitch + 1.86f;

        // What is made for the noise elsewhere in the building is not their affair.
        Row(0, (0f, 15.4f), FaceSouth, "agent", (0f, 30.6f, FaceNorth));
        Row(1, (-15f, BetweenRows(3)), FaceEast, "agent", (-2f, BetweenRows(3), FaceWest));
        Row(2, (15f, BetweenRows(6)), FaceWest, "agent", (2f, BetweenRows(6), FaceEast));
        Row(3, (17.2f, 28f), FaceNorth, "agent", (17.2f, 18f, FaceSouth));
        Row(4, (-15f, BetweenRows(1)), FaceEast, FromSecret, (15f, BetweenRows(1), FaceWest));
        Row(5, (-7f, 33f), FaceNorth, FromCovert, (7f, 33f, FaceNorth));

        // On the stage. The leader walks up and down before the people kneeling, and talks.
        Man(b, Leader, Stage, StageY, (-3f, 4.6f), FaceSouth, new GuardDef(GuardKind.Officer) { Performs = true, Health = 2f, NeverYields = true }, "long_coat", (Stage, 3f, 4.6f, FaceSouth));
        (float X, float Z, string From)[] stand = [(-7.4f, 3.4f, "agent"), (7.4f, 3.4f, "agent"), (-5f, 1.2f, "agent"), (5f, 1.2f, FromSecret), (9f, 4.4f, FromCovert)];
        for (int i = 0; i < StageMen.Length; i++)
        {
            Man(b, StageMen[i], Stage, StageY, (stand[i].X, stand[i].Z), FaceSouth, new GuardDef { Performs = true, From = stand[i].From, NeverYields = true }, i == 1 ? HiredWoman : HiredMan);
        }

        string[] dressed = ["guest", "evening_dress", "traveller", "meridian", "traveller_woman", "guest_dark"];
        for (int i = 0; i < Hostages.Length; i++)
        {
            // One of them goes with a word (ACT2_STORY, the clue C), and nothing on the screen says which.
            b.Held(Hostages[i], Stage, new Vector3(-5f + i * 2f, StageY, 3.2f), FaceSouth, dressed[i], captor: null, new HeldDef(string.Empty) { AwayMetres = 0f, Says = i == 3 ? "Good evening." : string.Empty });
        }

        b.Person(CameraCrew[0], Hall, new Vector3(Lens.X, GroundY, Lens.Z + 0.75f), FaceNorth, "commuter_rust", FigureRole.Civilian);
        b.Person(CameraCrew[1], Hall, new Vector3(Lens.X - 1.6f, GroundY, Lens.Z + 0.5f), FaceNorth, "commuter_sky", FigureRole.Civilian);

        void Row(int man, (float X, float Z) at, float yaw, string from, (float X, float Z, float Yaw) to) =>
            Man(b, RowMen[man], Hall, GroundY, at, yaw, new GuardDef { From = from, AnswersWithin = 12f }, HiredMan, (Hall, to.X, to.Z, to.Yaw));
    }
}