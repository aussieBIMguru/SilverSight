using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>What TRIAL's rooms are hung with (R47): Quill's plywood men, his board of times, his pictures, and a door that is a picture too.</summary>
internal static class TrialSigns
{
    private const int S = 64;

    /// <summary>The board in the hall: a name and a time in chalk, and room for another under it. All in the top half: the board is twice as wide as it is high.</summary>
    public static Canvas TimeBoard()
    {
        Rgba slate = C(0x1E2A26), smear = C(0x2A3833), chalk = C(0xDCDCD0), pale = C(0x8A948C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Noise.Hash(x / 6, y / 3, 4701) > 0.75f ? smear : slate);
        RaidPainters.Word(canvas, "BEST TIME", 14, 2, 1, pale);
        RaidPainters.Word(canvas, "SPARROW", 6, 9, 1, chalk);
        RaidPainters.Word(canvas, "4:30", 42, 9, 1, chalk);
        canvas.Rect(6, 16, 52, 1, pale);
        RaidPainters.Word(canvas, "EAGLET", 6, 19, 1, chalk);
        RaidPainters.Word(canvas, "?", 48, 19, 1, chalk);
        RaidPainters.Word(canvas, "PEMBERTON", 6, 28, 1, pale);
        RaidPainters.Word(canvas, "FELL", 45, 28, 1, pale);
        return canvas.Quantise([slate, smear, chalk, pale]);
    }

    /// <summary>A plywood man from the neck down, one to each half of the texture: a coat, a mark on it, a belt, and the grain showing where the paint has worn.</summary>
    /// <param name="coat">The colour of his coat.</param>
    /// <param name="medals">True for one who has given himself medals.</param>
    public static Canvas BoardBody(int coat, bool medals)
    {
        Rgba cloth = C(coat), dark = cloth.Scaled(0.6f), light = cloth.Scaled(1.35f), ply = C(0xB08A58), belt = C(0x181410), brass = C(0xD0A848), shirt = C(0xD8D4C4);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Noise.Hash(x / 2, y / 5, 4702) > 0.985f ? ply : cloth);
        for (int at = 0; at < S; at += 32)
        {
            for (int y = 0; y < 16; y++)
            {
                int half = Math.Max(0, 6 - y / 2);
                canvas.Rect(at + 14 - half, y, half * 2, 1, shirt).Rect(at + 13 - half, y, 1, 1, light).Rect(at + 14 + half, y, 1, 1, light);
            }

            canvas.Rect(at, 0, 1, S, ply).Rect(at + 27, 0, 1, S, ply).Rect(at + 5, 10, 1, 24, dark).Rect(at + 22, 10, 1, 24, dark);
            canvas.Rect(at + 1, 34, 26, 3, belt).Rect(at + 12, 34, 4, 3, brass).Rect(at + 14, 38, 1, 26, dark);
            // The Meridian's mark, a circle cut by one line: something to aim off from.
            canvas.Disc(at + 9f, 21f, 3.4f, shirt).Disc(at + 9f, 21f, 2.2f, cloth).Rect(at + 5, 21, 9, 1, shirt);
            for (int i = 0; medals && i < 3; i++)
            {
                canvas.Rect(at + 17 + i * 2, 14, 1, 3, brass);
            }
        }

