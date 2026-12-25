using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who comes for the arch, who is in it, the traps and the bars, and what you are there to do. The
// attackers are the Chief's hired contractors, in black with no badge, as PRISON's were. They come in
// six waves, each of two to four pairs one after another, by the street gate and over the wall at the
// coal stage; from the fourth wave on some of them go for Quill and not for you, by the range's door or
// the arch's own. Quill packs, and finishes two of his gadgets while he does. Marsh drives up when he has.
public static partial class Workshop
{
    /// <summary>Quill, and Marsh.</summary>
    public const string Quill = "quill", Marsh = "marsh";

    /// <summary>The way a pair comes, and who for.</summary>
    public enum Way
    {
        /// <summary>By the street gate, for you.</summary>
        Gate,
        /// <summary>Over the wall at the coal stage, for you.</summary>
        Wall,
        /// <summary>By the street gate and the range's yard door, for Quill.</summary>
        RangeDoor,
        /// <summary>By the street gate and the arch's own doors, for Quill.</summary>
        ArchDoors,
    }

    /// <summary>One lot of them: which wave it is counted in (from 1), the way it comes, how many, and what the screen says a few seconds before.</summary>
    public readonly record struct Squad(int Wave, Way Way, int Men, string Warning);

    /// <summary>
    /// Everyone who comes, in order: thirty-six in seventeen lots, counted on screen as six waves. In
    /// pairs (Gavin, 25 Dec 2026: "parties in pairs, not threes"), from a different side each time, so
    /// that a wave is a run of short fights and not one long one. First guesses. R32's five waves of
    /// four to six at once killed every fighting bot but the best (R34's review); and a quick hand was
    /// done in a minute and a half.
    /// </summary>
    public static readonly Squad[] Squads =
    [
        new(1, Way.Gate, 2, "A VAN IN THE STREET: TWO BY THE GATE"),
        new(1, Way.Gate, 2, "TWO MORE BY THE GATE"),
        new(2, Way.Wall, 2, "BOOTS ON THE COAL STAGE: TWO OVER THE WALL"),
        new(2, Way.Wall, 2, "TWO MORE OVER THE WALL"),
        new(3, Way.Gate, 2, "TWO BY THE GATE"),
        new(3, Way.Wall, 2, "TWO OVER THE WALL"),
        new(3, Way.Gate, 2, "TWO MORE BY THE GATE"),
        new(4, Way.Wall, 2, "TWO OVER THE WALL"),
        new(4, Way.RangeDoor, 2, "TWO GOING FOR QUILL: BY THE RANGE DOOR"),
        new(4, Way.Gate, 2, "TWO BY THE GATE"),
        new(5, Way.Gate, 2, "TWO BY THE GATE"),
        new(5, Way.ArchDoors, 2, "TWO GOING FOR QUILL: BY THE ARCH DOORS"),
        new(5, Way.Wall, 2, "TWO OVER THE WALL"),
        new(6, Way.Wall, 2, "THE LAST OF THEM: TWO OVER THE WALL"),
        new(6, Way.RangeDoor, 2, "TWO GOING FOR QUILL: BY THE RANGE DOOR"),
        new(6, Way.ArchDoors, 3, "THEIR CHIEF AND TWO MORE, FOR QUILL: BY THE ARCH DOORS"),
        new(6, Way.Gate, 3, "THREE BY THE GATE"),
    ];

    /// <summary>How many waves the screen counts.</summary>
    public const int WaveCount = 6;

    /// <summary>
    /// When the first lot sets out, the gap between lots of one wave, the gap between waves, and how
    /// long after the last the attack is called off, in seconds. With nobody put down the siege runs
    /// to about four minutes; every gap closes up when the men so far are all but down.
    /// </summary>
    public const float FirstWaveSeconds = 24f, SquadGapSeconds = 13f, WaveGapSeconds = 18f, OverSeconds = 25f;

    /// <summary>The longest the siege can run, with nobody put down at all, in seconds.</summary>
    public const float LongestSiegeSeconds = 290f;

