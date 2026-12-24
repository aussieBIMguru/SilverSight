using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

public static partial class HalcyonRig
{
    /// <summary>
    /// The lamp store, off the south-west corner of the deck: the <c>light</c> bay. A hall with an alarm
    /// beacon and two lamps to break, and three rooms off it side by side: one bright with a pillar to throw a
    /// shadow, one with no lamp at all that is lit only by what spills through its open doorway, and one lit
    /// red and green behind a door. A searchlight on the block wall sweeps the deck outside.
    /// </summary>
    private static void BuildLightBay(LevelBuilder b)
    {
        RoomDef Murky(RoomDef r) => r with { Ambient = new Vector3(0.06f, 0.06f, 0.07f) };

        string hall = b.Box("light.hall", 4.4f, 6.1f, 14f, 8.1f, 0f, 2.8f, Interior, Murky);
        b.Doorway(hall, "deck.4", new Vector2(14.15f, 7.1f), 1.4f, 2.1f, Frame, SlidingDoor);

        // The bright room is split finer than usual (0.5 m), so the block's shadow keeps its shape.
        string bright = b.Box("light.bright", 11f, 8.4f, 14f, 11.9f, 0f, 3f, Interior with { Wall = "metal_panel" },
            r => r with { Ambient = new Vector3(0.14f, 0.14f, 0.15f), LightCell = 0.5f });
        string dark = b.Box("light.dark", 7.7f, 8.4f, 10.7f, 11.9f, 0f, 3f, Interior with { Floor = "concrete_floor" },
            r => r with { Ambient = new Vector3(0.015f, 0.015f, 0.02f), Fog = new FogDef(new Vector3(0.02f, 0.02f, 0.03f), 1.5f, 11f) });
        string coloured = b.Box("light.red", 4.4f, 8.4f, 7.4f, 11.9f, 0f, 3f, Plant,
            r => r with { Ambient = new Vector3(0.03f, 0.03f, 0.03f) });

        b.Doorway(hall, bright, new Vector2(12.5f, 8.25f), 1.2f, 2.1f, Frame);
        b.Doorway(hall, dark, new Vector2(9.2f, 8.25f), 1.2f, 2.1f, Frame);
        b.Doorway(hall, coloured, new Vector2(5.9f, 8.25f), 1.2f, 2.1f, Frame, SlidingDoor);

        // Hall lamp 2 hangs opposite the dark room's doorway, so its light falls through in a wedge.
        b.Lamp("light.hall.1", hall, new Vector3(5.2f, 2.65f, 7.1f), WarmLamp, 6f);
        b.Lamp("light.hall.2", hall, new Vector3(9.2f, 2.65f, 7.1f), CoolLamp * 2f, 8f);
        b.Lamp("light.hall.3", hall, new Vector3(12.7f, 2.65f, 7.1f), WarmLamp, 6f);
        b.Lamp("light.bright.1", bright, new Vector3(13.3f, 2.85f, 11.2f), new Vector3(1f, 1f, 0.94f), 8f);
        b.Lamp("light.red.1", coloured, new Vector3(5f, 2.85f, 9.2f), new Vector3(1f, 0.16f, 0.1f), 5.5f);
        b.Lamp("light.red.2", coloured, new Vector3(6.8f, 2.85f, 11.2f), new Vector3(0.1f, 0.9f, 0.5f), 5.5f);

        // Things to catch the light: a block to throw a shadow, a crate in the spill, a drum between two colours.
        b.Prop("light.pillar", bright, new Vector3(11.8f, 0f, 9.4f), new Vector3(12.8f, 1.8f, 10.4f), "concrete_wall");
        b.Prop("light.crate", dark, new Vector3(8.6f, 0f, 9.9f), new Vector3(9.5f, 0.9f, 10.8f), "crate_wood", 0.9f);
        b.Prop("light.drum", coloured, new Vector3(5.6f, 0f, 10f), new Vector3(6.3f, 1.1f, 10.7f), "drum", 1.1f);

        // An alarm beacon turning under the hall ceiling, and a searchlight high on the block wall.
        b.MovingLight(new MovingLightDef
        {
            Id = "light.beacon",
            Room = hall,
            Position = new Vector3(7.2f, 2.5f, 7.1f),
            Kind = MovingLightKind.Spin,
            Colour = new Vector3(1f, 0.15f, 0.08f),
            Range = 9f,
            ConeDegrees = 70f,
            PitchDegrees = -22f,
            PeriodSeconds = 1.8f,
        });
        b.MovingLight(new MovingLightDef
        {
            Id = "deck.searchlight",
            Room = "deck.1",
            Position = new Vector3(15f, 7.6f, -5f),
            Kind = MovingLightKind.Sweep,

            // Well over 1: it has to show on a deck already bright with daylight, and it strikes at a slant.
            Colour = new Vector3(2.4f, 2.45f, 2.6f),
            Range = 42f,
            ConeDegrees = 24f,
            YawDegrees = -90f,
            PitchDegrees = -30f,
            SweepDegrees = 110f,
            PeriodSeconds = 10f,
        });

        // The mast it stands on, against the block wall.
        b.Prop("deck.mast", "deck.1", new Vector3(14.5f, 0f, -5.3f), new Vector3(15.1f, 7.4f, -4.7f), "hull_rust", 2f);

        // Posed figures, one in each kind of light. They only stand and play a clip until guards arrive (M4).
        b.Figure("light.guard.hall", hall, new Vector3(10.6f, 0f, 7.3f), -90f, "walk", "guard");
        b.Figure("light.guard.bright", bright, new Vector3(13.2f, 0f, 9.4f), 150f, "idle", "guard_bare");
        b.Figure("light.officer.bright", bright, new Vector3(11.6f, 0f, 11.2f), -120f, "surrender", "officer");
        b.Figure("light.guard.dark", dark, new Vector3(9.9f, 0f, 9.3f), -20f, "aim", "guard");
        b.Figure("light.guard.red", coloured, new Vector3(6.6f, 0f, 9.4f), 20f, "kneel", "guard");


        // The second body and the new outfits (R12, LOOKS.md), lined up on the deck beside the officer, so
        // they can be judged against a man in daylight.
        b.Figure("deck.crew.woman", "deck.5", new Vector3(24.7f, 0f, 5.1f), -110f, "idle", "crew_woman");
        b.Figure("deck.dress", "deck.5", new Vector3(25.0f, 0f, 6.0f), -110f, "idle", "evening_dress");
        b.Figure("deck.coat.woman", "deck.5", new Vector3(25.3f, 0f, 6.9f), -110f, "idle", "coat_woman");
        b.Figure("deck.crew", "deck.5", new Vector3(25.6f, 0f, 7.8f), -110f, "idle", "crew");
        b.Figure("deck.officer", "deck.5", new Vector3(24.4f, 0f, 4.2f), -110f, "idle", "officer");

        b.Pad("bay.light", hall, new Vector3(13.2f, 0f, 7.1f), 90f);
    }
}
