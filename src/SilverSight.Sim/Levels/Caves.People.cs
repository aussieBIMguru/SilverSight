using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is here, and what you are here to do. The volcano's garrison in grey and steel helmets: a shore
// watch on the beach, a post in each big chamber, men with torches walking the ways between, and
// parties who come down the tunnels at you as you get on.
public static partial class Caves
{
    /// <summary>
    /// How far the garrison see, in metres: it is dark, and they are used to it. Eased after Gavin's first
    /// play (25 Dec 2026, on Agent: "Guards seemed to be abld to spot me quite easily"): 28 → 22, which
    /// in the dark is five and a half metres. Still a guess.
    /// </summary>
    public const float DarkSightMetres = 22f;

    /// <summary>
    /// How much further than that they see someone whose torch is lit: 1.6 (the usual) → 1.1. A standing
    /// player's torch was seen at 45 m, which is across any chamber here and down most of a tunnel; now
    /// it is 24 m. A second guess.
    /// </summary>
    public const float TorchSeenScale = 1.1f;

    /// <summary>
    /// How much longer than usual they take to notice someone, anywhere in their view and at its edge:
    /// half as long again, and half as long again on top of that at the edge. Second guesses.
    /// </summary>
    public const float SlowNoticeScale = 1.5f, SlowEdgeScale = 1.5f;

    /// <summary>How much of a footstep carries here: rock and water give everything back. A first guess.</summary>
    public const float EchoStepScale = 1.15f;

    /// <summary>How many charges are issued: the rockfall and the door.</summary>
    public const int ChargesIssued = 2;

    /// <summary>
    /// The waves of the parties who come for you: into the sea cave from the gallery, along the gallery
    /// from its far end, over the chasm once the rockfall is down, down from the crystal chamber, and
    /// twice out of the garrison's hatch while the door's fuse burns.
    /// </summary>
    public const int PartyCave = 3, PartyGallery = 4, PartyChasm = 5, PartyCrystal = 6, PartyDoor = 7, PartyDoorAgain = 8;