    /// <summary>
    /// When no more than <see cref="EarlyWhenUp"/> of those who have come are on their feet, the next
    /// lot is warned of this soon after the last came, and comes this long after the warning: the gap
    /// a quick shot is left with. Shorter than SAFEHOUSE's eight and eight, which were "mostly waiting".
    /// </summary>
    public const float EarlyAfterSeconds = 1f, WarningSeconds = 3f;

    /// <inheritdoc cref="EarlyAfterSeconds"/>
    public const int EarlyWhenUp = 1;

    /// <summary>Seconds one of them may be inside the arch before its ground is lost (a Covert Agent objective). A first guess.</summary>
    public const float InsideSeconds = 5f;

    /// <summary>The last pair, who come by the gate for Quill as he crosses the yard to the car: their wave, and how long after he has packed.</summary>
    public const int PartyLast = 30;

    /// <inheritdoc cref="PartyLast"/>
    public const float LastPairSeconds = 4f;

    /// <summary>How near Quill one of them must stand, in metres, and for how many seconds, for Quill to be lost. First guesses.</summary>
    public const float QuillMetres = 3f, QuillSeconds = 8f;

    /// <summary>
    /// What Quill can take from your own fire, where a man's is 100: you have to go back to him twice
    /// with men after you, and fight beside him. (A round in the head still kills, as it kills anyone.)
    /// Their fire does nothing to him at all: a round meant for you that found him, the length of the
    /// arch away, ended two bot runs in nine (R34).
    /// </summary>
    public const float QuillHealth = 400f;

    /// <summary>The leader, who comes for Quill with the last wave: the docket is in his pocket.</summary>
    public const string Leader = "squad.16.1";

    /// <summary>The marked places the four gadgets are set at, and the two bars.</summary>
    public const string KettleSpot = "spot.kettle", KnockerSpot = "spot.knocker", NightingaleSpot = "spot.nightingale", HookSpot = "spot.hook",
        MainBar = "bar.main", RangeBar = "bar.range";

    /// <summary>What Quill says as he hands you the gun, and then (written by Claude, for Gavin to check).</summary>
    public const string QuillLine = "Sparrow! Take this. It pulls left. Pemberton thought it pulled right, and he was very nearly correct.",
        QuillThen = "Two things on the benches, each with a ticket saying where it goes. Two more when I have finished them. Do read the tickets.";

    /// <summary>What Quill says as he hands over the Kettle, and the Hook, when each is finished.</summary>
    public const string QuillKettle = "The Kettle. Hang it inside the range door, and do not stand in front of the spout. Pemberton stood.",
        QuillHook = "The Hook, for the hoist in the loft. Whatever is on the hoist is for whoever is under it.";

    /// <summary>What Quill says as he sets off for the car.</summary>
    public const string QuillLeaves = "Packed. That is everything that matters, and one thing that ticks. It is supposed to tick.";

    /// <summary>What Marsh says in the lane, and then: she typed the warrant, and she gets the last word.</summary>
    public const string MarshLine = "Ellery took the night train north, to the mountain. I know because I typed her travel warrant.",
        MarshThen = "Do get in, Sparrow. You look dreadful. It rather suits you.";

    /// <summary>What Hask says as you arrive, when Quill has packed, and when you have the envelope. Each fits a radio line.</summary>
    public const string ArriveRadio = "They found the arch. A van in the street, and more behind the wall. He wants four minutes.",
        PackedRadio = "That's his trunk shut. Back gate, the pair of you. Marsh is bringing the car.",
        EnvelopeRadio = "You have her envelope. Don't open it. She will know.";

    /// <summary>How many lots have set out before the first of each wave from the second on: when Quill has the Kettle ready (after the second wave), and the Hook (after the third).</summary>
    public static int SquadsBefore(int wave) => Squads.Count(lot => lot.Wave < wave);

    /// <summary>When each lot sets out, in seconds of the siege's clock.</summary>
    public static float[] SquadSeconds()
    {
        float[] seconds = new float[Squads.Length];
        float at = FirstWaveSeconds;
        for (int i = 0; i < Squads.Length; i++)
        {
            at += i == 0 ? 0f : Squads[i].Wave != Squads[i - 1].Wave ? WaveGapSeconds : SquadGapSeconds;
            seconds[i] = at;
        }

        return seconds;
    }

