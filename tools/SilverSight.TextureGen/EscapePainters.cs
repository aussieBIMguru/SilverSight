using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>ESCAPE (R54): an old castle in the snow, and the road away from it.</summary>
internal static class EscapePainters
{
    private const int S = 64;

    /// <summary>One pine by itself, cut out: tiers of boughs, each bent under its own snow.</summary>
    public static Canvas PineSnow()
    {
        Rgba fir = C(0x18241F), bough = C(0x2A3B33), shade = C(0x7C8C9C), snow = C(0xC4D0DA), trunk = C(0x2A211B);
        Canvas canvas = new(S, S, Rgba.Clear);
        canvas.Rect(30, 54, 4, 10, trunk);
        for (int y = 1; y < 58; y++)
        {
            for (int x = 0; x < S; x++)
            {
                // Each tier is wider than the one above, and droops: its edge is lower than its middle.
                int away = Math.Abs(x - 32), row = y - away / 4;
                if (row < 0)
                {
                    continue;
                }

                int tier = row / 9, into = row % 9;
                float width = 2.5f + tier * 3.4f + into * 0.75f + Noise.Hash(tier, x / 3, 701) * 2.2f;
                if (away > width || tier > 5)
                {
                    continue;
                }

                bool lies = into < 3 && Noise.Hash(x / 2, tier, 702) > 0.22f;
                canvas[x, y] = lies ? (into == 0 ? snow : shade) : Noise.Cloud(x, y, S, 8, 703) > 0.55f ? bough : fir;
            }
        }

        return canvas.Quantise([fir, bough, shade, snow, trunk]);
    }

    /// <summary>The garrison's coat: a green alpine wool, a fleece collar, toggles down the front and a pale belt.</summary>
    public static Canvas CoatAlpine()
    {
        Rgba wool = C(0x2F4A44), fleece = C(0xC8BC9C), toggle = C(0x8A6A3A), belt = C(0x9C9078);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(wool, x, y, 32, 8, 711, 0.14f).Scaled(x is 15 or 16 ? 0.72f : 1f));
        for (int y = 0; y < 7; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                // The collar comes to a point under the chin.
                if (y < 3 || Math.Abs(x - 15.5f) < 7f - y)
                {
                    canvas[x, y] = fleece.Scaled(0.82f + Noise.Hash(x, y, 712) * 0.3f);
                }
            }
        }

        canvas.Rect(0, 21, 32, 3, belt).Rect(14, 20, 4, 5, toggle);
        foreach (int y in (int[])[9, 14, 27])
        {
            canvas.Rect(12, y, 8, 1, toggle);
        }

        return canvas.Quantise(Join(Ramp(wool, 5, 0.65f, 1.2f), Ramp(fleece, 3, 0.8f, 1.12f), [toggle, belt]));
    }

    /// <summary>The same wool, for its sleeves and its back.</summary>
    public static Canvas ClothAlpine() => new Canvas(32, 32).Paint((x, y) => Worn(C(0x2F4A44), x, y, 32, 8, 713, 0.14f)).Quantise(Ramp(C(0x2F4A44), 5, 0.75f, 1.2f));

    /// <summary>The front of their hat: green felt with fleece turned up over the brow, and a small round badge cut by a line.</summary>
    public static Canvas CapAlpine()
    {
        Rgba felt = C(0x2B423C), fleece = C(0xC8BC9C), badge = C(0xB0A070);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => y > 13 ? fleece.Scaled(0.8f + Noise.Hash(x, y, 714) * 0.32f) : Worn(felt, x, y, 32, 4, 715, 0.2f));
        canvas.Disc(15.5f, 18f, 4f, badge).Rect(12, 18, 8, 1, felt);
        return canvas.Quantise(Join(Ramp(felt, 4, 0.7f, 1.25f), Ramp(fleece, 3, 0.8f, 1.12f), [badge]));
    }

    /// <summary>A door of oak planks a hand thick, strapped with iron and studded.</summary>
    public static Canvas DoorOak()
    {
        Rgba oak = C(0x5E4229), gap = C(0x20160F), iron = C(0x2A2C30), stud = C(0x6A6E74);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x % 11 == 0 ? gap : oak.Scaled(0.7f + Noise.Stretched(x, y, S, 2, 32, 716 + x / 11) * 0.55f));
        foreach (int y in (int[])[9, 30, 51])
        {
            canvas.Rect(0, y, S, 5, iron);
            for (int x = 5; x < S; x += 11)
            {
                canvas.Rect(x, y + 1, 2, 2, stud);
            }
        }

        canvas.Rect(0, 0, 2, S, gap).Rect(S - 2, 0, 2, S, gap).Rect(50, 37, 6, 9, iron).Disc(53f, 41f, 2.4f, stud).Disc(53f, 41f, 1.2f, gap);
        return canvas.Quantise(Join(Ramp(oak, 5, 0.65f, 1.25f), [gap, iron, stud]));
    }

    /// <summary>A row of coats hung to dry, cut out: green wool and grey, sleeves down, a hat on a peg here and there.</summary>
    public static Canvas CoatRail()
    {
        Rgba green = C(0x2F4A44), grey = C(0x565E64), fleece = C(0xC0B494), peg = C(0x3A2A1C);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int i = 0; i < 4; i++)
        {
            Rgba wool = i == 2 ? grey : green;
            int middle = 8 + i * 16, hem = 54 + i * 3 % 7;
            for (int y = 4; y < hem; y++)
            {
                float half = y < 9 ? 2f + (y - 4) * 0.8f : 6f + (y - 9) * 0.03f;
                for (int x = middle - (int)half; x <= middle + (int)half; x++)
                {
                    canvas[x & 63, y] = y < 9 ? fleece : x == middle || Math.Abs(x - middle) == 5 ? wool.Scaled(0.6f) : wool.Scaled(0.82f + Noise.Hash(x, y / 6, 717) * 0.3f);
                }
            }
        }

        canvas.Rect(0, 1, S, 3, peg);
        return canvas.Quantise(Join(Ramp(green, 3, 0.6f, 1.12f), Ramp(grey, 3, 0.6f, 1.12f), [fleece, peg]));
    }

    /// <summary>Old oak beams side by side: a ceiling, or the top of a table nobody has moved in a hundred years.</summary>
    public static Canvas OakBeams()
    {
        Rgba oak = C(0x4A3524), dark = C(0x2C1F16), light = C(0x65492F);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int along = x % 16;
            float grain = Noise.Stretched(x, y, S, 4, 32, 704 + x / 16);
            Rgba colour = dark.Mixed(oak, Math.Clamp(grain * 1.6f, 0f, 1f));
            colour = Noise.Grain(x, y, S, 705) > 0.93f ? light : colour;
            return along == 0 ? dark.Scaled(0.55f) : along == 1 ? light : along == 15 ? dark : colour;
        }).Quantise([dark.Scaled(0.55f), dark, oak, light, oak.Scaled(0.85f)]);
    }
}
