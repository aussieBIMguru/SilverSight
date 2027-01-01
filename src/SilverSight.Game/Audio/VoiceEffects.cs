namespace SilverSight.Game.Audio;

/// <summary>
/// What a spoken clip is heard through, put on as it is loaded, so that it can be changed without making
/// the clips again. (Gavin, 26 Dec 2026: Varrick "more like it's coming via speakers, slightest
/// distortion and echo, maybe not quite as loud"; and "all radio voices need to sound like via radio,
/// slight static in/out".) Every number is a first guess, unheard by Claude.
/// </summary>
public static class VoiceEffects
{
    /// <summary>Seconds of static as a radio opens before the words, and as it shuts after them.</summary>
    public const float StaticInSeconds = 0.14f, StaticOutSeconds = 0.2f;

    /// <summary>How loud that static is, and the hiss left under the words, beside the words themselves.</summary>
    public const float StaticShare = 0.45f, HissShare = 0.07f;

    /// <summary>How hard a radio and a loudspeaker are driven: 1 is hardly at all.</summary>
    public const float RadioDrive = 2f, SpeakerDrive = 2.4f;

    /// <summary>How loud the man on the loudspeakers is, beside what his clips were.</summary>
    public const float SpeakerShare = 0.7f;

    /// <summary>Seconds the loudspeakers go on sounding after the last word.</summary>
    public const float SpeakerTailSeconds = 0.5f;

    /// <summary>The two pitches a warped voice is heard at, beside the speaker's own; the window they are cut with; and the buzz through them: how fast, and how deep.</summary>
    public const float WarpLow = 0.76f, WarpHigh = 1.2f, WarpWindowSeconds = 0.05f, WarpHertz = 34f, WarpBuzz = 0.22f;

    /// <summary>The silo's walls: how long after a word each comes back, and how loud beside it.</summary>
    private static readonly (float Seconds, float Share)[] Walls = [(0.095f, 0.32f), (0.19f, 0.18f), (0.33f, 0.09f)];

    /// <summary>A loaded clip as it is to be heard: over a radio, over loudspeakers, or as it is.</summary>
    /// <param name="name">The clip's name (<see cref="Voices.Name"/>), which says whose voice it is.</param>
    /// <param name="clip">Its samples.</param>
    /// <param name="rate">Its samples a second.</param>
    public static short[] For(string name, short[] clip, int rate) => IsBroken(name) ? BreakingUp(Heard(name, clip, rate), rate) : Heard(name, clip, rate);

    /// <summary>Seconds of a failing signal that come through at a time, at least and at most; how long it is gone for between them; and how much of the words is left while it is.</summary>
    public const float CarriesLeast = 0.45f, CarriesMost = 1.15f, GoneLeast = 0.05f, GoneMost = 0.15f, GoneShare = 0.12f;

    private static readonly HashSet<string> Broken = [.. SilverSight.Sim.Levels.Plane.BrokenLines.Append(SilverSight.Sim.Levels.Retreat.CallOne).Select(Voices.KeyOf)];

    /// <summary>Whether a clip is one that comes through a failing signal (PLANE, and the first words of RETREAT's call): it is known by its words, whoever says them.</summary>
    private static bool IsBroken(string name)
    {
        int words = name.StartsWith("say_", StringComparison.Ordinal) ? name.IndexOf('_', 4) + 1 : 0;
        return words > 0 && Broken.Contains(name[words..]);
    }

    /// <summary>
    /// A clip whose signal comes and goes (PLANE; Gavin, 29 Dec 2026: "radio cuts in and out"): short bites out of it, with
    /// noise in them. Short enough that no word is lost whole, and the same every time. As long as it was.
    /// </summary>
    public static short[] BreakingUp(short[] clip, int rate)
    {
        float[] mix = new float[clip.Length];
        float loud = Loudness(clip);
        uint noise = 0x2C9277B5;
        float Next()
        {
            noise = noise * 1664525u + 1013904223u;
            return (noise >> 8) / 16777216f;
        }

        int at = 0;
        bool carries = true;
        while (at < clip.Length)
        {
            float seconds = carries ? CarriesLeast + (CarriesMost - CarriesLeast) * Next() : GoneLeast + (GoneMost - GoneLeast) * Next();
            int until = Math.Min(clip.Length, at + Math.Max(1, (int)(seconds * rate)));
            for (; at < until; at++)
            {
                float sample = clip[at] / 32768f;
                mix[at] = carries ? sample : sample * GoneShare + (Next() * 2f - 1f) * loud * StaticShare;
            }

            carries = !carries;
        }

        return Finished(mix, rate);
    }