    /// <summary>The siege: six waves in seventeen lots, counted on screen, and the arch as the ground that is not to be lost.</summary>
    public static SiegeDef Siege { get; } = new()
    {
        WaveSeconds = SquadSeconds(),
        OverSeconds = OverSeconds,
        Warnings = [.. Squads.Select(lot => lot.Warning)],
        Counts = [.. Squads.Select(lot => $"WAVE {lot.Wave} OF {WaveCount} IN")],
        LastCount = "LAST WAVE: THEY GIVE UP IN",
        Away = [Street, StreetCorner, Lane, LaneCar, LaneFar, Lot],
        AwayMessage = "THE ARCH IS NOT HELD FROM OUT HERE",
        EarlyAfterSeconds = EarlyAfterSeconds,
        WarningSeconds = WarningSeconds,
        EarlyWhenUp = EarlyWhenUp,
        Floors =
        [
            new SiegeFloor("THE ARCH", [Shop, Front, Range, Loft]) { LostSeconds = InsideSeconds, EvenWithPlayer = true, LostMessage = "THEY ARE IN THE ARCH: ITS GROUND IS LOST" },
        ],
    };

    /// <summary>
    /// Who goes for Quill: the lots that come by the range's door and the arch's doors, each by its
    /// door, and the last pair. One of them left standing over him for eight seconds, and he is dead.
    /// </summary>
    public static SnatchDef Snatch { get; } = new(Quill)
    {
        Waves = [.. Enumerable.Range(0, Squads.Length).Where(i => Squads[i].Way is Way.RangeDoor or Way.ArchDoors).Select(i => SiegeDef.FirstWave + i), PartyLast],
        Via =
        [
            .. Enumerable.Range(0, Squads.Length).Where(i => Squads[i].Way is Way.RangeDoor or Way.ArchDoors).Select(i => Squads[i].Way == Way.RangeDoor
                ? new SnatchVia(SiegeDef.FirstWave + i, new Vector3(RangeDoor.X, 0f, ArchDepth - 1.4f), Range)
                : new SnatchVia(SiegeDef.FirstWave + i, new Vector3(MainDoor.X, 0f, ArchDepth - 1.4f), Front)),
        ],
        Metres = QuillMetres,
        Seconds = QuillSeconds,
        Health = QuillHealth,
        SparedByTheirFire = true,
        Label = "THEY HAVE QUILL",
        Reached = "THEY HAVE GOT TO QUILL: GET THEM OFF HIM",
        Lost = "THEY HAVE KILLED QUILL",
    };

    /// <summary>
    /// The four traps. Each is one of the gadgets, set at its place, and works once: steam in the
    /// range's yard door, a charge at the street gate, a flash and a shriek at the foot of the coal
    /// stage, and the hoist's load let go over the arch's doors. Boxes and numbers are first guesses.
    /// </summary>
    public static IReadOnlyList<TrapDef> Traps { get; } =
    [
        new TrapDef("trap.kettle", TrapKind.Steam, KettleSpot)
        {
            // Enough to put down anyone at any clearance: at 70 it scalded a man and he came on (R34).
            // And whoever is at the door with him: two men forcing a barred door stand there together.
            Box = [RangeDoor.X - 1.25f, ArchDepth - 1f, RangeDoor.X + 1.25f, YardZ0 + 2.2f], At = new Vector3(RangeDoor.X, 1f, ArchDepth - 0.4f), Damage = 160f,
            Sprung = "THE KETTLE HAS GONE OFF IN THE RANGE DOOR",
        },
        new TrapDef("trap.knocker", TrapKind.Blast, KnockerSpot)
        {
            // Its ground is inside the gate only: sprung by a man still out in the street, with the gate
            // shut between him and it, it put down nobody (R34, with the live waves).
            Box = [StreetGate.X - 2.1f, YardZ1 - 2.6f, StreetGate.X + 2.1f, YardZ1 - 0.5f], At = new Vector3(StreetGate.X, 0.6f, YardZ1 - 0.5f), Metres = 6f, Damage = 220f,
            Sprung = "THE DOOR-KNOCKER HAS GONE AT THE GATE",
        },
        new TrapDef("trap.nightingale", TrapKind.Dazzle, NightingaleSpot)
        {
            Box = [StageX1 - 2.5f, YardZ0, StageX1 + 2.5f, StageZ1 + 1.2f], At = new Vector3(StageX1 + 0.8f, 1.1f, 18f), Metres = 8f,
            Sprung = "THE NIGHTINGALE HAS SUNG",
        },
        new TrapDef("trap.hook", TrapKind.Drop, HookSpot)
        {
            // Everyone in front of the doors, not only the one in the doorway: men forcing a barred door stand there together.
            Box = [MainDoor.X - 1.9f, YardZ0, MainDoor.X + 1.9f, YardZ0 + 2.4f], At = new Vector3(MainDoor.X, 0.2f, YardZ0 + 1.2f), Damage = 400f, Prop = HoistLoad,
            Sprung = "THE HOOK HAS LET GO",
        },
    ];

