using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SilverSight.Engine.Rendering;

/// <summary>
/// Our own 5×7 pixel font, drawn in code: no font files, no third-party typefaces. Upper case, digits and a few
/// symbols; lower case is drawn as upper case and anything else as a box.
/// </summary>
public sealed class PixelFont : IDisposable
{
    /// <summary>Glyph width in pixels.</summary>
    public const int GlyphWidth = 5;

    /// <summary>Glyph height in pixels.</summary>
    public const int GlyphHeight = 7;

    /// <summary>Pixels from one glyph's left edge to the next.</summary>
    public const int Advance = GlyphWidth + 1;

    /// <summary>Pixels from one line's top to the next.</summary>
    public const int LineHeight = GlyphHeight + 2;

    private const char Fallback = '\u25A1';
    private readonly Texture2D _atlas;
    private readonly Dictionary<char, int> _index = [];

    /// <summary>Builds the glyph atlas: one row of glyphs, white on transparent.</summary>
    public PixelFont(GraphicsDevice device)
    {
        char[] characters = [.. Glyphs.Keys];
        int width = characters.Length * GlyphWidth;
        Color[] pixels = new Color[width * GlyphHeight];

        for (int g = 0; g < characters.Length; g++)
        {
            _index[characters[g]] = g;
            string[] rows = Glyphs[characters[g]];
            for (int y = 0; y < GlyphHeight; y++)
            {
                for (int x = 0; x < GlyphWidth; x++)
                {
                    pixels[y * width + g * GlyphWidth + x] = rows[y][x] == '#' ? Color.White : Color.Transparent;
                }
            }
        }

        _atlas = new Texture2D(device, width, GlyphHeight);
        _atlas.SetData(pixels);
    }

