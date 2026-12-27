using System.Numerics;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do (ACT2 §2), what is worked to do it, and what is said over the radio.
public static partial class Raid
{
    /// <summary>The lift controller in the control room, where the QuillWorm goes in; and the vault's safe with the plans in it.</summary>
    public const string Controller = "control.worm", Safe = "vault.safe", Plans = "raid.plans";

    /// <summary>The computer on the tenth floor that the copier goes on, and what it gives.</summary>
    public const string CopySpot = "records.copier", Intel = "raid.intel";

    /// <summary>The three racks to be sabotaged on the eleventh.</summary>
    public static readonly string[] Racks = ["server.1", "server.2", "server.3"];

    /// <summary>Where along X each of them stands: worked from the end nearest the door.</summary>
    public static readonly float[] RackXs = [15.8f, 18.4f, 21.6f];

    /// <summary>The four files, a file to a dead end, from the bottom: the dispatcher's office, the cable room, the projection booth, behind the range's targets.</summary>
    public static readonly string[] Files = ["raid.file.1", "raid.file.2", "raid.file.3", "raid.file.4"];

    /// <summary>The hidden evidence: a seating plan with one chair ringed.</summary>
    public const string Seating = "raid.seating";

    /// <summary>Seconds of holding Use to put the QuillWorm in, and to ruin a rack. First guesses.</summary>
    public const float WormSeconds = 5f, RackSeconds = 2.5f;

    /// <summary>Seconds the lift stands at each caged stop: Gavin's "about 30s a floor".</summary>
    public const float StopSeconds = 30f;

    /// <summary>The voices on the radio: Quill, on a channel of their own; and, once that has gone quiet, the handler there has always been.</summary>
    public const string QuillVoice = "quill", HaskVoice = "radio";

