namespace SilverSight.TextureGen;

/// <summary>
/// Checks that a texture repeats without a visible seam. The picture on one side of the wrap must carry on
/// into the other side as smoothly as it does anywhere inside.
/// </summary>
/// <remarks>
/// Many textures have a joint drawn on purpose at their edge (a plate seam, grout, a post). That is a line,
/// not a seam, so the check also looks a few pixels either side of the wrap, stepping over the joint, and
/// compares that with the same step taken everywhere inside. A real seam (a pattern that doesn't meet
/// itself) fails however far it steps.
/// </remarks>
public static class TileCheck
{
    /// <summary>How much rougher than its inside a seam may be before it counts as showing.</summary>
    public const float SeamAllowance = 1.6f;

    /// <summary>A seam this small always passes, however smooth the inside is. Colour units summed over channels.</summary>
    public const float AlwaysFine = 10f;

    /// <summary>A seam may be this much sharper than the sharpest change inside the picture.</summary>
    public const float SharpestAllowance = 1.1f;

    /// <summary>Widest joint, in pixels each side of the wrap, that is stepped over.</summary>
    public const int WidestJoint = 4;

    /// <summary>True if the texture tiles the way it is meant to. <paramref name="report"/> says what was measured.</summary>
    public static bool Tiles(Canvas canvas, Tiling tiling, out string report)
    {
        bool across = tiling is Tiling.Both or Tiling.Across;
        bool down = tiling is Tiling.Both or Tiling.Down;
        bool okX = Joins(canvas, alongX: true, out string reportX);
        bool okY = Joins(canvas, alongX: false, out string reportY);
        report = $"across {(across ? reportX : "n/a")}, down {(down ? reportY : "n/a")}";
        return (!across || okX) && (!down || okY);
    }

    /// <summary>True if the last columns run on into the first (or rows, with <paramref name="alongX"/> false).</summary>
    public static bool Joins(Canvas canvas, bool alongX, out string report)
    {
        report = string.Empty;
        for (int skip = 0; skip <= WidestJoint; skip++)
        {
            (float seam, float inside, float worstInside) = Measure(canvas, alongX, skip);
            if (skip == 0)
            {
                report = $"seam {seam:0} vs {inside:0}";
            }

            // Fine if it is no rougher than the inside usually is, or no worse than the sharpest change the
            // picture already makes inside (a checker's wrap is just one more tile edge).
            if (seam <= inside * SeamAllowance + AlwaysFine || seam <= worstInside * SharpestAllowance)
            {
                report += skip == 0 ? string.Empty : $" (joint of {skip} px stepped over)";
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// The average difference across the wrap, between the column <paramref name="skip"/> in from the far edge
    /// and the column <paramref name="skip"/> in from the near edge (the seam), and between columns the same
    /// distance apart everywhere inside: their average, and the largest.
    /// </summary>
    public static (float Seam, float Inside, float WorstInside) Measure(Canvas canvas, bool alongX, int skip = 0)
    {
        int length = alongX ? canvas.Width : canvas.Height;
        int span = alongX ? canvas.Height : canvas.Width;
        int step = skip * 2 + 1;

        float Difference(int from, int to)
        {
            float total = 0f;
            for (int j = 0; j < span; j++)
            {
                Rgba a = alongX ? canvas[from, j] : canvas[j, from];
                Rgba b = alongX ? canvas[to, j] : canvas[j, to];
                total += Math.Abs(a.R - b.R) + Math.Abs(a.G - b.G) + Math.Abs(a.B - b.B) + Math.Abs(a.A - b.A);
            }

            return total / span;
        }

        float inside = 0f, worst = 0f;
        int pairs = 0;
        for (int i = skip; i + step < length - skip; i++)
        {
            float difference = Difference(i, i + step);
            inside += difference;
            worst = MathF.Max(worst, difference);
            pairs++;
        }

        return (Difference(length - 1 - skip, skip), inside / Math.Max(1, pairs), worst);
    }
}