    private static short[] Heard(string name, short[] clip, int rate) =>
        IsIn(name, Voices.VarrickVoice) ? OverLoudspeakers(clip, rate)
        : IsIn(name, Voices.SparrowVoice) || IsIn(name, Voices.EagleVoice) ? Warped(clip, rate)
        : IsIn(name, Voices.SparrowRadio) || IsIn(name, Voices.EagleRadio) ? OverRadio(Warped(clip, rate), rate)
        : IsIn(name, Voices.SparrowHushed) ? Hushed(clip, rate)
        : IsIn(name, Voices.Radio) || IsIn(name, Voices.RadioChief) || IsIn(name, Voices.ChiefRadio) || IsIn(name, Voices.MarshRadio) || IsIn(name, Voices.QuillRadio) || IsIn(name, Voices.WirelessVoice) ? OverRadio(clip, rate)
        : clip;

    private static bool IsIn(string name, string voice) => name.StartsWith($"say_{voice}_", StringComparison.OrdinalIgnoreCase);

    /// <summary>A clip over a radio: a burst of static as it opens, thin and driven words over a hiss, and another burst as it shuts.</summary>
    public static short[] OverRadio(short[] clip, int rate)
    {
        int before = (int)(StaticInSeconds * rate), after = (int)(StaticOutSeconds * rate);
        float words = Loudness(clip);
        float[] mix = new float[before + clip.Length + after];
        Narrowed(clip, rate, 520f, RadioDrive).CopyTo(mix, before);

        // Noise with its bottom taken off, as a set's hiss is; the same every time.
        float low = 0f, blend = Blend(700f, rate);
        uint noise = 0x1F123BB5;
        for (int i = 0; i < mix.Length; i++)
        {
            noise = noise * 1664525u + 1013904223u;
            float hiss = (noise >> 8) / 8388608f - 1f;
            low += (hiss - low) * blend;

            // Loud until the words begin, and swelling again from the last of them until it is cut off.
            float open = Math.Clamp(1f - (i - before * 0.6f) / (before * 0.8f), 0f, 1f);
            float shut = Math.Clamp((i - (before + clip.Length)) / (after * 0.25f), 0f, 1f);
            mix[i] += (hiss - low) * 1.8f * words * (HissShare + StaticShare * MathF.Max(open, shut));
        }

        return Finished(mix, rate);
    }

    /// <summary>
    /// A clip through a machine that hides whose it is (UNDERWORKS; Gavin, 29 Dec 2026: "a warped voice"): the words at
    /// two pitches at once, one well under the speaker's own and one over it, with a slow buzz through both. As long and
    /// as loud as it was, so the words can still be made out.
    /// </summary>
    public static short[] Warped(short[] clip, int rate)
    {
        float[] mix = new float[clip.Length];
        double squares = 0;
        for (int i = 0; i < clip.Length; i++)
        {
            float buzz = 1f - WarpBuzz + WarpBuzz * MathF.Sin(MathF.Tau * WarpHertz * i / rate);
            mix[i] = (Shifted(clip, i, WarpLow, rate) * 0.68f + Shifted(clip, i, WarpHigh, rate) * 0.32f) * buzz;
            squares += mix[i] * mix[i];
        }

        float gain = Loudness(clip) / MathF.Max(1e-6f, MathF.Sqrt((float)(squares / Math.Max(1, clip.Length))));
        for (int i = 0; i < mix.Length; i++)
        {
            mix[i] *= gain;
        }

        return Finished(mix, rate);
    }

    /// <summary>
    /// How a whisper is made: how many bands the words are measured in, the lowest and highest of them, how narrow each is, how quickly it
    /// follows the words, and how much of the voice itself is left under the breath.
    /// </summary>
    public const int HushBands = 16;

    /// <inheritdoc cref="HushBands"/>
    public const float HushLow = 260f, HushHigh = 4600f, HushNarrow = 5f, HushFollowSeconds = 0.012f, HushVoiced = 0.12f;

