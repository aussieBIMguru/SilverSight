using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is in the camp, and what you are there to do. Sentries in greatcoats walk the wire and the paths;
// indoors it is soldiers in grey, a cook, a clerk, and the commandant asleep. The men an alarm brings are
// nowhere until it rings, and then come out of two of the huts; two more wake in the third.
public static partial class Barracks
{
    /// <summary>
    /// How far east the hall man stands, 1.4 m inside the front door at x = 96 and facing it. A first
    /// guess until played: near enough that nobody comes in past him, and more than a walking step's
    /// carry (3 m) from the way between the corridor and the duty room's door at x = 100, so someone
    /// who walks across behind his back is not heard. Running there is heard: 8 m.
    /// </summary>
    public const float HallPostX = 97.4f;

    /// <summary>The duty officer's chair, at his desk on the wall across from the door.</summary>
    public static readonly Vector3 DutyChair = new(96.83f, 0f, 55.83f);

    private static void BuildPeople(Site s)
    {
        LevelBuilder b = s.Builder;
        GuardDef Soldier(params string[] route) => new(GuardKind.Soldier, route);
        GuardDef Officer(params string[] route) => new(GuardKind.Officer, route);

        // A post out in the snow, or in a named room.
        string Post(string id, float x, float z, float yaw, string? room = null, float y = 0f)
        {
            string where = room ?? s.Yard.At(x, z);
            if (where.Length == 0)
            {
                s.Trouble.Add($"The post '{id}' at ({x}, {z}) is not on open ground.");
                where = s.Yard.At(10f, 110f);
            }

            b.Pad(id, where, new Vector3(x, y, z), yaw);
            return id;
        }

        void Sentry(string id, float x, float z, float yaw, GuardDef guard)
        {
            string where = s.Yard.At(x, z);
            if (where.Length == 0)
            {
                s.Trouble.Add($"The sentry '{id}' at ({x}, {z}) is not on open ground.");
                return;
            }

            b.Guard(id, where, new Vector3(x, 0f, z), yaw, guard, guard.Kind == GuardKind.Officer ? "officer_coat" : "sentry");
        }

        // The wire. One man along the south side, past the cut; one down the west side; one along the north.
        Sentry("sentry.south", 60f, 89.6f, 90f, Soldier(Post("post.south.east", 60f, 89.6f, 90f), Post("post.south.west", 42f, 89.6f, -90f)));
        Sentry("sentry.west", 32.6f, 62f, 0f, Soldier(Post("post.west.south", 32.6f, 66f, 0f), Post("post.west.north", 32.6f, 24f, 180f)));
        Sentry("sentry.north", 74f, 18.6f, -90f, Soldier(Post("post.north.west", 74f, 18.6f, -90f), Post("post.north.east", 120f, 18.6f, 90f)));

        // The parade ground: a soldier and an officer who cross it by different ways. The officer is the
        // one to keep clear of in a borrowed coat.
        Sentry("sentry.parade", 60f, 46f, -90f, Soldier(Post("post.parade.nw", 60f, 46f, -90f), Post("post.parade.se", 88f, 68f, 90f)));
        Sentry("officer.parade", 72f, 37f, 180f, Officer(Post("post.round.n", 72f, 37f, 180f), Post("post.round.e", 91f, 50f, 90f), Post("post.round.s", 72f, 70f, 0f)));

        // The gate: two who stand there and talk, and the officer in the gatehouse.
        Sentry("sentry.gate.a", 127.6f, 75.4f, -90f, Soldier(Post("post.gate.a", 127.6f, 75.4f, -90f)) with { ChatsWith = "sentry.gate.b" });
        Sentry("sentry.gate.b", 127.6f, 78.8f, -90f, Soldier(Post("post.gate.b", 127.6f, 78.8f, -90f), Post("post.gate.walk", 118f, 78f, 90f)) with { ChatsWith = "sentry.gate.a" });
        // A post inside a cabin set at an angle, by where it is in the cabin's own frame.
        string In(string cabin, string id, float x, float z, float facing)
        {
            Vector3 at = s.Cabins[cabin].Point(x, z);
            b.Pad(id, s.Cabins[cabin].Room, at, s.Cabins[cabin].Facing(facing));
            return id;
        }

        void Inside(string cabin, string id, float x, float z, float facing, GuardDef guard, string outfit, float y = 0f) =>
            b.Guard(id, s.Cabins[cabin].Room, s.Cabins[cabin].Point(x, z, y), s.Cabins[cabin].Facing(facing), guard, outfit);

        Inside("gatehouse", "officer.gate", -1.4f, 0.8f, 180f, Officer(In("gatehouse", "post.gatehouse", -1.4f, 0.8f, 180f), In("gatehouse", "post.gatehouse.door", 0f, -1.8f, 0f)), "officer_coat");

        // The headquarters' front door, and the path between it and the generator.
        Sentry("sentry.hq.door", 93.8f, 61f, 90f, Soldier(Post("post.hq.door", 93.8f, 61f, 90f)));
        Sentry("sentry.east", 112f, 50f, 0f, Soldier(Post("post.east.south", 112f, 50.5f, 0f), Post("post.east.north", 112f, 34f, 180f)));

        // The motor pool: two men talking by a lorry.
        b.Guard("soldier.motor.a", "motor", new Vector3(46f, 0f, 76f), -90f, Soldier(Post("post.motor.a", 46f, 76f, -90f, "motor")) with { ChatsWith = "soldier.motor.b" }, "soldier");
        b.Guard("soldier.motor.b", "motor", new Vector3(48.4f, 0f, 76.6f), 90f, Soldier(Post("post.motor.b", 48.4f, 76.6f, 90f, "motor"), Post("post.motor.bench", 48.8f, 82f, 180f, "motor")) with { ChatsWith = "soldier.motor.a" }, "soldier");

        // The wash house: one man at the trough, his back to the door and to the uniform.
        Inside("wash", "soldier.wash", -1.4f, 2f, 180f, Soldier(In("wash", "post.wash", -1.4f, 2f, 180f)), "soldier");

        // The mess: two at a table, one who walks to the stove and back, and the cook.
        b.Guard("soldier.mess.a", "mess", new Vector3(82f, 0f, 25f), 0f, Soldier(Post("post.mess.a", 82f, 25f, 0f, "mess")) with { ChatsWith = "soldier.mess.b" }, "soldier");
        b.Guard("soldier.mess.b", "mess", new Vector3(84.4f, 0f, 25f), 0f, Soldier(Post("post.mess.b", 84.4f, 25f, 0f, "mess"), Post("post.mess.stove", 93.4f, 29f, -90f, "mess")) with { ChatsWith = "soldier.mess.a" }, "soldier");
        b.Person("cook", "mess", new Vector3(93.6f, 0f, 31.4f), -90f, "coat_man", FigureRole.Civilian);

        // The radio hut: the clerk, who is no soldier, and stands at the elbow of whoever copies the code book. Putting them to
        // sleep for it is fair (Gavin, 31 Dec 2026: "it feels weird having to copy the code book but not harm him").
        b.Person("clerk", s.Cabins["radio"].Room, s.Cabins["radio"].Point(-1f, -2.2f), s.Cabins["radio"].Facing(0f), "clerk", FigureRole.Civilian, mayBeStunned: true);

        // The headquarters. The duty officer has the only card for the office door, and sits at his desk with his back to the room's
        // own (Gavin, 31 Dec 2026: "the blue keycard guard is hard to stealth, maybe sit him at a desk with his back to the door");
        // one man stands in the hall, one walks the corridor upstairs; and the commandant is asleep.
        b.Guard("officer.duty", "hq.duty", DutyChair, 0f, Officer(Post("post.duty.desk", 98f, 56.4f, 0f, "hq.duty")) with { Carries = CardLevel.Blue, Seated = true });

        // The hall man is the front door's: he stands a few steps inside it, facing it, and the hall is
        // no place for a soldier (see the mission's restricted rooms). Whoever comes in by the front
        // walks into his face; whoever comes in by the side door and the corridor comes up behind him.
        // (He used to walk the hall and the corridor, twenty-odd seconds away for every four at his post,
        // and the hall was free to anyone in a coat: the side-door key was worth nothing. Gavin, 24 Dec
        // 2026: "Restrict the side door like we had before?")
        b.Guard("soldier.hall", "hq.hall", new Vector3(HallPostX, 0f, 63f), 90f, Soldier(Post("post.hall", HallPostX, 63f, 90f, "hq.hall")), "soldier");
        b.Guard("soldier.upper", "hq.upper", new Vector3(106.1f, UpperY, 56f), 180f, Soldier(Post("post.upper.north", 106.1f, 56f, 180f, "hq.upper", UpperY), Post("post.upper.south", 106.1f, 70.4f, 0f, "hq.upper", UpperY)), "soldier");
        b.Guard("commandant", "hq.bedroom", new Vector3(97.4f, UpperY + 0.5f, 54.9f), -90f, new GuardDef(GuardKind.Officer, Asleep: true), "commandant");

        // The third hut: two asleep in their bunks.
        Inside("hut.3", "sleeper.1", -4.5f, -3.25f, -90f, new GuardDef(Asleep: true), "soldier", 0.5f);
        Inside("hut.3", "sleeper.2", 2.3f, -3.25f, -90f, new GuardDef(Asleep: true), "soldier", 0.5f);

        // What an alarm brings: three out of each of the other two huts.
        for (int i = 0; i < 3; i++)
        {
            Inside("hut.1", $"reserve.one.{i + 1}", -3f + i * 2.4f, 0f, -90f, new GuardDef(i == 1 ? GuardKind.Officer : GuardKind.Soldier, Wave: 1, Hidden: true), i == 1 ? "officer_coat" : "sentry");
            Inside("hut.2", $"reserve.two.{i + 1}", -3f + i * 2.4f, 0f, -90f, new GuardDef(Wave: 2, Hidden: true), "sentry");
        }
    }

