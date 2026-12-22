using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SilverSight.Engine.Rendering;

/// <summary>Makes small textures from code: the brief's art is drawn by functions, not loaded from files.</summary>
public static class CodeTexture
{
    /// <summary>Fills a texture pixel by pixel. Row 0 is the top.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="width">Width in texels; 32 or 64 for the period look.</param>
    /// <param name="height">Height in texels.</param>
    /// <param name="paint">Gives the colour of texel (x, y).</param>
    public static Texture2D Create(GraphicsDevice device, int width, int height, Func<int, int, Color> paint)
    {
        Color[] pixels = Paint(width, height, paint);
        Texture2D texture = new(device, width, height, false, SurfaceFormat.Color);
        texture.SetData(pixels);
        return texture;
    }

    /// <summary>The pixels <see cref="Create"/> would upload, without a device, so patterns can be tested.</summary>
    public static Color[] Paint(int width, int height, Func<int, int, Color> paint)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(width, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(height, 1);

        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                pixels[y * width + x] = paint(x, y);
            }
        }

        return pixels;
    }

    /// <summary>A small, repeatable noise value 0..1 for texel (x, y), so patterns vary without a random generator.</summary>
    public static float Hash(int x, int y, int seed = 0)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263 + seed * 362437);
            h = (h ^ (h >> 13)) * 1274126177u;
            h ^= h >> 16;
            return (h & 0xFFFF) / 65535f;
        }
    }
}
