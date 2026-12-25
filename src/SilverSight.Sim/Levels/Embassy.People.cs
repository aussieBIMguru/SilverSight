using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is at the reception, and what you are there to do. House security is in plain grey suits and
// carries pistols; the embassy's own guard is in uniform out of doors. Everyone else is a guest or staff,
// and none of them is your enemy.
public static partial class Embassy
{
    /// <summary>The way someone at one point faces to look at another, in degrees.</summary>
    private static float Towards(Vector3 from, Vector3 to) => MathF.Atan2(-(to.X - from.X), -(to.Z - from.Z)) * 180f / MathF.PI;

    private static void BuildPeople(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        GuardDef Suit(params string[] route) => new(GuardKind.Officer, route);
        GuardDef Uniformed(params string[] route) => new(GuardKind.Soldier, route);
        string Post(string id, string room, float x, float z, float yaw, float y = 0f)
        {
            b.Pad(id, room, new Vector3(x, y, z), yaw);
            return id;
        }

        // The drive: two at the gate who talk, and one who walks the front of the house.
        b.Guard("gate.a", Forecourt, new Vector3(20.3f, 0f, -12.6f), FaceEast, Uniformed(Post("post.gate.a", Forecourt, 20.3f, -12.6f, FaceEast)) with { ChatsWith = "gate.b" }, "soldier");
        b.Guard("gate.b", Forecourt, new Vector3(23.7f, 0f, -12.6f), FaceWest, Uniformed(Post("post.gate.b", Forecourt, 23.7f, -12.6f, FaceWest)) with { ChatsWith = "gate.a" }, "soldier");
        b.Guard("walk.front", Forecourt, new Vector3(13f, 0f, -3f), FaceEast,
            Uniformed(Post("post.front.w", Forecourt, 13f, -3f, FaceEast), Post("post.front.e", Forecourt, 31f, -3f, FaceWest)), "soldier");

        // The hall: one by the door, and one whose round takes him from the foot of the stair to the door and back.
        b.Guard("sec.door", Hall, new Vector3(18.2f, 0f, 1.3f), FaceEast, Suit(Post("post.door", Hall, 18.2f, 1.3f, FaceEast)), "security");
        b.Guard("sec.stair", Hall, new Vector3(22f, 0f, 8.2f), FaceNorth,
            Suit(Post("post.stair", Hall, 22f, 8.2f, FaceNorth), Post("post.stair.far", Hall, 25.6f, 2.4f, FaceWest)), "security");

        // The ballroom and the terrace: one each, crossing them corner to corner.
        b.Guard("sec.ballroom", Ballroom, new Vector3(8.6f, 0f, 16.4f), FaceEast,
            Suit(Post("post.ballroom.nw", Ballroom, 8.6f, 16.4f, FaceEast), Post("post.ballroom.ne", Ballroom, 24.6f, 16.3f, FaceSouth)), "security");
        // His east post is well short of the trellis, and he turns his back on it there.
        b.Guard("sec.terrace", Terrace, new Vector3(20.6f, 0f, 28.4f), FaceWest,
            Suit(Post("post.terrace.e", Terrace, 20.6f, 28.4f, FaceWest), Post("post.terrace.w", TerraceWest, 7.4f, 28.4f, FaceSouth)), "security");

        // The garden: a uniformed man on a long round, out to the trees and back by the kitchen door.
        b.Guard("walk.garden", Garden, new Vector3(10f, 0f, 36.5f), FaceSouth, Uniformed(
            Post("post.garden.w", Garden, 10f, 36.5f, FaceSouth), Post("post.garden.s", Garden, 18f, 42f, FaceEast),
            Post("post.garden.e", "garden.east", 33.5f, 41f, FaceEast)), "soldier");

        // Below stairs: one whose round is the kitchen and the service corridor, one in the lane. The
        // kitchen is watched: a guest in it is asked to leave, a waiter is not looked at.
        b.Guard("sec.service", Kitchen, new Vector3(33f, 0f, 24.8f), FaceNorth,
            Suit(Post("post.service.kitchen", Kitchen, 33f, 24.8f, FaceNorth), Post("post.service.n", ServiceCorridor, 29.9f, 16.4f, FaceSouth)), "security");
        b.Guard("walk.lane", Lane, new Vector3(44f, CellarY, 9f), FaceSouth,
            Uniformed(Post("post.lane.n", Lane, 44f, 9f, FaceSouth, CellarY), Post("post.lane.s", Lane, 44f, 28.6f, FaceNorth, CellarY)), "soldier");

        // Upstairs: one the length of the gallery, one in the passage to the back stair, and the
        // ambassador's own man sat by the office door.
        // The gallery man walks its length. At the office end he stands looking at the office door, not
        // back down the gallery; that, and the dark at the study's end, is what gives a patient
        // intruder their minute.
        b.Guard("sec.gallery", Gallery, new Vector3(9f, UpperY, 18.65f), FaceEast,
            Suit(Post("post.gallery.w", Gallery, 9f, 18.65f, FaceEast, UpperY), Post("post.gallery.e", Gallery, 37.5f, 18.65f, FaceNorth, UpperY)), "security");

        // One at the head of the grand stair, watching it: the stair is the way that is watched.
        b.Guard("sec.pass", Landing, new Vector3(22f, UpperY, 15.6f), FaceNorth, Suit(Post("post.landing", Landing, 22f, 15.6f, FaceNorth, UpperY)), "security");

        // The ambassador's own man, in the office with the wireless and his back to both doors.
        b.Guard("sec.office", Office, new Vector3(38.7f, UpperY, 13.6f), FaceEast,
            new GuardDef(GuardKind.Officer, [Post("post.office", Office, 37.7f, 13.6f, FaceEast, UpperY)]) { Seated = true }, "security");

        // What an alarm brings: three of the guard through the gate, then three up the lane.
        for (int i = 0; i < 3; i++)
        {
            b.Guard($"reserve.gate.{i + 1}", Lodge, new Vector3(14.4f + i * 1.4f, 0f, -17.2f), FaceEast, new GuardDef(i == 1 ? GuardKind.Officer : GuardKind.Soldier, Wave: 1, Hidden: true), "soldier");
            b.Guard($"reserve.lane.{i + 1}", Shed, new Vector3(50.4f, CellarY, 23.4f + i * 1.4f), FaceWest, new GuardDef(Wave: 2, Hidden: true), "soldier");
        }

        // Guests in twos and threes, each turned to the others. The ambassador is in the middle of the ballroom.
        void Group(string room, params (string Id, float X, float Z, string Outfit)[] people)
        {
            Vector3 middle = Vector3.Zero;
            foreach ((string _, float x, float z, string _) in people)
            {
                middle += new Vector3(x, 0f, z) / people.Length;
            }

            foreach ((string id, float x, float z, string outfit) in people)
            {
                Vector3 at = new(x, 0f, z);
                b.Person(id, room, at, Towards(at, middle), outfit, FigureRole.Civilian);
            }
        }

        Group(Ballroom, ("guest.b1", 11f, 18f, "guest"), ("guest.b2", 12.3f, 18.3f, "evening_dress"), ("guest.b3", 11.6f, 19.5f, "guest_dark"));
        Group(Ballroom, ("ambassador", 16f, 20.2f, "guest_dark"), ("guest.b4", 17.2f, 20.7f, "evening_dress_red"), ("guest.b5", 15.8f, 21.5f, "guest"));
        Group(Ballroom, ("guest.b6", 21.5f, 22.4f, "evening_dress"), ("guest.b7", 22.7f, 22.9f, "guest"));
        Group(Ballroom, ("guest.b8", 23f, 19.2f, "guest_dark"), ("guest.b9", 24f, 19.9f, "evening_dress_red"));
        Group(Hall, ("guest.h1", 24.7f, 6.7f, "evening_dress"), ("guest.h2", 25.8f, 7.1f, "guest"));
        Group(Terrace, ("guest.t1", 14.6f, 30.4f, "guest"), ("guest.t2", 15.7f, 30.9f, "evening_dress_red"));

        // Sitting: two under the stair with two chairs free between them, two by the fire, three at the
        // table, one on the terrace, and the pianist.
        b.Seated("guest.s1", Ballroom, new Vector3(20.3f, 0f, 15.25f), FaceSouth, "guest");
        b.Seated("guest.s2", Ballroom, new Vector3(23.69f, 0f, 15.25f), FaceSouth, "guest_dark");
        b.Seated("pianist", Ballroom, new Vector3(9f, Dais, 18.5f), FaceWest, "guest");
        b.Person("violinist", Ballroom, new Vector3(8.4f, Dais, 21.4f), FaceEast, "guest_dark", FigureRole.Civilian);
        b.Seated("guest.f1", Smoking, new Vector3(9f, 0f, 8.6f), FaceSouth, "guest_dark");
        b.Seated("guest.f2", Smoking, new Vector3(10.4f, 0f, 11.4f), FaceNorth, "guest");
        b.Seated("guest.d1", Dining, new Vector3(33.7f, 0f, 3.6f), FaceEast, "guest");
        b.Seated("guest.d2", Dining, new Vector3(37.3f, 0f, 5.8f), FaceWest, "guest_dark");
        b.Seated("guest.d3", Dining, new Vector3(33.7f, 0f, 8f), FaceEast, "guest_dark");
        b.Seated("guest.t3", TerraceWest, new Vector3(7.9f, 0f, 29.5f), FaceEast, "guest");

        // Staff: waiters at the buffet and the sideboard, the cloakroom attendant, and two in the kitchen.
        b.Person("waiter.buffet", Ballroom, new Vector3(22.5f, 0f, 25.3f), FaceNorth, "waiter", FigureRole.Civilian);
        b.Person("waiter.dining", Dining, new Vector3(32.6f, 0f, 1.4f), FaceSouth, "waiter", FigureRole.Civilian);
        b.Person("attendant", Cloakroom, new Vector3(12.2f, 0f, 2f), FaceEast, "waiter", FigureRole.Civilian);
        b.Person("cook", Kitchen, new Vector3(38.5f, 0f, 17.4f), FaceEast, "coat_man", FigureRole.Civilian);
        b.Person("maid", Kitchen, new Vector3(33.4f, 0f, 20f), FaceEast, "coat_woman", FigureRole.Civilian);

        // Where people run to from a fright: the far corners of the garden and the drive, the ends of
        // the dining room and the smoking room. Out of the room, not down on its floor.
        (string Id, string Room, float X, float Z)[] refuges =
        [
            ("refuge.drive.w", Forecourt, 9f, -10f), ("refuge.drive.e", Forecourt, 37f, -10f), ("refuge.garden.w", Garden, 8f, 44.6f),
            ("refuge.garden.e", "garden.east", 36f, 44f), ("refuge.dining", Dining, 38.6f, 1.6f), ("refuge.smoking", Smoking, 7.2f, 12.6f),
        ];
        foreach ((string id, string room, float x, float z) in refuges)
        {
            b.Pad(id, room, new Vector3(x, 0f, z), FaceNorth);
        }

        b.Pad(StartPad, Forecourt, new Vector3(22f, 0f, -9.6f), FaceSouth);
        b.Pad(HalcyonRig.StartPad, Forecourt, new Vector3(22f, 0f, -9.6f), FaceSouth);
    }

