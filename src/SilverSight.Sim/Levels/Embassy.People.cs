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
        b.Guard("sec.door", Hall, new Vector3(19.6f, 0f, 2f), FaceEast, Suit(Post("post.door", Hall, 19.6f, 2f, FaceEast)), "security");
        b.Guard("sec.stair", Hall, new Vector3(22f, 0f, 8.2f), FaceNorth,
            Suit(Post("post.stair", Hall, 22f, 8.2f, FaceNorth), Post("post.stair.far", Hall, 25.6f, 2.4f, FaceWest)), "security");

        // The ballroom and the terrace: one each, crossing them corner to corner.
        b.Guard("sec.ballroom", Ballroom, new Vector3(8.6f, 0f, 16.4f), FaceEast,
            Suit(Post("post.ballroom.nw", Ballroom, 8.6f, 16.4f, FaceEast), Post("post.ballroom.ne", Ballroom, 24.6f, 16.3f, FaceSouth)), "security");
        b.Guard("sec.terrace", Terrace, new Vector3(26.4f, 0f, 28.1f), FaceWest,
            Suit(Post("post.terrace.e", Terrace, 26.4f, 28.1f, FaceWest), Post("post.terrace.w", TerraceWest, 7.4f, 28.1f, FaceEast)), "security");

        // The garden: a uniformed man on a long round, out to the trees and back by the kitchen door.
        b.Guard("walk.garden", Garden, new Vector3(10f, 0f, 36.5f), FaceSouth, Uniformed(
            Post("post.garden.w", Garden, 10f, 36.5f, FaceSouth), Post("post.garden.s", Garden, 18f, 42f, FaceEast),
            Post("post.garden.e", "garden.east", 33.5f, 40f, FaceNorth), Post("post.garden.kitchen", "garden.side", 33.5f, 29.5f, FaceWest)), "soldier");

        // Below stairs: one in the service corridor, one in the lane.
        b.Guard("sec.service", ServiceCorridor, new Vector3(29.9f, 0f, 17.6f), FaceSouth,
            Suit(Post("post.service.n", ServiceCorridor, 29.9f, 17.6f, FaceSouth), Post("post.service.s", ServiceCorridor, 29.9f, 23.6f, FaceNorth)), "security");
        b.Guard("walk.lane", Lane, new Vector3(44f, CellarY, 9f), FaceSouth,
            Uniformed(Post("post.lane.n", Lane, 44f, 9f, FaceSouth, CellarY), Post("post.lane.s", Lane, 44f, 28.6f, FaceNorth, CellarY)), "soldier");

        // Upstairs: one the length of the gallery, one in the passage to the back stair, and the
        // ambassador's own man sat by the office door.
        b.Guard("sec.gallery", Gallery, new Vector3(9f, UpperY, 18.65f), FaceEast,
            Suit(Post("post.gallery.w", Gallery, 9f, 18.65f, FaceEast, UpperY), Post("post.gallery.e", Gallery, 37.5f, 18.65f, FaceWest, UpperY)), "security");
        b.Guard("sec.pass", "up.pass", new Vector3(26.35f, UpperY, 8f), FaceSouth,
            Suit(Post("post.pass.n", "up.pass", 26.35f, 8f, FaceSouth, UpperY), Post("post.pass.s", "up.pass", 26.35f, 15.6f, FaceNorth, UpperY)), "security");
        b.Guard("sec.office", Office, new Vector3(38.9f, UpperY, 15.9f), FaceWest,
            new GuardDef(GuardKind.Officer, [Post("post.office", Office, 38f, 15.9f, FaceWest, UpperY)]) { Seated = true }, "security");

        // What an alarm brings: three of the guard through the gate, then three up the lane.
        for (int i = 0; i < 3; i++)
        {
            b.Guard($"reserve.gate.{i + 1}", Gate, new Vector3(20.5f + i * 1.5f, 0f, -18.5f), FaceSouth, new GuardDef(i == 1 ? GuardKind.Officer : GuardKind.Soldier, Wave: 1, Hidden: true), "soldier");
            b.Guard($"reserve.lane.{i + 1}", LaneEnd, new Vector3(44.2f + i * 1.3f, CellarY, 34.5f), FaceNorth, new GuardDef(Wave: 2, Hidden: true), "soldier");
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
        Group(Ballroom, ("guest.b8", 24.4f, 17.6f, "guest_dark"), ("guest.b9", 25.4f, 18.6f, "evening_dress_red"));
        Group(Hall, ("guest.h1", 24.7f, 6.7f, "evening_dress"), ("guest.h2", 25.8f, 7.1f, "guest"));
        Group(Terrace, ("guest.t1", 14.6f, 30.4f, "guest"), ("guest.t2", 15.7f, 30.9f, "evening_dress_red"));

        // Sitting: two under the stair with two chairs free between them, two by the fire, three at the
        // table, one on the terrace, and the pianist.
        b.Seated("guest.s1", Ballroom, new Vector3(20.3f, 0f, 15.25f), FaceSouth, "guest");
        b.Seated("guest.s2", Ballroom, new Vector3(23.69f, 0f, 15.25f), FaceSouth, "guest_dark");
        b.Seated("pianist", Ballroom, new Vector3(9f, 0f, 18.5f), FaceWest, "guest");
        b.Person("violinist", Ballroom, new Vector3(8.4f, 0f, 21.4f), FaceEast, "guest_dark", FigureRole.Civilian);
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

        b.Pad(StartPad, Forecourt, new Vector3(22f, 0f, -9.6f), FaceSouth);
        b.Pad(HalcyonRig.StartPad, Forecourt, new Vector3(22f, 0f, -9.6f), FaceSouth);
    }

    private static void BuildMission(Plan plan) => plan.Builder.Mission = new MissionDef("Embassy")
    {
        Place = "An embassy residence. A reception",
        When = "2140 hours. Carriages at midnight",
        Briefing =
        [
            "The ambassador keeps a ledger of what has gone through the district and who was paid to look away. It is in the safe in his study, upstairs. Photograph it and leave it there: he must not know it has been read.",
            "You are on the list. Downstairs you are a guest, and a guest has no weapon and no business on the upper floor or below stairs. There are three ways up: the grand stair, the back stair off the pantry, and the trellis from the terrace.",
            "Leave by the gate as you came, or by the staff door to the lane.",
        ],
        Notes =
        [
            new DossierNote("hask", "You are a guest until someone has a reason to look twice. Mingle. Sit. Keep your hands empty. Their own men wear grey and do not drink. H."),
            new DossierNote("marsh", "The invitation is real. I had it printed twice. He keeps the combination where he can find it after brandy."),
            new DossierNote("quill", "One camera, twenty-four frames, the trigger is the shutter. One bug, for a telephone. A waiter's jacket hangs by the service door. Something heavier is behind the coats, if the evening goes that way."),
        ],
        Loadout = [new LoadoutItem("camera")],
        Kit = [ItemKind.Camera, ItemKind.Bug],
        PassengerCover = true,
        CoverName = "GUEST",
        UniformName = "WAITER",
        Restricted = [.. plan.Upstairs, .. plan.BelowStairs],
        UniformRestricted = [.. plan.Upstairs],

        // A first guess: nobody has played it.
        TargetSeconds = 540f,
        Objectives =
        [
            new ObjectiveDef("ledger", ObjectiveKind.Use, "Photograph the ledger in the study safe") { Targets = [Ledger], Radio = "That is the ledger. Close the safe and leave like a guest." },
            new ObjectiveDef("phone", ObjectiveKind.Use, "Bug the ambassador's telephone") { Targets = [Phone], From = "secret" },
            new ObjectiveDef("guests", ObjectiveKind.Avoid, "Minimise casualties among guests and staff") { Rule = AvoidRule.CivilianDeaths, Allowed = [5, 3, 0] },
            new ObjectiveDef("unchallenged", ObjectiveKind.Avoid, "Never be challenged") { Rule = AvoidRule.Challenged, From = "covert" },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Leave the embassy") { Targets = [Gate, LaneEnd] },
        ],
    };
}
