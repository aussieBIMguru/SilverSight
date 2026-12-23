using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>A camp in the snow: the ground, a trodden path, a wire fence, timber huts and a line of pines.</summary>
internal static class SnowPainters
{
    private const int S = 64;

    /// <summary>Snow lying at night: pale blue-grey, drifted, with a few sparkles.</summary>
    public static Canvas Snow()
    {
        Rgba snow = C(0xB4C0CC), shade = C(0x8894A6), glint = C(0xE4ECF2);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float drift = Noise.Stretched(x, y, S, 32, 16, 61) * 0.6f + Noise.Cloud(x, y, S, 8, 62) * 0.4f;
            Rgba colour = shade.Mixed(snow, Math.Clamp(drift * 1.5f - 0.1f, 0f, 1f));
            return Noise.Grain(x, y, S, 63) > 0.975f ? glint : colour;
        }).Quantise(Join(Ramp(snow, 6, 0.74f, 1.08f), [glint]));
    }

    /// <summary>Snow trodden to a path: darker, rutted along its length, with boot marks.</summary>
    public static Canvas SnowPath()
    {
        Rgba packed = C(0x8C96A0), rut = C(0x5E6670), snow = C(0xAAB6C2);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float ruts = Noise.Stretched(x, y, S, 4, 32, 64);
            float patch = Noise.Cloud(x, y, S, 16, 65);
            Rgba colour = ruts > 0.62f ? rut.Mixed(packed, (1f - ruts) * 2f) : packed.Mixed(snow, Math.Clamp(patch * 1.4f - 0.3f, 0f, 1f));
            return Noise.Grain(x, y, S, 66) > 0.95f ? colour.Scaled(0.82f) : colour;
        }).Quantise(Join(Ramp(packed, 5, 0.7f, 1.2f), Ramp(rut, 2, 0.9f, 1.1f)));
    }

    /// <summary>A chain-link fence: a diamond mesh you see through, a top rail, and three strands of wire above it.</summary>
    public static Canvas FenceWire()
    {
        Rgba wire = C(0x7C848A), light = C(0xA8B0B4), post = C(0x4A5054);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int y = 12; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                // Two sets of diagonals, eight pixels apart.
                if ((x + y) % 8 == 0 || (x - y + S) % 8 == 0)
                {
                    canvas[x, y] = (x + y) % 16 == 0 ? light : wire;
                }
            }
        }

        canvas.Rect(0, 11, S, 2, post).Rect(0, 11, S, 1, light);
        canvas.Rect(0, 2, S, 1, wire).Rect(0, 5, S, 1, wire).Rect(0, 8, S, 1, wire);
        canvas.Rect(0, 0, 3, S, post).Rect(0, 0, 1, S, light);
        canvas.Rect(0, S - 2, S, 2, post);
        return canvas.Quantise([wire, light, post]);
    }

    /// <summary>The edge of a pine wood at night: black firs of three heights against the sky, snow on their boughs.</summary>
    public static Canvas Treeline()
    {
        // The snow is dim and only on some boughs: bright, and on every tier of every tree at the same
        // heights, it showed at night as rows of dashes with no trees under them (first review, 24 Dec 2026).
        Rgba fir = C(0x10181A), bough = C(0x1C2A2A), snow = C(0x303C44);
        Canvas canvas = new(S, S, Rgba.Clear);
        (int Centre, int Top, int Half)[] trees = [(8, 4, 9), (24, 14, 8), (40, 0, 10), (56, 10, 8)];
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                foreach ((int centre, int top, int half) in trees)
                {
                    // Wrapped across, so the wood has no seam.
                    int away = Math.Min(Math.Abs(x - centre), S - Math.Abs(x - centre));
                    if (y < top)
                    {
                        continue;
                    }

                    // A fir is tiers of boughs, each wider than the one above and cut back under it.
                    int tier = (y - top) % 9, tierNumber = (y - top) / 9;
                    float width = 1f + (y - top) * half / 40f + tier * 0.45f;
                    if (away <= width)
                    {
                        // Solid: blotches of the paler green, not a hatch the eye reads as a net.
                        bool snowed = tier == 0 && away > 1 && away < width - 1f && Noise.Hash(centre + tierNumber * 7, x / 2, 67) > 0.78f;
                        canvas[x, y] = snowed ? snow : Noise.Cloud(x, y, S, 8, 66) > 0.62f ? bough : fir;
                    }
                }

                // Below the boughs it is all trunks and dark.
                if (y > 44 && canvas[x, y].A == 0)
                {
                    canvas[x, y] = fir;
                }
            }
        }

        return canvas.Quantise([fir, bough, snow]);
    }

    /// <summary>
    /// The inside of a pine wood at night, as a wall: trunks and dark between them, with no outline of a
    /// tree in it, so it can be any height without trees standing on trees (Gavin, 24 Dec 2026: "the
    /// tree perimeter texture is stacked trees"). The tree tops are <see cref="Treeline"/>, stood behind it.
    /// </summary>
    public static Canvas WoodDark()
    {
        Rgba fir = C(0x10181A), bough = C(0x1C2A2A), trunk = C(0x181412);
        return new Canvas(S, S).Paint((x, y) =>
        {
            bool stem = x % 16 is 3 or 4 || x % 16 == 11;
            float cloud = Noise.Cloud(x, y, S, 8, 61) * 0.6f + Noise.Grain(x, y, S, 62) * 0.4f;
            return stem && cloud < 0.6f ? trunk : cloud > 0.62f ? bough : fir;
        }).Quantise([fir, bough, trunk]);
    }

    /// <summary>The wall of a timber hut: tarred boards laid across, nail heads, frost in the grain.</summary>
    public static Canvas TimberWall()
    {
        Rgba board = C(0x5A4A3C), gap = C(0x241C16), frost = C(0x8A8A86);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y % 8;
            if (row == 0)
            {
                return gap;
            }

            Rgba colour = Worn(board, x, y / 8 * 8, S, 16, 67 + y / 8, 0.2f);
            colour = colour.Scaled(row == 1 ? 1.14f : row == 7 ? 0.84f : 1f);
            bool nail = row == 4 && x % 32 == 6;
            bool frosted = Noise.Stretched(x, y, S, 16, 2, 68) > 0.78f;
            return nail ? gap : frosted ? colour.Mixed(frost, 0.45f) : colour;
        }).Quantise(Join(Ramp(board, 7, 0.7f, 1.3f), [gap, frost]));
    }

    /// <summary>A lit window of a hut at night, seen from outside: warm glass in a dark frame with a cross bar.</summary>
    public static Canvas WindowLit()
    {
        Rgba glow = C(0xE8C070), dim = C(0xB08840), frame = C(0x2A2420);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            int edge = Math.Min(Math.Min(x, y), Math.Min(31 - x, 31 - y));
            if (edge < 3 || x is 15 or 16 || y is 15 or 16)
            {
                return frame;
            }

            return (x + y * 2) % 11 < 2 ? dim : glow;
        }).Quantise([glow, dim, frame]);
    }

    /// <summary>
    /// Fir needles at night, as a material: dark greens in a broken pattern with holes through it and a
    /// little snow caught on top of the clumps. It is put on plain shapes to make a tree; it is not a
    /// picture of one.
    /// </summary>
    public static Canvas Foliage()
    {
        Rgba deep = C(0x16281E), green = C(0x244030), pale = C(0x35563E), snow = C(0x8898A0);
        Canvas canvas = new(S, S, Rgba.Clear);
        for (int y = 0; y < S; y++)
        {
            for (int x = 0; x < S; x++)
            {
                float clump = Noise.Cloud(x, y, S, 8, 71) * 0.65f + Noise.Grain(x, y, S, 72) * 0.35f;
                if (clump < 0.4f)
                {
                    continue;
                }

                // Snow sits where a clump has nothing above it.
                bool top = Noise.Cloud(x, (y + S - 2) % S, S, 8, 71) * 0.65f + Noise.Grain(x, (y + S - 2) % S, S, 72) * 0.35f < 0.4f;
                canvas[x, y] = top && Noise.Grain(x, y, S, 73) > 0.45f ? snow : clump > 0.66f ? pale : clump > 0.52f ? green : deep;
            }
        }

        return canvas.Quantise([deep, green, pale, snow]);
    }
    /// <summary>
    /// A carriage window, to look through: a dark wooden frame with a bar across it, and glass that is
    /// only a few faint streaks of reflection.
    /// </summary>
    public static Canvas WindowPane()
    {
        Rgba frame = C(0x2E2620), edge = C(0x4A3E34), glint = C(0x8CA0AC);
        Canvas canvas = new(S, S, Rgba.Clear);
        canvas.Rect(0, 0, S, 4, frame).Rect(0, S - 4, S, 4, frame).Rect(0, 0, 4, S, frame).Rect(S - 4, 0, 4, S, frame);
        canvas.Rect(0, 30, S, 3, frame).Rect(4, 4, S - 8, 1, edge).Rect(4, 4, 1, S - 8, edge);
        for (int i = 0; i < 18; i++)
        {
            canvas[14 + i, 26 - i] = glint;
            canvas[40 + i / 2, 54 - i] = glint;
        }

        return canvas.Quantise([frame, edge, glint]);
    }
    /// <summary>
    /// The inside of a railway carriage, floor to ceiling in one repeat, three panels across: a polished
    /// wooden dado to the height of a window sill with a rail on top of it, plain cream panels above to
    /// the height of a window's head, a narrow frieze and a cornice. Joints are thin and regular. A level
    /// that sets its windows and seats out on the panel's width has them all line up.
    /// </summary>
    public static Canvas CarriagePanel()
    {
        Rgba wood = C(0x5C3626), rail = C(0x3A2018), cream = C(0xC4B898), frieze = C(0xA89C80), joint = C(0x8E8468), shine = C(0x7A4A34);
        int[] joints = [0, 21, 43];
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Row 0 is the ceiling, the last row the floor: 64 rows for three panels' height.
            int up = S - 1 - y;
            bool onJoint = Array.IndexOf(joints, x) >= 0, besideJoint = Array.IndexOf(joints, x - 1) >= 0;
            if (up < 2)
            {
                return rail;
            }

            if (up < 24)
            {
                // The dado: one board to a panel, a fine grain down it, and a moulded edge.
                Rgba board = Worn(wood, x / 3 * 3, up / 12, S, 8, 81, 0.06f);
                return onJoint ? rail : besideJoint ? shine : up is 3 or 22 ? shine : board;
            }

            if (up < 26)
            {
                return up == 25 ? shine : rail;
            }

            if (up < 48)
            {
                return onJoint ? joint : cream.Scaled(1f - (x % 21 == 20 ? 0.05f : 0f));
            }

            if (up < 49)
            {
                return rail;
            }

            return up > 61 ? rail : onJoint ? joint : frieze;
        }).Quantise(Join(Ramp(wood, 4, 0.85f, 1.15f), [rail, cream, cream.Scaled(0.95f), frieze, joint, shine]));
    }
    /// <summary>
    /// Street setts at dusk: small squared stones in broken courses, worn darker down the middle of each,
    /// with a little wet shine.
    /// </summary>
    public static Canvas Cobbles()
    {
        Rgba stone = C(0x4A4844), joint = C(0x24221F), wet = C(0x6A6C70);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int row = y / 8, shifted = (x + (row % 2 == 0 ? 0 : 5)) % S;
            if (y % 8 == 0 || shifted % 10 == 0)
            {
                return joint;
            }

            Rgba sett = Worn(stone, shifted / 10 * 10, row * 8, S, 8, 91, 0.16f);
            return Noise.Grain(x, y, S, 92) > 0.86f ? wet : sett;
        }).Quantise(Join(Ramp(stone, 5, 0.8f, 1.2f), [joint, wet]));
    }

    /// <summary>
    /// The front of an old town house, one storey of it: ochre stucco under a string course, and two tall
    /// windows with their shutters folded back, one with a lamp lit behind it and one dark.
    /// </summary>
    public static Canvas FacadeTown()
    {
        Rgba stucco = C(0x8A7A5C), course = C(0x6A5C44), shutter = C(0x3C4A3A), frame = C(0x2A2420), lit = C(0xE0B868), dark = C(0x1C222C);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y < 4 || y > 60)
            {
                return y is 3 or 61 ? frame : course;
            }

            // Two bays of 32: a window 12 wide in the middle of each, shutters 4 wide either side.
            int inBay = x % 32, bay = x / 32;
            bool tall = y is >= 14 and <= 52;
            if (tall && inBay is >= 10 and <= 21)
            {
                bool bar = inBay is 10 or 21 or 15 or 16 || y is 14 or 52 or 32 or 33;
                return bar ? frame : bay == 0 ? lit.Scaled(0.85f + 0.15f * Noise.Grain(x, y, S, 93)) : dark;
            }

            if (tall && (inBay is >= 6 and <= 9 || inBay is >= 22 and <= 25))
            {
                return y % 4 == 0 ? frame : shutter;
            }

            if (y is 53 or 54 && inBay is >= 8 and <= 23)
            {
                return course;
            }

            return Worn(stucco, x, y, S, 8, 94, 0.1f);
        }).Quantise(Join(Ramp(stucco, 4, 0.88f, 1.1f), Ramp(lit, 3, 0.85f, 1f), [course, shutter, frame, dark]));
    }

    /// <summary>
    /// A church window seen from the street with the lamps lit inside: a tall pointed light in a stone
    /// wall, leaded into small panes of amber, blue and red.
    /// </summary>
    public static Canvas ChurchWindow()
    {
        Rgba stone = C(0x6E6A62), dark = C(0x3A3834), lead = C(0x1E1C1A), amber = C(0xD8A848), blue = C(0x3C68A8), red = C(0xA83C34);
        return new Canvas(32, 64).Paint((x, y) =>
        {
            // A lancet 16 wide: straight sides below, drawn in to a point over the top fourteen rows.
            float half = y < 6 ? 0f : y < 20 ? 8f * MathF.Sqrt((y - 6) / 14f) : y < 58 ? 8f : 0f;
            float away = MathF.Abs(x - 15.5f);
            if (away > half + 1.5f)
            {
                return (x * 7 + y * 3) % 11 == 0 ? dark : stone;
            }

            if (away > half || y is 58 or 59)
            {
                return dark;
            }

            if (x is 15 or 16 || x % 4 == 3 || y % 6 == 1)
            {
                return lead;
            }

            return ((x / 4 + y / 6) % 3) switch { 0 => amber, 1 => blue, _ => (x / 4) % 2 == 0 ? red : amber };
        }).Quantise([stone, dark, lead, amber, blue, red]);
    }

    /// <summary>An enamel house number: white, a black rim, and the figures 14.</summary>
    public static Canvas SignFourteen()
    {
        Rgba plate = C(0xE8E4D8), ink = C(0x1A1A1E);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Math.Min(Math.Min(x, y), Math.Min(31 - x, 31 - y)) < 2 ? ink : plate);
        canvas.Rect(8, 7, 3, 18, ink).Rect(6, 9, 2, 2, ink);
        canvas.Rect(15, 7, 3, 11, ink).Rect(15, 16, 11, 3, ink).Rect(22, 7, 3, 18, ink);
        return canvas.Quantise([plate, ink]);
    }

    /// <summary>A painted board for a wash house: a white ground, a tap, a drop falling from it and water below.</summary>
    public static Canvas SignWash()
    {
        Rgba board = C(0xE4E0D0), frame = C(0x2A2420), water = C(0x2C6CB0), tap = C(0x50545A);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Math.Min(Math.Min(x, y), Math.Min(31 - x, 31 - y)) < 2 ? frame : board);
        canvas.Rect(6, 6, 14, 3, tap).Rect(17, 6, 3, 8, tap).Rect(9, 3, 3, 4, tap);
        canvas.Disc(18.5f, 18f, 2.6f, water).Rect(18, 14, 2, 3, water);
        for (int x = 5; x < 27; x++)
        {
            canvas[x, 25 + ((x / 3) % 2)] = water;
            canvas[x, 27 + ((x / 3 + 1) % 2)] = water;
        }

        return canvas.Quantise([board, frame, water, tap]);
    }

    /// <summary>The front of a fur cap: dark fur with a small metal badge.</summary>
    public static Canvas CapFur()
    {
        Rgba fur = C(0x3A3028), badge = C(0xB0A070);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(fur, x, y, 32, 4, 69, 0.3f));
        canvas.Disc(15.5f, 15.5f, 3f, badge);
        return canvas.Quantise(Join(Ramp(fur, 5, 0.6f, 1.4f), [badge]));
    }

    /// <summary>The front of a greatcoat: grey wool, a row of buttons and a belt.</summary>
    public static Canvas Greatcoat()
    {
        Rgba wool = C(0x5C646A), button = C(0xB0A070), belt = C(0x30281E);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(wool, x, y, 32, 8, 70, 0.12f).Scaled(x is 15 or 16 ? 0.8f : 1f));
        canvas.Rect(0, 20, 32, 3, belt).Rect(14, 19, 4, 5, button);
        foreach (int y in (int[])[4, 10, 15, 27])
        {
            canvas.Rect(11, y, 2, 2, button).Rect(19, y, 2, 2, button);
        }

        return canvas.Quantise(Join(Ramp(wool, 5, 0.75f, 1.15f), [button, belt]));
    }
}
