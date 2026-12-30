using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// FORTRESS's two sorts of guard (R55; Gavin: "guards are prepared and also have night vision on them, as well as balaclavan looks", "dressed in blue hazmat suits").
internal static partial class PeoplePainters
{
    private static readonly Rgba HazmatBlue = C(0x2E74B4);

    /// <summary>The balaclava with night glasses pulled down over it: a strap, a black housing, and two lenses with a green glow in them.</summary>
    public static Canvas FaceGoggles()
    {
        Rgba housing = C(0x34383E), lit = C(0x6A7078), seam = C(0x0C0D10), glow = C(0x4CF070), core = C(0xD0FFD8), rim = C(0x1E6A34);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Knit(x, y));
        canvas.Rect(0, 12, 32, 3, housing).Rect(0, 12, 32, 1, lit).Panel(4, 10, 24, 11, housing, lit, seam);
        foreach (float x in (float[])[10f, 22f])
        {
            canvas.Disc(x, 15.5f, 4.6f, seam).Disc(x, 15.5f, 3.6f, rim).Disc(x, 15.5f, 2.7f, glow).Rect((int)x - 1, 14, 2, 1, core);
        }

        return canvas.Quantise(Join(Ramp(ShadowBlack, 5, 0.6f, 1.6f), [housing, lit, seam, glow, core, rim]));
    }

    /// <summary>The hood of a sealed suit from the front: blue, with a wide clear window and somebody's eyes behind it.</summary>
    public static Canvas FaceHazmat()
    {
        Rgba skin = Pale.Scaled(0.88f), edge = C(0x14202A), shine = C(0xD8F0F8), pupil = C(0x1C1A18), white = C(0xE8E4DC);
        Canvas canvas = new Canvas(32, 32).Paint((x, y) => Weave(HazmatBlue, x, y, 32, 5511));
        canvas.Rect(4, 8, 24, 15, edge).Rect(5, 9, 22, 13, skin).Rect(5, 9, 22, 2, skin.Scaled(0.7f)).Rect(8, 13, 5, 1, pupil).Rect(19, 13, 5, 1, pupil);
        canvas.Rect(8, 15, 5, 2, white).Rect(19, 15, 5, 2, white).Rect(10, 15, 2, 2, pupil).Rect(21, 15, 2, 2, pupil);
        for (int i = 0; i < 8; i++)
        {
            canvas.Rect(7 + i, 20 - i, 2, 1, shine);
        }

        return canvas.Quantise(Join(Ramp(HazmatBlue, 5, 0.6f, 1.35f), [skin, skin.Scaled(0.7f), edge, shine, pupil, white]));
    }

    /// <summary>The front of the suit: blue, taped down the middle, a hose across it, and a yellow label that says nothing good.</summary>
    public static Canvas SuitHazmat()
    {
        const int size = 64;
        Rgba tape = C(0xB8C8D0), seam = C(0x16364E), yellow = C(0xE0C030), black = C(0x16181A), hose = C(0x3A4048), hoseLit = C(0x6C747E);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(HazmatBlue, x, y, size, 5512));
        canvas.Rect(29, 0, 6, size, tape).Rect(28, 0, 1, size, seam).Rect(35, 0, 1, size, seam).Rect(0, 46, size, 6, black).Rect(27, 45, 10, 8, tape);
        for (int x = 8; x < 30; x++)
        {
            int y = 6 + (x - 8) * (x - 8) / 20;
            canvas.Rect(x, y, 2, 4, x % 4 < 2 ? hose : hoseLit);
        }

        canvas.Panel(41, 14, 15, 13, yellow, C(0xF4E070), seam).Disc(48.5f, 20.5f, 4f, black).Disc(48.5f, 20.5f, 2f, yellow);
        return canvas.Quantise(Join(Ramp(HazmatBlue, 5, 0.6f, 1.3f), [tape, seam, yellow, black, hose, hoseLit]));
    }

    /// <summary>The suit's own stuff, for the rest of it. Tiles both ways.</summary>
    public static Canvas ClothHazmat() => new Canvas(32, 32).Paint((x, y) => Weave(HazmatBlue, x, y, 32, 5513)).Quantise(Ramp(HazmatBlue, 5, 0.6f, 1.35f));
}
