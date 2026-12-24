using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is on the quay, and what you are there to do. Five men in nests: a marksman in each crane and one
// on the freighter's bridge, and a spotter with a searchlight on the harbour office and on the east end
// of the long shed. Eleven on the ground in rain capes, walking the apron, the lanes, the road and the
// rail yard, with one at the camera screens and two aboard. And one man who is not theirs, a long way off.
public static partial class Shipyard
{
    /// <summary>The marksmen, west to east.</summary>
    public static IReadOnlyList<string> Snipers { get; } = ["nest.crane.west", "nest.crane.east", "nest.bridge"];

    /// <summary>The spotters, west to east; and the searchlights they work, in the same order.</summary>
    public static IReadOnlyList<string> Spotters { get; } = ["nest.office", "nest.shed"];

    /// <inheritdoc cref="Spotters"/>
    public static IReadOnlyList<string> Spotlights { get; } = ["spot.office", "spot.shed"];

    /// <summary>The yard's cameras.</summary>
    public static IReadOnlyList<string> Cameras { get; } = ["cam.road", "cam.apron", "cam.gangway"];

    /// <summary>The spot on the freighter's deck cargo the tracker goes on, and the cargo to be photographed.</summary>
    public const string TrackerSpot = "ship.spot.tracker", CargoSpot = "box.cargo.spot", CargoPhoto = "shipyard.cargo";

    /// <summary>Hask's matchbook: the mission's hidden evidence (STORY, mission 7).</summary>
    public const string Matchbook = "shipyard.matchbook";

    /// <summary>The silenced rifle left in the open container, and the man glimpsed on the far jetty.</summary>
    public const string Silencer = "shipyard.silencer", Hask = "hask";

    /// <summary>The jetty across the water that nobody can get to.</summary>
    public const string FarJetty = "jetty.far";

