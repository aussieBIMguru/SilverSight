using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// What stands about in the streets, the park and on the roof (STREETS, R42).
internal static partial class StreetsPainters
{
    /// <summary>A park's edge: black railings before a shrubbery, and the round crowns of planes before a dim wall. Tiles along.</summary>
    public static Canvas ParkTrees()
    {
        Rgba leaf = C(0x27351F), lit = C(0x3A4A2A), deep = C(0x141C12), trunk = C(0x2C261E), iron = C(0x0C0E10), wall = C(0x34322F);
        (float X, float Y, float Radius)[] crowns = [(10f, 16f, 13f), (28f, 11f, 10f), (46f, 17f, 14f), (60f, 12f, 9f)];
        Canvas canvas = new(S, S, wall);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float clump = Noise.Cloud(x, y, S, 5, 4320) * 0.6f + Noise.Grain(x, y, S, 4321) * 0.4f;
                bool crown = false;
                foreach ((float cx, float cy, float radius) in crowns)
                {
                    float away = Math.Min(Math.Abs(x - cx), S - Math.Abs(x - cx));
                    crown |= away * away + (y - cy) * (y - cy) < radius * radius * (0.8f + 0.4f * clump);
                }

                if (crown || y > 30)
                {
                    canvas[x, y] = clump > 0.62f ? lit : clump < 0.36f || (y > 30 && y < 40) ? deep : leaf;
                }
            }
        }

        canvas.Rect(9, 26, 3, 12, trunk).Rect(45, 28, 3, 10, trunk);
        for (int x = 1; x < S; x += 4)
        {
            canvas.Rect(x, 40, 1, S - 40, iron);
        }

        canvas.Rect(0, 42, S, 1, iron).Rect(0, 60, S, 2, iron);
        return canvas.Quantise([leaf, lit, deep, trunk, iron, wall]);
    }

    /// <summary>A small car's body along its length, as tall as it is: a door's line, a dull chrome strip. Tiles along.</summary>
    public static Canvas CarSide()
    {
        Rgba paint = C(0x3E5648), light = C(0x5C7864), dark = C(0x1C2420), chrome = C(0x8A8E8C);
        return new Canvas(S, S).Paint((x, y) => y < 5 ? light : y > 50 || x == 0 ? dark : y == 22 ? chrome : Worn(paint, x, y, S, 8, 4340, 0.06f))
            .Quantise(Join(Ramp(paint, 3, 0.92f, 1.08f), [light, dark, chrome]));
    }

    /// <summary>The glass round a car's cabin, with its pillars, and the paint of the roof over it. Tiles along.</summary>
    public static Canvas CarCabin()
    {
        Rgba paint = C(0x3E5648), glass = C(0x1C262C), shine = C(0x43535C);
        return new Canvas(S, S).Paint((x, y) => y < 8 || x % 32 < 4 ? paint : (x + y) % 40 < 5 ? shine : glass).Quantise([paint, glass, shine]);
    }

    /// <summary>A plane tree's crown, thin and yellowing. Tiles.</summary>
    public static Canvas LeavesPlane()
    {
        Rgba leaf = C(0x3C4A28), turned = C(0x7A6A2C), deep = C(0x1A2214);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float clump = Noise.Cloud(x, y, S, 6, 4322) * 0.5f + Noise.Grain(x, y, S, 4323) * 0.5f;
            return clump > 0.66f ? turned : clump < 0.38f ? deep : leaf.Scaled(0.9f + 0.25f * Noise.Cloud(x, y, S, 16, 4324));
        }).Quantise(Join(Ramp(leaf, 3, 0.9f, 1.15f), [turned, deep]));
    }

    /// <summary>A street telephone box, any side: a frame of small panes, a lit strip along the top.</summary>
    public static Canvas PhoneBox()
    {
        Rgba paint = C(0x8E2A24), dark = C(0x4E1614), pane = C(0x2C3A40), shine = C(0x66787E), strip = C(0xE0D8B0);
        Canvas canvas = new(S, S, paint);
        canvas.Rect(8, 3, 48, 6, strip).Rect(0, 11, S, 1, dark).Rect(0, 0, 2, S, dark).Rect(62, 0, 2, S, dark);
        for (int row = 0; row < 6; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                canvas.Rect(8 + column * 17, 14 + row * 7, 14, 5, (row + column) % 4 == 0 ? shine : pane);
            }
        }

        canvas.Rect(4, 57, 56, 5, dark);
        return canvas.Quantise([paint, dark, pane, shine, strip]);
    }

    /// <summary>Fruit and vegetables in boxes, from above. Tiles.</summary>
    public static Canvas Produce()
    {
        Rgba[] goods = [C(0xB84A28), C(0x6A8A34), C(0xC8A038), C(0x7A3A50)];
        Rgba wood = C(0x6A5030), dark = C(0x2A2018);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int box = x / 16 + y / 32 * 2 + (y / 32);
            bool edge = x % 16 == 0 || y % 32 == 0;
            float round = MathF.Sin(x * 1.6f) * MathF.Sin(y * 1.6f);
            return edge ? wood : round < -0.35f ? dark : goods[box % goods.Length].Scaled(round > 0.4f ? 1.2f : 1f);
        }).Quantise(Join([.. goods, .. goods.Select(one => one.Scaled(1.2f))], [wood, dark]));
    }

    /// <summary>Shelves of small bottles and packets. Tiles.</summary>
    public static Canvas ShelfGoods()
    {
        Rgba[] goods = [C(0xC8C4B4), C(0x4A7A8A), C(0xB06A3A), C(0x5A7A44), C(0x9A3A3A)];
        Rgba shelf = C(0x8A7A5C), back = C(0x2A2620);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 16, down = y % 16, item = x / 5;
            int tall = 5 + (int)(Noise.Hash(item, row, 4325) * 7f);
            return down > 13 ? shelf : x % 5 == 4 || down < 14 - tall ? back : goods[(int)(Noise.Hash(item, row, 4326) * goods.Length)];
        }).Quantise([.. goods, shelf, back]);
    }

    /// <summary>A chemist's shelves: brown and green bottles with necks and labels, and white boxes with a cross, with room between them. Tiles.</summary>
    public static Canvas ShelfMedicine()
    {
        Rgba brown = C(0x6A3E1E), green = C(0x3E6A50), label = C(0xD0CCB8), box = C(0xBCC0BC), cross = C(0x2E8A50), stopper = C(0x9A948A), shelf = C(0xA8A89C), back = C(0x3A4440);
        Canvas canvas = new Canvas(S, S).Paint((_, _) => back);
        for (int row = 0; row < 2; row++)
        {
            int foot = row * 32 + 28;
            canvas.Rect(0, foot, S, 4, shelf);
            for (int place = 0; place < 4; place++)
            {
                int x = place * 16 + 2;
                if (Noise.Hash(place, row, 4331) < 0.4f)
                {
                    canvas.Rect(x, foot - 11, 12, 11, box).Rect(x + 5, foot - 9, 2, 7, cross).Rect(x + 3, foot - 6, 6, 2, cross);
                    continue;
                }

                // Two bottles side by side, one taller.
                Rgba glass = Noise.Hash(place, row, 4332) < 0.6f ? brown : green;
                canvas.Rect(x, foot - 14, 6, 14, glass).Rect(x + 2, foot - 19, 2, 5, glass).Rect(x + 1, foot - 21, 4, 2, stopper).Rect(x, foot - 9, 6, 5, label);
                canvas.Rect(x + 7, foot - 9, 5, 9, glass).Rect(x + 8, foot - 12, 3, 3, stopper).Rect(x + 7, foot - 6, 5, 3, label);
            }
        }

        return canvas.Quantise([brown, green, label, box, cross, stopper, shelf, back]);
    }

    /// <summary>A crossing's stripes over the wet road. Tiles along.</summary>
    public static Canvas Zebra()
    {
        Rgba paint = C(0xA8ACA8), road = C(0x24282C);
        return new Canvas(S, S).Paint((x, y) => x % 32 < 16 ? Worn(paint, x, y, S, 8, 4327, 0.16f) : Worn(road, x, y, S, 8, 4328, 0.1f))
            .Quantise(Join(Ramp(paint, 3, 0.8f, 1.05f), Ramp(road, 2, 0.9f, 1.1f)));
    }

    /// <summary>A helicopter's landing mark: a yellow ring and a white H on roofing felt.</summary>
    public static Canvas HelipadMark()
    {
        Rgba felt = C(0x2E3032), ring = C(0xC8A030), white = C(0xC4C4BC);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(felt, x, y, S, 8, 4329, 0.1f));
        canvas.Disc(32f, 32f, 30f, ring).Disc(32f, 32f, 26f, felt);
        canvas.Rect(20, 16, 6, 32, white).Rect(38, 16, 6, 32, white).Rect(26, 29, 12, 6, white);
        return canvas.Quantise(Join(Ramp(felt, 3, 0.9f, 1.1f), [ring, white]));
    }

    /// <summary>A helicopter's side: dark blue, a pale line along it, a door with a window. Tiles along.</summary>
    public static Canvas HeliSide()
    {
        Rgba blue = C(0x26384E), pale = C(0xB8BCB8), seam = C(0x141E2A), glass = C(0x5A7280);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y is > 38 and < 43 ? pale : Worn(blue, x, y, S, 8, 4330, 0.06f).Scaled(y < 6 ? 1.2f : 1f));
        canvas.Rect(14, 6, 36, 1, seam).Rect(14, 6, 1, 52, seam).Rect(49, 6, 1, 52, seam).Rect(18, 10, 28, 18, seam).Rect(19, 11, 26, 16, glass);
        return canvas.Quantise(Join(Ramp(blue, 4, 0.9f, 1.25f), [pale, seam, glass]));
    }

    /// <summary>The green iron of a bandstand. Tiles.</summary>
    public static Canvas IronGreen()
    {
        Rgba green = C(0x2E5240);
        return new Canvas(S, S).Paint((x, y) => Worn(green, x, y, S, 8, 4331, 0.1f).Scaled(y % 16 == 0 ? 0.7f : x % 32 == 0 ? 1.2f : 1f)).Quantise(Ramp(green, 6, 0.65f, 1.25f));
    }

    /// <summary>The front pages on a news stand, no word of them to be read. Tiles along.</summary>
    public static Canvas NewsRack()
    {
        Rgba paper = C(0xC4C0B0), ink = C(0x2C2C2C), grey = C(0x7C7C78), red = C(0xA03028), wood = C(0x4A3624);
        Canvas canvas = new(S, S, wood);
        for (int row = 0; row < 2; row++)
        {
            for (int column = 0; column < 3; column++)
            {
                int x = 2 + column * 21, y = 4 + row * 31;
                canvas.Rect(x, y, 18, 26, paper).Rect(x + 1, y + 2, 16, 3, (row + column) % 3 == 0 ? red : ink).Rect(x + 2, y + 8, 8, 8, grey);
                for (int line = 0; line < 8; line++)
                {
                    canvas.Rect(x + (line < 4 ? 11 : 2), y + 8 + line * 2, line < 4 ? 5 : 14, 1, grey);
                }
            }
        }

        return canvas.Quantise([paper, ink, grey, red, wood]);
    }
}