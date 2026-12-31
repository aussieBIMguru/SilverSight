using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The three tests and what they are made of: boards, beams, and a room to be crossed unseen. And what each becomes
// once the Meridian are in it. Every number is a first guess until played.
public static partial class Trial
{
    /// <summary>The tests' names, and Pemberton while he is one of them.</summary>
    public const string RangeTest = "range", GridTest = "beams", ParlourTest = "parlour", Pemberton = "pemberton";

    /// <summary>Quill and Pemberton once they are held.</summary>
    public const string QuillHeld = "quill.held", PembertonHeld = "pemberton.held";

    /// <summary>The camera over the parlour's far door, and the two buttons.</summary>
    public const string Camera = "parlour.camera", BeamButton = "tray.button", GunButton = "gallery.button";

    /// <summary>Quill's own guns, in the corners of his office.</summary>
    public const string GunNorth = "office.gun.n", GunSouth = "office.gun.s";

    /// <summary>The men who are at their posts once Quill is taken.</summary>
    public const int Intruders = 3;

    /// <summary>Where each board stands: across, up the range, and how far it runs to either side.</summary>
    public static IReadOnlyList<(float X, float Z, float Slide)> BoardPlaces { get; } =
        [(2.6f, -13f, 0f), (6f, -11f, 0f), (10f, -12.4f, 0f), (13.4f, -14f, 0f), (4.2f, -18.6f, 0f), (8f, -20f, 1.3f), (12f, -19f, 0f), (5.6f, -24.6f, 1.2f), (10.6f, -25f, 0f)];

    /// <summary>Which comes up when: near ones first, the running ones and the far ones once you have your eye in.</summary>
    private static readonly int[] BoardOrder = [1, 2, 0, 4, 3, 6, 5, 1, 8, 2, 7, 4, 5, 8];

    private static BoardDef[] Boards => [.. BoardPlaces.Select((place, i) => new BoardDef($"board.{i}.body", $"board.{i}.head", place.Slide))];

    private static void BuildBoards(LevelBuilder b)
    {
        for (int i = 0; i < BoardPlaces.Count; i++)
        {
            (float x, float z, _) = BoardPlaces[i];
            Board($"board.{i}.body", new Vector3(x - 0.3f, 0.02f, z - 0.025f), new Vector3(x + 0.3f, 1.4f, z + 0.025f), $"board_body_{i % 2 + 1}", 1.4f);
            Board($"board.{i}.head", new Vector3(x - 0.25f, 1.4f, z - 0.03f), new Vector3(x + 0.25f, 1.9f, z + 0.03f), $"board_face_{i % 4 + 1}", 0.5f);
        }

        void Board(string id, Vector3 min, Vector3 max, string texture, float metres) =>
            b.Add(new PropDef(id, Lane, min, max, texture, metres, Scenery: true, Breaks: LevelBuilder.BarrierShots) { Swung = true });
    }

    private static readonly List<string> BeamIds = [];

    private const float GridNorth = -35.38f, GridSouth = -28.42f;

