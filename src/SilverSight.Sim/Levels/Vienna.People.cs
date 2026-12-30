using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The police, the two men the mission is about, and what you are there to do: the drop, the man in the
// church (Vienna.Church.cs), the word at the rail, number 14. Nobody is against you until the shot. Then the police come out of their posts in three lots, from four sides, and walk the
// streets looking for a man in a hurry: they do not know where you are (Gavin, 24 Dec 2026: "ideally
// they search for you vs know where you are so you get chances to evade/knock out"). Walking, with empty
// hands, you are one of the crowd to them unless one comes close; running, crouching in view, a gun
// out, or being in a yard or on a roof, and you are the man they want. One man who is not police has
// been outside number 14 all along.
public static partial class Vienna
{
    private const float West = 90f, East = -90f, North = 0f, South = 180f;

    /// <summary>The ids of the contact, and of the man across the water.</summary>
    public const string Contact = "contact", Stranger = "stranger";

    /// <summary>Where the man across the water fires from, opposite the contact; the door he comes and goes by; and the two ends of his stroll between.</summary>
    public static readonly Vector3 StrangerMark = new(27f, 0f, 6.6f), StrangerDoor = new(7f, 0f, 0.5f);

    private static readonly Vector3 StrollWest = new(24f, 0f, 6.6f), StrollEast = new(35f, 0f, 6.6f);

    /// <summary>The waves the police are held in until the shot. One and two are left for an alarm, which this level has no way to raise.</summary>
    public const int FirstCall = 3, SecondCall = 4, ThirdCall = 5;

    /// <summary>Seconds after the shot that each lot comes out. A runner covers the 150 m to number 14 in under half a minute: they have to be out before that. First guesses.</summary>
    public const float FirstCallSeconds = 3f, SecondCallSeconds = 12f, ThirdCallSeconds = 25f;

    /// <summary>The police posts: a room off the edge of the map on each of four streets, where a lot waits behind a shut door.</summary>
    public static IReadOnlyList<string> PolicePosts { get; } = ["police.post.west", "police.post.south", "police.post.east", "police.post.north"];

