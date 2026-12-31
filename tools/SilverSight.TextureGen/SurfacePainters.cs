using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>SURFACE (R56): the Arctic in polar twilight. Lake ice, a wall cut in ice, and what the garrison wears out of doors.</summary>
internal static partial class SurfacePainters
{
    private const int S = 64;

    private static readonly Rgba Navy = C(0x7C94B8), Fur = C(0xF0E4C8); // Far lighter than navy is: this light leaves a third of it, and true navy came out black.

    /// <summary>A frozen lake with the wind on it: dark blue ice, long white cracks that fork, and thin snow blown across it. Tiles both ways.</summary>
    public static Canvas IceLake()
    {
        Rgba deep = C(0x5C7E9C), ice = C(0x86A8C0), pale = C(0xB4CCDC), snow = C(0xDCE6EE), crack = C(0xEEF6FA);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float cloud = Noise.Cloud(x, y, S, 16, 5601), blown = Noise.Stretched(x, y, S, 32, 8, 5602);

            // A crack is where a slow field changes sign: a line one point wide that wanders and never ends.
            float line = MathF.Abs(Noise.Cloud(x, y, S, 32, 5603) - 0.5f), other = MathF.Abs(Noise.Cloud(x, y, S, 21, 5604) - 0.5f);
            if (line < 0.012f)
            {
                return crack;
            }

            Rgba colour = deep.Mixed(ice, Math.Clamp(cloud * 1.8f - 0.3f, 0f, 1f));
            colour = other < 0.02f ? colour.Mixed(pale, 0.7f) : colour;
            return blown > 0.68f ? colour.Mixed(snow, Math.Clamp((blown - 0.68f) * 4f, 0f, 0.9f)) : colour;
        }).Quantise(Join(Ramp(ice, 5, 0.65f, 1.15f), [deep, pale, snow, crack]));
    }

    /// <summary>Ice that has been cut with a saw: blue-green, with the blade's marks across it and air frozen into it. Tiles both ways.</summary>
    public static Canvas IceWall()
    {
        Rgba ice = C(0x6E9CB4), deep = C(0x44708C), pale = C(0xA8CCDC), air = C(0xDCEEF4);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float cloud = Noise.Cloud(x, y, S, 16, 5611), saw = Noise.Stretched(x, y, S, 32, 2, 5612);
            Rgba colour = deep.Mixed(ice, Math.Clamp(cloud * 1.7f - 0.2f, 0f, 1f)).Scaled(0.9f + saw * 0.2f);
            colour = y % 32 == 0 ? deep.Scaled(0.7f) : y % 32 == 1 ? pale : colour;
            return Noise.Grain(x, y, S, 5613) > 0.975f ? air : colour;
        }).Quantise(Join(Ramp(ice, 5, 0.6f, 1.2f), [deep.Scaled(0.7f), pale, air]));
    }

    /// <summary>The garrison's parka from the front: navy, padded in bands, a ruff of pale fur at the neck, a storm flap, and two big pockets.</summary>
    public static Canvas CoatArctic()
    {
        Rgba seam = C(0x141C2C), toggle = C(0xB08A4C), patch = C(0xC8682C);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(Navy, x, y, 32, 8, 5621, 0.12f).Scaled(y % 7 == 6 ? 0.7f : y % 7 == 1 ? 1.16f : 1f));
        canvas.Rect(15, 6, 1, 26, seam).Rect(17, 6, 1, 26, seam);
        foreach (int y in (int[])[10, 17, 24])
        {
            canvas.Rect(13, y, 7, 1, toggle);
        }

        foreach (int x in (int[])[3, 21])
        {
            canvas.Rect(x, 20, 8, 7, Navy.Scaled(0.82f)).Rect(x, 20, 8, 2, Navy.Scaled(1.2f)).Rect(x, 27, 8, 1, seam);
        }

        canvas.Rect(23, 11, 5, 3, patch);
        for (int y = 0; y < 8; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                // The ruff's edge is ragged: it is fur.
                if (y < 4 || Math.Abs(x - 15.5f) < 9.5f - y + Noise.Hash(x, 0, 5622) * 1.6f)
                {
                    canvas[x, y] = Fur.Scaled(0.7f + Noise.Hash(x, y, 5623) * 0.45f);
                }
            }
        }

        return canvas.Quantise(Join(Ramp(Navy, 6, 0.6f, 1.35f), Ramp(Fur, 4, 0.7f, 1.15f), [seam, toggle, patch]));
    }

    /// <summary>The parka's own cloth, padded, for its sleeves and its back. Tiles both ways.</summary>
    public static Canvas ClothArctic() =>
        new Canvas(32, 32).Paint((x, y) => Worn(Navy, x, y, 32, 8, 5624, 0.12f).Scaled(y % 8 == 7 ? 0.68f : y % 8 == 1 ? 1.18f : 1f)).Quantise(Ramp(Navy, 6, 0.6f, 1.35f));

    /// <summary>The front of a trapper's hat: fur turned up over the brow, and the navy top of it. The hat's sides are fur as well.</summary>
    public static Canvas CapArctic()
    {
        Rgba badge = C(0xC8682C);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => y < 9 ? Worn(Navy, x, y, 32, 4, 5625, 0.14f) : Fur.Scaled(0.62f + Noise.Stretched(x, y, 32, 2, 8, 5626) * 0.55f));
        canvas.Rect(0, 8, 32, 1, Navy.Scaled(0.55f)).Rect(14, 2, 4, 4, badge);
        return canvas.Quantise(Join(Ramp(Navy, 4, 0.55f, 1.25f), Ramp(Fur, 5, 0.6f, 1.15f), [badge]));
    }

    /// <summary>Its fur, by itself. Tiles both ways.</summary>
    public static Canvas FurPale() => new Canvas(32, 32).Paint((x, y) => Fur.Scaled(0.62f + Noise.Stretched(x, y, 32, 2, 8, 5627) * 0.55f)).Quantise(Ramp(Fur, 5, 0.6f, 1.15f));

    /// <summary>The front of a man whose hood is drawn in: a ring of fur, a scarf over his mouth, snow glasses with a band of light in them.</summary>
    public static Canvas FaceArctic()
    {
        Rgba strap = C(0x20242C), lens = C(0x7A3A20), glint = C(0xF0B070), scarf = C(0x5C6470), skin = C(0xC09070);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) =>
        {
            float off = MathF.Max(MathF.Abs(x - 15.5f) / 12.5f, MathF.Abs(y - 16f) / 14f);
            return off > 0.96f + Noise.Hash(x, y, 5628) * 0.1f ? Fur.Scaled(0.66f + Noise.Hash(x, y, 5629) * 0.5f) : y > 19 ? scarf.Scaled(y % 3 == 0 ? 0.75f : 1f) : skin.Scaled(y < 8 ? 0.8f : 1f);
        });
        canvas.Rect(3, 11, 26, 2, strap).Panel(5, 9, 22, 8, strap, C(0x3A424E), strap).Rect(7, 11, 18, 4, lens).Rect(8, 11, 7, 1, glint).Rect(17, 12, 4, 1, glint).Rect(14, 17, 4, 2, skin);
        return canvas.Quantise(Join(Ramp(Fur, 4, 0.65f, 1.15f), [strap, lens, glint, scarf, scarf.Scaled(0.75f), skin, skin.Scaled(0.8f), C(0x3A424E)]));
    }
}
