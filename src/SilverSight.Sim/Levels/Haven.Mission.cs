using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do in HAVEN, in the one order there is; the two counts; and the scenes at the bottom and at the plane. What is said is
// in Haven.Words.cs.
public static partial class Haven
{
    /// <summary>The objectives, in order: a dose in each missile, the scene in the lowest chamber, the three doors, Stroud, the way out, and the ramp.</summary>
    public const string DoseOne = "dose.1", DoseTwo = "dose.2", DoseThree = "dose.3", Freed = "chamber", DoorOne = "door.1", DoorTwo = "door.2", DoorThree = "door.3", Finished = "stroud", WayOut = "out", OnRamp = "ramp";

    /// <summary>The two counts.</summary>
    public const string LaunchClock = "launch", ImpactClock = "impact";

    /// <summary>The seconds on each by clearance, easiest first. The first is the same for all of them (Gavin, having played it: "just a flat 5 minutes").</summary>
    public static float[] LaunchSeconds => [300f, 300f, 300f];

    /// <inheritdoc cref="LaunchSeconds"/>
    public static float[] ImpactSeconds => [240f, 210f, 180f];

    /// <summary>What is left on the first when Hask says how close it is; and how long after the run to the plane begins Sparrow asks how to start it, which is as the stand does.</summary>
    public const float CloseSeconds = 90f, AsksAfter = 14f;

    /// <summary>The hidden evidence.</summary>
    public const string PillowCard = "haven.pillow_card";

    /// <summary>How well they shoot, against the usual, and on the hardest clearance. First guesses.</summary>
    public const float GuardsAimScale = 0.24f, HardestAimScale = 0.21f;

    /// <summary>What Sparrow can take at each door on the one clearance where anything hurts them. A first guess: at 420 they were lost in one run in five by a shot who never missed.</summary>
    public const float SparrowHealth = 620f;

    /// <summary>When in the scene the last thing is said before it, when Sparrow fires, and when it is over.</summary>
    public const float LastWordsAt = 33.4f, FirstShotAt = 38f, FreedAt = 42.5f;

    /// <summary>How long after the first the other two are: time to be seen to turn from one to the next. First guesses.</summary>
    private const float SecondShotAfter = 0.6f, ThirdShotAfter = 1.35f;

    private static void BuildThings(LevelBuilder b)
    {
        // Cartridges on a wall at every storey, and one where there is most need of them.
        b.Button("cartridges.1", StubOne, new Vector3(5.93f, First + 1.35f, 41f), ButtonAction.Ammo, "button_ammo");
        b.Button("cartridges.2", StubTwo, new Vector3(-43.03f, Second + 1.35f, 7f), ButtonAction.Ammo, "button_ammo");
        b.Button("cartridges.3", StubThree, new Vector3(-6.6f, Third + 1.35f, -43.03f), ButtonAction.Ammo, "button_ammo");
        b.Button("cartridges.4", Well, new Vector3(-In + 0.03f, Bottom + 1.35f, 3.4f), ButtonAction.Ammo, "button_ammo");
        b.Button("cartridges.5", Well, new Vector3(In - 0.03f, Bottom + 1.35f, -1.4f), ButtonAction.Ammo, "button_ammo");
        b.Button("cartridges.6", ResidenceLow, new Vector3(-20.03f, Third + 1.35f, -6.2f), ButtonAction.Ammo, "button_ammo");

        // Two vests and no more: one about half way down, and one at the bottom, in the open, for the doors and the climb (Gavin).
        b.Item("home.vest.high", ResidenceHigh, new Vector3(-22.4f, Second, 7.2f), ItemKind.Armour);
        b.Item("well.vest", Well, new Vector3(-6.5f, Bottom, 1.8f), ItemKind.Armour);
        b.Item(PillowCard, ResidenceHigh, new Vector3(-21f, Second + 0.62f, 9.2f), ItemKind.Quest);

        // Their mark, cut by hand into the concrete by somebody who worked there before there was a shelter.
        b.Scenery("three.mark", StubThree, new Vector3(-12.18f, Third + 1.2f, -46.6f), new Vector3(-12.16f, Third + 1.9f, -45.9f), "symbol_scratched", 0.7f);
    }

    private static UnlockDef Opens(string after, Vector2 door, float y, float seconds) => new(after, door, y) { Opens = true, AfterSeconds = seconds };

