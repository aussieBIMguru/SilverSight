using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>Rooms and what is outside them: concrete, tiles, ceilings, glass, lamps, sea and sky.</summary>
internal static class BuildingPainters
{
    private const int S = 64;

    /// <summary>Poured concrete: faint board lines, tie holes, stains and specks. No skirting, so it tiles up a wall of any height.</summary>
    public static Canvas ConcreteWall()
    {
        Rgba concrete = C(0xA2A498), hole = C(0x5E6058);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            Rgba colour = Worn(concrete, x, y, S, 16, 11, 0.16f);
            if (y % 32 == 0)
            {
                colour = colour.Scaled(0.82f);
            }
            else if (y % 32 == 1)
            {
                colour = colour.Scaled(1.08f);
            }

            return Noise.Grain(x, y, S, 12) > 0.94f ? colour.Scaled(0.84f) : colour;
        });

        foreach ((int x, int y) in new[] { (15, 16), (47, 16), (15, 48), (47, 48) })
        {
            canvas[x, y] = hole;
            canvas[x + 1, y] = hole;
            canvas[x, y + 1] = concrete.Scaled(1.15f);
        }

        return canvas.Quantise(Join(Ramp(concrete, 6, 0.7f, 1.15f), [hole]));
    }

    /// <summary>A worn concrete floor: darker than the wall, with a crack and oil stains.</summary>
    public static Canvas ConcreteFloor()
    {
        Rgba concrete = C(0x7C7E78), crack = C(0x44464A);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float stain = Noise.Cloud(x, y, S, 32, 13);
            Rgba colour = Worn(concrete, x, y, S, 8, 14, 0.14f);
            return stain > 0.62f ? colour.Scaled(0.78f) : colour;
        });

        // One wandering crack that leaves by the edge it came in on, so it joins up when tiled.
        int crackY = 40;
        for (int x = 0; x < S; x++)
        {
            crackY += Noise.Hash(x, 0, 15) switch { < 0.3f => -1, > 0.7f => 1, _ => 0 };
            if (x > S - 8)
            {
                crackY += Math.Sign(40 - crackY);
            }

            canvas[x, crackY] = crack;
        }

        return canvas.Quantise(Join(Ramp(concrete, 6, 0.65f, 1.15f), [crack]));
    }

    /// <summary>Vinyl floor tiles, four to a texture in two tones, with dark joints and scuffs.</summary>
    public static Canvas FloorTiles()
    {
        Rgba pale = C(0x9AA090), deep = C(0x6C7A74), joint = C(0x3C4240);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int tx = x % 32, ty = y % 32;
            if (tx == 0 || ty == 0)
            {
                return joint;
            }

            Rgba tile = (x / 32 + y / 32) % 2 == 0 ? pale : deep;
            float edge = tx == 1 || ty == 1 ? 1.14f : tx == 31 || ty == 31 ? 0.86f : 1f;
            return Worn(tile, x, y, S, 8, 16, 0.14f).Scaled(edge);
        }).Quantise(Join(Ramp(pale, 4, 0.8f, 1.15f), Ramp(deep, 4, 0.8f, 1.15f), [joint]));
    }

    /// <summary>A suspended ceiling panel: a metal grid round a pale board with rows of pinholes.</summary>
    public static Canvas CeilingPanels()
    {
        Rgba board = C(0xB8B6A8), grid = C(0x5E6064), pin = C(0x86847A);
        return new Canvas(S, S).Paint((x, y) =>
        {
            if (x < 2 || y < 2)
            {
                return x == 1 || y == 1 ? grid.Scaled(1.3f) : grid;
            }

            if (x % 6 == 4 && y % 6 == 4)
            {
                return pin;
            }

            return Worn(board, x, y, S, 16, 17, 0.1f);
        }).Quantise(Join(Ramp(board, 4, 0.85f, 1.1f), Ramp(grid, 2, 1f, 1.3f), [pin]));
    }

    /// <summary>A dark window: four panes in a steel frame, with pale glints running down the glass.</summary>
    public static Canvas Glass()
    {
        Rgba pane = C(0x24424E), frame = C(0x767C80), glint = C(0x6A98A4);
        return new Canvas(S, S).Paint((x, y) =>
        {
            int px = x % 32, py = y % 32;
            if (px < 2 || py < 2)
            {
                return px == 1 || py == 1 ? frame.Scaled(0.65f) : frame;
            }

            // Two diagonal glints a pane, fading as they go down.
            int slant = (px + py) % 32;
            bool lit = slant is (>= 10 and < 13) or (>= 17 and < 18);
            return lit ? pane.Mixed(glint, 1f - py / 40f) : pane.Scaled(1.2f - py / 64f);
        }).Quantise(Join(Ramp(pane, 4, 0.75f, 1.25f), Ramp(glint, 3, 0.7f, 1f), Ramp(frame, 2, 0.65f, 1f)));
    }

    /// <summary>The face of a lamp: near white, in a thin frame.</summary>
    public static Canvas LampGlow()
    {
        Rgba glow = C(0xFFFCEC), rim = C(0xD8D0B4), frame = C(0x8C8A80);
        return new Canvas(32, 32).Paint((x, y) =>
        {
            int edge = Math.Min(Math.Min(x, y), Math.Min(31 - x, 31 - y));
            return edge < 2 ? frame : edge < 5 ? rim : glow;
        }).Quantise([glow, rim, frame]);
    }

    /// <summary>Open sea from above: grey-green swell with broken crests.</summary>
    public static Canvas Sea()
    {
        Rgba water = C(0x3A5C68), crest = C(0x9CB4B8);
        return new Canvas(S, S).Paint((x, y) =>
        {
            // Lumps a few pixels long, not bands across the whole tile: a band repeats as a ruled line on the
            // open sea, which is what the first version did.
            float swell = Noise.Stretched(x, y, S, 16, 8, 18);
            float chop = Noise.Stretched(x, y, S, 8, 4, 19);
            float height = swell * 0.55f + chop * 0.45f;
            return height > 0.7f ? water.Mixed(crest, MathF.Min(0.7f, (height - 0.7f) * 5f)) : water.Scaled(0.75f + height * 0.5f);
        }).Quantise(Join(Ramp(water, 6, 0.65f, 1.2f), Ramp(crest, 3, 0.75f, 1f)));
    }

    /// <summary>
    /// Overcast sky as a brightness map: the dome's own colours show through it, so it is nearly white with
    /// long grey bands of cloud that thin out towards the top.
    /// </summary>
    public static Canvas Sky()
    {
        Rgba clear = C(0xFFFFFF), cloud = C(0xB4BAC2);
        return new Canvas(S, S).Paint((x, y) =>
        {
            float bands = Noise.Stretched(x, y, S, 32, 8, 20) * 0.7f + Noise.Stretched(x, y, S, 16, 4, 21) * 0.3f;

            // Row 0 is overhead, the last row the horizon; fade the cloud out at both so neither shows an edge.
            float keep = MathF.Sin(MathF.PI * (y + 0.5f) / S);
            return clear.Mixed(cloud, Math.Clamp((bands - 0.42f) * 3f, 0f, 1f) * keep);
        }).Quantise(Ramp(cloud, 6, 1f, 1.42f));
    }
}
