using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is there: the trainer and the class, the guards who keep the place, and the squads who have somewhere to be. Every number is a first guess.
public static partial class Command
{
    /// <summary>Who is lecturing.</summary>
    public const string Trainer = "trainer";

    /// <summary>The waves, in the order they are met. Each comes from a place out of sight.</summary>
    public const int FromPassage = 4, FromSchool = 5, FromLockers = 6, FromOffices = 7, FromBreakout = 8, FromReady = 9, FromRacks = 10, FromReadyAgain = 11, FromSecurity = 12, InLobby = 13;

    private const string RecruitClothes = "recruit", TrainerClothes = "contractor_chief", GuardClothes = "shadow", HeavyClothes = "shadow_elite", HelmetClothes = "helmet_guard";

    /// <summary>Green: they shoot, and not well. Some have had enough once so many of the rest are down.</summary>
    private static readonly GuardDef Recruit = new() { Gun = "wren9", Aim = 0.4f };

    /// <summary>How long it takes the class to believe that somebody has come out of the air vent, in seconds.</summary>
    private const float Startled = 1.8f;

    private static readonly GuardDef Guard = new() { Gun = "krieg", NeverYields = true };

    /// <summary>What a man at a post is.</summary>
    private enum Kind
    {
        Recruit,
        Guard,
        Helmet,
    }

    /// <summary>Those who are there from the start, past the hall: the easiest clearance each is there at, and where he faces.</summary>
    private static readonly (string Id, string Room, float X, float Z, float Yaw, Kind Kind, string From)[] Posts =
    [
        ("briefing.1", Briefing, 21.6f, -53.4f, 60f, Kind.Recruit, "agent"), ("briefing.2", Briefing, 12f, -48f, FaceNorth, Kind.Recruit, "agent"), ("briefing.3", Briefing, 12f, -55f, FaceWest, Kind.Guard, FromSecret),
        ("classroom.1", Classroom, 36.2f, -33.2f, -115f, Kind.Recruit, "agent"), ("classroom.2", Classroom, 39.4f, -27.8f, FaceEast, Kind.Recruit, "agent"), ("classroom.3", Classroom, 42.3f, -30f, FaceSouth, Kind.Guard, FromCovert),
        ("offices.1", Offices, 36f, -82.6f, FaceSouth, Kind.Guard, "agent"), ("offices.2", Offices, 47.2f, -64.4f, FaceNorth, Kind.Guard, "agent"), ("offices.3", Offices, 54.4f, -76.4f, FaceWest, Kind.Helmet, "agent"), ("offices.4", Offices, 42.6f, -75f, FaceEast, Kind.Guard, FromSecret), ("offices.5", Offices, 51.6f, -82.6f, FaceSouth, Kind.Guard, FromCovert),
        ("racks.1", Racks, 60f, -31f, FaceEast, Kind.Helmet, "agent"), ("racks.2", Racks, 71.6f, -30f, FaceSouth, Kind.Guard, "agent"), ("racks.3", Racks, 48.4f, -30f, FaceSouth, Kind.Guard, FromSecret),
        ("core.1", Core, 64f, -9f, FaceWest, Kind.Guard, "agent"), ("core.2", Core, 54f, -9f, FaceWest, Kind.Guard, FromCovert),
    ];

    /// <summary>Those who come: each lot's wave, where from, and how many there are at each clearance, easiest first. The last of those there on Agent has a helmet.</summary>
    private static readonly (int Wave, string Id, string Room, (float X, float Z)[] From, int[] Counts)[] Lots =
    [
        (FromPassage, "passage", Passage, [(-8.3f, -13f), (-9.2f, -14.6f), (-7.4f, -16.4f)], [2, 2, 3]),
        // Out of a room with its door shut: by the time they come the player may be in the corridor.
        (FromSchool, "school", Classroom, [(41.6f, -25f), (40.2f, -35f), (42f, -33.4f)], [2, 2, 3]),
        (FromLockers, "lockers", Lockers, [(41f, -38f), (41.6f, -46.6f), (33f, -38f)], [2, 3, 3]),
        (FromOffices, "desks", Offices, [(25f, -81.6f), (27f, -82.6f), (29f, -80.6f)], [2, 2, 3]),
        (FromBreakout, "breakout", Breakout, [(39f, -92.4f), (41f, -92.8f), (36f, -92f), (40f, -91.4f)], [2, 3, 4]),
        (FromReady, "ready", Ready, [(71f, -9.4f), (72.4f, -10.6f), (69.6f, -11.4f)], [2, 3, 3]),
        (FromRacks, "racks.back", Racks, [(48.4f, -40.6f), (72f, -40.6f), (72f, -21.6f)], [2, 2, 3]),
        (FromReadyAgain, "ready.last", Ready, [(70.4f, -9.6f), (72f, -11f), (70f, -13.4f)], [2, 2, 3]),
        (FromSecurity, "security", Security, [(33.6f, -21.6f), (35f, -22.4f), (40.6f, -19.4f)], [2, 3, 3]),
        (InLobby, "lobby", Lobby, [(19f, -10f), (23f, 0.4f), (35.4f, 0.6f), (28.4f, -6.6f), (18f, -1.6f)], [3, 4, 5]),
    ];

    /// <summary>How many squads' men form up below the gallery, and how many to a rank.</summary>
    public const int SquadMen = 12, AbreastInSquads = 4;

    /// <summary>The ids of the squads' men.</summary>
    public static IReadOnlyList<string> Squads { get; } = [.. Enumerable.Range(1, SquadMen).Select(i => $"squad.{i}")];

