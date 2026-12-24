using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A mountain top in a blizzard (SUMMIT): rock with snow lying on every ledge of it, snow as it fell,
/// and the white painted panels of an observatory's dome. All our own.
/// </summary>
internal static class SummitPainters
{
    private const int S = 64;

    /// <summary>A rock face in winter: dark slabs split by cracks, and snow on every ledge that will hold it.</summary>
    public static Canvas RockSnow()
    {
        Rgba rock = C(0x4A505C), dark = C(0x2C3038), pale = C(0x6A7280), snow = C(0xDCE4EC), shade = C(0xA8B4C4);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Strata: bands that drift up and down across the face, each with a ledge at its top.
            float drift = Noise.Stretched(x, y, S, 32, 64, 901) * 9f;
            float band = ((y + drift) % 16f + 16f) % 16f;
            float holds = Noise.Stretched(x, (int)((y + drift) / 16f) * 16, S, 8, 16, 902);
            if (band < 2.6f && holds > 0.34f)
            {
                return band < 1.4f ? snow : shade;
            }

            // A little snow caught lower down the slab, in streaks.
            if (band is > 5f and < 6.2f && holds > 0.66f)
            {
                return shade;
            }

            float crack = Noise.Stretched(x, y, S, 4, 16, 903);
            float cloud = Noise.Cloud(x, y, S, 8, 904);
            Rgba face = crack > 0.8f ? dark : dark.Mixed(rock, Math.Clamp(cloud * 1.6f - 0.1f, 0f, 1f));
            return band > 13.5f ? face.Scaled(0.78f) : cloud > 0.72f ? pale : face;
        }).Quantise(Join(Ramp(rock, 5, 0.55f, 1.15f), [pale, snow, shade]));
    }

    /// <summary>Snow as it fell an hour ago: nearly white, drifted in long soft waves, with a few sparkles.</summary>
    public static Canvas SnowFresh()
    {
        Rgba snow = C(0xE6ECF2), shade = C(0xBCC8D6), glint = C(0xFFFFFF);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float drift = Noise.Stretched(x, y, S, 32, 16, 911) * 0.65f + Noise.Cloud(x, y, S, 16, 912) * 0.35f;
            Rgba colour = shade.Mixed(snow, Math.Clamp(drift * 1.7f - 0.15f, 0f, 1f));
            return Noise.Grain(x, y, S, 913) > 0.985f ? glint : colour;
        }).Quantise(Join(Ramp(snow, 5, 0.8f, 1.02f), [glint]));
    }

    /// <summary>A dome's skin: white painted steel in tall panels, a seam between each and a row of rivets along it.</summary>
    public static Canvas DomeWhite()
    {
        Rgba paint = C(0xD2D8DE), seam = C(0x7C8490), light = C(0xEEF2F6), stain = C(0xA8B0BA);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            Rgba colour = Worn(paint, x, y, S, 16, 921, 0.07f);

            // Streaks of weather down from the seams.
            return Noise.Stretched(x, y, S, 4, 32, 922) > 0.8f ? colour.Mixed(stain, 0.45f) : colour;
        });
        for (int x = 0; x < S; x += 16)
        {
            canvas.Rect(x, 0, 1, S, seam).Rect(x + 1, 0, 1, S, light);
            for (int y = 3; y < S; y += 8)
            {
                canvas[x + 3, y] = seam;
            }
        }

        canvas.Rect(0, S - 1, S, 1, seam).Rect(0, 0, S, 1, light);
        return canvas.Quantise(Join(Ramp(paint, 4, 0.82f, 1.06f), [seam, light, stain]));
    }
}
