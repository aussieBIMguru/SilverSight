using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What is said in HAVEN over the radio and the loudspeakers. Stroud has no name on the screen until he has given it. Each line is short
// enough for one breath: a clip is eight seconds at most.
public static partial class Haven
{
    private const string OneIn = "That's New York's. The door beside you will take you back in, one floor down.", TwoIn = "Beijing's. One more, Eaglet, and it's the deepest.", ThreeIn = "That's all three! Nothing in them now but water.",
        HoldThem = "Keep them off that ramp until it goes.", Rolling = "We're rolling. Hold on to something.";

    private static readonly float[] Anywhere = [-60f, -60f, 100f, 60f];

    private static RadioCueDef Hask(string line) => new(line) { Caption = "HASK" };

    private static RadioCueDef Quill(string line) => new(line) { Voice = Raid.QuillVoice, Caption = "QUILL" };

    private static RadioCueDef Bird(string line) => new(line) { Voice = Underworks.SparrowRadio, Caption = "SPARROW" };

    /// <summary>Stroud on the loudspeakers, before he has said who he is and after.</summary>
    private static RadioCueDef Voice(string line) => new(line) { Voice = Chambers.StroudVoice, Loudspeaker = true, Caption = "VOICE" };

    /// <inheritdoc cref="Voice"/>
    private static RadioCueDef Himself(string line) => Voice(line) with { Caption = "STROUD" };

    /// <summary>The shelter's own voice.</summary>
    private static RadioCueDef Computer(string line) => new(line) { Voice = "x", Loudspeaker = true };

