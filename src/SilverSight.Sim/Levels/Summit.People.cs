using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is here, and what you are here to do. Ellery's contractors in white snow smocks hold the road, the
// terrace and the summit; two of them are marksmen on the dome's galleries; four parties come down at
// you as you get on; her last three are in the dome with her; and she does not fight.
public static partial class Summit
{
    /// <summary>Section Chief Maud Ellery, in the dome.</summary>
    public const string Ellery = "ellery";

    /// <summary>The marksmen on the dome's galleries, by id.</summary>
    public static IReadOnlyList<string> Marksmen { get; } = ["nest.dome.west", "nest.dome.east"];

    /// <summary>Her last men, in the dome, by id.</summary>
    public static IReadOnlyList<string> Bodyguards { get; } = ["dome.guard.west", "dome.guard.east", "dome.guard.pier"];

    /// <summary>
    /// What she gives you, and what is on her if she cannot: the name of the company that pays for the
    /// launch site (agreed with Gavin, 24 Dec 2026: "a name, not a place"). The next mission starts from it.
    /// </summary>
    public const string Name = "summit.calder_and_voss";

    /// <summary>The story's hidden evidence for this mission: her letter of resignation, never sent (STORY, mission 10).</summary>
    public const string Letter = "summit.letter";

    /// <summary>The waves of the parties who come down the road: to the first leg, to the second, to the terrace, to the summit, and when the dish goes.</summary>
    public const int PartyLegA = 3, PartyLegB = 4, PartyTerrace = 5, PartySummit = 6, PartyUplink = 7;

    /// <summary>How far this mission's contractors see, in metres, when the air is as clear as it gets here. A first guess.</summary>
    public const float SnowSightMetres = 24f;

    /// <summary>How many charges are issued: one for the dish, and a spare.</summary>
    public const int ChargesIssued = 2;

    /// <summary>What Ellery says when you come up to her: STORY.md's words for it.</summary>
    public const string ElleryLine = "One favour. I only ever meant to do the one. You were bleeding, and they had a helicopter.";

    /// <summary>
    /// And what she says next: the name, as agreed with Gavin. Spoken, so the company's name is written
    /// as it is said.
    /// </summary>
    public const string ElleryName = "Varrick left me to the clock. Calder and Voss Mineral Survey. Their books say where the money goes.";

    private const float FaceNorth = 0f, FaceSouth = 180f, FaceEast = -90f, FaceWest = 90f;

