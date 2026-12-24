using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A black-sand beach and the caverns behind it (CAVES): basalt, wet shingle, dark water, crystal, a
/// rockfall, the planks and ropes of a way across a chasm. All our own.
/// </summary>
internal static class CavePainters
{
    private const int S = 64;

    /// <summary>Cave wall: near-black basalt in rough upright columns, a little rust where water has run, paler on the faces that catch light.</summary>
    public static Canvas CaveRock()
    {
        Rgba rock = C(0x2C2E33), shade = C(0x1C1D21), crack = C(0x0C0C0E), rust = C(0x3A2C26), lit = C(0x40434A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Columns that wander: the crack between two is where a slow cloud, pushed sideways by x, crosses a line.
            float column = Noise.Stretched(x, y, S, 8, 32, 701), cross = Noise.Cloud(x, y, S, 16, 702);
            if (MathF.Abs(column - 0.5f) < 0.03f || MathF.Abs(cross - 0.33f) < 0.012f)
            {
                return crack;
            }

            float face = column * 0.5f + Noise.Cloud(x, y, S, 8, 703) * 0.5f;
            bool run = Noise.Stretched(x, y, S, 4, 32, 704) > 0.74f && cross > 0.5f;
            return run ? rust : face > 0.6f ? lit : face < 0.42f ? shade : rock;
        }).Quantise([rock, shade, crack, rust, lit]);
    }

    /// <summary>Cave floor: dark wet shingle, each stone a shade of its own, standing water in the hollows.</summary>
    public static Canvas CaveFloor()
    {
        Rgba stone = C(0x2A2C2E), dark = C(0x191A1C), wet = C(0x1E2A30), pale = C(0x3C3E40);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float hollow = Noise.Cloud(x, y, S, 16, 711);
            if (hollow < 0.3f)
            {
                return wet;
            }

            float pebble = Noise.Hash(x / 3, y / 2, 712);
            return pebble > 0.78f ? pale : pebble < 0.3f ? dark : stone;
        }).Quantise([stone, dark, wet, pale]);
    }

    /// <summary>Black sand: almost no colour, in long ripples the tide left, with a fleck of something that shines.</summary>
    public static Canvas BlackSand()
    {
        Rgba sand = C(0x24242A), trough = C(0x18181C), crest = C(0x303038), fleck = C(0x5A5A64);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int ripple = (y + (int)(Noise.Cloud(x, 0, S, 16, 721) * 10f)) % 8;
            if (Noise.Hash(x, y, 722) > 0.985f)
            {
                return fleck;
            }

            return ripple == 0 ? crest : ripple is 1 or 2 ? trough : Noise.Grain(x, y, S, 723) > 0.6f ? sand : sand.Scaled(0.9f);
        }).Quantise([sand, sand.Scaled(0.9f), trough, crest, fleck]);
    }

    /// <summary>Water in a sea cave: black-green, with thin lines of light where it moves.</summary>
    public static Canvas CaveWater()
    {
        Rgba water = C(0x12262A), deep = C(0x0A181C), glint = C(0x4E7A7C), swell = C(0x1C3438);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float body = Noise.Cloud(x, y, S, 16, 731);
            int ripple = (y + (int)(Noise.Cloud(x, 0, S, 16, 732) * 12f)) % 11;
            if (ripple == 0 && Noise.Hash(x / 6, y / 11, 733) > 0.5f)
            {
                return glint;
            }

            return body > 0.62f ? swell : body < 0.38f ? deep : water;
        }).Quantise([water, deep, glint, swell]);
    }

    /// <summary>
    /// Crystal: the faces of a prism, each an upright band of its own width and tone with a bright edge,
    /// cut across here and there where a face ends in a point. (It was diagonal stripes, and a wall of it
    /// read as wallpaper: R29.)
    /// </summary>
    public static Canvas Crystal()
    {
        Rgba deep = C(0x1E5660), body = C(0x3A959C), pale = C(0x8EDAD6), edge = C(0xE6FFF8), seam = C(0x103038);
        int[] widths = [7, 5, 9, 6, 11, 8, 5, 13];
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Which face, and how far across it.
            int face = 0, across = x;
            while (across >= widths[face])
            {
                across -= widths[face];
                face++;
            }

            if (across == 0)
            {
                return seam;
            }

            if (across == 1)
            {
                return edge;
            }

            // Each face is cut once, at its own height and slope: above the cut it is another tone.
            int cut = (int)(Noise.Hash(face, 1, 742) * S), slope = face % 2 == 0 ? 1 : -1;
            int line = ((y + slope * across * 2 - cut) % S + S) % S;
            if (line == 0)
            {
                return edge;
            }

            float tone = Noise.Hash(face, line < S / 2 ? 2 : 3, 741);
            Rgba flat = tone > 0.66f ? pale : tone < 0.3f ? deep : body;
            return across == widths[face] - 1 ? flat.Scaled(0.8f) : Noise.Grain(x, y, S, 743) > 0.86f ? flat.Scaled(1.12f) : flat;
        }).Quantise([deep, body, pale, edge, seam, deep.Scaled(0.8f), body.Scaled(0.8f), pale.Scaled(0.8f), body.Scaled(1.12f), pale.Scaled(1.12f), deep.Scaled(1.12f)]);
    }
    /// <summary>A rockfall: broken blocks of the same basalt jammed together, dust in the joints.</summary>
    public static Canvas Rockfall()
    {
        Rgba rock = C(0x34363A), shade = C(0x202226), gap = C(0x0A0A0C), dust = C(0x4A463E), lit = C(0x4A4D54);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Blocks: cells of uneven size from two hashes, each with a dark joint round it.
            int row = y / 11, inRow = y % 11;
            int shift = (int)(Noise.Hash(row, 0, 751) * 14f);
            int inBlock = (x + shift) % 16, block = (x + shift) / 16;
            if (inRow == 0 || inBlock == 0)
            {
                return gap;
            }

            if (inRow == 1 || inBlock == 1)
            {
                return dust;
            }

            float tone = Noise.Hash(block, row, 752);
            return tone > 0.66f ? lit : tone < 0.33f ? shade : Worn(rock, x, y, S, 8, 753, 0.1f);
        }).Quantise(Join(Ramp(rock, 3, 0.9f, 1.1f), [shade, gap, dust, lit]));
    }

    /// <summary>A rope rail, cut out: a post at each end of the tile and two ropes sagging between.</summary>
    public static Canvas RopeRail()
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        Rgba post = C(0x4A3A28), rope = C(0x8A7A56), knot = C(0x5E5238);
        canvas.Rect(0, 4, 3, S - 4, post).Rect(S - 3, 4, 3, S - 4, post);
        for (int x = 0; x < S; x++)
        {
            // Each rope hangs lowest in the middle of the span.
            float sag = 4f * (1f - MathF.Pow((x - S / 2f) / (S / 2f), 2f));
            foreach (int top in (int[])[8, 34])
            {
                int y = top + (int)sag;
                canvas[x, y] = x % 4 == 0 ? knot : rope;
                canvas[x, y + 1] = rope.Scaled(0.8f);
            }
        }

        return canvas.Quantise([post, rope, rope.Scaled(0.8f), knot]);
    }

    /// <summary>The deck of a way across: weathered planks laid side by side with dark between, a lashing every so often.</summary>
    public static Canvas BridgePlanks()
    {
        Rgba wood = C(0x4E4230), gap = C(0x0C0A08), lash = C(0x8A7A56);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int plank = y / 8, inPlank = y % 8;
            if (inPlank == 0)
            {
                return gap;
            }

            if (x % 32 is 2 or 3)
            {
                return lash;
            }

            return Worn(wood.Scaled(0.85f + Noise.Hash(plank, 0, 761) * 0.3f), x, y, S, 8, 762, 0.1f);
        }).Quantise(Join(Ramp(wood, 6, 0.7f, 1.25f), [gap, lash]));
    }

    /// <summary>Stalactites, cut out: a row of stone teeth hanging from the top edge, long and short.</summary>
    public static Canvas Stalactites()
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        Rgba rock = C(0x2C2E33), lit = C(0x44474E), shade = C(0x18191C);
        for (int tooth = 0; tooth < 7; tooth++)
        {
            int middle = 4 + tooth * 9, length = 18 + (int)(Noise.Hash(tooth, 0, 771) * 42f), half = 4;
            for (int y = 0; y < length; y++)
            {
                int wide = Math.Max(0, (int)(half * (1f - y / (float)length) + 0.5f));
                for (int dx = -wide; dx <= wide; dx++)
                {
                    canvas[(middle + dx + S) % S, y] = dx < 0 ? lit : dx == 0 ? rock : shade;
                }
            }
        }

        return canvas.Quantise([rock, lit, shade]);
    }

    /// <summary>A steel hatch set in rock: a riveted plate with a wheel at its middle and a stencilled number.</summary>
    public static Canvas HatchSteel()
    {
        Rgba steel = C(0x4A5258), dark = C(0x22282C), rivet = C(0x70787E), paint = C(0xB8A23A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(steel, x, y, S, 8, 781, 0.1f));
        canvas.Rect(0, 0, S, 2, dark).Rect(0, S - 2, S, 2, dark).Rect(0, 0, 2, S, dark).Rect(S - 2, 0, 2, S, dark);
        for (int i = 6; i < S; i += 10)
        {
            canvas.Rect(i, 4, 2, 2, rivet).Rect(i, S - 6, 2, 2, rivet).Rect(4, i, 2, 2, rivet).Rect(S - 6, i, 2, 2, rivet);
        }

        canvas.Disc(32f, 34f, 9f, dark).Disc(32f, 34f, 6.5f, steel).Disc(32f, 34f, 2f, rivet);
        canvas.Rect(26, 12, 3, 8, paint).Rect(32, 12, 6, 2, paint).Rect(32, 15, 6, 2, paint).Rect(32, 18, 6, 2, paint).Rect(36, 12, 2, 8, paint);
        return canvas.Quantise(Join(Ramp(steel, 5, 0.8f, 1.15f), [dark, rivet, paint]));
    }

    /// <summary>A manifest on a clipboard: ruled paper, typed lines, a column of ticks and one line ringed in red.</summary>
    public static Canvas Manifest()
    {
        Rgba board = C(0x4A3A28), paper = C(0xC8C0A4), ink = C(0x2A2A30), rule = C(0x9AA4A8), red = C(0x9A2A22), clip = C(0x70787E);
        Canvas canvas = new Canvas(S, S).Paint((_, _) => board);
        canvas.Rect(5, 6, S - 10, S - 10, paper).Rect(24, 2, 16, 6, clip);
        for (int line = 0; line < 9; line++)
        {
            int y = 14 + line * 5;
            canvas.Rect(8, y + 3, S - 16, 1, rule);
            canvas.Rect(10, y, 18 + (int)(Noise.Hash(line, 0, 791) * 16f), 2, ink).Rect(50, y, 3, 2, ink);
        }

        canvas.Rect(8, 32, S - 16, 1, red).Rect(8, 38, S - 16, 1, red).Rect(8, 32, 1, 7, red).Rect(S - 9, 32, 1, 7, red);
        return canvas.Quantise([board, paper, ink, rule, red, clip]);
    }
}