    /// <summary>The ids of the class, trainer and all.</summary>
    public static IReadOnlyList<string> Class { get; } = [Trainer, .. Enumerable.Range(1, Places.Length).Select(i => $"recruit.{i}")];

    /// <summary>Where the class stands, with its back to the way the player comes, and after how many down each gives up; 0 for never.</summary>
    private static (float X, float Z, int Yields, string From)[] Places =>
    [
        (2.6f, -30.6f, 0, "agent"), (2.6f, -28.6f, 3, "agent"), (2.6f, -26.6f, 0, "agent"), (4.8f, -30.6f, 4, "agent"), (4.8f, -28.6f, 0, "agent"), (4.8f, -26.6f, 4, "agent"), (7f, -29.6f, 0, "agent"), (7f, -27.6f, 5, "agent"), (9.2f, -30f, 0, FromSecret), (9.2f, -27f, 0, FromCovert),
    ];

    private static void BuildPeople(LevelBuilder b)
    {
        b.Guard(Trainer, Training, new Vector3(-2.2f, 0f, -28.8f), FaceEast, Guard with { StartledSeconds = Startled }, TrainerClothes);
        for (int i = 0; i < Places.Length; i++)
        {
            (float x, float z, int yields, string from) = Places[i];
            b.Guard($"recruit.{i + 1}", Training, new Vector3(x, 0f, z), FaceWest, Recruit with { YieldsAfter = yields, From = from, StartledSeconds = Startled }, RecruitClothes);
        }

        // Under the vents: two eating, one counting rifles, two asleep after the night.
        b.Guard("canteen.1", Canteen, new Vector3(-6.8f, 0.45f, -9.07f), FaceSouth, Recruit with { Seated = true }, RecruitClothes);
        b.Guard("canteen.2", Canteen, new Vector3(-8.6f, 0.45f, -4.87f), FaceSouth, Recruit with { Seated = true }, RecruitClothes);
        b.Guard("armoury.1", Armoury, new Vector3(10.1f, 0f, -9f), FaceEast, Guard, GuardClothes);
        b.Guard("bunks.1", Bunks, new Vector3(8.2f, 0.5f, -13.1f), FaceSouth, Recruit with { Asleep = true }, RecruitClothes);
        b.Guard("bunks.2", Bunks, new Vector3(13.4f, 0.5f, -13.1f), FaceSouth, Recruit with { Asleep = true }, RecruitClothes);

        foreach ((string id, string room, float x, float z, float yaw, Kind kind, string from) in Posts)
        {
            b.Guard(id, room, new Vector3(x, 0f, z), yaw, (kind == Kind.Recruit ? Recruit with { YieldsAfter = 1 } : Guard) with { From = from }, kind switch { Kind.Recruit => RecruitClothes, Kind.Helmet => HelmetClothes, _ => GuardClothes });
        }

        string[] clearances = ["agent", FromSecret, FromCovert];
        foreach ((int wave, string id, string room, (float X, float Z)[] from, int[] counts) in Lots)
        {
            for (int i = 0; i < counts[^1]; i++)
            {
                bool heavy = i >= counts[1];
                string outfit = heavy ? HeavyClothes : i == counts[0] - 1 ? HelmetClothes : GuardClothes;
                b.Guard($"{id}.{i + 1}", room, new Vector3(from[i].X, 0f, from[i].Z), FaceSouth, Guard with { Wave = wave, Hidden = true, From = clearances[Array.FindIndex(counts, count => i < count)], Health = heavy ? 1.3f : 1f }, outfit);
            }
        }

        // The squads, in ranks, facing the door they will leave by. They have their orders, and mind nothing else.
        for (int i = 0; i < SquadMen; i++)
        {
            b.Guard(Squads[i], Muster, new Vector3(66.5f + i % AbreastInSquads * 1.9f, MusterY, -71f + i / AbreastInSquads * 2.1f), FaceSouth, Guard with { Dummy = true }, HelmetClothes);
        }

        b.Pad("squads.leave", Muster, new Vector3(71f, MusterY, -46.9f), FaceSouth);
    }

    private static PartyDef[] Parties =>
    [
        new PartyDef(FromPassage) { After = Dropped, AfterSeconds = 32f, Call = "MORE, FROM THE WEST SIDE" },
        new PartyDef(FromSchool) { After = Dropped, AfterSeconds = 56f, Call = "MORE, FROM THE SCHOOL" },
        new PartyDef(FromLockers) { Box = [26.3f, -42f, 30.3f, -30f] },
        new PartyDef(FromOffices) { Box = [26.3f, -56f, 30.3f, -46f] },

        // Before the nearer of the two ways into that room, and not between them: whoever had been through it met them coming out of it behind.
        new PartyDef(FromBreakout) { Box = [31f, -84f, 56f, -62.3f] },

        // The mainframe's alarm is its own, and it is the only one left.
        new PartyDef(FromReady) { After = Begun, AfterSeconds = 4f, Alarm = true, Call = "THEY KNOW" },
        new PartyDef(FromRacks) { After = Begun, AfterSeconds = 18f },
        new PartyDef(FromReadyAgain) { After = Begun, AfterSeconds = 32f, Call = "MORE OF THEM" },
        new PartyDef(FromSecurity) { After = Copied, AfterSeconds = 2f },
        new PartyDef(InLobby) { Box = [30.3f, -17.7f, 46f, -13.7f], BoxAfter = Copied },
    ];
}