    /// <summary>
    /// What moves once: the hoist's load, which falls when the hook lets it go and bursts on the
    /// cobbles; and Marsh's car, which is not in the lane until Quill has packed, and then drives up it
    /// to the back gate with her in it.
    /// </summary>
    public static IReadOnlyList<MoverDef> Movers { get; } =
    [
        new MoverDef(HoistLoad, LoadFallSeconds) { Trap = "trap.hook", To = new Vector3(0f, -(LoadTop - 1.1f), 0f), Falls = true, GoneAfter = true },
        new MoverDef(CarProps, CarDriveSeconds)
        {
            After = "hold", From = new Vector3(CarDriveMetres, 0f, 0f), HiddenBefore = true, Brings = [Marsh], Arrived = "MARSH IS AT THE BACK GATE WITH THE CAR",
        },
    ];

    /// <summary>Seconds the hoist's load takes to fall; how far up the lane the car comes from, and how long it takes.</summary>
    public const float LoadFallSeconds = 0.45f, CarDriveMetres = 44f, CarDriveSeconds = 6f;

    /// <summary>
    /// How far along its wall from the middle of a door its bar is: far enough that someone facing the
    /// door to open it is not offered the bar instead (SAFEHOUSE's rule).
    /// </summary>
    public const float BesideDoorMetres = 0.9f;

