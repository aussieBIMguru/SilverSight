using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is at the house tonight: marksmen over the gardens, men with torches and two with dogs in them, a night watch
// indoors, three guests asleep, and the Meridian's own people underneath. Every number of them is a first guess.
public static partial class Mansion
{
    /// <summary>The marksmen: four on every clearance, a fifth from Secret Agent and a sixth on Covert.</summary>
    public static IReadOnlyList<string> Snipers { get; } = ["sniper.roof.w", "sniper.roof.e", "sniper.balcony", "sniper.leads", "sniper.folly", "sniper.hide"];

    /// <summary>The guests asleep upstairs.</summary>
    public static IReadOnlyList<string> Sleepers { get; } = ["guest.north", "guest.east", "guest.west"];

    /// <summary>Where a guest who is woken runs to: the head of the stairs, and then the front door.</summary>
    private const string StairHead = "guests.stairs", FrontDoor = "guests.out";

    /// <summary>Which side of the bed each gets out of: the south, clear of the tables.</summary>
    private static SleeperDef[] Beds => [new(Sleepers[0], new Vector3(1.65f, UpperY, 4.98f), FaceSouth), new(Sleepers[1], new Vector3(42.35f, UpperY, 16.98f), FaceSouth), new(Sleepers[2], new Vector3(1.65f, UpperY, 15.98f), FaceSouth)];

    /// <summary>The cameras over the upper landing, and the box in the security room that feeds them.</summary>
    public static IReadOnlyList<string> Cameras { get; } = ["cam.landing.n", "cam.landing.s", "cam.landing.e"];

    /// <summary>How far anybody at the house sees by night, in metres: not from the canal to the attic's window. A first guess.</summary>
    public const float NightSightMetres = 24f;

    /// <summary>How bright somebody has to be to be seen as lit, and how dim to be in the dark: the gardens are drawn brighter than a night is, so that the player can see them. SHIPYARD's numbers.</summary>
    public const float SeenDarkBelow = 0.36f, SeenLitAbove = 0.61f;

    /// <summary>How long a marksman here aims before he fires, and what it does: time to fire first, or to get down. First guesses.</summary>
    public const float MarksmanAimSeconds = 2.4f, MarksmanDamage = 38f;

    /// <summary>A marksman's health beside another man's: one round from the rifle in the body is enough on every clearance.</summary>
    public const float MarksmanHealth = 0.75f;

    private static readonly string[] StudyLandings = ["land.study.1", "land.study.2"];

    private const string FromSecret = "secret", FromCovert = "covert", Outdoors = "guard", House = "security", Below = "guard";
    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    /// <summary>The two dogs. Both are out on every clearance.</summary>
    private static DogDef[] Kennel => [new DogDef("bruno", "handler.1") { Ground = ScentGround }, new DogDef("duchess", "handler.2") { Ground = ScentGround }];

