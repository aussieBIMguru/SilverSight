using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>A grand hotel in red, black and gold (HOTEL, R70). All our own.</summary>
internal static class HotelPainters
{
    private const int S = 64;

    /// <summary>Red lacquer in tall panels, polished until the lamps lie in it, with a black frame and a thin line of gold inside that.</summary>
    public static Canvas Lacquer()
    {
        Rgba red = C(0x8E1F1A), deep = C(0x641410), shine = C(0xB43A2A), black = C(0x1E1614), gold = C(0xC89640);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int across = x % 32;
            return across is 0 or 31 || y is 0 or 63 ? black
                : across is 3 or 28 && y is >= 3 and <= 60 || y is 3 or 60 && across is >= 3 and <= 28 ? gold
                : across is < 3 or > 28 || y is < 3 or > 60 ? deep
                : across is 8 or 9 ? shine
                : Worn(red, x, y, S, 32, 7001, 0.06f);
        }).Quantise(Join(Ramp(red, 4, 0.9f, 1.08f), [deep, shine, black, gold]));
    }

    /// <summary>A lattice of gilded wood over black: squares, and a smaller square in every other one.</summary>
    public static Canvas Lattice()
    {
        Rgba gold = C(0xBC8A3C), light = C(0xE0B868), dark = C(0x6E4A1E), back = C(0x241412), glow = C(0x4A1C16);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int across = x % 16, down = y % 16;
            bool inner = (x / 16 + y / 16) % 2 == 0 && ((across is 5 or 11 && down is >= 5 and <= 11) || (down is 5 or 11 && across is >= 5 and <= 11));
            return across == 0 || down == 0 ? light
                : across == 1 || down == 1 ? gold
                : across == 2 || down == 2 ? dark
                : inner ? gold
                : across > 5 && across < 11 && down > 5 && down < 11 ? glow
                : back;
        }).Quantise([gold, light, dark, back, glow]);
    }

    /// <summary>A paper lantern's side: orange where the light is behind it and red to the edges, with the ribs showing through.</summary>
    public static Canvas Lantern()
    {
        Rgba hot = C(0xFFD890), paper = C(0xF0702C), edge = C(0xB02A1C), rib = C(0x8A2018);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float dx = (x - 31.5f) / 32f, dy = (y - 31.5f) / 32f, far = MathF.Sqrt(dx * dx + dy * dy);
            return y % 9 == 0 ? rib : far < 0.35f ? hot.Mixed(paper, far / 0.35f) : paper.Mixed(edge, Math.Clamp((far - 0.35f) / 0.75f, 0f, 1f));
        }).Quantise(Join([hot, paper, edge, rib], [hot.Mixed(paper, 0.35f), hot.Mixed(paper, 0.7f), paper.Mixed(edge, 0.33f), paper.Mixed(edge, 0.66f)]));
    }

    /// <summary>A banquet cloth: dark red, hanging in folds, with a border of gold keys along the top of it.</summary>
    public static Canvas Cloth()
    {
        Rgba red = C(0x7A1620), gold = C(0xC49A48);
        return new Canvas(S, S).Paint((x, y) =>
            y is 4 or 13 ? gold
            : y is > 4 and < 13 && (x % 8 == 0 || (y == 7 && x % 8 is >= 2 and <= 6) || (y == 10 && x % 8 is >= 0 and <= 4)) ? gold
            : red.Scaled(0.88f + 0.2f * MathF.Abs(MathF.Sin(x * MathF.PI / 8f)) + 0.05f * Noise.Grain(x, y, S, 7002))).Quantise(Join(Ramp(red, 6, 0.86f, 1.14f), [gold]));
    }
}