    /// <summary>
    /// How the yard's men see and hear in the rain: not as far as on a clear night, and a footstep
    /// carries eight tenths as far. First guesses.
    /// </summary>
    public const float GuardSightMetres = 24f, RainStepScale = 0.8f;

    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    private static void BuildPeople(Site s)
    {
        LevelBuilder b = s.Builder;
        string Post(string id, float x, float z, float yaw, string? room = null, float y = 0f)
        {
            b.Pad(id, room ?? s.Ground(x, z), new Vector3(x, y, z), yaw);
            return id;
        }

        void Patrol(string id, bool officer, params (float X, float Z, float Yaw)[] beat)
        {
            string[] route = new string[beat.Length];
            for (int i = 0; i < beat.Length; i++)
            {
                route[i] = Post($"post.{id}.{i + 1}", beat[i].X, beat[i].Z, beat[i].Yaw);
            }

            b.Guard(id, s.Ground(beat[0].X, beat[0].Z), new Vector3(beat[0].X, 0f, beat[0].Z), beat[0].Yaw, new GuardDef(officer ? GuardKind.Officer : GuardKind.Soldier, route), "rain_cape");
        }

        // On the ground, west to east.
        Patrol("apron.west", false, (42f, 50f, FaceEast), (86f, 50f, FaceWest));
        Patrol("lane.west", false, (59.5f, 12f, FaceSouth), (59.5f, 35f, FaceNorth));
        Patrol("road.west", false, (48f, 12f, FaceEast), (90f, 12f, FaceWest));
        Patrol("railyard", true, (94f, 18f, FaceEast), (127f, 18f, FaceSouth), (145f, 30f, FaceWest), (110f, 34f, FaceNorth));
        Patrol("apron.mid", false, (96f, 50f, FaceEast), (144f, 50f, FaceWest));
        Patrol("lane.east", false, (165.5f, 12f, FaceSouth), (165.5f, 35f, FaceNorth));
        Patrol("road.east", false, (150f, 12f, FaceEast), (198f, 12f, FaceWest));
        Patrol("gangway", false, (202.6f, 33.5f, FaceWest));

        // More on the ground than there were (R29): each yard has someone between its gate and the next.
        Patrol("apron.east", false, (154f, 50f, FaceEast), (196f, 50f, FaceWest));
        Patrol("gate.west", false, (84f, 41f, FaceWest), (72f, 36f, FaceWest));
        Patrol("gate.mid", false, (142f, 41f, FaceWest), (134f, 34f, FaceWest));
        Patrol("gate.east", true, (196f, 41f, FaceWest), (190f, 36f, FaceWest));

        // The man at the camera screens, in the harbour office.
        b.Guard("office.watch", OfficeFront, new Vector3(119.4f, 0f, 41.5f), FaceWest, new GuardDef(GuardKind.Soldier, [Post("post.office.watch", 119.4f, 41.5f, FaceWest, OfficeFront)]), "rain_cape");

        // Aboard: one who walks her west side past the gangway's head, and her mate by the hatches.
        b.Guard("ship.side", "ship.side.w.fore", new Vector3(210f, DeckY, 9f), FaceSouth, new GuardDef(GuardKind.Soldier,
            [Post("post.ship.side.1", 210f, 9f, FaceSouth, "ship.side.w.fore", DeckY), Post("post.ship.side.2", 210f, 37f, FaceNorth, "ship.side.w.aft", DeckY)]), "rain_cape");
        b.Guard("ship.mate", ShipDeck, new Vector3(226.5f, DeckY, 22f), FaceWest, new GuardDef(GuardKind.Officer,
            [Post("post.ship.mate.1", 226.5f, 22f, FaceWest, ShipDeck, DeckY), Post("post.ship.mate.2", 226.5f, 8.5f, FaceSouth, ShipDeck, DeckY)]), "rain_cape");

        // The nests. A marksman looks west, the way you come; he sees what is lit, or near, or has
        // just fired without the thunder to hide it. They are dummies to the ordinary senses: a man
        // at a scope or a searchlight is not listening for footsteps.
        GuardDef Marksman(CardLevel pass = CardLevel.None) => new(GuardKind.Soldier, Dummy: true, Carries: pass) { Nest = new NestDef(NestKind.Sniper) };
        GuardDef Spotter(string light, CardLevel pass = CardLevel.None) => new(GuardKind.Soldier, Dummy: true, Carries: pass) { Nest = new NestDef(NestKind.Spotter) { Light = light } };

        // Each gate's pass is on the man in the nest that watches it (R29): the west crane's has the first
        // yard's, the office's searchlight man the rail yard's, the east crane's the gangway's.
        b.Guard(Snipers[0], CraneWest, new Vector3(62.3f, CabY, 41f), FaceWest, Marksman(CardLevel.Blue), "rain_cape");
        b.Guard(Snipers[1], CraneEast, new Vector3(168.3f, CabY, 41f), FaceWest, Marksman(CardLevel.Red), "rain_cape");
        b.Guard(Snipers[2], ShipBridge, new Vector3(213.3f, BridgeY, 46f), FaceWest, Marksman(), "rain_cape");
        b.Guard(Spotters[0], OfficeRoof, new Vector3(120.8f, OfficeRoofY, 40f), FaceWest, Spotter(Spotlights[0], CardLevel.Amber), "rain_cape");
        b.Guard(Spotters[1], ShedRoof, new Vector3(196f, ShedRoofY, 5.6f), 135f, Spotter(Spotlights[1]), "rain_cape");

        // Their searchlights: the office's sweeps the apron and the rail yard to the west of it; the
        // shed's, the road and the lanes of the east rows, and the high road along the shed's roof.
        void Searchlight(string id, string room, Vector3 at, float yaw, float sweep, float pitch, float range, float period) => b.MovingLight(new MovingLightDef
        {
            Id = id, Room = room, Position = at, Kind = MovingLightKind.Sweep, Colour = new Vector3(2.3f, 2.2f, 1.9f), Range = range,
            ConeDegrees = 20f, YawDegrees = yaw, PitchDegrees = pitch, SweepDegrees = sweep, PeriodSeconds = period, Spotlight = true,
        });
        Searchlight(Spotlights[0], OfficeRoof, new Vector3(119.45f, OfficeRoofY + 1.5f, 40f), FaceWest, 64f, -6f, 62f, 11f);
        Searchlight(Spotlights[1], ShedRoof, new Vector3(195.2f, ShedRoofY + 1.45f, 6.4f), 135f, 80f, -14f, 52f, 9f);
        b.Prop("spot.office.stand", OfficeRoof, new Vector3(119.35f, OfficeRoofY, 39.9f), new Vector3(119.55f, OfficeRoofY + 1.3f, 40.1f), "hull_rust", 1f);
        b.Prop("spot.office.drum", OfficeRoof, new Vector3(119.2f, OfficeRoofY + 1.3f, 39.75f), new Vector3(119.7f, OfficeRoofY + 1.75f, 40.25f), "hull_plate", 0.5f);
        b.Prop("spot.shed.stand", ShedRoof, new Vector3(195.1f, ShedRoofY, 6.3f), new Vector3(195.3f, ShedRoofY + 1.3f, 6.5f), "hull_rust", 1f);
        b.Prop("spot.shed.drum", ShedRoof, new Vector3(194.95f, ShedRoofY + 1.3f, 6.15f), new Vector3(195.45f, ShedRoofY + 1.75f, 6.65f), "hull_plate", 0.5f);

        // The far jetty, across the water south of the east rows: a lamp, and a man hurrying along it
        // who is no part of the yard. Nothing reaches it; he is gone by the time you are at the gangway.
        string jetty = b.Box(FarJetty, 150f, 72f, 196f, 75f, 0f, 3f, Quay, room => Open(room) with { RailEdges = [North, East, South, West], RailHeight = 0.9f });
        b.Pad("hask.west", jetty, new Vector3(153f, 0f, 73.5f), FaceEast);
        b.Pad("hask.east", jetty, new Vector3(193f, 0f, 73.5f), FaceWest);
        b.Stroller(Hask, jetty, new Vector3(160f, 0f, 73.5f), FaceEast, "plainclothes", "hask.east", "hask.west");
        b.Prop("jetty.post", jetty, new Vector3(171.9f, 0f, 72.15f), new Vector3(172.1f, 4f, 72.35f), "hull_rust", 1f);
        b.Lamp("jetty.lamp", jetty, new Vector3(172f, 4.05f, 72.25f), SodiumLamp, 16f);
        b.Scenery("jetty.piles", jetty, new Vector3(150f, SeaY - 1.5f, 72f), new Vector3(196f, -0.03f, 75f), "hull_rust", 3f);

        b.Pad("bay." + LampBay, s.Ground(46f, 52.6f), new Vector3(46f, 0f, 52.6f), -55f);
        b.Pad(StartPad, WarehouseRoof, StartAt, FaceEast);
        b.Pad(HalcyonRig.StartPad, WarehouseRoof, StartAt, FaceEast);
    }


