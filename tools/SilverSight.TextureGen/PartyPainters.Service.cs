using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// What the residence's working rooms and its garden wall needed after the first hostile review of
/// EMBASSY: a baize door for the staff's side, white tiles and an iron range for the kitchen, a filing
/// cabinet for the offices, a laid place for the tables, and a trellis that is a trellis and not a ladder.
/// </summary>
internal static class ServicePainters
{
    private const int S = 64;

    private static readonly Rgba Gilt = C(0xB89A48), GiltLit = C(0xE0C878);

    /// <summary>A service door covered in green baize, pinned with brass studs, with a brass plate to push it by.</summary>
    public static Canvas DoorBaize()
    {
        Rgba baize = C(0x24503A), edge = C(0x16301F);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            int rim = Math.Min(Math.Min(x, y), Math.Min(S - 1 - x, S - 1 - y));
            if (rim < 2)
            {
                return edge;
            }

            bool stud = (rim == 5 && (x + y) % 6 == 0) || (x % 14 == 7 && y % 14 == 7 && rim > 8);
            return stud ? Gilt : baize.Scaled(0.92f + 0.16f * Noise.Hash(x, y, 361));
        });
        canvas.Rect(50, 24, 7, 16, Gilt).Rect(51, 25, 2, 14, GiltLit);
        return canvas.Quantise(Join(Ramp(baize, 4, 0.9f, 1.1f), [edge, Gilt, GiltLit]));
    }

    /// <summary>White glazed tiles with a line of green ones at dado height: a kitchen's wall.</summary>
    public static Canvas WallTiles()
    {
        Rgba tile = C(0xC8CCC4), grout = C(0x8A8E88), green = C(0x3E6A54);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 8, column = (x + (row % 2 == 0 ? 0 : 4)) % 8;
            if (y % 8 == 0 || column == 0)
            {
                return grout;
            }

            Rgba face = row == 4 ? green : tile;
            return face.Scaled((y % 8 == 1 || column == 1 ? 1.08f : 1f) * (0.96f + 0.06f * Noise.Hash(x / 8, row, 362)));
        }).Quantise(Join(Ramp(tile, 4, 0.94f, 1.1f), Ramp(green, 3, 0.94f, 1.1f), [grout]));
    }

    /// <summary>The front of a cast-iron range: two oven doors with their hinges and latches, a fire door between, a brass rail along the top.</summary>
    public static Canvas RangeFront()
    {
        Rgba iron = C(0x1E2022), lit = C(0x3A3E42), dark = C(0x0E0F10), fire = C(0xC8581E);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(iron, x, y, S, 8, 363, 0.12f));
        canvas.Rect(0, 4, S, 2, Gilt).Rect(0, 5, S, 1, GiltLit);
        canvas.Panel(4, 14, 22, 30, iron.Scaled(1.15f), dark, lit).Panel(38, 14, 22, 30, iron.Scaled(1.15f), dark, lit);
        canvas.Panel(27, 22, 10, 14, dark, dark, lit).Rect(29, 26, 6, 6, fire).Rect(30, 27, 4, 2, fire.Scaled(1.3f));
        canvas.Rect(22, 26, 2, 6, lit).Rect(40, 26, 2, 6, lit).Rect(5, 18, 1, 4, lit).Rect(5, 36, 1, 4, lit).Rect(58, 18, 1, 4, lit).Rect(58, 36, 1, 4, lit);
        canvas.Rect(0, 50, S, 1, dark).Rect(0, 60, S, 4, dark);
        return canvas.Quantise(Join(Ramp(iron, 5, 0.85f, 1.2f), [lit, dark, fire, fire.Scaled(1.3f), Gilt, GiltLit]));
    }

    /// <summary>A steel filing cabinet: drawers one above another, each with a handle and a card in its holder.</summary>
    public static Canvas FilingCabinet()
    {
        Rgba steel = C(0x5A6660), seam = C(0x2A302C), lit = C(0x7E8A84), card = C(0xD8D4C0);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(steel, x, y, S, 16, 364, 0.06f));
        for (int half = 0; half < 2; half++)
        {
            for (int drawer = 0; drawer < 4; drawer++)
            {
                int px = half * 32 + 2, py = drawer * 16 + 1;
                canvas.Panel(px, py, 28, 14, steel.Scaled(1.05f), seam, lit);
                canvas.Rect(px + 9, py + 9, 10, 2, lit).Rect(px + 9, py + 11, 10, 1, seam).Rect(px + 10, py + 3, 8, 4, card).Rect(px + 11, py + 4, 5, 1, seam);
            }
        }

        return canvas.Quantise(Join(Ramp(steel, 4, 0.9f, 1.12f), [seam, lit, card]));
    }

    /// <summary>A place laid at table, seen from above: a white cloth, a plate with a rim, a knife and a fork.</summary>
    public static Canvas PlaceSetting()
    {
        Rgba cloth = C(0xD6D2C4), plate = C(0xF0EEE6), rim = C(0x9A968A), silver = C(0x8E9498);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => cloth.Scaled(0.97f + 0.05f * Noise.Hash(x / 4, y / 4, 365)));
        canvas.Disc(16f, 16f, 9.5f, rim).Disc(16f, 16f, 8.5f, plate).Disc(16f, 16f, 5.2f, rim.Scaled(1.25f)).Disc(16f, 16f, 4.6f, plate);
        canvas.Rect(3, 7, 1, 18, silver).Rect(2, 7, 3, 5, silver).Rect(28, 7, 2, 18, silver);
        return canvas.Quantise(Join(Ramp(cloth, 3, 0.96f, 1.04f), [plate, rim, rim.Scaled(1.25f), silver]));
    }

    /// <summary>
    /// A garden trellis with a climber on it: thin green-painted laths crossed on the diagonal, leaves
    /// in clumps, and the wall showing between. It tiles both ways, and is see-through where there is
    /// neither lath nor leaf.
    /// </summary>
    public static Canvas Trellis()
    {
        // Laths painted white, as a garden's are: green ones on a dark wall at night were a black slab (play-test).
        Rgba lath = C(0xC2C6B2), leaf = C(0x3A6A38), pale = C(0x5E9450);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float clump = Noise.Cloud(x, y, S, 8, 366) * 0.6f + Noise.Grain(x, y, S, 367) * 0.4f;
                if (clump > 0.58f)
                {
                    canvas[x, y] = clump > 0.7f ? pale : leaf;
                }
                else if ((x + y) % 16 < 2 || (x - y + S) % 16 < 2)
                {
                    canvas[x, y] = lath;
                }
            }
        }

        return canvas.Quantise([lath, leaf, pale]);
    }

    /// <summary>
    /// Old ivy on a wall, thick enough to climb (play-test: "vines you can climb outside embassy"): woody
    /// stems wandering upward, leaves in heavy clumps along them, the wall showing through between. Paler
    /// than a hedge, so it reads as growth against stone by lamplight. It tiles both ways.
    /// </summary>
    public static Canvas Ivy()
    {
        Rgba stem = C(0x6A5236), dark = C(0x2C5A2E), leaf = C(0x4A8440), lit = C(0x7CB060);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                // Three stems, each swaying a few pixels as it climbs, and a whole number of sways to the tile.
                bool onStem = false;
                for (int s = 0; s < 3; s++)
                {
                    float centre = 10f + s * 21f + 4f * MathF.Sin(MathF.Tau * (y / (float)S) * (s + 1) + s);
                    onStem |= MathF.Abs(x - centre) < 1.3f;
                }

                float clump = Noise.Cloud(x, y, S, 8, 371) * 0.65f + Noise.Grain(x, y, S, 372) * 0.35f;
                if (clump > 0.44f)
                {
                    // Each leaf a few pixels across, lit along its upper edge.
                    float shade = Noise.Hash(x / 3, y / 3, 373);
                    canvas[x, y] = y % 3 == 0 && shade > 0.4f ? lit : shade > 0.55f ? leaf : dark;
                }
                else if (onStem)
                {
                    canvas[x, y] = stem;
                }
            }
        }

        return canvas.Quantise([stem, dark, leaf, lit]);
    }

    /// <summary>
    /// The house's flag, which is no country's: a teal field, a cream band down the hoist, and in the
    /// middle of the field a gold star of eight points made of two squares. The first one was a gold ring
    /// on dark red, and across a room a ring on red could be taken for something it was not.
    /// </summary>
    public static Canvas FlagHouse()
    {
        Rgba field = C(0x1E5A5A), band = C(0xD8D0B0);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => (x < 16 ? band : field).Scaled(0.9f + 0.2f * Noise.Stretched(x, y, S, 8, 32, 345)));
        for (int y = 0; y < S; y++)
        {
            for (int x = 16; x < S; x++)
            {
                int dx = Math.Abs(x - 40), dy = Math.Abs(y - 32);
                if (Math.Max(dx, dy) <= 9 || dx + dy <= 13)
                {
                    canvas[x, y] = Gilt;
                }
            }
        }

        canvas.Disc(40f, 32f, 3.5f, field);
        return canvas.Quantise(Join(Ramp(field, 4, 0.88f, 1.12f), Ramp(band, 3, 0.9f, 1.1f), [Gilt]));
    }
}
