using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The test bay for FACTORY's conveyors (R67): one long belt with a bar to duck, a press to wait for and an arm to slip past, another that
/// brings the player back, and one worker at an alarm button to see who jammed it. The press and the arm come low enough to meet a body
/// that is sent along the belt; the bar doesn't.
/// </summary>
/// <remarks>X runs east, Z south. The long belt runs east along the north side, and the way back west along the south.</remarks>
public static class BeltsBay
{
    /// <summary>The bay name that asks for it, and the pad it starts at.</summary>
    public const string Bay = "belts", StartPad = "bay.belts";

    /// <summary>The two belts, by the ids of the boxes they are the tops of.</summary>
    public const string Out = "belt.out", Back = "belt.back";

    /// <summary>How high a belt's top is and how fast it goes, in metres and metres a second. First guesses.</summary>
    public const float TopY = 0.4f, Speed = 1.4f;

    private const float From = 2f, To = 26f, Wide = 1.3f, OutZ = 2f, BackZ = 7f;

    /// <summary>Builds the bay. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new("belts-bay");
        string hall = b.Box("hall", 0f, 0f, 28f, 10f, 0f, 4f, new RoomLook("wall_office", "floor_tiles", "ceiling_panels"), room => room with { Ambient = new Vector3(0.45f) });
        for (int i = 0; i < 4; i++)
        {
            b.Lamp($"lamp.{i}", hall, new Vector3(3.5f + i * 7f, 3.95f, 5f), new Vector3(0.95f, 0.97f, 1f), 9f);
        }

        b.Belt(Out, hall, new Vector3(From, 0f, OutZ), new Vector3(To, TopY, OutZ + Wide), "gun_black");
        b.Belt(Back, hall, new Vector3(From, 0f, BackZ), new Vector3(To, TopY, BackZ + Wide), "gun_black");
        foreach ((string belt, float z) in new[] { (Out, OutZ), (Back, BackZ) })
        {
            for (int i = 0; i < 6; i++)
            {
                float x = From + 1f + i * 4f;
                b.Ghost($"{belt}.load.{i}", hall, new Vector3(x, TopY, z + 0.3f), new Vector3(x + 0.7f, TopY + 0.12f, z + Wide - 0.3f), "gun_steel", 0.7f);
            }
        }

        BeltMachineDef bar = new("machine.bar", new Vector3(8f, TopY + 1.1f, OutZ), new Vector3(8.15f, TopY + 1.3f, OutZ + Wide));
        BeltMachineDef press = new("machine.press", new Vector3(13f, TopY + 0.1f, OutZ), new Vector3(14f, TopY + 1f, OutZ + Wide)) { Travel = new Vector3(0f, 2f, 0f), PeriodSeconds = 4f, ClearShare = 0.55f };
        BeltMachineDef arm = new("machine.arm", new Vector3(19f, TopY + 0.13f, OutZ), new Vector3(19.3f, TopY + 0.8f, OutZ + Wide)) { Travel = new Vector3(0f, 0f, -1.6f), PeriodSeconds = 3.4f, ClearShare = 0.5f };
        foreach (BeltMachineDef machine in new[] { bar, press, arm })
        {
            b.Ghost(machine.Props, hall, machine.Min, machine.Max, "hazard_stripes", 0.6f);
        }

        b.Button("alarm", hall, new Vector3(27.97f, 1.3f, 5f), ButtonAction.Alarm, "button_hurt");
        b.Guard("worker", hall, new Vector3(25f, 0f, 5.4f), -90f, new GuardDef { Unarmed = true, RunsForAlarmAfter = 2f });
        b.Pad(StartPad, hall, new Vector3(1f, 0f, 5f), -90f);
        b.Mission = new MissionDef("BELTS")
        {
            Loadout = [new LoadoutItem("lullaby")],
            Favours = new FavoursDef(Favour.Line, Favour.DeadAlarms, Favour.Lights) { Counts = [12, 12, 12], From = "eagle" },
        };
        problems = b.Problems;
        return b.Build() with { Belts = new BeltsDef([new BeltDef(Out, new Vector2(Speed, 0f)), new BeltDef(Back, new Vector2(-Speed, 0f))], [bar, press, arm]) };
    }
}
