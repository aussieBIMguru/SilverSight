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
    public void EveryoneElse_IsLeftAsTheyWere()
    {
        short[] clip = Clip("say_a_");
        Assert.All((string[])["say_a_x", "say_e_x", "say_m_x", "say_k_x", "say_h_x", "say_x_x"], name => Assert.Same(clip, VoiceEffects.For(name, clip, Rate)));
    }
}