    /// <summary>Seconds after the door's charge is set that each party comes out of the hatch. First guesses.</summary>
    public const float DoorPartySeconds = 4f, DoorPartyAgainSeconds = 24f;

    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    private static void BuildPeople(Site s)
    {
        LevelBuilder b = s.Builder;
        GuardDef Soldier(params string[] route) => new(GuardKind.Soldier, route);
        GuardDef Torch(params string[] route) => new(GuardKind.Soldier, route) { Torch = true };

        string Post(string id, float x, float z, float yaw)
        {
            b.Pad(id, s.At(x, z, id), s.On(x, z), yaw);
            s.Kept.Add(new Vector2(x, z));
            return id;
        }

        void Man(string id, float x, float z, float yaw, GuardDef guard)
        {
            s.Kept.Add(new Vector2(x, z));
            b.Guard(id, s.At(x, z, id), s.On(x, z), yaw, guard, guard.Kind == GuardKind.Officer ? "garrison_officer" : "garrison");
        }

        // 1. The shore watch: two at the fire with their backs to the sea, one walking the surf, one
        // under the signal lamp, one at the cave mouth.
        Man("shore.fire.a", 24f, 30f, FaceEast, Soldier(Post("post.fire.a", 24f, 30f, FaceEast)) with { ChatsWith = "shore.fire.b" });
        Man("shore.fire.b", 24.4f, 32.6f, FaceEast, Soldier(Post("post.fire.b", 24.4f, 32.6f, FaceEast), Post("post.fire.walk", 31.4f, 45.4f, FaceSouth)) with { ChatsWith = "shore.fire.a" });
        Man("shore.walk", 14f, 16f, FaceSouth, Torch(Post("post.surf.north", 14f, 15f, FaceEast), Post("post.surf.south", 14f, 29f, FaceEast)));
        Man("shore.lamp", 31f, 22f, FaceSouth, Soldier(Post("post.lamp", 31f, 22f, FaceSouth)));
        Man("shore.mouth", 37.4f, 34f, FaceWest, Soldier(Post("post.mouth", 37.4f, 34f, FaceWest)));

        // 2. The sea cave: two behind the sandbags, one at the jetty with a torch, one walking the
        // south side, one at the way on.
        Man("cave.post.a", 68.6f, 32.4f, FaceWest, Soldier(Post("post.cave.a", 68.6f, 32.4f, FaceWest)) with { ChatsWith = "cave.post.b" });
        Man("cave.post.b", 68.6f, 38f, FaceWest, Soldier(Post("post.cave.b", 68.6f, 38f, FaceWest)) with { ChatsWith = "cave.post.a" });
        Man("cave.jetty", 61f, 24f, FaceWest, Torch(Post("post.jetty.east", 62f, 24.4f, FaceWest), Post("post.jetty.west", 53.6f, 25f, FaceEast)));
        Man("cave.walk", 54f, 45f, FaceEast, Torch(Post("post.cave.sw", 53f, 45.6f, FaceEast), Post("post.cave.se", 73f, 47.4f, FaceWest)));
        Man("cave.east", 78f, 33.4f, FaceWest, Soldier(Post("post.cave.east", 78f, 33.4f, FaceWest)));

        // 3. The gallery: torches coming and going in the water, a man at the second bend, one before the rockfall.
        Man("gallery.a", 88.4f, 38f, FaceSouth, Torch(Post("post.gallery.a.north", 88.4f, 37f, FaceSouth), Post("post.gallery.a.south", 88.6f, 46f, FaceNorth)));
        Man("gallery.b", 101.5f, 40f, FaceSouth, Soldier(Post("post.gallery.b", 101.5f, 40f, FaceSouth)));
        Man("gallery.c", 106f, 30.6f, FaceEast, Torch(Post("post.gallery.c.west", 105.4f, 30.6f, FaceEast), Post("post.gallery.c.east", 114f, 30.6f, FaceWest)));

        // 4. The chasm: two in the hall, a torch along the west rim, three on the island, two beyond.
        Man("hall.a", 136f, 29f, FaceWest, Soldier(Post("post.hall.a", 136f, 29f, FaceWest)) with { ChatsWith = "hall.b" });
        Man("hall.b", 136.6f, 34.6f, FaceWest, Soldier(Post("post.hall.b", 136.6f, 34.6f, FaceWest)) with { ChatsWith = "hall.a" });
        Man("rim.west", 143.5f, 18f, FaceSouth, Torch(Post("post.rim.north", 143.5f, 17f, FaceSouth), Post("post.rim.south", 143.5f, 52f, FaceNorth)));
        Man("island.a", 156.6f, 24f, FaceWest, Soldier(Post("post.island.a", 156.6f, 24f, FaceWest)));
        Man("island.b", 156.6f, 39.4f, FaceWest, Soldier(Post("post.island.b", 156.6f, 39.4f, FaceWest)));
        Man("island.c", 157.4f, 20f, FaceSouth, Torch(Post("post.island.north", 157.4f, 19f, FaceSouth), Post("post.island.south", 157.4f, 53f, FaceNorth)));
        Man("rim.east.a", 170.6f, 41f, FaceWest, Soldier(Post("post.rim.east.a", 170.6f, 41f, FaceWest)));
        Man("rim.east.b", 171f, 52f, FaceWest, Soldier(Post("post.rim.east.b", 171f, 52f, FaceWest)));

        // 5. The crystal chamber: a post behind sandbags, a torch going round, a man in the north bay, their officer.
        Man("crystal.a", 198.6f, 41f, FaceWest, Soldier(Post("post.crystal.a", 198.6f, 41f, FaceWest)));
        Man("crystal.b", 204.4f, 52f, FaceWest, Soldier(Post("post.crystal.b", 204.4f, 52f, FaceWest)));
        Man("crystal.c", 185f, 30f, FaceSouth, Torch(Post("post.crystal.nw", 185f, 29f, FaceSouth), Post("post.crystal.sw", 185f, 56f, FaceEast), Post("post.crystal.se", 205f, 56f, FaceNorth)));
        Man("crystal.d", 195f, 23f, FaceSouth, Soldier(Post("post.crystal.d", 195f, 23f, FaceSouth)));
        b.Pad("post.officer", s.At(205.6f, 38.6f, "post.officer"), s.On(205.6f, 38.6f), FaceWest);
        s.Kept.Add(new Vector2(205.6f, 38.6f));
        b.Guard("crystal.officer", s.At(205.6f, 38.6f, "crystal.officer"), s.On(205.6f, 38.6f), FaceWest, new GuardDef(GuardKind.Officer, ["post.officer"]), "garrison_officer");

        // 6. The door: two behind the sandbags, one behind the pillar, a torch across the back.
        Man("door.a", 231.4f, 34f, FaceWest, Soldier(Post("post.door.a", 231.4f, 34f, FaceWest)));
        Man("door.b", 231.4f, 46.2f, FaceWest, Soldier(Post("post.door.b", 231.4f, 46.2f, FaceWest)));
        Man("door.c", 229.6f, 39f, FaceWest, Soldier(Post("post.door.c", 229.6f, 39f, FaceWest)));
        Man("door.d", 220.6f, 31f, FaceSouth, Torch(Post("post.door.d.north", 220.6f, 30f, FaceSouth), Post("post.door.d.south", 220.6f, 52f, FaceNorth)));

        // The parties: nowhere until they set out (BuildMission), then they appear here, round a bend
        // from where you are, and come for you.
        (int Wave, (float X, float Z)[] At)[] parties =
        [
            (PartyCave, [(88f, 44.4f), (89.4f, 41f), (87.4f, 38.6f)]),
            (PartyGallery, [(107f, 30f), (110f, 31.6f), (113f, 30f)]),
            (PartyChasm, [(170f, 50f), (171.6f, 46.6f), (169.6f, 37f), (172.4f, 54f)]),
            (PartyCrystal, [(183.2f, 31.5f), (183.4f, 34.6f), (183.2f, 54.6f)]),
            (PartyDoor, [(230f, 15f), (231.6f, 16.6f), (233f, 15.2f), (229f, 16.8f)]),
            (PartyDoorAgain, [(230.4f, 16.4f), (232f, 15f), (229.2f, 15.2f), (233f, 16.8f)]),
        ];
        foreach ((int wave, (float X, float Z)[] at) in parties)
        {
            for (int i = 0; i < at.Length; i++)
            {
                Man($"party.{wave}.{i + 1}", at[i].X, at[i].Z, FaceWest, new GuardDef(Wave: wave, Hidden: true) { Torch = i == 0 });
            }
        }
    }

