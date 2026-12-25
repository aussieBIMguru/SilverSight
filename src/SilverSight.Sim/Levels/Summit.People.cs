using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is here, and what you are here to do. Ellery's contractors in white snow smocks hold the gate, the
// three legs of the road, the terrace and the summit; whoever has each stretch carries its gate's card;
// two are marksmen on the dome's galleries; six parties come down at you as you get on; her last three
// are in the dome with her; and she does not fight.
public static partial class Summit
{
    /// <summary>Section Chief Maud Ellery, in the dome.</summary>
    public const string Ellery = "ellery";

    /// <summary>The marksmen on the dome's galleries, by id.</summary>
    public static IReadOnlyList<string> Marksmen { get; } = ["nest.dome.west", "nest.dome.east"];

    /// <summary>Her last men, in the dome, by id.</summary>
    public static IReadOnlyList<string> Bodyguards { get; } = ["dome.guard.west", "dome.guard.east", "dome.guard.pier"];

    /// <summary>Who carries each gate's card: the sergeant at the foot of the road, the one at its head, and the officer in the staff block.</summary>
    public static IReadOnlyList<string> CardHolders { get; } = ["gate.sergeant", "road.sergeant", "staff.officer"];

    /// <summary>
    /// What she gives you, and what is on her if she cannot: the name of the company that pays for the
    /// launch site (agreed with Gavin, 24 Dec 2026: "a name, not a place"). The next mission starts from it.
    /// </summary>
    public const string Name = "summit.calder_and_voss";

    /// <summary>The story's hidden evidence for this mission: her letter of resignation, never sent (STORY, mission 10).</summary>
    public const string Letter = "summit.letter";

    /// <summary>
    /// The waves of the parties who come down the road: to each of its three legs, to the terrace, to the
    /// summit, and when the dish goes.
    /// </summary>
    public const int PartyLegA = 3, PartyLegB = 4, PartyTerrace = 5, PartySummit = 6, PartyUplink = 7, PartyLegC = 8;

    /// <summary>The wave her last men are held in, behind the dome's door, until the dish is down (<see cref="UnlockDef.Wave"/>).</summary>
    public const int DomeWave = 2;

    /// <summary>How far this mission's contractors see, in metres, when the air is as clear as it gets here. A first guess.</summary>
    public const float SnowSightMetres = 24f;

    /// <summary>
    /// What counts as dark and as lit on this mountain: snow at dusk is bright to look at and still no
    /// light to be picked out by, so the line is set just over <see cref="Dusk"/> and a floodlight is what crosses it.
    /// </summary>
    public const float SnowDarkBelow = 0.56f, SnowLitAbove = 0.8f;

    /// <summary>The rifle left for you on the summit, and where it lies in plan: against the east wall of the instrument hut.</summary>
    public const string RifleDrop = "summit.rifle";

    /// <inheritdoc cref="RifleDrop"/>
    public static readonly Vector2 DropAt = new(70.1f, 112.4f);

    /// <summary>How many charges are issued: one for the dish, and a spare.</summary>
    public const int ChargesIssued = 2;

    /// <summary>What Ellery says when you come up to her: STORY.md's words for it.</summary>
    public const string ElleryLine = "One favour. I only ever meant to do the one. You were bleeding, and they had a helicopter.";

    /// <summary>
    /// And what she says next: the name, as agreed with Gavin. Spoken, so the company's name is written
    /// as it is said.
    /// </summary>
    public const string ElleryName = "Varrick left me to the clock. Calder and Voss Mineral Survey. Their books say where the money goes.";

    /// <summary>What the screen says when the dish is down and the dome's door lets go.</summary>
    public const string DomeOpens = "THE DOME'S DOOR HAS LOST ITS POWER";

    /// <summary>Ground on the summit that its floodlights light and the marksmen look down on: for trying them.</summary>
    public static readonly Vector3 UnderTheSummitLights = new(56f, SummitY, 113.6f);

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

        // Fewer of them (Gavin, 25 Dec 2026, on Agent: "there were a lot of guards to deal with, maybe a
        // few too many overall?"): 40 on duty where there were 51. One is gone from the forecourt and
        // the summit, two from each leg of the road, three from the terrace. The sandbags they stood
        // behind are still there, to be used by whoever gets to them first.

