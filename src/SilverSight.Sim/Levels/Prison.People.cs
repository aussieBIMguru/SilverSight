using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is in the prison, and what you are there to do. Everyone who works there is one of the Chief's
// hired contractors, in black with no badge, men and women (LOOKS.md, mission 9). They shoot on sight.
// One other prisoner is kept three cells along. Hask is outside, where the lorry is.
public static partial class Prison
{
    /// <summary>The other prisoner, and Hask.</summary>
    public const string Prisoner = "prisoner", Hask = "hask";

    /// <summary>Who brings the meal, and carries the blue card; and who carry the amber and the red.</summary>
    public const string MealGuard = "c.meal", MiddleChief = "m.chief", Foreman = "t.foreman";

    /// <summary>
    /// The waves of the parties who come for you: down the stair as you reach the cells' gate, down from
    /// the top floor when you take your gear, out of the wash room as you start along the top corridor,
    /// and three into the loading bay once the shutter is started.
    /// </summary>
    public const int PartyStair = 3, PartyGear = 4, PartyTop = 5, PartyBayFirst = 6, PartyBaySecond = 7, PartyBayThird = 8;

    /// <summary>What the Chief says over the block's loudspeaker when your things are gone from the property store.</summary>
    public const string ChiefLine = "He has his things. Close the top floor. I am sorry, Sparrow. I meant you to be comfortable.";

    /// <summary>Where the meal guard starts (in the block, at your door), where they set the meal down, and where you start.</summary>
    public static readonly Vector2 MealStart = new(2.35f, 6.9f), MealShelf = new(3.9f, 1.5f), StartAt = new(0.55f, 5.25f);

    /// <summary>What the other prisoner says when you come into their cell, and then.</summary>
    public const string PrisonerLine = "You are the one they call Warden. Your things are in the property store, the floor above.", PrisonerThen = "Start the shutter and I will run for it. Do not wait for me.";

    /// <summary>The man at the day room's notice board, and the one at the gate log's desk in the lobby beyond the cells' gate.</summary>
    public const string DayRoomMan = "c.dayroom", LobbyMan = "c.lobby.a";

    /// <summary>
    /// What is noticed on the landing above the cells: where the quiet way to your things is. It was the
    /// briefing's last line until R35 (written by Claude, for Gavin to check).
    /// </summary>
    public const string ServiceHint = "A service door under a green lamp. Pipes run behind it";

    /// <summary>What Hask says in the yard (STORY, mission 9: "You're heavy," says Hask, "and I haven't lifted you yet.").</summary>
    public const string HaskLine = "You're heavy, and I haven't lifted you yet. The lorry. Now.";