    private static MissionDef Mission(LevelBuilder b, DroneGunDef[] guns) => new("Haven")
    {
        Place = "Haven. Inside the Arctic Circle",
        When = "Present day. The same evening",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Briefing =
        [
            "You are at their front door, and it is open. There are three missiles in the ground under Haven. By the time you read this, Quill's worm will have told us where they are pointed.",
            "The middle of it is a single shaft with everything built around it. Each missile stands at the end of a corridor, and each is lower than the last. You will have to go down.",
            "I have no one else to send, and there will be no second attempt. Whoever is in charge of that place will be at the bottom of it.",
        ],
        Notes =
        [
            new DossierNote("quill", "Three doses, one for each. It goes in at the hatch and needs a moment to look round. Don't shake it. If you have shaken it, don't tell me."),
            new DossierNote("marsh", "I have not booked your return. I should like it understood that this is an oversight and not an opinion. O."),
        ],
        Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("krieg"), new LoadoutItem("grenade", 3)],
        TargetSeconds = 540f,
        RadioTakesTurns = true,
        BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills, BadgeKind.NoAlarm],
        Senses = new SensesDef { AimScale = GuardsAimScale, HardestAimScale = HardestAimScale },
        PartiesPressFrom = DoorWaves,
        DroneGuns = guns,
        Clocks =
        [
            new ClockDef(LaunchClock, "LAUNCH") { StartSeconds = LaunchSeconds, Stops = DoseThree, Fails = DoseThree, Why = "THE MISSILES HAVE GONE", WarnAt = [120f, 60f, 30f], WarnSay = "Launch in {0}.", EndsAfterSeconds = 19f },
            new ClockDef(ImpactClock, "IMPACT") { StartSeconds = ImpactSeconds, After = Finished, AfterSeconds = EvacuateAfter, Fails = WayOut, Why = "THE MISSILE CAME DOWN ON HAVEN", WarnAt = [120f, 60f], WarnSay = "Impact in {0}.", Kills = true },
        ],
        Unlocks =
        [
            Opens(DoseOne, OutOfOne, Second, 0.6f), Opens(DoseTwo, OutOfTwo, Third, 0.6f), Opens(DoseThree, OutOfThree, Bottom, WayOnAfter),
            Opens(DoorOne, BlastDoors[0], Bottom, 0.3f), Opens(DoorTwo, BlastDoors[1], Bottom, 0.3f), Opens(DoorThree, BlastDoors[2], Bottom, 0.3f),
            Opens(Finished, FootDoor, Bottom, EvacuateAfter), Opens(Finished, ShutterNorth, Third, EvacuateAfter), Opens(Finished, HomeLowDoor, Third, EvacuateAfter), Opens(Finished, HomeStairDoor, Second, EvacuateAfter), Opens(Finished, ShutterSouth, First, EvacuateAfter), Opens(Finished, FrontDoors, 0f, EvacuateAfter),
        ],
        Changes = Launches(b),
        PowerCuts = LightsOut(b),
        Destruct = ComingApart(b),
        Falls = RoofFalls(),
        Reinforcements = [new ReinforcementsDef(Finished, ClimbWaveList) { UntilRooms = [Lock], FirstSeconds = EvacuateAfter + 1f, EverySeconds = 6f, Together = 3, MostUp = 4, NearestMetres = 6f, FurthestMetres = 34f }],
        Partner = Beside(),
        Capture = Held(),
        Fugitive = Runs(),
        Ramp = Away(),
        Cues = Cues(),
        Objectives =
        [
            new ObjectiveDef(DoseOne, ObjectiveKind.Use, "Put the compound in the missile for New York") { Targets = [Hatches[0]], Radio = OneIn },
            new ObjectiveDef(DoseTwo, ObjectiveKind.Use, "Put the compound in the missile for Beijing") { Targets = [Hatches[1]], After = DoseOne, Radio = TwoIn },
            new ObjectiveDef(DoseThree, ObjectiveKind.Use, "Put the compound in the missile for Singapore") { Targets = [Hatches[2]], After = DoseTwo, Radio = ThreeIn },
            new ObjectiveDef(Freed, ObjectiveKind.Hold, "Get to the lowest chamber") { After = DoseThree },
            new ObjectiveDef(DoorOne, ObjectiveKind.Hold, "Cover Sparrow at the first blast door") { After = Freed, NotInFolder = true },
            new ObjectiveDef(DoorTwo, ObjectiveKind.Hold, "Cover Sparrow at the second blast door") { After = DoorOne, NotInFolder = true },
            new ObjectiveDef(DoorThree, ObjectiveKind.Hold, "Cover Sparrow at the third blast door") { After = DoorTwo, NotInFolder = true },
            new ObjectiveDef(Finished, ObjectiveKind.Eliminate, "Deal with Stroud") { Targets = [Stroud], After = DoorThree, DownWillDo = true, NotInFolder = true },
            new ObjectiveDef(WayOut, ObjectiveKind.Hold, "Get back up and out of Haven") { After = Finished },
            new ObjectiveDef(OnRamp, ObjectiveKind.Board, "Hold the ramp") { After = WayOut, NotInFolder = true },
        ],
    };

    /// <summary>Sparrow, from the first shot to the plane.</summary>
    private static PartnerDef Beside()
    {
        string[][] stopped = [["Get them off me!", "Not now!"], ["I need both hands for this.", "Behind me, Eaglet!"], ["Not again.", "I am trying to work."]];

        // Each door's three lots, as shares of the work: at the first they come one after another; at the second the side door goes first and
        // everything comes down the ropes on top of it; at the third both lots are down the ropes at once, and the last come in late.
        (float Down, float Side, float DownAgain)[] times = [(0.04f, 0.38f, 0.68f), (0.4f, 0.03f, 0.58f), (0.03f, 0.62f, 0.14f)];
        PartnerJobDef Door(int door, string objective, string after, string call)
        {
            int first = DoorWaves + (door - 1) * 3;
            (float down, float side, float again) = times[door - 1];
            PartnerWaveDef[] waves = [new PartnerWaveDef(down, first) { Ropes = Ropes(door - 1) }, new PartnerWaveDef(side, first + 1), new PartnerWaveDef(again, first + 2) { Ropes = Ropes(door + 1) }];
            return new(objective, $"sparrow.panel.{door}") { After = after, DroneGuns = GunsOf(door), Seconds = [18f, 21f, 22f], Call = call, Stopped = stopped[door - 1], Waves = [.. waves.OrderBy(wave => wave.Share)] };
        }

        return new PartnerDef(Sparrow, Freed)
        {
            Name = "SPARROW", HurtFrom = FromCovert, LostWhy = "SPARROW IS DEAD", Health = SparrowHealth, Mends = true, GuardHitChance = 0.16f, FollowMetres = 3.2f, CatchUpMetres = 15f,
            Jobs = [Door(1, DoorOne, Freed, "Cover me."), Door(2, DoorTwo, DoorOne, "Next one. Cover me."), Door(3, DoorThree, DoorTwo, "Last one. Cover me.")],
            End = new PartnerEndDef(Stroud, DoorThree) { Seconds = 20f, Pad = "sparrow.end", Line = "I've been waiting a long time to do that.", CutShort = "Well, that's one way to shut him up." },
        };
    }

    /// <summary>
    /// The scene at the bottom. Two men come in behind you; Stroud comes out of the first booth, whose door has been standing open; and
    /// Sparrow is called in from the north.
    /// </summary>
    private static CaptureDef Held() => new(Well, DoseThree, Freed)
    {
        Box = [-In, -In, 10.4f, In], Stand = new Vector2(3.5f, -3f), Door = FootDoor, DoorShutsAt = 3f, EndSeconds = FreedAt, SkipsTo = LastWordsAt - 0.2f,
        Cast =
        [
            new TakenCast(HoldsOne, new Vector2(5.6f, -1.3f)) { Gun = "krieg" }, new TakenCast(HoldsTwo, new Vector2(4.5f, -5.6f)) { Gun = "krieg", At = 0.4f },
            new TakenCast(Stroud, new Vector2(1.7f, -1.5f)) { At = 2f }, new TakenCast(Sparrow, new Vector2(0.9f, -3.5f)) { At = 26.4f, Gun = "kolt_varga_74" },
        ],
        Opens = [new CaptureDoor(0f, FootDoor), new CaptureDoor(25.8f,new Vector2(-0.75f, -In - 0.15f))],
        Looks = [new CaptureLook(0f, HoldsOne), new CaptureLook(2.4f, Stroud), new CaptureLook(26.6f, Sparrow), new CaptureLook(30.6f, Stroud), new CaptureLook(FirstShotAt - 1.4f, Sparrow), new CaptureLook(FirstShotAt + ThirdShotAfter + 0.1f, Stroud)],
        Lines =
        [
            // Once they have been turned to look at whoever is saying it.
            new TakenLine(1.1f, "That's far enough. Hands.") { Who = HoldsOne },
            new TakenLine(3.4f, "Good evening, Eaglet. We have spoken so often, and never met.") { Who = Stroud },
            new TakenLine(11f, "My name is Stroud.") { Who = Stroud },
            new TakenLine(13.5f, "New York. Beijing. Singapore.") { Who = Stroud },
            new TakenLine(17.5f, "By the end of the week, there will be nobody left to miss them.") { Who = Stroud },
            new TakenLine(23.9f, "Sparrow. Come in, would you?") { Who = Stroud },
            new TakenLine(29.2f,"Put this little bird out of its future misery.") { Who = Stroud },
            new TakenLine(LastWordsAt, "There is no room in the new world for weakness.") { Who = Stroud },
            new TakenLine(FirstShotAt + ThirdShotAfter + 0.8f, "He's hit. Eaglet, with me.") { Who = Sparrow },
        ],
        Shots = [new CaptureShot(FirstShotAt, Sparrow, HoldsOne), new CaptureShot(FirstShotAt + SecondShotAfter, Sparrow, HoldsTwo), new CaptureShot(FirstShotAt + ThirdShotAfter, Sparrow, Stroud) { Kills = false }],
    };

    /// <summary>Stroud, from booth to booth round the back, and nowhere to go from the last.</summary>
    private static FugitiveDef Runs() => new(Stroud)
    {
        HurtAfter = DoorThree,
        Runs =
        [
            new FugitiveRun([new(11.4f, 6.5f), new(14.2f, 6.7f), new(16.2f, 11.6f), new(16.2f, 6.7f)]) { AfterSeconds = FirstShotAt + ThirdShotAfter + 0.4f, Shuts = BlastDoors[0] },
            new FugitiveRun([new(16.2f, 15.8f), new(-6.7f, 16.2f)]) { After = DoorOne, AfterSeconds = 2.2f },
            new FugitiveRun([new(-16.2f, 16f), new(-16.2f, -3f), new(-15f, -6.7f)]) { After = DoorTwo, AfterSeconds = 2.2f },
            new FugitiveRun([new(-14.6f, -6.7f)])
            {
                After = DoorThree, AfterSeconds = 0.5f,
                Lines = [new TakenLine(1.4f, "A curse on you, Sparrow. I should have left you in that cell.") { Who = Stroud }, new TakenLine(7.8f, "I shall not beg. Do what you must. It is too late, anyway.") { Who = Stroud }],
            },
        ],
    };

    /// <summary>The run to the plane, and what is held there.</summary>
    private static RampDef Away() => new(Lock, Finished, WayOut, ImpactClock)
    {
        Way = [new(28f, 0f, -11.6f), new(40f, 0f, -11.4f), new(57f, 0f, PlaneZ), new(RampFoot, 0f, PlaneZ), new(HoldBack, HoldFloor, PlaneZ), new(71.5f, HoldFloor, PlaneZ)],
        RunLines = [new TakenLine(1.6f, "I know how to fly this, so you lay down cover fire.") { Who = Sparrow }],
        Through = [new(HoldFront + 0.8f, HoldFloor, PlaneZ), new(HoldFront + 0.8f, HoldFloor, PlaneZ - 1.4f)], Door = HullDoor, DoorSlides = new Vector3(0f, 0f, DoorHalf * 2f + 0.1f),
        LooksAt = new Vector3(30f, 1.4f, PlaneZ), StandLine = HoldThem, RollLine = Rolling, LeastHealth = 70f,
        Hold = [HoldBack + 0.5f, PlaneZ - HoldHalf + 0.4f, HoldFront - 0.8f, PlaneZ + HoldHalf - 0.4f],
        Waves = [new RampWave(0.8f, FieldWaves), new RampWave(4f, FieldWaves + 1), new RampWave(9f, FieldWaves + 2), new RampWave(15f, FieldWaves + 3)],
        Hull = Hull, BuiltAbove = HullAbove, Stops = HullStops, Quickens = 1.5f, TopSpeed = 40f, LiftSeconds = 15f, ClimbSpeed = 3f, Lands = Vector3.Zero, EndSeconds = 15f,
    };
}