        // The forecourt: two at the gate, one behind sandbags, one who walks, and the sergeant by the
        // gatehouse, who has the gate's card.
        Man("gate.a", 61.5f, 15.6f, FaceWest, Soldier(Post("post.gate.a", 61.5f, 15.6f, FaceWest)) with { ChatsWith = "gate.b" });
        Man("gate.b", 61.5f, 20.6f, FaceWest, Soldier(Post("post.gate.b", 61.5f, 20.6f, FaceWest), Post("post.gate.walk", 44f, 17f, FaceWest)) with { ChatsWith = "gate.a" });
        Stands("forecourt.bags", 56.8f, 17.6f, FaceWest);
        Man("forecourt.walk", 32f, 8f, FaceEast, Soldier(Post("post.forecourt.west", 30f, 8f, FaceEast), Post("post.forecourt.east", 47f, 9f, FaceWest)));
        Man(CardHolders[0], 55.6f, 12.4f, FaceWest, new GuardDef(GuardKind.Officer, [Post("post.gate.sergeant", 55.6f, 12.4f, FaceWest)], Carries: CardLevel.Blue));

        // The first leg: you come in at its east end, and they face that way from behind what there is.
        Stands("leg.a.bags", 73f, 33f, FaceEast);
        Stands("leg.a.crates", 65f, 29.2f, FaceEast);
        Stands("leg.a.lorry", 58.8f, 34.2f, FaceEast);
        Stands("leg.a.shed", 44f, 31.8f, FaceEast);
        Man("leg.a.walk", 30f, 36f, FaceEast, Soldier(Post("post.leg.a.west", 28f, 36f, FaceEast), Post("post.leg.a.east", 50f, 36f, FaceEast)));
        Stands("leg.a.ramp", 11f, 31f, FaceEast);

        // The second leg: you come in at its west end. One in the tunnel.
        Stands("leg.b.bags", 16.6f, 46f, FaceWest);
        Stands("leg.b.crates", 24.6f, 43.8f, FaceWest);
        Stands("leg.b.bags.2", 32.6f, 48.8f, FaceWest);
        Stands("leg.b.tunnel", 47.4f, 45.3f, FaceWest);
        Stands("leg.b.bags.3", 62.6f, 45f, FaceWest);
        Stands("leg.b.cat", 68.6f, 49.2f, FaceWest);

        // The third leg: you come in at its east end. The road's sergeant is by its gate with the card.
        Stands("leg.c.bags", 71f, 60f, FaceEast);
        Stands("leg.c.lorry", 63f, 57.2f, FaceEast);
        Stands("leg.c.shed", 51f, 60.8f, FaceEast);
        Stands("leg.c.shed.2", 44f, 57.7f, FaceEast);
        Stands("leg.c.bags.3", 32f, 60.2f, FaceEast);
        Man(CardHolders[1], 30f, 56.6f, FaceEast, new GuardDef(GuardKind.Officer, [Post("post.road.sergeant", 30f, 56.6f, FaceEast)], Carries: CardLevel.Amber));

        // The terrace: you come in at its north-west corner. The dish, the staff block's door and its
        // officer (who has the last gate's card), and the way on under the bluff.
        Stands("terrace.bags", 15.6f, 75f, FaceWest);
        Stands("terrace.crates", 26.6f, 72.8f, FaceWest);
        Man("dish.a", 46f, 85f, FaceWest, Soldier(Post("post.dish.a", 46f, 85f, FaceWest)) with { ChatsWith = "dish.b" });
        Man("dish.b", 47f, 75.4f, FaceWest, Soldier(Post("post.dish.b", 47f, 75.4f, FaceWest), Post("post.dish.walk", 57f, 80f, FaceWest)) with { ChatsWith = "dish.a" });
        Stands("staff.door.a", 38.6f, 90.6f, 45f);
        b.Pad("post.staff.officer", Staff, new Vector3(24f, TerraceY, 93f), FaceEast);
        b.Guard(CardHolders[2], Staff, new Vector3(24f, TerraceY, 93f), FaceEast, new GuardDef(GuardKind.Officer, ["post.staff.officer"], Carries: CardLevel.Red), "snow_smock");
        Stands("terrace.cat", 41.8f, 102.2f, FaceWest);
        Stands("terrace.bags.3", 59.6f, 98f, FaceWest);
        Stands("terrace.gate", 63.6f, 98.6f, FaceWest);
        Man("terrace.walk", 46f, 92f, FaceWest, Soldier(Post("post.terrace.west", 44f, 92f, FaceWest), Post("post.terrace.east", 60f, 90f, FaceWest)));

