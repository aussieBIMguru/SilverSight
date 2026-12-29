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

    /// <summary>The inside of a beach cabin: boards laid across, painted white some years ago, the salt getting at them.</summary>
    public static Canvas Boards()
    {
        Rgba white = C(0xC8C2AE), worn = C(0xAEA58C), bare = C(0x8E7A5C), seam = C(0x6E6450), light = C(0xDAD6C6);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int board = y / 8, down = y % 8;
            if (down == 7 || (x + board * 23) % S == 0)
            {
                return seam;
            }

            float wear = Noise.Cloud(x, y, S, 16, 5311) + (Noise.Grain(x, y, S, 5312) - 0.5f) * 0.5f;
            return down == 0 ? light : wear > 0.86f ? bare : wear > 0.66f ? worn : white;
        }).Quantise([white, worn, bare, seam, light]);
    }

    /// <summary>A window with the sea in it, late in the day: a palm leaning across one side.</summary>
    public static Canvas WindowSea()
    {
        Rgba high = C(0x7E9CC4), low = C(0xF2C68E), sea = C(0x2E8494), glint = C(0x7CC4C8), sand = C(0xDCC08C), palm = C(0x2C4A2A), bar = C(0xE8E2D0), frame = C(0x7C6240);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y > 52 ? sand : y > 35 ? (Noise.Hash(x / 5, y, 5321) > 0.88f ? glint : sea) : high.Mixed(low, Math.Clamp(y / 35f, 0f, 1f)));
        for (int y = 14; y < 56; y++)
        {
            canvas.Rect(50 - (56 - y) / 6, y, 2, 1, palm);
        }

        foreach ((int dx, int dy) in ((int, int)[])[(-11, 5), (-8, -3), (-1, -6), (6, -4), (9, 4)])
        {
            for (int i = 0; i <= 12; i++)
            {
                float along = i / 12f;
                canvas.Rect(43 + (int)(dx * along), 14 + (int)(dy * along + 5f * along * along), 2, 2, palm);
            }
        }

        canvas.Rect(0, 0, S, 3, frame).Rect(0, S - 3, S, 3, frame).Rect(0, 0, 3, S, frame).Rect(S - 3, 0, 3, S, frame);
        canvas.Rect(31, 3, 2, S - 6, bar).Rect(3, 31, S - 6, 2, bar);
        return canvas.Quantise([high, high.Mixed(low, 0.33f), high.Mixed(low, 0.66f), low, sea, glint, sand, palm, bar, frame]);
    }

    /// <summary>The same window from outside: glass with the evening in it between two green shutters.</summary>
    public static Canvas Shutters()
    {
        Rgba green = C(0x3E6A58), slat = C(0x2E5044), glass = C(0x4A5A6A), shine = C(0xE0B684), bar = C(0xD8D2C0);
        return new Canvas(S, S).Paint((x, y) =>
            x is < 16 or >= 48 ? (x % 48 is 0 or 15 || y is < 3 or > 60 ? green : y % 4 == 0 ? slat : green)
            : x is 16 or 17 or 46 or 47 or 31 or 32 || y is < 3 or > 60 or 31 or 32 ? bar
            : (x + y) % 40 < 9 ? shine : glass).Quantise([green, slat, glass, shine, bar]);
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