    private static void BuildDevices(LevelBuilder b)
    {
        float ten = FloorY(Offices), eleven = FloorY(Operations), twelve = FloorY(VaultFloor);
        b.Device(new DeviceDef
        {
            Id = Controller, Room = Control, Position = new Vector3(14.06f, DeckTwoY + 1.3f, 4f), Kind = DeviceKind.Recorder, UseSeconds = WormSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("INSTALL THE QUILLWORM", "QUILLWORM INSTALLED", "QUILLWORM INSTALLED"),
        });
        for (int i = 0; i < Racks.Length; i++)
        {
            b.Device(new DeviceDef
            {
                Id = Racks[i], Room = Servers, Position = new Vector3(RackXs[i], eleven + 1.2f, 6.64f), Kind = DeviceKind.Recorder, UseSeconds = RackSeconds, Needed = true, Armoured = true,
                Says = new DeviceWords("SABOTAGE THE SERVER", "SABOTAGED", "SERVER SABOTAGED"),
            });
        }

        b.Device(new DeviceDef { Id = CopySpot, Room = Records, Position = new Vector3(2f, ten + 1f, 4.93f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Copier, Holds = Intel, Needed = true });
        b.Device(new DeviceDef
        {
            Id = Safe, Room = Vault, Position = new Vector3(35.4f, twelve + 1.2f, 16.25f), Kind = DeviceKind.Safe, Combination = [27, 8, 33], Holds = Plans, Needed = true, Armoured = true,
        });
        b.Item(Files[0], Dispatch, new Vector3(2.6f, 0.84f, 3.4f), ItemKind.Quest);
        b.Item(Files[1], Cables, new Vector3(1.8f, eleven, 23.2f), ItemKind.Quest);
        b.Item(Files[2], Booth, new Vector3(38f, eleven, 23.2f), ItemKind.Quest);
        b.Item(Files[3], Range, new Vector3(1.2f, twelve, 15f), ItemKind.Quest);
        b.Item(Seating, Ops, new Vector3(19.4f, eleven + 0.96f, 16.7f), ItemKind.Quest);

        // The armoury: what a fight upstairs has used up.
        b.Weapon("armoury.stun", Armoury, new Vector3(8.2f, twelve, 13.8f), "stun_grenade");
        b.Weapon("armoury.krieg", Armoury, new Vector3(8.2f, twelve, 15f), "krieg");
        b.Item("armoury.vest", Armoury, new Vector3(8.2f, twelve, 16.2f), ItemKind.Armour);

        // Either side of the lift, where nothing can be picked up from inside the cage.
        b.Weapon("control.krieg", Control, new Vector3(23.4f, DeckTwoY, 6.6f), "krieg");
        b.Weapon("hall.krieg", LiftHall, new Vector3(18f, ten, 6.4f), "krieg");
        b.Item("hall.vest", LiftHall, new Vector3(16.6f, ten, 4.4f), ItemKind.Armour);
        b.Item("control.vest", Control, new Vector3(24.6f, DeckTwoY, 6.6f), ItemKind.Armour);
        b.Item("side.vest", TenEast, new Vector3(27.2f, ten, 1.4f), ItemKind.Armour);
        b.Item("ante.vest", Room(Operations, "ante"), new Vector3(33.4f, eleven, 3f), ItemKind.Armour);
    }

    private static LiftDef TheLift() => new(Controller,
    [
        new LiftStop(Cars[0], LiftDoor, CarHeights[0]),
        new LiftStop(Cars[1], LiftDoor, CarHeights[1])
        {
            HoldSeconds = StopSeconds, Rally = "rally.1", Gate = "gate.1", OpenMessage = "THE DOORS ARE BEING FORCED",
            WarningRadio = "Somebody's fighting me for it. The doors are going to open. Get down!",
            LeavingRadio = "I have it back. Stay where you are. Doors closing.",
            Waves = [new LiftWave(0f, StopOneThere, CaughtOut: true), new LiftWave(3f, StopOneWarned, OnlyIfWarned: true), new LiftWave(8f, StopOneFirst), new LiftWave(17f, StopOneSecond)],
        },
        new LiftStop(Cars[2], LiftDoor, CarHeights[2])
        {
            HoldSeconds = StopSeconds, Rally = "rally.2", Gate = "gate.2", OpenMessage = "THE DOORS ARE BEING FORCED",
            WarningRadio = "They're in again, and they're good. Same trick. Get down!",
            LeavingRadio = "Got them out. Hold on.",
            Waves = [new LiftWave(0f, StopTwoThere, CaughtOut: true), new LiftWave(3f, StopTwoWarned, OnlyIfWarned: true), new LiftWave(6f, StopTwoFirst), new LiftWave(15f, StopTwoSecond)],
        },
        new LiftStop(Cars[3], LiftDoor, CarHeights[3]) { WarningRadio = "Ten. As far as I can take you. Out you get." },
    ]);

    /// <summary>What a man below says into his radio, in turn.</summary>
    public static readonly string[] CallLines = ["Control, dock level. There's somebody down here!", "Upstairs, listen. We have an intruder!", "Get me the duty officer. Now!"];

    // Quill until they are found; then Hask, once, at the top.
    private static readonly RadioCueDef[] Cues =
    [
        new("It's Quill. No, I shan't say where. The ramp is at the far end of the dock.") { Rooms = [Yard], NotBefore = 2.5f },
        new("Two decks down. They carry torches. Do let them walk by.") { Rooms = ["ramp1"] },
        new("That's the room. My worm goes in the lever frame on the far wall.") { Rooms = [Control] },
        new("Anyone who sees you will call upstairs. Stop them first.") { Rooms = [Dock], Seen = true },
        new("East stair. Cross the office, and mind the glass.") { Rooms = [LiftHall] },
        new("They've traced me. There's a van in the lane. Do give Pemberton my") { Rooms = [Ante], LosesRadio = true },
        new("The radio has gone dead") { Rooms = [Board], Seen = true, LosesRadio = true },
        new("Tonight? They might have had the manners to give us a week.") { Rooms = [RoofMain], Voice = HaskVoice },
    ];

    private static MissionDef Mission()
    {
        float eleven = FloorY(Operations), thirteen = FloorY(Directors), roof = FloorY(Roof);
        return new MissionDef("Raid")
        {
            Place = Company,
            When = "0140 hours",
            Agent = "EAGLET",
            SignedBy = "E. Hask",
            SignedAs = "Chief",
            RadioVoice = QuillVoice,
            Briefing =
            [
                "They sell insurance at that address, and nobody has ever claimed. It is where the Meridian does its planning. I want whatever is in the vault on the twelfth floor.",
                "Go in by the loading dock. The lifts are worked from the bottom. Somebody who had better not be named has made you something for that, and will be on the radio.",
                "Nobody can fetch you from the street afterwards. You will be leaving by the roof.",
            ],
            Notes =
            [
                new DossierNote("quill", "No address, I'm afraid. The QuillWorm goes in their lift controls and does as I tell it. Also one smoke, one stun, and a rucksack. Do not open the rucksack indoors. Pemberton did."),
                new DossierNote("marsh", "If the men downstairs get to a radio the men upstairs will be waiting for you. They are three seconds from the button at any time. O."),
            ],
            Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("krieg"), new LoadoutItem("smoke_bomb", 1), new LoadoutItem("stun_grenade", 1)],
            Kit = [ItemKind.Copier],
            TargetSeconds = 720f,
            BadgesNotOffered = [BadgeKind.NeverSeen, BadgeKind.NoKills],
            Lift = TheLift(),
            Call = new CallDef(BelowRooms) { Lines = CallLines },
            Beams = new BeamsDef(BeamIds, [VaultLobby], Vault)
            {
                OffRadio = "Beams. One moment. There, they're off. Walk, don't run.",
                AgainRadio = "Off again. Go now.",
                WarnRadio = "I can't hold them. Three seconds!",
                LostRadio = "I've lost the beams for good. Over, under, and wait your turn.",
            },
            Jump = new JumpDef([Air, Avenue], CanopyPrefix, CanopyAt),
            FullMusicFrom = "plans",
            RadioTakesTurns = true,
            AlarmSeconds = 45f,
            PartiesPressFrom = PlansParty,
            Parties =
            [
                new PartyDef(PlansParty) { After = "plans", AfterSeconds = 6f, Call = "MORE OF THEM, UP THE WEST STAIR" },
                new PartyDef(RoofParty) { Box = [30f, 0f, Width, Depth], Heights = [roof - 0.5f, roof + 1.5f], Call = "THEY HAVE FOLLOWED YOU UP" },
            ],
            Breaches =
            [
                new BreachDef(WindowParty, [.. Enumerable.Range(1, BoardWindows.Length).Select(i => new BreachWay($"pane.board.{i}", $"land.board.{i}"))])
                {
                    Box = [10.3f, 12.3f, 30f, Depth], Heights = [thirteen - 0.5f, thirteen + 1.5f], Patient = true,
                },
            ],
            Unlocks =
            [
                new UnlockDef("plans", VaultStairDoor, FloorY(VaultFloor)) { Message = "THE EAST STAIR IS OPEN" },
                new UnlockDef("plans", StageGate, roof) { WhenOnlyLeavingIsLeft = true, Opens = true },
            ],
            Cues = Cues,
            Objectives =
            [
                new ObjectiveDef("lifts", ObjectiveKind.Use, "Install the QuillWorm in lift control") { Targets = [Controller], Radio = "It's in. The lifts are mine. That one beside you is yours." },
                new ObjectiveDef("undetected", ObjectiveKind.Avoid, "Reach lift control undetected") { Rule = AvoidRule.CalledIn, Until = "lifts", From = FromCovert },
                new ObjectiveDef("intel", ObjectiveKind.Collect, "Copy the intelligence on the tenth floor") { Targets = [Intel], From = FromSecret, Radio = "That will keep me busy. Thank you." },
                new ObjectiveDef("servers", ObjectiveKind.Use, "Sabotage the three servers") { Targets = Racks, From = FromSecret, Radio = "Three gone. How very quiet it is." },
                new ObjectiveDef("files", ObjectiveKind.Collect, "Find their four files") { Targets = Files, From = FromCovert },
                new ObjectiveDef("plans", ObjectiveKind.Collect, "Take their plans from the vault") { Targets = [Plans], Radio = "Eaglet, these are for tonight. The roof. I'll see to the east stair." },
                new ObjectiveDef("out", ObjectiveKind.Escape, "Jump from the roof") { Targets = [Air, Avenue] },
            ],
        };
    }
}
