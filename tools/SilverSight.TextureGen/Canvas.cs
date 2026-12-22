namespace SilverSight.TextureGen;

/// <summary>A colour with alpha, 8 bits a channel.</summary>
/// <param name="R">Red.</param>
/// <param name="G">Green.</param>
/// <param name="B">Blue.</param>
/// <param name="A">Alpha: 0 is a hole, 255 solid.</param>
public readonly record struct Rgba(byte R, byte G, byte B, byte A = 255)
{
    /// <summary>A hole: fully transparent.</summary>
    public static Rgba Clear => new(0, 0, 0, 0);

    /// <summary>The colour made brighter or darker: 1 leaves it alone.</summary>
    public Rgba Scaled(float factor) => new(Clamp(R * factor), Clamp(G * factor), Clamp(B * factor), A);

    /// <summary>A blend towards another colour: 0 is this one, 1 the other.</summary>
    public Rgba Mixed(Rgba other, float amount) => new(
        Clamp(R + (other.R - R) * amount), Clamp(G + (other.G - G) * amount), Clamp(B + (other.B - B) * amount), A);

    /// <summary>How different two colours look, as a squared distance in RGB.</summary>
    public int DistanceSquared(Rgba other)
    {
        int r = R - other.R, g = G - other.G, b = B - other.B;
        return r * r + g * g + b * b;
    }

    private static byte Clamp(float value) => (byte)Math.Clamp((int)MathF.Round(value), 0, 255);
}

/// <summary>
/// A small picture to paint on. Coordinates wrap round, so a shape drawn across an edge comes back on the
/// other side: that is what makes a texture tile.
/// </summary>
public sealed class Canvas
{
    private readonly Rgba[] _pixels;

    /// <summary>Creates a canvas filled with one colour.</summary>
    public Canvas(int width, int height, Rgba fill = default)
    {
        Width = width;
        Height = height;
        _pixels = new Rgba[width * height];
        Array.Fill(_pixels, fill);
    }

    /// <summary>Width in pixels.</summary>
    public int Width { get; }

    /// <summary>Height in pixels.</summary>
    public int Height { get; }

    /// <summary>The pixels, row by row from the top.</summary>
    public ReadOnlySpan<Rgba> Pixels => _pixels;

    /// <summary>The pixel at (x, y), wrapping round the edges.</summary>
    public Rgba this[int x, int y]
    {
        get => _pixels[Wrap(y, Height) * Width + Wrap(x, Width)];
        set => _pixels[Wrap(y, Height) * Width + Wrap(x, Width)] = value;
    }

    /// <summary>Paints every pixel from a function of its position.</summary>
    public Canvas Paint(Func<int, int, Rgba> colourAt)
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                _pixels[y * Width + x] = colourAt(x, y);
            }
        }

        return this;
    }

    /// <summary>Changes every pixel by a function of its position and present colour.</summary>
    public Canvas Change(Func<int, int, Rgba, Rgba> change)
    {
        for (int y = 0; y < Height; y++)
        {
            for (int x = 0; x < Width; x++)
            {
                _pixels[y * Width + x] = change(x, y, _pixels[y * Width + x]);
            }
        }

        return this;
    }

    /// <summary>Fills a rectangle; it wraps if it runs off an edge.</summary>
    public Canvas Rect(int x, int y, int width, int height, Rgba colour)
    {
        for (int j = 0; j < height; j++)
        {
            for (int i = 0; i < width; i++)
            {
                this[x + i, y + j] = colour;
            }
        }

        return this;
    }

    /// <summary>
    /// A raised (or sunk) panel: a filled rectangle with a light edge on the top and left and a dark one on
    /// the bottom and right, the way light from above catches a plate.
    /// </summary>
    public Canvas Panel(int x, int y, int width, int height, Rgba face, Rgba light, Rgba dark)
    {
        Rect(x, y, width, height, face);
        Rect(x, y, width, 1, light);
        Rect(x, y, 1, height, light);
        Rect(x, y + height - 1, width, 1, dark);
        Rect(x + width - 1, y, 1, height, dark);
        return this;
    }

    /// <summary>A filled circle; it wraps if it runs off an edge.</summary>
    public Canvas Disc(float centreX, float centreY, float radius, Rgba colour)
    {
        int reach = (int)MathF.Ceiling(radius);
        for (int j = -reach; j <= reach; j++)
        {
            for (int i = -reach; i <= reach; i++)
            {
                float px = MathF.Floor(centreX) + i + 0.5f - centreX, py = MathF.Floor(centreY) + j + 0.5f - centreY;
                if (px * px + py * py <= radius * radius)
                {
                    this[(int)MathF.Floor(centreX) + i, (int)MathF.Floor(centreY) + j] = colour;
                }
            }
        }

        return this;
    }

    /// <summary>
    /// Snaps every pixel to the nearest colour of a small palette, which is what gives the set its period
    /// look. Holes stay holes.
    /// </summary>
    public Canvas Quantise(IReadOnlyList<Rgba> palette)
    {
        for (int i = 0; i < _pixels.Length; i++)
        {
            Rgba pixel = _pixels[i];
            if (pixel.A < 128)
            {
                _pixels[i] = Rgba.Clear;
                continue;
            }

            Rgba best = palette[0];
            int bestDistance = int.MaxValue;
            foreach (Rgba candidate in palette)
            {
                int distance = pixel.DistanceSquared(candidate);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                }
            }

            _pixels[i] = best with { A = 255 };
        }

        return this;
    }

    /// <summary>How many different colours it uses, counting a hole as one.</summary>
    public int CountColours() => new HashSet<Rgba>(_pixels).Count;

    private static int Wrap(int value, int size) => ((value % size) + size) % size;
}