    /// <summary>
    /// The glyphs, as 7 rows of 5 characters where '#' is lit. Public so tests can check every glyph is well formed.
    /// </summary>
    public static IReadOnlyDictionary<char, string[]> Glyphs { get; } = new Dictionary<char, string[]>
    {
        [' '] = [".....", ".....", ".....", ".....", ".....", ".....", "....."],
        ['0'] = [".###.", "#...#", "#..##", "#.#.#", "##..#", "#...#", ".###."],
        ['1'] = ["..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###."],
        ['2'] = [".###.", "#...#", "....#", "...#.", "..#..", ".#...", "#####"],
        ['3'] = ["####.", "....#", "....#", ".###.", "....#", "....#", "####."],
        ['4'] = ["...#.", "..##.", ".#.#.", "#..#.", "#####", "...#.", "...#."],
        ['5'] = ["#####", "#....", "####.", "....#", "....#", "#...#", ".###."],
        ['6'] = [".###.", "#....", "#....", "####.", "#...#", "#...#", ".###."],
        ['7'] = ["#####", "....#", "...#.", "..#..", ".#...", ".#...", ".#..."],
        ['8'] = [".###.", "#...#", "#...#", ".###.", "#...#", "#...#", ".###."],
        ['9'] = [".###.", "#...#", "#...#", ".####", "....#", "....#", ".###."],
        ['A'] = [".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
        ['B'] = ["####.", "#...#", "#...#", "####.", "#...#", "#...#", "####."],
        ['C'] = [".###.", "#...#", "#....", "#....", "#....", "#...#", ".###."],
        ['D'] = ["####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####."],
        ['E'] = ["#####", "#....", "#....", "####.", "#....", "#....", "#####"],
        ['F'] = ["#####", "#....", "#....", "####.", "#....", "#....", "#...."],
        ['G'] = [".###.", "#...#", "#....", "#.###", "#...#", "#...#", ".####"],
        ['H'] = ["#...#", "#...#", "#...#", "#####", "#...#", "#...#", "#...#"],
        ['I'] = [".###.", "..#..", "..#..", "..#..", "..#..", "..#..", ".###."],
        ['J'] = ["..###", "...#.", "...#.", "...#.", "...#.", "#..#.", ".##.."],
        ['K'] = ["#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#"],
        ['L'] = ["#....", "#....", "#....", "#....", "#....", "#....", "#####"],
        ['M'] = ["#...#", "##.##", "#.#.#", "#.#.#", "#...#", "#...#", "#...#"],
        ['N'] = ["#...#", "#...#", "##..#", "#.#.#", "#..##", "#...#", "#...#"],
        ['O'] = [".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
        ['P'] = ["####.", "#...#", "#...#", "####.", "#....", "#....", "#...."],
        ['Q'] = [".###.", "#...#", "#...#", "#...#", "#.#.#", "#..#.", ".##.#"],
        ['R'] = ["####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#"],
        ['S'] = [".####", "#....", "#....", ".###.", "....#", "....#", "####."],
        ['T'] = ["#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."],
        ['U'] = ["#...#", "#...#", "#...#", "#...#", "#...#", "#...#", ".###."],
        ['V'] = ["#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.."],
        ['W'] = ["#...#", "#...#", "#...#", "#.#.#", "#.#.#", "#.#.#", ".#.#."],
        ['X'] = ["#...#", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "#...#"],
        ['Y'] = ["#...#", "#...#", ".#.#.", "..#..", "..#..", "..#..", "..#.."],
        ['Z'] = ["#####", "....#", "...#.", "..#..", ".#...", "#....", "#####"],
        [':'] = [".....", "..#..", "..#..", ".....", "..#..", "..#..", "....."],
        ['.'] = [".....", ".....", ".....", ".....", ".....", ".##..", ".##.."],
        [','] = [".....", ".....", ".....", ".....", ".##..", "..#..", ".#..."],
        ['-'] = [".....", ".....", ".....", "#####", ".....", ".....", "....."],
        ['+'] = [".....", "..#..", "..#..", "#####", "..#..", "..#..", "....."],
        ['/'] = ["....#", "....#", "...#.", "..#..", ".#...", "#....", "#...."],
        ['%'] = ["##..#", "##..#", "...#.", "..#..", ".#...", "#..##", "#..##"],
        ['('] = ["...#.", "..#..", ".#...", ".#...", ".#...", "..#..", "...#."],
        [')'] = [".#...", "..#..", "...#.", "...#.", "...#.", "..#..", ".#..."],
        ['='] = [".....", ".....", "#####", ".....", "#####", ".....", "....."],
        ['>'] = [".#...", "..#..", "...#.", "....#", "...#.", "..#..", ".#..."],
        ['<'] = ["...#.", "..#..", ".#...", "#....", ".#...", "..#..", "...#."],

        // For what people say.
        ['?'] = [".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.."],
        ['!'] = ["..#..", "..#..", "..#..", "..#..", "..#..", ".....", "..#.."],
        ['\''] = ["..#..", "..#..", ".#...", ".....", ".....", ".....", "....."],
        [Fallback] = ["#####", "#...#", "#...#", "#...#", "#...#", "#...#", "#####"],

        // Lower case and the marks typed pages need (R14). Drawn only where mixed case is asked for: the HUD
        // itself stays in capitals.
        ['a'] = [".....", ".....", ".###.", "....#", ".####", "#...#", ".####"],
        ['b'] = ["#....", "#....", "####.", "#...#", "#...#", "#...#", "####."],
        ['c'] = [".....", ".....", ".###.", "#....", "#....", "#...#", ".###."],
        ['d'] = ["....#", "....#", ".####", "#...#", "#...#", "#...#", ".####"],
        ['e'] = [".....", ".....", ".###.", "#...#", "#####", "#....", ".###."],
        ['f'] = ["..##.", ".#...", "###..", ".#...", ".#...", ".#...", ".#..."],
        ['g'] = [".....", ".....", ".####", "#...#", ".####", "....#", ".###."],
        ['h'] = ["#....", "#....", "####.", "#...#", "#...#", "#...#", "#...#"],
        ['i'] = ["..#..", ".....", ".##..", "..#..", "..#..", "..#..", ".###."],
        ['j'] = ["...#.", ".....", "..##.", "...#.", "...#.", "#..#.", ".##.."],
        ['k'] = ["#....", "#....", "#..#.", "#.#..", "##...", "#.#..", "#..#."],
        ['l'] = [".##..", "..#..", "..#..", "..#..", "..#..", "..#..", ".###."],
        ['m'] = [".....", ".....", "##.#.", "#.#.#", "#.#.#", "#.#.#", "#.#.#"],
        ['n'] = [".....", ".....", "####.", "#...#", "#...#", "#...#", "#...#"],
        ['o'] = [".....", ".....", ".###.", "#...#", "#...#", "#...#", ".###."],
        ['p'] = [".....", ".....", "####.", "#...#", "####.", "#....", "#...."],
        ['q'] = [".....", ".....", ".####", "#...#", ".####", "....#", "....#"],
        ['r'] = [".....", ".....", "#.##.", "##..#", "#....", "#....", "#...."],
        ['s'] = [".....", ".....", ".####", "#....", ".###.", "....#", "####."],
        ['t'] = [".#...", ".#...", "###..", ".#...", ".#...", ".#..#", "..##."],
        ['u'] = [".....", ".....", "#...#", "#...#", "#...#", "#..##", ".##.#"],
        ['v'] = [".....", ".....", "#...#", "#...#", "#...#", ".#.#.", "..#.."],
        ['w'] = [".....", ".....", "#...#", "#.#.#", "#.#.#", "#.#.#", ".#.#."],
        ['x'] = [".....", ".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#"],
        ['y'] = [".....", ".....", "#...#", "#...#", ".####", "....#", ".###."],
        ['z'] = [".....", ".....", "#####", "...#.", "..#..", ".#...", "#####"],
        ['"'] = [".#.#.", ".#.#.", ".....", ".....", ".....", ".....", "....."],
        ['&'] = [".##..", "#..#.", "#.#..", ".#...", "#.#.#", "#..#.", ".##.#"],
        ['#'] = [".#.#.", ".#.#.", "#####", ".#.#.", "#####", ".#.#.", ".#.#."],
        [';'] = [".....", "..#..", "..#..", ".....", ".##..", "..#..", ".#..."],
        ['_'] = [".....", ".....", ".....", ".....", ".....", ".....", "#####"],
        ['*'] = [".....", "#.#.#", ".###.", "#####", ".###.", "#.#.#", "....."],
    };

    /// <summary>Draws text inside an open sprite batch. Each font pixel becomes <paramref name="scale"/> screen pixels.</summary>
    public void Draw(SpriteBatch sprites, StringBuilder text, Vector2 topLeft, int scale, Color colour)
    {
        Vector2 cursor = topLeft;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '\n')
            {
                cursor = new Vector2(topLeft.X, cursor.Y + LineHeight * scale);
                continue;
            }

            Rectangle source = new(GlyphIndex(c) * GlyphWidth, 0, GlyphWidth, GlyphHeight);
            sprites.Draw(_atlas, cursor, source, colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            cursor.X += Advance * scale;
        }
    }

    /// <summary>
    /// Draws one line of typed or handwritten text: lower case as lower case, and optionally slanted, which
    /// is how pencil is told from type. A slant moves the top two rows of each letter one pixel right.
    /// </summary>
    public void DrawMixed(SpriteBatch sprites, string text, Vector2 topLeft, int scale, Color colour, bool slanted)
    {
        // Two rows, not more: small letters start on the third row, so only capitals and tall strokes lean and
        // the bowls of small letters stay whole. A deeper slant broke p, y and g at this size.
        const int upperRows = 2;
        Vector2 cursor = topLeft;
        for (int i = 0; i < text.Length; i++)
        {
            int glyph = GlyphIndex(text[i], mixedCase: true) * GlyphWidth;
            if (slanted)
            {
                sprites.Draw(_atlas, cursor + new Vector2(scale, 0f), new Rectangle(glyph, 0, GlyphWidth, upperRows), colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
                sprites.Draw(
                    _atlas, cursor + new Vector2(0f, upperRows * scale), new Rectangle(glyph, upperRows, GlyphWidth, GlyphHeight - upperRows), colour, 0f, Vector2.Zero,
                    scale, SpriteEffects.None, 0f);
            }
            else
            {
                sprites.Draw(_atlas, cursor, new Rectangle(glyph, 0, GlyphWidth, GlyphHeight), colour, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            }

            cursor.X += Advance * scale;
        }
    }

    /// <summary>Draws one line of text turned about its own middle, for stamps. Capitals only.</summary>
    public void DrawTurned(SpriteBatch sprites, string text, Vector2 middle, float radians, int scale, Color colour)
    {
        float width = Math.Max(0, text.Length * Advance - 1) * scale, height = GlyphHeight * scale;
        float cos = MathF.Cos(radians), sin = MathF.Sin(radians);
        for (int i = 0; i < text.Length; i++)
        {
            // Each letter is turned about its own top left corner, which is itself turned about the middle.
            Vector2 offset = new(i * Advance * scale - width / 2f, -height / 2f);
            Vector2 at = middle + new Vector2(offset.X * cos - offset.Y * sin, offset.X * sin + offset.Y * cos);
            Rectangle source = new(GlyphIndex(text[i], mixedCase: false) * GlyphWidth, 0, GlyphWidth, GlyphHeight);
            sprites.Draw(_atlas, at, source, colour, radians, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }
    }

    /// <inheritdoc />
    public void Dispose() => _atlas.Dispose();

    private int GlyphIndex(char c, bool mixedCase = false)
    {
        if (mixedCase && _index.TryGetValue(c, out int exact))
        {
            return exact;
        }

        char upper = char.ToUpperInvariant(c);
        return _index.TryGetValue(upper, out int index) ? index : _index[Fallback];
    }
}
