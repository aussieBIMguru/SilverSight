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

    /// <summary>A switchboard: a grey box with its door off, two rows of breakers and a yellow warning. Blown, it is black in the middle and the breakers hang.</summary>
    public static Canvas Switchboard(bool blown)
    {
        Rgba box = C(0x8C9094), light = C(0xB4B8BC), dark = C(0x4A4E54), inside = C(0x26282C), breaker = C(0xD8D4C8), on = C(0x3C9C50), red = C(0xC0382C), yellow = C(0xE8B830), soot = C(0x0C0A0A), ember = C(0xE86A24);
        Canvas canvas = new Canvas(S, S, box).Panel(0, 0, S, S, box, light, dark).Panel(6, 16, 52, 42, inside, dark, light);

        // The warning: a yellow plate with a black zigzag on it, the sort anybody reads.
        canvas.Rect(25, 3, 14, 11, yellow);
        foreach ((int x, int y) in ((int, int)[])[(33, 4), (32, 5), (31, 6), (30, 7), (31, 7), (32, 7), (33, 7), (32, 8), (31, 9), (30, 10), (30, 11)])
        {
            canvas.Rect(x, y, 2, 1, soot);
        }

        for (int row = 0; row < 2; row++)
        {
            for (int i = 0; i < 6; i++)
            {
                int x = 9 + i * 8, y = 20 + row * 19, drop = blown ? (i * 5 + row * 3) % 4 : 0;
                canvas.Panel(x, y + drop, 6, 14, breaker, light, dark);
                canvas.Rect(x + 2, y + drop + (blown ? 8 : 3), 2, 4, blown ? red : on);
            }
        }

        if (blown)
        {
            canvas.Change((x, y, was) =>
            {
                float dx = (x - 33f) / 25f, dy = (y - 35f) / 22f, far = MathF.Sqrt(dx * dx + dy * dy) + 0.3f * (Noise.Grain(x / 3, y / 3, S, 7011) - 0.5f);
                return far < 0.28f && (x + y) % 7 == 0 ? ember : far < 0.5f ? soot : far < 1f ? was.Mixed(soot, 0.65f * (1f - (far - 0.5f) * 2f) + 0.15f) : was;
            });
        }

        return canvas.Quantise([box, light, dark, inside, breaker, on, red, yellow, soot, ember, box.Mixed(soot, 0.4f), breaker.Mixed(soot, 0.5f), inside.Mixed(soot, 0.5f)]);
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
