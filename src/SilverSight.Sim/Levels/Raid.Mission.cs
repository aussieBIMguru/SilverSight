using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What there is to do (ACT2 §2) and what is worked to do it.
public static partial class Raid
{
    /// <summary>The lift controller in the control room, where the QuillWorm goes in; and the vault's safe with the plans in it.</summary>
    public const string Controller = "control.worm", Safe = "vault.safe", Plans = "raid.plans";

    /// <summary>Seconds of holding Use to put the QuillWorm in. A first guess.</summary>
    public const float WormSeconds = 5f;

    /// <summary>Seconds the lift stands at each caged stop: Gavin's "about 30s a floor".</summary>
    public const float StopSeconds = 30f;

    private static void BuildDevices(LevelBuilder b)
    {
        b.Device(new DeviceDef
        {
            Id = Controller, Room = Control, Position = new Vector3(14.06f, DeckTwoY + 1.3f, 4f), Kind = DeviceKind.Recorder, UseSeconds = WormSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("INSTALL THE QUILLWORM", "QUILLWORM INSTALLED", "THE LIFTS ARE ANSWERING TO SOMEBODY ELSE"),
        });
        b.Device(new DeviceDef
        {
            Id = Safe, Room = Vault, Position = new Vector3(FX1 - 0.06f, FloorY(VaultFloor) + 1.2f, 16.25f), Kind = DeviceKind.Safe, Combination = [27, 8, 33], Holds = Plans, Needed = true, Armoured = true,
        });
    }

    private static LiftDef TheLift() => new(Controller,
    [
        new LiftStop(Cars[0], LiftDoor, CarHeights[0]),
        new LiftStop(Cars[1], LiftDoor, CarHeights[1]) { HoldSeconds = StopSeconds, Rally = "rally.1" },
        new LiftStop(Cars[2], LiftDoor, CarHeights[2]) { HoldSeconds = StopSeconds, Rally = "rally.2" },
        new LiftStop(Cars[3], LiftDoor, CarHeights[3]),
    ]);

    private static MissionDef Mission() => new("Raid")
    {
        Place = Company,
        When = "0140 hours",
        Agent = "EAGLET",
        SignedBy = "E. Hask",
        SignedAs = "Chief",
        Lift = TheLift(),
        Unlocks =
        [
            new UnlockDef("plans", VaultStairDoor, FloorY(VaultFloor)),
            new UnlockDef("plans", StageGate, FloorY(Roof)),
        ],
        Objectives =
        [
            new ObjectiveDef("lifts", ObjectiveKind.Use, "Take over the lifts") { Targets = [Controller] },
            new ObjectiveDef("plans", ObjectiveKind.Collect, "Take their plans from the vault") { Targets = [Plans] },
            new ObjectiveDef("out", ObjectiveKind.Escape, "Leave by the roof") { Targets = [Air] },
        ],
    };
}