    private static void BuildPeople(LevelBuilder b)
    {
        int count = 0;
        string Post(string room, float x, float z, float yaw, float y)
        {
            string id = FormattableString.Invariant($"post.{room}.{x:0.#}.{z:0.#}");
            b.Pad(id, room, new Vector3(x, y, z), yaw);
            return id;
        }

        // Every third contractor is a woman; whoever carries a floor's card is its chief, bare-headed.
        void Stood(string id, string room, float x, float z, float yaw, float y, GuardDef guard) =>
            b.Guard(id, room, new Vector3(x, y, z), yaw, guard, guard.Carries != CardLevel.None && id != MealGuard ? "contractor_chief" : count++ % 3 == 2 ? "contractor_woman" : "contractor");

        void Sentry(string id, string room, float x, float z, float yaw, float y, string? chats = null) =>
            Stood(id, room, x, z, yaw, y, new GuardDef(GuardKind.Soldier, [Post(room, x, z, yaw, y)], ChatsWith: chats));

        void Walker(string id, string room, float y, float yaw, params (float X, float Z, float Yaw)[] round) =>
            Stood(id, room, round[0].X, round[0].Z, yaw, y, new GuardDef(GuardKind.Soldier, [.. round.Select(at => Post(room, at.X, at.Z, at.Yaw, y))]));

        void Hidden(int wave, string room, float y, params (float X, float Z)[] at)
        {
            for (int i = 0; i < at.Length; i++)
            {
                Stood($"party.{wave}.{i + 1}", room, at[i].X, at[i].Z, FaceEast, y, new GuardDef(Wave: wave, Hidden: true));
            }
        }

        // The cells. Whoever brings the meal starts outside your door, by the trolley: they open it,
        // come in and set the meal down on the shelf with their back to the room (R29: they used to be
        // stood inside already, the door open).
        float c = CellsY;
        Stood(MealGuard, Block, MealStart.X, MealStart.Y, FaceNorth, c, new GuardDef(GuardKind.Soldier, [Post(Cell, MealShelf.X, MealShelf.Y, FaceNorth, c)], Carries: CardLevel.Blue));

        // The cells' floor can be crept (Gavin, 25 Dec 2026: "I think it's impossible to get out without
        // killing/knocking out or not being seen"; he chose "sneak to gear, then loud"). The block's one
        // walker goes its whole length and looks the way they are going at each end, so whoever follows
        // behind them can step into the showers as they turn. The man who stood at the gate looking
        // down the whole block is at the day room's notice board with his back to it.
        Walker("c.walk", Block, c, FaceEast, (27.4f, 7.5f, FaceEast), (5f, 7.5f, FaceWest));
        Sentry(DayRoomMan, "c.interview", 4.6f, 13.3f, FaceSouth, c);
        Sentry("c.guard.a", GuardRoom, 13f, 11.5f, FaceEast, c, "c.guard.b");
        Sentry("c.guard.b", GuardRoom, 15f, 11.6f, FaceWest, c, "c.guard.a");

        // The first fight is with a taken rifle and nothing else (R29: an average player lost it two
        // times in three). So the store's man is asleep on his shift, and one of the two beyond the gate
        // has gone up to the landing.
        Stood("c.store.man", "c.store", 25f, 11.5f, FaceNorth, c, new GuardDef(GuardKind.Soldier, Asleep: true));


        // Beyond the gate one man stands at the gate log's desk in the far corner, writing, with the gate
        // and the foot of the stair behind him: you can see his back through the gate before you open
        // it. (A man who walked the lobby meant waiting at the gate for him, and the block's walker
        // came back down the block in that time: tried with a bot, 25 Dec 2026.)
        Sentry(LobbyMan, CellLobby, 34.6f, 5.3f, FaceNorth, c);

        // The middle floor.
        float m = MiddleY;

        // Nobody stands on the landing now: the man who did is inside the corridor's door, looking down
        // the corridor, and the service door is reached behind him.
        Sentry("m.landing.a", Corridor, 39.6f, 10.8f, FaceWest, m);
        Walker("m.walk", Corridor, m, FaceWest, (38f, 10.8f, FaceWest), (12f, 10.8f, FaceEast));
        Sentry("m.post", Corridor, 24f, 11f, FaceEast, m);
        Sentry("m.gate", Corridor, 8f, 10.5f, FaceEast, m);
        Sentry("m.intake.a", Intake, 28.5f, 5f, FaceSouth, m, "m.intake.b");
        Sentry("m.intake.b", Intake, 30.4f, 5.2f, FaceWest, m, "m.intake.a");
        Sentry("m.intake.c", Intake, 33.6f, 7.6f, FaceSouth, m);
        Sentry("m.property.clerk", Property, 21.5f, 6f, FaceSouth, m);
        Sentry("m.records.a", Records, 11f, 5f, FaceSouth, m);
        Sentry("m.watch.a", Watch, 25f, 15.8f, FaceSouth, m, "m.watch.b");
        Sentry("m.watch.b", Watch, 27f, 15.6f, FaceSouth, m, "m.watch.a");
        Stood(MiddleChief, Office, 13.5f, 14.6f, FaceNorth, m, new GuardDef(GuardKind.Officer, [Post(Office, 13.5f, 14.6f, FaceNorth, m)], Carries: CardLevel.Amber));
        Sentry("m.office.b", Office, 17f, 15.4f, FaceNorth, m);

        // The top floor.
        float t = TopY;
        Walker("t.walk", TopCorridor, t, FaceEast, (10f, -1.5f, FaceEast), (27f, -1.5f, FaceWest));
        Sentry("t.bunks.a", Bunks, 9f, -6.4f, FaceSouth, t);
        Sentry("t.bunks.b", Bunks, 14f, -6f, FaceSouth, t);
        Sentry("t.mess.a", Mess, 21.4f, -5f, FaceEast, t, "t.mess.b");
        Sentry("t.mess.b", Mess, 23.4f, -5f, FaceWest, t, "t.mess.a");
        Sentry("t.mess.c", Mess, 28.6f, -7.4f, FaceSouth, t);
        Sentry("t.armoury.a", Armoury, 11f, 3f, FaceNorth, t);
        Stood(Foreman, Duty, 34.5f, -3.4f, FaceWest, t, new GuardDef(GuardKind.Officer, [Post(Duty, 34.5f, -3.4f, FaceWest, t)], Carries: CardLevel.Red));
        Sentry("t.duty.a", Duty, 32f, 0.8f, FaceWest, t);
        Sentry("t.duty.b", Duty, 36.4f, 0.6f, FaceWest, t);
        Sentry("t.bay.a", LoadingBay, 45f, -5.2f, FaceWest, t);
        Sentry("t.bay.b", LoadingBay, 45.4f, 3.4f, FaceWest, t);
        Sentry("t.bay.c", LoadingBay, 50f, -1.7f, FaceWest, t);

        // The parties: nowhere until they set out (BuildMission), then they come for you.
        Hidden(PartyStair, MiddleLanding, m, (42.4f, 6.4f), (43.4f, 8f), (42.6f, 11.6f));
        Hidden(PartyGear, TopLanding, t, (1.5f, -1.2f), (3f, -0.4f), (4.4f, -1.4f));
        Hidden(PartyTop, Wash, t, (22.4f, 2f), (25.4f, 2.4f), (28f, 1.6f));
        Hidden(PartyBayFirst, TopCorridor, t, (24f, -1.5f), (25.6f, -0.8f), (27f, -2.2f), (28.6f, -1.5f));
        Hidden(PartyBaySecond, TopCorridor, t, (8f, -1.5f), (10f, -0.8f), (11.6f, -2.2f), (13.2f, -1.5f));
        Hidden(PartyBayThird, Mess, t, (20f, -4.4f), (23f, -8.4f), (26f, -4.4f), (29f, -5f));

        // What an alarm brings: two from the middle floor's lobby, then two from the bunk room.
        Stood("reserve.one.1", MiddleLobby, 1.6f, 8f, FaceEast, m, new GuardDef(Wave: 1, Hidden: true));
        Stood("reserve.one.2", MiddleLobby, 3.6f, 9f, FaceEast, m, new GuardDef(Wave: 1, Hidden: true));
        Stood("reserve.two.1", Bunks, 11f, -5.4f, FaceSouth, t, new GuardDef(Wave: 2, Hidden: true));
        Stood("reserve.two.2", Bunks, 13f, -7f, FaceSouth, t, new GuardDef(Wave: 2, Hidden: true));

        // The other prisoner, three cells along: freed, they wait there until the shutter is started.
        b.Person(Prisoner, OtherCell, new Vector3(12.6f, c, 2.6f), FaceSouth, "prisoner", FigureRole.Hostage, follows: false);

        // Hask, in the yard by the lorry, where the shutter will show him.
        b.Figure(Hask, Yard, new Vector3(62.6f, t, 2.4f), FaceWest, "idle", "plainclothes");

        // You start in the corner by the door, out of the way it swings and out of the lamp.
        b.Pad(StartPad, Cell, new Vector3(StartAt.X, c, StartAt.Y), -35f);
        b.Pad(HalcyonRig.StartPad, Cell, new Vector3(StartAt.X, c, StartAt.Y), -35f);
    }

