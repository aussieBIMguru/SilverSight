using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The plane: a large four-engined thing with its wing on top and its tail held up out of the way of the ramp. It is built
// thirty metres over the field and drawn on it (BoardingDef.BuiltAbove), facing south, and all of it is one or the other of
// two names: the ramp, which swings, and the rest. The hold is a real inside, as the last thing seen is the view out of it.
public static partial class Airport
{
    /// <summary>What the ids of the plane's props start with, and of its ramp's.</summary>
    public const string PlaneProps = "plane.", RampProps = "ramp.";

    /// <summary>The middle of the plane across the runway, where its ramp is hinged, and how high its hold's floor is over the ground.</summary>
    public const float PlaneX = 227f, HingeZ = 118f, HoldHigh = 1.7f;

    /// <summary>How long the ramp is, in metres: long enough to touch the ground at <see cref="RampDegrees"/>.</summary>
    private const float RampLong = 5.8f, RampDegrees = 17f;

    /// <summary>Half the hold's width inside, and its height.</summary>
    private const float HoldHalf = 1.9f, HoldTall = 2.9f, HoldLong = 17f;

    private static BoardingDef Boarding() => new([Apron, Runway], PlaneProps, RampProps, new Vector3(PlaneX, FieldY, HingeZ - 5.55f), new Vector3(PlaneX, FieldY + HoldHigh, HingeZ))
    {
        RampDegrees = RampDegrees, NotYet = "NOT YET: TAG THEIR THREE BAGS IN BAGGAGE",
    };