    // From the mat to the door: duck; two that walk the width; one on a clock; a slalom; one that rises and
    // falls; a pair that take turns. None is at the feet (D-323).
    private static void BuildBeams(LevelBuilder b)
    {
        BeamIds.Clear();
        Across("duck", 18f, 1.42f);
        Upright("walk.1", 20.6f, -34.6f, new Vector3(0f, 0f, 5.4f), 6f, 0f);
        Upright("walk.2", 21.2f, -34.6f, new Vector3(0f, 0f, 5.4f), 6f, 0.5f);
        Clocked("gate", 24.4f, 1.05f, GridNorth, GridSouth, 3.8f, 0.5f, 0f);
        foreach (float z in (float[])[-32.9f, -31.7f, -30.5f, -29.3f])
        {
            Upright(FormattableString.Invariant($"slalom.a{z:0.0}"), 27f, z, Vector3.Zero, 4f, 0f);
        }

        foreach (float z in (float[])[-34.5f, -33.3f, -32.1f, -30.9f])
        {
            Upright(FormattableString.Invariant($"slalom.b{z:0.0}"), 29.4f, z, Vector3.Zero, 4f, 0f);
        }

        Add(new LaserDef { Id = "rise", Room = Grid, From = new Vector3(32f, 0.9f, GridNorth), To = new Vector3(32f, 0.9f, GridSouth), Pattern = LaserPattern.Sweep, Travel = new Vector3(0f, 1.5f, 0f), PeriodSeconds = 5f });
        Clocked("turn.n", 34.8f, 1f, GridNorth, -31.9f, 3.6f, 0.5f, 0f);
        Clocked("turn.s", 34.8f, 1f, -31.9f, GridSouth, 3.6f, 0.5f, 0.5f);

        void Across(string id, float x, float y) => Add(new LaserDef { Id = id, Room = Grid, From = new Vector3(x, y, GridNorth), To = new Vector3(x, y, GridSouth) });
        void Upright(string id, float x, float z, Vector3 travel, float period, float phase) => Add(new LaserDef
        {
            Id = id, Room = Grid, From = new Vector3(x, 0.02f, z), To = new Vector3(x, Top - 0.05f, z), Pattern = travel == Vector3.Zero ? LaserPattern.Hold : LaserPattern.Sweep, Travel = travel, PeriodSeconds = period, Phase = phase,
        });
        void Clocked(string id, float x, float y, float z0, float z1, float period, float share, float phase) => Add(new LaserDef
        {
            Id = id, Room = Grid, From = new Vector3(x, y, z0), To = new Vector3(x, y, z1), Pattern = LaserPattern.Switch, PeriodSeconds = period, OnShare = share, Phase = phase,
        });
        void Add(LaserDef beam)
        {
            b.Laser(beam);
            BeamIds.Add(beam.Id);
        }
    }

    private static void BuildGear(LevelBuilder b)
    {
        b.Weapon("tray.cricket", Tray, new Vector3(40.2f, 0.89f, -34.4f), Weapons.Arsenal.Cricket.Id);
        b.Weapon("tray.blinker", Tray, new Vector3(41.4f, 0.89f, -34.4f), Weapons.Arsenal.Blinker.Id);
        b.Device(new DeviceDef { Id = Camera, Room = Parlour, Position = new Vector3(36f, Top - 0.35f, -10.25f), Kind = DeviceKind.Camera, YawDegrees = FaceNorth, SweepDegrees = 50f, RangeMetres = 11f, ConeDegrees = 46f, PeriodSeconds = 8f, Armoured = true });
        b.Button(BeamButton, Tray, new Vector3(38.46f, 1.25f, -33f), ButtonAction.Beams, "button_red", "TURN THE BEAMS ON THEM");
        b.Button(GunButton, Gallery, new Vector3(14.94f, 1.25f, 5.86f), ButtonAction.Guns, "button_green", "WAKE THE GUNS");
        b.Item("last.vest", Last, new Vector3(37.2f, 0f, 8.2f), ItemKind.Armour);
        b.Item("mat.vest", Mat, new Vector3(5f, 0f, -33.4f), ItemKind.Armour);
        b.Weapon("last.krieg", Last, new Vector3(34.42f, 0.82f, 8.3f), "krieg");
        b.Item(Ledger, Mat, new Vector3(4.4f, 0.05f, -28.9f), ItemKind.Quest);
    }

