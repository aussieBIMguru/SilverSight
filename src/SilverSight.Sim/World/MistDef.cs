using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A place where mist stands: spray kicked up at the foot of falling water, over a rapid, off a hot
/// spring (JUNGLE; Gavin, 25 Dec 2026: "the river rapids would ideally look mistier, like water kicking
/// up vs a texture for the breakers"). A fixed number of soft puffs rise from it, swell and thin, over and
/// over, for as long as the level runs. Where each puff is at a moment depends only on the sim's clock,
/// so nothing is kept and nothing is made as it is drawn. It is only looked at: it hides nobody.
/// Every number is a first guess.
/// </summary>
/// <param name="Position">The middle of where the puffs are born, at the water.</param>
public sealed record MistDef(Vector3 Position)
{
    /// <summary>How far across the patch they are born in is, in metres; a puff ends about this wide.</summary>
    public float Wide { get; init; } = 3f;

    /// <summary>How far a puff rises in its life, in metres.</summary>
    public float Rise { get; init; } = 2f;

    /// <summary>How many puffs are in the air at once.</summary>
    public int Puffs { get; init; } = 6;

    /// <summary>Seconds a puff lasts.</summary>
    public float Seconds { get; init; } = 3.2f;

    /// <summary>How far a puff drifts sideways in its life, in metres: the way the air is moving.</summary>
    public Vector2 Drift { get; init; }

    /// <summary>The mist's colour, each part 0 to 1: white, or white as the light of the place has it.</summary>
    public Vector3 Colour { get; init; } = new(0.9f, 0.92f, 0.9f);

    /// <summary>How far off the water that makes it is heard falling, in the open, in metres. 0, as a rule, for spray with no sound of its own.</summary>
    public float HeardMetres { get; init; }

    /// <summary>
    /// Where one of the puffs is at a moment, how wide it is, and how far through its life (0 just born,
    /// 1 gone). The same for the same clock, always.
    /// </summary>
    /// <param name="index">Which puff, from 0 to <see cref="Puffs"/> less one.</param>
    /// <param name="seconds">The sim's clock.</param>
    /// <param name="at">Receives its middle.</param>
    /// <param name="size">Receives its width, in metres.</param>
    /// <returns>How far through its life it is, 0 to 1.</returns>
    public float PuffAt(int index, double seconds, out Vector3 at, out float size)
    {
        int count = Math.Max(1, Puffs);
        double turns = seconds / Math.Max(0.2f, Seconds) + index / (double)count;
        long life = (long)Math.Floor(turns);
        float gone = (float)(turns - life);

        // Each life of each puff starts somewhere of its own in the patch.
        float angle = Hash(index, life, 1) * MathF.Tau, out1 = MathF.Sqrt(Hash(index, life, 2)) * Wide * 0.5f;
        float lift = Hash(index, life, 3);
        at = Position + new Vector3(
            MathF.Cos(angle) * out1 + Drift.X * gone,
            Wide * 0.15f + lift * Wide * 0.12f + Rise * gone * (0.7f + 0.3f * lift),
            MathF.Sin(angle) * out1 + Drift.Y * gone);

        // It swells fast at first and then slowly, as a cloud does.
        size = Wide * (0.4f + 0.6f * MathF.Sqrt(gone)) * (0.85f + 0.3f * Hash(index, life, 4));
        return gone;
    }

    private static float Hash(int index, long life, int salt)
    {
        uint hash = (uint)(index * 73856093) ^ (uint)(life * 19349663L) ^ (uint)(salt * 83492791);
        hash ^= hash >> 13;
        hash *= 0x5bd1e995u;
        hash ^= hash >> 15;
        return (hash & 0xFFFFFF) / 16777216f;
    }
}
