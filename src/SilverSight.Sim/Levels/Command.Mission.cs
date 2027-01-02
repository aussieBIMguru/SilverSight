using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do and to find, and what is said. Some of it is FACTORY's, word for word: it is the same minute, heard from the other end.
public static partial class Command
{
    /// <summary>The objectives other things wait for, in order: the alarms, the drop, the gallery (where it goes loud next door), the copy begun, and the copy made.</summary>
    public const string AlarmsDone = "alarms", Dropped = "drop", Loud = "gallery", Begun = "begin", Copied = "copy";

    /// <summary>The favours, and the panels they are done at.</summary>
    public const string Favours = "favours", AskVent = "panel.vent", AskHall = "panel.hall", AskSchool = "panel.school", AskDesks = "panel.desks", AskOffices = "panel.offices";

    /// <summary>What there is to bring back: the plan of the cleanup, the register of who has been through here, and a hidden thing.</summary>
    public const string Plan = "intel.plan", Register = "intel.register", ClassPhoto = "command.photo";

    /// <summary>Whose voice the lecture is in.</summary>
    public const string TrainerVoice = "trn";

    /// <summary>How well those there shoot, against the usual, where there is armour to find and where there isn't. First guesses.</summary>
    public const float AimScale = 0.27f, HardAimScale = 0.3f;

    /// <summary>How long the mainframe takes to copy, by clearance, in seconds. First guesses.</summary>
    public static IReadOnlyList<float> CopySeconds { get; } = [45f, 50f, 55f];

    /// <summary>From the drop: how long before the hall's favour is asked, and before there is a moment to talk about what stands in the hall, in seconds. First guesses.</summary>
    private const float HallAskSeconds = 24f, PlywoodSeconds = 31f;

    /// <summary>
    /// What is seen from the gallery, in seconds from stepping into it: the roller door goes up, the squads run once the loudspeakers have
    /// said so (which waits for the telephone call, about fifteen seconds), and the door on to the racks is held until most of them have gone,
    /// so that nobody runs past the lot (R69's review). First guesses.
    /// </summary>
    public const float RollerSeconds = 14.5f, RollerTravelSeconds = 3.5f, SquadsSeconds = 17.5f, RanksApartSeconds = 1.2f, MenApartSeconds = 0.3f, GallerySeconds = 22.5f;

    /// <summary>How long after the mainframe's spare rifle is taken another is there, in seconds.</summary>
    private const float SpareGunSeconds = 30f;

    private static RadioCueDef EagleSays(string line) => new(line) { Voice = Carrier.EagleRadio, Caption = "EAGLE" };

    private static RadioCueDef SparrowSays(string line) => new(line) { Voice = Underworks.SparrowRadio, Caption = "SPARROW" };

    private static RadioCueDef HaskSays(string line) => new(line);

    private static RadioCueDef Speakers(string line) => new(line) { Voice = "x", Loudspeaker = true };

    /// <summary>The lecture, about thirty seconds round (Gavin: "one is it's important to be able to be ready for anything, the enemy could surprise you at any moment").</summary>
    private static LectureDef TheLecture => new(Trainer, Training,
    [
        new LectureLine("Again. From the top, for those at the back.", 4f),
        new LectureLine("You go in by the loading doors, in pairs. Nobody stops to talk.", 5.4f),
        new LectureLine("The belts will be running. Keep off the belts.", 4.4f),
        new LectureLine("It is important to be ready for anything. The enemy could surprise you at any moment.", 5.4f) { Ironic = true },
        new LectureLine(InTheVents, 7.6f) { Ironic = true },
        new LectureLine("You will wear your helmet. You will not take it off because you feel warm.", 5.6f),
    ]);