    private static CourseDef Course() => new(
    [
        new RangeDef(RangeTest, Line, RangeGate, Boards, BoardOrder)
        {
            Room = Lane,
            FirstSeconds = 9.5f,
            Begins = "Let's begin with a bit of target practice. Eyes on the prize. The prize is their heads, so do be brutal.",
            Fails =
            [
                "Butterfingers, or trigger fingers? Neither is good enough. Again.",
                "Pemberton scored better, and he was making the tea. Again.",
                "They're plywood, Eaglet. Only two of them can dodge. Again.",
            ],
            FailsForGood = "Butterfingers. Sparrow never needed a second go, so I never built one. Good night, Eaglet.",
            Why = "TOO FEW TARGETS HIT",
            Passes = "So you can aim that thing. Good to know. Next!",
            Again = "THE TARGETS ARE SET AGAIN",
        },
        new GridDef(GridTest, Mat, GridGate, Tray, [.. BeamIds])
        {
            Begins = "Sparrow was heavy on the trigger and light on the feet. You must be both. The red bits are the bits to avoid.",
            Fails =
            [
                "Unacceptable. Back to the mat, and this time, mean it.",
                "I borrowed that beam from a bank. They were careless too. Back to the mat.",
                "Pemberton would like to know if you did that on purpose. Back to the mat.",
            ],
            FailsForGood = "Broken. A real one rings a bell, and nobody asks you to try again. Mind the step on your way out.",
            Why = "A BEAM WAS BROKEN",
            Passes = "Not a single beam broken. I shall have to make it harder. On we go!",
            Again = "THE BEAMS ARE BACK ON",
        },
        new WatchedDef(ParlourTest, Tray, ParlourGate, Passage, Pemberton)
        {
            Begins = "A Cricket to throw, a Blinker for the camera. Now get past Pemberton. Gently! He's on his last arm.",
            Fails =
            [
                "Pemberton assures me he saw you, so on his word, try again, please.",
                "He says he saw you again. He's keeping a tally on his sleeve. The empty one. Again, please.",
                "Pemberton waved that time. You might have waved back. Again, please.",
            ],
            CameraFails =
            [
                "That was the camera, not Pemberton. He's thrilled. Again, please.",
                "The camera again. It never blinks. That was rather the point of the Blinker.",
            ],
            CameraFailsForGood = "That was the camera. It has no sense of humour, and today neither have I. Off you go, Eaglet.",
            FailsForGood = "Pemberton assures me he saw you, and I've only his word and yours. I'm taking his. He's very upset for you.",
            Why = "YOU WERE SEEN",
            Passes = "Gadgets come as naturally to the Eaglet as to the Sparrow. There are many more. Most of them work.",
            Again = "PEMBERTON HAS HIS EYES SHUT UNTIL YOU GO IN",
        },
    ])
    {
        Hosts =
        [
            new CourseHostDef([Pemberton, PembertonHeld], "Pemberton is mine to test with, not yours. I can't trust you, Eaglet. Sorry.", "YOU HARMED PEMBERTON") { Breaks = "pemberton" },
            new CourseHostDef([QuillHeld], "Ow. That was me, Eaglet. I can't trust you. Also, ow.", "YOU HARMED QUILL") { Breaks = "save" },
        ],
        Rescue = new CourseRescueDef("last", "save")
        {
            Leave = [Pemberton],
            Come = [QuillHeld, PembertonHeld],
            Posts = [Intruders],
            ClosingSeconds = 24f,
            Waves = PembertonHeld,
            Guns = new GunneryDef(Office, Gallery, OfficeDoor, [QuillHeld, PembertonHeld])
            {
                OnLine = "Those are my guns. Look at a man, and they'll do the rest. Do not look at Pemberton!",
                SpareLine = "Not us! They're very obliging guns. Look at somebody else!",
                ClearLine = "Marvellous! The door's open. Do come in. Bring scissors.",
            },
        },
    };

    private static readonly TurretDef[] Guns =
    [
        new(GunNorth, Office, new Vector3(23.3f, Top - 0.45f, 0.7f)) { RestYawDegrees = FaceWest, RestPitchDegrees = -12f, BarrelMetres = 0.55f, Damage = 26f, ShotSeconds = 0.12f },
        new(GunSouth, Office, new Vector3(23.3f, Top - 0.45f, 7.3f)) { RestYawDegrees = FaceWest, RestPitchDegrees = -12f, BarrelMetres = 0.55f, Damage = 26f, ShotSeconds = 0.12f },
    ];
}
