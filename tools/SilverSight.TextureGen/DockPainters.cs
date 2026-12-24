using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A working quay in the rain (SHIPYARD): wet concrete, corrugated sheds, shipping containers in four
/// colours, a crane's painted steel, a goods van's planks, a freighter's hull and house, a stencilled
/// crate and the harbour office's board. All original designs.
/// </summary>
internal static class DockPainters
{
    private const int S = 64;

    /// <summary>
    /// The quay's surface: dark wet concrete in slabs, the joints darker, and here and there the flat
    /// sheen of standing water.
    /// </summary>
    public static Canvas QuayConcrete()
    {
        Rgba concrete = C(0x6E747A), joint = C(0x3A3E42), sheen = C(0x8A949E), stain = C(0x5A5F64);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y % 32 == 0)
            {
                return joint;
            }

            float wet = Noise.Grain(x / 4, y / 4, S / 4, 401);
            Rgba slab = Worn(concrete, x, y, S, 8, 402, 0.1f);
            return wet > 0.93f ? sheen : wet < 0.06f ? stain : slab;
        }).Quantise(Join(Ramp(concrete, 5, 0.75f, 1.2f), [joint, sheen, stain]));
    }

    /// <summary>Corrugated iron, grey-green, upright: a lit crest and a dark trough every eight pixels, with rust in patches.</summary>
    public static Canvas ShedIron()
    {
        Rgba iron = C(0x66706A), rust = C(0x7A4A2E);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int across = x % 8;
            float shade = across switch { 0 => 0.6f, 1 => 0.8f, 2 or 3 => 1.15f, 4 => 1f, 5 or 6 => 0.9f, _ => 0.72f };
            Rgba sheet = Worn(iron, x, y, S, 16, 403, 0.06f).Scaled(shade);
            return y % 32 == 0 ? iron.Scaled(0.5f) : Noise.Grain(x / 2, y / 2, S / 2, 404) > 0.9f ? rust.Scaled(shade) : sheet;
        }).Quantise(Join(Ramp(iron, 6, 0.5f, 1.2f), Ramp(rust, 3, 0.6f, 1.15f)));
    }

    /// <summary>A red shipping container's side.</summary>
    public static Canvas ContainerRed() => Container(C(0x7E2A22), 411);

    /// <summary>A blue one.</summary>
    public static Canvas ContainerBlue() => Container(C(0x24467A), 412);

    /// <summary>A green one.</summary>
    public static Canvas ContainerGreen() => Container(C(0x2E5E44), 413);

    /// <summary>One that has been at sea a long time: brown, and mostly rust.</summary>
    public static Canvas ContainerRust() => Container(C(0x6A4630), 414, rusty: 0.3f);

    /// <summary>
    /// The side of a container: upright corrugations, a rail along the top and the bottom, a seam every
    /// thirty-two pixels, a code plate, scrapes and rust. One repeat is one container high.
    /// </summary>
    private static Canvas Container(Rgba paint, int seed, float rusty = 0.08f)
    {
        Rgba rail = paint.Scaled(0.5f), rust = C(0x5A3420), plate = C(0xD8D4C4), dark = paint.Scaled(0.35f);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            if (y < 3 || y >= S - 4)
            {
                return rail;
            }

            int across = x % 8;
            float shade = across switch { 0 => 0.62f, 1 => 0.85f, 2 or 3 or 4 => 1.12f, 5 => 1f, 6 => 0.85f, _ => 0.7f };
            Rgba body = Worn(paint, x, y, S, 16, seed, 0.08f).Scaled(shade);
            bool flaking = Noise.Grain(x / 2, y / 2, S / 2, seed + 50) > 1f - rusty;
            bool streak = Noise.Hash(x / 3, 0, seed + 51) > 0.86f && y > S - 22;
            return flaking || streak ? rust.Scaled(shade) : body;
        });
        canvas.Rect(0, 3, 1, S - 7, dark).Rect(32, 3, 1, S - 7, dark);
        canvas.Rect(42, 9, 14, 6, plate).Rect(44, 11, 3, 2, dark).Rect(48, 11, 2, 2, dark).Rect(51, 11, 3, 2, dark);
        return canvas.Quantise(Join(Ramp(paint, 6, 0.55f, 1.15f), Ramp(rust, 3, 0.6f, 1.15f), [rail, plate, dark]));
    }

    /// <summary>
    /// A crane's structure: yellow painted steel in panels, each crossed corner to corner by a brace, with
    /// a rivet at each corner and rust where the paint has gone.
    /// </summary>
    public static Canvas CraneSteel()
    {
        Rgba yellow = C(0xB8922A), brace = C(0x6A5416), rivet = C(0xD8B84A), rust = C(0x6A3A1E), edge = C(0x3A2E0E);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int px = x % 32, py = y % 32;
            if (px == 0 || py == 0 || px == 31 || py == 31)
            {
                return edge;
            }

            if (px is 2 or 28 && py is 2 or 28)
            {
                return rivet;
            }

            if (Math.Abs(px - py) <= 1 || Math.Abs(px + py - 31) <= 1)
            {
                return brace;
            }

            return Noise.Grain(x / 2, y / 2, S / 2, 421) > 0.9f ? rust : Worn(yellow, x, y, S, 8, 422, 0.08f);
        }).Quantise(Join(Ramp(yellow, 5, 0.7f, 1.15f), [brace, rivet, rust, edge]));
    }

    /// <summary>A goods van's side: upright planks in oxide red, an iron strap across at the top and the bottom.</summary>
    public static Canvas WagonWood()
    {
        Rgba wood = C(0x5E2E24), gap = C(0x241210), strap = C(0x26282A), bolt = C(0x6A6E72);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y is (>= 6 and < 10) or (>= S - 12 and < S - 8))
            {
                return x % 16 == 8 ? bolt : strap;
            }

            return x % 8 == 0 ? gap : Worn(wood, x, y, S, 16, 431 + x / 8, 0.12f);
        }).Quantise(Join(Ramp(wood, 5, 0.6f, 1.2f), [gap, strap, bolt]));
    }

    /// <summary>A freighter's plating: black, in strakes, a row of rivets along each seam, rust weeping from some.</summary>
    public static Canvas ShipHull()
    {
        Rgba plate = C(0x1A1C1E), seam = C(0x0C0D0E), rivet = C(0x34383C), rust = C(0x4A2A18);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y % 16;
            if (row == 0 || (x + (y / 16 % 2) * 16) % 32 == 0)
            {
                return seam;
            }

            if (row == 2 && x % 4 == 1)
            {
                return rivet;
            }

            bool weep = row is > 2 and < 12 && Noise.Hash(x, y / 16, 441) > 0.93f;
            return weep ? rust : Worn(plate, x, y, S, 8, 442, 0.1f);
        }).Quantise(Join(Ramp(plate, 4, 0.7f, 1.4f), [seam, rivet, rust]));
    }

    /// <summary>
    /// A ship's house: cream paint over steel, a seam and rivets every thirty-two pixels, and in each
    /// panel a brass-rimmed porthole with a little light behind it.
    /// </summary>
    public static Canvas ShipHouse()
    {
        Rgba cream = C(0xB4AE98), seam = C(0x6E6A5A), rust = C(0x7A4A2A), brass = C(0x8A7430), glass = C(0x2A2418), glow = C(0xC8A04A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y % 32 == 0)
            {
                return seam;
            }

            bool weep = Noise.Hash(x, y / 20, 451) > 0.95f && y % 32 > 20;
            return weep ? rust : Worn(cream, x, y, S, 8, 452, 0.06f);
        });
        foreach ((int cx, int cy, bool lit) in ((int, int, bool)[])[(16, 14, false), (48, 14, true), (16, 46, true), (48, 46, false)])
        {
            canvas.Disc(cx, cy, 5.5f, brass).Disc(cx, cy, 4f, lit ? glow : glass);
        }

        return canvas.Quantise(Join(Ramp(cream, 5, 0.7f, 1.1f), [seam, rust, brass, glass, glow]));
    }

    /// <summary>
    /// A long crate's side: pale planks, a batten at each end, and stencilled in black a block of
    /// lettering, a number and a this-way-up arrow.
    /// </summary>
    public static Canvas CrateStencil()
    {
        Rgba wood = C(0x9A7A4A), gap = C(0x4A3820), ink = C(0x16140E), batten = C(0x7A5E36);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y % 16 == 0 ? gap : Worn(wood, x, y, S, 16, 461 + y / 16, 0.1f));
        canvas.Rect(0, 0, 4, S, batten).Rect(S - 4, 0, 4, S, batten).Rect(4, 0, 1, S, gap).Rect(S - 5, 0, 1, S, gap);

        // Lettering as blocks: a long word, a short one, a number.
        int[] word = [4, 3, 4, 2, 4, 3, 3];
        int at = 9;
        foreach (int wide in word)
        {
            canvas.Rect(at, 20, wide, 6, ink);
            at += wide + 2;
        }

        canvas.Rect(9, 30, 3, 5, ink).Rect(14, 30, 4, 5, ink).Rect(20, 30, 3, 5, ink).Rect(27, 30, 2, 5, ink).Rect(31, 30, 4, 5, ink);

        // The arrow: a shaft and a head.
        canvas.Rect(49, 24, 3, 14, ink);
        for (int row = 0; row < 5; row++)
        {
            canvas.Rect(50 - row, 19 + row, row * 2 + 1, 1, ink);
        }

        return canvas.Quantise(Join(Ramp(wood, 5, 0.65f, 1.15f), [gap, ink, batten]));
    }

    /// <summary>
    /// The harbour office's board: dark blue enamel with a white border, an anchor, and two lines of
    /// white lettering too small to read.
    /// </summary>
    public static Canvas SignHarbour()
    {
        Rgba blue = C(0x18284A), white = C(0xDCDCD0), chip = C(0x5A3A22);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Noise.Hash(x, y, 471) > 0.985f ? chip : blue);
        canvas.Rect(2, 2, S - 4, 1, white).Rect(2, S - 3, S - 4, 1, white).Rect(2, 2, 1, S - 4, white).Rect(S - 3, 2, 1, S - 4, white);

        // The anchor: ring, stock, shank and arms.
        canvas.Disc(12, 14, 3f, white).Disc(12, 14, 1.5f, blue).Rect(7, 19, 11, 2, white).Rect(11, 17, 2, 26, white);
        for (int i = 0; i < 6; i++)
        {
            canvas.Rect(11 - i - 1, 42 - i, 2, 2, white).Rect(12 + i, 42 - i, 2, 2, white);
        }

        for (int line = 0; line < 2; line++)
        {
            int at = 24;
            foreach (int wide in (int[])[5, 3, 6, 4, 5, 3])
            {
                canvas.Rect(at, 20 + line * 14, wide, 6 - line * 2, white);
                at += wide + 1;
            }
        }

        return canvas.Quantise([blue, white, chip]);
    }
}
