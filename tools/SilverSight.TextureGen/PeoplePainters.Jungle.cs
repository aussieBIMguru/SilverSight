using static SilverSight.TextureGen.Paints;

namespace SilverSight.TextureGen;

// A river camp (JUNGLE): the soldiers' bush hats, the gun crews' helmets, and the commandos, who wear
// plain khaki smocks and knitted caps with no badge on either. All invented.
internal static partial class PeoplePainters
{
    private static readonly Rgba Khaki = C(0x6A6248);

    /// <summary>The front of a bush hat: faded olive cloth, a darker band, the brim's shadow along the foot. No badge.</summary>
    public static Canvas HatBush()
    {
        Rgba cloth = C(0x5A5A3A), band = C(0x2E2E20);
        return new Canvas(32, 32).Paint((x, y) =>
            y >= 24 ? cloth.Scaled(0.55f) : y is >= 17 and < 21 ? band : Weave(cloth, x, y, 32, 551)).Quantise(Join(Ramp(cloth, 6, 0.55f, 1.2f), [band]));
    }

    /// <summary>The front of a steel helmet: dull green paint, a rim, a chip or two down to the metal.</summary>
    public static Canvas HelmetSteel()
    {
        Rgba paint = C(0x3A4634), rim = C(0x20281E), chip = C(0x7A8078);
        return new Canvas(32, 32).Paint((x, y) =>
            y >= 27 ? rim : Noise.Hash(x / 2, y / 2, 552) > 0.965f ? chip : Worn(paint, x, y, 32, 8, 553, 0.1f).Scaled(y < 8 ? 1.15f : 1f)).Quantise(Join(Ramp(paint, 5, 0.85f, 1.2f), [rim, chip]));
    }

    /// <summary>The front of a knitted cap: dark wool in ribs, turned up at the foot.</summary>
    public static Canvas CapKnit()
    {
        Rgba wool = C(0x2E3430);
        return new Canvas(32, 32).Paint((x, y) =>
            (y >= 22 ? wool.Scaled(1.2f) : wool).Scaled(x % 4 == 0 ? 0.72f : x % 4 == 2 ? 1.12f : 1f)).Quantise(Ramp(wool, 6, 0.7f, 1.36f));
    }

    /// <summary>The front of a commando's smock: plain khaki, a webbing belt and two pouches, nothing sewn on.</summary>
    public static Canvas SmockPlain()
    {
        const int size = 64;
        Rgba fold = Khaki.Scaled(0.72f), web = C(0x4A4A34), dark = C(0x2A2A20);
        Canvas canvas = new Canvas(size, size).Paint((x, y) => Weave(Khaki, x, y, size, 554));
        canvas.Rect(26, 0, 12, 5, fold).Rect(32, 5, 1, 30, fold);
        canvas.Rect(0, size - 16, size, 6, web).Rect(0, size - 16, size, 1, dark);
        canvas.Panel(8, size - 22, 14, 14, web, web.Scaled(1.2f), dark).Panel(42, size - 22, 14, 14, web, web.Scaled(1.2f), dark);
        canvas.Rect(20, 0, 3, size - 16, web).Rect(41, 0, 3, size - 16, web);
        return canvas.Quantise(Join(Ramp(Khaki, 5, 0.7f, 1.2f), [web, web.Scaled(1.2f), dark]));
    }

    /// <summary>Plain khaki cloth for a commando's sleeves, trousers and back.</summary>
    public static Canvas ClothKhaki() => Cloth(Khaki, 555);
}
