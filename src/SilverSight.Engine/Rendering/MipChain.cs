using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SilverSight.Engine.Rendering;

/// <summary>
/// Prepares a loaded picture for the world shader: smaller copies for distance (mipmaps), and clean edges
/// round holes. Works on plain pixel arrays, so it can be tested without a graphics device.
/// </summary>
public static class MipChain
{
    /// <summary>Texels with alpha below this are holes.</summary>
    public const byte HoleBelow = 128;

    private const int BleedPasses = 8;

    /// <summary>True if any texel is a hole, so the texture is a cut-out (a rail, a ladder, a grating).</summary>
    public static bool HasHoles(ReadOnlySpan<Color> pixels)
    {
        foreach (Color pixel in pixels)
        {
            if (pixel.A < HoleBelow)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Gives every hole the colour of the solid texels beside it (alpha stays 0). The three-point filter blends
    /// neighbouring texels, and without this the black of a PNG's transparent pixels shows as a dark fringe
    /// round every bar.
    /// </summary>
    public static void BleedIntoHoles(Color[] pixels, int width, int height)
    {
        bool[] coloured = new bool[pixels.Length];
        for (int i = 0; i < pixels.Length; i++)
        {
            coloured[i] = pixels[i].A >= HoleBelow;
            if (!coloured[i])
            {
                pixels[i] = Color.Transparent;
            }
        }

        bool[] next = new bool[pixels.Length];
        for (int pass = 0; pass < BleedPasses; pass++)
        {
            bool changed = false;
            coloured.CopyTo(next, 0);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    int at = y * width + x;
                    if (coloured[at])
                    {
                        continue;
                    }

                    // Average the solid or already-filled neighbours, wrapping round as the texture does.
                    int r = 0, g = 0, b = 0, count = 0;
                    for (int n = 0; n < 4; n++)
                    {
                        int nx = (x + (n == 0 ? 1 : n == 1 ? -1 : 0) + width) % width;
                        int ny = (y + (n == 2 ? 1 : n == 3 ? -1 : 0) + height) % height;
                        if (coloured[ny * width + nx])
                        {
                            Color neighbour = pixels[ny * width + nx];
                            r += neighbour.R;
                            g += neighbour.G;
                            b += neighbour.B;
                            count++;
                        }
                    }

                    if (count > 0)
                    {
                        pixels[at] = new Color(r / count, g / count, b / count, 0);
                        next[at] = true;
                        changed = true;
                    }
                }
            }

            next.CopyTo(coloured, 0);
            if (!changed)
            {
                break;
            }
        }
    }

    /// <summary>
    /// The picture at half size, each texel the average of the four it covers. An odd width or height drops
    /// its last column or row.
    /// </summary>
    public static Color[] Halve(Color[] pixels, int width, int height, out int halfWidth, out int halfHeight)
    {
        halfWidth = Math.Max(1, width / 2);
        halfHeight = Math.Max(1, height / 2);
        Color[] half = new Color[halfWidth * halfHeight];
        for (int y = 0; y < halfHeight; y++)
        {
            for (int x = 0; x < halfWidth; x++)
            {
                int x0 = Math.Min(x * 2, width - 1), x1 = Math.Min(x * 2 + 1, width - 1);
                int y0 = Math.Min(y * 2, height - 1), y1 = Math.Min(y * 2 + 1, height - 1);
                Color a = pixels[y0 * width + x0], b = pixels[y0 * width + x1];
                Color c = pixels[y1 * width + x0], d = pixels[y1 * width + x1];
                half[y * halfWidth + x] = new Color(
                    (a.R + b.R + c.R + d.R + 2) / 4, (a.G + b.G + c.G + d.G + 2) / 4,
                    (a.B + b.B + c.B + d.B + 2) / 4, (a.A + b.A + c.A + d.A + 2) / 4);
            }
        }

        return half;
    }

    /// <summary>
    /// Makes a texture from pixels. A solid picture gets mipmaps down to 4 texels, so it calms down with
    /// distance instead of shimmering. A cut-out gets none: averaging its holes away would make rails and
    /// gratings vanish at range.
    /// </summary>
    public static Texture2D CreateTexture(GraphicsDevice device, Color[] pixels, int width, int height)
    {
        if (HasHoles(pixels))
        {
            BleedIntoHoles(pixels, width, height);
            Texture2D cutOut = new(device, width, height, false, SurfaceFormat.Color);
            cutOut.SetData(pixels);
            return cutOut;
        }

        Texture2D texture = new(device, width, height, true, SurfaceFormat.Color);
        Color[] level = pixels;
        int levelWidth = width, levelHeight = height;
        for (int i = 0; i < texture.LevelCount; i++)
        {
            texture.SetData(i, null, level, 0, levelWidth * levelHeight);
            level = Halve(level, levelWidth, levelHeight, out levelWidth, out levelHeight);
        }

        return texture;
    }
}