    private static void BuildPeople(Site s)
    {
        LevelBuilder b = s.Builder;

        // The posts. Each is a small room beyond the edge of the land with a door onto a street, a lamp
        // inside, and a blue lamp over the door.
        (string Id, float X0, float Z0, float X1, float Z1, float DoorX, float DoorZ, float LampX, float LampZ)[] posts =
        [
            (PolicePosts[0], -4.3f, 49f, -0.3f, 53f, -0.15f, 51f, 0.5f, 51f),
            (PolicePosts[1], 60f, 120.3f, 64f, 124.3f, 62f, 120.15f, 62f, 119.5f),
            (PolicePosts[2], 160.3f, 84f, 164.3f, 88f, 160.15f, 86f, 159.5f, 86f),
            (PolicePosts[3], 160.3f, 30f, 164.3f, 34f, 160.15f, 32f, 159.5f, 32f),
        ];
        foreach ((string id, float x0, float z0, float x1, float z1, float doorX, float doorZ, float lampX, float lampZ) in posts)
        {
            b.Box(id, x0, z0, x1, z1, 0f, Ceiling, Station, room => room with { Ambient = new Vector3(0.1f, 0.1f, 0.12f) });
            s.StreetDoor(id, doorX, doorZ, 1.2f, Wooden);
            b.Lamp(id + ".lamp", id, new Vector3((x0 + x1) / 2f, Ceiling - 0.3f, (z0 + z1) / 2f), new Vector3(0.9f, 0.95f, 1f), 5f);
            b.Prop(id + ".desk", id, new Vector3(x0 + 0.2f, 0f, z0 + 0.2f), new Vector3(x0 + 1.4f, 0.8f, z0 + 0.9f), "joinery", 1f);
            s.Glow(id + ".blue", lampX, 2.6f, lampZ, 4f, new Vector3(0.3f, 0.45f, 1.1f));
        }

        string Pad(string id, float x, float z, float yaw, string? room = null, float y = 0f)
        {
            room ??= s.Yard.At(x, z);
            if (room.Length == 0)
            {
                s.Trouble.Add($"Post '{id}' at ({x}, {z}) is not in a street.");
            }

            b.Pad(id, room, new Vector3(x, y, z), yaw);
            return id;
        }

        // A policeman waits in a post, out of sight, until his lot is called; then he comes out of its door and walks his beat.
        void Police(string id, int call, bool officer, int post, float inX, float inZ, params (float X, float Z, float Yaw)[] beat)
        {
            string[] route = [.. beat.Select((at, i) => Pad($"post.{id}.{i + 1}", at.X, at.Z, at.Yaw))];
            b.Guard(id, PolicePosts[post], new Vector3(inX, 0f, inZ), beat[0].Yaw, new GuardDef(officer ? GuardKind.Officer : GuardKind.Soldier, route, Wave: call, Hidden: true), "police");
        }

        // First, three seconds after the shot: two from the west post for the body and the quay, one up
        // from the south into the square, and two from the east post, who are between a runner and number 14
        // before he can get there.
        Police("police.1", FirstCall, false, 0, -2f, 50.4f, (3f, 51f, East), (40f, 51f, East), (42f, 26f, North), (27f, 17f, West), (58f, 17f, East), (42f, 26f, South));
        Police("police.2", FirstCall, false, 0, -2f, 51.6f, (3f, 48f, North), (3f, 17f, North), (30f, 16f, East), (10f, 17f, West), (3f, 30f, South));
        Police("police.7", FirstCall, false, 1, 61.4f, 122f, (62f, 116f, North), (60.5f, 85f, North), (39f, 84f, West), (39f, 72f, North), (44f, 58f, North), (70f, 57f, East), (100f, 53f, East), (100f, 60f, South), (70f, 57f, West));
        Police("police.5", FirstCall, false, 2, 162f, 85.4f, (156f, 86f, West), (138f, 85f, West), (120f, 85f, West), (100f, 85f, West), (120f, 85f, East));
        Police("police.6", FirstCall, false, 2, 162f, 86.6f, (154f, 84f, North), (152f, 60f, North), (138f, 53f, West), (152f, 60f, East), (152f, 100f, South), (152f, 112f, South));

        // Second, at twelve seconds: two from the north post, one to stand the east end of the towpath and
        // walk it, one round the wedge lane past the foot of the roofs' ladders; one from the west along the
        // lane and up the alley past the first ladder; one along the south road and up beside number 14's block.
        Police("police.3", SecondCall, false, 3, 162f, 31.4f, (156f, 32f, West), (152f, 20f, North), (150f, 16f, West), (124f, 16f, West), (100f, 16f, West), (150f, 16f, East));
        Police("police.8", SecondCall, false, 3, 162f, 32.6f, (156f, 34f, South), (152f, 44f, South), (143f, 52f, West), (120f, 52.4f, West), (143f, 52f, East), (152f, 70f, South));
        Police("police.4", SecondCall, false, 0, -3.2f, 51f, (20f, 51f, East), (60f, 51f, East), (96.5f, 50f, East), (96.5f, 34f, North), (100.6f, 42f, East), (96.5f, 20f, North), (96.5f, 50f, South));
        Police("police.10", SecondCall, false, 1, 62.6f, 122f, (64f, 117f, East), (92f, 117f, East), (121.5f, 108f, North), (121.5f, 92f, North), (116f, 86f, West), (121.5f, 108f, South));

        // Third, at twenty-five seconds: an inspector from the west, into the square.
        Police("police.9", ThirdCall, true, 0, -3.2f, 50.2f, (20f, 51f, East), (42f, 52f, East), (50f, 62f, South), (70f, 57f, East), (44f, 70f, West));

        // And one sent up onto the roof that looks down on number 14, with the second lot: he comes out of its stair head.
        b.Guard("police.roof", Roofs[1], s.RoofStart, 0f, new GuardDef(GuardKind.Soldier, [.. RoofBeat], Wave: SecondCall, Hidden: true), "police");

        // Outside number 14, from the start: a man in a long coat under the lamp, who is not waiting for a tram.
        b.Guard("watcher", s.Yard.At(138f, 85.6f), new Vector3(138f, 0f, 85.6f), West,
            new GuardDef(GuardKind.Officer, [Pad("post.watcher.1", 138f, 85.6f, West), Pad("post.watcher.2", 147.4f, 86f, North)]), "plainclothes");

        // The contact at the rail, looking at the water; and the man across it, stood where he will fire from. He is Corvane, though
        // nobody says so yet, and no civilian: a posed figure the mission walks about, whom nothing frightens. His door is a door
        // to nowhere on the far wall, for him to come out of and be gone by.
        b.Person(Contact, s.Yard.At(Meeting.X, Meeting.Z), Meeting, North, "traveller", FigureRole.Civilian, follows: false);
        b.Carried("vienna.key", Contact, ItemKind.Key);
        b.Carried("vienna.note", Contact, ItemKind.Quest);
        b.Figure(Stranger, s.Yard.At(StrangerMark.X, StrangerMark.Z), StrangerMark, South, "idle", "corvane");
        b.Scenery("stranger.door", s.Yard.At(StrangerDoor.X, StrangerDoor.Z), new Vector3(StrangerDoor.X - 0.6f, 0f, 0f), new Vector3(StrangerDoor.X + 0.6f, 2.2f, 0.06f), "door_panel", 2.2f);
    }

    /// <summary>Said at either locked door to the yards while the drop is still to be found.</summary>
    public const string YardsThisWay = "This door is locked. The gate on the arcade street is open";