    private static AskedDef TheFavours => new(Favours,
    [
        new AskDef(AskVent, Favour.Line, [1f, -20f, 15f, -18.9f])
        {
            After = AlarmsDone, Call = "Eagle. I'm on a belt, and there's a press at the end of it. Stop it, would you?", Wants = "STOP THE BELT", Thanks = "It's stopped. I owe you one.", Missed = "Never mind. I jumped.",
        },
        new AskDef(AskHall, Favour.Line, [10f, -44f, 30.3f, -20.25f])
        {
            // Once the class has been dealt with, more or less, and before anybody has time to talk about the plywood.
            From = FromSecret, After = Dropped, AfterSeconds = HallAskSeconds, Call = "There's another belt. There's always another belt. Would you?", Wants = "STOP THE OTHER BELT", Thanks = "Thank you. What's all that noise?", Missed = "Too late. I've lost a sleeve.",
        },
        new AskDef(AskSchool, Favour.Lights, [26.3f, -62f, 30.3f, -46f])
        {
            After = Dropped, Call = "There's a guard here who won't move. I'd like the lights out, in the passage.", Wants = "PUT OUT THE LIGHTS", Thanks = "Lovely. I can't see a thing, and nor can he.", Missed = "He's seen me. I've had to be rude.",
        },
        new AskDef(AskDesks, Favour.Line, [22f, -84f, 32f, -62.3f])
        {
            From = FromCovert, After = Dropped, Call = "I'm going back the other way. Belt, please!", Wants = "STOP THE BELT", Thanks = "You're a friend.", Missed = "I walked. It's fine.",
        },
        new AskDef(AskOffices, Favour.DeadAlarms, [38f, -84f, 56f, -62.3f])
        {
            After = Dropped, Call = "Somebody's running for the alarm. Kill it, quickly!", Wants = "KILL THEIR ALARMS", Thanks = "He's pressing it. He's still pressing it. Poor man.", Missed = "It rang. I said I was from the council.",
        },
    ]) { Voice = Underworks.SparrowRadio, Until = Loud, Why = "TOO MANY FAVOURS MISSED" };

    private static void BuildThings(LevelBuilder b)
    {
        b.Item(Plan, Briefing, new Vector3(11.4f, 1.13f, -45.9f), ItemKind.Quest);
        b.Item(Register, Records, new Vector3(29.6f, 0.88f, -93.3f), ItemKind.Quest);
        b.Item(ClassPhoto, Lockers, new Vector3(38.85f, 0.47f, -42.6f), ItemKind.Quest);
        b.Item("breakout.vest", Breakout, new Vector3(38.1f, 0.53f, -87.5f), ItemKind.Armour);

        // A rifle two steps from where the vents come down, since seven rounds is not many for a class of ten; then where the rifles are kept,
        // on the way, and one at the mainframe that is always there: nobody is left with a pistol and nothing in it.
        b.Weapon("hall.krieg", Training, new Vector3(12.5f, 0.05f, -23.5f), "krieg");
        b.Weapon("armoury.krieg", Armoury, new Vector3(1.5f, 1.05f, -4.4f), "krieg");
        b.Weapon("lockers.krieg", Lockers, new Vector3(33.2f, 0.05f, -48.6f), "krieg");
        b.Add(new ItemDef("core.krieg", Core, new Vector3(56.2f, 1.2f, -10.6f), ItemKind.Weapon, Weapon: "krieg") { BackAfterSeconds = SpareGunSeconds });

        b.Pad(StartPad, VentOne, new Vector3(0f, VentY, -0.9f), FaceNorth);
        b.Pad("bay." + StageBays[0], Training, new Vector3(20f, 0f, -24f), FaceWest);
        b.Pad("bay." + StageBays[1], School, new Vector3(28.3f, 0f, -24f), FaceNorth);
        b.Pad("bay." + StageBays[2], Offices, new Vector3(28.3f, 0f, -64f), FaceNorth);
        b.Pad("bay." + StageBays[3], Gallery, new Vector3(58.3f, 0f, -79f), FaceSouth);
        b.Pad("bay." + StageBays[4], Core, new Vector3(60f, 0f, -18f), FaceSouth);
        b.Pad("bay." + StageBays[5], WayOut, new Vector3(50f, 0f, -15.7f), FaceWest);
    }

