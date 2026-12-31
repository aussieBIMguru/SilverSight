using Microsoft.Xna.Framework;
using SilverSight.Sim.World;

namespace SilverSight.Game.Rendering;

/// <summary>The shapes <see cref="ModelView"/> draws, each about the middle of its foot, in metres. Our own designs.</summary>
internal static class PropShapes
{
    private const string Skin = "plane_skin", Glass = "glass_dark", Steel = "metal_panel", Tyre = "tyre", Cover = "cloth_orange", Stripe = "cloth_red", Snow = "snow_fresh", Dark = "gun_black";

    /// <summary>A round slice: how far along, how high its middle is, half its width and half its height.</summary>
    private readonly record struct Ring(float Along, float Middle, float Wide, float High);

    /// <summary>
    /// A transport nobody is getting ready to leave: a round body with its tail swept up over a shut ramp, a high wing with four engines
    /// under covers, a tall fin with the tailplane on top of it, and new snow along the wing. Nose to −Z, wheels on the ground.
    /// </summary>
    public static VehicleModel Transport()
    {
        VehicleModel model = new();
        Ring[] body =
        [
            new(-22.15f, 3.2f, 0.02f, 0.02f), new(-22f, 3.2f, 0.4f, 0.4f), new(-21.4f, 3.25f, 1f, 0.95f), new(-20f, 3.5f, 1.75f, 1.75f), new(-18.4f, 3.75f, 2.25f, 2.3f), new(-15.5f, 3.95f, 2.6f, 2.6f),
            new(6f, 3.95f, 2.6f, 2.6f), new(11f, 4.45f, 2.4f, 2.2f), new(17f, 5.4f, 1.5f, 1.35f), new(21.5f, 6.1f, 0.5f, 0.5f), new(22.4f, 6.2f, 0.05f, 0.05f),
        ];
        const int sides = 16;

        // The flight deck's windows are the upper front of it: between two slices, and between two angles.
        Loft(model, body, sides, 0f, (slice, turn) => slice == 3 && turn is > 18f and < 162f ? Glass : Skin);
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 X(float x, float y, float z) => new(side * x, y, z);

            // A stripe and a few windows down each flank, and the door behind the flight deck.
            Slab(model, Stripe, X(2.62f, 3.55f, -15.4f), X(2.66f, 3.9f, 6f));
            for (int i = 0; i < 5; i++)
            {
                Slab(model, Glass, X(2.42f, 4.7f, -12f + i * 3.2f), X(2.56f, 5.1f, -11.6f + i * 3.2f));
            }

            Slab(model, Steel, X(2.4f, 2.6f, -14.8f), X(2.64f, 4.7f, -13.7f));

            // The wing, drooping to its tips, with the snow that has settled on it.
            Wing(model, X(0.6f, 6.6f, -6.4f), X(0.6f, 6.6f, 0.4f), X(20.5f, 5.7f, -2.4f), X(20.5f, 5.7f, 0.2f), Vector3.UnitY, 0.95f, Skin, Snow);
            foreach ((float at, float along) in ((float, float)[])[(6.8f, -8.2f), (12.6f, -7f)])
            {
                Ring[] pod = [new(along, 5.1f, 0.8f, 0.8f), new(along + 0.5f, 5.1f, 0.98f, 0.98f), new(along + 3.2f, 5.15f, 0.95f, 0.95f), new(along + 5.6f, 5.3f, 0.45f, 0.45f)];
                Loft(model, pod, 10, side * at, static (_, _) => Skin);

                // Its mouth covered, the cover drawn back over the lip.
                Loft(model, [new(along - 0.28f, 5.1f, 0.05f, 0.05f), new(along - 0.14f, 5.1f, 0.7f, 0.7f), new(along + 0.1f, 5.1f, 0.94f, 0.94f), new(along + 0.9f, 5.1f, 1.02f, 1.02f)], 10, side * at, static (_, _) => Cover);
                Slab(model, Skin, X(at - 0.14f, 5.8f, along + 1.2f), X(at + 0.14f, 6.35f, along + 4.6f));
            }

            // Its tailplane, and the housings its wheels fold into, with the wheels under them.
            Wing(model, X(0.05f, 14.1f, 17.6f), X(0.05f, 14.1f, 21.6f), X(8.2f, 13.9f, 20.4f), X(8.2f, 13.9f, 22.3f), Vector3.UnitY, 0.4f, Skin, Snow);
            Loft(model, [new(-5.6f, 1.9f, 0.1f, 0.1f), new(-4f, 1.8f, 0.85f, 0.75f), new(2.4f, 1.8f, 0.85f, 0.75f), new(4.6f, 2f, 0.1f, 0.1f)], 8, side * 2.55f, static (_, _) => Skin);
            foreach (float z in (float[])[-2.6f, -1f, 0.6f])
            {
                Wheel(model, side * 2.6f, z, 0.68f, 0.3f);
            }

            Wheel(model, side * 0.36f, -16.8f, 0.5f, 0.16f);
        }