    private static void BuildPeople(LevelBuilder b)
    {
        int dressed = 0;

        // Every third contractor is a woman; whoever leads the last of them is bare-headed.
        void Man(string id, string room, float x, float y, float z, float yaw, int wave) =>
            b.Guard(id, room, new Vector3(x, y, z), yaw, new GuardDef(id == Leader ? GuardKind.Officer : GuardKind.Soldier, Wave: wave, Hidden: true),
                id == Leader ? "contractor_chief" : dressed++ % 3 == 2 ? "contractor_woman" : "contractor");

        // Each lot waits where it cannot be seen: those who come by the gate round the corner of the
        // street, the wall's men in the lot beyond it, at the level of the stage's head and clear of
        // the gap. Squads share those places, since nobody of a lot is anywhere until it is sent.
        for (int lot = 0; lot < Squads.Length; lot++)
        {
            for (int i = 0; i < Squads[lot].Men; i++)
            {
                string id = $"squad.{lot + 1}.{i + 1}";
                if (Squads[lot].Way == Way.Wall)
                {
                    Man(id, Lot, YardX0 - YardWall - 2f - i * 1.5f, StageTop, i % 2 == 0 ? 21.6f : 23.6f, FaceEast, SiegeDef.FirstWave + lot);
                }
                else
                {
                    Man(id, StreetCorner, YardX1 + YardWall + 1.4f + i * 1.6f, 0f, i % 2 == 0 ? 41.3f : 43.6f, FaceWest, SiegeDef.FirstWave + lot);
                }
            }
        }

        // The last pair, for Quill on his way to the car.
        Man("last.1", StreetCorner, YardX1 + YardWall + 2f, 0f, 41.3f, FaceWest, PartyLast);
        Man("last.2", StreetCorner, YardX1 + YardWall + 3.8f, 0f, 43.6f, FaceWest, PartyLast);

        // The docket in the leader's pocket: it lies where he falls.
        b.Carried(Evidence, Leader, ItemKind.Quest);

        // Quill, packing: from the drawing desk to the trunk, to a bench, to the trunk again.
        b.Pad("quill.desk", Shop, new Vector3(3.6f, 0f, 1.6f), FaceNorth);
        b.Pad("quill.trunk", Shop, new Vector3(7.2f, 0f, 9.2f), FaceSouth);
        b.Pad("quill.bench", Shop, new Vector3(1.7f, 0f, 4.3f), FaceWest);
        b.Stroller(Quill, Shop, new Vector3(7.2f, 0f, 9.2f), FaceSouth, "quill", "quill.trunk", "quill.desk", "quill.trunk", "quill.bench");

        // Marsh, by the car's bonnet: not there until the car is (Movers). She stands in the part of the
        // lane that is the way out, so whoever comes to the car hears her, and the mission waits for
        // her last word.
        b.Figure(Marsh, LaneCar, new Vector3(LaneCarX0 + 0.7f, 0f, 22.9f), FaceWest, "idle", "marsh");

        // The bars: the arch's doors and the range's, from inside. The street gate has none: a bar
        // there held a wave out in the street for twenty seconds with nothing for anyone to do (tried
        // with the scripted player, 25 Dec 2026). Men forcing one of the arch's doors stand in the
        // yard, under the loft's hatch and the hoist.
        b.Device(new DeviceDef
        {
            Id = MainBar, Room = Front, Position = new Vector3(MainDoor.X + MainDoorWidth / 2f + BesideDoorMetres, 1.2f, ArchDepth - 0.04f), Kind = DeviceKind.DoorBar, Door = MainDoor,
        });
        b.Device(new DeviceDef { Id = RangeBar, Room = Range, Position = new Vector3(RangeX1 - 0.04f, 1.2f, ArchDepth - 0.9f), Kind = DeviceKind.DoorBar, Door = RangeDoor });

        // The marked places. Each names what must be carried to it, and says its own words.
        b.Device(new DeviceDef
        {
            Id = KettleSpot, Room = Range, Position = new Vector3(RangeX0 + 0.04f, 1.2f, ArchDepth - 0.9f), Kind = DeviceKind.TrapSpot, Key = Kettle,
            Says = new DeviceWords("HANG THE KETTLE", "KETTLE SET", "THE KETTLE IS SET: STEAM FOR WHOEVER COMES IN BY THE RANGE DOOR"),
        });
        b.Device(new DeviceDef
        {
            Id = KnockerSpot, Room = YardSouth, Position = new Vector3(StreetGate.X - StreetGateWidth / 2f - BesideDoorMetres, 1.2f, YardZ1 - 0.04f), Kind = DeviceKind.TrapSpot, Key = Knocker,
            Says = new DeviceWords("SET THE DOOR-KNOCKER", "DOOR-KNOCKER SET", "THE DOOR-KNOCKER IS SET AT THE GATE: STAND WELL BACK"),
        });
        b.Device(new DeviceDef
        {
            Id = NightingaleSpot, Room = YardWest, Position = new Vector3(StageX1 - 0.6f, 1.2f, StageZ1 + 0.04f), Kind = DeviceKind.TrapSpot, Key = Nightingale,
            Says = new DeviceWords("SET THE NIGHTINGALE", "NIGHTINGALE SET", "THE NIGHTINGALE IS SET AT THE FOOT OF THE COAL STAGE"),
        });
        b.Device(new DeviceDef
        {
            Id = HookSpot, Room = Loft, Position = new Vector3(MainDoor.X, LoftY + 1.2f, ArchDepth - 0.04f), Kind = DeviceKind.TrapSpot, Key = Hook,
            Says = new DeviceWords("FIT THE HOOK", "HOOK FITTED", "THE HOOK IS ON THE HOIST: THE LOAD GOES WHEN SOMEONE IS UNDER IT"),
        });

        // You come in out of the rain by the arch's doors, with nothing.
        Vector3 start = new(MainDoor.X, 0f, 14.6f);
        b.Pad(StartPad, Front, start, FaceNorth);
        b.Pad(HalcyonRig.StartPad, Front, start, FaceNorth);
    }