    private static void BuildMission(LevelBuilder b) => b.Mission = new MissionDef("Prison")
    {
        Place = "A prison with no name",
        When = "No window. No clock",
        Briefing =
        [
            "Nobody ordered this. Nobody at the Registry knows where you are.",
            "Their file says you are WARDEN. The payments, the dates and the signatures all fit. It is beautiful work.",
            "The door opens once a day, for the meal. Today it has just opened.",
        ],
        Notes =
        [
            new DossierNote("marsh", "Third brick from the drain. I did try to tell you. Twice. O."),
        ],

        // What the scrap used to spell out is noticed on the landing itself (R35): you have no radio here.
        Cues = [new RadioCueDef(ServiceHint) { Rooms = [MiddleLanding], Seen = true }],
        StartsUnarmed = true,
        NoOrder = true,
        Loudspeaker = true,

        // The Chief's own voice, in the room and not over a radio: you have none here.
        RadioVoice = "e",
        SafeAfter = "shutter",
        Handovers = [new HandoverDef(Hask, HaskLine) { Metres = 9f }, new HandoverDef(Prisoner, PrisonerLine) { Metres = 3.4f, Then = PrisonerThen, ThenSeconds = 6f }],
        Parties =
        [
            // Only for someone they know is out: creep to the gate and nobody comes down.
            new PartyDef(PartyStair) { Box = [22f, 6f, 30f, 9f], Heights = [CellsY - 0.5f, CellsY + 1.5f], Call = "THEY ARE COMING DOWN THE STAIR", NeedsNotice = true },
            new PartyDef(PartyGear) { After = "gear", AfterSeconds = 3f, Call = "MORE OF THEM, FROM THE FLOOR ABOVE" },
            new PartyDef(PartyTop) { Box = [6f, -3f, 13f, 0f], Heights = [TopY - 0.5f, TopY + 1.5f], Call = "THEY ARE COMING OUT OF THE WASH ROOM" },
            new PartyDef(PartyBayFirst) { After = "shutter", AfterSeconds = 2f, Call = "THE SHUTTER IS RISING: HOLD THE BAY" },
            new PartyDef(PartyBaySecond) { After = "shutter", AfterSeconds = 22f, Call = "MORE OF THEM: HOLD ON" },
            new PartyDef(PartyBayThird) { After = "shutter", AfterSeconds = 42f, Call = "THE LAST OF THEM: IT IS NEARLY UP" },
        ],

        // A guess: eight minutes for someone who does not stop.
        TargetSeconds = 480f,
        Objectives =
        [
            new ObjectiveDef("gear", ObjectiveKind.Collect, "Recover your gear from the property store") { Targets = [GearPistol, GearGun], Radio = ChiefLine },
            new ObjectiveDef("file", ObjectiveKind.Use, "Wipe your file in the records room") { Targets = [FileTerminal], From = "secret" },
            new ObjectiveDef("prisoner", ObjectiveKind.Rescue, "Get the other prisoner out alive") { From = "covert" },
            new ObjectiveDef("shutter", ObjectiveKind.Open, "Start the loading bay's shutter") { Targets = [ShutterReader] },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Hold the bay until it is up, and get out") { Targets = [Road] },
        ],

        // Nobody breaks out of this place unseen, unheard or without a shot.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoAlarm, BadgeKind.NoKills],
    };
}