    private static void BuildPeople(Site s)
    {
        LevelBuilder b = s.Builder;
        GuardDef Soldier(params string[] route) => new(GuardKind.Soldier, route);

        string Post(string id, float x, float z, float yaw)
        {
            b.Pad(id, s.At(x, z, id), s.On(x, z), yaw);
            return id;
        }

        void Man(string id, float x, float z, float yaw, GuardDef guard) => b.Guard(id, s.At(x, z, id), s.On(x, z), yaw, guard, "snow_smock");

        void Stands(string id, float x, float z, float yaw) => Man(id, x, z, yaw, Soldier(Post("post." + id, x, z, yaw)));

        // The forecourt: two at the foot of the road.
        Man("gate.a", 54.6f, 20.6f, FaceWest, Soldier(Post("post.gate.a", 54.6f, 20.6f, FaceWest)) with { ChatsWith = "gate.b" });
        Man("gate.b", 56.4f, 21.8f, FaceWest, Soldier(Post("post.gate.b", 56.4f, 21.8f, FaceWest), Post("post.gate.walk", 40f, 20f, FaceWest)) with { ChatsWith = "gate.a" });

        // The first leg: you come in at its east end, and they face that way from behind what there is.
        Stands("leg.a.crates", 51f, 34.6f, FaceEast);
        Stands("leg.a.bags", 46f, 38.2f, FaceEast);
        Stands("leg.a.cat", 33f, 33.1f, FaceEast);
        Stands("leg.a.drift", 26.2f, 39.2f, FaceEast);
        Man("leg.a.walk", 22f, 36f, FaceEast, Soldier(Post("post.leg.a.west", 20f, 36f, FaceEast), Post("post.leg.a.east", 42f, 36f, FaceEast)));
        Stands("leg.a.ramp", 16.4f, 38.2f, FaceEast);

        // The second leg: you come in at its west end. Two in the tunnel's far mouth.
        Stands("leg.b.bags", 19.8f, 54f, FaceWest);
        Stands("leg.b.crates", 26.4f, 50.6f, FaceWest);
        Stands("leg.b.tunnel", 39.2f, 52.4f, FaceWest);
        Stands("leg.b.mouth", 47.4f, 57.6f, FaceWest);
        Stands("leg.b.east", 50.6f, 51f, FaceWest);
        Stands("leg.b.ramp", 56.4f, 56.7f, FaceWest);

        // The terrace: the head of the road, the dish, the staff block's door and its officer, the way on.
        Stands("terrace.bags", 51.6f, 72f, -60f);
        Stands("terrace.crates", 43.6f, 76.6f, -70f);
        Man("dish.a", 51.6f, 88.6f, -20f, Soldier(Post("post.dish.a", 51.6f, 88.6f, -20f)) with { ChatsWith = "dish.b" });
        Man("dish.b", 58.6f, 89f, FaceNorth, Soldier(Post("post.dish.b", 58.6f, 89f, FaceNorth), Post("post.dish.walk", 62f, 79f, FaceNorth)) with { ChatsWith = "dish.a" });
        Stands("staff.door.a", 32.6f, 80.6f, FaceEast);
        Stands("staff.door.b", 32.6f, 85.4f, FaceEast);
        b.Pad("post.staff.officer", Staff, new Vector3(18f, TerraceY, 83f), FaceEast);
        b.Guard("staff.officer", Staff, new Vector3(18f, TerraceY, 83f), FaceEast, new GuardDef(GuardKind.Officer, ["post.staff.officer"]), "snow_smock");
        Stands("terrace.south", 26f, 98f, FaceEast);
        Stands("terrace.ramp", 17.6f, 101.4f, FaceEast);
        Man("terrace.walk", 44f, 96f, FaceEast, Soldier(Post("post.terrace.west", 40f, 96f, FaceEast), Post("post.terrace.east", 62f, 98f, FaceNorth)));

        // The summit: three behind sandbags between the ramp and the dome, and one at its door.
        Stands("summit.west", 20f, 115.6f, 60f);
        Stands("summit.mid", 32f, 120.6f, 60f);
        Stands("summit.east", 46f, 118.6f, 70f);
        Stands("summit.door", 35.2f, 124.4f, 45f);

        // The marksmen: on the galleries, looking down the last terrace (Gavin: "Marksmen on the dome").
        GuardDef Marksman() => new(GuardKind.Soldier, Dummy: true) { Nest = new NestDef(NestKind.Sniper) { RangeMetres = 60f, ConeDegrees = 80f, NearMetres = 9f } };
        b.Guard(Marksmen[0], Galleries[0], new Vector3(29.3f, GalleryY, 127.4f), FaceNorth, Marksman(), "snow_smock");
        b.Guard(Marksmen[1], Galleries[1], new Vector3(44.6f, GalleryY, 127.4f), FaceNorth, Marksman(), "snow_smock");

        // Her last men, in the dome.
        (float X, float Z)[] last = [(30.6f, 137.4f), (43.2f, 137.4f), (37f, 142.4f)];
        for (int i = 0; i < Bodyguards.Count; i++)
        {
            string post = "post." + Bodyguards[i];
            b.Pad(post, Dome, new Vector3(last[i].X, SummitY, last[i].Z), FaceNorth);
            b.Guard(Bodyguards[i], Dome, new Vector3(last[i].X, SummitY, last[i].Z), FaceNorth, new GuardDef(GuardKind.Soldier, [post]), "snow_smock");
        }

        // Ellery, behind her desk. She has no gun and no senses to speak of: she stands and waits. What
        // she would tell you is on a paper in her pocket, for whoever does not let her say it.
        b.Guard(Ellery, Dome, new Vector3(37f, SummitY, 148.5f), FaceNorth, new GuardDef(GuardKind.Officer, Dummy: true), "chief");
        b.Carried(Name, Ellery, ItemKind.Quest);

        // The parties who come down the road (Gavin: "Squads that come down"): nowhere until they set
        // out, then they appear a stage above, out of sight, and come for you.
        (int Wave, (float X, float Z)[] At)[] parties =
        [
            (PartyLegA, [(7f, 50f), (9.5f, 51.6f), (12f, 50f)]),
            (PartyLegB, [(60f, 68f), (63f, 69.6f), (66f, 68f)]),
            (PartyTerrace, [(6f, 112f), (9f, 113.6f), (12f, 112f), (9f, 116.4f)]),
            (PartySummit, [(60f, 134f), (62f, 138f), (60f, 142f)]),
            (PartyUplink, [(5.4f, 114.6f), (12.6f, 114.6f), (9f, 118.6f)]),
        ];
        foreach ((int wave, (float X, float Z)[] at) in parties)
        {
            for (int i = 0; i < at.Length; i++)
            {
                Man($"party.{wave}.{i + 1}", at[i].X, at[i].Z, FaceNorth, new GuardDef(Wave: wave, Hidden: true));
            }
        }
    }