    /// <summary>Whether a piece of ground lies wholly on the far side of one of the wire's four lines.</summary>
    private static bool BeyondTheWire(RoomDef room)
    {
        const float Slack = 0.02f;
        return room.Outline.All(point => point.X <= WireWest + Slack) || room.Outline.All(point => point.X >= WireEast - Slack)
            || room.Outline.All(point => point.Y <= WireNorth + Slack) || room.Outline.All(point => point.Y >= WireSouth - Slack);
    }

    private static void BuildMission(Site s)
    {
        // The way out is anywhere beyond the wire, on every side: every piece of ground that lies wholly
        // outside it. (A list of seven places left more than half the ground outside the wire as nowhere:
        // you could walk the west wood for ever with the dossier and nothing happened.)
        string[] beyond = [.. s.Builder.RoomIds.Where(id => id.StartsWith("ground", StringComparison.Ordinal) && s.Builder.RoomOf(id) is RoomDef room && BeyondTheWire(room))];

        s.Builder.Mission = new MissionDef("Barracks")
        {
            Place = "A garrison in the hills. Snow",
            When = "0240 hours. Eleven below",
            // The briefing's shape (R35): where things stand and what the job is for, then a few lines
            // from each of the people who brief you. It does not say how; what it used to give away is
            // shown by the place itself (Cues, below).
            Briefing =
            [
                "A garrison in the hills keeps a file its commandant has shown to nobody: who is moving arms through the district, and who is paid to look away. It is in his own safe, and by the end of the week it will be somewhere we cannot reach.",
                "You go in over the wire tonight, cross the camp as one of them, and bring the file out. Getting in should be quiet. Getting out need not be.",
            ],
            Notes =
            [
                new DossierNote("ellery", "Bring it out unopened, Sparrow, and to my hand only. Not the registry, not Control. I would not ask if it did not matter. E."),
                new DossierNote("hask", "In their coat you are one of them, so be one: gun away, no crouching, and do not stand close to anybody. Officers know their own men. A soldier has no business in the commandant's end of the house, and his safe is wired to something. H."),
                new DossierNote("marsh", "The uniform should fit. I guessed your measurements. I'm rarely wrong and never sorry."),
                new DossierNote("quill", "The quiet pistol and a knife, signed for. Spare magazines went ahead to the wire, and something louder is under a tarpaulin among their lorries, for the way out. In the coat, an empty hand drops a man who trusts it. Quietly."),
            ],
            Cues =
            [
                new RadioCueDef("A lit hut east of the motor pool: their wash house") { Box = [-1000f, -1000f, 1000f, 1000f], NotBefore = 4f, Seen = true },
                new RadioCueDef("The wash house: a coat your size, and a key by the lockers") { Box = [58f, 75f, 71f, 87f], Seen = true },
                new RadioCueDef("The front hall is watched. The side door is kept locked") { Box = [90f, 48f, 126f, 80f], Seen = true },
            ],
            Loadout = [new LoadoutItem("halden_s"), new LoadoutItem("knife")],
            // The front hall is the officers' and the duty watch's: a soldier comes in by the side door.
            Restricted = ["hq.hall", "hq.strong", "hq.landing", "hq.upper", "hq.office", "hq.bedroom", "radio", "generator"],

            // The whole thing can be walked in a little over a minute by someone who knows it and drops
            // one man (measured by the second review's bot). A careful first run, waiting on patrols and
            // working the safe, is taken as four times that. Still a guess until Gavin sets a time.
            TargetSeconds = 270f,
            Objectives =
            [
                new ObjectiveDef("uniform", ObjectiveKind.Collect, "Get a uniform") { Targets = ["barracks.uniform"], Radio = "Gun away, head up. You're a soldier, not a tourist." },
                new ObjectiveDef("dossier", ObjectiveKind.Collect, "Take the dossier from the commandant's safe") { Targets = ["barracks.dossier"], Radio = "You have it. Now get out of there." },
                new ObjectiveDef("codes", ObjectiveKind.Collect, "Copy the code book in the radio hut") { Targets = ["barracks.codes"], From = "secret" },
                new ObjectiveDef("lights", ObjectiveKind.Disable, "Put out the three spotlights") { Targets = [.. Spotlights], From = "secret" },
                new ObjectiveDef("quiet", ObjectiveKind.Avoid, "Raise no alarm before the safe is open")
                {
                    Rule = AvoidRule.Alarm, Until = "dossier", From = "covert",
                },
                new ObjectiveDef("out", ObjectiveKind.Escape, "Get out beyond the wire") { Targets = beyond },
            ],
        };
    }
}
