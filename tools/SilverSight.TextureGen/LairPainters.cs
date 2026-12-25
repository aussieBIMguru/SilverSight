using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>
/// A base inside a volcano (LAIR): lava and the ropy rock it leaves, a monorail's bed, beam and works
/// car, the pale panels with a teal band that Varrick builds everything in, reactor plant, the crater's
/// wall, a cinema screen, a pane no round goes through, and his dinner plates. All our own.
/// </summary>
internal static class LairPainters
{
    private const int S = 64;

    private static readonly Rgba Teal = C(0x1E8A86);

    /// <summary>Lava: bright where it runs, with plates of dark crust drifting on it and a red edge round each.</summary>
    public static Canvas Lava()
    {
        Rgba white = C(0xFFE890), yellow = C(0xFFB830), orange = C(0xF06A12), red = C(0xA82408), crust = C(0x2A1410), dark = C(0x160A08);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float plate = Noise.Cloud(x, y, S, 16, 1501), heat = Noise.Stretched(x, y, S, 32, 8, 1502);
            if (plate > 0.6f)
            {
                return plate > 0.66f ? (Noise.Grain(x, y, S, 1503) > 0.7f ? dark : crust) : red;
            }

            float glow = (0.6f - plate) * 2.2f + heat * 0.5f;
            return glow > 1.05f ? white : glow > 0.78f ? yellow : glow > 0.4f ? orange : red;
        }).Quantise([white, yellow, orange, red, crust, dark]);
    }

    /// <summary>Lava rock: dark brown-black in ropes that ran sideways and set, with a dull red in the deepest folds.</summary>
    public static Canvas LavaRock()
    {
        Rgba rock = C(0x34282A), shade = C(0x201819), fold = C(0x120C0C), lit = C(0x4C3C3A), ember = C(0x5A2416);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Ropes: bands that sag and rise across the face.
            float sag = Noise.Stretched(x, y, S, 32, 64, 1511) * 12f + Noise.Stretched(x, y, S, 8, 64, 1512) * 3f;
            float band = ((y + sag) % 8f + 8f) % 8f;
            float cloud = Noise.Cloud(x, y, S, 16, 1513);
            if (band < 1.2f)
            {
                return cloud > 0.62f ? ember : fold;
            }

            return band < 2.6f ? shade : band > 6.2f ? lit : cloud > 0.6f ? lit : cloud < 0.36f ? shade : rock;
        }).Quantise([rock, shade, fold, lit, ember]);
    }

    /// <summary>The monorail's bed: oiled concrete in cast slabs, a drain down each side, tyre marks.</summary>
    public static Canvas RailBed()
    {
        Rgba slab = C(0x4A4C4E), joint = C(0x26282A), oil = C(0x303234), pale = C(0x5C5E60), drain = C(0x18191A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            Rgba colour = Worn(slab, x, y, S, 16, 1521, 0.12f);
            return Noise.Stretched(x, y, S, 64, 4, 1522) > 0.72f ? colour.Mixed(oil, 0.6f) : Noise.Cloud(x, y, S, 8, 1523) > 0.7f ? pale : colour;
        });
        for (int x = 0; x < S; x += 32)
        {
            canvas.Rect(x, 0, 1, S, joint);
        }

        canvas.Rect(0, 3, S, 2, drain).Rect(0, S - 5, S, 2, drain).Rect(0, 5, S, 1, pale).Rect(0, S - 6, S, 1, pale);
        return canvas.Quantise(Join(Ramp(slab, 5, 0.6f, 1.2f), [joint, oil, drain]));
    }

    /// <summary>The beam the cars ride: pale precast concrete, a steel running strip, bolts at every joint.</summary>
    public static Canvas MonorailBeam()
    {
        Rgba concrete = C(0x8C8E88), joint = C(0x4C4E4A), steel = C(0x5A626A), shine = C(0xA8B4BE), stain = C(0x6A6C64);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            Rgba colour = Worn(concrete, x, y, S, 16, 1531, 0.08f);
            return Noise.Stretched(x, y, S, 4, 32, 1532) > 0.8f ? colour.Mixed(stain, 0.5f) : colour;
        });
        canvas.Rect(0, 0, S, 7, steel).Rect(0, 1, S, 1, shine).Rect(0, 7, S, 1, joint);
        for (int x = 0; x < S; x += 32)
        {
            canvas.Rect(x, 8, 1, S - 8, joint);
            canvas[x + 3, 12] = joint;
            canvas[x + 3, 50] = joint;
            canvas[x + 29, 12] = joint;
            canvas[x + 29, 50] = joint;
        }

        return canvas.Quantise(Join(Ramp(concrete, 4, 0.75f, 1.1f), [joint, steel, shine, stain]));
    }

    /// <summary>The side of a works car: yellow, a black skirt, a teal band, dark windows, and hazard chevrons at each end.</summary>
    public static Canvas WorksCar()
    {
        Rgba yellow = C(0xD8A81C), shade = C(0xA07A10), black = C(0x18181A), glass = C(0x1C2C34), glint = C(0x4A6878), rivet = C(0x7C600C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(yellow, x, y, S, 16, 1541, 0.07f));
        canvas.Rect(0, S - 12, S, 12, black).Rect(0, S - 13, S, 1, shade);
        canvas.Rect(0, 30, S, 4, Teal).Rect(0, 34, S, 1, shade);
        for (int x = 4; x < S; x += 20)
        {
            canvas.Panel(x, 8, 14, 16, glass, black, glint);
            canvas.Rect(x + 2, 10, 3, 1, glint);
        }

        for (int x = 0; x < S; x += 8)
        {
            canvas[x + 2, 3] = rivet;
            canvas[x + 2, 40] = rivet;
        }

        // Chevrons along the skirt.
        for (int y = S - 10; y < S - 2; y++)
        {
            for (int x = 0; x < S; x++)
            {
                if ((x + y) / 4 % 2 == 0)
                {
                    canvas[x, y] = yellow;
                }
            }
        }

        canvas.Rect(0, 0, S, 2, shade);
        return canvas.Quantise(Join(Ramp(yellow, 4, 0.7f, 1.08f), [black, glass, glint, rivet, Teal]));
    }

    /// <summary>The skin of Varrick's own monorail cars: cream above a teal waist, a dark skirt, a chrome strip, and rivets. No windows: those are cut in it.</summary>
    public static Canvas LairCar()
    {
        Rgba cream = C(0xD8D0B8), shade = C(0xA8A08C), skirt = C(0x20262A), chrome = C(0xC4CCD2), rivet = C(0x8C8674);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(cream, x, y, S, 16, 1621, 0.05f));
        canvas.Rect(0, 34, S, 14, Teal).Rect(0, 33, S, 1, chrome).Rect(0, 48, S, 1, chrome).Rect(0, 49, S, 15, skirt).Rect(0, 0, S, 2, shade);
        for (int x = 0; x < S; x += 16)
        {
            canvas.Rect(x, 2, 1, 31, shade);
            canvas[x + 4, 5] = rivet;
            canvas[x + 12, 5] = rivet;
            canvas[x + 4, 29] = rivet;
            canvas[x + 12, 29] = rivet;
        }

        return canvas.Quantise(Join(Ramp(cream, 4, 0.8f, 1.06f), [skirt, chrome, rivet, Teal]));
    }

    /// <summary>The base's wall: pale grey-green pressed panels, a seam between each, and a teal band at shoulder height.</summary>
    public static Canvas LairWall()
    {
        Rgba panel = C(0xA6ACA4), seam = C(0x5E645E), light = C(0xC4CAC2), skirting = C(0x3C403E);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(panel, x, y, S, 16, 1551, 0.05f));
        for (int x = 0; x < S; x += 32)
        {
            canvas.Rect(x, 0, 1, S, seam).Rect(x + 1, 0, 1, S, light);
        }

        canvas.Rect(0, 26, S, 5, Teal).Rect(0, 25, S, 1, seam).Rect(0, 31, S, 1, Teal.Scaled(0.6f));
        canvas.Rect(0, S - 6, S, 6, skirting).Rect(0, S - 7, S, 1, seam).Rect(0, 0, S, 1, seam);
        return canvas.Quantise(Join(Ramp(panel, 4, 0.82f, 1.12f), [seam, skirting, Teal, Teal.Scaled(0.6f)]));
    }

    /// <summary>The base's floor: dark rubber with a grid of raised studs.</summary>
    public static Canvas LairFloor()
    {
        Rgba rubber = C(0x30363A), stud = C(0x464E54), shadow = C(0x1E2226), scuff = C(0x3C4448);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Noise.Cloud(x, y, S, 16, 1561) > 0.66f ? scuff : rubber);
        for (int y = 2; y < S; y += 8)
        {
            for (int x = 2; x < S; x += 8)
            {
                canvas.Rect(x, y, 3, 3, stud).Rect(x, y + 3, 4, 1, shadow).Rect(x + 3, y, 1, 3, shadow);
            }
        }

        return canvas.Quantise([rubber, stud, shadow, scuff]);
    }

    /// <summary>The reactor pit's wall: concrete to the waist, then plate, with a band of pipes and a teal stripe.</summary>
    public static Canvas WorksWall()
    {
        Rgba plate = C(0x5A646A), dark = C(0x2E3438), concrete = C(0x7A7C76), pipe = C(0x8A9298), shine = C(0xB8C2C8);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y > 40 ? Worn(concrete, x, y, S, 16, 1571, 0.1f) : Worn(plate, x, y, S, 16, 1572, 0.08f));
        canvas.Rect(0, 40, S, 1, dark).Rect(0, 12, S, 3, Teal);
        foreach (int y in (int[])[20, 27])
        {
            canvas.Rect(0, y, S, 4, pipe).Rect(0, y, S, 1, shine).Rect(0, y + 4, S, 1, dark);
        }

        for (int x = 0; x < S; x += 16)
        {
            canvas.Rect(x, 0, 1, 40, dark);
            canvas.Rect(x + 6, 19, 3, 6, dark).Rect(x + 6, 26, 3, 6, dark);
        }

        return canvas.Quantise(Join(Ramp(plate, 3, 0.8f, 1.1f), Ramp(concrete, 3, 0.85f, 1.1f), [dark, pipe, shine, Teal]));
    }

    /// <summary>A pump's casing: grey-green plate, a row of gauges, a hand wheel, a warning plate, a band of teal.</summary>
    public static Canvas ReactorPump()
    {
        Rgba casing = C(0x586A66), dark = C(0x222A2A), light = C(0x7C908C), dial = C(0xE0DCC8), needle = C(0xC02818), brass = C(0xB08830), warn = C(0xD8A81C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(casing, x, y, S, 16, 1581, 0.09f));
        canvas.Rect(0, 0, S, 1, light).Rect(0, S - 1, S, 1, dark).Rect(0, 0, 1, S, light).Rect(S - 1, 0, 1, S, dark);
        canvas.Rect(0, 44, S, 4, Teal);
        for (int i = 0; i < 3; i++)
        {
            float cx = 12f + i * 20f;
            canvas.Disc(cx, 14f, 6.5f, dark).Disc(cx, 14f, 5.2f, dial);
            canvas.Rect((int)cx, 10 + i, 1, 5 - i, needle);
        }

        canvas.Disc(20f, 34f, 6f, brass).Disc(20f, 34f, 3.6f, casing).Disc(20f, 34f, 1.4f, dark);
        canvas.Panel(38, 28, 18, 11, warn, light, dark);
        canvas.Rect(41, 31, 12, 1, dark).Rect(41, 34, 9, 1, dark);
        for (int x = 4; x < S; x += 8)
        {
            canvas[x, 3] = dark;
            canvas[x, S - 4] = dark;
        }

        for (int x = 6; x < S - 6; x += 4)
        {
            canvas.Rect(x, 52, 2, 8, dark);
        }

        return canvas.Quantise(Join(Ramp(casing, 4, 0.75f, 1.15f), [dark, light, dial, needle, brass, warn, Teal]));
    }

    /// <summary>The inside wall of a crater: black and rust-red rock in great upright ribs, lit from below.</summary>
    public static Canvas CraterWall()
    {
        Rgba rock = C(0x3A2622), shade = C(0x1E1412), rib = C(0x100A0A), lit = C(0x6A3420), hot = C(0x9A4418);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float column = Noise.Stretched(x, y, S, 8, 64, 1591), cloud = Noise.Cloud(x, y, S, 16, 1592);
            if (MathF.Abs(column - 0.5f) < 0.04f)
            {
                return rib;
            }

            // The lake's light on it, strongest at the foot.
            float glow = y / (float)S * 0.7f + cloud * 0.5f;
            return glow > 0.95f ? hot : glow > 0.72f ? lit : column > 0.6f ? rock : cloud < 0.4f ? shade : rock;
        }).Quantise([rock, shade, rib, lit, hot]);
    }

    /// <summary>
    /// A pane no round goes through: all of it a hole but a chrome frame with a green edge inside it, and
    /// one glint. (R34: it had wire in it every quarter of its width, which with a man behind it was a
    /// grid of dots over his face.)
    /// </summary>
    public static Canvas ArmouredGlass()
    {
        Rgba frame = C(0xB8C0C6), edge = C(0x4E7A70), glint = C(0xCFE6DC);
        Canvas canvas = new(S, S, Rgba.Clear);
        canvas.Rect(0, 0, S, 2, frame).Rect(0, S - 2, S, 2, frame).Rect(0, 0, 2, S, frame).Rect(S - 2, 0, 2, S, frame);
        canvas.Rect(2, 2, S - 4, 1, edge).Rect(2, S - 3, S - 4, 1, edge).Rect(2, 2, 1, S - 4, edge).Rect(S - 3, 2, 1, S - 4, edge);
        for (int i = 0; i < 9; i++)
        {
            canvas[10 + i, 18 - i] = glint;
        }

        return canvas;
    }

    /// <summary>The glass of the car you ride in: all of it a hole, with a chrome line along its foot and its head.</summary>
    public static Canvas CarGlass()
    {
        Rgba chrome = C(0xB8C0C6), shade = C(0x5A6268);
        Canvas canvas = new(S, S, Rgba.Clear);
        canvas.Rect(0, 0, S, 1, chrome).Rect(0, 1, S, 1, shade).Rect(0, S - 2, S, 1, shade).Rect(0, S - 1, S, 1, chrome);
        return canvas;
    }

    /// <summary>
    /// One of Varrick's dinner plates, from above: white china with a gold rim, and in the middle of it,
    /// in dark blue, a circle cut by a single line (STORY: the Meridian's symbol). Clear outside the rim.
    /// </summary>
    public static Canvas DinnerPlate()
    {
        const int size = 32;
        Rgba china = C(0xEEEAE0), shade = C(0xC8C4B8), gold = C(0xB8922C), mark = C(0x1C2A5A);
        Canvas canvas = new(size, size, Rgba.Clear);
        canvas.Disc(16f, 16f, 15.4f, gold).Disc(16f, 16f, 14.2f, china).Disc(16f, 16f, 10f, shade).Disc(16f, 16f, 9.2f, china);

        // The circle, as a ring, and the one line through it and out past both sides.
        canvas.Disc(16f, 16f, 5.2f, mark).Disc(16f, 16f, 3.9f, china);
        canvas.Rect(8, 15, 16, 2, mark);
        return canvas;
    }

    /// <summary>A cinema screen with a newsreel on it: grey sky, a darker shore, a ship, scratches, and a line of white title at the foot.</summary>
    public static Canvas CinemaScreen()
    {
        Rgba sky = C(0xB4B8BC), sea = C(0x6C7278), dark = C(0x2A2C30), white = C(0xECEEF0), mid = C(0x8C9096);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            if (Noise.Hash(x, y / 21, 1601) > 0.985f)
            {
                return white;
            }

            if (y < 34)
            {
                return Noise.Cloud(x, y, S, 16, 1602) > 0.6f ? white : sky;
            }

            return (y + (int)(Noise.Cloud(x, 0, S, 16, 1603) * 6f)) % 5 == 0 ? mid : sea;
        });

        // A ship, far off; then the title bar.
        canvas.Rect(22, 30, 22, 4, dark).Rect(28, 26, 8, 4, dark).Rect(31, 20, 2, 6, dark).Rect(38, 23, 2, 7, dark);
        canvas.Rect(0, 52, S, 12, dark);
        for (int x = 8; x < S - 8; x += 3)
        {
            canvas.Rect(x, 56, 2, 3, Noise.Hash(x, 0, 1604) > 0.25f ? white : dark);
        }

        canvas.Rect(0, 0, S, 1, dark).Rect(0, 0, 1, S, dark).Rect(S - 1, 0, 1, S, dark);
        return canvas.Quantise([sky, sea, dark, white, mid]);
    }
}