    private static void BuildMission(LevelBuilder b) => b.Mission = new MissionDef("Vienna")
    {
        Place = "The canal quarter",
        When = "Dusk. The lamps are coming on",
        Briefing =
        [
            "You have the dossier, and the office does not. Hask has chosen a man of his own to take it from you, here, tonight, and has put nothing about him on paper.",
            "Find his people, learn the word, and make the handover on the quay. This is a city, not a camp: the police are doing their job, and a man who walks is nobody. A man who runs is the one they want.",
        ],
        Notes =
        [
            new DossierNote("ellery", "I should have preferred it brought straight to me, and I have said so. Since it is not to be, hand it over and come home. Only tell me when it is done. I do worry. E."),
            new DossierNote("Hask", "My choice of man, and I have told nobody at the office where. If it goes wrong there is a house of ours in the old town, and you know the number. H."),
            new DossierNote("Marsh", "Only one person asked Hask where you were meeting. I typed the answer. O."),
            new DossierNote("Quill", "Your sidearm, and you will not want it: hands empty, walking, and six paces off any policeman. If one comes at you, be somewhere a man might reasonably stand. Roofs are quiet going up. Coming down the quick way is not survivable. Pemberton has the X-rays."),
        ],
        Cues =
        [
            new RadioCueDef("A doorway nook, or a hedge against a wall, will hide you") { Box = [-1000f, -1000f, 1000f, 1000f], NotBefore = 4f, Seen = true },

            // The drop is behind the one gate that is open; the yards' other two doors want a key nobody has yet, and only said
            // "LOCKED" (Gavin, 31 Dec 2026: "but we need the key to get to the dead drop").
            new RadioCueDef(YardsThisWay) { Box = [93.3f, 27f, 96.5f, 33f], UnlessDone = "drop", Seen = true },
            new RadioCueDef(YardsThisWay) { Box = [82f, 44.3f, 88f, 47.5f], UnlessDone = "drop", Seen = true },
        ],
        Loadout = [new LoadoutItem("halden_s")],

        // First guesses: nobody has played it. The drop, the church and the quay are about two minutes
        // at a walk before the shot, and a careful walk by the lanes about two after it.
        TargetSeconds = 300f,
        PassengerCover = true,
        CoverName = "ONE OF THE CROWD",
        CoverNoRunning = true,
        CoverScrutiny = 2.4f,
        Restricted = [.. Roofs, .. Courtyards],
        Ambush = new AmbushDef(Contact, Stranger)
        {
            TriggerMetres = 3.5f,
            Stroll = new ShooterStrollDef(StrangerDoor, StrollWest, StrollEast) { HatMessage = "HE TIPS HIS HAT. HE KNOWS YOU" },

            // He is nobody to you until the word is said (Gavin, 24 Dec 2026). He answers; then the shot.
            Word = TheWord,
            Reply = HisAnswer,
            TalkPrompt = "GIVE THE WORD",
            TalkMessage = "\"THE FERRY NO LONGER RUNS ON SUNDAYS.\" \"THEN I SHALL WALK.\"",
            NoWordMessage = "HE LOOKS AT THE WATER. YOU HAVE NO WORD FOR HIM YET",
            ShotAfterSeconds = 2.2f,
            Message = "A SHOT FROM ACROSS THE WATER",
            CalledMessage = "WHISTLES: THE POLICE ARE COMING. WALK",
            CallOuts = [new CallOutDef(FirstCallSeconds, FirstCall), new CallOutDef(SecondCallSeconds, SecondCall), new CallOutDef(ThirdCallSeconds, ThirdCall)],
        },
        Objectives =
        [
            new ObjectiveDef("drop", ObjectiveKind.Collect, "Collect the dead drop: the middle yard behind the arcade street, at the well") { Targets = [DeadDrop] },
            new ObjectiveDef("agent", ObjectiveKind.Collect, "The church on the square: sit beside our man and he will give you the word")
            {
                Targets = [TheWord], After = "drop", NeedsAlive = [Agent],
            },
            new ObjectiveDef("meet", ObjectiveKind.Eliminate, "Meet the contact at the rail on the canal quay")
            {
                Targets = [Contact], After = "agent", Radio = "That was meant to be seen. Take what he was carrying, then walk away.",
            },
            new ObjectiveDef("word", ObjectiveKind.Collect, "Give him the word, and hear his answer")
            {
                Targets = [HisAnswer], After = "agent", NeedsAlive = [Contact],
            },
            new ObjectiveDef("safehouse", ObjectiveKind.Escape, "Reach the safe house: number 14") { Targets = [SafeHouse], After = "meet" },
            new ObjectiveDef("police", ObjectiveKind.Avoid, "Minimise police casualties: five, three or none by clearance")
            {
                // The man outside number 14 is somebody's hired watcher, not a policeman.
                Rule = AvoidRule.GuardDeaths, Allowed = [5, 3, 0], Except = ["watcher"],
            },
            new ObjectiveDef("civilians", ObjectiveKind.Avoid, "Harm no civilians") { Rule = AvoidRule.HarmCivilian, From = "secret" },
            new ObjectiveDef("key", ObjectiveKind.Collect, "Recover the contact's key") { Targets = ["vienna.key"], From = "secret" },
            new ObjectiveDef("unfollowed", ObjectiveKind.Avoid, "Arrive with nobody following") { Rule = AvoidRule.Followed, From = "covert" },
        ],
    };
}
