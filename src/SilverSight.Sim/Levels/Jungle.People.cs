using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is here, and what you are here to do. Camp soldiers in olive and bush hats walk the river, the
// track and the camp; gun crews and the mast guard wear helmets; three scientists are kept in the cages;
// six commandos lie up outside the gate until it is blown.
public static partial class Jungle
{
    /// <summary>The commandos, by id.</summary>
    public static IReadOnlyList<string> Commandos { get; } = ["commando.1", "commando.2", "commando.3", "commando.4", "commando.5", "commando.6"];

    /// <summary>The scientists in the cages, by id.</summary>
    public static IReadOnlyList<string> Scientists { get; } = ["scientist.1", "scientist.2", "scientist.3"];

    /// <summary>The marksmen in the gate towers, by id: north, south.</summary>
    public static IReadOnlyList<string> Marksmen { get; } = ["tower.north.man", "tower.south.man"];

    /// <summary>How far the towers' marksmen watch, in metres. A first guess.</summary>
    public const float TowerRangeMetres = 42f;

    /// <summary>How far this mission's soldiers see, in metres: the light is going and there is haze on everything. A first guess.</summary>
    public const float MistSightMetres = 26f;

    /// <summary>How much of a footstep carries here: wet ground, and the river over it. A first guess.</summary>
    public const float WetStepScale = 0.8f;

    /// <summary>How many charges are issued: the gate, the mast, one for each gun, and one for the generator.</summary>
    public const int ChargesIssued = 5;

    /// <summary>
    /// The waves of the parties who come looking for you: down the lower river, down the upper river,
    /// round the north-west corner as you come along the north wall, and after the gate is blown out of
    /// the east half of the camp and then round the north wall behind you. (Two keep the names of where
    /// they once came from: the track and the wicket are shut now.)
    /// </summary>
    public const int PartyRiver = 3, PartyUpper = 4, PartyTrack = 5, PartyWicket = 6, PartyHill = 7;

