using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What the Navy has standing about on deck: a grey fighter of nobody's make with its wings folded up. It is drawn in flat faces at all
// angles over a few plain boxes, and the boxes are what stops a body or a bullet. It is set square to the ship, since that is how a way
// round a thing is found.
public static partial class Carrier
{
    private const string NavySkin = "navy_skin";

    /// <summary>How many metres one repeat of the Navy's paint covers.</summary>
    private const float NavyMetres = 2f;

    /// <summary>A slice across the body, measured towards the nose: half its width at the edge, along its flat top and along its belly, and the heights of the three.</summary>
    private readonly record struct Slice(float At, float Edge, float Top, float Under, float BellyY, float EdgeY, float TopY);

    private static readonly Slice[] Fuselage =
    [
        new(6.7f, 0.05f, 0.03f, 0.03f, 1.3f, 1.35f, 1.4f), new(4.6f, 0.5f, 0.26f, 0.28f, 0.98f, 1.38f, 1.82f), new(3.2f, 0.74f, 0.42f, 0.42f, 0.86f, 1.42f, 2.06f), new(1.2f, 0.95f, 0.48f, 0.55f, 0.8f, 1.45f, 2.16f),
        new(-3.4f, 1.2f, 0.5f, 0.6f, 0.8f, 1.45f, 2.3f), new(-5.4f, 0.95f, 0.5f, 0.5f, 0.98f, 1.42f, 1.9f),
    ];

    /// <summary>One aircraft: where its middle is, and which way its nose points along Z (−1 forward, 1 aft).</summary>
    private static void Aircraft(LevelBuilder b, string id, float x, float z, float nose)
    {
        string room = DeckAt(z);
        int faces = 0;
        Vector3 At(float across, float y, float along) => new(x + across, y, z + along * nose);

        void Face(string texture, Vector3 outward, params Vector3[] corners)
        {
            // Four corners that don't lie in one plane are two faces.
            Vector3 facing = outward with { Z = outward.Z * nose }, flat = Vector3.Normalize(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]));
            if (corners.Length == 4 && MathF.Abs(Vector3.Dot(corners[3] - corners[0], flat)) > 0.002f)
            {
                Face(texture, outward, corners[0], corners[1], corners[2]);
                Face(texture, outward, corners[0], corners[2], corners[3]);
                return;
            }

