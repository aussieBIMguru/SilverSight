using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>The inside of a large aeroplane, flown by night (PLANE): its cabins, its wiring, what it carries, and the cloud under it. All our own.</summary>
internal static class PlanePainters
{
    private const int S = 64;

    /// <summary>A cabin's side: cream panels to the shoulder, a darker band under them, a seam to each.</summary>
    public static Canvas CabinWall()
    {
        Rgba cream = C(0xB4AC98), seam = C(0x807A6C), low = C(0x6E7480), light = C(0xC6BEAA), rail = C(0x54585E);
        return new Canvas(S, S).Paint((x, y) => y is >= 41 and < 43 ? rail : x % 32 == 0 ? seam : y >= 43 ? low : x % 32 == 1 ? light : Noise.Grain(x, y, S, 5201) > 0.94f ? light : cream).Quantise([cream, seam, low, light, rail]);
    }

    /// <summary>A cabin's roof: pale panels with a slot for the air down each.</summary>
    public static Canvas CabinRoof()
    {
        Rgba pale = C(0x9C988C), seam = C(0x6C6A62), slot = C(0x3C3C3A);
        return new Canvas(S, S).Paint((x, y) => x % 32 == 0 || y % 32 == 0 ? seam : y % 32 is 15 or 16 && x % 32 is > 6 and < 26 ? slot : pale).Quantise([pale, seam, slot]);
    }

    /// <summary>A cabin's carpet: dark blue, flecked, with a small worn check in it.</summary>
    public static Canvas CabinCarpet()
    {
        Rgba blue = C(0x2E3850), dark = C(0x252D42), fleck = C(0x5C6684);
        return new Canvas(S, S).Paint((x, y) => Noise.Grain(x, y, S, 5203) > 0.95f ? fleck : (x / 8 + y / 8) % 2 == 0 ? blue : dark).Quantise([blue, dark, fleck]);
    }

    /// <summary>Cloth on a row of seats, a seam to each cushion.</summary>
    /// <param name="cloth">The cloth's colour.</param>
    /// <param name="leather">True for buttons and creases in place of a weave.</param>
    public static Canvas Seat(int cloth, bool leather)
    {
        Rgba face = C(cloth), dark = face.Scaled(0.68f), light = face.Scaled(1.22f);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x % 32 is 0 or 31 || y % 32 == 0)
            {
                return dark;
            }

            if (leather)
            {
                return x % 16 == 8 && y % 16 == 8 ? dark : Noise.Smooth(x, y, S, 8, 5205) > 0.68f ? light : face;
            }