        // The fin, swept, with its mark either side; the legs of the nose wheel; and what has settled along its back.
        Wing(model, new(0f, 5.6f, 11.5f), new(0f, 6f, 20.6f), new(0f, 14.2f, 17.8f), new(0f, 14.2f, 21.8f), Vector3.UnitX, 0.75f, Skin, Skin);
        foreach (float side in (float[])[-1f, 1f])
        {
            // The mark stands off the fin's fattest place.
            model.Plate("symbol_meridian", new(side * 0.36f, 12f, 16.6f), new(side * 0.36f, 9.2f, 16.6f), new(side * 0.36f, 9.2f, 19.4f), new(side * 0.36f, 12f, 19.4f), Vector3.UnitX * side, 2.8f);
        }

        Slab(model, Steel, new(-0.12f, 0.4f, -16.95f), new(0.12f, 1.9f, -16.65f));
        Slab(model, Snow, new(-0.9f, 6.38f, 0.8f), new(0.9f, 6.62f, 5.8f));
        return model;
    }

    /// <summary>
    /// The top of a missile: a round body banded where its nose begins, and a nose that curves in to a short spike. The bands and the
    /// conduit up its side are there for the eye to see how round it is.
    /// </summary>
    public static VehicleModel MissileTop()
    {
        const float high = PropModels.MissileHigh;
        VehicleModel model = new();

        // From the tip down: how far, how wide, and what the piece below it is painted in.
        (float Down, float Wide, string Paint)[] shape =
        [
            (0f, 0.03f, Steel), (0.5f, 0.06f, "missile_nose"), (0.56f, 0.17f, "missile_nose"), (0.8f, 0.34f, "missile_nose"), (1.2f, 0.53f, "missile_nose"), (1.75f, 0.73f, "missile_nose"),
            (2.4f, 0.91f, "missile_nose"), (3.1f, 1.05f, "missile_nose"), (3.7f, 1.14f, Dark), (3.82f, 1.2f, Dark), (3.98f, 1.2f, "missile_skin"), (5.6f, 1.2f, Stripe), (5.9f, 1.2f, "missile_skin"), (high, 1.2f, "missile_skin"),
        ];
        const int sides = 18;
        for (int i = 0; i + 1 < shape.Length; i++)
        {
            for (int k = 0; k < sides; k++)
            {
                Vector3 a = Round(k, i), b = Round(k, i + 1), c = Round(k + 1, i + 1), d = Round(k + 1, i);
                model.Plate(shape[i].Paint, a, b, c, d, ((a + b + c + d) / 4f) with { Y = 0.2f }, 1.6f);
            }
        }

        // Four small hatches round the nose, and a conduit down each side of the body.
        for (int k = 0; k < 4; k++)
        {
            Matrix turn = Matrix.CreateRotationY(k * MathHelper.PiOver2 + 0.4f);
            Vector3 T(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), turn);
            model.Plate(Dark, T(-0.17f, high - 2.5f, 0.945f), T(-0.17f, high - 2.95f, 1.05f), T(0.17f, high - 2.95f, 1.05f), T(0.17f, high - 2.5f, 0.945f), T(0f, 0f, 1f));
            model.Plate(Steel, T(-0.1f, high - 4.1f, 1.27f), T(-0.1f, 0f, 1.27f), T(0.1f, 0f, 1.27f), T(0.1f, high - 4.1f, 1.27f), T(0f, 0f, 1f));
            model.Plate(Dark, T(-0.1f, high - 4.1f, 1.15f), T(-0.1f, 0f, 1.15f), T(-0.1f, 0f, 1.27f), T(-0.1f, high - 4.1f, 1.27f), T(-1f, 0f, 0f));
            model.Plate(Dark, T(0.1f, high - 4.1f, 1.15f), T(0.1f, 0f, 1.15f), T(0.1f, 0f, 1.27f), T(0.1f, high - 4.1f, 1.27f), T(1f, 0f, 0f));
        }

        return model;

        Vector3 Round(int k, int i)
        {
            (float sin, float cos) = MathF.SinCos(k * MathHelper.TwoPi / sides);
            return new Vector3(cos * shape[i].Wide, high - shape[i].Down, sin * shape[i].Wide);
        }
    }

    /// <summary>A round body drawn through its slices along Z.</summary>
    /// <param name="model">What it is part of.</param>
    /// <param name="rings">Its slices, nose first.</param>
    /// <param name="sides">How many sides it has.</param>
    /// <param name="across">How far to the side its middle is.</param>
    /// <param name="paint">The texture of the piece after a slice, at an angle in degrees: 0 to the right, 90 on top.</param>
    private static void Loft(VehicleModel model, Ring[] rings, int sides, float across, Func<int, float, string> paint)
    {
        for (int i = 0; i + 1 < rings.Length; i++)
        {
            Vector3 middle = new(across, (rings[i].Middle + rings[i + 1].Middle) / 2f, (rings[i].Along + rings[i + 1].Along) / 2f);
            for (int k = 0; k < sides; k++)
            {
                Vector3 a = At(rings[i], k), b = At(rings[i], k + 1), c = At(rings[i + 1], k + 1), d = At(rings[i + 1], k);
                model.Plate(paint(i, (k + 0.5f) * 360f / sides), a, b, c, d, (a + b + c + d) / 4f - middle, 3f);
            }
        }

        Vector3 At(Ring ring, int k)
        {
            (float sin, float cos) = MathF.SinCos(k * MathHelper.TwoPi / sides);
            return new Vector3(across + cos * ring.Wide, ring.Middle + sin * ring.High, ring.Along);
        }
    }

    /// <summary>A wing, thickest a third of the way back, in one texture above and another below.</summary>
    private static void Wing(VehicleModel model, Vector3 rootFront, Vector3 rootBack, Vector3 tipFront, Vector3 tipBack, Vector3 up, float thick, string below, string above)
    {
        Vector3 root = Vector3.Lerp(rootFront, rootBack, 0.35f), tip = Vector3.Lerp(tipFront, tipBack, 0.35f);
        foreach (float side in (float[])[1f, -1f])
        {
            Vector3 high = root + up * (side * thick / 2f), far = tip + up * (side * thick * 0.2f);
            string paint = side > 0f ? above : below;
            model.Plate(paint == Snow ? Skin : paint, rootFront, high, far, tipFront, up * side, 3f);
            model.Plate(paint, high, rootBack, tipBack, far, up * side, 3f);
            model.Plate(Skin, tipFront, far, tipBack, tipBack, tip - root, 3f);
        }
    }

    /// <summary>A wheel on its edge, lying along Z.</summary>
    private static void Wheel(VehicleModel model, float x, float z, float round, float half)
    {
        const int sides = 10;
        for (int k = 0; k < sides; k++)
        {
            Vector3 a = Rim(k), b = Rim(k + 1), hub = new(x, round, z);
            Vector3 in1 = Vector3.UnitX * half;
            model.Plate(Tyre, a - in1, b - in1, b + in1, a + in1, (a + b) / 2f - hub, 0.8f);
            model.Plate(Tyre, hub + in1, a + in1, b + in1, b + in1, Vector3.UnitX, 0.8f);
            model.Plate(Tyre, hub - in1, a - in1, b - in1, b - in1, -Vector3.UnitX, 0.8f);
        }

        model.Box(Steel, x - half - 0.02f, round - 0.2f, z - 0.2f, x + half + 0.02f, round + 0.2f, z + 0.2f);

        Vector3 Rim(int k)
        {
            (float sin, float cos) = MathF.SinCos(k * MathHelper.TwoPi / sides);
            return new Vector3(x, round + sin * round, z + cos * round);
        }
    }

    /// <summary>A box between any two corners.</summary>
    private static void Slab(VehicleModel model, string texture, Vector3 a, Vector3 b)
    {
        Vector3 min = Vector3.Min(a, b), max = Vector3.Max(a, b);
        model.Box(texture, min.X, min.Y, min.Z, max.X, max.Y, max.Z);
    }
}
