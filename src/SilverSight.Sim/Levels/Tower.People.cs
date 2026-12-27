using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is in the building, and what you are there to do. At the top: the firm's own night guards in dark
// blazers, and the cleaners. Lower down, and only once the strongroom has been opened: armed response in
// helmets, who come up the stairs for you in parties.
public static partial class Tower
{
    /// <summary>What you came for, as the strongroom's safe gives it: the survey file that says where the money goes.</summary>
    public const string MoneyTrail = "tower.survey";

    /// <summary>The safe, the slip its combination is written on, and where that is found.</summary>
    public const string Safe = "tower.safe", Combination = "tower.combination";

    /// <summary>The partners' ledger, as the copier gives it, and the terminal the copier goes on.</summary>
    public const string Ledger = "tower.ledger", LedgerSpot = "tower.ledger.spot";

    /// <summary>The hidden evidence: a cancelled cheque, behind the chairman's picture.</summary>
    public const string Cheque = "tower.cheque";

    /// <summary>The cleaners, by id.</summary>
    public static IReadOnlyList<string> Cleaners { get; } = ["cleaner.1", "cleaner.2", "cleaner.3"];

    /// <summary>
    /// The waves of the parties who come for you: up from the trading floor as the safe is opened, up from
    /// the lobby a little after, in from the street as you reach the trading floor, and in again as you
    /// reach the lobby.
    /// </summary>
    public const int PartyTrading = 3, PartyLobby = 4, PartyStreet = 5, PartyDoor = 6;

    /// <summary>The wave of the last party: in from the street's east end as you come out into the middle of the front hall.</summary>
    public const int PartyHall = 7;

    /// <summary>The strongroom's camera, the terminal in the guard room that switches the strongroom off, and its three beams.</summary>
    public const string VaultCamera = "tower.vault.camera", VaultTerminal = "tower.vault.terminal";

    /// <inheritdoc cref="VaultCamera"/>
    public static IReadOnlyList<string> VaultBeams { get; } = ["tower.beam.1", "tower.beam.2", "tower.beam.3"];

    /// <summary>How many of the armed response each of the alarm's two waves brings. A first guess.</summary>
    public const int AlarmMen = 3;

    /// <summary>Seconds after the safe is opened that the lobby's party sets out. A first guess.</summary>
    public const float LobbyPartySeconds = 25f;

    /// <summary>What the screen says as the building is tripped.</summary>
    public const string TripCall = "THE BUILDING IS LOCKED DOWN: THEY ARE COMING UP THE STAIRS";

    /// <summary>The numbers on the strongroom's safe.</summary>
    public static readonly int[] SafeNumbers = [27, 4, 61];

    /// <summary>The facing, in degrees, that looks from a place to a point in plan.</summary>
    private static float Towards(float x, float z, float toX, float toZ) => MathF.Atan2(-(toX - x), -(toZ - z)) * 180f / MathF.PI;