// The works staff of the base inside the volcano (LAIR): a grey boiler suit. All invented; nobody real.
internal static partial class PeoplePainters
{
    private static readonly Rgba LairTeal = C(0x1C7C7A);

    /// <summary>The front of a lair guard's tunic (LOOKS.md, `lair_teal`): Varrick's teal, a dark belt, chrome buttons, no tie.</summary>
    public static Canvas UniformTeal() => Uniform(LairTeal, C(0x0E2022), C(0xC4CCD2), tie: false);

    /// <summary>Plain cloth of the same teal, for their sleeves, trousers and backs.</summary>
    public static Canvas ClothLairTeal() => Cloth(LairTeal, 1631);

    /// <summary>The front of their open helmet: a pale shell with a teal band round it and a dark rim.</summary>
    public static Canvas HelmetLair()
    {
        Rgba shell = C(0xC8CEC8), rim = C(0x20282A), chip = C(0x8A908C);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) =>
            y >= 27 ? rim : Noise.Hash(x / 2, y / 2, 1632) > 0.975f ? chip : Worn(shell, x, y, 32, 8, 1633, 0.07f).Scaled(y < 8 ? 1.1f : 1f));
        canvas.Rect(0, 15, 32, 6, LairTeal).Rect(0, 21, 32, 1, rim);
        return canvas.Quantise(Join(Ramp(shell, 5, 0.85f, 1.15f), [rim, chip, LairTeal]));
    }

    /// <summary>The front of a grey boiler suit, 64 pixels square: a zip to the collar, two flapped pockets, a teal tab on the breast.</summary>
    public static Canvas BoilerGrey()
    {
        const int size = 64;
        Rgba cloth = C(0x767C82), fold = cloth.Scaled(0.7f), lit = cloth.Scaled(1.16f), zip = C(0xB4B8BC), tab = C(0x1E8A86), belt = C(0x2C3034);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(cloth, x, y, size, 1611));

        // A stand collar, closed.
        canvas.Rect(22, 0, 20, 5, lit).Rect(22, 5, 20, 1, fold);

        // The zip, the two pockets and their flaps, the tab, a webbing belt.
        canvas.Rect(31, 5, 2, size - 5, zip).Rect(33, 5, 1, size - 5, fold).Rect(30, 6, 4, 3, zip.Scaled(1.15f));
        foreach (int x in (int[])[8, 40])
        {
            canvas.Panel(x, 16, 16, 14, cloth, lit, fold);
            canvas.Rect(x, 16, 16, 5, lit).Rect(x, 21, 16, 1, fold);
            canvas[x + 8, 19] = fold;
        }

        canvas.Rect(42, 10, 10, 4, tab).Rect(42, 14, 10, 1, fold);
        canvas.Rect(0, 42, size, 6, belt).Rect(0, 41, size, 1, fold).Rect(28, 42, 8, 6, zip);
        canvas.Rect(0, 2, 10, 1, fold).Rect(size - 10, 2, 10, 1, fold);
        return canvas.Quantise(Join(Ramp(cloth, 5, 0.65f, 1.18f), [zip, tab, belt]));
    }
}
