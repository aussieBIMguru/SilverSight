using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A blizzard over a level (SUMMIT; Gavin, 24 Dec 2026: "Run and gun, with whiteouts"). On a fixed
/// rhythm, the same every time, the snow closes in: the wind is heard rising for a few seconds, then for
/// a few more nobody out of doors sees past a few metres, the player included; then it thins. Move up
/// under it, as a shot was fired under SHIPYARD's thunder. Pure of the sim's clock. Every number is a
/// first guess until played.
/// </summary>
public sealed record BlizzardDef
{
    /// <summary>Seconds from the start of the level to the first whiteout.</summary>
    public float FirstSeconds { get; init; } = 22f;

    /// <summary>Seconds from the start of each whiteout to the start of the next, used in turn, round and round.</summary>
    public float[] GapsSeconds { get; init; } = [27f, 33f, 24f, 30f];

    /// <summary>Seconds before each whiteout in which the wind is heard rising and the view begins to thicken.</summary>
    public float WarnSeconds { get; init; } = 3f;

    /// <summary>Seconds a whiteout lasts at its full.</summary>
    public float WhiteSeconds { get; init; } = 7f;

    /// <summary>Seconds it takes to thin again afterwards.</summary>
    public float ClearSeconds { get; init; } = 2f;

    /// <summary>How far anyone out of doors sees while it is at its full, in metres.</summary>
    public float SightMetres { get; init; } = 5f;

    /// <summary>How thick the view is while the wind is rising, as a share of the full whiteout, 0 to 1.</summary>
    public float WarnStrength { get; init; } = 0.45f;

    /// <summary>How many times as thick as usual the snow in the air is between whiteouts, and how many times as hard it is blown (ESCAPE). Only looked at.</summary>
    public float Flakes { get; init; } = 1f;

    /// <inheritdoc cref="Flakes"/>
    public float Wind { get; init; } = 1f;

    /// <summary>Whether the first warning is put into words for somebody indoors too; if not, it waits for the first one they are out in.</summary>
    public bool WarnsIndoors { get; init; } = true;

    /// <summary>
    /// Ids of rooms: the rhythm is counted from the first time the player stands in any of them, and not from the start of the level, so
    /// that a stretch meant to be crossed in a whiteout is crossed in one whoever takes how long to reach it (ESCAPE's walls). Empty for the start.
    /// </summary>
    public string[] CountedFrom { get; init; } = [];

    /// <summary>The colour a whiteout turns the sky and everything far off: snow by day, unless the level says otherwise.</summary>
    public Vector3 White { get; init; } = new(0.737f, 0.761f, 0.8f);

    /// <summary>True where snow is falling the whole time.</summary>
    public bool Snow { get; init; } = true;

    /// <summary>The id of the one room it is seen falling in, for a level with other rooms open to the sky that it doesn't reach (HAVEN's silos); null for all of them.</summary>
    public string? SnowsIn { get; init; }

    /// <summary>
    /// When the whiteout that is on, or the last one to have begun, began, in seconds; negative before the first.
    /// </summary>
    public double LastStart(double seconds)
    {
        if (seconds < FirstSeconds)
        {
            return -1.0;
        }

        double round = 0.0;
        foreach (float gap in GapsSeconds)
        {
            round += MinGap(gap);
        }

        if (round <= 0.0)
        {
            return FirstSeconds;
        }

        double into = (seconds - FirstSeconds) % round, start = seconds - into;
        foreach (float gap in GapsSeconds)
        {
            double length = MinGap(gap);
            if (into < length)
            {
                break;
            }

            into -= length;
            start += length;
        }

        return start;
    }

    /// <summary>When the next whiteout after a time begins, in seconds.</summary>
    public double NextStart(double seconds)
    {
        double last = LastStart(seconds);
        if (last < 0.0)
        {
            return FirstSeconds;
        }

        // The gap in use is the one whose start this was: step a hair past it and ask again.
        double probe = last;
        for (int i = 0; i < 400; i++)
        {
            probe += 0.25;
            double next = LastStart(probe);
            if (next > last + 1e-6)
            {
                return next;
            }
        }

        return last;
    }

    /// <summary>Whether a whiteout is at its full at a time: nobody out of doors sees past <see cref="SightMetres"/>.</summary>
    public bool WhiteAt(double seconds)
    {
        double last = LastStart(seconds);
        return last >= 0.0 && seconds - last < WhiteSeconds;
    }

    /// <summary>Whether the wind is rising at a time: a whiteout is about to begin.</summary>
    public bool WarningAt(double seconds) => !WhiteAt(seconds) && NextStart(seconds) - seconds <= WarnSeconds;

    /// <summary>
    /// How thick the view is at a time, 0 to 1: nothing, then thickening as the wind rises, full for the
    /// whiteout, and thinning after it.
    /// </summary>
    public float Strength(double seconds)
    {
        double last = LastStart(seconds);
        float after = 0f;
        if (last >= 0.0)
        {
            double since = seconds - last;
            if (since < WhiteSeconds)
            {
                return 1f;
            }

            after = ClearSeconds > 0f ? Math.Clamp(1f - (float)((since - WhiteSeconds) / ClearSeconds), 0f, 1f) : 0f;
        }

        double until = NextStart(seconds) - seconds;
        float before = WarnSeconds > 0f && until <= WarnSeconds ? WarnStrength * (1f - (float)(until / WarnSeconds)) : 0f;
        return MathF.Max(after, before);
    }

    // A gap can never be shorter than the whiteout and its warning: one must end before the next is heard coming.
    private double MinGap(float gap) => Math.Max(gap, WhiteSeconds + ClearSeconds + WarnSeconds + 1f);
}
