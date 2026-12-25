using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is in the silo, and what you are there to do. The volcano's garrison, the last of them: a few in
// the control room and on gantry three from the start, and each stage below held back until the gate
// above it lets go, so that nobody opens a gate from the far side. A pair comes up each stair at you.
// Varrick is in his booth and does not fight.
public static partial class Countdown
{
    /// <summary>Anton Varrick, by id.</summary>
    public const string Varrick = "varrick";

    /// <summary>The waves the stages below are held in: gantry two's men, gantry one's, the pit's, the trench's.</summary>
    public const int WaveTwo = 3, WaveOne = 4, WavePit = 5, WaveTrench = 6;

    /// <summary>The waves of the pairs who come up the stairs: the east stair, the west, the pit's.</summary>
    public const int PartyEast = 7, PartyWest = 8, PartyPit = 9;

    /// <summary>
    /// The waves of the pairs R34 added: the one the lift brings behind you while gantry three's gate
    /// goes up, and the three that come out of the pit's ready rooms as its junction boxes go.
    /// </summary>
    public const int PartyLift = 10, PartyReadyOne = 11, PartyReadyTwo = 12, PartyReadyThree = 13;

    /// <summary>Seconds after guidance is down before the lift's pair sets out, and after a junction box goes before its pair does. First guesses.</summary>
    public const float LiftPartySeconds = 3f, ReadyPartySeconds = 2f;

    /// <summary>Seconds after a terminal is worked before the pair on the next stair sets out. A first guess.</summary>
    public const float PartySeconds = 6f;

    /// <summary>The count's name on screen, and the second count's (Covert Agent only).</summary>
    public const string LaunchClock = "launch", LairClock = "lair";

    /// <summary>
    /// The count, by clearance, easiest first: what it starts with, and what each of the first two
    /// terminals adds (the third stops it). First guesses, to be played: on Agent it should never be why
    /// anyone loses (CAMPAIGN).
    /// </summary>
    public static readonly float[] StartSeconds = [180f, 165f, 135f];

    /// <inheritdoc cref="StartSeconds"/>
    public static readonly float[] TerminalAdds = [180f, 150f, 120f];

    /// <summary>What Ellery's code adds, once, if she is alive; and how long after the start she reads it out.</summary>
    public const float ElleryAdds = 120f, ElleryAtSeconds = 12f;

    /// <summary>Covert Agent's second count: from the floor going to the boat.</summary>
    public const float LairSeconds = 90f;

    /// <summary>What Ellery says. Her last words are the only order she ever gives without signing it (STORY).</summary>
    public const string ElleryLine = "Sparrow. Launch room code seven one nine four. It buys two minutes. Come home.";

    /// <summary>Why the mission failed, when the count ran out; and when the second one did.</summary>
    public const string MissileGone = "THE MISSILE HAS GONE", LairBlew = "THE LAIR BLEW WITH YOU IN IT";

    /// <summary>How long the booth's last scene runs before its floor goes. A first guess.</summary>
    public const float FloorGoesSeconds = 23f;

    /// <summary>What Varrick says over the silo's loudspeakers, by how far down you have got.</summary>
    public static readonly string[] VarrickAtTheTop =
    [
        "Sparrow! You came by the lift. Everyone does. I had the stairs built for show.",
        "Do you know what peace costs? I do. I have the invoice. It is very reasonable.",
        "One missile, one summit, one old enemy to blame. And then the whole world buys its umbrella from me.",
        "That is the finest control room money ever dug out of a volcano. Touch nothing.",
        "Your Registry counts paper clips. I count governments. Tell me which of us is serious.",
        "The count is on every wall, Sparrow. I had it made large, so that you could not miss it.",
    ];

    /// <inheritdoc cref="VarrickAtTheTop"/>
    public static readonly string[] VarrickAfterGuidance =
    [
        "Guidance? It knows the way without being told. I hire only the best. Them, and their silence.",
        "You have bought minutes. I buy years. That is the difference between a clerk and a man of vision.",
        "Peace is a product, Sparrow. Somebody has to manufacture the demand.",
        "My guards are paid by the head. Yours, in particular. Do be careful on the stairs.",
        "Those tanks are full. I would not fire a gun near them. But then I am not a vandal.",
    ];

    /// <inheritdoc cref="VarrickAtTheTop"/>
    public static readonly string[] VarrickAfterFuel =
    [
        "The fuel is aboard already! You are turning off a tap over a full bath!",
        "Do you imagine they will thank you? They will cut your budget and promote the man who sent you.",
        "I offered Corvane a fortune to stop you before the stairs. I see now what a fortune buys.",
        "One gantry left, and the best of them are on it. I chose them for their lack of imagination.",
    ];

