using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

public static partial class HalcyonRig
{
    /// <summary>
    /// The drill hall, west of the corridor: the <c>move</c> bay. A hall with boxes to step and jump on, and
    /// along its north side a ramp, a flight of steps and a ladder up to a gantry, a crawl-through vent and a
    /// zigzag passage of tight corners behind a lift door.
    /// </summary>
    private static void BuildDrillHall(LevelBuilder b)
    {
        const float top = 4.5f;
        string hall = b.Box("move.hall", -14.3f, -1.7f, -0.3f, 5.3f, 0f, top, Plant);
        b.Doorway("corridor", hall, new Vector2(-0.15f, -1f), 1.4f, 2.1f, Frame, SlidingDoor);

        // Ramp: 1.5 m up over 5 m, going north.
        string ramp = b.Box("move.ramp", -14.3f, -6.7f, -12.3f, -1.7f, 0f, top, Plant,
            r => r with { FloorAnchor = new Vector2(-14.3f, -1.7f), FloorGradient = new Vector2(0f, -0.3f) });
        string gantry = b.Box("move.gantry", -14.3f, -8.3f, -6.3f, -6.7f, 1.5f, top, Plant);
        b.Link(hall, ramp);
        b.Link(ramp, gantry);

        // Steps: six risers of 0.25 m, then a landing level with the gantry.
        IReadOnlyList<string> steps = b.Steps(
            "move.steps", new Vector2(-12f, -1.7f), -Vector2.UnitY, Vector2.UnitX, width: 2f, count: 6, tread: 0.3f,
            baseY: 0f, rise: 0.25f, ceilingY: top, Plant);
        string landing = b.Box("move.landing", -12f, -6.7f, -10f, -3.5f, 1.5f, top, Plant);
        b.Link(hall, steps[0]);
        b.Link(steps[^1], landing);
        b.Link(landing, gantry);

        // Ladder: a narrow shaft off the hall, with the rungs on its far wall under the gantry's edge.
        string shaft = b.Box("move.shaft", -9.7f, -6.7f, -8.5f, -1.7f, 0f, top, Plant);
        b.Link(hall, shaft);
        b.Link(shaft, gantry);
        b.Ladder("move.ladder", shaft, new Vector2(-9.5f, -6.7f), new Vector2(-8.7f, -6.7f), 0f, 1.5f, "ladder");

        // Tight corners: a 0.9 m wide passage that turns four times, closed at the far end by a lift door.
        const float low = 2.4f;
        string zig1 = b.Box("move.zig.1", -7.9f, -5f, -7f, -1.7f, 0f, low, Plant);
        string zig2 = b.Box("move.zig.2", -7.9f, -5.9f, -4.5f, -5f, 0f, low, Plant);
        string zig3 = b.Box("move.zig.3", -5.4f, -5f, -4.5f, -3.2f, 0f, low, Plant);
        string zig4 = b.Box("move.zig.4", -5.4f, -3.2f, -2f, -2.3f, 0f, low, Plant);
        string zig5 = b.Box("move.zig.5", -2.9f, -2.3f, -2f, -1.7f, 0f, low, Plant);
        b.Link(hall, zig1);
        b.Link(zig1, zig2);
        b.Link(zig2, zig3);
        b.Link(zig3, zig4);
        b.Link(zig4, zig5);
        b.Link(zig5, hall, LiftDoor);

        // A vent between the shaft and the passage: 1.1 m high, so it needs a crouch.
        string vent = b.Box("move.vent", -8.5f, -4f, -7.9f, -3.2f, 0f, 1.1f, Plant);
        b.Link(shaft, vent);
        b.Link(vent, zig1);

        // Boxes along the south wall: one to step on, one to jump on, one too high from the floor but a step
        // up from its neighbour, and two with a gap to jump between.
        b.Prop("move.box.step", hall, new Vector3(-13.5f, 0f, 3.8f), new Vector3(-12.3f, 0.3f, 5f), "crate_wood", 1.2f);
        b.Prop("move.box.jump", hall, new Vector3(-12.3f, 0f, 3.8f), new Vector3(-11.1f, 0.6f, 5f), "crate_wood", 1.2f);
        b.Prop("move.box.high", hall, new Vector3(-11.1f, 0f, 3.8f), new Vector3(-9.9f, 1f, 5f), "crate_wood", 1.2f);
        b.Prop("move.gap.near", hall, new Vector3(-8.4f, 0f, 3.8f), new Vector3(-7.2f, 0.6f, 5f), "crate_wood", 1.2f);
        b.Prop("move.gap.far", hall, new Vector3(-6.2f, 0f, 3.8f), new Vector3(-5f, 0.6f, 5f), "crate_wood", 1.2f);

        b.Lamp("move.hall.1", hall, new Vector3(-11f, 4.3f, 1.8f), CoolLamp, 9f);
        b.Lamp("move.hall.2", hall, new Vector3(-7.2f, 4.3f, 1.8f), CoolLamp, 9f);
        b.Lamp("move.hall.3", hall, new Vector3(-3.4f, 4.3f, 1.8f), CoolLamp, 9f);
        b.Lamp("move.gantry.1", gantry, new Vector3(-10.3f, 4.3f, -7.5f), WarmLamp, 8f);
        b.Lamp("move.ramp.1", ramp, new Vector3(-13.3f, 4.3f, -4.2f), CoolLamp, 7f);
        b.Lamp("move.shaft.1", shaft, new Vector3(-9.1f, 4.3f, -4.2f), CoolLamp, 7f);
        b.Lamp("move.zig.a", zig2, new Vector3(-6.2f, 2.25f, -5.45f), WarmLamp, 5f);
        b.Lamp("move.zig.b", zig4, new Vector3(-3.7f, 2.25f, -2.75f), WarmLamp, 5f);

        b.Pad("bay.move", hall, new Vector3(-2.2f, 0f, 2.6f), 78f);
    }