            return (x + y) % 8 == 0 ? light : (x - y + S) % 16 == 0 ? dark : face;
        }).Quantise([face, dark, light]);
    }

    /// <summary>The pocket on the back of a seat: netting, with a card and a paper bag in it.</summary>
    public static Canvas SeatPocket()
    {
        Rgba cloth = C(0x28324A), net = C(0x4C5670), card = C(0xD0CCBC), red = C(0xA03A30), ink = C(0x44484E);
        Canvas canvas = new(S, S, cloth);
        canvas.Rect(10, 6, 26, 40, card).Rect(12, 9, 22, 6, red).Rect(12, 20, 18, 2, ink).Rect(12, 25, 14, 2, ink).Rect(38, 14, 16, 32, card.Scaled(0.8f));
        for (int i = 0; i < S; i++)
        {
            for (int y = 28; y < S; y++)
            {
                if ((i + y) % 8 == 0 || (i - y + S) % 8 == 0 || y is 28 or 29)
                {
                    canvas[i, y] = net;
                }
            }
        }

        return canvas.Quantise([cloth, net, card, card.Scaled(0.8f), red, ink]);
    }

    /// <summary>A cabin window before dawn: a pale frame, its blind half down, and outside it dark blue going to rust at the bottom.</summary>
    public static Canvas CabinWindow()
    {
        Rgba frame = C(0xA8A290), shade = C(0x7C786A), blind = C(0x948E7E);
        Rgba[] sky = [C(0x0E1830), C(0x1A2848), C(0x34385C), C(0x64485C), C(0x9C5C4C)];
        return new Canvas(S, S).Paint((x, y) =>
        {
            float dx = MathF.Abs(x - 31.5f), dy = MathF.Abs(y - 31.5f);
            float corner = MathF.Pow(dx / 24f, 4f) + MathF.Pow(dy / 29f, 4f);
            return corner > 1f ? frame : corner > 0.78f ? shade : y < 18 ? (y % 6 == 0 ? shade : blind) : sky[Math.Clamp((y - 18) / 9, 0, 4)];
        }).Quantise(Join(sky, [frame, shade, blind]));
    }

    /// <summary>Lockers over the seats: pale doors, a catch in the middle of each.</summary>
    public static Canvas CabinLocker()
    {
        Rgba door = C(0xA8A28F), gap = C(0x5C594F), light = C(0xBCB6A2), latch = C(0x484C52);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x is 0 or 63 || y % 32 is 0 or 31 ? gap : y % 32 == 1 ? light : door);
        return canvas.Rect(26, 25, 12, 4, latch).Rect(26, 57, 12, 4, latch).Quantise([door, gap, light, latch]);
    }

    /// <summary>A strip of small lamps along the edge of an aisle.</summary>
    public static Canvas AisleLight()
    {
        Rgba strip = C(0x4C4A3C), lamp = C(0xE8D898), halo = C(0x9C9068);
        return new Canvas(S, S).Paint((x, y) => (x % 32, y % 32) is ( > 12 and < 20, _) or (_, > 12 and < 20) ? lamp : (x % 32, y % 32) is ( > 8 and < 24, _) or (_, > 8 and < 24) ? halo : strip).Quantise([strip, lamp, halo]);
    }

    /// <summary>A rack of radio and navigation boxes: black faces, a handle each side, dials and lamps.</summary>
    public static Canvas Avionics()
    {
        Rgba frame = C(0x5C6268), face = C(0x23262A), handle = C(0x9CA0A4), dial = C(0xC8C8B0), green = C(0x4CB468), amber = C(0xD89A34), red = C(0xB83A2C);
        Canvas canvas = new(S, S, frame);
        for (int row = 0; row < 4; row++)
        {
            int y = 1 + row * 16;
            canvas.Rect(2, y, 60, 14, face).Rect(4, y + 3, 2, 8, handle).Rect(58, y + 3, 2, 8, handle);
            for (int i = 0; i < 4; i++)
            {
                int x = 11 + i * 12;
                float kind = Noise.Hash(i, row, 5210);
                if (kind > 0.6f)
                {
                    canvas.Disc(x + 4f, y + 7f, 4f, dial).Rect(x + 4, y + 4, 1, 4, face);
                }
                else if (kind > 0.3f)
                {
                    canvas.Rect(x, y + 3, 2, 2, green).Rect(x + 4, y + 3, 2, 2, Noise.Hash(i, row, 5211) > 0.5f ? amber : green).Rect(x, y + 8, 8, 1, handle).Rect(x, y + 10, 6, 1, handle);
                }
                else
                {
                    canvas.Rect(x, y + 4, 8, 6, frame).Rect(x + 3, y + 6, 2, 2, Noise.Hash(i, row, 5212) > 0.7f ? red : amber);
                }
            }
        }

        return canvas.Quantise([frame, face, handle, dial, green, amber, red]);
    }

    /// <summary>A junction box's lid: grey, four screws, a yellow flash, and a lamp.</summary>
    public static Canvas JunctionBox()
    {
        Rgba lid = C(0x7C8488), dark = C(0x4A5054), yellow = C(0xD8B030), black = C(0x1C1E20), lamp = C(0xD04030), light = C(0x9AA2A6);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x < 3 || y < 3 || x > 60 || y > 60 ? dark : x is 3 or 4 || y is 3 or 4 ? light : lid);
        foreach ((int x, int y) in ((int, int)[])[(8, 8), (53, 8), (8, 53), (53, 53)])
        {
            canvas.Rect(x, y, 3, 3, dark);
        }

        for (int row = 0; row < 22; row++)
        {
            canvas.Rect(32 - row / 2, 16 + row, 1 + row, 1, yellow);
        }

        return canvas.Rect(31, 22, 3, 8, black).Rect(31, 33, 3, 3, black).Rect(16, 45, 32, 4, dark).Disc(50f, 20f, 3.5f, lamp).Quantise([lid, dark, yellow, black, lamp, light]);
    }

    /// <summary>A row of tall steel lockers, louvred, two abreast.</summary>
    public static Canvas Lockers()
    {
        Rgba door = C(0x5E6C74), gap = C(0x2C3236), light = C(0x74838C), latch = C(0xA8ACAC);
        return new Canvas(S, S).Paint((x, y) => x % 32 is 0 or 31 || y is 0 or 63 ? gap : y is > 6 and < 18 && y % 3 == 0 && x % 32 is > 6 and < 25 ? gap : x % 32 is 26 or 27 && y is > 28 and < 36 ? latch : x % 32 == 1 ? light : door).Quantise([door, gap, light, latch]);
    }

    /// <summary>A hook with an extinguisher on it and a card above.</summary>
    public static Canvas FirePoint()
    {
        Rgba board = C(0x8A8E8C), red = C(0xB43428), dark = C(0x6C1E18), black = C(0x1E2022), white = C(0xD8D6CA);
        Canvas canvas = new(S, S, board);
        return canvas.Rect(8, 4, 48, 10, red).Rect(12, 8, 40, 2, white).Rect(24, 24, 16, 36, red).Rect(24, 24, 3, 36, dark).Rect(28, 18, 8, 6, black).Rect(36, 19, 9, 2, black).Rect(43, 20, 2, 18, black).Rect(27, 36, 11, 12, white).Quantise([board, red, dark, black, white]);
    }

    /// <summary>A cold case: white shell, steel corners, a snowflake, and two catches.</summary>
    public static Canvas ColdCase()
    {
        Rgba shell = C(0xBCC4C8), steel = C(0x6C767C), light = C(0xD4DADC), blue = C(0x3A74A0);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x < 5 || x > 58 || y < 4 || y > 59 ? steel : y % 20 == 0 ? steel : y % 20 == 1 ? light : shell);
        canvas.Rect(31, 24, 2, 17, blue).Rect(24, 32, 16, 2, blue);
        for (int i = -6; i <= 6; i++)
        {
            canvas.Rect(31 + i, 32 + i, 2, 1, blue).Rect(31 - i, 32 + i, 2, 1, blue);
        }

        return canvas.Rect(12, 5, 7, 6, steel).Rect(45, 5, 7, 6, steel).Quantise([shell, steel, light, blue]);
    }

    /// <summary>A steel bottle with frost at its foot, a number, and a small ring with a line through it. No word on it.</summary>
    public static Canvas Canister()
    {
        Rgba steel = C(0x98A2A8), dark = C(0x626C72), light = C(0xC8D0D4), frost = C(0xDCE8EE), black = C(0x202428), red = C(0xA83228);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => y > 46 + (int)(Noise.Hash(x / 3, 1, 5220) * 8f) ? frost : x % 32 < 5 ? dark : x % 32 is > 12 and < 17 ? light : y is 10 or 11 ? dark : steel);
        for (int side = 0; side < S; side += 32)
        {
            canvas.Disc(side + 16f, 26f, 8f, red).Disc(side + 16f, 26f, 5.5f, light);
            for (int y = 15; y < 38; y++)
            {
                canvas.Rect(side + 18 - (y - 15) / 5, y, 2, 1, red);
            }

            canvas.Rect(side + 9, 40, 3, 4, black).Rect(side + 14, 40, 3, 4, black).Rect(side + 19, 40, 3, 4, black);
        }

        return canvas.Quantise([steel, dark, light, frost, black, red]);
    }

    /// <summary>A galley's front: drawers and little doors in brushed steel, a red catch on each.</summary>
    public static Canvas Galley()
    {
        Rgba steel = C(0x9AA0A2), gap = C(0x545A5E), light = C(0xB6BCBE), red = C(0xB0382C), vent = C(0x33383C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x % 21 == 0 || y is 0 or 20 or 42 or 63 ? gap : x % 21 == 1 ? light : steel);
        for (int column = 0; column < 3; column++)
        {
            int x = 7 + column * 21;
            canvas.Rect(x, 9, 8, 3, red).Rect(x, 24, 8, 3, red).Rect(x - 2, 48, 12, 1, vent).Rect(x - 2, 51, 12, 1, vent).Rect(x - 2, 54, 12, 1, vent);
        }

        return canvas.Quantise([steel, gap, light, red, vent]);
    }

    private static readonly Rgba DeckFace = C(0x262B30), DeckEdge = C(0x3E464C), DeckRim = C(0x6A7278), DeckDial = C(0x0A0E10), DeckWhite = C(0xDCDCC8), DeckGreen = C(0x58D888), DeckAmber = C(0xE8A83C);

    /// <summary>What the flight deck's instruments are set into: plain grey sheet, a seam round it, a screw to each corner.</summary>
    public static Canvas CockpitShell()
    {
        Rgba sheet = C(0x3C4248), seam = C(0x2A2F34), light = C(0x4A5158);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x == 0 || y == 0 ? seam : x == 1 || y == 1 ? light : sheet);
        foreach ((int x, int y) in ((int, int)[])[(5, 5), (57, 5), (5, 57), (57, 57)])
        {
            canvas.Rect(x, y, 2, 2, seam);
        }

        return canvas.Quantise([sheet, seam, light]);
    }

    /// <summary>One pilot's panel: six instruments in two rows of three, the horizon at the top in the middle, and a row of lamps under them.</summary>
    public static Canvas CockpitFlight()
    {
        Rgba sky = C(0x3A78A8), earth = C(0x8A5A34);
        Canvas canvas = DeckPanel();
        for (int i = 0; i < 6; i++)
        {
            int x = 12 + i % 3 * 20, y = 15 + i / 3 * 22;
            Instrument(canvas, x, y, 9, i switch { 0 => 2, 2 => 1, 3 => 0, 4 => 0, _ => 2 });
            if (i == 1)
            {
                canvas.Disc(x, y, 8f, sky).Change((px, py, was) => py > y && was == sky ? earth : was).Rect(x - 7, y, 14, 1, DeckWhite).Rect(x - 1, y - 1, 2, 2, DeckAmber);
            }
        }

        return Lamps(canvas, 55, 5).Quantise([DeckFace, DeckEdge, DeckRim, DeckDial, DeckWhite, DeckGreen, DeckAmber, sky, earth]);
    }

    /// <summary>The engines' panel: a column of three dials to each of four engines, every needle at the same mark, as they should be.</summary>
    public static Canvas CockpitEngines()
    {
        Canvas canvas = DeckPanel();
        for (int i = 0; i < 12; i++)
        {
            Instrument(canvas, 11 + i % 4 * 14, 12 + i / 4 * 15, 6, 1);
        }

        return Lamps(canvas, 55, 4).Quantise([DeckFace, DeckEdge, DeckRim, DeckDial, DeckWhite, DeckGreen, DeckAmber]);
    }

    /// <summary>The top of the pedestal: four levers side by side in their slots, all set alike.</summary>
    public static Canvas CockpitLevers()
    {
        Canvas canvas = DeckPanel();
        for (int i = 0; i < 4; i++)
        {
            // Drawn on its side: on the top of a box the picture's width runs fore and aft.
            int y = 11 + i * 12;
            canvas.Rect(8, y + 1, 48, 4, DeckDial).Rect(34, y - 1, 7, 8, DeckRim).Rect(39, y - 1, 2, 8, DeckWhite);
        }

        return canvas.Quantise([DeckFace, DeckEdge, DeckRim, DeckDial, DeckWhite]);
    }

    /// <summary>The switches overhead: rows of six, all thrown the same way, a green lamp over each and a line between the rows.</summary>
    public static Canvas CockpitSwitches()
    {
        Canvas canvas = DeckPanel();
        for (int i = 0; i < 24; i++)
        {
            // On its side, as the levers are.
            int x = 6 + i / 6 * 14, y = 9 + i % 6 * 9;
            canvas.Rect(x, y, 2, 2, DeckGreen).Rect(x + 4, y - 1, 6, 4, DeckDial).Rect(x + 4, y, 3, 2, DeckWhite);
        }

        for (int row = 1; row < 4; row++)
        {
            canvas.Rect(3 + row * 14, 5, 1, 54, DeckEdge);
        }

        return canvas.Quantise([DeckFace, DeckEdge, DeckDial, DeckWhite, DeckGreen]);
    }

    /// <summary>A dark panel with a paler edge, for instruments to go on.</summary>
    private static Canvas DeckPanel() => new Canvas(S, S).Paint((x, y) => x < 2 || y < 2 || x > 61 || y > 61 ? DeckEdge : DeckFace);

    /// <summary>One round instrument, with a white needle a number of eighths of a turn round from straight up.</summary>
    private static void Instrument(Canvas canvas, int x, int y, int radius, int eighths)
    {
        canvas.Disc(x, y, radius, DeckRim).Disc(x, y, radius - 1f, DeckDial);
        (float sin, float cos) = MathF.SinCos(eighths * MathF.PI / 4f);
        for (int step = 0; step < radius - 2; step++)
        {
            canvas.Rect((int)MathF.Round(x + sin * step), (int)MathF.Round(y - cos * step), 1, 1, DeckWhite);
        }
    }

    /// <summary>A row of green lamps, evenly spaced across the panel.</summary>
    private static Canvas Lamps(Canvas canvas, int y, int count)
    {
        for (int i = 0; i < count; i++)
        {
            canvas.Rect((int)(S * (i + 0.5f) / count) - 2, y, 4, 2, DeckGreen);
        }

        return canvas;
    }

    /// <summary>The panel that works the doors: a plan of the aeroplane, a lamp to each door, and three levers under it.</summary>
    public static Canvas DoorControls()
    {
        Rgba face = C(0x3A4046), edge = C(0x1C2024), plan = C(0x9CB4BC), green = C(0x50D080), red = C(0xE04834), lever = C(0xD8B030), white = C(0xD8D8CC);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x < 2 || y < 2 || x > 61 || y > 61 ? edge : face);
        canvas.Rect(8, 12, 44, 1, plan).Rect(8, 24, 44, 1, plan).Rect(7, 13, 1, 11, plan);
        for (int i = 0; i < 6; i++)
        {
            canvas.Rect(52 + i, 12 + i, 1, 1, plan).Rect(52 + i, 24 - i, 1, 1, plan);
        }

        canvas.Rect(14, 10, 4, 4, green).Rect(28, 10, 4, 4, green).Rect(14, 23, 4, 4, green).Rect(44, 23, 4, 4, red);
        for (int i = 0; i < 3; i++)
        {
            canvas.Rect(12 + i * 15, 36, 6, 20, edge).Rect(10 + i * 15, i == 2 ? 36 : 48, 10, 5, lever);
        }

        return canvas.Rect(8, 5, 30, 2, white).Quantise([face, edge, plan, green, red, lever, white]);
    }

    /// <summary>The inside of the side door: a steel plug, a window too small to see out of, and a bar across it in yellow and black.</summary>
    public static Canvas SideDoor()
    {
        Rgba steel = C(0x868C8E), dark = C(0x4C5256), light = C(0xA0A6A8), yellow = C(0xD8A828), black = C(0x1E2022), glass = C(0x1A2848);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x < 3 || y < 3 || x > 60 || y > 60 ? dark : x is 3 or 4 || y is 3 or 4 ? light : (x is 12 or 51 || y is 46) ? dark : steel);
        canvas.Disc(32f, 17f, 8f, dark).Disc(32f, 17f, 6f, glass);
        for (int x = 8; x < 56; x++)
        {
            for (int y = 32; y < 38; y++)
            {
                canvas[x, y] = (x + y) / 4 % 2 == 0 ? yellow : black;
            }
        }

        return canvas.Rect(29, 29, 6, 14, dark).Quantise([steel, dark, light, yellow, black, glass]);
    }

    /// <summary>A roster: names nobody has written, a column of ticks.</summary>
    public static Canvas DutyBoard()
    {
        Rgba board = C(0x2A302C), chalk = C(0xC8CCC0), frame = C(0x6C5438), dim = C(0x7C847C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => x < 3 || y < 3 || x > 60 || y > 60 ? frame : board);
        RaidPainters.Word(canvas, "WATCH", 22, 7, 1, chalk);
        for (int row = 0; row < 8; row++)
        {
            canvas.Rect(8, 18 + row * 5, 14 + (int)(Noise.Hash(row, 4, 5240) * 16f), 1, chalk).Rect(46, 17 + row * 5, 2, 2, Noise.Hash(row, 5, 5241) > 0.4f ? chalk : dim);
        }

        return canvas.Quantise([board, chalk, frame, dim]);
    }

    /// <summary>A chart: coasts that are nowhere in particular, and red lines between eleven pins.</summary>
    public static Canvas Routes()
    {
        Rgba sea = C(0x9CB0A8), land = C(0xC0AE80), coast = C(0x7C7050), red = C(0xA83228), frame = C(0x4A3424);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float height = Noise.Cloud(x, y, S, 22, 5250);
            return x < 3 || y < 3 || x > 60 || y > 60 ? frame : height > 0.56f ? land : height > 0.53f ? coast : sea;
        });
        (int X, int Y)[] pins = [(10, 14), (24, 9), (39, 18), (53, 12), (14, 33), (31, 30), (48, 35), (9, 52), (26, 49), (41, 54), (55, 50)];
        for (int i = 0; i + 1 < pins.Length; i++)
        {
            (int x0, int y0) = pins[5];
            for (int step = 0; step <= 20; step += 1)
            {
                canvas.Rect(x0 + (pins[i].X - x0) * step / 20, y0 + (pins[i].Y - y0) * step / 20, 1, 1, red);
            }
        }

        foreach ((int x, int y) in pins)
        {
            canvas.Rect(x - 1, y - 1, 3, 3, red);
        }

        return canvas.Quantise([sea, land, coast, red, frame]);
    }

    /// <summary>A globe, wrapped round a block: sea, land, and a brass band.</summary>
    public static Canvas Globe()
    {
        Rgba sea = C(0x3C6480), land = C(0xA8945C), brass = C(0xB89040), dark = C(0x24405A);
        return new Canvas(S, S).Paint((x, y) => y is > 29 and < 34 ? brass : y < 5 || y > 58 ? brass : Noise.Cloud(x, y, S, 18, 5260) > 0.55f ? land : x % 16 == 0 ? dark : sea).Quantise([sea, land, brass, dark]);
    }

    /// <summary>Cut glass with something brown in the bottom half of it.</summary>
    public static Canvas Decanter()
    {
        Rgba glass = C(0xB8C4C0), cut = C(0xE0E8E4), amber = C(0x9C5A1C), light = C(0xC88030);
        return new Canvas(S, S).Paint((x, y) => (x + y) % 16 == 0 || (x - y + S) % 16 == 0 ? (y > 30 ? light : cut) : y > 30 ? amber : glass).Quantise([glass, cut, amber, light]);
    }

    /// <summary>A terminal's screen: a list of files in green, one of them picked out.</summary>
    public static Canvas Terminal()
    {
        Rgba back = C(0x06180E), green = C(0x48D070), dim = C(0x1E6838);
        Canvas canvas = new(S, S, back);
        canvas.Rect(4, 5, 28, 3, green).Rect(4, 10, 56, 1, dim);
        for (int row = 0; row < 9; row++)
        {
            bool picked = row == 3;
            if (picked)
            {
                canvas.Rect(3, 13 + row * 5, 58, 4, green);
            }

            canvas.Rect(5, 14 + row * 5, 12 + (int)(Noise.Hash(row, 6, 5270) * 20f), 2, picked ? back : green).Rect(46, 14 + row * 5, 10, 2, picked ? back : dim);
        }

        return canvas.Quantise([back, green, dim]);
    }

    /// <summary>One small blue lamp.</summary>
    public static Canvas BlueLamp()
    {
        Rgba core = C(0xD8F0FF), blue = C(0x58B0F0), rim = C(0x285C88);
        return new Canvas(S, S).Paint((x, y) => MathF.Max(MathF.Abs(x - 31.5f), MathF.Abs(y - 31.5f)) switch { < 14f => core, < 26f => blue, _ => rim }).Quantise([core, blue, rim]);
    }

    /// <summary>Cloud from above, before dawn: slate in the hollows, and rose on what stands up into the light.</summary>
    public static Canvas CloudSea()
    {
        Rgba[] tones = [C(0x2C3048), C(0x424462), C(0x60586E), C(0x8A6A72), C(0xB88478)];
        return new Canvas(S, S).Paint((x, y) =>
        {
            float height = Noise.Cloud(x, y, S, 16, 5280) * 0.75f + Noise.Smooth(x, y, S, 8, 5281) * 0.25f;
            return tones[Math.Clamp((int)((height - 0.25f) * 9f), 0, 4)];
        }).Quantise(tones);
    }
}