    private static void BuildPeople(LevelBuilder b)
    {
        string Post(string id, int floor, string part, float x, float z, float yaw)
        {
            b.Pad(id, Room(floor, part), new Vector3(x, FloorY(floor), z), yaw);
            return id;
        }

        void Guard(string id, int floor, string part, float x, float z, float yaw, bool officer, params string[] route) =>
            b.Guard(id, Room(floor, part), new Vector3(x, FloorY(floor), z), yaw, new GuardDef(officer ? GuardKind.Officer : GuardKind.Soldier, route), "tower_guard");

        // The roof: one man by the stair head, who walks to the front parapet and back.
        b.Pad("post.roof.a", RoofMain, new Vector3(9f, FloorY(Roof), 9f), 90f);
        b.Pad("post.roof.b", RoofMain, new Vector3(14f, FloorY(Roof), 3.4f), 0f);
        b.Guard("roof.1", RoofMain, new Vector3(9f, FloorY(Roof), 9f), 90f, new GuardDef(GuardKind.Soldier, ["post.roof.a", "post.roof.b"]), "tower_guard");

        // The chairman's flat: one who walks the living room and the dining room, one in his study, one at the bar.
        Guard("pent.1", Penthouse, "a", 7f, 4f, -90f, false, Post("post.pent.a", Penthouse, "a", 7f, 4f, -90f), Post("post.pent.b", Penthouse, "b", 27.4f, 3.4f, 90f));
        Guard("pent.2", Penthouse, "c", 40f, 9.6f, 90f, false, Post("post.pent.c", Penthouse, "c", 40f, 9.6f, 90f));
        Guard("pent.3", Penthouse, "a.bar", 16.4f, 20f, 90f, false, Post("post.pent.bar", Penthouse, "a.bar", 16.4f, 20f, 90f));

        // More of them on every floor (Gavin, 25 Dec 2026, on Agent: "maybe a few more contractors
        // needed ... was slightly too easy"): seven more on duty, each stood clear of the furniture
        // by a door or in an aisle. First guesses, like the rest.
        Guard("pent.4", Penthouse, "c.private", 35.6f, 15.3f, 0f, false, Post("post.pent.private", Penthouse, "c.private", 35.6f, 15.3f, 0f));

        // The executive floor: one in the partners' office, the night officer among the secretaries'
        // desks, one in the waiting room, one in the boardroom.
        Guard("exec.1", Executive, "c", 29.6f, 9.2f, -90f, false, Post("post.exec.c1", Executive, "c", 29.6f, 9.2f, -90f), Post("post.exec.c2", Executive, "c", 40.6f, 9.2f, 90f));
        Guard("exec.2", Executive, "b", 27.2f, 8.4f, 90f, true, Post("post.exec.b", Executive, "b", 27.2f, 8.4f, 90f));
        Guard("exec.3", Executive, "a", 5.4f, 2.6f, -90f, false, Post("post.exec.a1", Executive, "a", 5.4f, 2.6f, -90f), Post("post.exec.a2", Executive, "a", 12.6f, 8.6f, 90f));
        Guard("exec.4", Executive, "b.boardroom", 16f, 15.4f, -90f, false, Post("post.exec.board", Executive, "b.boardroom", 16f, 15.4f, -90f));
        Guard("exec.5", Executive, "b", 15.2f, DoorZ(Executive, aToB: true), -90f, false,
            Post("post.exec.b1", Executive, "b", 15.2f, DoorZ(Executive, aToB: true), -90f), Post("post.exec.b2", Executive, "b", 26.6f, DoorZ(Executive, aToB: false), 90f));

        // The records floor: the reading room, the stacks, the strongroom, and one off duty in the guard room.
        Guard("rec.1", Records, "a", 10.6f, 11.6f, 90f, false, Post("post.rec.a1", Records, "a", 10.6f, 11.6f, 90f), Post("post.rec.a2", Records, "a", 5f, 2.4f, -90f));
        Guard("rec.2", Records, "b", 29.8f, 6.8f, 90f, false, Post("post.rec.b", Records, "b", 29.8f, 6.8f, 90f));

        // Nobody stands in the strongroom now: it has beams and a camera (Tower.Furnish.cs). Its man
        // walks the stacks' back aisle, past the guard room's door; another watches the middle aisle
        // from its west end; and the one off duty in the guard room is at his locker, with his back to
        // the door and to the terminal that switches the strongroom off.
        Guard("rec.3", Records, "b", 16f, 13.1f, -90f, false, Post("post.rec.back.w", Records, "b", 16f, 13.1f, -90f), Post("post.rec.back.e", Records, "b", 29.6f, 13.1f, 90f));
        Guard("rec.4", Records, "b.guardroom", 22f, 17f, -90f, false, Post("post.rec.guard", Records, "b.guardroom", 22f, 17f, -90f));
        Guard("rec.5", Records, "b", 15.2f, 6.8f, -90f, false, Post("post.rec.mid", Records, "b", 15.2f, 6.8f, -90f));

        // Below: three on the trading floor, one of whom walks the hall; four in the lobby.
        Guard("trade.1", Trading, "c", 40f, 9f, 90f, false, Post("post.trade.c", Trading, "c", 40f, 9f, 90f));
        Guard("trade.2", Trading, "a", 5.2f, 9f, -90f, false, Post("post.trade.a1", Trading, "a", 5.2f, 9f, -90f), Post("post.trade.a2", Trading, "a", 8.6f, 2.6f, 90f));
        Guard("trade.3", Trading, "b", 36.2f, 6.4f, 90f, false, Post("post.trade.b1", Trading, "b", 36.2f, 6.4f, 90f), Post("post.trade.b2", Trading, "b", 11.4f, 6.4f, -90f));
        Guard("lobby.1", Lobby, "a", 8f, 9f, 0f, false, Post("post.lobby.a", Lobby, "a", 8f, 9f, 0f));
        Guard("lobby.2", Lobby, "b", 28.5f, 17.4f, 0f, true, Post("post.lobby.desk", Lobby, "b", 28.5f, 17.4f, 0f));
        Guard("lobby.3", Lobby, "a.post", 10f, 20.4f, -90f, false, Post("post.lobby.post", Lobby, "a.post", 10f, 20.4f, -90f));
        Guard("lobby.4", Lobby, "b", 37f, 3f, 90f, false, Post("post.lobby.door", Lobby, "b", 37f, 3f, 90f));
        Guard("trade.4", Trading, "b", 31.5f, 12.2f, -90f, false, Post("post.trade.b3", Trading, "b", 31.5f, 12.2f, -90f));
        Guard("trade.5", Trading, "b", 18.4f, 5.2f, -90f, false, Post("post.trade.b4", Trading, "b", 18.4f, 5.2f, -90f));
        Guard("lobby.5", Lobby, "b", 33f, 10.8f, 90f, false, Post("post.lobby.mid", Lobby, "b", 33f, 10.8f, 90f));
        Guard("lobby.6", Lobby, "b", 42.6f, 12f, 90f, false, Post("post.lobby.east", Lobby, "b", 42.6f, 12f, 90f));

        // What an alarm brings, at any time (the review: "the quiet half can be skipped by simply
        // shooting"): three of the armed response out of the executive pantry, then three more out of
        // the sorting room a floor down. Ring it at the top and they come up to you.
        for (int i = 0; i < AlarmMen; i++)
        {
            b.Guard($"alarm.1.{i + 1}", Tower.Room(Executive, "a.pantry"), new Vector3(9.4f + i * 1.4f, FloorY(Executive), 17.4f), 0f, new GuardDef(Wave: 1, Hidden: true), "tower_response");
            b.Guard($"alarm.2.{i + 1}", Tower.Room(Records, "b.sorting"), new Vector3(26f + i * 1.4f, FloorY(Records), 19.8f), 0f, new GuardDef(Wave: 2, Hidden: true), "tower_response");
        }

        // The parties: nowhere until they set out (BuildMission), then they come for you.
        (int Wave, string Room, float Y, (float X, float Z)[] At)[] parties =
        [
            (PartyTrading, Tower.Room(Trading, "b"), FloorY(Trading), [(18.6f, 16.6f), (20f, 16.6f), (29f, 16.6f), (31.4f, 16.6f)]),
            (PartyLobby, Tower.Room(Lobby, "b"), 0f, [(22f, 18f), (23.4f, 19.2f), (34f, 18f), (35.4f, 19.2f)]),

            // The last shootout is bigger (Gavin: "a few extra in the final shootout would help"): two
            // more with each of the street's parties, and a second van's worth as you cross the hall.
            (PartyStreet, Street, 0f, [(22f, -12.4f), (24f, -12.8f), (35f, -12.2f), (37f, -12.6f), (27f, -12.4f), (30.5f, -12.6f)]),
            (PartyDoor, Street, 0f, [(5f, -10f), (8f, -10.6f), (11f, -10f), (14f, -10.4f), (2f, -10.6f)]),
            (PartyHall, Street, 0f, [(40f, -12.2f), (42f, -12.6f), (44.5f, -11f), (46.5f, -12.4f)]),
        ];
        foreach ((int wave, string room, float y, (float X, float Z)[] at) in parties)
        {
            for (int i = 0; i < at.Length; i++)
            {
                b.Guard($"party.{wave}.{i + 1}", room, new Vector3(at[i].X, y, at[i].Z), 0f,
                    new GuardDef(i == 0 ? GuardKind.Officer : GuardKind.Soldier, Wave: wave, Hidden: true), "tower_response");
            }
        }

        // The cleaners: one to a floor at the top, each going between two jobs.
        (string Id, int Floor, string Part, float X0, float Z0, float X1, float Z1, string Outfit)[] cleaners =
        [
            (Cleaners[0], Penthouse, "b", 19.4f, 10f, 27.6f, 10.2f, "cleaner_woman"),
            (Cleaners[1], Executive, "a", 5.8f, 9.3f, 11.6f, 9.4f, "cleaner"),
            (Cleaners[2], Records, "a", 5.2f, 7.6f, 11.2f, 7.8f, "cleaner_woman"),
        ];
        foreach ((string id, int floor, string part, float x0, float z0, float x1, float z1, string outfit) in cleaners)
        {
            b.Pad(id + ".a", Room(floor, part), new Vector3(x0, FloorY(floor), z0), Towards(x0, z0, x1, z1));
            b.Pad(id + ".b", Room(floor, part), new Vector3(x1, FloorY(floor), z1), Towards(x1, z1, x0, z0));
            b.Stroller(id, Room(floor, part), new Vector3(x0, FloorY(floor), z0), Towards(x0, z0, x1, z1), outfit, id + ".a", id + ".b");
        }

        // You are put down on the pad at the east end of the roof, facing the stair head.
        Vector3 start = new(39.5f, FloorY(Roof), 11.6f);
        b.Pad(StartPad, RoofMain, start, 90f);
        b.Pad(HalcyonRig.StartPad, RoofMain, start, 90f);
    }

