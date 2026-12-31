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

    /// <summary>The launch count's name, and the name of the base's own destruction on the way out (every clearance, since R36).</summary>
    public const string LaunchClock = "launch", LairClock = "lair";

    /// <summary>
    /// The count, by clearance, easiest first: what it starts with, what each of the first two terminals
    /// adds (the third stops it), and the most it may ever show. R36, from Gavin's own play ("On agent the
    /// timer wasn't even close to being a threat, I ended with like 6 minutes on the clock"): each
    /// terminal now buys about what the next leg costs a good player and no more, and nothing can be
    /// banked past the cap, so the count is short on every leg and not only the first. First guesses,
    /// set from the bot (R36_COUNTDOWN.md has its margins). Secret and Covert Agent start with more
    /// because they have the computer hall to wipe first, which is half a minute there and back.
    /// </summary>
    public static readonly float[] StartSeconds = [90f, 130f, 120f];

    /// <inheritdoc cref="StartSeconds"/>
    public static readonly float[] TerminalAdds = [70f, 65f, 60f];

    /// <inheritdoc cref="StartSeconds"/>
    public static readonly float[] MostSeconds = [100f, 95f, 85f];

    /// <summary>
    /// What Ellery's code adds, once, if she is alive, and how long after the start she reads it out.
    /// Two minutes, as she says and as was settled; it is not held to the cap, so it is two minutes.
    /// Against R36's shorter count that is worth the whole first leg and most of the second: with her
    /// alive only the last gantry is against the clock.
    /// </summary>
    public const float ElleryAdds = 120f, ElleryAtSeconds = 12f;

    /// <summary>
    /// The way out, by clearance, easiest first: how long from the alarm until the base goes up
    /// with whoever is still in it. Every clearance, and it kills (R36; R31 gave only Covert Agent a
    /// second count, and it killed nobody). First guesses, set from the bot: on Agent it is out in about
    /// 33 to 49 seconds from Varrick's end, somebody 1.8 times as slow is just in time, and three times as slow is not.
    /// </summary>
    public static readonly float[] EscapeSeconds = [85f, 70f, 60f];

    /// <summary>
    /// Seconds from Varrick's end to the base's voice and its alarm: long enough for the radio to say its
    /// line about him (just over six, with its static) before another voice speaks. A first guess.
    /// </summary>
    public const float DestructAfterSeconds = 6.5f;

    /// <summary>What Ellery says. Her last words are the only order she ever gives without signing it (STORY).</summary>
    public const string ElleryLine = "Sparrow. Launch room code seven one nine four. It buys two minutes. Come home.";

    /// <summary>Why the mission failed, when the count ran out; and what the screen says when the base goes up with you in it.</summary>
    public const string MissileGone = "THE MISSILE HAS GONE", LairBlew = "THE LAIR BLEW WITH YOU IN IT";

    /// <summary>
    /// What the base's own voice says, with the time put in from the clock itself (ClockDef.StartSay):
    /// the launch's warnings, and its destruction. Written by Claude (R36), for Gavin to check. The time
    /// has to come early in a line: a clip is named by the first four dozen letters of what it says.
    /// </summary>
    public const string LaunchWarnSay = "Launch in {0}.", DestructStartSay = "Attention. Self destruct in {0}. Leave the base.", DestructWarnSay = "This base will destroy itself in {0}.";

    /// <summary>
    /// THE ONE PLACE that says how Varrick ends (R36). Gavin offered two: "machine guns that turn on him
    /// and fire, showing someone took him out", or "a gas and Varrick chokes in the fumes and dies". The
    /// round took the guns. For the gas, change this to <see cref="ReckoningMeans.Gas"/>: the scene, its
    /// words on screen and the radio's line all follow from it (<see cref="VarrickEnds"/>), and the guns
    /// stay in his booth, watching, and never turn.
    /// </summary>
    public const ReckoningMeans VarrickEnd = ReckoningMeans.Guns;

    /// <summary>What the screen says as it turns on him and when he is dead, and what the radio says then: for the guns, and for the gas.</summary>
    public static (string Turn, string End, string Radio) VarrickEnds(ReckoningMeans means) => means == ReckoningMeans.Gas
        ? ("GAS IS COMING INTO HIS BOOTH", "GASSED BEHIND HIS OWN GLASS: THAT WAS NOT HIS ORDER", "Gas, and not our doing. The trench, east. Run.")
        : ("THE GUNS IN HIS BOOTH ARE TURNING ROUND", "SHOT BY HIS OWN GUNS: THAT WAS NOT HIS ORDER", "His own guns, and not our doing. The trench, east. Run.");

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
        "Kill Sparrow! One clerk with a borrowed gun and a pension! Do it and I double everything!",
        "Leave those boxes alone! They are not yours! Somebody get Sparrow away from my boxes!",
        "I can make you rich. I can make you a minister. I have made ministers out of much less.",
        "You are costing me money by the second, Sparrow. I want you to know that I am keeping count.",
    ];

    /// <summary>
    /// The booth's last scene: he is on the telephone, and then nobody is on the other end. His first
    /// words wait for the radio to say that his shutters are up, which takes it nearly five seconds, and
    /// each line waits for the one before it: the clips are four to seven and a half seconds long.
    /// </summary>
    public static readonly SceneLine[] VarrickOnTheTelephone =
    [
        new(5.25f, "No. No, wait. Operator! Get me the number. The other number. Now!") { Clip = "telephone" },
        new(13.25f, "It is Varrick. There has been a delay. Only a delay. I need a little more time."),
        new(19.5f, "A week. Three days! I have always delivered. You know that I have always delivered."),
        new(26.25f, "Hello? Hello? ...They have hung up. They never hang up.") { Clip = "telephone_dead" },
    ];

    /// <summary>
    /// The missile going, if the count runs out: how long it is seen to climb, and how hard it is
    /// pulled. Six seconds at this pull is 43 m, which takes its tail out of the top of the silo.
    /// First guesses.
    /// </summary>
    public const float MissileRiseSeconds = 6f, MissileRisePull = 2.4f;

    /// <summary>
    /// What Varrick says as the missile goes, and how long after the count ran out the mission is over: the
    /// missile is out of the silo by then and he has finished. (Gavin, 28 Dec 2026: "if the countdown lands
    /// you get a taunt as it launches and fail the mission after".) A first guess.
    /// </summary>
    public const string LaunchTaunt = "There she goes, Sparrow! Do wave. By morning every government on earth will be my customer.";

    /// <inheritdoc cref="LaunchTaunt"/>
    public const float LaunchFailSeconds = 9.5f;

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

        // The last of the garrison, on the way out (R36: seven, it was four): two beyond the burning
        // floor, three at the foot of the ramp, and two on the jetty between you and the boat. They
        // are there when the trench's door goes up, each behind a block.
        Man("trench.1", Trench[1], 51.9f, PitY, -1.8f, 90f, WaveTrench);
        Man("trench.2", Trench[1], 54.9f, PitY, 1.8f, 90f, WaveTrench);
        Man("trench.3", Trench[3], 90.5f, SeaSideY, -1.8f, 90f, WaveTrench);
        Man("trench.4", Trench[3], 93.8f, SeaSideY, 1.8f, 90f, WaveTrench, officer: true);
        Man("trench.5", Trench[3], 103.5f, SeaSideY, -2.2f, 90f, WaveTrench);
        Man("jetty.1", Jetty, TrenchX1 + 5.5f, SeaSideY, -1.7f, 90f, WaveTrench);
        Man("jetty.2", Jetty, TrenchX1 + 8.5f, SeaSideY, 1.7f, 90f, WaveTrench);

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
            adds.Add(new ClockAddDef { AtSeconds = ElleryAtSeconds, Seconds = [ElleryAdds], Radio = ElleryLine, Message = "ELLERY'S CODE: TWO MINUTES MORE", OverMost = true });
        }

        (string turnMessage, string endMessage, string endRadio) = VarrickEnds(VarrickEnd);

        b.Mission = new MissionDef("Countdown")
        {
            Place = "Under the volcano. The silo",
            When = "0540 hours. The count is running",
            Briefing =
            [
                "The lift from his dining room goes down to one place, and the missile is in it. It is aimed at the summit and its count has started, on what fuel they have. Nobody is coming. There is you.",
                "Stop the launch, finish Varrick, and get out before the mountain does what mountains do. Marsh has a boat.",
            ],
            Notes =
            [
                new DossierNote("hask", "The silo goes down in stages round the missile, and every stage you take from them buys you time for the next. Varrick is at the bottom, behind glass made to keep a launch out. He will not come out and he will not stop talking. Do not listen. H."),
                new DossierNote("marsh", "I have borrowed a boat. Its owner does not know and I should like to return it. I shall be where the cliff is burnt black: you cannot miss it, though I expect you will try. O."),
                new DossierNote("quill", "A Krieg, a Harrow, three grenades. Nothing clever this time: there was no time to make it, and nothing I make would go through that glass. Do not shoot the green tanks on the second gantry while you are standing on the second gantry. Pemberton read a count backwards once. We found his watch."),
            ],
            NoOrder = true,
            Loadout = [new LoadoutItem("krieg"), new LoadoutItem("harrow12"), new LoadoutItem("grenade", 3)],

            // A first guess: the three terminals in five minutes, the pit in three, and out.
            TargetSeconds = 540f,
            Objectives =
            [
                new ObjectiveDef("guidance", ObjectiveKind.Use, "Shut down guidance at the terminal on gantry three") { Targets = [Terminal(3)], Radio = "Guidance is down and the count is put back. The east stair. Go." },
                new ObjectiveDef("fuel", ObjectiveKind.Use, "Shut off the fuel at the terminal on gantry two") { Targets = [Terminal(2)], After = "guidance", Radio = "The fuel is off. One more. The west stair." },
                new ObjectiveDef("stop", ObjectiveKind.Use, "Stop the launch at gantry one's clamps") { Targets = [Terminal(1)], After = "fuel", Radio = "The count has stopped. Now Varrick. He is in the pit." },
                new ObjectiveDef("shutters", ObjectiveKind.Disable, "Break the four junction boxes that work Varrick's shutters") { Targets = [.. Boxes], After = "stop", Radio = "His shutters are up. He has nowhere left to go." },
                new ObjectiveDef("varrick", ObjectiveKind.Eliminate, "Beat Varrick") { Targets = [Varrick], Radio = endRadio },
                new ObjectiveDef("wipe", ObjectiveKind.Use, "Wipe the launch computers in the hall off the control room") { Targets = [WipeTerminal], From = "secret", Radio = "Wiped. He cannot build another from that." },
                new ObjectiveDef("blow", ObjectiveKind.Avoid, "Escape before the lair blows") { Rule = AvoidRule.OutOfTime, From = "covert" },
                new ObjectiveDef("out", ObjectiveKind.Escape, "Get out by the flame trench to the boat") { Targets = [Boat] },
            ],
            Clocks =
            [
                new ClockDef(LaunchClock, "LAUNCH")
                {
                    StartSeconds = StartSeconds, Stops = "stop", Fails = "stop", Why = MissileGone, Adds = [.. adds], Gone = [.. missile],
                    MostSeconds = MostSeconds, StopMessage = "THE COUNT HAS STOPPED", WarnAt = [60f, 30f, 10f], WarnSay = LaunchWarnSay,
                    RiseSeconds = MissileRiseSeconds, RisePull = MissileRisePull, Taunt = LaunchTaunt, EndsAfterSeconds = LaunchFailSeconds,
                },

                // The base's own destruction, from Varrick's end to the boat: every clearance, and it
                // kills (R36). The objective it fails is Covert Agent's; below that there is nothing
                // to fail, only the base going up with you in it.
                new ClockDef(LairClock, "DESTRUCT")
                {
                    StartSeconds = EscapeSeconds, After = "varrick", AfterSeconds = DestructAfterSeconds, Fails = "blow", Why = LairBlew, Kills = true,
                    StartSay = DestructStartSay, WarnAt = [60f, 30f, 10f], WarnSay = DestructWarnSay,
                },
            ],
            Boards = [.. Boards],
            Turrets = [.. BoothGuns],
            Fuel = new FuelDef([.. FuelOnGantryTwo]) { Message = FuelWentUp },
            Destruct = new DestructDef("varrick") { AfterSeconds = DestructAfterSeconds, Bursts = [.. Bursts], Fires = [.. Fires], Message = "THE BASE IS GOING UP: GET TO THE BOAT" },
            Tannoy = new TannoyDef(Varrick)
            {
                Until = "shutters", Clip = Bodies.StoryClips.Microphone.Name,

                // With Ellery alive he begins after her code: sooner, and she would cut his first line off.
                FirstSeconds = elleryAlive ? ElleryAtSeconds + GameSim.AirSeconds(ElleryLine.Length) : 5f,
                Sets =
                [
                    new TannoySet(VarrickAtTheTop),
                    new TannoySet(VarrickAfterGuidance) { After = "guidance" },
                    new TannoySet(VarrickAfterFuel) { After = "fuel" },
                    new TannoySet(VarrickInThePit) { After = "stop", Loop = true },
                ],
            },
            // His end (R36): the telephone, the line going dead, and then whoever he was telephoning.
            // The glass in front of him stars and holds. How it is done is VarrickEnd's to say.
            Reckoning = new ReckoningDef("shutters")
            {
                Who = Varrick, Lines = VarrickOnTheTelephone, Means = VarrickEnd, Turrets = [GunWest, GunEast], Stars = [BoothGlassId],
                TurnSeconds = GunsTurnSeconds, FireSeconds = GunsFireSeconds, DeadSeconds = VarrickDeadBySeconds,
                StartMessage = "THE SHUTTER IS UP: HE IS ON THE TELEPHONE", TurnMessage = turnMessage, EndMessage = endMessage,
            },

            // R36: the men of each stage below are brought out when its gate has come up far enough to
            // get under, and not as it lets go; the pair on its stair set out from the stair's foot at
            // the same moment. Until then nobody is behind it (Gavin: "the guards that are behind the
            // slow blast doors just hang out there and can get shot").
            Unlocks =
            [
                new UnlockDef("guidance", GateThree, GantryThreeY + 1f) { Message = "THE GATE TO THE EAST STAIR IS GOING UP", Wave = WaveTwo, Opens = true, WaveWhenUp = true },
                new UnlockDef("fuel", GateTwo, GantryTwoY + 1f) { Message = "THE GATE TO THE WEST STAIR IS GOING UP", Wave = WaveOne, Opens = true, WaveWhenUp = true },
                new UnlockDef("stop", GateOne, GantryOneY + 1f) { Message = "THE GATE TO THE PIT IS GOING UP", Wave = WavePit, Opens = true, WaveWhenUp = true },
                new UnlockDef("shutters", ShutterDoor, PitY + 1f) { Opens = true },
                new UnlockDef("varrick", TrenchDoor, PitY + 1f) { Message = "THE FLAME TRENCH IS OPEN", Wave = WaveTrench, Opens = true, WaveWhenUp = true },
            ],
            Parties =
            [
                new PartyDef(PartyLift) { After = "guidance", AfterSeconds = LiftPartySeconds, Call = "THE LIFT HAS BROUGHT TWO MORE: BEHIND YOU" },
                new PartyDef(PartyEast) { DoorUp = [GateThree.X, GateThree.Y, GantryThreeY + 1f], Call = "TWO MORE, COMING UP THE EAST STAIR" },
                new PartyDef(PartyWest) { DoorUp = [GateTwo.X, GateTwo.Y, GantryTwoY + 1f], Call = "TWO MORE, COMING UP THE WEST STAIR" },
                new PartyDef(PartyPit) { DoorUp = [GateOne.X, GateOne.Y, GantryOneY + 1f], Call = "TWO MORE, COMING UP FROM THE PIT" },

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

                // R36: what the longer trench puts in the way, noticed as you come to it and not said.
                new RadioCueDef("THE ROOF IS DOWN ACROSS THE TRENCH: A DUCT ON THE LEFT") { Box = [SlabX1 + 0.6f, -TrenchHalf, TrenchPlugX0, TrenchHalf], Seen = true },
                new RadioCueDef("THE FLOOR IS BURNING: KEEP TO THE RIGHT-HAND WALL") { Box = [TrenchPlugX1, -TrenchHalf, BurnX0 - 1f, TrenchHalf], Seen = true },
            ],

            // Nobody gets down a silo full of the garrison unseen, or without a shot.
            BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        };
    }
}
