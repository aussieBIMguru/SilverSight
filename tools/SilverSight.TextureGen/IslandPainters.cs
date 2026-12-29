using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>An island in the sun (RETREAT): what the sea leaves, and what you bring. All our own.</summary>
internal static class IslandPainters
{
    private const int S = 64;

    /// <summary>Pale sand in the late sun, in low ripples, with a shell here and there.</summary>
    public static Canvas Sand()
    {
        Rgba sand = C(0xD8BE8C), low = C(0xC4A876), high = C(0xE8D2A4), shell = C(0xF4ECDC);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int ripple = (y + (int)(Noise.Cloud(x, 0, S, 16, 5301) * 12f)) % 16;
            if (Noise.Hash(x, y, 5302) > 0.996f)
            {
                return shell;
            }

            float grain = Noise.Grain(x, y, S, 5303);
            return ripple is 0 or 1 && grain > 0.3f ? low : ripple is 2 && grain > 0.45f ? high : grain > 0.86f ? high : grain < 0.12f ? low : sand;
        }).Quantise([sand, low, high, shell]);
    }

    /// <summary>A portable wireless: a cream case, cloth over the speaker, a dial with a needle, two knobs.</summary>
    public static Canvas Wireless()
    {
        Rgba cream = C(0xCDBE9A), edge = C(0x7C5A38), cloth = C(0x8A6A48), weave = C(0x6E5238), dial = C(0xF0E2B4), ink = C(0x33302C), needle = C(0xB23A2C);
        Canvas canvas = new(S, S, cream);
        canvas.Rect(0, 0, S, 3, edge).Rect(0, 61, S, 3, edge).Rect(0, 0, 3, S, edge).Rect(61, 0, 3, S, edge);
        canvas.Rect(7, 22, 30, 34, cloth);
        canvas.Change((x, y, was) => x is >= 7 and < 37 && y is >= 22 and < 56 && (x + y) % 3 == 0 ? weave : was);
        canvas.Rect(7, 8, 50, 10, dial);
        for (int x = 10; x < 56; x += 5)
        {
            canvas.Rect(x, 9, 1, x % 2 == 0 ? 5 : 3, ink);
        }

        return canvas.Rect(35, 8, 2, 10, needle).Disc(48f, 31f, 6f, edge).Disc(48f, 31f, 4f, ink).Disc(48f, 48f, 6f, edge).Disc(48f, 48f, 4f, ink);
    }
}
