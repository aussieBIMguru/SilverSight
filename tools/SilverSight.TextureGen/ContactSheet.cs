namespace SilverSight.TextureGen;

/// <summary>
/// One picture of every texture, each repeated to fill a 128-pixel cell so its seams (or lack of them) show,
/// with a number above it. Holes show a grey checker. The numbers match the legend the tool prints.
/// </summary>
public static class ContactSheet
{
    private const int Cell = 128;
    private const int Gap = 10;
    private const int Label = 14;
    private const int Columns = 7;

    // Digits 0 to 9, 3 wide and 5 tall, one string of 15 marks each.
    private static readonly string[] Digits =
    [
        "####.##.##.####", "..#..#..#..#..#", "###..#####..###", "###..####..####", "#.##.####..#..#",
        "####..###..####", "####..####.####", "###..#..#..#..#", "####.#####.####", "####.####..####",
    ];

    /// <summary>Draws the sheet.</summary>
    /// <param name="textures">The painted textures, in order.</param>
    /// <param name="tiled">For each, whether to repeat it (true) or show it once, enlarged to fill its cell.</param>
    public static Canvas Render(IReadOnlyList<Canvas> textures, IReadOnlyList<bool> tiled)
    {
        int rows = (textures.Count + Columns - 1) / Columns;
        Canvas sheet = new(Gap + Columns * (Cell + Gap), Gap + rows * (Cell + Label + Gap), new Rgba(34, 36, 40));

        for (int index = 0; index < textures.Count; index++)
        {
            int left = Gap + index % Columns * (Cell + Gap);
            int top = Gap + index / Columns * (Cell + Label + Gap);
            DrawNumber(sheet, left, top, index + 1);

            // Repeating textures are shown twice each way so their joins can be seen; the rest once, as big as fits.
            Canvas texture = textures[index];
            int scale = Math.Max(1, (tiled[index] ? Cell / 2 : Cell) / Math.Max(texture.Width, texture.Height));
            for (int y = 0; y < Cell; y++)
            {
                for (int x = 0; x < Cell; x++)
                {
                    if (!tiled[index] && (x / scale >= texture.Width || y / scale >= texture.Height))
                    {
                        continue;
                    }

                    Rgba pixel = texture[x / scale, y / scale];
                    if (pixel.A < 128)
                    {
                        pixel = (x / 8 + y / 8) % 2 == 0 ? new Rgba(120, 124, 130) : new Rgba(96, 100, 106);
                    }

                    sheet[left + x, top + Label + y] = pixel;
                }
            }
        }

        return sheet;
    }

    private static void DrawNumber(Canvas sheet, int left, int top, int number)
    {
        const int scale = 2;
        string text = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
        for (int i = 0; i < text.Length; i++)
        {
            string glyph = Digits[text[i] - '0'];
            for (int p = 0; p < 15; p++)
            {
                if (glyph[p] == '#')
                {
                    sheet.Rect(left + i * 4 * scale + p % 3 * scale, top + p / 3 * scale, scale, scale, new Rgba(230, 230, 220));
                }
            }
        }
    }
}