    private static void BuildPlane(LevelBuilder b)
    {
        float above = new BoardingDef([], string.Empty, string.Empty, default, default).BuiltAbove, y = FieldY + above + HoldHigh;
        int count = 0;

        // From the hinge: metres to the right and left of the middle, up from the hold's floor, and south.
        void Part(float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 2f) =>
            b.Staged($"{PlaneProps}{++count}", Runway, new Vector3(PlaneX + x0, y + y0, HingeZ + z0), new Vector3(PlaneX + x1, y + y1, HingeZ + z1), texture, metres);
        void Both(float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 2f)
        {
            Part(x0, x1, y0, y1, z0, z1, texture, metres);
            Part(-x1, -x0, y0, y1, z0, z1, texture, metres);
        }

        const string skin = "plane_skin", trim = "metal_panel";
        const float wall = 0.18f, outer = HoldHalf + wall;

        // The hold: floor, two ribbed sides, a roof, a bulkhead with the way forward shut, and what is in it already.
        Part(-HoldHalf, HoldHalf, -0.12f, 0f, 0f, HoldLong, "hold_floor");
        Both(HoldHalf, outer, -0.2f, HoldTall, 0f, HoldLong, "hold_ribs", 2.9f);
        Part(-HoldHalf, HoldHalf, HoldTall, HoldTall + wall, 0f, HoldLong, "hold_ribs", 2.9f);
        Part(-HoldHalf, HoldHalf, 0f, HoldTall, HoldLong, HoldLong + 0.1f, "hull_plate");
        Part(-0.5f, 0.5f, 0f, 2f, HoldLong - 0.04f, HoldLong, "hatch_steel", 2f);
        Both(0.9f, 1.8f, 0f, 1.1f, 7.6f, 10.4f, "cargo_case", 1.4f);
        Part(-1.7f, -0.6f, 1.1f, 1.9f, 8f, 9.6f, "crate_stencil", 1.1f);
        Both(1.5f, 1.88f, 0.42f, 0.5f, 0.8f, 6.4f, "cloth_red", 0.8f);
        for (int i = 0; i < 4; i++)
        {
            Part(-0.35f, 0.35f, HoldTall - 0.06f, HoldTall, 1.4f + i * 4f, 1.7f + i * 4f, i == 0 ? "lamp_red_glow" : "lamp_white_glow", 0.7f);
        }

        // The body round it, forward to the nose, and the belly under it.
        Both(outer, outer + 0.35f, 0.2f, 2.5f, -0.6f, 30f, skin, 5f);
        Both(outer - 0.02f, outer + 0.1f, -0.5f, 3f, 0f, 30f, skin, 5f);
        Part(-outer, outer, HoldTall + wall, HoldTall + 0.75f, -0.6f, 30f, skin, 5f);
        Part(-outer - 0.1f, outer + 0.1f, -0.75f, -0.12f, 0f, 30f, skin, 5f);
        Part(-outer, outer, -0.5f, 3.2f, 30f, 33.4f, skin, 5f);
        Part(-1.5f, 1.5f, -0.3f, 2.4f, 33.4f, 35.4f, skin, 5f);
        Part(-0.9f, 0.9f, 0f, 1.6f, 35.4f, 36.6f, trim);
        Part(-1.7f, 1.7f, 2f, 3f, 33.35f, 33.55f, "window_lit", 1.2f);

        // Its tail: a boom rising behind the wing over the open hold, a fin, and a level tail across it.
        Part(-1.5f, 1.5f, HoldTall + 0.75f, HoldTall + 2f, -7f, 5f, skin, 5f);
        Part(-1.1f, 1.1f, HoldTall + 1.3f, HoldTall + 2.5f, -12f, -7f, skin, 5f);
        Part(-0.28f, 0.28f, HoldTall + 2f, HoldTall + 9.4f, -12f, -6.4f, skin, 5f);
        Part(-0.24f, 0.24f, HoldTall + 5f, HoldTall + 7.6f, -12.05f, -8f, "symbol_meridian", 2.6f);
        Both(0f, 7.4f, HoldTall + 2.3f, HoldTall + 2.6f, -12.4f, -9.2f, skin, 5f);

        // The wing, on top, with two engines a side, and the fairings the wheels come out of.
        Part(-20f, 20f, HoldTall + 0.7f, HoldTall + 1.15f, 13f, 18.4f, skin, 5f);
        Part(-2.3f, 2.3f, HoldTall + 0.5f, HoldTall + 1.6f, 11.6f, 20f, skin, 5f);
        foreach (float along in (float[])[6.6f, 13f])
        {
            Both(along - 0.65f, along + 0.65f, HoldTall - 0.5f, HoldTall + 0.8f, 14f, 20f, trim);
            Both(along - 0.12f, along + 0.12f, HoldTall - 1.9f, HoldTall + 2.1f, 20.1f, 20.2f, "gun_black");
            Both(along - 2f, along + 2f, HoldTall, HoldTall + 0.24f, 20.1f, 20.2f, "gun_black");
        }

        Both(outer + 0.1f, outer + 1.1f, -0.9f, 0.5f, 12f, 19f, skin, 5f);
        Both(outer + 0.2f, outer + 0.8f, -HoldHigh, -0.5f, 12.8f, 14f, "tyre", 1.2f);
        Both(outer + 0.2f, outer + 0.8f, -HoldHigh, -0.5f, 16.4f, 17.6f, "tyre", 1.2f);
        Both(0.1f, 0.5f, -HoldHigh, -0.7f, 31f, 32f, "tyre", 1f);

        // Lights: red to port and at the tail, green to starboard, as it flies south.
        Part(19.9f, 20.2f, HoldTall + 0.8f, HoldTall + 1.05f, 15f, 15.4f, "lamp_red_glow", 0.3f);
        Part(-20.2f, -19.9f, HoldTall + 0.8f, HoldTall + 1.05f, 15f, 15.4f, "lamp_green_glow", 0.3f);
        Part(-0.12f, 0.12f, HoldTall + 9.4f, HoldTall + 9.6f, -11f, -10.7f, "lamp_red_glow", 0.3f);

        // The ramp, flat, north from the hinge: a tread, a lip on each side, and stripes at its foot.
        void Ramp(string id, float x0, float x1, float y0, float y1, float z0, float z1, string texture, float metres = 2f) =>
            b.Staged(RampProps + id, Runway, new Vector3(PlaneX + x0, y + y0, HingeZ + z0), new Vector3(PlaneX + x1, y + y1, HingeZ + z1), texture, metres);
        Ramp("tread", -HoldHalf, HoldHalf, -0.12f, 0f, -RampLong, 0f, "hold_floor");
        Ramp("lip.w", -HoldHalf - 0.08f, -HoldHalf, -0.14f, 0.14f, -RampLong, 0f, trim);
        Ramp("lip.e", HoldHalf, HoldHalf + 0.08f, -0.14f, 0.14f, -RampLong, 0f, trim);
        Ramp("foot", -HoldHalf, HoldHalf, 0f, 0.02f, -RampLong, -RampLong + 0.4f, "hazard_stripes", 0.8f);
    }
}