    /// <inheritdoc cref="VarrickAtTheTop"/>
    public static readonly string[] VarrickInThePit =
    [
        "Stopped? Stopped! It is a postponement. I have postponed before. I am very good at it.",
        "This glass was made for a head of state. Shoot it all you like. He never did get to use it.",
        "Kill him! He is one man with a borrowed gun and a pension. Kill him and I double everything!",
        "Leave those boxes alone! They are not yours! Somebody stop him touching my boxes!",
        "I can make you rich. I can make you a minister. I have made ministers out of much less.",
        "You are costing me money by the second, Sparrow. I want you to know that I am keeping count.",
    ];

    /// <summary>The booth's last scene: he is on the telephone, and then nobody is on the other end.</summary>
    public static readonly CollapseLine[] VarrickOnTheTelephone =
    [
        new(1f, "No. No, wait. Operator! Get me the number. The other number. Now!") { Clip = "telephone" },
        new(6.5f, "It is Varrick. There has been a delay. Only a delay. I need a little more time."),
        new(12.5f, "A week. Three days! I have always delivered. You know that I have always delivered."),
        new(18.5f, "Hello? Hello? ...They have hung up. They never hang up.") { Clip = "telephone_dead" },
    ];

    /// <summary>How long the booth's floor, his desk and he are seen to fall for before they are gone. A first guess.</summary>
    public const float FloorDropSeconds = 1.1f;

    /// <summary>
    /// The missile going, if the count runs out: how long it is seen to climb, and how hard it is
    /// pulled. Six seconds at this pull is 43 m, which takes its tail out of the top of the silo.
    /// First guesses.
    /// </summary>
    public const float MissileRiseSeconds = 6f, MissileRisePull = 2.4f;

    /// <summary>
    /// What the silo's men wear: Varrick's own people, as LAIR's are (the same base, one lift down), so
    /// the house guard's teal and a foreman's suit for whoever leads a deck. Until R34's merge they wore
    /// CAVES' grey, because LAIR's outfits were being made in another session.
    /// </summary>
    public const string SoldierOutfit = "house_guard", OfficerOutfit = "lair_foreman";