        // The summit: you come in at its north-east corner and the dome is west of you. Behind sandbags
        // along the way, and one at its door.
        Stands("summit.bags", 75f, 114f, FaceEast);
        Stands("summit.hut", 62.6f, 116f, FaceEast);
        Stands("summit.bags.2", 61f, 121.5f, FaceEast);
        Stands("summit.bags.4", 45.4f, 115f, FaceEast);
        Stands("summit.door", 36.6f, 117.4f, -60f);

        // The marksmen: on the galleries, looking out over the last stretch (Gavin: "Marksmen on the dome").
        GuardDef Marksman() => new(GuardKind.Soldier, Dummy: true) { Nest = new NestDef(NestKind.Sniper) { RangeMetres = 60f, ConeDegrees = 85f, NearMetres = 9f } };
        b.Guard(Marksmen[0], Galleries[0], new Vector3(26.3f, GalleryY, 120.4f), -50f, Marksman(), "snow_smock");
        b.Guard(Marksmen[1], Galleries[1], new Vector3(41.6f, GalleryY, 120.4f), -50f, Marksman(), "snow_smock");

        // A marksman's rifle left for you in the lee of the instrument hut, the first thing on the summit
        // (Gavin, 25 Dec 2026: "Being able to find a sniper dead drop might make sense to deal wih the
        // two on the roof near the end"). The hut stands between it and both galleries.
        s.Stand("cover.summit.drop", DropAt.X - 0.6f, DropAt.Y - 0.45f, DropAt.X + 0.6f, DropAt.Y + 0.45f, 0.5f, "crate_wood");
        b.Weapon(RifleDrop, s.At(DropAt.X, DropAt.Y, RifleDrop), new Vector3(DropAt.X, SummitY + 0.5f, DropAt.Y), "longacre");

        // Her last men, in the dome.
        (float X, float Z)[] last = [(DomeAt.X - 4.5f, DomeBox.Z0 + 8f), (DomeAt.X + 4.5f, DomeBox.Z0 + 8f), (DomeAt.X - 2.6f, DomeAt.Y + 3.4f)];
        for (int i = 0; i < Bodyguards.Count; i++)
        {
            string post = "post." + Bodyguards[i];
            b.Pad(post, Dome, new Vector3(last[i].X, SummitY, last[i].Z), FaceNorth);
            b.Guard(Bodyguards[i], Dome, new Vector3(last[i].X, SummitY, last[i].Z), FaceNorth, new GuardDef(GuardKind.Soldier, [post], Wave: DomeWave), "snow_smock");
        }

        // Ellery, behind her desk. She has no gun and no senses to speak of: she stands and waits. What
        // she would tell you is on a paper in her pocket, for whoever does not let her say it.
        b.Guard(Ellery, Dome, new Vector3(DomeAt.X, SummitY, DomeBox.Z1 - 1.3f), FaceNorth, new GuardDef(GuardKind.Officer, Dummy: true), "chief");
        b.Carried(Name, Ellery, ItemKind.Quest);