    private static RadioCueDef[] TheCues =>
    [
        EagleSays("I'm in the vents. It's very clean in here. Somebody dusts.") with { Rooms = [VentOne], NotBefore = 1f },
        HaskSays("Their alarms go through one box, at the end of that shaft. Do see to it first.") with { Rooms = [VentOne], NotBefore = 1.5f, UnlessDone = AlarmsDone },
        EagleSays("Recruits. A canteen, and an armoury next door to it. They're training people up.") with { Box = [-0.6f, -13f, 0.6f, -5f], UnlessDone = Dropped, OrNotYetGiven = true },
        EagleSays("That's the alarms. They can press what they like.") with { WhenDone = AlarmsDone, AfterSeconds = 0.4f },
        EagleSays("The last grille is loose. And there's a whole class under it.") with { Box = [8.4f, -20f, 15f, -18.9f], OnlyAfter = AlarmsDone, AfterAsk = AskVent, UnlessDone = Dropped, OrNotYetGiven = true },

        // Eagle doesn't wait for anybody to finish (Gavin: "where we quip on landing 'how about some live combat, boys!'").
        EagleSays(Quip) with { WhenDone = Dropped, CutsIn = true, AtOnce = true, UnlessCutInOn = InTheVents },
        EagleSays(OrderedQuip) with { WhenDone = Dropped, CutsIn = true, AtOnce = true, IfCutInOn = InTheVents },
        EagleSays("It's the works next door. All of it, in plywood. And everybody they've cut out to shoot at is a worker.") with { WhenDone = Dropped, AfterSeconds = PlywoodSeconds },
        HaskSays("Then they mean to empty it, one day, and they practise.") with { Follows = true },
        HaskSays("That will be useful, once we have enough to take them down in the public eye.") with { Follows = true },
        HaskSays("We are nowhere near it. It has to be irrefutable. Carry on.") with { Follows = true },
        HaskSays("If they have rehearsed it, they have written it down. Look in the briefing room.") with { Rooms = [School, Briefing], From = FromSecret, UnlessTaken = Plan },
        EagleSays("It's called a closing. There's a timetable, and a box to tick for each of them.") with { WhenTaken = Plan },
        HaskSays("And there will be a register. I want to know who has been through there. Try the offices.") with { Rooms = [Offices], From = FromCovert, UnlessTaken = Register },
        EagleSays("Four hundred names. They give them numbers, and then they cross out the names.") with { WhenTaken = Register },
        new RadioCueDef("A CLASS PHOTOGRAPH. THE SAME CLASS, EVERY YEAR, AND NEVER THE SAME FACES") { WhenTaken = ClassPhoto, Seen = true },

        // FACTORY's minute, from this end of it. The call is heard here as it ends; what Eagle and Sparrow say is what they say there.
        new RadioCueDef("There are people on shift.") { Voice = Factory.ManagerVoice, Caption = "MANAGER", WhenDone = Loud },
        new RadioCueDef("Close it. All of it.") { Voice = Factory.VossVoice, Caption = "WOMAN ON THE TELEPHONE", Follows = true },
        EagleSays("Voss. As in Calder and Voss. And that last part sounded very final.") with { WhenDone = Loud, AfterSeconds = 4f },
        Speakers("Attention. Closing at the works. Squads to the vehicles. This is not a rehearsal.") with { WhenDone = Loud, AfterSeconds = 10f },
        SparrowSays("Heads up. Something's going down here.") with { WhenDone = Loud, AfterSeconds = 15f },
        EagleSays("Good, because if it wasn't them, it would have been me tripping the alarm with what I'm about to do.") with { WhenDone = Loud, AfterSeconds = 18f },
        SparrowSays("They're shooting at the workers as well.") with { WhenDone = Loud, AfterSeconds = 29f },
        EagleSays("We can only save so many people. Do what we can. The mission remains.") with { WhenDone = Loud, AfterSeconds = 32f },

        EagleSays("They've left something behind to mind the racks. It's got tracks.") with { Rooms = [Racks], UnlessDone = Begun, OrNotYetGiven = true },
        EagleSays("There's the mainframe. This is going to be noisy.") with { Rooms = [Core], UnlessDone = Begun, OrNotYetGiven = true },
        EagleSays("I've got it all, and they know it. I'm coming out by the front. Where are you?") with { WhenDone = Copied, AfterSeconds = 1f },
        SparrowSays("At the loading doors. Run.") with { Follows = true },
        EagleSays("I can see daylight.") with { Rooms = [Lobby], OnlyAfter = Copied },
    ];

    /// <summary>What Eagle says on landing ◆.</summary>
    public const string Quip = "How about some live combat, boys!";

    /// <summary>What the trainer gives as an example ◆, and what Eagle says on landing in the middle of it ◆.</summary>
    public const string InTheVents = "For example, a spy could be in one of those air vents right now, listening to us, and spring out at any moment.", OrderedQuip = "Hi there. You ordered one spy in the vents?";