    /// <summary>The pads frightened people make for.</summary>
    private static readonly string[] Refuges = ["refuge.drive.w", "refuge.drive.e", "refuge.garden.w", "refuge.garden.e", "refuge.dining", "refuge.smoking"];

    private static void BuildMission(Plan plan) => plan.Builder.Mission = new MissionDef("Embassy")
    {
        Place = "An embassy residence. A reception",
        When = "2140 hours. Carriages at midnight",
        Briefing =
        [
            "The dossier's money runs through one embassy. Its ambassador keeps a ledger of what has gone through the district and who was paid to look away, and tonight he gives a reception with it locked in his study upstairs.",
            "You are on the guest list. Photograph the ledger and leave it where it lies: the less he knows of tonight, the longer it is worth having. A guest carries nothing and has no business off the ground floor.",
        ],
        Notes =
        [
            new DossierNote("ellery", "Bring the photographs to me, and to nobody else until I have read them. There are names in that ledger that could hurt people who do not deserve it. Do enjoy the party. E."),
            new DossierNote("hask", "You are a guest until someone has a reason to look twice. Stand where you like downstairs and keep your hands empty. Their own men wear grey and do not drink. Found where a guest should not be, you will be asked to leave, once. H."),
            new DossierNote("marsh", "The invitation is real. I had it printed twice. Black tie suits you. I had the seams let out where it counts: under the holster."),
            new DossierNote("quill", "One camera: hold it on the ledger, there are a good many pages. One bug, for a telephone, if you are asked. They have cameras of their own upstairs. No sidearm on the list, though I am told a house like that keeps something behind the coats. The last camera went to a wedding with Pemberton."),
        ],
        Cues =
        [
            new RadioCueDef("The grand stair is watched. There are other ways up") { Rooms = [Hall], Seen = true },
            new RadioCueDef("A waiter's jacket hangs inside the service door") { Rooms = [Ballroom], Seen = true },
            new RadioCueDef("The back stair, off the pantry, is the staff's") { Rooms = [Pantry, Dining], Seen = true },
            new RadioCueDef("A trellis at one end of the terrace, old ivy at the other") { Rooms = [Terrace, TerraceWest, Garden], Seen = true },
            new RadioCueDef("He keeps the safe's numbers here, where the brandy is") { Rooms = [Smoking], Seen = true },
            new RadioCueDef("Something heavier is behind the coats") { Rooms = [Cloakroom], Seen = true },
            new RadioCueDef("Their cameras upstairs are fed from a box in the wine cellar") { Rooms = [Kitchen, ServiceCorridor, WineCellar], Seen = true },
            new RadioCueDef("The study is kept locked. Its key is on his office desk") { Rooms = [Gallery, Landing, BackLanding, Balcony, BalconyWest], Seen = true },
        ],
        Loadout = [new LoadoutItem("camera")],
        Kit = [ItemKind.Camera, ItemKind.Bug],
        PassengerCover = true,
        CrowdCover = true,
        CoverName = "GUEST",
        UniformName = "WAITER",
        UniformTaken = "WAITER'S JACKET: THE STAFF'S ROOMS ARE YOURS",
        Restricted = [.. plan.Upstairs, .. plan.BackStair, .. plan.BelowStairs],
        UniformRestricted = [.. plan.Upstairs],
        FleeTo = Refuges,
        SmallTalk = SmallTalk,

        // Measured (EmbassyCovertTests): a scripted player who runs between waits does all of Covert in
        // 140 s by the back stair and 147 s by the trellis. A person is slower on their feet: 200.
        TargetSeconds = 200f,
        Objectives =
        [
            new ObjectiveDef("ledger", ObjectiveKind.Use, "Photograph the ledger in the study safe") { Targets = [Ledger], Radio = "That is the ledger. Now leave like a guest." },
            new ObjectiveDef("phone", ObjectiveKind.Use, "Bug the ambassador's telephone") { Targets = [Phone], From = "secret" },
            new ObjectiveDef("guests", ObjectiveKind.Avoid, "Minimise casualties among guests and staff") { Rule = AvoidRule.CivilianDeaths, Allowed = [5, 3, 0] },
            new ObjectiveDef("unchallenged", ObjectiveKind.Avoid, "Never be challenged") { Rule = AvoidRule.Challenged, From = "covert" },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Leave the embassy") { Targets = [Gate, LaneEnd] },
        ],
    };
}
