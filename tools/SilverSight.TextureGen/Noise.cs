namespace SilverSight.TextureGen;

/// <summary>
/// Repeatable noise for texture painters. Everything here wraps at a given period, so a texture painted with
/// it tiles without a seam. No random generator: the same inputs always give the same picture.
/// </summary>
public static class Noise
{
    /// <summary>A scrambled value 0..1 for a grid point.</summary>
    public static float Hash(int x, int y, int seed)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 362437);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }

    /// <summary>
    /// Smooth noise 0..1 that repeats every <paramref name="size"/> pixels, with lumps about
    /// <paramref name="cell"/> pixels across. <paramref name="cell"/> must divide <paramref name="size"/>.
    /// </summary>
    public static float Smooth(int x, int y, int size, int cell, int seed) => Stretched(x, y, size, cell, cell, seed);

    /// <summary>
    /// <see cref="Smooth"/> noise with lumps of different width and height: tall thin ones make streaks,
    /// wide flat ones make grain or cloud bands. Both cell sizes must divide <paramref name="size"/>.
    /// </summary>
    public static float Stretched(int x, int y, int size, int cellWidth, int cellHeight, int seed)
    {
        int periodX = Math.Max(1, size / cellWidth), periodY = Math.Max(1, size / cellHeight);
        float fx = x / (float)cellWidth, fy = y / (float)cellHeight;
        int x0 = (int)MathF.Floor(fx), y0 = (int)MathF.Floor(fy);
        float tx = Ease(fx - x0), ty = Ease(fy - y0);

        float Corner(int cx, int cy) => Hash(Wrap(cx, periodX), Wrap(cy, periodY), seed);
        float top = Lerp(Corner(x0, y0), Corner(x0 + 1, y0), tx);
        float bottom = Lerp(Corner(x0, y0 + 1), Corner(x0 + 1, y0 + 1), tx);
        return Lerp(top, bottom, ty);
    }

    /// <summary>Three layers of <see cref="Smooth"/> noise, each finer and fainter: cloudy, 0..1.</summary>
    public static float Cloud(int x, int y, int size, int cell, int seed) =>
        (Smooth(x, y, size, cell, seed) * 4f
        + Smooth(x, y, size, Math.Max(1, cell / 2), seed + 17) * 2f
        + Smooth(x, y, size, Math.Max(1, cell / 4), seed + 31)) / 7f;

    /// <summary>Grain 0..1 for one pixel; wraps if the caller wraps x and y.</summary>
    public static float Grain(int x, int y, int size, int seed) => Hash(Wrap(x, size), Wrap(y, size), seed);

    private static float Ease(float t) => t * t * (3f - 2f * t);

    private static float Lerp(float a, float b, float t) => a + (b - a) * t;

    private static int Wrap(int value, int size) => ((value % size) + size) % size;
}