    private static void BuildMission(LevelBuilder b) => b.Mission = new MissionDef("Tower")
    {
        Place = "The city. " + Company,
        When = "0210 hours",
        Briefing =
        [
            "She told you who pays for it. " + Company + " has a tower in the city to itself and has never surveyed anything. It pays for an island, and its books will say which.",
            "You are put down on the roof at night and you leave by the street. It should be quiet at the top. It will not be quiet once their records are open, and it is a long way down.",
        ],
        Notes =
        [
            new DossierNote("hask", "A few of the firm's own guards at the top, and the cleaners, who are nobody's enemy. The moment their strongroom is touched the lifts lock and the rest come up the stairs to meet you. I should be gone before they are organised. H."),
            new DossierNote("marsh", "The cleaners are Mrs Dunmore's people. I have had the same firm in for the office for years. Do let them finish their shift."),
            new DossierNote("quill", "The quiet pistol and a knife, and the copier for the partners' ledger if you are asked for it: twenty seconds on their terminal, then bring it away. Nothing louder on the list. Firms like that keep a guard room, and guard rooms keep what guards like. Pemberton worked in an office once. They still talk about it."),
        ],
        NoOrder = true,
        Loadout = [new LoadoutItem("halden_s"), new LoadoutItem("knife")],
        Kit = [ItemKind.Copier],

        // A first guess: four minutes of care at the top, four of noise on the way down.
        TargetSeconds = 480f,

        // Taking the money rings the alarm whatever you do, and the way down is a fight.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        Objectives =
        [
            new ObjectiveDef("money", ObjectiveKind.Collect, "Find where the money goes") { Targets = [MoneyTrail], Radio = "That's it. An island. Now get down those stairs." },
            new ObjectiveDef("ledger", ObjectiveKind.Collect, "Copy the partners' ledger") { Targets = [Ledger], From = "secret", Radio = "The ledger too. Good." },
            new ObjectiveDef("cleaners", ObjectiveKind.Avoid, "Leave the cleaners unharmed") { Rule = AvoidRule.HarmCivilian, From = "covert" },
            new ObjectiveDef("quiet", ObjectiveKind.Avoid, "Ring no alarm before you have it") { Rule = AvoidRule.Alarm, Until = "money", From = "covert" },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Reach the street") { Targets = [Street] },
        ],
        Cues =
        [
            new RadioCueDef("You're down. West stair, then through their offices. Quietly, while you can.") { Rooms = [RoofMain], NotBefore = 2f },
            new RadioCueDef("Records floor. The strongroom is at the far end.") { Rooms = [Room(Records, "a")] },

            // What the briefing used to say about the strongroom (Gavin, 25 Dec 2026: "security on the
            // strongroom"), noticed on the floors themselves (R35).
            new RadioCueDef("A partner will keep the strongroom's numbers on this floor") { Rooms = [Room(Executive, "a")], Seen = true },
            new RadioCueDef("Their guard room has the switch for the strongroom") { Rooms = [Room(Records, "a")], Seen = true },
            new RadioCueDef("The stairs change ends at every floor: cross the building") { Rooms = [Room(Trading, "a")], Seen = true },
            new RadioCueDef("That's the lobby. The street door is at the far end. Go.") { Rooms = [Room(Lobby, "a")] },
        ],
        Parties =
        [
            new PartyDef(PartyTrading) { After = "money", Alarm = true, Call = TripCall },
            new PartyDef(PartyLobby) { After = "money", AfterSeconds = LobbyPartySeconds, Call = "MORE OF THEM, FROM THE LOBBY" },
            new PartyDef(PartyStreet) { Box = [AX0, 0f, FX1, Depth], Heights = [FloorY(Trading) - 0.2f, FloorY(Trading) + 1.2f], Call = "VANS IN THE STREET: THEY ARE COMING IN" },
            new PartyDef(PartyDoor) { Box = [0f, 0f, Cuts(Lobby).AX1, ChainZ1], Heights = [-0.2f, 0.4f], Call = "MORE AT THE STREET DOOR" },
            new PartyDef(PartyHall) { Box = [20f, 0f, Width, Depth], Heights = [-0.2f, 0.4f], Call = "A SECOND VAN: MORE OF THEM, FROM THE EAST" },
        ],
    };
}
