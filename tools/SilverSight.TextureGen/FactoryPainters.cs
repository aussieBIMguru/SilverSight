using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>A works that is proud of how clean it is, and the desert round it (FACTORY, R67). All our own.</summary>
internal static class FactoryPainters
{
    private const int S = 64;

    /// <summary>A hall's wall: white panels, twice as high as they are wide, with a thin grey joint, and a teal line at the foot of each.</summary>
    public static Canvas Wall()
    {
        Rgba white = C(0xC4C9CB), joint = C(0x8C9498), edge = C(0xDCE0E0), teal = C(0x3E7C80);
        return new Canvas(S, S).Paint((x, y) =>
            x % 32 == 0 || y == 0 ? joint
            : x % 32 == 1 || y == 1 ? edge
            : y is 58 or 59 ? teal
            : Worn(white, x, y, S, 32, 6701, 0.035f)).Quantise(Join(Ramp(white, 4, 0.95f, 1.04f), [joint, edge, teal]));
    }

    /// <summary>A poured floor, pale and polished, with the lamps lying in it as soft patches and a hair-line joint.</summary>
    public static Canvas Floor()
    {
        Rgba pale = C(0xB2BABE), joint = C(0x8E969A);

        // In small steps: in two it was puddles.
        return new Canvas(S, S).Paint((x, y) =>
            x == 0 || y == 0 ? joint
            : pale.Scaled(0.96f + 0.08f * Noise.Cloud(x, y, S, 32, 6703) + 0.02f * Noise.Grain(x, y, S, 6702))).Quantise(Join(Ramp(pale, 7, 0.96f, 1.05f), [joint]));
    }

