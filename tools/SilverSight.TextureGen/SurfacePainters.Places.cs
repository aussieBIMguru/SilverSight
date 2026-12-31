using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// SURFACE's buildings and what is in them (R56, after the hostile review): the outposts looked like one long shipping container, their
// doors all said 13, and their bunk rooms were an underground station's.
internal static partial class SurfacePainters
{
    /// <summary>The west outpost's outside: red panels.</summary>
    public static Canvas OutpostRed() => Outpost(C(0x9A3E30), 5641);

    /// <summary>The east outpost's: ochre.</summary>
    public static Canvas OutpostOchre() => Outpost(C(0xB08436), 5642);

    /// <summary>The south outpost's: green.</summary>
    public static Canvas OutpostGreen() => Outpost(C(0x4A7A60), 5643);

    /// <summary>The figure by the first outpost's door.</summary>
    public static Canvas SignOutpost1() => Figure("010110010010111");

    /// <summary>By the second's.</summary>
    public static Canvas SignOutpost2() => Figure("111001111100111");

    /// <summary>By the third's.</summary>
    public static Canvas SignOutpost3() => Figure("111001111001111");

    /// <summary>An outpost's door: a pale steel hatch with a wheel, two hinges and a window the size of a hand. No number.</summary>
    public static Canvas HatchOutpost()
    {
        Rgba steel = C(0x8C98A0), dark = C(0x2A3238), rivet = C(0xB8C2C8), glass = C(0xE8C070), frost = C(0xD8E4EC);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y > 56 && Noise.Cloud(x, y, S, 8, 5645) > 0.42f ? frost : Worn(steel, x, y, S, 8, 5644, 0.08f));
        canvas.Rect(0, 0, S, 2, dark).Rect(0, 0, 2, S, dark).Rect(S - 2, 0, 2, S, dark);
        for (int i = 6; i < S; i += 10)
        {
            canvas.Rect(i, 4, 2, 2, rivet).Rect(4, i, 2, 2, rivet).Rect(S - 6, i, 2, 2, rivet);
        }

