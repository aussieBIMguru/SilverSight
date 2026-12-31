using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is in the building at night, and what you are there to do. The guards are the Registry's own
// night staff in blue, men and women: they carry nothing they would use on you, and nobody may be
// hurt. Marsh is at her desk. Two others are working late, which is why you can be.
public static partial class Archive
{
    private static void BuildPeople(Plan plan)
    {
        LevelBuilder b = plan.Builder;
        string At(string id, string room, float x, float z, float yaw, float y)
        {
            b.Pad(id, room, new Vector3(x, y, z), yaw);
            return id;
        }

        // Everyone who walks a round carries a torch: where its light falls is where he sees.
        GuardDef Round(params string[] route) => new(GuardKind.Officer, route) { Torch = true };

        // The night desk: sat behind it, facing the way in and the way through to the corridor.
        b.Guard("guard.desk", Hall, new Vector3(13.3f, 0f, 2f), FaceSouth,
            new GuardDef(GuardKind.Officer, [At("post.desk", Hall, 13.3f, 2.75f, FaceSouth, 0f)]) { Seated = true }, "registry");

        // The ground floor: the corridor end to end, and the post room, where he stops by the table.
        b.Guard("guard.ground", GroundCorridor, new Vector3(4f, 0f, 12.5f), FaceEast, Round(
            At("post.g.w", GroundCorridor, 4f, 12.5f, FaceEast, 0f), At("post.g.e", GroundCorridor, 26.4f, 12.5f, FaceWest, 0f),
            At("post.g.post", Post, 24.8f, 7.6f, FaceNorth, 0f)), "registry_woman");

        // The first floor: the corridor and a look into the typing pool.
        b.Guard("guard.first", FirstCorridor, new Vector3(26f, FirstY, 12.5f), FaceWest, Round(
            At("post.f1.e", FirstCorridor, 26f, 12.5f, FaceWest, FirstY), At("post.f1.w", FirstCorridor, 3.4f, 12.5f, FaceEast, FirstY),
            At("post.f1.typing", Typing, 8.7f, 9.6f, FaceNorth, FirstY)), "registry");

        // The second floor: from the Chief's door to the far end and into the reading room. At the
        // Chief's end she stands looking at the door, not back along the corridor.
        b.Guard("guard.second", SecondCorridor, new Vector3(22.6f, SecondY, 12.5f), FaceEast, Round(
            At("post.f2.e", SecondCorridor, 22.6f, 12.5f, FaceEast, SecondY), At("post.f2.w", SecondCorridor, 3.4f, 12.5f, FaceWest, SecondY),
            At("post.f2.reading", Reading, 7.6f, 8.6f, FaceNorth, SecondY)), "registry_woman");

        // Below stairs: one with the watch on the stair to the stacks, who walks to the duty room for
        // his tea and back; one sat in the duty room with the paper.
        b.Guard("guard.lobby", Lobby, new Vector3(14.4f, BelowY, 19.3f), FaceWest, Round(
            At("post.lobby", Lobby, 14.4f, 19.3f, FaceWest, BelowY), At("post.duty.kettle", Duty, 26.9f, 6.9f, FaceNorth, BelowY)), "registry");
        b.Guard("guard.duty", Duty, new Vector3(25f, BelowY, 3f), FaceSouth,
            new GuardDef(GuardKind.Officer, [At("post.duty", Duty, 25f, 3.7f, FaceSouth, BelowY)]) { Seated = true }, "registry_woman");

        // The surveillance room: one sat at the desk with his back to the door, watching the screens.
        b.Guard("guard.watch", Watch, new Vector3(4.6f, BelowY, 14.72f), FaceSouth,
            new GuardDef(GuardKind.Officer, [At("post.watch", Watch, 4.6f, 15f, FaceSouth, BelowY)]) { Seated = true }, "registry");

        // The stacks: one round the top tier, one through the middle tier's aisles in turn, one on the
        // floor who circles the cage at a distance.
        b.Guard("guard.top", TopWest, new Vector3(3.7f, TopTierY, 15.5f), FaceNorth, Round(
            At("post.top.w", TopWest, 3.7f, 15.5f, FaceEast, TopTierY), At("post.top.n", TopNorth, 15f, -0.7f, FaceSouth, TopTierY),
            At("post.top.e", TopEast, 26.3f, 14f, FaceWest, TopTierY), At("post.top.n2", TopNorth, 15f, -0.7f, FaceSouth, TopTierY)), "registry");
        b.Guard("guard.middle", MiddleEast, new Vector3(22.7f, MiddleTierY, 15.5f), FaceNorth, Round(
            At("post.mid.e", MiddleEast, 22.7f, 15.5f, FaceWest, MiddleTierY), At("post.mid.n", MiddleNorth, 15f, 2.8f, FaceSouth, MiddleTierY),
            At("post.mid.w", MiddleWest, 7.3f, 15.5f, FaceEast, MiddleTierY), At("post.mid.n2", MiddleNorth, 15f, 2.8f, FaceSouth, MiddleTierY)), "registry_woman");
        b.Guard("guard.floor", FloorSouth, new Vector3(15f, StacksY, 15.2f), FaceNorth, Round(
            At("post.floor.s", FloorSouth, 15f, 15.2f, FaceNorth, StacksY), At("post.floor.w", FloorWest, 9.4f, 8.8f, FaceEast, StacksY),
            At("post.floor.n", FloorNorth, 11.4f, 4.5f, FaceEast, StacksY), At("post.floor.e", FloorEast, 20.6f, 8.8f, FaceWest, StacksY)), "registry");

        // Marsh, at her desk with the lamp on. And two more working late: a clerk sorting the last post,
        // a typist finishing something that will not wait.
        b.Seated(Marsh, MarshRoom, new Vector3(13.6f, FirstY, 3f), FaceSouth, "marsh");

        // The Chief, at her desk with the lamp on: she is expecting you, and has told nobody.
        b.Seated(TheChief, Chief, new Vector3(25.5f, SecondY, 2f), FaceSouth, "chief");
        b.Pad("clerk.table", Post, new Vector3(24.6f, 0f, 3.9f), FaceSouth);
        b.Pad("clerk.holes", Post, new Vector3(24.2f, 0f, 1.5f), FaceNorth);
        b.Stroller("clerk", Post, new Vector3(24.6f, 0f, 3.9f), FaceSouth, "clerk", "clerk.table", "clerk.holes");
        b.Seated("typist", Typing, new Vector3(7.35f, FirstY, 3.35f), FaceNorth, "traveller_woman");

        b.Pad(StartPad, Street, new Vector3(5f, 0f, -4.6f), FaceSouth);
        b.Pad(HalcyonRig.StartPad, Street, new Vector3(5f, 0f, -4.6f), FaceSouth);
    }