    /// <summary>
    /// A clip whispered (RESCUE, where Sparrow is heard with nothing between): the shape of the words, put on breath in place of a voice. A
    /// whisper has no pitch, so it says nothing of whose it is. As long and as loud as it was.
    /// </summary>
    public static short[] Hushed(short[] clip, int rate)
    {
        float[] breath = new float[clip.Length], mix = new float[clip.Length];
        uint noise = 0x7A3D19C5;
        for (int i = 0; i < breath.Length; i++)
        {
            noise = noise * 1664525u + 1013904223u;
            breath[i] = (noise >> 8) / 8388608f - 1f;
        }

        float follow = 1f - MathF.Exp(-1f / (HushFollowSeconds * rate)), high = MathF.Min(HushHigh, rate * 0.45f);
        for (int band = 0; band < HushBands; band++)
        {
            float hertz = HushLow * MathF.Pow(high / HushLow, band / (HushBands - 1f)), turn = MathF.Tau * hertz / rate, alpha = MathF.Sin(turn) / (2f * HushNarrow);
            float b0 = alpha / (1f + alpha), a1 = -2f * MathF.Cos(turn) / (1f + alpha), a2 = (1f - alpha) / (1f + alpha);
            float wordOne = 0f, wordTwo = 0f, breathOne = 0f, breathTwo = 0f, loud = 0f;
            for (int i = 0; i < clip.Length; i++)
            {
                // The same narrow band of the words and of the breath: the first says how loud the second is to be.
                float word = b0 * (Sample(i) - Sample(i - 2)) - a1 * wordOne - a2 * wordTwo;
                float air = b0 * (breath[i] - (i > 1 ? breath[i - 2] : 0f)) - a1 * breathOne - a2 * breathTwo;
                (wordTwo, wordOne, breathTwo, breathOne) = (wordOne, word, breathOne, air);
                loud += (MathF.Abs(word) - loud) * follow;

                // Breath has more top to it than a voice has.
                mix[i] += air * loud * MathF.Sqrt(hertz / HushLow);
            }
        }

        double squares = 0;
        foreach (float sample in mix)
        {
            squares += (double)sample * sample;
        }

        float gain = Loudness(clip) / MathF.Max(1e-6f, MathF.Sqrt((float)(squares / Math.Max(1, clip.Length))));
        for (int i = 0; i < mix.Length; i++)
        {
            mix[i] = mix[i] * gain + Sample(i) * HushVoiced;
        }

        return Finished(mix, rate);

        float Sample(int i) => i < 0 ? 0f : clip[i] / 32768f;
    }

    /// <summary>One sample of a clip at another pitch and its own pace: two short windows sliding over the words, one fading in as the other fades out.</summary>
    private static float Shifted(short[] clip, int at, float pitch, int rate)
    {
        float window = WarpWindowSeconds * rate, turn = at * (1f - pitch) / window, sum = 0f;
        for (int half = 0; half < 2; half++)
        {
            float phase = turn + half * 0.5f;
            phase -= MathF.Floor(phase);
            float from = at - phase * window;
            int whole = (int)MathF.Floor(from);
            if (whole >= 0 && whole + 1 < clip.Length)
            {
                sum += (clip[whole] + (clip[whole + 1] - clip[whole]) * (from - whole)) / 32768f * (0.5f - 0.5f * MathF.Cos(MathF.Tau * phase));
            }
        }

        return sum;
    }

    /// <summary>A clip over loudspeakers in a big hard place: a little driven, coming back off the walls, and not as loud.</summary>
    public static short[] OverLoudspeakers(short[] clip, int rate)
    {
        float[] words = Narrowed(clip, rate, 330f, SpeakerDrive);
        float[] mix = new float[clip.Length + (int)(SpeakerTailSeconds * rate)];
        for (int i = 0; i < words.Length; i++)
        {
            mix[i] = words[i] * SpeakerShare;
        }

        // Each wall takes some of the top off what it gives back.
        foreach ((float seconds, float share) in Walls)
        {
            int late = (int)(seconds * rate);
            float dull = 0f, blend = Blend(1500f, rate);
            for (int i = 0; i < words.Length && i + late < mix.Length; i++)
            {
                dull += (words[i] - dull) * blend;
                mix[i + late] += dull * share * SpeakerShare;
            }
        }

        return Finished(mix, rate);
    }

    /// <summary>The words with their low end cut and driven, brought back to the loudness they had.</summary>
    private static float[] Narrowed(short[] clip, int rate, float lowCut, float drive)
    {
        float[] words = new float[clip.Length];
        float low = 0f, blend = Blend(lowCut, rate), wanted = Loudness(clip);
        double squares = 0;
        for (int i = 0; i < clip.Length; i++)
        {
            float sample = clip[i] / 32768f;
            low += (sample - low) * blend;
            words[i] = MathF.Tanh((sample - low) * drive * 2f);
            squares += words[i] * words[i];
        }

        float gain = wanted / MathF.Max(1e-6f, MathF.Sqrt((float)(squares / Math.Max(1, clip.Length))));
        for (int i = 0; i < words.Length; i++)
        {
            words[i] *= gain;
        }

        return words;
    }

    private static float Blend(float hertz, int rate) => 1f - MathF.Exp(-MathF.Tau * hertz / rate);

    private static float Loudness(short[] clip)
    {
        double squares = 0;
        foreach (short sample in clip)
        {
            squares += (double)sample * sample;
        }

        return (float)Math.Sqrt(squares / Math.Max(1, clip.Length)) / 32768f;
    }

    /// <summary>Back to samples, with a few milliseconds' fade at each end so that neither clicks.</summary>
    private static short[] Finished(float[] mix, int rate)
    {
        short[] samples = new short[mix.Length];
        float fade = MathF.Max(1f, rate / 250f);
        for (int i = 0; i < mix.Length; i++)
        {
            float edge = MathF.Min(1f, MathF.Min(i, mix.Length - 1 - i) / fade);
            samples[i] = (short)(Math.Clamp(mix[i] * edge, -0.95f, 0.95f) * short.MaxValue);
        }

        return samples;
    }
}