            b.Panel(new PanelDef($"{id}.face.{++faces}", room, corners, facing, texture, NavyMetres));
        }

        void Box(string part, float x0, float y0, float near, float x1, float y1, float far, string texture, bool solid = false)
        {
            Vector3 a = At(x0, y0, near), c = At(x1, y1, far), min = Vector3.Min(a, c), max = Vector3.Max(a, c);
            if (solid)
            {
                b.Prop($"{id}.{part}", room, min, max, texture, NavyMetres);
            }
            else
            {
                b.Scenery($"{id}.{part}", room, min, max, texture, NavyMetres);
            }
        }

        // A wing or a fin: sharp at the front and the back, with a ridge along each side, and shut at its tip.
        void Blade(Vector3 rootFront, Vector3 rootBack, Vector3 tipFront, Vector3 tipBack, Vector3 across, float thick)
        {
            foreach (float side in (float[])[-1f, 1f])
            {
                Vector3 root = Vector3.Lerp(rootFront, rootBack, 0.4f) + across * (side * thick / 2f), tip = Vector3.Lerp(tipFront, tipBack, 0.4f) + across * (side * thick / 4f);
                Face(NavySkin, across * side, rootFront, root, tip, tipFront);
                Face(NavySkin, across * side, root, rootBack, tipBack, tip);
            }
        }

        // What is solid, just inside what is seen.
        Box("body", -0.85f, 1.15f, -5.2f, 0.85f, 1.8f, 2.4f, NavySkin, solid: true);
        Box("belly", -0.5f, 0.84f, -4f, 0.5f, 1.15f, 2.6f, NavySkin, solid: true);
        Box("nose", -0.4f, 1.05f, 2.4f, 0.4f, 1.6f, 5f, NavySkin, solid: true);
        Box("under", -0.9f, 0f, -2.5f, 0.9f, 0.84f, -1.5f, "gun_black", solid: true);

        for (int i = 0; i + 1 < Fuselage.Length; i++)
        {
            Slice a = Fuselage[i], c = Fuselage[i + 1];
            string skin = i == 0 ? "gun_black" : NavySkin;
            Face(skin, Vector3.UnitY, At(-a.Top, a.TopY, a.At), At(a.Top, a.TopY, a.At), At(c.Top, c.TopY, c.At), At(-c.Top, c.TopY, c.At));
            Face(skin, -Vector3.UnitY, At(-a.Under, a.BellyY, a.At), At(a.Under, a.BellyY, a.At), At(c.Under, c.BellyY, c.At), At(-c.Under, c.BellyY, c.At));
            foreach (float side in (float[])[-1f, 1f])
            {
                Face(skin, new Vector3(side, 0.6f, 0f), At(side * a.Top, a.TopY, a.At), At(side * a.Edge, a.EdgeY, a.At), At(side * c.Edge, c.EdgeY, c.At), At(side * c.Top, c.TopY, c.At));
                Face(skin, new Vector3(side, -0.6f, 0f), At(side * a.Under, a.BellyY, a.At), At(side * a.Edge, a.EdgeY, a.At), At(side * c.Edge, c.EdgeY, c.At), At(side * c.Under, c.BellyY, c.At));
            }
        }

        // The end of it, with the two engines let in.
        Slice last = Fuselage[^1];
        Face("gun_steel", -Vector3.UnitZ, At(-last.Top, last.TopY, last.At), At(last.Top, last.TopY, last.At), At(last.Edge, last.EdgeY, last.At), At(last.Under, last.BellyY, last.At), At(-last.Under, last.BellyY, last.At), At(-last.Edge, last.EdgeY, last.At));

        // The canopy, highest a third of the way back.
        const float front = 3.9f, peak = 2.4f, back = 0.3f, half = 0.4f, crown = 0.2f, sill = 2.02f, high = 2.66f;
        Face("glass_dark", new Vector3(0f, 1f, 1f), At(-0.14f, 1.9f, front), At(0.14f, 1.9f, front), At(crown, high, peak), At(-crown, high, peak));
        Face(NavySkin, new Vector3(0f, 1f, -0.4f), At(-crown, high, peak), At(crown, high, peak), At(crown, 2.2f, back - 1.6f), At(-crown, 2.2f, back - 1.6f));
        foreach (float side in (float[])[-1f, 1f])
        {
            Face("glass_dark", new Vector3(side, 0.5f, 0.3f), At(side * 0.14f, 1.9f, front), At(side * half, sill, peak), At(side * crown, high, peak));
            Face("glass_dark", new Vector3(side, 0.5f, 0f), At(side * half, sill, peak), At(side * half, 2.1f, back), At(side * crown, 2.45f, back), At(side * crown, high, peak));
            Face(NavySkin, new Vector3(side, 0.5f, 0f), At(side * half, 2.1f, back), At(side * half, 2.2f, back - 1.6f), At(side * crown, 2.2f, back - 1.6f), At(side * crown, 2.45f, back));

            // An intake beside the cockpit, cut back at a slant, and running into the body behind it.
            Vector3 topFront = At(side * 1.5f, 1.86f, 1.6f), topBack = At(side * 1.3f, 1.78f, -3.2f), footFront = At(side * 1.42f, 0.98f, 1f), footBack = At(side * 1.25f, 1.05f, -3.2f);
            Vector3 innerTop = At(side * 0.72f, 1.9f, 1.6f), innerFoot = At(side * 0.72f, 0.94f, 1f), innerTopBack = At(side * 0.8f, 2f, -3.2f), innerFootBack = At(side * 0.7f, 0.9f, -3.2f);
            Face(NavySkin, new Vector3(side, 0f, 0f), topFront, topBack, footBack, footFront);
            Face(NavySkin, Vector3.UnitY, innerTop, topFront, topBack, innerTopBack);
            Face(NavySkin, -Vector3.UnitY, innerFoot, footFront, footBack, innerFootBack);
            Face("gun_black", Vector3.UnitZ, innerTop, topFront, footFront, innerFoot);

            // The wing as far as its hinge, and the rest of it folded up; a fin leaning out, and a tail.
            Vector3 hingeFront = At(side * 2.7f, 1.74f, -0.9f), hingeBack = At(side * 2.7f, 1.74f, -3.2f), upright = Vector3.Normalize(new Vector3(side, 0.18f, 0f));
            Blade(At(side * 1.3f, 1.78f, 0.5f), At(side * 1.1f, 1.78f, -3.5f), hingeFront, hingeBack, Vector3.UnitY, 0.18f);
            Blade(hingeFront, hingeBack, At(side * 2.35f, 4.1f, -2.2f), At(side * 2.35f, 4.1f, -3.3f), upright, 0.16f);
            Blade(At(side * 0.8f, 1.95f, -2.9f), At(side * 0.8f, 1.8f, -5.1f), At(side * 1.5f, 3.9f, -4.7f), At(side * 1.5f, 3.9f, -5.6f), Vector3.Normalize(new Vector3(1f, -0.35f * side, 0f)), 0.13f);
            Blade(At(side * 0.9f, 1.45f, -4f), At(side * 0.9f, 1.45f, -5.5f), At(side * 2.5f, 1.4f, -5.4f), At(side * 2.5f, 1.4f, -6.1f), Vector3.UnitY, 0.11f);

            Box($"engine.{side:0}", MathF.Min(side * 0.08f, side * 0.72f), 1.08f, -5.9f, MathF.Max(side * 0.08f, side * 0.72f), 1.7f, -5.3f, "gun_black");
            Box($"wheel.{side:0}", MathF.Min(side * 1.05f, side * 1.3f), 0f, -2.3f, MathF.Max(side * 1.05f, side * 1.3f), 0.6f, -1.7f, "rubber_tyre");
            Box($"leg.{side:0}", MathF.Min(side * 1.1f, side * 1.22f), 0.5f, -2.06f, MathF.Max(side * 1.1f, side * 1.22f), 1.3f, -1.94f, "gun_steel");
        }

        Box("nosewheel", -0.12f, 0f, 2.7f, 0.12f, 0.5f, 3.2f, "rubber_tyre");
        Box("noseleg", -0.06f, 0.4f, 2.88f, 0.06f, 1f, 3f, "gun_steel");
    }
}
