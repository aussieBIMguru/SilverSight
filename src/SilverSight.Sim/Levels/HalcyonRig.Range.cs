using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

public static partial class HalcyonRig
{
    /// <summary>
    /// The firing range, south of the lamp store: the <c>range</c> and <c>hud</c> bays in one long hall.
    /// You shoot west from a firing line at the east end. Boards and guards stand at 3, 8, 15 and 30 m;
    /// panels of each kind of surface hang by the line to take bullet marks; and on the wall behind the line
    /// are four buttons that hurt, heal, give armour and give ammunition.
    /// </summary>
    private static void BuildRange(LevelBuilder b)
    {
        // The firing line is at x = 20; distances are measured west from it.
        const float line = 20f, north = 12.2f, south = 19.2f, lane = 15.7f;

        string range = b.Box("range", -12f, north, 22f, south, 0f, 3.6f, Interior with { Floor = "concrete_floor" },
            r => r with { Ambient = new Vector3(0.16f, 0.16f, 0.17f), LightCell = 1.5f });
        b.Doorway("light.bright", range, new Vector2(13.4f, 12.05f), 1f, 2.1f, Frame, SlidingDoor);

        for (float x = -9f; x <= 21f; x += 6f)
        {
            b.Lamp($"range.lamp.{x:0}", range, new Vector3(x, 3.45f, lane), CoolLamp, 8.5f);
        }

        // A low bench marks the line.
        b.Prop("range.bench", range, new Vector3(line - 0.5f, 0f, 13.4f), new Vector3(line - 0.1f, 0.9f, 18f), "crate_metal", 0.9f);

        // Boards on the south side of the lane and guards on the north, at each distance.
        string[] clips = ["idle", "aim", "idle", "kneel"];
        float[] distances = [3f, 8f, 15f, 30f];
        for (int i = 0; i < distances.Length; i++)
        {
            float x = line - distances[i];
            b.Prop($"range.board.{distances[i]:0}", range, new Vector3(x - 0.03f, 0.6f, 16.6f), new Vector3(x + 0.03f, 1.8f, 17.8f), "target_board", 1.2f);
            b.Figure($"range.guard.{distances[i]:0}", range, new Vector3(x, 0f, 14.4f), -90f, clips[i], i % 2 == 0 ? "guard" : "officer");
        }

        // One panel of each surface on the north wall by the line, for bullet marks.
        string[] surfaces = ["concrete_wall", "hull_plate", "crate_wood", "glass"];
        for (int i = 0; i < surfaces.Length; i++)
        {
            float x = line - 1f - i * 1.4f;
            b.Prop($"range.panel.{surfaces[i]}", range, new Vector3(x - 0.6f, 0.8f, north), new Vector3(x + 0.6f, 2f, north + 0.04f), surfaces[i], 1.2f);
        }

        // The hud bay: four buttons on the east wall, behind the line.
        b.Button("range.button.hurt", range, new Vector3(21.97f, 1.3f, 14.2f), ButtonAction.Hurt, "button_hurt");
        b.Button("range.button.heal", range, new Vector3(21.97f, 1.3f, 15.2f), ButtonAction.Heal, "button_heal");
        b.Button("range.button.armour", range, new Vector3(21.97f, 1.3f, 16.2f), ButtonAction.Armour, "button_armour");
        b.Button("range.button.ammo", range, new Vector3(21.97f, 1.3f, 17.2f), ButtonAction.Ammo, "button_ammo");

        b.Pad("bay.range", range, new Vector3(line + 0.6f, 0f, lane), 90f);
        b.Pad("bay.hud", range, new Vector3(line + 0.6f, 0f, lane), -90f);

        // Two more starts for pictures: square on to the surface panels, and face to face with the 3 m guard.
        b.Pad("bay.marks", range, new Vector3(line - 1.7f, 0f, north + 1.5f), 0f);
        b.Pad("bay.target", range, new Vector3(line - 1.2f, 0f, 14.4f), 90f);
    }
}
