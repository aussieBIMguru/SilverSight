using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A cargo ship at sea at night in a storm (FREIGHTER): a wet steel deck in red oxide, a hold's frames
/// and plating, the planks cargo stands on, a tarpaulin battened over a hatch, a cabin's painted steel
/// and its lino, a black sea with broken crests, a crest going by, the company's funnel band, a chart,
/// a load mark, the long cases in the second hold. All original designs.
/// </summary>
internal static class FreighterPainters
{
    private const int S = 64;

    /// <summary>
    /// A steel weather deck painted red oxide and running with water: plates with a weld between them, a
    /// stud pattern to stand on, and the pale sheen of water lying in the low places.
    /// </summary>
    public static Canvas ShipDeck()
    {
        Rgba oxide = C(0x5A3A30), weld = C(0x2E1E1A), stud = C(0x74504A), sheen = C(0x7A848E), rust = C(0x6E4020);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y % 32 == 0)
            {
                return weld;
            }

            float wet = Noise.Cloud(x, y, S, 16, 801);
            if (wet > 0.66f)
            {
                return sheen.Scaled(0.75f + 0.5f * (wet - 0.66f) * 3f);
            }

            if (x % 8 == 4 && y % 8 == 4)
            {
                return stud;
            }

            return Noise.Grain(x / 2, y / 2, S / 2, 802) > 0.94f ? rust : Worn(oxide, x, y, S, 8, 803, 0.1f);
        }).Quantise(Join(Ramp(oxide, 5, 0.7f, 1.2f), Ramp(sheen, 3, 0.75f, 1.2f), [weld, stud, rust]));
    }

    /// <summary>
    /// The side of a hold: grey plating between upright frames, one every sixteen pixels and standing
    /// proud, a stringer across, rust weeping down from it and a tide line of damp at the foot.
    /// </summary>
    public static Canvas HoldRibs()
    {
        Rgba plate = C(0x4A4E4C), frame = C(0x62665E), shadow = C(0x242624), rust = C(0x6A3C20), damp = C(0x2E3432);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int across = x % 16;
            if (across is 0 or 1)
            {
                return frame;
            }

            if (across == 2)
            {
                return shadow;
            }

            if (y is 20 or 21)
            {
                return frame.Scaled(0.85f);
            }

            if (y == 22)
            {
                return shadow;
            }

            if (y > S - 9)
            {
                return Worn(damp, x, y, S, 8, 811, 0.1f);
            }

            bool weep = y is > 22 and < 44 && Noise.Hash(x, 0, 812) > 0.86f && Noise.Hash(x, y / 6, 813) > 0.35f;
            return weep ? rust : Worn(plate, x, y, S, 16, 814, 0.1f);
        }).Quantise(Join(Ramp(plate, 5, 0.7f, 1.2f), Ramp(damp, 2, 0.85f, 1.1f), [frame, frame.Scaled(0.85f), shadow, rust]));
    }

    /// <summary>The floor of a hold: thick planks laid fore and aft over the steel, scuffed pale down the middle of each, dark between.</summary>
    public static Canvas HoldFloor()
    {
        Rgba wood = C(0x5E4A30), gap = C(0x1E1810), scuff = C(0x7E6A48), oil = C(0x3A2E20);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y % 8 == 0 || (x + y / 8 * 24) % 64 == 0)
            {
                return gap;
            }

            float wear = Noise.Stretched(x, y, S, 16, 4, 821 + y / 8);
            return wear > 0.72f ? scuff : wear < 0.16f ? oil : Worn(wood, x, y, S, 8, 822, 0.1f);
        }).Quantise(Join(Ramp(wood, 5, 0.7f, 1.2f), [gap, scuff, oil]));
    }

    /// <summary>A hatch cover: dark green tarpaulin pulled tight, a steel batten across every thirty-two pixels with its wedges, and wet.</summary>
    public static Canvas HatchTarp()
    {
        Rgba canvas = C(0x2E3A30), fold = C(0x1E2820), batten = C(0x50544E), wedge = C(0x7A6A44), sheen = C(0x5E6E66);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int down = y % 32;
            if (down is 0 or 1)
            {
                return x % 16 is 6 or 7 ? wedge : batten;
            }

            if (down == 2)
            {
                return fold;
            }

            float wet = Noise.Cloud(x, y, S, 8, 831);
            float crease = Noise.Stretched(x, y, S, 4, 16, 832);
            return wet > 0.7f ? sheen : crease < 0.2f ? fold : Worn(canvas, x, y, S, 16, 833, 0.08f);
        }).Quantise(Join(Ramp(canvas, 5, 0.7f, 1.25f), [fold, batten, wedge, sheen]));
    }

    /// <summary>
    /// A cabin's bulkhead, across only: steel painted cream above a dark green dado, a rivet line where
    /// the plates meet, a run of conduit under the deckhead and a skirting at the foot.
    /// </summary>
    public static Canvas ShipCabin()
    {
        Rgba cream = C(0xA8A48C), green = C(0x34503E), line = C(0x24362A), rivet = C(0xC4C0A8), conduit = C(0x6E6E62), skirting = C(0x26241E), stain = C(0x8A8468);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y is 5 or 6)
            {
                return conduit;
            }

            if (y == 7)
            {
                return stain;
            }

            if (y >= S - 4)
            {
                return skirting;
            }

            if (y == 38)
            {
                return line;
            }

            if (x % 32 == 0)
            {
                return y > 38 ? line : stain;
            }

            if (x % 32 == 3 && y % 6 == 2)
            {
                return y > 38 ? green.Scaled(1.3f) : rivet;
            }

            return y > 38 ? Worn(green, x, y, S, 16, 841, 0.07f) : Worn(cream, x, y, S, 16, 842, 0.05f);
        }).Quantise(Join(Ramp(cream, 4, 0.82f, 1.1f), Ramp(green, 4, 0.8f, 1.3f), [line, conduit, skirting]));
    }

    /// <summary>A cabin's floor: brown lino in squares, worn through to its backing where feet turn.</summary>
    public static Canvas ShipLino()
    {
        Rgba lino = C(0x6A4A34), joint = C(0x3A2A1E), worn = C(0x8A7458), fleck = C(0x7E5C42);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 == 0 || y % 32 == 0)
            {
                return joint;
            }

            float wear = Noise.Cloud(x, y, S, 16, 851);
            return wear > 0.74f ? worn : Noise.Grain(x, y, S, 852) > 0.9f ? fleck : Worn(lino, x, y, S, 8, 853, 0.08f);
        }).Quantise(Join(Ramp(lino, 4, 0.8f, 1.15f), [joint, worn, fleck]));
    }

    /// <summary>
    /// The sea in a gale at night: black water in long ridges running across, the back of each a shade
    /// lighter, and along the tops of some a broken line of white.
    /// </summary>
    public static Canvas SeaStorm()
    {
        Rgba deep = C(0x101820), back = C(0x1E2C38), foam = C(0xB4C0C4), spume = C(0x5E7078);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Two ridges to a repeat, each wandering a little as it goes across.
            float wander = 3f * MathF.Sin(x * MathF.Tau / S) + 2f * MathF.Sin(x * MathF.Tau * 3f / S + 1.3f);
            float along = ((y + wander) % 32f + 32f) % 32f;
            float chop = Noise.Cloud(x, y, S, 4, 861);
            if (along < 2.2f && Noise.Stretched(x, y, S, 8, 2, 862) > 0.42f)
            {
                return chop > 0.35f ? foam : spume;
            }

            if (along < 5f && chop > 0.6f)
            {
                return spume;
            }

            float lift = along < 14f ? 1f - along / 14f : 0f;
            return deep.Mixed(back, lift * 0.9f + (chop - 0.5f) * 0.25f);
        }).Quantise(Join(Ramp(deep, 3, 0.8f, 1.3f), Ramp(back, 3, 0.8f, 1.15f), [foam, spume]));
    }

    /// <summary>A crest breaking beside the ship, not tiling: a ragged white top with holes in it, grey water under.</summary>
    public static Canvas WaveCrest()
    {
        Rgba foam = C(0xC8D2D4), spume = C(0x7C8C92), water = C(0x24323C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float ragged = 14f + 12f * Noise.Stretched(x, 0, S, 8, 1, 871) - 10f * MathF.Sin(x * MathF.PI / S);
            if (y < ragged)
            {
                return Rgba.Clear;
            }

            float depth = (y - ragged) / (S - ragged);
            float bubble = Noise.Cloud(x, y, S, 4, 872);
            return depth < 0.3f ? (bubble > 0.3f ? foam : spume) : depth < 0.6f ? (bubble > 0.55f ? foam : bubble > 0.3f ? spume : water) : (bubble > 0.72f ? spume : water);
        }).Quantise([foam, spume, water, water.Scaled(0.8f)]);
    }

    /// <summary>
    /// The company's funnel, across only: black at the top, then a broad blue band between two white
    /// rings with a white lozenge on it, then buff, streaked with soot and rust.
    /// </summary>
    public static Canvas FunnelBand()
    {
        Rgba black = C(0x141414), blue = C(0x1E3A66), white = C(0xD0D0C4), buff = C(0x9A7A48), soot = C(0x4A3E2C), rivet = C(0xB49A68);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            if (y < 14)
            {
                return black;
            }

            if (y is 14 or 15 or 36 or 37)
            {
                return white;
            }

            if (y < 36)
            {
                return Worn(blue, x, y, S, 16, 881, 0.06f);
            }

            bool streak = Noise.Hash(x / 2, 0, 882) > 0.8f && Noise.Hash(x / 2, y / 5, 883) > 0.3f;
            return x % 16 == 0 && y % 4 == 0 ? rivet : streak ? soot : Worn(buff, x, y, S, 16, 884, 0.07f);
        });

        // The lozenge, twice round the funnel.
        foreach (int cx in (int[])[16, 48])
        {
            for (int row = -7; row <= 7; row++)
            {
                int half = 7 - Math.Abs(row);
                canvas.Rect(cx - half, 26 + row, half * 2 + 1, 1, white);
            }
        }

        return canvas.Quantise(Join(Ramp(blue, 3, 0.85f, 1.1f), Ramp(buff, 4, 0.8f, 1.12f), [black, white, soot, rivet]));
    }

    /// <summary>
    /// A chart on a table: pale blue water with depth figures as specks, a buff coast in one corner, a
    /// course ruled in pencil, and one small island ringed in red.
    /// </summary>
    public static Canvas ShipChart()
    {
        Rgba sea = C(0xB8CCD0), land = C(0xC8B888), ink = C(0x3A4650), pencil = C(0x6A6A6A), red = C(0xA02A22), edge = C(0xE0DCC8);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            if (x < 2 || y < 2 || x >= S - 2 || y >= S - 2)
            {
                return edge;
            }

            if (x % 16 == 0 || y % 16 == 0)
            {
                return sea.Scaled(0.9f);
            }

            bool coast = x + y * 0.6f + 6f * Noise.Smooth(x, y, S, 8, 891) < 22f;
            return coast ? land : Noise.Hash(x / 3, y / 4, 892) > 0.93f ? ink : sea;
        });

        // The course: from the coast down to the island.
        for (int i = 0; i < 30; i++)
        {
            canvas[14 + i, 16 + i] = pencil;
        }

        // The island, and the ring round it.
        canvas.Disc(46, 48, 2.2f, land);
        for (int step = 0; step < 48; step++)
        {
            float angle = step * MathF.Tau / 48f;
            canvas[(int)MathF.Round(46 + 6.5f * MathF.Cos(angle)), (int)MathF.Round(48 + 6.5f * MathF.Sin(angle))] = red;
        }

        return canvas.Quantise([sea, sea.Scaled(0.9f), land, ink, pencil, red, edge]);
    }

    /// <summary>
    /// A mark painted on black plating beside the ladder, where a ship's load mark goes: a white ring
    /// with one white line through it. A load mark's line lies level. This one stands upright.
    /// </summary>
    public static Canvas LoadMark()
    {
        Rgba plate = C(0x1A1C1E), seam = C(0x0C0D0E), white = C(0xC8C8BC), rust = C(0x4A2A18);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y % 16 == 0 ? seam : Noise.Hash(x, y / 16, 901) > 0.95f ? rust : Worn(plate, x, y, S, 8, 902, 0.1f));
        canvas.Disc(32, 32, 15f, white).Disc(32, 32, 12f, plate).Rect(30, 8, 4, 48, white);
        return canvas.Change((x, y, pixel) => pixel.DistanceSquared(white) < 40 && Noise.Hash(x, y, 903) > 0.9f ? plate : pixel)
            .Quantise(Join(Ramp(plate, 3, 0.8f, 1.3f), [seam, white, rust]));
    }

    /// <summary>
    /// What is in the second hold: a long grey steel case on a cradle, banded, with a yellow panel of
    /// warnings and the shipper's stencil in white blocks.
    /// </summary>
    public static Canvas CargoCase()
    {
        Rgba steel = C(0x5E666A), band = C(0x30363A), yellow = C(0xC8A020), ink = C(0x16140E), white = C(0xD0D0C8), bolt = C(0x8A9296);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 is 0 or 1 or 2)
            {
                return y % 8 == 4 ? bolt : band;
            }

            if (y is < 3 or >= S - 3)
            {
                return band;
            }

            return Worn(steel, x, y, S, 16, 911, 0.07f);
        });
        canvas.Rect(8, 10, 18, 14, yellow).Rect(10, 12, 14, 2, ink).Rect(10, 16, 9, 2, ink).Rect(10, 20, 12, 2, ink);
        int at = 38;
        foreach (int wide in (int[])[4, 3, 5, 2, 4])
        {
            canvas.Rect(at, 40, wide, 6, white);
            at += wide + 1;
        }

        canvas.Rect(38, 50, 3, 5, white).Rect(43, 50, 5, 5, white).Rect(50, 50, 3, 5, white);
        return canvas.Quantise(Join(Ramp(steel, 5, 0.8f, 1.15f), [band, yellow, ink, white, bolt]));
    }

    /// <summary>
    /// A deck with the sea running across it (R34): dark water with the red plating showing through in
    /// the troughs, and streaks and rags of foam drawn out the way it runs. It is slid across the well
    /// deck, so it tiles both ways.
    /// </summary>
    public static Canvas DeckAwash()
    {
        Rgba water = C(0x1C2A34), deep = C(0x121C24), oxide = C(0x4A322C), foam = C(0xB8C4C8), spume = C(0x6C7E86);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float streak = Noise.Stretched(x, y, S, 4, 16, 921), rag = Noise.Cloud(x, y, S, 8, 922), depth = Noise.Cloud(x, y, S, 16, 923);
            if (streak > 0.72f && rag > 0.42f)
            {
                return rag > 0.6f ? foam : spume;
            }

            if (depth < 0.3f)
            {
                // A trough: the deck shows through, and its welds.
                return x % 32 == 0 || y % 32 == 0 ? deep : Worn(oxide, x, y, S, 8, 924, 0.1f);
            }

            return streak > 0.6f ? spume.Scaled(0.7f) : water.Mixed(deep, depth - 0.3f);
        }).Quantise(Join(Ramp(water, 4, 0.75f, 1.25f), Ramp(oxide, 3, 0.8f, 1.1f), [deep, foam, spume, spume.Scaled(0.7f)]));
    }

    /// <summary>
    /// A ship's wheel seen face on, not tiling, with the air between its spokes left clear: a wooden rim
    /// with a brass band, eight spokes that run out past the rim as handles, a brass boss.
    /// </summary>
    public static Canvas ShipWheel()
    {
        Rgba wood = C(0x7A5230), dark = C(0x4A3018), brass = C(0xC8A848);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f, far = MathF.Sqrt(dx * dx + dy * dy);
            if (far < 5f)
            {
                return far < 2f ? dark : brass;
            }

            // Eight spokes: how far this pixel lies from the nearest of them, across it.
            float angle = MathF.Atan2(dy, dx), nearest = MathF.Round(angle / (MathF.PI / 4f)) * (MathF.PI / 4f);
            float across = MathF.Abs(MathF.Sin(angle - nearest)) * far;
            bool spoke = across < 1.4f && far < 31f, handle = far > 25f;
            if (far is > 19f and < 24.5f)
            {
                return far is > 21f and < 22.5f ? brass : spoke ? dark : wood;
            }

            return spoke ? (handle ? wood.Scaled(1.15f) : dark.Mixed(wood, 0.5f)) : Rgba.Clear;
        }).Quantise([wood, wood.Scaled(1.15f), dark, dark.Mixed(wood, 0.5f), brass]);
    }

    /// <summary>
    /// A ship's boat's side, across only: white planking laid in strakes, each casting a line of shadow
    /// on the one below, a dark rubbing strake along the top, and a grab line looped along under it.
    /// </summary>
    public static Canvas BoatHull()
    {
        Rgba white = C(0xC4C8C0), shade = C(0x8A9090), strake = C(0x3A2A1E), line = C(0x9A8A5A), stain = C(0xA8A490);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y < 6)
            {
                return y == 5 ? strake.Scaled(0.7f) : strake;
            }

            // The grab line: a shallow loop every sixteen pixels.
            int loop = 9 + (int)MathF.Round(3f * MathF.Sin(x % 16 * MathF.PI / 16f));
            if (y == loop)
            {
                return line;
            }

            int plank = (y - 6) % 10;
            if (plank == 9)
            {
                return shade;
            }

            return Noise.Hash(x / 3, y / 10, 931) > 0.9f && plank > 5 ? stain : Worn(white, x, y, S, 16, 932, 0.05f);
        }).Quantise(Join(Ramp(white, 4, 0.85f, 1.08f), [shade, strake, strake.Scaled(0.7f), line, stain]));
    }

    /// <summary>
    /// A port in a cabin's side, not tiling: the cream paint of the bulkhead, a brass ring with its
    /// dogs, and black glass with rain running down it and one cold glint.
    /// </summary>
    public static Canvas ShipPort()
    {
        Rgba cream = C(0xA8A48C), brass = C(0xB89848), dog = C(0x7A6430), glass = C(0x0C1218), rain = C(0x3A4A58), glint = C(0x8A9AA8), shadow = C(0x6E6A58);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float dx = x + 0.5f - S / 2f, dy = y + 0.5f - S / 2f, far = MathF.Sqrt(dx * dx + dy * dy);
            if (far > 27f)
            {
                return far < 29f && dy > 0f ? shadow : Worn(cream, x, y, S, 16, 941, 0.05f);
            }

            if (far > 20f)
            {
                // The ring, and a dog at each quarter.
                bool atDog = (MathF.Abs(dx) < 3f || MathF.Abs(dy) < 3f) && far > 22f;
                return atDog ? dog : far > 25.5f ? dog : brass;
            }

            if (dx is > -12f and < -7f && dy is > -13f and < -9f)
            {
                return glint;
            }

            return Noise.Hash(x, 0, 942) > 0.78f && Noise.Hash(x, y / 7, 943) > 0.4f ? rain : glass;
        }).Quantise(Join(Ramp(cream, 3, 0.9f, 1.06f), [brass, dog, glass, rain, glint, shadow]));
    }
}