    /// <summary>A high ceiling: white decking with ribs across it and a lattice girder every repeat.</summary>
    public static Canvas Ceiling()
    {
        Rgba deck = C(0xC0C6C8), rib = C(0xA6ADB0), girder = C(0x768086), light = C(0xD8DCDC);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (y is >= 26 and < 38)
            {
                int across = y - 26;
                return across is 0 or 11 ? light : across is 1 or 10 || (x + across) % 12 < 2 || (x - across + S) % 12 < 2 ? girder : deck.Scaled(0.72f);
            }

            return x % 8 == 0 ? rib : x % 8 == 1 ? light : Worn(deck, x, y, S, 16, 6704, 0.04f);
        }).Quantise(Join(Ramp(deck, 3, 0.95f, 1.04f), [rib, girder, light, deck.Scaled(0.72f)]));
    }

    /// <summary>The paint on the machines: smooth and white, with a seam and four screws.</summary>
    public static Canvas MachineWhite()
    {
        Rgba white = C(0xCDD1D0), seam = C(0x949C9E), screw = C(0x6E777A);
        return new Canvas(S, S).Paint((x, y) =>
            x % 32 == 0 || y == 0 ? seam
            : x % 32 is 4 or 28 && y is 5 or 58 ? screw
            : Worn(white, x, y, S, 32, 6705, 0.04f)).Quantise(Join(Ramp(white, 4, 0.94f, 1.04f), [seam, screw]));
    }

    /// <summary>A mirror, which here is a picture of one: a cold sky in it, paler to one corner, with two bars of light across and a bright bevel.</summary>
    public static Canvas Mirror()
    {
        Rgba deep = C(0x54748C), sky = C(0x9CBCCC), flash = C(0xE8F2F4), bevel = C(0xC0D0D6);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x < 2 || y < 2 || x > 61 || y > 61)
            {
                return bevel;
            }

            int across = (x + y) % 128;
            return across is >= 40 and < 50 or >= 54 and < 57 ? flash : deep.Mixed(sky, Math.Clamp((across + Noise.Cloud(x, y, S, 32, 6706) * 12f) / 128f, 0f, 1f));
        }).Quantise(Join([deep, sky, flash, bevel], [deep.Mixed(sky, 0.25f), deep.Mixed(sky, 0.5f), deep.Mixed(sky, 0.75f)]));
    }

    /// <summary>A rack of mirrors seen edge on: bright edges standing close together, each with the dark between it and the next, held top and bottom.</summary>
    public static Canvas MirrorRack()
    {
        Rgba edge = C(0xD4E4E8), glass = C(0x7C9CAE), dark = C(0x28323A), rail = C(0x6C757A), tag = C(0xC8783A);
        return new Canvas(S, S).Paint((x, y) =>
            y is < 4 or > 59 ? rail
            : y is 32 or 33 ? rail
            : x % 8 == 0 ? edge
            : x % 8 < 4 ? glass.Scaled(0.85f + 0.25f * Noise.Cloud(x / 8 * 8, y, S, 16, 6707))
            : x % 8 == 5 && y is 10 or 11 && x / 8 % 3 == 1 ? tag
            : dark).Quantise(Join(Ramp(glass, 3, 0.85f, 1.1f), [edge, dark, rail, tag]));
    }

    /// <summary>The front of the works from outside: pale ribbed cladding, bleached by the sun, with dust up from the foot of each sheet.</summary>
    public static Canvas Outside()
    {
        Rgba clad = C(0xC8C4B8), rib = C(0xA8A498), light = C(0xDCD8CC), dust = C(0xB49E80);
        return new Canvas(S, S).Paint((x, y) =>
            y == 0 ? rib
            : x % 8 == 0 ? rib
            : x % 8 == 1 ? light
            : y > 50 && Noise.Grain(x, y, S, 6709) > 1.2f - (y - 50) * 0.05f ? dust
            : Worn(clad, x, y, S, 32, 6708, 0.05f)).Quantise(Join(Ramp(clad, 3, 0.95f, 1.03f), [rib, light, dust]));
    }

    /// <summary>The desert floor: pale tan dust, cracked a little, and scattered with small stones that each have a shadow.</summary>
    public static Canvas Ground()
    {
        Rgba dust = C(0xB89C78), dark = C(0xA08662), pale = C(0xCCB28E), stone = C(0x7E6A54);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float grain = Noise.Grain(x, y, S, 6711);
            return grain > 0.975f ? stone : Noise.Grain((x + S - 1) % S, y, S, 6711) > 0.975f ? dark : Noise.Cloud(x, y, S, 32, 6712) > 0.64f ? pale.Mixed(dust, 0.3f) : Worn(dust, x, y, S, 16, 6710, 0.1f);
        }).Quantise(Join(Ramp(dust, 4, 0.9f, 1.08f), [dark, pale.Mixed(dust, 0.3f), stone]));
    }

    /// <summary>Desert rock: bands laid down one on another, worn through at the edges.</summary>
    public static Canvas Rock()
    {
        Rgba tan = C(0xA07C5C), red = C(0x8C5C44), pale = C(0xC0A07C), shade = C(0x644838);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int layer = (y + (int)(Noise.Cloud(x, 0, S, 16, 6714) * 7f)) % S;
            return layer % 16 == 0 ? shade : layer / 16 % 2 == 0 ? Worn(tan, x, y, S, 8, 6713, 0.16f) : layer % 16 > 11 ? pale : Worn(red, x, y, S, 8, 6715, 0.14f);
        }).Quantise(Join(Ramp(tan, 3, 0.85f, 1.12f), Ramp(red, 3, 0.88f, 1.1f), [pale, shade]));
    }

    /// <summary>A mountain range, far off: pale rock in gullies that run down it, with a little snow at the top of the sheet. Its colours are mostly put on it where it is drawn.</summary>
    public static Canvas Ridge()
    {
        Rgba rock = C(0xC8B4A4), gully = C(0xA08C80), lit = C(0xE0D0BE), snow = C(0xF0EEEC);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float run = Noise.Cloud(x, y / 5, S, 8, 6716) + 0.25f * Noise.Cloud(x, y / 2, S, 16, 6717);
            return y < 9 && run > 0.56f ? snow : run > 0.78f ? lit : run < 0.46f ? gully : rock;
        }).Quantise([rock, gully, lit, snow]);
    }

    /// <summary>What the works calls itself on the front of it: a name that says nothing, and the line of the Meridian's own mark through a ring, if anybody knows to look.</summary>
    public static Canvas Name()
    {
        Rgba board = C(0xD0CEC4), teal = C(0x2E6C70), ink = C(0x26343A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float across = x - 31.5f, down = y - 20f, far = MathF.Sqrt(across * across + down * down);
            return far is > 10f and < 14f || (MathF.Abs(across) < 1.1f && far < 10f) ? teal : Worn(board, x, y, S, 32, 6718, 0.04f);
        });
        foreach ((string line, int y) in ((string, int)[])[("ATACAMA", 40), ("OPTICAL", 48), ("WORKS", 56)])
        {
            RaidPainters.Word(canvas, line, (S - line.Length * 4 + 1) / 2, y, 1, ink);
        }

        return canvas.Quantise(Join(Ramp(board, 3, 0.96f, 1.03f), [teal, ink]));
    }
}