    private static void BuildMission(Site s) => s.Builder.Mission = new MissionDef("Shipyard")
    {
        Place = "A commercial quay. Rain",
        When = "0320 hours. A storm over the harbour",
        Briefing =
        [
            "A freighter at the east end of this quay sails before light with crates that are not on her manifest. Put a tracker on her deck cargo and come away. Nobody is to know she was visited.",
            "You go in by boat at the west end and up onto the warehouse roof. The quay is three fenced yards, and each gate wants a pass. The passes are on the men who watch from above: the marksman in the west crane has the first, the searchlight man on the harbour office the second, the marksman in the east crane the one for her gangway. They see what is lit. Put each down, go up for his pass, and go on east. A third marksman is on her bridge and a second searchlight on the long shed.",
            "Your rifle is loud. There is a storm over the harbour: count three from each flash and fire under the thunder, and nobody will hear it. A silencer has been left in the open container at the south-east corner of the first rows. Leave by either boat.",
            "At Secret Agent clearance and above: photograph what is in the open crate in the second rows, and put the yard's three cameras out; their breaker is in the harbour office. At Covert Agent clearance the two searchlight men are to go down, and no shot of yours is to be heard before they have.",
        ],
        Notes =
        [
            new DossierNote("ellery", "Control Officer Hask is not available. I shall be on your radio myself tonight. I am told I have a soothing voice. Do be careful, Sparrow. E."),
            new DossierNote("marsh", "Take a waterproof. I would say more, but these days one's notes are read. So: take a waterproof. O."),
            new DossierNote("quill", "One Longacre, as loud as its maker intended. One Barnacle: a magnetic tracker. Keep away from pacemakers, compasses and Pemberton. One camera. There are rounds in the crane cabs if you can get up to them. Dry your feet afterwards."),
        ],
        Handler = "ellery",
        Loadout = [new LoadoutItem("longacre"), new LoadoutItem("halden_s"), new LoadoutItem("knife")],
        Kit = [ItemKind.Tracker, ItemKind.Camera],
        Senses = new SensesDef { SightMetres = GuardSightMetres, StepNoiseScale = RainStepScale, DarkBelow = DarkBelow, LitAbove = LitAbove },

        // A guess: ten minutes for someone who waits for the thunder.
        TargetSeconds = 600f,
        Cues =
        [
            new RadioCueDef("Sparrow, it is Ellery. Tonight you have me on the radio.") { Rooms = [WarehouseRoof] },
            new RadioCueDef("Count three from the lightning. Fire under the thunder.") { Rooms = [WarehouseRoof], NotBefore = 7f },
            new RadioCueDef("West crane is clear. He has the first gate's pass. Go up.") { WhenDown = Snipers[0] },
            new RadioCueDef("Guard coming round the vans on your left. Wait for him.") { Box = [90f, 8f, 96f, 36f], Unless = "railyard" },
            new RadioCueDef("That light is out. He has the second gate's pass.") { WhenDown = Spotters[0] },
            new RadioCueDef("East crane clear. Gangway pass is his. Rifle on her bridge.") { WhenDown = Snipers[1] },
            new RadioCueDef("Two of them in the east lanes. Keep to the dark side.") { Box = [146f, 8f, 152f, 36f] },
            new RadioCueDef("Good. That is the last light.") { WhenDown = Spotters[1] },
            new RadioCueDef("Her bridge is clear. Go aboard.") { WhenDown = Snipers[2] },
            new RadioCueDef("A man on the far jetty, running. Leave him to me.") { Box = [176f, 44f, 200f, 56f] },
            new RadioCueDef(string.Empty) { Rooms = [.. Gangway, GangwayHead], Hides = Hask },
        ],
        Objectives =
        [
            new ObjectiveDef("tracker", ObjectiveKind.Use, "Plant the Barnacle on the freighter's deck cargo") { Targets = [TrackerSpot], Radio = "It is on. Now come away, by the water, either end." },
            new ObjectiveDef("cargo", ObjectiveKind.Collect, "Photograph what is in the open crate in the second rows") { Targets = [CargoPhoto], From = "secret", Radio = "So that is her cargo. Wreck the lot if you can, Sparrow." },
            new ObjectiveDef("cameras", ObjectiveKind.Disable, "Put out the yard's three cameras") { Targets = [.. Cameras], From = "secret" },
            new ObjectiveDef("spotters", ObjectiveKind.Eliminate, "Drop both searchlight men") { Targets = [.. Spotters], From = "covert" },
            new ObjectiveDef("unheard", ObjectiveKind.Avoid, "Let no shot of yours be heard before they are down") { Rule = AvoidRule.Heard, Until = "spotters", From = "covert" },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Leave by either boat") { Targets = [PontoonWest, PontoonEast] },
        ],
    };
}