    private static void BuildPeople(LevelBuilder b)
    {
        // A man at his post: on duty from the start, or held in a wave until his stage is opened.
        void Man(string id, string room, float x, float y, float z, float yaw, int wave = 0, bool officer = false, bool hidden = true)
        {
            Vector3 at = new(x, y, z);
            b.Pad("post." + id, room, at, yaw);
            b.Guard(id, room, at, yaw, new GuardDef(officer ? GuardKind.Officer : GuardKind.Soldier, ["post." + id], Wave: wave, Hidden: wave > 0 && hidden),
                officer ? OfficerOutfit : SoldierOutfit);
        }

        // The control room: two at the desks, watching the missile and not the lift. One in the computer hall.
        Man("control.1", Control, -4.5f, ControlY, -10.4f, 180f);
        Man("control.2", Control, 4.5f, ControlY, -10.4f, 180f);
        Man("hall.1", Hall, 20f, ControlY, -11f, 90f);

        // Gantry three: four, and the one by the terminal is their officer.
        float y = GantryThreeY;
        Man("g3.1", Side(3, "n"), -1.5f, y, -7.3f, 90f);
        Man("g3.2", Side(3, "n"), 6f, y, -7.3f, 90f, officer: true);
        Man("g3.3", Side(3, "e"), 7.3f, y, 1.6f, 0f);
        Man("g3.4", Side(3, "s"), 0.6f, y, 7.3f, 90f);

        // Gantry two: four, until the gate above lets go.
        y = GantryTwoY;
        Man("g2.1", Side(2, "e"), 7.3f, y, -1.5f, 0f, WaveTwo);
        Man("g2.2", Side(2, "s"), 1.6f, y, 7.6f, -90f, WaveTwo, officer: true);
        Man("g2.3", Side(2, "s"), -6.5f, y, 7.3f, -90f, WaveTwo);
        Man("g2.4", Side(2, "w"), -7.3f, y, -1f, 0f, WaveTwo);

        // Gantry one: four on the ring, and three in the pump room on the way round Corvane's door.
        y = GantryOneY;
        Man("g1.1", Side(1, "n"), 3f, y, -7.3f, 90f, WaveOne);
        Man("g1.2", Side(1, "w"), -7.3f, y, -0.6f, 0f, WaveOne, officer: true);
        Man("g1.3", Side(1, "s"), -3f, y, 7.3f, 90f, WaveOne);
        Man("g1.4", Side(1, "e"), 7.3f, y, 2f, 180f, WaveOne);
        Man("pump.1", Pump, -19.5f, y, -10.4f, -90f, WaveOne);
        Man("pump.2", Pump, -16.4f, y, -7f, -90f, WaveOne);

        // The pit: his last six.
        Man("pit.1", PitSide("w"), -7.6f, PitY, -2.6f, 180f, WavePit);
        Man("pit.2", PitSide("e"), 8.5f, PitY, 3.4f, 180f, WavePit);
        Man("pit.3", PitSide("n"), -3f, PitY, -7.4f, 180f, WavePit);
        Man("pit.4", PitSide("s"), 4.4f, PitY, 7.2f, 90f, WavePit, officer: true);
        Man("pit.5", Apron, -5.4f, PitY, -15.4f, 180f, WavePit);
        Man("pit.6", Apron, 5.4f, PitY, -15f, 180f, WavePit);

        // Four on the way out, who are there when the trench's door goes up: two at the foot of the
        // ramp, and two on the jetty between you and the boat.
        Man("trench.1", Trench[2], 51.4f, SeaSideY, -1.6f, 90f, WaveTrench);
        Man("trench.2", Trench[2], 55.6f, SeaSideY, 1.4f, 90f, WaveTrench);
        Man("jetty.1", Jetty, 63.5f, SeaSideY, -1.7f, 90f, WaveTrench);
        Man("jetty.2", Jetty, 66.5f, SeaSideY, 1.7f, 90f, WaveTrench);

        // The pairs who come: nowhere until they set out (BuildMission), then they come for you. One
        // by the lift behind you while gantry three's gate goes up; one up each stair; and three out
        // of the pit's ready rooms as its junction boxes go.
        (int Wave, string Room, float Y, (float X, float Z)[] At)[] parties =
        [
            (PartyLift, Lift, ControlY, [(-0.7f, -19.3f), (0.7f, -19.3f)]),
            (PartyEast, EastStairFoot, GantryTwoY, [(10.9f, -9.6f), (12.6f, -8.4f)]),
            (PartyWest, WestStairFoot, GantryOneY, [(-12.6f, -9.7f), (-11f, -8.2f)]),
            (PartyPit, PitStairFoot, PitY, [(-8.3f, 10.9f), (-6.8f, 12.7f)]),
            (PartyReadyOne, ReadyWest, PitY, [(-12.5f, -1.5f), (-14.2f, 1.2f)]),
            (PartyReadyTwo, ReadyEast, PitY, [(12f, -15.4f), (14.4f, -16.4f)]),
            (PartyReadyThree, ReadyWest, PitY, [(-11.6f, 1.6f), (-14.6f, -2.4f)]),
        ];
        foreach ((int wave, string room, float floor, (float X, float Z)[] at) in parties)
        {
            for (int i = 0; i < at.Length; i++)
            {
                b.Guard($"party.{wave}.{i + 1}", room, new Vector3(at[i].X, floor, at[i].Z), 0f, new GuardDef(Wave: wave, Hidden: true), SoldierOutfit);
            }
        }

        // Varrick, at his desk behind the glass, facing the pit. He sees and hears nothing but himself.
        b.Figure(Varrick, Booth, new Vector3(0f, PitY, -21.9f), 180f, "idle", "guest_dark");

        // The lift has brought you: you step out facing the control room.
        Vector3 start = new(0f, ControlY, -18.9f);
        foreach (string bay in Bays)
        {
            b.Pad("bay." + bay, Lift, start, 180f);
        }

        b.Pad(HalcyonRig.StartPad, Lift, start, 180f);
    }