    private static void BuildPeople(LevelBuilder b)
    {
        (string Room, float X, float Z, string From)[] posts =
        [
            (RoofWest, 2f, 31.2f, "agent"), (RoofEast, 40f, 31.2f, "agent"), (Balcony, 24.6f, 33f, "agent"), (Leads, 9.6f, 34.2f, "agent"), (Folly, 51f, 37.2f, FromSecret), (Hide, -8f, 34.2f, FromCovert),
        ];
        for (int i = 0; i < posts.Length; i++)
        {
            (string room, float x, float z, string from) = posts[i];
            b.Guard(Snipers[i], room, On(b, room, x, z), FaceSouth, new GuardDef(Dummy: true) { Nest = new NestDef(NestKind.Sniper) { DarkAbove = 0.4f, WokenSeconds = 6f, AimSeconds = MarksmanAimSeconds, Damage = MarksmanDamage }, From = from, Health = MarksmanHealth }, Outdoors);
        }

        // The gardens. The first dog goes round the north side, where the arbour is; the second has the south.
        Man(b, "handler.1", GardenNorth, (17f, 47f), FaceWest, "agent", Outdoors, true, (GardenNorthWest, 0f, 53f, FaceSouth), (GardenNorthWest, 6f, 38f, FaceEast), (GardenNorth, 28f, 41f, FaceSouth));
        Man(b, "handler.2", GardenSouthEast, (42f, 68f), FaceNorth, "agent", Outdoors, true, (GardenSouthEast, 42f, 63.4f, FaceNorth), (GardenSouthWest, 6f, 63.4f, FaceNorth), (GardenSouthWest, 6f, 72f, FaceWest));
        Man(b, "torch.s", GardenSouth, (17f, 63.4f), FaceNorth, "agent", Outdoors, true, (GardenSouth, 28f, 63.4f, FaceSouth));
        Man(b, "torch.e", GardenNorthEast, (40f, 54f), FaceSouth, "agent", Outdoors, true, (GardenNorthEast, 50f, 42f, FaceWest));
        Man(b, "torch.t", TerraceEast, (38f, 36f), FaceSouth, "agent", Outdoors, true, (TerraceWest, 14f, 36.4f, FaceSouth));

        // The attic and the upper floor: a smoker at the far end, one with his back to the sitting-room door and his hands to the fire, one who walks the landing, one at the screens, and more behind the doors.
        Man(b, "upper.walk", UpperNorth, (22f, 6.2f), FaceSouth, "agent", House, true, (UpperWest, 14f, 15f, FaceEast), (UpperSouth, 22f, 24f, FaceNorth), (UpperEast, 30f, 15f, FaceWest));
        Man(b, "security.watch", Security, (38f, 1.9f), FaceNorth, "agent", House, false);
        Man(b, "upper.second", UpperSouth, (18f, 24f), FaceWest, FromSecret, House, true, (Master, 21.6f, 29f, FaceSouth));
        Man(b, "security.second", Security, (40.4f, 9f), FaceWest, "agent", House, false);
        Man(b, "sitting.watch", Sitting, (2.5f, 23.6f), FaceWest, "agent", House, false);
        Man(b, "linen.watch", Linen, (38.3f, 28.8f), FaceSouth, FromSecret, House, false);
        Man(b, "attic.second", AtticNorth, (30.4f, 5.4f), FaceEast, FromCovert, House, true, (AtticNorth, 24.6f, 10.6f, FaceEast));
        Man(b, "attic.smoker", Attic, (37f, 26f), FaceEast, "agent", House, true, (Attic, 30f, 14.4f, FaceNorth));
        // Their feet are where they are put, and point the way they face: heads on the pillows.
        b.Pad(StairHead, UpperSouth, new Vector3(22f, UpperY, 23.4f), FaceNorth);
        b.Pad(FrontDoor, Vestibule, new Vector3(22f, 0f, 2.6f), FaceNorth);
        b.Asleep(Sleepers[0], BedNorth, new Vector3(1.65f, UpperY + 0.55f, 3.8f), FaceEast, "coat_man");
        b.Asleep(Sleepers[1], Guest, new Vector3(42.35f, UpperY + 0.55f, 15.8f), FaceWest, "coat_woman");
        b.Asleep(Sleepers[2], BedWest, new Vector3(1.65f, UpperY + 0.55f, 14.8f), FaceEast, "coat_woman");

        // The ground floor. They have shoes the floor knows.
        Man(b, "ground.walk", RingSouth, (18f, 23.8f), FaceEast, "agent", House, true, (RingEast, 30f, 15f, FaceWest), (RingNorth, 22f, 6.4f, FaceSouth), (RingWest, 14f, 14f, FaceEast));
        Man(b, "ground.second", RingWest, (13.4f, 8f), FaceEast, FromSecret, House, true, (RingWest, 14f, 21.6f, FaceEast));
        Man(b, "hall.watch", Foyer, (18.2f, 10.2f), FaceNorth, "agent", House, true, (Foyer, 26f, 10.2f, FaceNorth));
        Man(b, "gallery.watch", Gallery, (41f, 9.4f), FaceWest, "agent", House, true, (Gallery, 42f, 3f, FaceWest));
        Man(b, "butler", Dining, (38.4f, 18f), FaceNorth, "agent", House, false, (Pantry, 35f, 22f, FaceSouth));
        Man(b, "kitchen.cook", Kitchen, (42.2f, 24f), FaceEast, "agent", House, false);
        Man(b, "servants.watch", Servants, (33.2f, 27.6f), FaceEast, "agent", House, false);
        Man(b, "salon.watch", Salon, (20.6f, 26.4f), FaceSouth, "agent", House, true, (Salon, 14f, 29f, FaceSouth));
        Man(b, "morning.watch", Morning, (9f, 14.6f), FaceWest, "agent", House, true, (Morning, 9.6f, 19.4f, FaceSouth));

        // Two together, round and round the benches in the greenhouse (Gavin: "maybe add a patrol of 2x guards in the greenhouse area").
        Man(b, "greenhouse.1", Greenhouse, (3f, 26.8f), FaceWest, "agent", House, true, (Greenhouse, 3f, 33f, FaceSouth), (Greenhouse, 9f, 33f, FaceSouth));
        Man(b, "greenhouse.2", Greenhouse, (3f, 24.6f), FaceWest, "agent", House, false, (Greenhouse, 3f, 31.2f, FaceSouth), (Greenhouse, 6.6f, 33.2f, FaceSouth));
        Man(b, "study.clerk", Study, (5.8f, 7.6f), FaceNorth, "agent", House, false, (Study, 9f, 9.4f, FaceEast));
        Man(b, "gun.watch", GunRoom, (28.4f, 1.8f), FaceNorth, FromSecret, House, false);

        // Underneath.
        Man(b, "cellar.watch", Cellar, (11.6f, 20.8f), FaceSouth, "agent", Below, false, (Cellar, 2f, 20.8f, FaceSouth));
        Man(b, "crates.watch", Crates, (8f, 24.4f), FaceEast, "agent", Below, false, (Crates, 5.4f, 29.6f, FaceNorth));
        Man(b, "spine.watch", Spine, (15.5f, 6f), FaceNorth, "agent", Below, false, (Spine, 15.5f, 30f, FaceSouth));
        Man(b, "ops.1", Operations, (22f, 6f), FaceNorth, "agent", Below, false);
        Man(b, "ops.2", Operations, (27.4f, 9f), FaceWest, "agent", Below, false, (Quarters, 34f, 9f, FaceSouth));
        Man(b, "stores.1", Stores, (30f, 19.4f), FaceEast, "agent", Below, false, (Stores, 24.6f, 15.6f, FaceNorth));
        Man(b, "signals.1", Signals, (4.4f, 6.3f), FaceNorth, "agent", Below, false);
        Man(b, "signals.2", Signals, (9f, 8.4f), FaceSouth, FromSecret, Below, false, (Signals, 11.4f, 6f, FaceNorth));
        Man(b, "ops.3", Operations, (20f, 11.6f), FaceSouth, FromSecret, Below, false);
        Man(b, "quarters.2", Quarters, (38f, 20f), FaceSouth, FromSecret, Below, false);
        Man(b, "quarters.1", Quarters, (36.6f, 10.8f), FaceSouth, "agent", Below, false);
        Man(b, "table.1", TableRoom, (35.6f, 30.4f), FaceEast, "agent", Below, false, (TableRoom, 20f, 30.4f, FaceSouth));

        // Who comes when the alarm goes: two from the front door, two more from the linen room above, and two by the study's windows once the player is in there.
        for (int i = 0; i < 2; i++)
        {
            b.Guard($"alarm.first.{i + 1}", Vestibule, new Vector3(19.4f + i * 5f, 0f, 1.2f), FaceSouth, new GuardDef(Wave: 1, Hidden: true), House);
            b.Guard($"alarm.second.{i + 1}", Linen, new Vector3(42.4f, UpperY, 25f + i * 3f), FaceWest, new GuardDef(Wave: 2, Hidden: true) { From = FromSecret }, House);
            b.Pad(StudyLandings[i], Study, new Vector3(StudyWindows[i] + 0.8f, 0f, 2.4f), FaceSouth);
            b.Guard($"window.{i + 1}", Study, new Vector3(StudyWindows[i] + 0.8f, 0f, 2.4f), FaceSouth, new GuardDef(Wave: SiegeDef.FirstWave, Hidden: true), House);
        }
    }

    /// <summary>A man at a place, walking on to others and round again if he has any.</summary>
    private static void Man(LevelBuilder b, string id, string room, (float X, float Z) at, float yaw, string from, string outfit, bool torch, params (string Room, float X, float Z, float Yaw)[] round)
    {
        List<string> route = [$"post.{id}.0"];
        b.Pad(route[0], room, On(b, room, at.X, at.Z), yaw);
        for (int i = 0; i < round.Length; i++)
        {
            route.Add($"post.{id}.{i + 1}");
            b.Pad(route[^1], round[i].Room, On(b, round[i].Room, round[i].X, round[i].Z), round[i].Yaw);
        }

        b.Guard(id, room, On(b, room, at.X, at.Z), yaw, new GuardDef(id == "butler" ? GuardKind.Officer : GuardKind.Soldier, [.. route]) { From = from, Torch = torch }, outfit);
    }

    private static Vector3 On(LevelBuilder b, string room, float x, float z) => new(x, b.RoomOf(room)?.FloorY ?? 0f, z);
}