        canvas.Rect(2, 14, 7, 5, dark).Rect(2, 44, 7, 5, dark);
        canvas.Rect(23, 10, 18, 12, dark).Rect(25, 12, 14, 8, glass).Rect(25, 12, 14, 1, frost);
        canvas.Disc(32f, 38f, 9f, dark).Disc(32f, 38f, 6.5f, steel).Rect(24, 37, 17, 2, dark).Rect(31, 30, 2, 17, dark).Disc(32f, 38f, 2.4f, rivet);
        return canvas.Quantise(Join(Ramp(steel, 5, 0.8f, 1.15f), [dark, rivet, glass, frost]));
    }

    /// <summary>The inside of a hut somebody lives in: narrow painted boards, cream gone yellow. Tiles both ways.</summary>
    public static Canvas HutBoards()
    {
        Rgba cream = C(0xC0B494), joint = C(0x7E7258), knot = C(0x9A8C6C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int board = x / 8;
            Rgba colour = cream.Scaled(0.92f + 0.12f * Noise.Hash(board, 0, 5646) + 0.06f * Noise.Stretched(x, y, S, 2, 16, 5647));
            return x % 8 == 0 ? joint : x % 8 == 1 ? cream.Scaled(1.1f) : Noise.Grain(x, y, S, 5648) > 0.988f ? knot : colour;
        }).Quantise(Join(Ramp(cream, 5, 0.86f, 1.12f), [joint, knot]));
    }

    /// <summary>A cliff of old ice: pale, in thick leaning bands, with blue in its cracks and snow on its ledges. Tiles both ways.</summary>
    public static Canvas IceCliff()
    {
        Rgba ice = C(0x9CBCD0), blue = C(0x5C88A8), snow = C(0xE4EEF4), deep = C(0x3E6484);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float band = Noise.Stretched(x, y, S, 32, 8, 5651), crack = MathF.Abs(Noise.Cloud(x, y, S, 32, 5652) - 0.5f);
            if (crack < 0.012f)
            {
                return deep;
            }

            Rgba colour = band > 0.72f ? snow : blue.Mixed(ice, Math.Clamp(band * 1.9f - 0.1f, 0f, 1f));
            return colour.Scaled(0.94f + 0.1f * Noise.Hash(x / 2, y, 5653));
        }).Quantise(Join(Ramp(ice, 5, 0.7f, 1.12f), [blue, blue.Scaled(1.15f), snow, snow.Scaled(0.94f), deep]));
    }

    /// <summary>Stores for a winter: boxes, tins and sacks on two deep shelves, with room between them. Tiles both ways.</summary>
    public static Canvas ShelfStores()
    {
        Rgba card = C(0xA88454), tape = C(0xD0B888), tin = C(0x98A4A8), label = C(0xB04838), sack = C(0x8A8468), olive = C(0x5E6A48), shelf = C(0x6E767A), back = C(0x24282A);
        Canvas canvas = new Canvas(S, S).Paint((_, _) => back);
        for (int row = 0; row < 2; row++)
        {
            int foot = row * 32 + 28;
            canvas.Rect(0, foot, S, 4, shelf).Rect(0, foot, S, 1, shelf.Scaled(1.3f));

            // A box, three tins, a sack and an ammunition case, and the other way about below.
            int box = row == 0 ? 2 : 38, tins = row == 0 ? 24 : 2, bag = row == 0 ? 44 : 20;
            canvas.Rect(box, foot - 17, 18, 17, card).Rect(box + 8, foot - 17, 2, 17, tape).Rect(box, foot - 17, 18, 1, card.Scaled(1.2f)).Rect(box + 2, foot - 7, 5, 3, back);
            for (int i = 0; i < 3; i++)
            {
                canvas.Rect(tins + i * 6, foot - 9, 5, 9, tin).Rect(tins + i * 6, foot - 6, 5, 3, label).Rect(tins + i * 6, foot - 9, 5, 1, tin.Scaled(1.2f));
            }

            if (row == 0)
            {
                canvas.Rect(bag, foot - 12, 16, 12, sack).Rect(bag + 2, foot - 15, 12, 3, sack.Scaled(0.85f)).Rect(bag + 4, foot - 8, 8, 1, back);
            }
            else
            {
                canvas.Rect(bag, foot - 10, 16, 10, olive).Rect(bag, foot - 10, 16, 2, olive.Scaled(1.25f)).Rect(bag + 6, foot - 7, 4, 2, tape);
            }
        }

        return canvas.Quantise([card, card.Scaled(1.2f), tape, tin, tin.Scaled(1.2f), label, sack, sack.Scaled(0.85f), olive, olive.Scaled(1.25f), shelf, shelf.Scaled(1.3f), back]);
    }

    /// <summary>The Meridian's helicopters on the ice: grey over white in hard-edged patches, and the lines where the plates meet.</summary>
    public static Canvas HeliSkinArctic()
    {
        Rgba white = C(0xC4CED6), grey = C(0x7E8C98), line = C(0x4A545E), pale = C(0xE4EAEE);
        return new Canvas(S, S).Paint((x, y) =>
            x % 32 == 0 || y % 32 == 0 ? line : (x % 32 == 2 || y % 32 == 2) && (x + y) % 6 == 0 ? pale : Noise.Cloud(x, y, S, 32, 5655) > 0.54f ? grey : white).Quantise([white, grey, line, pale]);
    }

    /// <summary>The departures board in a control room that has nothing to control: six ruled rows under a heading, and not a word in any.</summary>
    public static Canvas BoardNoDepartures()
    {
        Rgba board = C(0x1C2A24), frame = C(0x8A929A), rule = C(0x4A6258), chalk = C(0xC8D4CC), smear = C(0x2C3E36);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Noise.Stretched(x, y, S, 32, 4, 5656) > 0.66f ? smear : board);
        canvas.Rect(0, 0, S, 3, frame).Rect(0, S - 3, S, 3, frame).Rect(0, 0, 3, S, frame).Rect(S - 3, 0, 3, S, frame);
        for (int i = 0; i < 9; i++)
        {
            canvas.Rect(8 + i * 5 + (i > 5 ? 4 : 0), 7, 3, 4, chalk);
        }

        for (int y = 16; y < 58; y += 7)
        {
            canvas.Rect(6, y, 52, 1, rule);
        }

        return canvas.Rect(20, 13, 1, 46, rule).Rect(42, 13, 1, 46, rule).Quantise([board, frame, rule, chalk, smear]);
    }

    /// <summary>A leaf of a silo's doors: thick grey plate in four panels, a rib round each and a bolt in every corner. Tiles both ways.</summary>
    public static Canvas SiloLeaf()
    {
        Rgba plate = C(0x646C74), rib = C(0x343A42), lit = C(0x949CA4), bolt = C(0xB4BABE);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x % 32 is 0 or 31 || y % 32 is 0 or 31 ? rib : x % 32 == 1 || y % 32 == 1 ? lit : Worn(plate, x, y, S, 16, 5657, 0.1f));
        for (int i = 0; i < 16; i++)
        {
            canvas.Rect(4 + i % 4 / 2 * 32 + i % 2 * 22, 4 + i / 8 * 32 + i / 4 % 2 * 22, 2, 2, bolt);
        }

        return canvas.Quantise(Join(Ramp(plate, 5, 0.82f, 1.14f), [rib, lit, bolt]));
    }

    /// <summary>What is over an open silo: the noon sky as it is here, deep blue, a few stars, and a green curtain across it.</summary>
    public static Canvas ShaftSky()
    {
        Rgba night = C(0x16244C), dusk = C(0x3A4C78), green = C(0x48C890), star = C(0xE8F0FF);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float bend = 30f + 7f * MathF.Sin(x * 0.11f) + 3f * MathF.Sin(x * 0.27f), off = y - bend, glow = off is > 0f and < 4f ? 1f : off is <= 0f and > -20f ? 1f + off / 20f : 0f;
            Rgba sky = night.Mixed(dusk, y / (float)S);
            return glow <= 0f && Noise.Grain(x, y, S, 5658) > 0.99f ? star : sky.Mixed(green, glow * 0.7f);
        }).Quantise([night, night.Mixed(dusk, 0.5f), dusk, night.Mixed(green, 0.25f), night.Mixed(green, 0.45f), night.Mixed(green, 0.7f), star]);
    }

    /// <summary>A long hut's outside: painted panels two metres wide with a batten over each joint, a rail along the middle, and frost at the edges.</summary>
    private static Canvas Outpost(Rgba paint, int seed)
    {
        Rgba joint = paint.Scaled(0.45f), lit = paint.Scaled(1.3f), frost = C(0xC4D4E0), bolt = C(0xA8B0B4);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int across = x % 32, down = y % 32;
            bool batten = across is 0 or 3;
            if (batten || down == 0)
            {
                return joint;
            }

            if (across is 1 or 2)
            {
                return down % 10 == 5 ? bolt : lit;
            }

            float rime = Noise.Cloud(x, y, S, 16, seed + 100);
            return rime > 0.74f || (down < 4 && rime > 0.5f) ? frost : Worn(paint, x, y, S, 16, seed, 0.09f);
        }).Quantise(Join(Ramp(paint, 5, 0.78f, 1.15f), [joint, lit, frost, bolt]));
    }

    /// <summary>One figure, black on white with a black edge, to be read from across the lake. Three dots by five.</summary>
    private static Canvas Figure(string dots)
    {
        Rgba white = C(0xE8ECEC), black = C(0x16181C);
        Canvas canvas = new(32, 32, white);
        canvas.Rect(0, 0, 32, 2, black).Rect(0, 30, 32, 2, black).Rect(0, 0, 2, 32, black).Rect(30, 0, 2, 32, black);
        for (int i = 0; i < dots.Length; i++)
        {
            if (dots[i] == '1')
            {
                canvas.Rect(9 + i % 3 * 5, 4 + i / 3 * 5, 5, 5, black);
            }
        }

        return canvas.Quantise([white, black]);
    }
}