    private static void BuildMission(LevelBuilder b, List<string> missile, bool elleryAlive)
    {
        List<ClockAddDef> adds =
        [
            new ClockAddDef { After = "guidance", Seconds = TerminalAdds, Message = "GUIDANCE IS DOWN: THE COUNT IS PUT BACK" },
            new ClockAddDef { After = "fuel", Seconds = TerminalAdds, Message = "THE FUEL IS OFF: THE COUNT IS PUT BACK" },
        ];
        if (elleryAlive)
        {
            adds.Add(new ClockAddDef { AtSeconds = ElleryAtSeconds, Seconds = [ElleryAdds], Radio = ElleryLine, Message = "ELLERY'S CODE: TWO MINUTES MORE" });
        }

        b.Mission = new MissionDef("Countdown")
        {
            Place = "Under the volcano. The silo",
            When = "0540 hours. The count is running",
            Briefing =
            [
                "The lift from his dining room goes down to one place, and the missile is in it. It is fuelled, it is aimed at the summit, and its count has started. Nobody is coming. There is you.",
                "The silo goes down in stages: the control room, then three gantries round the missile, then the pit. Each gantry has a launch terminal. Shut down guidance on the third and the fuel on the second, and each puts the count back. Lock the clamps on the first and it stops. Each gate down opens when its terminal is done, and not before.",
                "Varrick is at the bottom, in a booth made to keep a launch out. He will not come out of it and he will not stop talking. Four junction boxes round the pit work its shutters. After him there is one way out: the flame trench, east, to the sea. Marsh has a boat there. H.",
                "At Secret Agent clearance and above: wipe the launch computers in the hall off the control room. It takes twenty seconds and the count does not wait. At Covert Agent clearance: when he is done with, the mountain will not stand long. Be on the boat before it goes.",
            ],
            Notes =
            [
                new DossierNote("marsh", "I have borrowed a boat. Its owner does not know and I should like to return it. The trench comes out where the cliff is burnt black: you cannot miss it, though I expect you will try. O."),
                new DossierNote("quill", "A Kolt, a Harrow, three grenades. Nothing clever this time: there was no time to make it, and nothing I make would go through that glass. Do not shoot the green tanks on the second gantry while you are standing on the second gantry. Pemberton read a count backwards once. We found his watch."),
            ],
            Loadout = [new LoadoutItem("kolt_varga_74"), new LoadoutItem("harrow12"), new LoadoutItem("grenade", 3)],

            // A first guess: the three terminals in five minutes, the pit in three, and out.
            TargetSeconds = 540f,
            Objectives =
            [
                new ObjectiveDef("guidance", ObjectiveKind.Use, "Shut down guidance at the terminal on gantry three") { Targets = [Terminal(3)], Radio = "Guidance is down and the count is put back. The east stair. Go." },
                new ObjectiveDef("fuel", ObjectiveKind.Use, "Shut off the fuel at the terminal on gantry two") { Targets = [Terminal(2)], After = "guidance", Radio = "The fuel is off. One more. The west stair." },
                new ObjectiveDef("stop", ObjectiveKind.Use, "Stop the launch at gantry one's clamps") { Targets = [Terminal(1)], After = "fuel", Radio = "The count has stopped. Now Varrick. He is in the pit." },
                new ObjectiveDef("shutters", ObjectiveKind.Disable, "Break the four junction boxes that work Varrick's shutters") { Targets = [.. Boxes], After = "stop", Radio = "His shutters are up. He has nowhere left to go." },
                new ObjectiveDef("varrick", ObjectiveKind.Eliminate, "Beat Varrick") { Targets = [Varrick], Radio = "He is gone, and the floor with him. The trench, east. Run." },
                new ObjectiveDef("wipe", ObjectiveKind.Use, "Wipe the launch computers in the hall off the control room") { Targets = [WipeTerminal], From = "secret", Radio = "Wiped. He cannot build another from that." },
                new ObjectiveDef("blow", ObjectiveKind.Avoid, "Escape before the lair blows") { Rule = AvoidRule.OutOfTime, From = "covert" },
                new ObjectiveDef("out", ObjectiveKind.Escape, "Get out by the flame trench to the boat") { Targets = [Boat] },
            ],
            Clocks =
            [
                new ClockDef(LaunchClock, "LAUNCH")
                {
                    StartSeconds = StartSeconds, Stops = "stop", Fails = "stop", Why = MissileGone, Adds = [.. adds], Gone = [.. missile],
                    StopMessage = "THE COUNT HAS STOPPED", WarnAt = [120f, 60f, 30f, 10f],
                    RiseSeconds = MissileRiseSeconds, RisePull = MissileRisePull,
                },
                new ClockDef(LairClock, "THE LAIR")
                {
                    StartSeconds = [0f, 0f, LairSeconds], After = "varrick", Fails = "blow", Why = LairBlew,
                    StartMessage = "THE MOUNTAIN IS GOING: NINETY SECONDS TO THE BOAT", WarnAt = [30f, 10f],
                },
            ],
            Tannoy = new TannoyDef(Varrick)
            {
                Until = "shutters", Clip = Bodies.StoryClips.Microphone.Name,
                Sets =
                [
                    new TannoySet(VarrickAtTheTop),
                    new TannoySet(VarrickAfterGuidance) { After = "guidance" },
                    new TannoySet(VarrickAfterFuel) { After = "fuel" },
                    new TannoySet(VarrickInThePit) { After = "stop", Loop = true },
                ],
            },
            Collapse = new CollapseDef("shutters")
            {
                Who = Varrick, Lines = VarrickOnTheTelephone, FallSeconds = FloorGoesSeconds, DropSeconds = FloorDropSeconds,
                Props = [BoothFloor, BoothDesk, BoothPhone, BoothMic], Figures = [Varrick], Rooms = [Booth],
                StartMessage = "THE SHUTTER IS UP: HE IS ON THE TELEPHONE", FallMessage = "THE FLOOR OF THE BOOTH HAS GONE, AND VARRICK WITH IT",
            },
            Unlocks =
            [
                new UnlockDef("guidance", GateThree, GantryThreeY + 1f) { Message = "THE GATE TO THE EAST STAIR IS GOING UP", Wave = WaveTwo, Opens = true },
                new UnlockDef("fuel", GateTwo, GantryTwoY + 1f) { Message = "THE GATE TO THE WEST STAIR IS GOING UP", Wave = WaveOne, Opens = true },
                new UnlockDef("stop", GateOne, GantryOneY + 1f) { Message = "THE GATE TO THE PIT IS GOING UP", Wave = WavePit, Opens = true },
                new UnlockDef("shutters", ShutterDoor, PitY + 1f) { Opens = true },
                new UnlockDef("varrick", TrenchDoor, PitY + 1f) { Message = "THE FLAME TRENCH IS OPEN", Wave = WaveTrench, Opens = true },
            ],
            Parties =
            [
                new PartyDef(PartyLift) { After = "guidance", AfterSeconds = LiftPartySeconds, Call = "THE LIFT HAS BROUGHT TWO MORE: BEHIND YOU" },
                new PartyDef(PartyEast) { After = "guidance", AfterSeconds = PartySeconds, Call = "TWO MORE, COMING UP THE EAST STAIR" },
                new PartyDef(PartyWest) { After = "fuel", AfterSeconds = PartySeconds, Call = "TWO MORE, COMING UP THE WEST STAIR" },
                new PartyDef(PartyPit) { After = "stop", AfterSeconds = PartySeconds, Call = "TWO MORE, COMING UP FROM THE PIT" },

                // "Break them under fire": each box that goes brings two more out of a ready room.
                new PartyDef(PartyReadyOne) { After = "shutters", AfterCount = 1, AfterSeconds = ReadyPartySeconds, Call = "ONE BOX DOWN: TWO MORE, FROM THE WEST READY ROOM" },
                new PartyDef(PartyReadyTwo) { After = "shutters", AfterCount = 2, AfterSeconds = ReadyPartySeconds, Call = "TWO BOXES DOWN: TWO MORE, FROM BESIDE THE BOOTH" },
                new PartyDef(PartyReadyThree) { After = "shutters", AfterCount = 3, AfterSeconds = ReadyPartySeconds, Call = "THREE BOXES DOWN: THE LAST OF THEM, FROM THE WEST" },
            ],
            Falls = [.. TrenchFalls],

            // The men of each stage keep their posts; it is the pairs who come for you (R34). R31 held
            // the stages in waves 3 to 6, which are numbers a party's pressing takes for its own, so
            // once the first pair was out everyone below ran up the stairs: the pit was empty by the
            // time anyone reached it.
            PartiesPressFrom = PartyEast,
            Cues =
            [
                new RadioCueDef("The count is running. Three terminals, one to a gantry. The stair is on your right.") { Rooms = [Control], NotBefore = 1.5f },
                new RadioCueDef("Gantry three. The guidance terminal is on the north side, past the stair you came by.") { Rooms = [Side(3, "w")] },
                new RadioCueDef("Gantry two is the fuel. One stray round in those tanks and the whole deck goes.") { Rooms = [Side(2, "n")] },
                new RadioCueDef("Gantry one. The clamps are on the west wall. Lock them and it goes nowhere.") { Rooms = [Side(1, "n")] },
                new RadioCueDef("He is behind armoured glass. Four junction boxes round the pit work his shutters.") { Rooms = [PitSide("s")] },
                new RadioCueDef("That is the flame trench. It comes out at the sea, and there is a boat. Run.") { Rooms = [Trench[0]] },
            ],

            // Nobody gets down a silo full of the garrison unseen, or without a shot.
            BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        };
    }
}