    private static void BuildMission(Site s)
    {
        LevelBuilder b = s.Builder;
        b.Mission = new MissionDef("Summit")
        {
            Place = "An observatory, above the snow line",
            When = "1640 hours. A blizzard",
            Briefing =
            [
                "She is on the mountain. The observatory has a dish that talks to whatever Varrick has in the sky, and Maud went up there this morning with every contractor she has left. I do not know what she means to trade. I know she has nothing else.",
                "There is one road from the cable car to the dome and no other way: rock both sides, their people behind whatever is on it, and more coming down as you go up. Put a charge on the dish's mount on the terrace and that is the uplink done.",
                "The weather is yours. Every half minute it closes in and nobody sees past his own hand: go forward in that. Each stage's floodlights have a breaker at the foot of it. Then the dome. I should like to hear what she has to say. H.",
            ],
            Notes =
            [
                new DossierNote("marsh", "Nine years ago she wrote a letter and did not send it. I typed the envelope. If it is still in her desk I should like to know what day she put on it. O."),
                new DossierNote("quill", "A Kolt, a Harrow, four grenades. Two charges, one more than you need, because the cold does things to putty. The detonator is the little box: take it out and pull the trigger. One data copier. I tested everything in the cold store and lost a glove to it."),
            ],
            Loadout = [new LoadoutItem("kolt_varga_74"), new LoadoutItem("harrow12"), new LoadoutItem("grenade", 4), new LoadoutItem("detonator")],
            Kit = [.. Enumerable.Repeat(ItemKind.Charge, ChargesIssued), ItemKind.Copier],
            Senses = new SensesDef { SightMetres = SnowSightMetres },

            // A first guess: eight minutes for someone who moves in every whiteout.
            TargetSeconds = 540f,
            Objectives =
            [
                new ObjectiveDef("uplink", ObjectiveKind.Destroy, "Break the uplink: blow the dish") { Targets = [Dish], Radio = "That's the uplink down. Whatever she was sending, it has stopped. Go on up." },
                new ObjectiveDef("data", ObjectiveKind.Collect, "Copy the guidance data in the staff block") { Targets = [Guidance], From = "secret", Radio = "Copied. Quill will want a week alone with that." },
                new ObjectiveDef("ellery", ObjectiveKind.Collect, "Confront Ellery in the dome") { Targets = [Name] },
                new ObjectiveDef("alive", ObjectiveKind.Protect, "Take Ellery alive") { Targets = [Ellery], From = "covert" },
                new ObjectiveDef("end", ObjectiveKind.Finale, "Hear her out") { After = "ellery" },
            ],
            Handovers = [new HandoverDef(Ellery, ElleryLine) { Item = Name, Metres = 3.6f, Then = ElleryName, ThenSeconds = 7.5f }],
            Parties =
            [
                new PartyDef(PartyLegA) { Box = [36f, Z2, LandX, Z3], Call = "THEY ARE COMING DOWN THE ROAD" },
                new PartyDef(PartyLegB) { Box = [0f, Z4, 28f, Z5], Call = "MORE OF THEM, FROM THE TERRACE" },
                new PartyDef(PartyTerrace) { Box = [34f, Z6, LandX, 82f], Call = "MORE OF THEM, FROM THE SUMMIT" },
                new PartyDef(PartySummit) { Box = [0f, Z8, 24f, 122f], Call = "MORE OF THEM, ROUND THE DOME" },
                new PartyDef(PartyUplink) { After = "uplink", AfterSeconds = 4f, Call = "THEY HEARD THAT: MORE COMING DOWN" },
            ],
            Cues =
            [
                new RadioCueDef("One road, and you are at the bottom of it. The breaker for its lights is on the rock by the ramp.") { Box = [26f, 0f, 44f, Z1] },
                new RadioCueDef("When the wind rises, move. Nobody sees ten feet in a whiteout, and that includes them.") { Box = [40f, Z2, LandX, Z3] },
                new RadioCueDef("The dish is the uplink. A charge on its mount, and stand well back.") { Box = [40f, Z6, LandX, 80f] },
                new RadioCueDef("The summit's lights are on a breaker in that staff block. There are rifles on the dome.") { Box = [30f, 76f, 40f, 90f] },
                new RadioCueDef("Rifles either side of the dome's door. In the dark or in the white they cannot find you.") { Box = [0f, Z7, 20f, 118f] },
            ],
            Finale = new FinaleDef
            {
                QuietSeconds = 1.5f,
                WaitSeconds = 12f,
                Message = string.Empty,

                // She is given time to say it; the player may walk about meanwhile.
                TurnSeconds = 20f,
                LineSeconds = 16f,
                Line = "Calder and Voss. We'll find them. Come down off there, Sparrow.",
                EndSeconds = 21f,
            },

            // Nobody takes a mountain unseen or without a shot.
            BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoAlarm, BadgeKind.NoKills],
        };
    }
}
