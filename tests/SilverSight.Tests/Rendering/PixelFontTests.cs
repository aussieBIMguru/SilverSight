using SilverSight.Engine.Rendering;

namespace SilverSight.Tests.Rendering;

/// <summary>The code-drawn 5×7 font.</summary>
public sealed class PixelFontTests
{
    [Fact]
    public void EveryGlyph_IsSevenRowsOfFiveDotsOrHashes()
    {
        Assert.All(PixelFont.Glyphs, glyph =>
        {
            Assert.Equal(PixelFont.GlyphHeight, glyph.Value.Length);
            Assert.All(glyph.Value, row =>
            {
                Assert.Equal(PixelFont.GlyphWidth, row.Length);
                Assert.All(row, c => Assert.True(c is '#' or '.', $"Glyph '{glyph.Key}' has '{c}'."));
            });
        });
    }

    [Fact]
    public void HasDigitsAndCapitals()
    {
        IEnumerable<char> needed = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ :./-%";

        Assert.All(needed, c => Assert.True(PixelFont.Glyphs.ContainsKey(c), $"No glyph for '{c}'."));
    }

    [Fact]
    public void HasRealLowerCase_AndTheMarksTypedPagesNeed()
    {
        IEnumerable<char> needed = "abcdefghijklmnopqrstuvwxyz\"&#;'?!,";

        Assert.All(needed, c => Assert.True(PixelFont.Glyphs.ContainsKey(c), $"No glyph for '{c}'."));
    }

    [Fact]
    public void NoTwoGlyphsLookTheSame()
    {
        List<string> shapes = [.. PixelFont.Glyphs.Values.Select(rows => string.Concat(rows))];

        Assert.Equal(shapes.Count, shapes.Distinct().Count());
    }
}
