using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do, and what Quill says between the tests (what he says of them is in Trial.Course.cs). Pemberton
// is never heard: Quill always says what Pemberton says.
public static partial class Trial
{
    /// <summary>The hidden evidence: the visitors' book of a place nobody is supposed to have visited.</summary>
    public const string Ledger = "trial.visitors_book";

    /// <summary>Seconds there are to save Quill, by clearance, easiest first; and Sparrow's time for the whole of it, chalked on the board in the hall.</summary>
    public static readonly float[] RescueSeconds = [120f, 100f, 85f];

    /// <inheritdoc cref="RescueSeconds"/>
    public const float SparrowsSeconds = 270f;

    private static readonly RadioCueDef[] Cues =
    [
        new("Ah, there you are. I'll come back when I know I'm in safe hands. Sparrow's were. Let's have a look at yours.") { Rooms = [Hall], NotBefore = 1.5f, UnlessDone = RangeTest },
        new("Save me! There are men in my office. They've got me, and they've got Pemberton!") { WhenDone = "last", AfterSeconds = 1.5f, CutsIn = true, UnlessDone = "save" },
        new("Forget the last test. I find I'd much rather be alive. Back the way you came!") { WhenDone = "last", AfterSeconds = 7f, CutsIn = true, UnlessDone = "save" },
        new("The red button! The beams know you now. They'll only mind the company.") { CutsIn = true, Rooms = [Tray], OnlyAfter = "last", UnlessDone = "save" },
        new("My plywood is still going up and down. Shoot the ones that shoot back.") { Rooms = [Mat, Lane], OnlyAfter = "last", UnlessDone = "save" },
        new("The door marked private. Just this once, it means you.") { CutsIn = true, Rooms = [Hall], OnlyAfter = "last", UnlessDone = "save" },
        new("They're looking right at you, and all they see is a mirror. Press the green button.") { CutsIn = true, Rooms = [Gallery], UnlessDone = "save" },
        new("Well! You've proved yourself in the lab as well as the field. Pemberton is waving, as best he can.") { WhenDone = "save", AfterSeconds = 0.6f, CutsIn = true },
        new("Quicker than Sparrow! I shall have to dust a different name.") { WhenDone = "save", AfterSeconds = 6f, InTime = true },
        new("Sparrow was quicker. Sparrow was not, however, asked to save my life.") { WhenDone = "save", AfterSeconds = 6f, InTime = false },
        new("I'm coming with you. Back to the agency, and we'll bring the fight to the Meridian.") { WhenDone = "save", AfterSeconds = 9f },
    ];

    private static MissionDef Mission() => new("Trial")
    {
        Place = "Under the city",
        When = "0350 hours",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "Quill has been reading the Meridian's post for us since the siege, from wherever he happened to be. I want him back with us. He says he will come when he is satisfied that you are as safe a pair of hands as Sparrow.",
            "He has built something to find out. I asked what it was. He said it was a surprise, and that Pemberton had enjoyed it.",
            "Humour him. And kindly do not harm Mr Pemberton. I am told that is Quill's job.",
        ],
        Notes =
        [
            new DossierNote("quill", "Three small tests and a large one. Bring the quiet pistol. All else is on the tray when you get to it: a Cricket, which you throw, and a Blinker, which you point at a camera. Pemberton will be in the third room. He is part of the test and not part of the target."),
            new DossierNote("marsh", "Sparrow's time is on the board in his hall. It has been there for years. He dusts it. O."),
        ],
        Loadout = [new LoadoutItem("halden_s"), new LoadoutItem("knife")],
        TargetSeconds = SparrowsSeconds,
        RadioVoice = Raid.QuillVoice,
        RadioTakesTurns = true,
        RadioCaption = "QUILL",
        FullMusicFrom = "last",
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
        Course = Course(),
        Turrets = Guns,
        Clocks =
        [
            new ClockDef("quill", "QUILL")
            {
                StartSeconds = RescueSeconds, After = "last", AfterSeconds = 4f, Stops = "save", Fails = "save", Why = "THEY HAVE TAKEN QUILL", WarnAt = [60f, 30f, 10f], EndsAfterSeconds = 4f,
            },
        ],
        PowerCuts = [new PowerCutDef("trial") { After = "last", AmbientShare = 0.8f, Rooms = [Hall, Line, Lane, Mat, Grid, Tray, Parlour, Passage], Keeps = ["lane.lamp2", "lane.lamp4", "lane.lamp6", "line.lamp2", "parlour.lamp2", "parlour.lamp3", "mat.lamp1", "grid.lamp1", "grid.lamp2", "tray.lamp1", "hall.lamp2", "passage.lamp1"], Message = "THE LIGHTS HAVE GONE" }],
        Unlocks = [new UnlockDef("last", GalleryDoor, 0f)],
        Cues = Cues,
        Objectives =
        [
            new ObjectiveDef(RangeTest, ObjectiveKind.Station, "Shoot enough of Quill's targets in the head") { Targets = [RangeTest] },
            new ObjectiveDef(GridTest, ObjectiveKind.Station, "Cross the beams without breaking one") { Targets = [GridTest], After = RangeTest },
            new ObjectiveDef(ParlourTest, ObjectiveKind.Station, "Get past Pemberton without being seen") { Targets = [ParlourTest], After = GridTest },
            new ObjectiveDef("last", ObjectiveKind.Reach, "Go to the last test") { Targets = [Last], After = ParlourTest },
            new ObjectiveDef("save", ObjectiveKind.Rescue, "Save Quill and Pemberton") { Targets = [QuillHeld, PembertonHeld], After = "last" },
            new ObjectiveDef("pemberton", ObjectiveKind.Avoid, "Don't harm Pemberton. That's Quill's job") { Rule = AvoidRule.HarmCivilian, Except = [QuillHeld] },
        ],
    };
}
