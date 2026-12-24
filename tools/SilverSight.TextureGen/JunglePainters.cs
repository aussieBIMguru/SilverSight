using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A river camp in the interior at first light (JUNGLE): leaf litter, shallow water over stones, wet
/// rock, a stake palisade, thatch, and the leaves themselves as cut-outs. All our own.
/// </summary>
internal static class JunglePainters
{
    private const int S = 64;

    private static readonly Rgba Deep = C(0x142A1C), Green = C(0x23472B), Pale = C(0x3C6A3A), Lit = C(0x5C8A48);

    /// <summary>The forest floor: dark earth under fallen leaves, some of them still green, a root here and there.</summary>
    public static Canvas JungleFloor()
    {
        Rgba earth = C(0x2E2A1E), leaf = C(0x4A4426), wet = C(0x1E2218), fresh = C(0x33502C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float cloud = Noise.Cloud(x, y, S, 8, 401) * 0.6f + Noise.Grain(x, y, S, 402) * 0.4f;
            bool fallen = Noise.Hash(x / 3, y / 2, 403) > 0.7f;
            return fallen ? (Noise.Hash(x / 3, y / 2, 404) > 0.72f ? fresh : leaf) : cloud < 0.38f ? wet : earth;
        }).Quantise([earth, leaf, wet, fresh]);
    }

    /// <summary>The river's bed where it runs a hand deep: brown-green water, the pale backs of stones under it, a line of light on each ripple.</summary>
    public static Canvas RiverShallows()
    {
        Rgba water = C(0x2A4A42), deep = C(0x1C3632), stone = C(0x5A6652), glint = C(0x8FB0A0);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float bed = Noise.Cloud(x, y, S, 8, 411);
            int ripple = (y + (int)(Noise.Cloud(x, 0, S, 16, 412) * 9f)) % 9;
            if (ripple == 0 && Noise.Hash(x / 5, y / 9, 413) > 0.45f)
            {
                return glint;
            }

            return bed > 0.68f ? stone : bed < 0.36f ? deep : water;
        }).Quantise([water, deep, stone, glint]);
    }

    /// <summary>A beaten track: red-brown mud, two wheel ruts with water standing in them, boot prints.</summary>
    public static Canvas MudTrack()
    {
        Rgba mud = C(0x4A3626), dark = C(0x33261C), puddle = C(0x3A4440), dry = C(0x5C4630);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float cloud = Noise.Cloud(x, y, S, 8, 421);
            bool rut = y % 32 is >= 9 and < 13;
            return rut ? (Noise.Stretched(x, y, S, 16, 2, 422) > 0.55f ? puddle : dark) : cloud > 0.64f ? dry : cloud < 0.34f ? dark : mud;
        }).Quantise([mud, dark, puddle, dry]);
    }

    /// <summary>Wet rock: grey-green faces broken by wandering cracks, darker in the hollows, moss where water runs.</summary>
    public static Canvas RockWet()
    {
        Rgba rock = C(0x3E4640), shade = C(0x2A302C), crack = C(0x161A18), moss = C(0x2E4A2A), lit = C(0x525C54);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Two slow clouds: where either passes through its middle value there is a crack, so the
            // cracks wander and join and never make a row of bricks.
            float a = Noise.Cloud(x, y, S, 16, 431), b = Noise.Cloud(x, y, S, 8, 432);
            if (MathF.Abs(a - 0.5f) < 0.025f || MathF.Abs(b - 0.42f) < 0.018f)
            {
                return crack;
            }

            float face = a * 0.6f + b * 0.4f;
            bool mossy = Noise.Stretched(x, y, S, 4, 16, 433) > 0.7f && b < 0.45f;
            return mossy ? moss : face > 0.6f ? lit : face < 0.42f ? shade : rock;
        }).Quantise([rock, shade, crack, moss, lit]);
    }
    /// <summary>A palisade: stakes side by side, each a little darker or lighter than the next, lashed across near the top.</summary>
    public static Canvas Palisade()
    {
        Rgba wood = C(0x4E3E2C), gap = C(0x1C1610), rope = C(0x8A7A56);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int stake = x / 8, inStake = x % 8;
            if (inStake == 0)
            {
                return gap;
            }

            if (y is >= 14 and < 17)
            {
                return rope.Scaled((x + y) % 3 == 0 ? 0.8f : 1f);
            }

            float tone = 0.82f + Noise.Hash(stake, 0, 441) * 0.36f;
            return wood.Scaled(tone * (inStake is 1 or 7 ? 0.82f : inStake == 4 ? 1.1f : 1f) * (Noise.Stretched(x, y, S, 2, 16, 442) > 0.7f ? 0.9f : 1f));
        }).Quantise(Join(Ramp(wood, 7, 0.62f, 1.32f), [gap, rope, rope.Scaled(0.8f)]));
    }

    /// <summary>A gate's leaf: heavy planks upright, two cross-beams and a diagonal brace, iron bolt heads.</summary>
    public static Canvas GateTimber()
    {
        Rgba wood = C(0x56432E), gap = C(0x1E1812), beam = C(0x3A2C1E), iron = C(0x202428);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x % 16 == 0 ? gap : Worn(wood, x / 16 * 16, y, S, 8, 451 + x / 16, 0.14f));
        canvas.Rect(0, 10, S, 6, beam).Rect(0, 46, S, 6, beam);
        for (int i = 0; i < 30; i++)
        {
            canvas.Rect(2 + i * 2, 16 + i, 5, 2, beam);
        }

        for (int x = 8; x < S; x += 16)
        {
            canvas.Rect(x - 1, 12, 2, 2, iron).Rect(x - 1, 48, 2, 2, iron);
        }

        return canvas.Quantise(Join(Ramp(wood, 5, 0.8f, 1.2f), [gap, beam, iron]));
    }

    /// <summary>Thatch: layers of dry palm, each row's ragged lower edge in shadow.</summary>
    public static Canvas Thatch()
    {
        Rgba straw = C(0x7A6A3E), shade = C(0x4A3E24), dark = C(0x2C2416);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int ragged = (y + (int)(Noise.Hash(x / 2, 0, 461) * 4f)) % 12;
            return ragged == 0 ? dark : ragged < 3 ? shade : straw.Scaled(Noise.Hash(x, y / 12, 462) > 0.6f ? 1.12f : 0.94f);
        }).Quantise([straw.Scaled(1.12f), straw.Scaled(0.94f), shade, dark]);
    }

    /// <summary>Undergrowth, as the side of a clump: broad dark leaves one over another, nothing showing through.</summary>
    public static Canvas Undergrowth() => new Canvas(S, S).Paint((x, y) =>
    {
        // Leaves as blobs on a staggered grid, each lit along one edge.
        int row = y / 10, cx = (x + (row % 2) * 6) / 12, lx = (x + (row % 2) * 6) % 12, ly = y % 10;
        float pick = Noise.Hash(cx, row, 471);
        bool edge = lx is 0 or 11 || ly == 9;
        bool vein = lx == 6 && ly is > 1 and < 8;
        return edge ? Deep : vein ? Pale : pick > 0.6f ? Pale.Mixed(Green, 0.5f) : Green;
    }).Quantise([Deep, Green, Pale, Pale.Mixed(Green, 0.5f)]);

    /// <summary>A fern, cut out: fronds arching up and out from the foot, in two greens.</summary>
    public static Canvas Fern()
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int frond = 0; frond < 9; frond++)
        {
            // Each frond leaves the foot and bends over: x runs out as y climbs, faster near the top.
            float lean = (frond - 4f) / 4f;
            for (int step = 0; step < 56; step++)
            {
                float along = step / 55f;
                int x = 32 + (int)(lean * (along * along * 30f + along * 8f));
                int y = S - 1 - (int)(along * (52f - MathF.Abs(lean) * 18f));
                int half = (int)((1f - along) * 4f) + 1;
                for (int leaflet = -half; leaflet <= half; leaflet++)
                {
                    canvas[x + leaflet, y] = step % 3 == 0 ? Deep : (frond + step) % 2 == 0 ? Green : Pale;
                }
            }
        }

        return canvas.Quantise([Deep, Green, Pale]);
    }

    /// <summary>The forest's edge, close to: trunks, hanging creeper and leaves, solid and nearly black.</summary>
    public static Canvas JungleWall()
    {
        Rgba trunk = C(0x1C1812), dark = C(0x0E1A12);
        return new Canvas(S, S).Paint((x, y) =>
        {
            bool stem = x % 21 is 4 or 5 or 6 || x % 13 == 2;
            float cloud = Noise.Cloud(x, y, S, 8, 481) * 0.6f + Noise.Grain(x, y, S, 482) * 0.4f;
            return stem && cloud < 0.62f ? trunk : cloud > 0.6f ? Green : cloud > 0.45f ? Deep : dark;
        }).Quantise([trunk, dark, Deep, Green]);
    }

    /// <summary>The forest's crowns against the sky, cut out: round heads at three heights with gaps between, trunks under them.</summary>
    public static Canvas JungleCanopy()
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        (int Centre, int Top, int Radius)[] crowns = [(6, 16, 11), (22, 5, 13), (38, 20, 10), (52, 9, 12)];
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                foreach ((int centre, int top, int radius) in crowns)
                {
                    int away = Math.Min(Math.Abs(x - centre), S - Math.Abs(x - centre));
                    int down = y - (top + radius);
                    bool head = away * away + down * down * 2 <= radius * radius && Noise.Grain(x, y, S, 491) < 0.9f;
                    bool stem = away <= 1 && y > top + radius;
                    if (head || stem)
                    {
                        canvas[x, y] = stem && !head ? C(0x1C1812) : Noise.Cloud(x, y, S, 8, 492) > 0.6f ? Green : Deep;
                    }
                }

                if (y > 44 && canvas[x, y].A == 0)
                {
                    canvas[x, y] = C(0x0E1A12);
                }
            }
        }

        return canvas.Quantise([C(0x1C1812), C(0x0E1A12), Deep, Green]);
    }

    /// <summary>A tree's crown from any side, cut out: clumps of leaf with sky between, lit from above.</summary>
    public static Canvas JungleLeaves()
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float clump = Noise.Cloud(x, y, S, 8, 501) * 0.7f + Noise.Grain(x, y, S, 502) * 0.3f;
                if (clump < 0.36f)
                {
                    continue;
                }

                bool top = Noise.Cloud(x, (y + S - 3) % S, S, 8, 501) * 0.7f + Noise.Grain(x, (y + S - 3) % S, S, 502) * 0.3f < 0.36f;
                canvas[x, y] = top ? Lit : clump > 0.66f ? Pale : clump > 0.5f ? Green : Deep;
            }
        }

        return canvas.Quantise([Deep, Green, Pale, Lit]);
    }

    /// <summary>Creeper hanging down a trunk or a rock, cut out: three stems that wander, with leaves off them.</summary>
    public static Canvas Vine()
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        int[] stems = [10, 30, 50];
        for (int y = 0; y < S; y++)
        {
            for (int i = 0; i < stems.Length; i++)
            {
                int x = stems[i] + (int)(MathF.Sin((y + i * 20) * MathF.Tau / S) * 4f);
                canvas[x, y] = C(0x2A2418);
                if (y % 6 == i * 2 % 6)
                {
                    canvas.Rect(x + 1, y - 1, 4, 3, Green).Rect(x + 2, y, 2, 1, Pale);
                }
                else if (y % 6 == (i * 2 + 3) % 6)
                {
                    canvas.Rect(x - 4, y - 1, 4, 3, Deep).Rect(x - 3, y, 2, 1, Green);
                }
            }
        }

        return canvas.Quantise([C(0x2A2418), Deep, Green, Pale]);
    }

    /// <summary>Falling water: white streaks running down over blue-green, broken and never straight.</summary>
    public static Canvas Waterfall()
    {
        Rgba water = C(0x4A7A72), foam = C(0xD6E4DC), mid = C(0x8EB4A8);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float streak = Noise.Stretched(x, y, S, 2, 16, 511);
            return streak > 0.66f ? foam : streak > 0.48f ? mid : water;
        }).Quantise([water, foam, mid]);
    }

    /// <summary>Sandbags: rows of stuffed sacks, each row offset, a dark seam between and a tied corner.</summary>
    public static Canvas Sandbags()
    {
        Rgba sack = C(0x6E6448), seam = C(0x2C281C), lit = C(0x857A58);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 12, inRow = y % 12, inBag = (x + (row % 2) * 12) % 24;
            if (inRow == 0 || inBag == 0)
            {
                return seam;
            }

            return inRow < 4 ? lit : inRow > 9 ? sack.Scaled(0.8f) : Worn(sack, x, y, S, 4, 521, 0.08f);
        }).Quantise(Join(Ramp(sack, 4, 0.8f, 1.1f), [seam, lit]));
    }

    /// <summary>A camouflage net, cut out: a mesh with strips of cloth tied into it in three greens and a brown.</summary>
    public static Canvas CamoNet()
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        Rgba cord = C(0x2A2A1E), brown = C(0x4A3A26);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                if (x % 8 == 0 || y % 8 == 0)
                {
                    canvas[x, y] = cord;
                }

                float strip = Noise.Cloud(x, y, S, 8, 531);
                if (strip > 0.52f)
                {
                    canvas[x, y] = strip > 0.74f ? brown : strip > 0.63f ? Green : Deep;
                }
            }
        }

        return canvas.Quantise([cord, brown, Green, Deep]);
    }

    /// <summary>The plans, spread on a table: blue-grey drawing paper with white lines, a long body with fins, and a column of figures.</summary>
    public static Canvas PlansMap()
    {
        Rgba paper = C(0x3A4E66), line = C(0xD0DCE8), faint = C(0x5A7088);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x % 8 == 0 || y % 8 == 0 ? faint : paper);
        canvas.Rect(8, 28, 40, 1, line).Rect(8, 36, 40, 1, line).Rect(8, 28, 1, 9, line);
        for (int i = 0; i < 8; i++)
        {
            canvas[48 + i, 28 + i / 2] = line;
            canvas[48 + i, 36 - i / 2] = line;
            canvas[8 + i, 27 - i] = line;
            canvas[8 + i, 37 + i] = line;
        }

        for (int row = 0; row < 5; row++)
        {
            canvas.Rect(40, 46 + row * 3, 6 + row % 3 * 4, 1, line);
        }

        canvas.Rect(4, 4, 56, 1, line).Rect(4, 59, 56, 1, line).Rect(4, 4, 1, 56, line).Rect(59, 4, 1, 56, line);
        return canvas.Quantise([paper, line, faint]);
    }

    /// <summary>The mount of an anti-air gun: grey-green steel plate, a ring of bolts, a hand wheel, an ammunition tray.</summary>
    public static Canvas GunMount()
    {
        Rgba steel = C(0x3C4640), dark = C(0x20261F), bolt = C(0x6C766C), brass = C(0x9A8040);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(steel, x, y, S, 8, 541, 0.08f));
        canvas.Panel(4, 4, 56, 56, steel, steel.Scaled(1.2f), dark);
        canvas.Disc(22f, 30f, 11f, dark).Disc(22f, 30f, 8f, steel).Disc(22f, 30f, 2f, bolt);
        for (int i = 0; i < 8; i++)
        {
            float angle = i * MathF.Tau / 8f;
            canvas.Disc(22f + MathF.Cos(angle) * 14f, 30f + MathF.Sin(angle) * 14f, 1.2f, bolt);
        }

        canvas.Rect(40, 14, 16, 34, dark);
        for (int shell = 0; shell < 5; shell++)
        {
            canvas.Rect(42, 17 + shell * 6, 12, 3, brass);
        }

        return canvas.Quantise(Join(Ramp(steel, 4, 0.9f, 1.2f), [dark, bolt, brass]));
    }

    /// <summary>A lattice mast, cut out: two legs, cross-pieces and diagonals, with the sky through it.</summary>
    public static Canvas MastLattice()
    {
        Canvas canvas = new(S, S, Rgba.Clear);
        Rgba steel = C(0x4A5450), rust = C(0x5E4634);
        canvas.Rect(2, 0, 4, S, steel).Rect(58, 0, 4, S, steel).Rect(0, 0, S, 3, steel).Rect(0, 30, S, 3, rust);
        for (int i = 0; i < 30; i++)
        {
            canvas.Rect(4 + i * 2 - 1, 2 + i, 3, 2, steel);
            canvas.Rect(58 - i * 2 - 1, 32 + i, 3, 2, steel);
        }

        return canvas.Quantise([steel, rust]);
    }
}