    private static void BuildMission(LevelBuilder b) => b.Mission = new MissionDef("Workshop")
    {
        Place = "Under the viaduct",
        When = "0050 hours. Rain",
        Briefing =
        [
            "No folder. This is the back of a goods docket, and my pencil.",
            "They want Quill before he can say what he built for her. He will not leave without his trunk, and he says he needs four minutes.",
            "The arch has two doors on the yard. The yard has a gate on the street, and a coal stage where the wall is down. They will use both, and when that fails they will go for him and not for you.",
            "His benches are covered in things that are not finished. He says each will work once. Carry them to where their tickets say, and set them. Bar what will bar.",
            "At Secret Agent clearance and above: Marsh left an envelope in the signal cabin across the yard. Fetch it between their visits. At Covert Agent clearance: none of them sets foot inside the arch.",
        ],
        Notes =
        [
            new DossierNote("quill", "Four, two finished. The Door-Knocker goes on the gate pier. The Nightingale goes at the foot of the coal stage: face the other way. Pemberton faced it. Come back to me for the Kettle, which hangs inside the range door, and for the Obliging Hook, which is for the hoist in the loft, and whatever is on the hoist is for whoever is under it."),
            new DossierNote("marsh", "The cabin's register, upstairs, under Tuesday. I was never there and nor was the envelope. Bring him a coat; he will forget. O."),
        ],
        StartsUnarmed = true,
        NoOrder = true,
        TargetSeconds = 240f,
        Handovers =
        [
            new HandoverDef(Quill, QuillLine) { Weapon = "harrow12", Metres = 4.5f, Then = QuillThen, ThenSeconds = 6f },
            new HandoverDef(Marsh, MarshLine) { Metres = 9f, Then = MarshThen, ThenSeconds = 6f, LastWord = true },
            new HandoverDef(Quill, QuillKettle) { Item = Kettle, Metres = 4.5f, AfterWaves = SquadsBefore(3) },
            new HandoverDef(Quill, QuillHook) { Item = Hook, Metres = 4.5f, AfterWaves = SquadsBefore(4) },
        ],
        Leavers = [new LeaverDef(Quill, "hold") { Line = QuillLeaves, WaitFor = "NOT WITHOUT QUILL: SEE HIM TO THE CAR" }],
        Unlocks = [new UnlockDef("hold", BackGate, 0f) { Message = "QUILL HAS PACKED: THE BACK GATE IS OPEN", Opens = true }],
        Parties = [new PartyDef(PartyLast) { After = "hold", AfterSeconds = LastPairSeconds, Call = "TWO MORE AT THE GATE, FOR QUILL: SEE HIM TO THE CAR" }],
        Cues = [new RadioCueDef(ArriveRadio) { Rooms = [Front, Shop] }],
        Objectives =
        [
            new ObjectiveDef("hold", ObjectiveKind.Hold, "Hold the arch until Quill has packed") { Radio = PackedRadio },
            new ObjectiveDef("quill", ObjectiveKind.Protect, "Keep Quill alive") { Targets = [Quill] },
            new ObjectiveDef("envelope", ObjectiveKind.Collect, "Fetch Marsh's envelope from the signal cabin") { Targets = [Envelope], From = "secret", Radio = EnvelopeRadio },
            new ObjectiveDef("ground", ObjectiveKind.Avoid, "Let none of them inside the arch") { Rule = AvoidRule.LoseGround, From = "covert" },
            new ObjectiveDef("out", ObjectiveKind.Escape, "See Quill to the car in the lane") { Targets = [LaneCar] },
        ],

        // Nobody holds this place unseen, unheard or without a shot.
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoAlarm, BadgeKind.NoKills],
    };
}