        return canvas.Quantise([cloth, dark, light, ply, belt, brass, shirt]);
    }

    /// <summary>A plywood man's face, as Quill thinks of the Meridian: 1 has a moustache, 2 an eyeglass, 3 dark glasses, 4 a great many teeth.</summary>
    public static Canvas BoardFace(int which)
    {
        const int size = 32;
        Rgba skin = C(0xD8A878), ink = C(0x201814), white = C(0xECE6D8), red = C(0xB83428), ply = C(0xB08A58), hair = which == 4 ? C(0x8A3A20) : C(0x2A2420), brass = C(0xD0A848);
        Canvas canvas = new(size, size, skin);
        canvas.Rect(0, 0, size, 6, hair).Rect(0, 6, 3, 9, hair).Rect(size - 3, 6, 3, 9, hair).Rect(0, size - 1, size, 1, ply);

        // Cross: brows that meet in the middle, and a red cheek each side.
        for (int i = 0; i < 6; i++)
        {
            canvas.Rect(7 + i, 9 + i / 2, 1, 2, ink).Rect(24 - i, 9 + i / 2, 1, 2, ink);
        }

        canvas.Rect(7, 13, 6, 4, white).Rect(19, 13, 6, 4, white).Rect(10, 14, 2, 3, ink).Rect(20, 14, 2, 3, ink);
        canvas.Rect(15, 14, 2, 7, skin.Scaled(0.75f)).Rect(4, 20, 4, 3, red.Mixed(skin, 0.5f)).Rect(24, 20, 4, 3, red.Mixed(skin, 0.5f));
        switch (which)
        {
            case 1:
                canvas.Rect(8, 22, 16, 3, hair).Rect(6, 20, 3, 3, hair).Rect(23, 20, 3, 3, hair).Rect(13, 27, 6, 1, ink);
                break;
            case 2:
                canvas.Disc(22f, 15f, 5.4f, brass).Disc(22f, 15f, 4.1f, white).Rect(21, 14, 2, 3, ink).Rect(26, 19, 1, 11, brass).Rect(12, 26, 9, 1, ink).Rect(20, 25, 1, 1, ink);
                break;
            case 3:
                canvas.Rect(5, 12, 9, 6, ink).Rect(18, 12, 9, 6, ink).Rect(3, 13, 26, 1, ink).Rect(7, 13, 3, 1, white).Rect(20, 13, 3, 1, white).Rect(11, 26, 10, 2, ink);
                break;
            default:
                canvas.Rect(8, 23, 16, 6, ink);
                for (int x = 9; x < 23; x += 3)
                {
                    canvas.Rect(x, 24, 2, 4, white);
                }

                break;
        }

        return canvas.Quantise([skin, skin.Scaled(0.75f), ink, white, red.Mixed(skin, 0.5f), ply, hair, brass]);
    }

    /// <summary>The door to the last test: iron, painted, with a question mark on it as tall as a man's chest.</summary>
    public static Canvas QuestionDoor()
    {
        Rgba iron = C(0x3A4650), light = iron.Scaled(1.5f), dark = iron.Scaled(0.5f), chalk = C(0xE4D49C), brass = C(0xC09A40);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(iron, x, y, S, 8, 4703, 0.12f));
        canvas.Rect(0, 0, S, 2, light).Rect(0, 0, 2, S, light).Rect(62, 0, 2, S, dark).Rect(0, 62, S, 2, dark);
        RaidPainters.Word(canvas, "?", 17, 12, 10, chalk);
        canvas.Disc(56f, 36f, 3f, brass);
        return canvas.Quantise(Join(Ramp(iron, 4, 0.85f, 1.15f), [light, dark, chalk, brass]));
    }

    /// <summary>One of Pemberton's X-rays: ribs, one arm, a kettle.</summary>
    public static Canvas Xray()
    {
        Rgba film = C(0x0C1C28), glow = C(0x24485C), bone = C(0xB8D8E0), metal = C(0xF0F8F8);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Math.Abs(x - 30) < 18 && y > 14 ? glow : film);
        canvas.Disc(30f, 9f, 6f, bone).Rect(29, 15, 3, 40, bone);
        for (int i = 0; i < 6; i++)
        {
            canvas.Rect(18, 20 + i * 4, 25, 1, bone);
        }

        canvas.Rect(12, 18, 3, 30, bone).Rect(12, 17, 34, 2, bone).Rect(20, 52, 21, 3, bone);

        // Where nobody would look for one.
        canvas.Rect(34, 38, 8, 7, metal).Rect(42, 39, 3, 2, metal).Rect(35, 35, 6, 1, metal).Rect(35, 36, 1, 2, metal).Rect(40, 36, 1, 2, metal);
        RaidPainters.Word(canvas, "WHO", 50, 56, 1, bone);
        return canvas.Quantise([film, glow, bone, metal]);
    }

    /// <summary>A wedding, photographed: a couple, a cake, somebody with one arm waving it, and a cloud of smoke.</summary>
    public static Canvas Wedding()
    {
        Rgba frame = C(0x6A4A24), mount = C(0xD8D0B8), grey = C(0x9A9688), dark = C(0x34322E), white = C(0xECE8DC), skin = C(0xBEB4A0), smoke = C(0x6E6C66);
        Canvas canvas = new Canvas(S, S, frame);
        canvas.Rect(3, 3, 58, 58, mount).Rect(7, 7, 50, 44, grey);
        canvas.Disc(48f, 16f, 8f, smoke).Disc(41f, 12f, 6f, smoke).Disc(52f, 24f, 5f, smoke);
        canvas.Rect(14, 24, 8, 27, dark).Disc(18f, 20f, 3.4f, skin).Rect(17, 25, 2, 6, white);
        canvas.Rect(24, 25, 9, 26, white).Disc(28f, 21f, 3.4f, skin).Rect(24, 17, 9, 3, white);
        canvas.Rect(45, 28, 8, 23, dark).Disc(49f, 24f, 3.4f, skin).Rect(42, 14, 2, 15, dark).Rect(42, 12, 2, 2, skin);
        canvas.Rect(35, 44, 6, 7, white).Rect(36, 40, 4, 4, white);
        RaidPainters.Word(canvas, "SORRY AGAIN", 11, 54, 1, dark);
        return canvas.Quantise([frame, mount, grey, dark, white, skin, smoke]);
    }

    /// <summary>A lit sign: one word in tubes on black, in the top of the texture, since it hangs wider than it is high.</summary>
    /// <param name="word">Up to six letters.</param>
    /// <param name="colour">The colour of the tubes.</param>
    public static Canvas LitSign(string word, int colour)
    {
        Rgba black = C(0x100E0C), edge = C(0x4A443A), lit = C(colour);
        Canvas canvas = new(S, S, black);
        canvas.Rect(0, 0, S, 1, edge).Rect(0, 24, S, 1, edge).Rect(0, 0, 1, 25, edge).Rect(S - 1, 0, 1, 25, edge);
        RaidPainters.Word(canvas, word, (S - word.Length * 8 + 2) / 2, 7, 2, lit);
        return canvas.Quantise([black, edge, lit]);
    }

    /// <summary>Pemberton's coat: white once, scorched at the shoulder and the hem, with a patch that nobody matched.</summary>
    public static Canvas SingedCoat() => Singe(PeoplePainters.CoatWhite(), patched: true);

    /// <summary>The same cloth for his sleeves and skirts.</summary>
    public static Canvas SingedCloth() => Singe(PeoplePainters.ClothWhite(), patched: false);

    private static Canvas Singe(Canvas coat, bool patched)
    {
        Rgba soot = C(0x3A2A20), scorch = C(0x8A6238), patch = C(0xB04A34), stitch = C(0xE8D890);
        int wide = coat.Width, high = coat.Height;
        for (int y = 0; y < high; y++)
        {
            for (int x = 0; x < wide; x++)
            {
                // Burnt from the hem up and from one shoulder down, ragged at the edge.
                float ragged = Noise.Hash(x / 2, y / 2, 4711) * high * 0.16f;
                float hem = y - high * 0.86f + ragged, shoulder = high * 0.26f - (x + y) + ragged;
                float burnt = MathF.Max(hem, patched ? shoulder : -1f);
                if (burnt > 0f)
                {
                    coat[x, y] = burnt > high * 0.09f ? soot : scorch;
                }
            }
        }

        if (patched)
        {
            int px = wide * 5 / 8, py = high / 2, size = wide / 5;
            coat.Rect(px - 1, py - 1, size + 2, size + 2, stitch).Rect(px, py, size, size, patch);
        }

        return coat;
    }

    /// <summary>A big round button in a steel box, the sort that does something.</summary>
    /// <param name="colour">Its colour.</param>
    public static Canvas BigButton(int colour)
    {
        Rgba steel = C(0x6A7074), light = steel.Scaled(1.4f), dark = steel.Scaled(0.45f), cap = C(colour), shine = cap.Scaled(1.9f), under = cap.Scaled(0.55f);
        Canvas canvas = new Canvas(32, 32, steel).Panel(0, 0, 32, 32, steel, light, dark);
        canvas.Disc(16f, 16f, 11.5f, dark).Disc(16f, 16f, 10f, under).Disc(16f, 15f, 9f, cap).Disc(13f, 11f, 2.2f, shine);
        return canvas.Quantise([steel, light, dark, cap, shine, under]);
    }
}
