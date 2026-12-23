using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is in the streets, and what you are there to do. Nobody is against you until the shot. Then the
// police come out in three lots, from different sides, and walk the streets looking for whoever was
// standing over the body: they do not know where you are (Gavin, 24 Dec 2026: "ideally they search for
// you vs know where you are so you get chances to evade/knock out"). One man who is not police has been
// outside number 14 all along.
public static partial class Vienna
{
    private const float West = 90f, East = -90f, North = 0f, South = 180f;

    /// <summary>The ids of the contact, and of the man across the water.</summary>
    public const string Contact = "contact", Stranger = "stranger";

    /// <summary>The waves the police are held in until the shot. One and two are left for an alarm, which this level has no way to raise.</summary>
    public const int FirstCall = 3, SecondCall = 4, ThirdCall = 5;

    private static void BuildPeople(LevelBuilder b, Yard yard, List<string> trouble)
    {
        string Post(string id, float x, float z, float yaw)
        {
            string room = yard.At(x, z);
            if (room.Length == 0)
            {
                trouble.Add($"Post '{id}' at ({x}, {z}) is not in a street.");
            }

            b.Pad(id, room, new Vector3(x, 0f, z), yaw);
            return id;
        }

        // A policeman is held out of sight until his lot is called, then walks his beat: the first place is where he appears.
        void Police(string id, int call, bool officer, params (float X, float Z, float Yaw)[] beat)
        {
            string[] route = [.. beat.Select((at, i) => Post($"post.{id}.{i + 1}", at.X, at.Z, at.Yaw))];
            b.Guard(id, yard.At(beat[0].X, beat[0].Z), new Vector3(beat[0].X, 0f, beat[0].Z), beat[0].Yaw,
                new GuardDef(officer ? GuardKind.Officer : GuardKind.Soldier, route, Wave: call, Hidden: true), "police");
        }

        // First: two down the arcade street to the body, one out of the alley along the dark quay, one round by the west lane.
        // Each comes out round a corner from the lit streets, not in the middle of one.
        Police("police.1", FirstCall, false, (35f, 51f, East), (42f, 47f, North), (42f, 26f, North), (27f, 17f, West), (58f, 17f, East));
        Police("police.2", FirstCall, false, (34.5f, 54.4f, East), (43.5f, 50f, North), (43.5f, 30f, North), (32f, 16f, West), (10f, 17f, West));
        Police("police.3", FirstCall, false, (97f, 52f, North), (96.5f, 34f, North), (96.5f, 20f, North), (70f, 16f, West), (50f, 17f, West), (96.5f, 44f, South), (120f, 52.4f, East));
        Police("police.4", FirstCall, false, (10f, 51f, East), (40f, 51f, East), (60f, 51f, East), (40f, 51f, West), (3f, 40f, North), (3f, 17f, North));

        // Second: from the east road, along the towpath and the south lane; up from the south into the square.
        Police("police.5", SecondCall, false, (156f, 117f, North), (152f, 58f, North), (152f, 20f, North), (124f, 16f, West), (100f, 16f, West));
        Police("police.6", SecondCall, false, (150f, 117.5f, North), (152f, 100f, North), (152f, 85f, North), (120f, 85f, West), (100f, 85f, West));
        Police("police.7", SecondCall, false, (60.5f, 110f, North), (60.5f, 85f, North), (44f, 70f, North), (60f, 80f, East), (96f, 80f, East), (70f, 57f, West), (100f, 53f, East));
        Police("police.8", SecondCall, false, (121.5f, 108f, North), (121.5f, 92f, North), (134f, 84f, East), (152f, 86f, East));

        // Third: an inspector by the west lane, and one man along the south road.
        Police("police.9", ThirdCall, true, (3f, 100f, North), (3f, 60f, North), (20f, 51f, East), (42f, 52f, East));
        Police("police.10", ThirdCall, false, (92f, 117f, West), (62f, 117f, West), (62f, 92f, North));

        // Outside number 14, from the start: a man in a coat under the lamp, reading a paper he is not reading.
        b.Guard("watcher", yard.At(138f, 85.6f), new Vector3(138f, 0f, 85.6f), West,
            new GuardDef(GuardKind.Officer, [Post("post.watcher.1", 138f, 85.6f, West), Post("post.watcher.2", 147.4f, 86f, North)]), "plainclothes");

        // The contact at the rail, looking at the water; and the man across it.
        b.Person(Contact, yard.At(Meeting.X, Meeting.Z), Meeting, North, "traveller", FigureRole.Civilian, follows: false);
        b.Carried("vienna.key", Contact, ItemKind.Key);
        b.Carried("vienna.note", Contact, ItemKind.Quest);
        b.Person(Stranger, yard.At(27f, 1.6f), new Vector3(27f, 0f, 1.6f), South, "officer_coat", FigureRole.Civilian, follows: false);

        // People out at dusk: on the quay, in the arcade street, in the square, on the east road.
        (string Id, float X, float Z, float Yaw, string Outfit)[] people =
        [
            ("quay.a", 14f, 14.4f, North, "traveller_woman"), ("quay.b", 15.2f, 14.6f, West, "traveller"),
            ("quay.c", 50f, 15f, East, "coat_woman"), ("quay.d", 36f, 20f, South, "traveller"),
            ("arcade.a", 40f, 30f, East, "coat_woman"), ("arcade.b", 44.6f, 40f, West, "traveller"),
            ("square.a", 48f, 61.6f, South, "traveller_woman"), ("square.b", 49.4f, 62f, West, "traveller"),
            ("square.c", 84f, 80f, North, "traveller"), ("square.d", 100f, 68f, West, "coat_woman"),
            ("east.a", 150f, 36f, South, "traveller"), ("east.b", 155f, 78f, North, "traveller_woman"),
        ];
        foreach ((string id, float x, float z, float yaw, string outfit) in people)
        {
            string room = yard.At(x, z);
            if (room.Length == 0)
            {
                trouble.Add($"'{id}' at ({x}, {z}) is not in a street.");
                continue;
            }

            b.Person(id, room, new Vector3(x, 0f, z), yaw, outfit, FigureRole.Civilian, follows: false);
        }
    }

