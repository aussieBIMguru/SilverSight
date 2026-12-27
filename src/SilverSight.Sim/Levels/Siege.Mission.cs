using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// What there is to do (ACT2 §2, §7).
public static partial class Siege
{
    /// <summary>The book lift's brake, a hand wheel in the cage: letting it off frees the hatch on the top tier.</summary>
    public const string Brake = "cage.brake";

    /// <summary>Seconds of holding Use to let the lift's brake off. A first guess.</summary>
    public const float BrakeSeconds = 2.5f;

    private static void BuildMission(LevelBuilder b)
    {
        b.Prop("cage.brake.stand", Cage, new Vector3(13f, StacksY, 6.9f), new Vector3(13.5f, StacksY + 1f, 7.3f), "crane_steel", 1f);
        b.Device(new DeviceDef
        {
            Id = Brake, Room = Cage, Position = new Vector3(13.25f, StacksY + 1.1f, 7.32f), Kind = DeviceKind.Recorder, UseSeconds = BrakeSeconds, Needed = true, Armoured = true,
            Says = new DeviceWords("LET OFF THE LIFT'S BRAKE", "BRAKE OFF", "THE BOOK LIFT'S HATCH IS FREE, ON THE TOP TIER"),
        });

        b.Mission = new MissionDef("Siege")
        {
            Loadout =
            [
                new LoadoutItem("krieg"), new LoadoutItem("crimson8") { FormLocked = true }, new LoadoutItem("grenade", 1), new LoadoutItem("trip_bomb", 3),
            ],
            Unlocks = [new UnlockDef("brake", LiftHatch, TopTierY)],
            Objectives =
            [
                new ObjectiveDef("brake", ObjectiveKind.Use, "Let off the book lift's brake in the cage") { Targets = [Brake] },
                new ObjectiveDef("out", ObjectiveKind.Escape, "Leave by the front door") { Targets = [Street] },
            ],
        };
    }
}