    private static void BuildPeople(Site s)
    {
        LevelBuilder b = s.Builder;
        GuardDef Soldier(params string[] route) => new(GuardKind.Soldier, route);

        string Post(string id, float x, float z, float yaw)
        {
            b.Pad(id, s.At(x, z, id), s.On(x, z), yaw);
            return id;
        }

        void Man(string id, float x, float z, float yaw, GuardDef guard, string outfit = "jungle_soldier") =>
            b.Guard(id, s.At(x, z, id), s.On(x, z), yaw, guard, guard.Kind == GuardKind.Officer ? "jungle_officer" : outfit);

        // The river. One man wades the lower gully, one stands over the falls and walks the upper bed,
        // one watches the foot of the hill.
        Man("river.lower", 46f, 70f, -90f, Soldier(Post("post.lower.west", 42f, 70f, 90f), Post("post.lower.east", 82f, 71f, -90f)));
        Man("river.falls", 105f, 75f, 90f, Soldier(Post("post.falls.top", 105f, 75f, 90f), Post("post.falls.bed", 125f, 73f, -90f)));
        Man("river.upper", 140f, 72f, -90f, Soldier(Post("post.upper.west", 138f, 72f, 90f), Post("post.upper.east", 160f, 70f, -90f)));

        // Outside the gate (R29: the track west of here is shut off, and its men are on the one road
        // now). Two by the lorry who talk; a sentry at the north-west corner who watches along the north
        // wall; two who talk half-way along it and one who walks it; one who walks the east side.
        Man("track.check.a", 103.4f, 27.2f, 90f, Soldier(Post("post.check.a", 103.4f, 27.2f, 90f)) with { ChatsWith = "track.check.b" });
        Man("track.check.b", 104.4f, 34.8f, 90f, Soldier(Post("post.check.b", 104.4f, 34.8f, 90f), Post("post.check.walk", 109f, 35.2f, -90f)) with { ChatsWith = "track.check.a" });
        Man("north.patrol", 152f, 5.4f, -90f, Soldier(Post("post.north.east", 156f, 5.4f, 90f), Post("post.north.west", 142f, 5.4f, -90f)));
        // The hill: the mast guard, and a man on the path up from the river.
        Man("hill.mast", 188f, 28.4f, 180f, Soldier(Post("post.mast", 188f, 28.4f, 180f), Post("post.mast.south", 185f, 44f, 0f)), "jungle_crew");
        Man("hill.path", 167f, 58f, 0f, Soldier(Post("post.path.south", 167f, 60f, 180f), Post("post.path.north", 167f, 36f, 0f)));

        // The camp. Two inside the gate, one of whom walks; one round the parade ground; the officer in
        // the command hut and a man at its door; one by the generator; one by the cages; the wicket.
        Man("gate.a", 114.2f, 29.6f, -90f, Soldier(Post("post.gate.a", 114.2f, 29.6f, -90f)) with { ChatsWith = "gate.b" });
        Man("gate.b", 114.2f, 32.6f, -90f, Soldier(Post("post.gate.b", 114.2f, 32.6f, -90f), Post("post.gate.walk", 126f, 31f, 90f)) with { ChatsWith = "gate.a" });
        Man("parade", 124f, 26f, -90f, Soldier(Post("post.parade.nw", 124f, 26f, -90f), Post("post.parade.ne", 144f, 26f, 180f), Post("post.parade.se", 144f, 41f, 90f), Post("post.parade.sw", 126f, 41f, 0f)));
        b.Pad("post.command.desk", Command, new Vector3(121f, CampY, 15f), -90f);
        b.Pad("post.command.door", Command, new Vector3(123f, CampY, 18.6f), 180f);
        b.Guard("command.officer", Command, new Vector3(121f, CampY, 15f), -90f, new GuardDef(GuardKind.Officer, ["post.command.desk", "post.command.door"]), "jungle_officer");
        Man("command.door", 125.4f, 22.2f, 180f, Soldier(Post("post.command.out", 125.4f, 22.2f, 180f)));
        Man("generator.man", 125f, 47f, 90f, Soldier(Post("post.generator", 125f, 47f, 90f), Post("post.generator.east", 128f, 51f, 0f)));
        Man("cages.man", 143.5f, 49f, -90f, Soldier(Post("post.cages", 143.5f, 49f, -90f), Post("post.cages.north", 140f, 44f, 0f)));
        Man("wicket.man", 157f, 31f, -90f, Soldier(Post("post.wicket", 157f, 31f, -90f)));

        // The strongpoint at the gap in the inner wall: two behind its sandbags, watching the gap.
        Man("strong.a", InnerWall + 4.4f, InnerGapNorth - 1.2f, 90f, Soldier(Post("post.strong.a", InnerWall + 4.4f, InnerGapNorth - 1.2f, 90f)));
        Man("strong.b", InnerWall + 4.4f, InnerGapSouth + 0.5f, 90f, Soldier(Post("post.strong.b", InnerWall + 4.4f, InnerGapSouth + 0.5f, 90f)));

        // The gun crews: two to a gun, in helmets, talking.
        Man("crew.west.a", GunWest.X - 1.2f, GunWest.Y + 2.9f, 0f, Soldier(Post("post.crew.west.a", GunWest.X - 1.2f, GunWest.Y + 2.9f, 0f)) with { ChatsWith = "crew.west.b" }, "jungle_crew");
        Man("crew.west.b", GunWest.X + 1.3f, GunWest.Y + 3.1f, 0f, Soldier(Post("post.crew.west.b", GunWest.X + 1.3f, GunWest.Y + 3.1f, 0f)) with { ChatsWith = "crew.west.a" }, "jungle_crew");
        Man("crew.east.a", GunEast.X - 1.1f, GunEast.Y + 2.9f, 0f, Soldier(Post("post.crew.east.a", GunEast.X - 1.1f, GunEast.Y + 2.9f, 0f)) with { ChatsWith = "crew.east.b" }, "jungle_crew");
        Man("crew.east.b", GunEast.X + 1.2f, GunEast.Y + 3.1f, 0f, Soldier(Post("post.crew.east.b", GunEast.X + 1.2f, GunEast.Y + 3.1f, 0f)) with { ChatsWith = "crew.east.a" }, "jungle_crew");

        // What an alarm brings: three, then three more, out of the bunkhouse.
        for (int i = 0; i < 3; i++)
        {
            b.Guard($"reserve.one.{i + 1}", Bunkhouse, new Vector3(149f + i * 2.4f, CampY, 39f), 90f, new GuardDef(Wave: 1, Hidden: true), "jungle_soldier");
            b.Guard($"reserve.two.{i + 1}", Bunkhouse, new Vector3(149f + i * 2.4f, CampY, 41f), 90f, new GuardDef(Wave: 2, Hidden: true), "jungle_soldier");
        }

        // More on the way up (Gavin, 24 Dec 2026: "the level feels quite sparse, probably needs some longer
        // leadup zones with soldiers to kill"): two talking at the bend, one in the cave behind the falls,
        // two in the upper bed, one at the drain's mouth, one on the east side where the wicket was.
        Man("river.bend.a", 66f, 65.5f, -90f, Soldier(Post("post.bend.a", 66f, 65.5f, -90f)) with { ChatsWith = "river.bend.b" });
        Man("river.bend.b", 67.6f, 67f, -90f, Soldier(Post("post.bend.b", 67.6f, 67f, -90f), Post("post.bend.walk", 56f, 74f, -90f)) with { ChatsWith = "river.bend.a" });
        Man("river.cave", 95f, 65f, -90f, Soldier(Post("post.cave", 95f, 65f, -90f)));
        Man("river.pool.a", 150f, 66f, -90f, Soldier(Post("post.pool.a", 150f, 66f, -90f)) with { ChatsWith = "river.pool.b" });
        Man("river.pool.b", 151.4f, 67.6f, -90f, Soldier(Post("post.pool.b", 151.4f, 67.6f, -90f), Post("post.pool.walk", 136f, 75f, -90f)) with { ChatsWith = "river.pool.a" });
        Man("river.drain", 127f, 65f, 180f, Soldier(Post("post.drain", 127f, 65f, 180f), Post("post.drain.west", 112f, 66f, -90f)));
        Man("north.corner", 107f, 5.6f, -90f, Soldier(Post("post.north.corner", 107f, 5.6f, -90f)));
        Man("north.mid.a", 134f, 3.8f, -90f, Soldier(Post("post.north.mid.a", 134f, 3.8f, -90f)) with { ChatsWith = "north.mid.b" });
        Man("north.mid.b", 135.6f, 5f, -90f, Soldier(Post("post.north.mid.b", 135.6f, 5f, -90f), Post("post.north.mid.walk", 122f, 5.4f, -90f)) with { ChatsWith = "north.mid.a" });
        Man("east.patrol", 165f, 14f, 180f, Soldier(Post("post.east.north", 165f, 11f, 180f), Post("post.east.south", 165f, 26f, 0f)));
        Man("hill.wicket", 163f, 33.4f, 90f, Soldier(Post("post.wicket.out", 163f, 33.4f, 90f)));

        // The parties who come looking (Gavin: "some coming at you etc. actively"): nowhere until they
        // set out (BuildMission), then they appear here, far off in the mist, and come for you.
        (int Wave, (float X, float Z)[] At)[] parties =
        [
            (PartyRiver, [(86f, 66.4f), (86.6f, 74f), (84.6f, 75.4f)]),
            (PartyUpper, [(160f, 66f), (161f, 70f), (160f, 74f)]),
            (PartyTrack, [(103.4f, 12f), (104.6f, 16f), (103f, 20f)]),
            (PartyWicket, [(158.4f, 37f), (158.8f, 39f), (158.4f, 41f), (158.8f, 43f)]),
            (PartyHill, [(166f, 3.4f), (168f, 5f), (170f, 3.4f), (172f, 5.4f)]),
        ];
        foreach ((int wave, (float X, float Z)[] at) in parties)
        {
            for (int i = 0; i < at.Length; i++)
            {
                Man($"party.{wave}.{i + 1}", at[i].X, at[i].Z, -90f, new GuardDef(Wave: wave, Hidden: true));
            }
        }

        // The scientists, in the cages: freed, they wait there until the gate is down.
        (float X, float Z, string Outfit)[] kept = [(150f, 50f, "coat_man"), (154f, 51f, "coat_woman"), (157.4f, 49f, "coat_man")];
        for (int i = 0; i < kept.Length; i++)
        {
            b.Person(Scientists[i], s.At(kept[i].X, kept[i].Z, Scientists[i]), s.On(kept[i].X, kept[i].Z), 0f, kept[i].Outfit, FigureRole.Hostage, follows: false);
        }

        // The marksmen in the gate towers (R29; Gavin: "possibly even some snipers ... to change it up"): each
        // stands in his cab above the palisade and fires at whoever his lamp, or any lamp, finds outside.
        // Close under the wall he cannot see you. The north one watches the corner you come round.
        float[] facing = [35f, 90f];
        for (int i = 0; i < Marksmen.Count; i++)
        {
            b.Guard(Marksmen[i], TowerRooms[i], new Vector3(TowerX - 0.4f, CampY + WallTop, (TowerZ0[i] + TowerZ1[i]) / 2f), facing[i], new GuardDef(GuardKind.Soldier, Dummy: true)
            {
                Nest = new NestDef(NestKind.Sniper) { RangeMetres = TowerRangeMetres, NearMetres = 14f, AimSeconds = 1.8f, Damage = 35f },
            }, "jungle_crew");
        }

        // The commandos: in the trees either side of the track, a little way back from the gate. Nowhere
        // until the gate is blown.
        (float X, float Z)[] lieUp = [(105f, 21f), (106.4f, 23.4f), (104.2f, 25f), (105f, 37.4f), (106.4f, 39.4f), (104.2f, 41.6f)];
        for (int i = 0; i < Commandos.Count; i++)
        {
            b.Ally(Commandos[i], s.At(lieUp[i].X, lieUp[i].Z, Commandos[i]), s.On(lieUp[i].X, lieUp[i].Z), -90f, "commando");
        }
    }