    private static void BuildMission(LevelBuilder b) => b.Mission = new MissionDef("Vienna")
    {
        Place = "The canal quarter",
        When = "Dusk. The lamps are coming on",
        Briefing =
        [
            "You have the dossier. Hask has chosen a man to take it off you: grey suit, bare-headed, at the rail on the canal quay.",
            "Hand it over and walk away. If anything is wrong, the safe house is number 14, across the old town to the south-east.",
            "This is a city, not a camp. The police are doing their job: leave them alive.",
        ],
        Notes =
        [
            new DossierNote("Hask", "My choice of man, and I have told nobody at the office where. H."),
            new DossierNote("Marsh", "Only one person asked Hask where you were meeting. I typed the answer. M."),
            new DossierNote("Quill", "Lamps break. Bushes hide a crouching man. Nobody looks behind a handcart, or up a fire ladder."),
        ],
        Loadout = [new LoadoutItem("halden_s")],

        // A first guess: nobody has played it.
        TargetSeconds = 180f,
        StartHolstered = true,
        Ambush = new AmbushDef(Contact, Stranger)
        {
            TriggerMetres = 3.5f,
            ShooterLeavesSeconds = 4.5f,
            Message = "A SHOT FROM ACROSS THE WATER",
            CalledMessage = "WHISTLES: THE POLICE ARE COMING",
            CallOuts = [new CallOutDef(7f, FirstCall), new CallOutDef(40f, SecondCall), new CallOutDef(80f, ThirdCall)],
        },
        Objectives =
        [
            new ObjectiveDef("meet", ObjectiveKind.Eliminate, "Meet the contact on the quay")
            {
                Targets = [Contact], Radio = "That was meant to be seen. Walk away. They want whoever is standing over that man.",
            },
            new ObjectiveDef("safehouse", ObjectiveKind.Escape, "Reach the safe house: number 14") { Targets = [SafeHouse], After = "meet" },
            new ObjectiveDef("police", ObjectiveKind.Avoid, "Minimise police casualties: five, three or none by clearance") { Rule = AvoidRule.GuardDeaths, Allowed = [5, 3, 0] },
            new ObjectiveDef("civilians", ObjectiveKind.Avoid, "Harm no civilians") { Rule = AvoidRule.HarmCivilian, From = "secret" },
            new ObjectiveDef("key", ObjectiveKind.Collect, "Recover the contact's key") { Targets = ["vienna.key"], From = "secret" },
            new ObjectiveDef("unfollowed", ObjectiveKind.Avoid, "Arrive with nobody following") { Rule = AvoidRule.Followed, From = "covert" },
        ],
    };
}