    /// <summary>What the people working late say in passing. Marsh's are hers alone.</summary>
    private static readonly SmallTalkDef[] SmallTalk =
    [
        new([Marsh],
        [
            "Working late, Sparrow? How unlike you. Do sign the book.",
            "The Chief is in. She said you might come up. She did not say why, so I have not asked.",
            "If you are going upstairs, go quietly. If you are going downstairs, I never saw you.",
            "You have the look of somebody about to ask a favour. Ask someone else.",
        ]),
        new(["clerk", "typist"],
        [
            "Last post went at nine. This lot will keep.",
            "They never turn the heating off down there. Good for the paper, they say.",
            "Mind the second floor. She does not like feet on her carpet after six.",
            "I would go home, but then it would all be here in the morning.",
        ]),
    ];

    /// <summary>What the Chief says as she hands over her card (Gavin: "something like you didn't get this from me, and you weren't here if anyone asks me").</summary>
    public const string ChiefLine = "You did not get this from me. And if anyone asks, you were never here.";

    /// <summary>
    /// How the night staff see and hear (Gavin: "a bit less prone to hear/see you at periphery... stay
    /// out of their vision, dont make too much noise and youre OK"). They see as far as their torches
    /// reach and clearly only inside the torch's cone; at the edge of their view they are three times
    /// slower; a footstep carries six tenths as far. First guesses, all.
    /// </summary>
    public const float GuardSightMetres = 14f, GuardClearDegrees = 36f, GuardEdgeDegrees = 62f, GuardEdgeTimeScale = 3f, StepNoiseScale = 0.6f;