    private static void BuildMission(Site s)
    {
        LevelBuilder b = s.Builder;

        // The lines the commandos take in turn: inside the gate, the parade ground, the front of the
        // command hut, then the east side by the guns and the cages.
        (float X, float Z)[][] lines =
        [
            [(118f, 26.4f), (118f, 29.4f), (118f, 32.6f), (118f, 36f), (121f, 30f), (121f, 33f)],
            [(130f, 24.6f), (130.4f, 28f), (130.4f, 34f), (130f, 38f), (133f, 30f), (133f, 33f)],
            [(121f, 23f), (124f, 24f), (128f, 23.4f), (131f, 22.6f), (126f, 26f), (129f, 26.6f)],
            [(141f, 23f), (141f, 28f), (141f, 34f), (142f, 40f), (144.6f, 30f), (144.6f, 33f)],
        ];
        string[][] pads = new string[lines.Length][];
        for (int line = 0; line < lines.Length; line++)
        {
            pads[line] = new string[lines[line].Length];
            for (int i = 0; i < lines[line].Length; i++)
            {
                (float x, float z) = lines[line][i];
                pads[line][i] = $"ally.line.{line + 1}.{i + 1}";
                b.Pad(pads[line][i], s.At(x, z, pads[line][i]), s.On(x, z), -90f);
            }
        }

        // The scientists are safe on the track outside the gate, where the commandos came from.
        string[] outside = [.. b.RoomIds.Where(id => id.StartsWith("ground", StringComparison.Ordinal) && b.RoomOf(id) is RoomDef room
            && room.Outline.All(point => point.X <= CampWest + 0.02f && point.X >= ThicketEast - 0.02f && point.Y >= GateNorth - 6f && point.Y <= GateSouth + 6f))];

        LoadoutItem[] loadout = [new("halden_s"), new("knife"), new("grenade", 3), new("detonator")];
        b.Mission = new MissionDef("Jungle")
        {
            Place = "A river in the interior. Sunset",
            When = "1810 hours. Last light",
            Briefing =
            [
                "A camp at the head of this river holds the plans for the weapon the shipyard's crates were for, and three scientists who would rather not be building it. I am sending you because I trust you to come back.",
                "Go up the river bed alone and quietly: it is the one way they do not watch. Where the river ends, climb the hill, go round the camp by its north wall, and come down on the gate from outside. Set a charge on it and blow it.",
                "A section of commandos will be in the trees by the track from last light. When the gate goes they come in, and they go forward when you do. Find the plans in the command hut. I shall be on the radio the whole time.",
            ],
            Notes =
            [
                new DossierNote("marsh", "Mr Hask's desk has been cleared. I was not asked to do it and I was not told why. Do be careful whom you thank for things."),
                new DossierNote("quill", "Five charges, on you: gate, mast, one for each gun if you are asked for them, and a spare that would suit their generator. Hold Use at the marked place to set one. The detonator is the little box with the guarded switch: take it out like a gun and pull the trigger, and all that are waiting go off together, so stand well back first. A rifle under a tarpaulin in the upper river, below the drain. There are marksmen in the gate towers: they shoot at what their lamps find, so stay out of the light or put it out. The section's kit is not mine and I was not shown it."),
            ],
            Loadout = loadout,
            Kit = [.. Enumerable.Repeat(ItemKind.Charge, ChargesIssued)],
            SafeRooms = outside,
            SafeAfter = "gate",
            Parties =
            [
                new PartyDef(PartyRiver) { Box = [63.5f, GullyNorth, 70.5f, GullySouth], Call = "A PATROL IS COMING DOWN THE RIVER" },
                new PartyDef(PartyUpper) { Box = [104f, GullyNorth, 124f, GullySouth], Call = "MORE OF THEM, FROM UPRIVER" },
                new PartyDef(PartyTrack) { Box = [124f, 0f, 150f, CampNorth], Call = "A PATROL IS COMING ROUND THE WALL" },
                new PartyDef(PartyWicket) { After = "gate", AfterSeconds = 6f, Call = "THEY ARE COMING FROM THE BUNKHOUSE" },
                new PartyDef(PartyHill) { After = "gate", AfterSeconds = 40f, Call = "MORE OF THEM, ROUND BY THE NORTH WALL" },
            ],
            Senses = new SensesDef { SightMetres = MistSightMetres, StepNoiseScale = WetStepScale },

            // The Chief has the radio herself (STORY, missions 7 and 8).
            RadioVoice = "er",

            // A first guess: the river at a careful pace is four or five minutes, the camp as long again.
            TargetSeconds = 600f,
            Objectives =
            [
                new ObjectiveDef("gate", ObjectiveKind.Destroy, "Blow the gate") { Targets = [.. GateLeaves], Radio = "That's the gate. They're coming in. Go forward and they'll go with you." },
                new ObjectiveDef("plans", ObjectiveKind.Collect, "Find the plans") { Targets = [Plans], Radio = "You have them. Well done. Hold on there." },
                new ObjectiveDef("scientists", ObjectiveKind.Rescue, "Free the scientists") { From = "secret" },
                new ObjectiveDef("mast", ObjectiveKind.Use, "Plant a charge on the radio mast") { Targets = [MastCharge], From = "secret" },
                new ObjectiveDef("guns", ObjectiveKind.Destroy, "Destroy the anti-air guns") { Targets = [.. Guns], From = "covert" },
                new ObjectiveDef("camp", ObjectiveKind.Finale, "Take the camp") { After = "gate" },
            ],
            Allies = new AlliesDef([.. Commandos], "gate")
            {
                Lines = pads,
                Call = "THE GATE IS DOWN: THE COMMANDOS ARE COMING IN",
            },
            Finale = new FinaleDef
            {
                // They walk up to you, and you are turned to look at the nearest, before the line.
                AlliesClose = true,
                Message = "THE CAMP HAS FALLEN",
                Line = "I'm sorry, Sparrow. It has to be somebody.",
            },

            // Nobody storms a camp unseen, or without ringing its alarm.
            BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoAlarm, BadgeKind.NoKills],
        };
    }
}