        // The parties who come down the road (Gavin: "Squads that come down"): nowhere until they set
        // out, then they appear a stretch above, out of sight, and come for you.
        // In pairs (Gavin, 25 Dec 2026: "There were a lot of packs of 3, maybe pairs would make more
        // sense generally"): twelve men in six parties, where there were nineteen.
        (int Wave, (float X, float Z)[] At)[] parties =
        [
            (PartyLegA, [(42f, 47f), (46f, 47.8f)]),
            (PartyLegB, [(48f, 61.4f), (51f, 63.4f)]),
            (PartyLegC, [(4f, 58f), (6f, 61f)]),
            (PartyTerrace, [(72f, 99f), (75f, 102f)]),
            (PartySummit, [(14f, 141f), (12f, 145f)]),
            (PartyUplink, [(84f, 112f), (86f, 115f)]),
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
                "There is one road from the cable car to the dome and no other way: the mountain on one hand and the drop on the other, three gates across it, and their people behind whatever is on it, with more coming down as you go up. Each gate wants a card, and whoever has that stretch of road has it on him. Put a charge on the dish's mount on the terrace and that is the uplink done. The dome's door is on the same circuit: it will not open until the dish is down.",
                "The weather is yours. Every half minute it closes in and nobody sees past his own hand: go forward in that. Each stage's floodlights have a breaker at the foot of it. Then the dome. I should like to hear what she has to say. H.",
            ],
            Notes =
            [
                new DossierNote("marsh", "Nine years ago she wrote a letter and did not send it. I typed the envelope. If it is still in her desk I should like to know what day she put on it. O."),
                new DossierNote("quill", "A Kolt, a Harrow, four grenades. Two charges, one more than you need, because the cold does things to putty. The detonator is the little box: take it out and pull the trigger. One data copier. I tested everything in the cold store and lost a glove to it. There are rifles on the dome and nothing I have given you will reach them, so a Longacre went up ahead of you with the met office's stores: on a crate behind their instrument hut, the first thing you come to at the top."),
            ],
            Loadout = [new LoadoutItem("kolt_varga_74"), new LoadoutItem("harrow12"), new LoadoutItem("grenade", 4), new LoadoutItem("detonator")],
            Kit = [.. Enumerable.Repeat(ItemKind.Charge, ChargesIssued), ItemKind.Copier],
            Senses = new SensesDef { SightMetres = SnowSightMetres, DarkBelow = SnowDarkBelow, LitAbove = SnowLitAbove },

            // A first guess: twelve minutes for someone who moves in every whiteout.
            TargetSeconds = 720f,
            Objectives =
            [
                new ObjectiveDef("uplink", ObjectiveKind.Destroy, "Break the uplink: blow the dish") { Targets = [Dish], Radio = "That's the uplink down. Whatever she was sending, it has stopped. Go on up." },
                new ObjectiveDef("data", ObjectiveKind.Collect, "Copy the guidance data in the staff block") { Targets = [Guidance], From = "secret", Radio = "Copied. Quill will want a week alone with that." },
                new ObjectiveDef("ellery", ObjectiveKind.Collect, "Confront Ellery in the dome") { Targets = [Name] },
                new ObjectiveDef("alive", ObjectiveKind.Protect, "Take Ellery alive") { Targets = [Ellery], From = "covert" },
                new ObjectiveDef("end", ObjectiveKind.Finale, "Hear her out") { After = "ellery" },
            ],
            Handovers = [new HandoverDef(Ellery, ElleryLine) { Item = Name, Metres = 3.6f, Then = ElleryName, ThenSeconds = 7.5f }],

            // The dome's door is on the uplink's circuit: nobody reaches her before the dish is down.
            Unlocks = [new UnlockDef("uplink", DomeDoor, SummitY + 1f) { Message = DomeOpens, Wave = DomeWave }],
            Parties =
            [
                new PartyDef(PartyLegA) { Box = [20f, Z1, 72f, Z2], Call = "THEY ARE COMING DOWN THE ROAD" },
                new PartyDef(PartyLegB) { Box = [8f, Z2, 34f, Z3], Call = "MORE OF THEM, FROM THE NEXT LEG" },
                new PartyDef(PartyLegC) { Box = [40f, Z3, 80f, Z4], Call = "MORE OF THEM, THROUGH THE GATE" },
                new PartyDef(PartyTerrace) { Box = [10f, Z4, 44f, Z5], Call = "MORE OF THEM, FROM THE SUMMIT" },
                new PartyDef(PartySummit) { Box = [56f, Z5, 84f, 126f], Call = "MORE OF THEM, ROUND THE DOME" },
                new PartyDef(PartyUplink) { After = "uplink", AfterSeconds = 4f, Call = "THEY HEARD THAT: MORE COMING DOWN" },
            ],
            Cues =
            [
                new RadioCueDef("One road, and you are at the bottom of it. The gate wants a card: their sergeant will have it.") { Box = [26f, 0f, 46f, Z1] },
                new RadioCueDef("When the wind rises, move. Nobody sees ten feet in a whiteout, and that includes them.") { Box = [60f, Z1, LandX, Z2] },
                new RadioCueDef("The dish is the uplink, and it holds the dome shut. A charge on its mount.") { Box = [0f, Z4, 30f, 84f] },
                new RadioCueDef("The summit's lights are on a breaker in that staff block. There are rifles on the dome.") { Box = [36.4f, 86f, 46f, 100f] },
                new RadioCueDef("Rifles either side of the dome's door. In the dark or in the white they cannot find you.") { Box = [70f, Z5, LandX, 126f] },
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
