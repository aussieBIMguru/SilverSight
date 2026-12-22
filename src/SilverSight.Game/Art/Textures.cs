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

    private static Color Scale(Color colour, float factor) =>
        new((int)(colour.R * factor), (int)(colour.G * factor), (int)(colour.B * factor));
}
