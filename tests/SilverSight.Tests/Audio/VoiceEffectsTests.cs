using SilverSight.Engine.Audio;
using SilverSight.Game.Audio;

namespace SilverSight.Tests.Audio;

/// <summary>What clips are heard through: every radio opens and shuts with static, and Varrick comes off the silo's walls.</summary>
public sealed class VoiceEffectsTests
{
    private const int Rate = Voices.ClipRate;

    private static short[] Clip(string start)
    {
        string file = Directory.EnumerateFiles(Path.Combine(RepoPaths.Root, "assets", "voices"), start + "*.wav").Order(StringComparer.Ordinal).First();
        Assert.True(WavFile.TryRead(file, out short[] samples, out int rate, out string why), why);
        Assert.Equal(Rate, rate);
        return samples;
    }

    private static double Loud(short[] samples, int from, int to) =>
        Math.Sqrt(samples[from..to].Sum(sample => (double)sample * sample) / Math.Max(1, to - from));

    [Theory]
    [InlineData("say_radio_the_count")]
    [InlineData("say_radio_e_")]
    [InlineData("say_er_")]
    [InlineData("say_mr_")]
    public void EveryRadioVoice_OpensAndShutsWithStatic_QuieterThanItsWords(string start)
    {
        short[] clip = Clip(start), heard = VoiceEffects.For(start + "x", clip, Rate);
        int before = (int)(VoiceEffects.StaticInSeconds * Rate), after = (int)(VoiceEffects.StaticOutSeconds * Rate);
        Assert.Equal(before + clip.Length + after, heard.Length);
        double words = Loud(heard, before, before + clip.Length);
        Assert.InRange(words, Loud(clip, 0, clip.Length) * 0.9, Loud(clip, 0, clip.Length) * 1.1);
        Assert.InRange(Loud(heard, before / 8, before / 2), words * 0.2, words * 0.8);
        Assert.InRange(Loud(heard, heard.Length - after / 2, heard.Length - after / 8), words * 0.2, words * 0.8);
    }

    [Fact]
    public void Varrick_IsQuieterThanHeWas_AndHisLastWordComesBack()
    {
        short[] clip = Clip("say_v_sparrow"), heard = VoiceEffects.For("say_v_sparrow", clip, Rate);
        Assert.InRange(Loud(heard, 0, clip.Length), Loud(clip, 0, clip.Length) * 0.6, Loud(clip, 0, clip.Length) * 0.9);

        // One short knock: heard again where the first wall is, softer, and nothing in between.
        short[] knock = new short[Rate / 2];
        Array.Fill(knock, (short)9000, 0, 40);
        short[] back = VoiceEffects.OverLoudspeakers(knock, Rate);
        int wall = (int)(0.095f * Rate);
        double first = Loud(back, 0, 60), echo = Loud(back, wall, wall + 60);
        Assert.InRange(echo, first * 0.08, first * 0.6);
        Assert.True(Loud(back, wall - 200, wall - 20) < echo * 0.25);
    }