    private static MissionDef TheMission() => new("Command")
    {
        Agent = "EAGLE",
        OrdersFrom = "sparrow",
        SignedBy = "Sparrow",
        SignedAs = string.Empty,
        Place = "Chile",
        When = "1310 hours",
        Briefing =
        [
            "Next to the works is a long low building that is on no map. It has more aerials than windows, and lorries that are never unloaded. What the Meridian know about the works is on a mainframe inside it. Quill would like it.",
            "You take the air vents. I take the goods entrance. Cut their alarms first, copy the mainframe, and leave by the front like a visitor.",
            "I may ask you for the odd favour on the way. Thirty seconds is plenty.",
        ],
        Notes =
        [
            new DossierNote("eagle", "You get a box and I get a pipe. I'd like to speak to whoever books the travel."),
            new DossierNote("quill", "Any wall panel will do! They're all on one wire. Hold on to it for four seconds, and don't lick your fingers first."),
            new DossierNote("marsh", "Forty young men at a time answer the same advertisement: outdoor work, abroad, no questions. We have the advertisement. We have never had one of the young men. O."),
        ],
        TargetSeconds = 780f,
        AlarmSeconds = Carrier.AlarmRings,
        PartiesPressFrom = FromPassage,
        Loadout = [new LoadoutItem("wren9_s")],
        RadioTakesTurns = true,

        // Dim, and lit by its screens: they see about as well as anybody does indoors. What is over their heads they don't look at.
        Senses = new SensesDef { Vigilant = true, AimScale = AimScale, HardestAimScale = HardAimScale, SightMetres = 24f },
        Crawl = new CrawlDef([VentOne, VentTwo]),
        AlarmsCut = new AlarmsCutDef(AlarmsDone, Begun),
        Lecture = TheLecture,
        Asked = TheFavours,
        Plug = new PlugDef(Console, Copied) { Name = "EAGLE", Seconds = [.. CopySeconds], Metres = 20f, Room = Core, UnderFire = true },
        DroneGuns = [TheTank],

        // The rank nearest the door first, and then the one behind it.
        WalkOffs = [.. Squads.Select((man, i) => new WalkOffDef(man, Loud, "squads.leave") { AfterSeconds = SquadsSeconds + (SquadMen / AbreastInSquads - 1 - i / AbreastInSquads) * RanksApartSeconds + i % AbreastInSquads * MenApartSeconds, Runs = true })],
        Parties = Parties,
        FullMusicFrom = Dropped,
        Unlocks =
        [
            // Not before the favour that can only be done from up there: there is no way back to it.
            new UnlockDef(AlarmsDone, GrilleDoor, VentY) { AfterAsk = AskVent, Message = "THE LAST GRILLE IS LOOSE" },
            new UnlockDef(Loud, RacksDoor, 0f) { AfterSeconds = GallerySeconds, Message = "THE DOOR AHEAD UNLOCKS", HoldsGuards = true },
            new UnlockDef(Copied, OutDoor, 0f) { Message = "THE WAY OUT IS OPEN", HoldsGuards = true, Opens = true },
        ],
        Changes = [new SceneChangeDef(Loud) { AfterSeconds = RollerSeconds, Moves = [RollerDoor], Hides = [RollerDoor], Travel = new Vector3(0f, 4.3f, 0f), TravelSeconds = RollerTravelSeconds, Rumble = 0.12f }],
        Cues = TheCues,
        Objectives =
        [
            new ObjectiveDef(AlarmsDone, ObjectiveKind.Use, "Cut the alarms, from the vents") { Targets = [AlarmPanel] },
            new ObjectiveDef(Dropped, ObjectiveKind.Reach, "Drop in on the class") { Targets = [Training], After = AlarmsDone },
            new ObjectiveDef(Favours, ObjectiveKind.Hold, "Do Sparrow's favours"),
            new ObjectiveDef("plan", ObjectiveKind.Collect, "Find what they have been rehearsing") { Targets = [Plan], From = FromSecret, After = Dropped },
            new ObjectiveDef("register", ObjectiveKind.Collect, "Take the register of recruits") { Targets = [Register], From = FromCovert, After = Dropped },
            new ObjectiveDef(Loud, ObjectiveKind.Reach, "Find the way to the mainframe") { Targets = [Gallery], After = Dropped },
            new ObjectiveDef(Begun, ObjectiveKind.Use, "Plug in to the mainframe") { Targets = [Console], After = Loud },
            new ObjectiveDef(Copied, ObjectiveKind.Hold, "Stay with it until it is copied") { After = Begun },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Get out by the front") { Targets = [Front], After = Copied },
        ],
    };
}