    private static RadioCueDef[] Cues() =>
    [
        // The first count has run out. Gavin's own, word for word: what Hask says, and how it is put right.
        Hask("God save us all. There'll be a lot less of us by morning.") with { WhenClockOut = LaunchClock },
        Voice("'Fewer', Mr Hask.") with { WhenClockOut = LaunchClock },
        Voice("Farewell, Eaglet. A valiant effort, but the Meridian is inevitable.") with { WhenClockOut = LaunchClock },

        // At the door.
        Hask("Quill's worm has found their targets, Eaglet. New York. Beijing. Singapore.") with { Box = Anywhere, NotBefore = 1.5f, UnlessDone = DoseOne },
        Quill("They've begun counting, so do please run.") with { Follows = true, UnlessDone = DoseOne },
        Quill("My compound has to go in at the core of each one. There's a hatch in the side. Three doses, three hatches.") with { Follows = true, UnlessDone = DoseOne },
        Hask("Every airport in the world is one change from those three. There'd be nobody left but them.") with { Follows = true, UnlessDone = DoseOne },

        // Down. Stroud's first is Gavin's in substance. The way up is through these halls as well, and whatever was run past on the way down
        // is not to be said there by a dead man. (Each goes by its own hall's dose: one not given yet counts as no longer to be done.)
        Voice("You are too late. The Meridian remembers its enemies.") with { Rooms = [HallOne], UnlessDone = DoseOne },
        Voice("It will remember them with great care in the new world. Should you dare to live in it.") with { Follows = true, UnlessDone = DoseOne },
        Quill("There it is. That one is for New York. The hatch is at the bottom of the stair.") with { Rooms = [Gantry(1, "e")], UnlessDone = DoseOne },
        Voice("There are four hundred beds in this house, Eaglet. None of them was ever meant for you.") with { Rooms = [HallTwo], UnlessDone = DoseTwo },
        Quill("Beijing's. Two ladders, and mind the gap in the middle.") with { Rooms = [Gantry(2, "s")], UnlessDone = DoseTwo },
        Voice("You do keep on. I had thought that somebody would have told you it was over.") with { Rooms = [HallThree], UnlessDone = DoseThree },
        Quill("Singapore's. The way down is through the concrete, on the far side.") with { Rooms = [Gantry(3, "w")], UnlessDone = DoseThree },

        // Gavin's: how close it is being cut.
        Hask("A minute and a half, Eaglet. We're cutting it close.") with { WhenClockLeft = LaunchClock, ClockSeconds = CloseSeconds },

        // All three fly. It is Quill who has to say what that means.
        Computer("Launch authorised. All silos.") with { WhenDone = DoseThree, AfterSeconds = 2.2f },
        Hask("They've fired all three. Quill, is that nothing?") with { WhenDone = DoseThree, AfterSeconds = 7f },
        Quill("There's no plague in them, sir. But each would flatten a city like a nuclear one.") with { Follows = true, UnlessDone = Freed },
        Hask("Then we're not out of the woods. Get to the bottom, Eaglet.") with { Follows = true, UnlessDone = Freed },

        // The lowest chamber.
        Quill("Eaglet, the doses. I can talk to them. Give me a few minutes and I might turn those things round.") with { WhenDone = Freed, AfterSeconds = 5f },
        Himself("So Sparrow sings after all. I have always been sentimental about birds.") with { WhenDone = Freed, AfterSeconds = 16f, UnlessDone = DoorOne },
        Himself("Open what you like. There will be no locks in the new world. Nobody to keep out.") with { WhenDone = DoorOne, AfterSeconds = 3f, UnlessDone = DoorTwo },
        Himself("There will be gardens, and silence. I have so looked forward to the silence.") with { WhenDone = DoorOne, AfterSeconds = 18f, UnlessDone = DoorTwo },
        Himself("You suppose that somebody will thank you for this. Who did you think would be left to do it?") with { WhenDone = DoorTwo, AfterSeconds = 3f, UnlessDone = DoorThree },

        // And out of it. The computer's line is Gavin's own, and so is the order: Quill has done it, or so he thinks; then he sees that he
        // has not; and only then do the alarm and the building's own voice begin.
        Quill("I've done it! All three, turned round. They're bound for the middle of the ocean.") with { WhenDone = Finished, AfterSeconds = 2.6f },
        Quill("One of them has locked on to somewhere new, and I've lost it. Eaglet, it's Haven. It's coming to you.") with { Follows = true },
        Computer("Operation cleanup triggered. Evacuate.") with { WhenDone = Finished, AfterSeconds = EvacuateAfter },
        Hask("Not the way you came. That's burning. Up the stairs, both of you, and don't stop.") with { Follows = true, UnlessDone = WayOut },
        Bird("That side's gone. Through the bedrooms, on the left.") with { Rooms = [CornerThree], OnlyAfter = Finished, CutsIn = true },
        Bird("Two more floors. Keep up, Eaglet.") with { Rooms = [CornerTwo], OnlyAfter = Finished, CutsIn = true },
        Bird("Front doors. There's a plane out there with its tail down.") with { Rooms = [TerraceEast], OnlyAfter = Finished, CutsIn = true },

        // The stand is as long as it is whatever was on the clock, and this is why it has changed.
        Quill("I had its speed wrong, Eaglet. A minute at the most.") with { WhenDone = WayOut, AfterSeconds = 5f, CutsIn = true },

        // Gavin's idea: Sparrow, through the door to the front, has to ask. It is over before the plane rolls.
        Bird("Quill. I can fly it. How do I start it?") with { WhenDone = WayOut, AfterSeconds = AsksAfter },
        Quill("Pumps on, then the starters over your head, left to right. There are four.") with { Follows = true, CutsIn = true },
        Bird("There are five.") with { Follows = true, CutsIn = true },
        Quill("Then don't touch the fifth!") with { Follows = true, CutsIn = true },

        new RadioCueDef("A CARD ON THE PILLOW: 'GOOD EVENING. WELCOME HOME.'") { WhenTaken = PillowCard, Seen = true },

        // Said by the objectives as they are done, and at the plane. Listed for whose voice and name they have.
        .. ((string[])[OneIn, TwoIn, ThreeIn]).Select(Quill), Hask(HoldThem), Bird(Rolling),
    ];
}
