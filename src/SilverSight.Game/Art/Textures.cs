using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Art;

/// <summary>Surface patterns, drawn in code. Each returns a colour for texel (x, y) of a 64×64 tile.</summary>
public static class Textures
{
    /// <summary>Side length of every surface texture, in texels.</summary>
    public const int Size = 64;

    /// <summary>A wooden crate side: a dark frame, a diagonal brace and grainy planks.</summary>
    public static Color Crate(int x, int y)
    {
        const int frame = 6;
        bool onFrame = x < frame || y < frame || x >= Size - frame || y >= Size - frame;
        bool onBrace = Math.Abs(x - y) < 5;
        bool plankGap = y % 13 == 0;

        float grain = 0.85f + 0.15f * CodeTexture.Hash(x / 3, y, seed: 1);
        Color wood = new(168, 124, 70);
        if (onFrame || onBrace)
        {
            wood = new Color(120, 84, 44);
        }
        else if (plankGap)
        {
            wood = new Color(70, 48, 26);
        }

        return Scale(wood, grain);
    }

    /// <summary>Worn grey floor tiles, four to a texture, with dark grout.</summary>
    public static Color FloorTiles(int x, int y)
    {
        const int tile = Size / 2;
        bool grout = x % tile < 2 || y % tile < 2;
        if (grout)
        {
            return new Color(46, 48, 52);
        }

        float wear = 0.8f + 0.2f * CodeTexture.Hash(x / 2, y / 2, seed: 2);
        bool darkTile = (x / tile + y / tile) % 2 == 1;
        Color stone = darkTile ? new Color(112, 116, 120) : new Color(150, 152, 150);
        return Scale(stone, wear);
    }

    /// <summary>Painted concrete wall: two panels with a seam, a darker skirting band, and a little staining.</summary>
    public static Color ConcreteWall(int x, int y)
    {
        bool seam = x == 0 || x == Size / 2;
        bool skirting = y >= Size - 8;
        float stain = 0.86f + 0.14f * CodeTexture.Hash(x / 4, y / 4, seed: 3);
        float speck = CodeTexture.Hash(x, y, seed: 4) > 0.93f ? 0.88f : 1f;

        Color paint = skirting ? new Color(96, 104, 92) : new Color(178, 184, 170);
        if (seam)
        {
            paint = new Color(120, 126, 116);
        }

        return Scale(paint, stain * speck);
    }

    /// <summary>Square ceiling panels in a thin metal grid.</summary>
    public static Color CeilingPanels(int x, int y)
    {
        bool grid = x % Size < 3 || y % Size < 3;
        if (grid)
        {
            return new Color(90, 92, 96);
        }

        float pits = CodeTexture.Hash(x / 2, y / 2, seed: 5) > 0.8f ? 0.85f : 1f;
        return Scale(new Color(196, 194, 184), pits);
    }

    /// <summary>A lamp's glowing face: near-white with a faint warm edge.</summary>
    public static Color LampGlow(int x, int y)
    {
        int edge = Math.Min(Math.Min(x, y), Math.Min(Size - 1 - x, Size - 1 - y));
        return edge < 6 ? new Color(220, 210, 180) : new Color(255, 252, 236);
    }

    private static Color Scale(Color colour, float factor) =>
        new((int)(colour.R * factor), (int)(colour.G * factor), (int)(colour.B * factor));
}
