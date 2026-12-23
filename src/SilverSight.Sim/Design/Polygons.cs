using System.Numerics;

namespace SilverSight.Sim.Design;

/// <summary>
/// Plan geometry for the level designer: whether an outline is one a room can have, and how to cut one that
/// bends inwards into convex pieces (D-50). Points are (X, Z) in metres. Pure.
/// </summary>
public static class Polygons
{
    /// <summary>Two points nearer than this are the same point, in metres.</summary>
    public const float SamePoint = 0.005f;

    /// <summary>The smallest floor worth calling a room, in square metres.</summary>
    public const float SmallestArea = 0.01f;

    /// <summary>How far a corner may bend the wrong way and the outline still count as convex: rounding, not shape.</summary>
    private const float ConvexSlack = 1e-4f;

    /// <summary>
    /// The area of an outline, with a sign: positive when it turns left in (X, Z), the way the level's own
    /// rooms are judged (<see cref="World.Room.TurnsLeft"/>).
    /// </summary>
    public static float SignedArea(IReadOnlyList<Vector2> points)
    {
        float twice = 0f;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 a = points[i], b = points[(i + 1) % points.Count];
            twice += a.X * b.Y - b.X * a.Y;
        }

        return twice / 2f;
    }

    /// <summary>
    /// An outline tidied for use: points on top of one another made one, points in the middle of a straight
    /// run dropped, and the whole turned to go round to the left. Fewer than three points come back if the
    /// outline has no area.
    /// </summary>
    public static List<Vector2> Tidy(IReadOnlyList<Vector2> points)
    {
        List<Vector2> kept = [];
        foreach (Vector2 point in points)
        {
            if (kept.Count == 0 || Vector2.Distance(kept[^1], point) > SamePoint)
            {
                kept.Add(point);
            }
        }

        while (kept.Count > 1 && Vector2.Distance(kept[0], kept[^1]) <= SamePoint)
        {
            kept.RemoveAt(kept.Count - 1);
        }

        // Points along a straight run add nothing, and would make a corner of no angle.
        for (int i = 0; kept.Count > 3 && i < kept.Count;)
        {
            Vector2 before = kept[(i + kept.Count - 1) % kept.Count], at = kept[i], after = kept[(i + 1) % kept.Count];
            Vector2 run = after - before;
            float off = run.LengthSquared() > 0f ? MathF.Abs(Cross(at - before, run)) / run.Length() : 0f;
            bool between = Vector2.Dot(at - before, after - at) > 0f;
            if (off <= SamePoint && between)
            {
                kept.RemoveAt(i);
            }
            else
            {
                i++;
            }
        }

        if (kept.Count >= 3 && SignedArea(kept) < 0f)
        {
            kept.Reverse();
        }

        return kept;
    }

    /// <summary>True if every corner of an outline turns the same way: a room's shape (D-50).</summary>
    public static bool IsConvex(IReadOnlyList<Vector2> points)
    {
        if (points.Count < 3)
        {
            return false;
        }

        int sign = 0;
        for (int i = 0; i < points.Count; i++)
        {
            Vector2 a = points[i], b = points[(i + 1) % points.Count], c = points[(i + 2) % points.Count];
            float turn = Cross(b - a, c - b);
            if (MathF.Abs(turn) <= ConvexSlack)
            {
                continue;
            }

            int now = turn > 0f ? 1 : -1;
            if (sign != 0 && now != sign)
            {
                return false;
            }

            sign = now;
        }

        return sign != 0;
    }

    /// <summary>True if no two sides of an outline cross: it can be the floor of something.</summary>
    public static bool IsSimple(IReadOnlyList<Vector2> points)
    {
        int count = points.Count;
        if (count < 3)
        {
            return false;
        }

        for (int i = 0; i < count; i++)
        {
            for (int j = i + 1; j < count; j++)
            {
                // Neighbouring sides share a corner, which is not a crossing.
                if (j == i + 1 || (i == 0 && j == count - 1))
                {
                    continue;
                }

                if (SegmentsCross(points[i], points[(i + 1) % count], points[j], points[(j + 1) % count]))
                {
                    return false;
                }
            }
        }

        return true;
    }

    /// <summary>
    /// Cuts an outline into convex pieces that together cover it exactly, as few as a simple method finds:
    /// triangles first, then neighbours joined back wherever the result is still convex. A convex outline
    /// comes back as itself. An outline that can't be a floor (it crosses itself, or has no area) gives none.
    /// </summary>
    public static List<List<Vector2>> SplitConvex(IReadOnlyList<Vector2> outline)
    {
        List<Vector2> points = Tidy(outline);
        if (points.Count < 3 || MathF.Abs(SignedArea(points)) < SmallestArea || !IsSimple(points))
        {
            return [];
        }

        if (IsConvex(points))
        {
            return [points];
        }

        List<List<Vector2>> pieces = Triangles(points);
        JoinWhereConvex(pieces);
        return pieces;
    }

    /// <summary>True if a plan point is inside an outline, or on its edge.</summary>
    public static bool Contains(IReadOnlyList<Vector2> points, Vector2 point)
    {
        bool inside = false;
        for (int i = 0, j = points.Count - 1; i < points.Count; j = i++)
        {
            Vector2 a = points[i], b = points[j];
            if (DistanceToSegment(point, a, b) <= SamePoint)
            {
                return true;
            }

            if ((a.Y > point.Y) != (b.Y > point.Y) && point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
            {
                inside = !inside;
            }
        }

        return inside;
    }

    /// <summary>How far a point is from a stretch of line, in metres.</summary>
    public static float DistanceToSegment(Vector2 point, Vector2 a, Vector2 b) => Vector2.Distance(point, ClosestOnSegment(point, a, b));

    /// <summary>The point on a stretch of line nearest another point.</summary>
    public static Vector2 ClosestOnSegment(Vector2 point, Vector2 a, Vector2 b)
    {
        Vector2 along = b - a;
        float length = along.LengthSquared();
        if (length <= 0f)
        {
            return a;
        }

        return a + along * Math.Clamp(Vector2.Dot(point - a, along) / length, 0f, 1f);
    }

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    private static bool SegmentsCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
    {
        float d1 = Cross(d - c, a - c), d2 = Cross(d - c, b - c), d3 = Cross(b - a, c - a), d4 = Cross(b - a, d - a);
        if (((d1 > 0f && d2 < 0f) || (d1 < 0f && d2 > 0f)) && ((d3 > 0f && d4 < 0f) || (d3 < 0f && d4 > 0f)))
        {
            return true;
        }

        // Touching counts as crossing too: a corner resting on another side makes no floor.
        return DistanceToSegment(a, c, d) <= SamePoint || DistanceToSegment(b, c, d) <= SamePoint
            || DistanceToSegment(c, a, b) <= SamePoint || DistanceToSegment(d, a, b) <= SamePoint;
    }

    /// <summary>Cuts a left-turning simple outline into triangles by clipping its ears.</summary>
    private static List<List<Vector2>> Triangles(List<Vector2> points)
    {
        List<Vector2> left = [.. points];
        List<List<Vector2>> triangles = [];
        int guard = left.Count * left.Count + 8;
        while (left.Count > 3 && guard-- > 0)
        {
            bool clipped = false;
            for (int i = 0; i < left.Count; i++)
            {
                Vector2 before = left[(i + left.Count - 1) % left.Count], at = left[i], after = left[(i + 1) % left.Count];
                if (Cross(at - before, after - at) <= ConvexSlack || AnyInside(left, before, at, after))
                {
                    continue;
                }

                triangles.Add([before, at, after]);
                left.RemoveAt(i);
                clipped = true;
                break;
            }

            if (!clipped)
            {
                // Nothing left that is an ear: only slivers remain, which carry no floor.
                break;
            }
        }

        if (left.Count == 3 && MathF.Abs(SignedArea(left)) > 1e-6f)
        {
            triangles.Add(left);
        }

        return triangles;
    }

    private static bool AnyInside(List<Vector2> points, Vector2 a, Vector2 b, Vector2 c)
    {
        foreach (Vector2 point in points)
        {
            if (Vector2.Distance(point, a) <= SamePoint || Vector2.Distance(point, b) <= SamePoint || Vector2.Distance(point, c) <= SamePoint)
            {
                continue;
            }

            if (Cross(b - a, point - a) >= 0f && Cross(c - b, point - b) >= 0f && Cross(a - c, point - c) >= 0f)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Joins pieces that share a side wherever the two together are still convex, until none can be.</summary>
    private static void JoinWhereConvex(List<List<Vector2>> pieces)
    {
        bool joined = true;
        while (joined)
        {
            joined = false;
            for (int i = 0; i < pieces.Count && !joined; i++)
            {
                for (int j = i + 1; j < pieces.Count && !joined; j++)
                {
                    if (TryJoin(pieces[i], pieces[j]) is List<Vector2> both)
                    {
                        pieces[i] = both;
                        pieces.RemoveAt(j);
                        joined = true;
                    }
                }
            }
        }
    }

    /// <summary>Two left-turning pieces sharing a whole side, made one, if that one is convex.</summary>
    private static List<Vector2>? TryJoin(List<Vector2> a, List<Vector2> b)
    {
        for (int i = 0; i < a.Count; i++)
        {
            Vector2 a0 = a[i], a1 = a[(i + 1) % a.Count];
            for (int j = 0; j < b.Count; j++)
            {
                // The shared side runs one way in one piece and the other way in the other.
                Vector2 b0 = b[j], b1 = b[(j + 1) % b.Count];
                if (Vector2.Distance(a0, b1) > SamePoint || Vector2.Distance(a1, b0) > SamePoint)
                {
                    continue;
                }

                List<Vector2> both = [];
                for (int k = 0; k < a.Count; k++)
                {
                    both.Add(a[(i + 1 + k) % a.Count]);
                }

                for (int k = 1; k < b.Count - 1; k++)
                {
                    both.Add(b[(j + 1 + k) % b.Count]);
                }

                List<Vector2> tidy = Tidy(both);
                return tidy.Count >= 3 && IsConvex(tidy) ? tidy : null;
            }
        }

        return null;
    }
}
