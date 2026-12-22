using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

/// <summary>Steel: plates, treads, rust, gratings, pipes, rails and ladders.</summary>
internal static class MetalPainters
{
    private const int S = 64;

    /// <summary>Painted grey-green plates, 32 pixels square, with seams, rivets and wear.</summary>
    public static Canvas HullPlate()
    {
        Rgba paint = C(0x6E8288), rivet = C(0xA9B6B8), seam = C(0x3E4A4E);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(paint, x, y, S, 16, 1));
        for (int i = 0; i < S; i += 32)
        {
            canvas.Rect(i, 0, 1, S, seam).Rect(i + 1, 0, 1, S, paint.Scaled(1.18f));
            canvas.Rect(0, i, S, 1, seam).Rect(0, i + 1, S, 1, paint.Scaled(1.18f));
        }

        // Rivets a little in from each seam, each with a shadow under it.
        for (int panel = 0; panel < S; panel += 32)
        {
            for (int along = 5; along < S; along += 8)
            {
                canvas[along, panel + 4] = rivet;
                canvas[along, panel + 5] = seam;
                canvas[panel + 4, along] = rivet;
                canvas[panel + 4, along + 1] = seam;
            }
        }

        return canvas.Quantise(Join(Ramp(paint, 6, 0.5f, 1.25f), [rivet]));
    }

    /// <summary>Dark tread plate: rows of short raised lugs, turned alternately.</summary>
    public static Canvas DeckPlate()
    {
        Rgba plate = C(0x545A5E), lug = C(0x8C9296), shade = C(0x34383C);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(plate, x, y, S, 16, 2, 0.2f));
        for (int cellY = 0; cellY < S; cellY += 8)
        {
            for (int cellX = 0; cellX < S; cellX += 8)
            {
                bool leaning = (cellX / 8 + cellY / 8) % 2 == 0;
                for (int i = 0; i < 5; i++)
                {
                    int x = cellX + 1 + i, y = cellY + (leaning ? 1 + i : 5 - i);
                    canvas[x, y] = lug;
                    canvas[x, y + 1] = shade;
                }
            }
        }

        return canvas.Quantise(Join(Ramp(plate, 5, 0.6f, 1.2f), [lug, shade]));
    }

    /// <summary>Pale blue-grey wall panels, two to a tile, each with a sunk border and four screws.</summary>
    public static Canvas MetalPanel()
    {
        Rgba face = C(0x8E9CA6), light = C(0xB4C0C8), dark = C(0x56626C), screw = C(0x3A4148);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(face, x, y, S, 32, 3, 0.12f));
        for (int top = 0; top < S; top += 32)
        {
            canvas.Rect(0, top, S, 1, dark).Rect(0, top + 1, S, 1, light);
            canvas.Rect(0, top, 1, 32, dark).Rect(1, top, 1, 32, light);
            foreach ((int x, int y) in new[] { (5, 5), (S - 5, 5), (5, 28), (S - 5, 28) })
            {
                canvas[x, top + y] = screw;
                canvas[x - 1, top + y - 1] = light;
            }
        }

        return canvas.Quantise(Join(Ramp(face, 5, 0.6f, 1.25f), [screw]));
    }

    /// <summary>Heavy dark steel for door frames: a band with a bright edge.</summary>
    public static Canvas DoorFrame()
    {
        Rgba steel = C(0x41454D);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Worn(steel, x, y, 32, 8, 4, 0.15f));
        canvas.Rect(0, 0, 32, 1, steel.Scaled(1.5f)).Rect(0, 15, 32, 1, steel.Scaled(0.55f)).Rect(0, 16, 32, 1, steel.Scaled(1.35f));
        canvas.Rect(0, 31, 32, 1, steel.Scaled(0.55f));
        return canvas.Quantise(Ramp(steel, 6, 0.5f, 1.55f));
    }

    /// <summary>A plate that has lost most of its paint: rust with islands of old paint and long streaks.</summary>
    public static Canvas HullRust()
    {
        Rgba rust = C(0x8A4E2C), deep = C(0x5A3220), paint = C(0x7C7A5C), seam = C(0x3A2418);
        Canvas canvas = new Canvas(S, S).Paint((x, y) =>
        {
            float patch = Noise.Cloud(x, y, S, 16, 5);
            float streak = Noise.Smooth(x, y, S, 4, 6) * 0.4f + Noise.Stretched(x, y, S, 4, 32, 7) * 0.6f;
            Rgba colour = patch > 0.56f ? paint : rust.Mixed(deep, streak);
            return colour.Scaled(0.85f + 0.3f * Noise.Grain(x, y, S, 8));
        });
        canvas.Rect(0, 0, S, 1, seam).Rect(0, 1, S, 1, rust.Scaled(1.25f)).Rect(0, 0, 1, S, seam);
        return canvas.Quantise(Join(Ramp(rust, 5, 0.55f, 1.3f), Ramp(paint, 3, 0.8f, 1.1f), [seam]));
    }

    /// <summary>An open floor grating: bars every 8 pixels both ways with holes between.</summary>
    public static Canvas Grating()
    {
        Rgba bar = C(0x70767A), light = C(0x9EA4A8), dark = C(0x40464A);
        Canvas canvas = new Canvas(S, S, Rgba.Clear);
        for (int i = 0; i < S; i += 8)
        {
            canvas.Rect(0, i, S, 1, light).Rect(0, i + 1, S, 1, bar).Rect(0, i + 2, S, 1, dark);
        }

        for (int i = 0; i < S; i += 8)
        {
            canvas.Rect(i, 0, 1, S, light).Rect(i + 1, 0, 1, S, bar);
        }

        return canvas.Quantise([bar, light, dark]);
    }

    /// <summary>Three pipes of different sizes running across a dark wall, with a flange at the tile's edge.</summary>
    public static Canvas Pipes()
    {
        Rgba wall = C(0x2E3438), green = C(0x5E7C68), red = C(0x8C4A3C), grey = C(0x8A9094), flange = C(0x4A5054);
        Canvas canvas = new Canvas(S, S).Paint((x, y) => Worn(wall, x, y, S, 16, 9, 0.15f));

        void Pipe(int top, int thickness, Rgba colour)
        {
            for (int y = 0; y < thickness; y++)
            {
                // Round shading: bright a third of the way down, dark underneath.
                float across = (y + 0.5f) / thickness;
                float shade = 1.35f - 1.5f * MathF.Abs(across - 0.3f);
                canvas.Rect(0, top + y, S, 1, colour.Scaled(shade));
            }

            canvas.Rect(0, top + thickness, S, 2, wall.Scaled(0.6f));
            canvas.Rect(0, top - 1, 4, thickness + 2, flange).Rect(1, top - 1, 1, thickness + 2, flange.Scaled(1.5f));
        }

        Pipe(6, 16, green);
        Pipe(30, 10, red);
        Pipe(48, 8, grey);
        return canvas.Quantise(Join(Ramp(green, 4, 0.55f, 1.3f), Ramp(red, 3, 0.6f, 1.3f), Ramp(grey, 3, 0.6f, 1.25f), Ramp(wall, 3, 0.6f, 1.15f), Ramp(flange, 2, 1f, 1.5f)));
    }

    /// <summary>A yellow safety rail: top rail, mid rail, a post and a toe board, with holes between.</summary>
    public static Canvas Railing()
    {
        Rgba yellow = C(0xC8A838), light = C(0xE8D070), dark = C(0x7A6420);
        Canvas canvas = new Canvas(S, S, Rgba.Clear);

        void Bar(int top, int thickness)
        {
            canvas.Rect(0, top, S, thickness, yellow).Rect(0, top, S, 1, light).Rect(0, top + thickness - 1, S, 1, dark);
        }

        Bar(0, 4);
        Bar(28, 3);
        Bar(57, 7);
        canvas.Rect(0, 0, 4, S, yellow).Rect(0, 0, 1, S, light).Rect(3, 0, 1, S, dark);
        return canvas.Quantise([yellow, light, dark]);
    }

    /// <summary>A steel ladder: two rails and a rung every 16 pixels, open between.</summary>
    public static Canvas Ladder()
    {
        Rgba steel = C(0x8A8E90), light = C(0xB8BCBE), dark = C(0x4C5052);
        Canvas canvas = new Canvas(S, S, Rgba.Clear);
        for (int y = 6; y < S; y += 16)
        {
            canvas.Rect(0, y, S, 1, light).Rect(0, y + 1, S, 2, steel).Rect(0, y + 3, S, 1, dark);
        }

        foreach (int x in new[] { 2, S - 8 })
        {
            canvas.Rect(x, 0, 6, S, steel).Rect(x, 0, 1, S, light).Rect(x + 5, 0, 1, S, dark);
        }

        return canvas.Quantise([steel, light, dark]);
    }

    /// <summary>Yellow and black warning stripes at 45 degrees, scuffed.</summary>
    public static Canvas HazardStripes()
    {
        Rgba yellow = C(0xD2AA2A), black = C(0x26262A);
        return new Canvas(32, 32)
            .Paint((x, y) => Worn((x + y) % 16 < 8 ? yellow : black, x, y, 32, 8, 10, 0.2f))
            .Quantise(Join(Ramp(yellow, 3, 0.8f, 1.15f), Ramp(black, 2, 0.9f, 1.4f)));
    }
}