    private static void BuildMission(Plan plan) => plan.Builder.Mission = new MissionDef("Archive")
    {
        Place = "The Registry. Records office, after hours",
        When = "2310 hours. The night staff are on",
        Briefing =
        [
            "The ledger pays a name the dossier only hints at: WARDEN, on the Registry's own payroll. The Registry has a file of its own on WARDEN, in the cage in the stacks under this building. You are not cleared to read it, and nobody who is can be asked.",
            "Read it tonight, in your own headquarters, and be gone before anyone knows it was opened. The night staff are our own people: nobody is to be hurt and no alarm is to ring.",
        ],
        Notes =
        [
            new DossierNote("ellery", "I cannot sign you into the cage, Sparrow, but I can work late, and my door will be open. Whatever that file says, I would rather you read it than heard it from someone else. E."),
            new DossierNote("hask", "I have not seen this order and you have not shown it to me. The night staff walk their rounds by the clock, with torches: keep out of the light and tread softly. One of them finding you will walk you back to the desk, once. If you are walked out, go quietly. H."),
            new DossierNote("marsh", "If anyone catches you after hours, say you came for me. They'll believe it and I shall deny it."),
            new DossierNote("quill", "No sidearm: you would only be tempted. One copier. A Clockwork Cricket: throw it, and when it whistles it has started. A Nightcap, which looks like a telephone: point it at a colleague and apologise in the morning. A Blinker, which looks like a pager: for fifteen seconds a camera sees nothing. Each wants half a minute to get its breath back. So do I."),
        ],
        Cues =
        [
            new RadioCueDef("The ground and first floors are yours. The rest are not") { Rooms = [Hall], NotBefore = 3f, Seen = true },
            new RadioCueDef("The book lift's shaft, behind the ventilator, is not watched") { Rooms = [Post], Seen = true },
            new RadioCueDef("The card index has the file's shelf mark") { Rooms = [Index, Reading], Seen = true },
            new RadioCueDef("The cage wants the Chief's card. Her light is on") { Rooms = [SecondCorridor], Seen = true },
            new RadioCueDef("The beams go out at the duty room's switch or the fuse board") { Rooms = [Lobby, BelowCorridor], Seen = true },
        ],
        Loadout =
        [
            new LoadoutItem("cricket"),
            new LoadoutItem("nightcap") { Upto = "agent", Drop = DropStun },
            new LoadoutItem("blinker") { Upto = "agent", Drop = DropJammer },
        ],
        Senses = new SensesDef { SightMetres = GuardSightMetres, ClearDegrees = GuardClearDegrees, EdgeDegrees = GuardEdgeDegrees, EdgeTimeScale = GuardEdgeTimeScale, StepNoiseScale = StepNoiseScale },
        Handovers = [new HandoverDef(TheChief, ChiefLine) { Card = CardLevel.Red, Metres = 3.2f }],
        Kit = [ItemKind.Copier],
        PassengerCover = true,
        CrowdCover = true,
        CoverName = "STAFF",
        Restricted = [.. plan.OffLimits],
        SmallTalk = SmallTalk,
        Escort = new EscortDef(DeskPad)
        {
            Message = "CAUGHT: WALKED BACK TO THE NIGHT DESK",
            Voucher = Marsh,
            VouchLine = "MARSH: \"This one is with me, and late. Thank you, that will be all.\"",
            VouchWords = "This one is with me, and late. Thank you, that will be all.",
        },

        // A guess: about eight minutes for someone who waits for rounds.
        TargetSeconds = 480f,

        // Killing anybody fails the mission, so a badge for not doing it would be given away.
        BadgesNotOffered = [BadgeKind.NoKills],
        Objectives =
        [
            new ObjectiveDef("drop", ObjectiveKind.Collect, "Collect the Nightcap and the Blinker from the tin on the roof") { Targets = [DropStun, DropJammer], From = "secret" },
            new ObjectiveDef("file", ObjectiveKind.Collect, "Read the WARDEN file in the cage") { Targets = [WardenFile], Radio = "You have read it. Put it back as you found it and come up." },
            new ObjectiveDef("log", ObjectiveKind.Collect, "Copy the duty log from the registry terminal") { Targets = [DutyLog], From = "secret" },
            new ObjectiveDef("tapes", ObjectiveKind.Use, "Wipe tonight's tapes in the surveillance room") { Targets = [Recorder], From = "covert" },
            new ObjectiveDef("nobody", ObjectiveKind.Avoid, "Kill nobody: they are our own") { Rule = AvoidRule.Kill },
            new ObjectiveDef("quiet", ObjectiveKind.Avoid, "Ring no alarm") { Rule = AvoidRule.Alarm },
            new ObjectiveDef("caught", ObjectiveKind.Avoid, "Do not be caught more often than the night staff will forgive") { Rule = AvoidRule.Caught, Allowed = [1, 0, 0] },
            new ObjectiveDef("trace", ObjectiveKind.Avoid, "Leave no trace: nobody knocked out") { Rule = AvoidRule.Touch, From = "covert" },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Leave by the front door") { Targets = [Street] },
        ],
    };
}