    /// <summary>
    /// The main deck, east of the block: the <c>deck</c> bay. Open sky, split into sectors about 8 m across
    /// (D-51), with a raised helipad reached by a ramp, rails round the outside and cargo to climb on.
    /// </summary>
    private static void BuildDeck(LevelBuilder b)
    {
        const float wallTop = 3.6f;
        const float padY = 1.2f;
        const int north = LevelBuilder.North, east = LevelBuilder.East, south = LevelBuilder.South;

        RoomDef Sky(RoomDef r, params int[] rails) => r with
        {
            OpenSky = true,
            RailEdges = rails,
            Ambient = new Vector3(0.7f, 0.73f, 0.76f),
            Fog = new FogDef(new Vector3(0.62f, 0.66f, 0.7f), 14f, 75f),
            LightCell = 2f,
        };

        string d1 = b.Box("deck.1", 14.3f, -10f, 22.3f, 0f, 0f, wallTop, Outdoors, r => Sky(r, north));
        string d2 = b.Box("deck.2", 22.3f, -10f, 30.3f, 0f, 0f, wallTop, Outdoors, r => Sky(r, north));
        string d4 = b.Box("deck.4", 14.3f, 0f, 22.3f, 10f, 0f, wallTop, Outdoors, r => Sky(r, south));
        string d5 = b.Box("deck.5", 22.3f, 0f, 30.3f, 10f, 0f, wallTop, Outdoors, r => Sky(r, south));
        string d6 = b.Box("deck.6", 30.3f, 0f, 38.3f, 10f, 0f, wallTop, Outdoors, r => Sky(r, south, east));

        // The helipad: three pieces round the ramp that climbs to it.
        string ramp = b.Box("deck.ramp", 30.3f, -6f, 33.3f, -3f, 0f, padY + wallTop, Outdoors,
            r => Sky(r) with { FloorAnchor = new Vector2(30.3f, -6f), FloorGradient = new Vector2(padY / 3f, 0f) });
        string padA = b.Box("deck.pad.a", 33.3f, -10f, 38.3f, 0f, padY, padY + wallTop, Outdoors, r => Sky(r, north, east));
        string padB = b.Box("deck.pad.b", 30.3f, -10f, 33.3f, -6f, padY, padY + wallTop, Outdoors, r => Sky(r, north));
        string padC = b.Box("deck.pad.c", 30.3f, -3f, 33.3f, 0f, padY, padY + wallTop, Outdoors, r => Sky(r));

        b.Doorway("corridor", d1, new Vector2(14.15f, -1f), 1.4f, 2.1f, Frame, SlidingDoor with { Texture = "door_blast", OpenSeconds = 1.1f });
        b.Link(d1, d2);
        b.Link(d1, d4);
        b.Link(d2, d5);
        b.Link(d4, d5);
        b.Link(d5, d6);
        b.Link(d2, ramp);
        b.Link(d2, padB);
        b.Link(d2, padC);
        b.Link(ramp, padA);
        b.Link(ramp, padB);
        b.Link(ramp, padC);
        b.Link(padA, padB);
        b.Link(padA, padC);
        b.Link(padC, d6);
        b.Link(padA, d6);

        // Cargo: a container to walk round, and crates that make a climb up onto it.
        b.Prop("deck.container", d4, new Vector3(16.5f, 0f, 4f), new Vector3(19f, 2.4f, 9f), "hull_rust", 2.5f);
        b.Prop("deck.crate.1", d4, new Vector3(19f, 0f, 7.6f), new Vector3(20.2f, 0.6f, 8.8f), "crate_wood", 1.2f);
        b.Prop("deck.crate.2", d4, new Vector3(19f, 0f, 6.4f), new Vector3(20.2f, 1.2f, 7.6f), "crate_wood", 1.2f);
        b.Prop("deck.crate.3", d4, new Vector3(19f, 0f, 5.2f), new Vector3(20.2f, 1.8f, 6.4f), "crate_wood", 1.2f);
        b.Prop("deck.pipes", d2, new Vector3(23f, 0f, -9.6f), new Vector3(29.4f, 0.8f, -9f), "pipes", 0.8f);
        b.Prop("deck.drum.1", d5, new Vector3(27f, 0f, 6f), new Vector3(27.8f, 1.1f, 6.8f), "drum", 1.1f);
        b.Prop("deck.drum.2", d5, new Vector3(27.9f, 0f, 6.3f), new Vector3(28.7f, 1.1f, 7.1f), "drum", 1.1f);

        // A mesh screen beside the drums, and warning paint where the ramp meets the pad.
        b.Prop("deck.screen", d5, new Vector3(26f, 0f, 5.4f), new Vector3(29.2f, 2f, 5.44f), "grating", 1f);
        b.Prop("deck.ramp.paint", padA, new Vector3(33.3f, padY, -6f), new Vector3(33.8f, padY + 0.02f, -3f), "hazard_stripes", 0.5f);

        b.Pad("bay.deck", d4, new Vector3(15.6f, 0f, 2.2f), -68f);
    }
}