    [Fact]
    public void Sparrow_IsSomebodyElsesVoice_AsLongAndAsLoudAsItWas_AndWithStaticOnTheRadio()
    {
        // One steady note: it is heard at two others, and hardly at all where it was.
        short[] note = new short[Rate];
        for (int i = 0; i < note.Length; i++)
        {
            note[i] = (short)(9000 * Math.Sin(Math.Tau * 200 * i / Rate));
        }

        short[] heard = VoiceEffects.For("say_sp_x", note, Rate);
        double At(double hertz)
        {
            // The strongest it is anywhere near a pitch: the windows smear it a little.
            double most = 0;
            for (double h = hertz - 12; h <= hertz + 12; h += 2)
            {
                double c = 0, s = 0;
                for (int i = 0; i < heard.Length; i++)
                {
                    c += heard[i] * Math.Cos(Math.Tau * h * i / Rate);
                    s += heard[i] * Math.Sin(Math.Tau * h * i / Rate);
                }

                most = Math.Max(most, Math.Sqrt(c * c + s * s));
            }

            return most;
        }

        Assert.Equal(note.Length, heard.Length);
        Assert.InRange(Loud(heard, 0, heard.Length), Loud(note, 0, note.Length) * 0.9, Loud(note, 0, note.Length) * 1.1);
        Assert.True(At(200 * VoiceEffects.WarpLow) > At(200) * 2, $"{At(200 * VoiceEffects.WarpLow)} beside {At(200)}");
        Assert.True(At(200 * VoiceEffects.WarpHigh) > At(200));
        Assert.True(VoiceEffects.For("say_spr_x", note, Rate).Length > note.Length);
        Assert.True(Voices.IsRadio(Voices.SparrowRadio) && !Voices.IsRadio(Voices.SparrowVoice));
        Assert.Equal(Voices.SparrowVoice, Voices.OfFigure("anybody", "sparrow_masked", 0));
    }

    /// <summary>
    /// RESCUE hears Sparrow with nothing between. A whisper has no pitch: how alike the clip is to itself one turn of the voice later, which is what a
    /// pitch is, all but goes, and the words' rise and fall stays.
    /// </summary>
    [Fact]
    public void Sparrow_WithNothingBetween_IsAWhisper_WithTheSameWordsInIt()
    {
        short[] clip = Clip("say_sl_excuse_me"), heard = VoiceEffects.For("say_sl_x", clip, Rate);
        Assert.Equal(clip.Length, heard.Length);
        Assert.InRange(Loud(heard, 0, heard.Length), Loud(clip, 0, clip.Length) * 0.85, Loud(clip, 0, clip.Length) * 1.15);

        const int window = Rate / 25;
        double Voiced(short[] samples)
        {
            double sum = 0;
            int windows = 0;
            for (int from = 0; from + window * 2 < samples.Length; from += window)
            {
                if (Loud(clip, from, from + window) < Loud(clip, 0, clip.Length))
                {
                    continue;
                }

                double best = 0, power = Enumerable.Range(from, window).Sum(i => (double)samples[i] * samples[i]);
                for (int turn = Rate / 260; turn <= Rate / 70; turn++)
                {
                    double alike = 0, later = 0;
                    for (int i = from; i < from + window; i++)
                    {
                        alike += (double)samples[i] * samples[i + turn];
                        later += (double)samples[i + turn] * samples[i + turn];
                    }

                    best = Math.Max(best, alike / Math.Sqrt(Math.Max(1, power * later)));
                }

                sum += best;
                windows++;
            }

            return sum / Math.Max(1, windows);
        }

        double Shape(short[] a, short[] b)
        {
            double[] one = [.. Enumerable.Range(0, a.Length / window).Select(i => Loud(a, i * window, (i + 1) * window))], two = [.. Enumerable.Range(0, b.Length / window).Select(i => Loud(b, i * window, (i + 1) * window))];
            double middle = one.Average(), other = two.Average();
            return one.Zip(two).Sum(pair => (pair.First - middle) * (pair.Second - other)) / Math.Sqrt(one.Sum(x => (x - middle) * (x - middle)) * two.Sum(x => (x - other) * (x - other)));
        }

        Assert.True(Voiced(heard) < Voiced(clip) * 0.75, $"{Voiced(heard):0.00} beside {Voiced(clip):0.00}");
        Assert.True(Shape(clip, heard) > 0.6, $"{Shape(clip, heard):0.00}");
    }

    [Fact]
    public void EveryoneElse_IsLeftAsTheyWere()
    {
        short[] clip = Clip("say_a_");
        Assert.All((string[])["say_a_x", "say_e_x", "say_m_x", "say_k_x", "say_h_x", "say_x_x"], name => Assert.Same(clip, VoiceEffects.For(name, clip, Rate)));
    }
}