    private static void BuildMission(Site s)
    {
        LevelBuilder b = s.Builder;
        LoadoutItem[] loadout = [new("kolt_varga_74"), new("halden_s"), new("knife"), new("grenade", 4), new("detonator")];
        b.Mission = new MissionDef("Caves")
        {
            Place = "A beach under the volcano",
            When = "0210 hours. A low moon",
            Briefing =
            [
                "The tower's books put the base under this mountain, and its supplies come in by sea. You go ashore on the black beach on its north side, where the boats land, and go in the way the stores go.",
                "There is a shore watch on the beach with a signal lamp. Beyond the cliff a sea cave runs back to a flooded gallery, a chasm, a chamber the surveyors called the crystal room, and then a steel door: the back of the base. It is one way all the way, and it is held.",
                "The tide turns as you go in, and it fills the sea cave and the gallery to the roof. There is no coming back that way. Two charges: one for whatever is in your way, one for the door. The door's has a long fuse. Set it, keep them off it, and go through when it has gone.",
                "At Secret Agent clearance and above: photograph the manifest at the landing stage in the sea cave. At Covert Agent clearance: the shore watch must not light their signal lamp. It is lit by their alarm. Put it out before anyone rings one.",
            ],
            Notes =
            [
                new DossierNote("marsh", "I have typed this one myself, on my own machine, and burnt the ribbon. Nobody here knows where you are tonight but me. Mind the tide; I looked it up. O."),
                new DossierNote("quill", "One torch, clipped to your collar so both hands are free. It lights itself when you go in under the rock, and it is out while you crouch. They will see it as far as you see by it. Two charges. The detonator is for the first; the second I have given forty-five seconds of fuse, because that door will not notice anything smaller and you will want to be elsewhere. One camera. It is not waterproof. Nor are you."),
            ],
            Loadout = loadout,
            Kit = [.. Enumerable.Repeat(ItemKind.Charge, ChargesIssued), ItemKind.Camera],
            // On under the rock from the first step in, out under the moon, and out while you crouch: no switch (R29). Softer than it was, so
            // that what is near is lit and not burnt white.
            Torch = new TorchDef { StartsOn = true, DousedCrouching = true, OutUnderSky = true, Colour = new Vector3(1.3f, 1.24f, 1.08f), RangeMetres = 34f, ConeDegrees = 36f, SeenScale = TorchSeenScale },
            Senses = new SensesDef { SightMetres = DarkSightMetres, StepNoiseScale = EchoStepScale, NoticeTimeScale = SlowNoticeScale, EdgeTimeScale = SlowEdgeScale },

            // A first guess: twelve minutes for someone who fights the whole way and does not stop to look.
            TargetSeconds = 720f,
            Parties =
            [
                new PartyDef(PartyCave) { Box = [50f, 22f, 64f, 50f], Call = "MORE OF THEM, OUT OF THE GALLERY" },
                new PartyDef(PartyGallery) { Box = [91f, 43f, 99f, 48f], Call = "TORCHES COMING DOWN THE GALLERY" },
                new PartyDef(PartyChasm) { After = "rockfall", AfterSeconds = 4f, Call = "THEY HEARD THAT: THEY ARE COMING OVER THE CHASM" },
                new PartyDef(PartyCrystal) { Box = [ChasmWestX1, 16f, ChasmEastX0, 56f], Call = "MORE OF THEM, DOWN FROM THE CRYSTAL" },
                new PartyDef(PartyDoor) { After = "fuse", AfterSeconds = DoorPartySeconds, Call = "THE GARRISON ARE COMING OUT: KEEP THEM OFF THE CHARGE" },
                new PartyDef(PartyDoorAgain) { After = "fuse", AfterSeconds = DoorPartyAgainSeconds, Call = "MORE OF THEM, OUT OF THE HATCH" },
            ],
            Cues =
            [
                new RadioCueDef("You are ashore. Their fire is ahead of you.") { Box = [0f, 10f, 12f, 62f] },
                new RadioCueDef("The sea cave. The tide is on the turn. Do not wait.") { Box = [48f, 22f, 60f, 50f] },
                new RadioCueDef("The gallery floods first. Keep going east.") { Box = [80f, 30f, 90f, 35f] },
                new RadioCueDef("A rockfall. Set a charge and stand well back.") { Box = [108f, 28f, RockfallX, 33f] },
                new RadioCueDef("The chasm. Two spans, and both are watched.") { Box = [132f, 24f, 146f, 56f] },
                new RadioCueDef("The crystal room. The door is beyond it.") { Box = [182f, 26f, 208f, 58f] },
            ],
            Objectives =
            [
                new ObjectiveDef("rockfall", ObjectiveKind.Destroy, "Blow a way through the rockfall in the gallery") { Targets = [Rockfall], Radio = "You are through. The water cannot follow you." },
                new ObjectiveDef("reach", ObjectiveKind.Reach, "Reach the back door") { Targets = DoorRooms(b), Radio = "That is the door. Set the charge and hold them off." },
                new ObjectiveDef("fuse", ObjectiveKind.Use, "Set the charge on the back door") { Targets = [DoorCharge], Radio = "Forty-five seconds of fuse. Keep them off it." },
                new ObjectiveDef("door", ObjectiveKind.Destroy, "Hold the chamber until the door is blown") { Targets = [DoorLeaf], After = "fuse", Radio = "The door is down. Go in." },
                new ObjectiveDef("manifest", ObjectiveKind.Collect, "Photograph the manifest at the landing stage") { Targets = [ManifestPhoto], From = "secret", Radio = "You have their manifest. All they brought in." },
                new ObjectiveDef("lamp", ObjectiveKind.Disable, "Bring down the signal lamp") { Targets = [SignalLamp], From = "covert", Radio = "Their lamp is out. The base will hear nothing." },
                new ObjectiveDef("unlit", ObjectiveKind.Avoid, "Let no alarm be rung before the lamp is down") { Rule = AvoidRule.Alarm, Until = "lamp", From = "covert" },
                new ObjectiveDef("in", ObjectiveKind.Escape, "Go in by the back door") { Targets = [Threshold] },
            ],

            // Nobody fights their way up a held cave unseen, or without a shot.
            BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        };
    }

    /// <summary>The pieces of ground that are the door's chamber: standing on any of them is reaching the door.</summary>
    private static string[] DoorRooms(LevelBuilder b) =>
    [
        .. b.RoomIds.Where(id => id.StartsWith("ground", StringComparison.Ordinal) && b.RoomOf(id) is RoomDef room
            && room.Outline.All(point => point.X >= 218f - 0.02f && point.Y >= 28f - 0.02f && point.Y <= 54f + 0.02f)),
    ];
}
