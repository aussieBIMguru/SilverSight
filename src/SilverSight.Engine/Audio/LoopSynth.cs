namespace SilverSight.Engine.Audio;

/// <summary>What a background loop is made of: tones that hold, and filtered noise that swells and falls.</summary>
/// <param name="Name">Sound name.</param>
/// <param name="Seconds">Length of the loop. Everything in it repeats exactly over this time.</param>
public sealed record LoopPreset(string Name, float Seconds)
{
    /// <summary>Steady tones, in hertz, each with its loudness. Each is nudged to fit the loop a whole number of times.</summary>
    public (float Hertz, float Volume)[] Tones { get; init; } = [];

    /// <summary>Loudness of the noise.</summary>
    public float Noise { get; init; }

    /// <summary>The noise is rolled off above this, in hertz.</summary>
    public float NoiseLowpass { get; init; } = 600f;

    /// <summary>How many times the noise swells and falls in one loop. 0 keeps it steady.</summary>
    public int Swells { get; init; }

    /// <summary>How deep each swell is, 0 (none) to 1 (down to silence between them).</summary>
    public float SwellDepth { get; init; } = 0.6f;

    /// <summary>Overall level, 0 to 1.</summary>
    public float Volume { get; init; } = 0.5f;
}

/// <summary>
/// Renders background loops (hum, wind, sea) that repeat without a click: tones fit the loop exactly, swells
/// fit it exactly, and the noise is cross-faded into its own start.
/// </summary>
public static class LoopSynth
{
    /// <summary>The share of a loop over which the end of its noise is faded into the start.</summary>
    public const float CrossfadeShare = 0.12f;

    /// <summary>Renders a loop to mono samples.</summary>
    public static short[] Render(LoopPreset preset, int sampleRate = Synth.DefaultSampleRate)
    {
        int length = Math.Max(16, (int)(preset.Seconds * sampleRate));
        float[] mix = new float[length];
        float seconds = length / (float)sampleRate;

        foreach ((float hertz, float volume) in preset.Tones)
        {
            // The nearest pitch that fits a whole number of cycles into the loop.
            float cycles = MathF.Max(1f, MathF.Round(hertz * seconds));
            for (int i = 0; i < length; i++)
            {
                mix[i] += MathF.Sin(MathF.Tau * cycles * i / length) * volume;
            }
        }

        if (preset.Noise > 0f)
        {
            AddNoise(mix, preset, sampleRate);
        }

        short[] samples = new short[length];
        for (int i = 0; i < length; i++)
        {
            samples[i] = (short)Math.Clamp(MathF.Tanh(mix[i] * preset.Volume) * short.MaxValue, short.MinValue, short.MaxValue);
        }

        return samples;
    }

    private static void AddNoise(float[] mix, LoopPreset preset, int sampleRate)
    {
        // Run the noise for a loop and a bit, then fold the extra back over the start.
        int length = mix.Length;
        int fade = Math.Max(1, (int)(length * CrossfadeShare));
        float[] noise = new float[length + fade];
        float blend = 1f - MathF.Exp(-MathF.Tau * preset.NoiseLowpass / sampleRate);
        uint state = 0x1F2E3D4C;
        float first = 0f, second = 0f;
        for (int i = 0; i < noise.Length; i++)
        {
            state = state * 1664525u + 1013904223u;
            float white = (state >> 8) / 8388608f - 1f;
            first += (white - first) * blend;
            second += (first - second) * blend;
            noise[i] = second;
        }

        for (int i = 0; i < length; i++)
        {
            float sample = noise[i];
            if (i < fade)
            {
                float share = i / (float)fade;
                sample = sample * share + noise[length + i] * (1f - share);
            }

            float swell = preset.Swells <= 0
                ? 1f
                : 1f - preset.SwellDepth * (0.5f + 0.5f * MathF.Cos(MathF.Tau * preset.Swells * i / length));

            // Low-passed noise is quiet; bring it back up to about the level of the white noise it came from.
            mix[i] += sample * swell * preset.Noise * 6f;
        }
    }
}
