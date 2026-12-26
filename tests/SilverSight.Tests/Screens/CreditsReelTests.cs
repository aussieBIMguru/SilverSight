using SilverSight.Engine.Audio;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Audio;
using SilverSight.Game.Screens;

namespace SilverSight.Tests.Screens;

/// <summary>The closing credits (R37): who is in them, that they can be read, and that the music lands where the picture does.</summary>
public sealed class CreditsReelTests
{
    private static readonly string[] Claude = ["CODING BY", "DEVELOPMENT BY", "GRAPHICS BY", "SOUND AND MUSIC BY", "TESTING BY", "GAMEPLAY BY", "STUNT COORDINATION BY"];

    private static List<ReelCredit> All => [.. CreditsReel.Parts.SelectMany(part => part.Credits)];

    [Fact]
    public void EverybodyGavinAskedFor_IsCredited_InHisOrder_AndTheLastSumsItUp()
    {
        List<ReelCredit> all = All;
        Assert.Equal(["DIRECTED BY", "IDEAS BY", "BRIEFING BY", "HUMAN TESTING BY"], all.Take(4).Select(credit => credit.Role));
        Assert.All(all.Take(4), credit => Assert.Equal("GAVIN NICHOLLS", credit.Name));
        Assert.Equal(Claude, all.Skip(4).Take(Claude.Length).Select(credit => credit.Role));
        Assert.All(all.Skip(4).Take(Claude.Length), credit => Assert.Equal("CLAUDE CODE", credit.Name));
        Assert.Equal(new ReelCredit("PRETTY MUCH EVERYTHING BY", "CLAUDE CODE"), all[^1]);

        // "Maybe like 30" silly ones between.
        Assert.InRange(all.Count - 4 - Claude.Length - 1, 28, 34);
        Assert.Equal(all.Count, all.Select(credit => credit.Role).Distinct().Count());
        Assert.Contains("HEAVILY INSPIRED BY 90'S NINTENDO 64 MAINSTAYS SUCH AS PERFECT DARK AND GOLDENEYE", string.Join(' ', CreditsReel.Homage));
    }

    [Fact]
    public void TheHomage_ThanksWhoeverItBelongsTo_AndSaysTheGameIsNotTheirs()
    {
        Assert.Equal(["RARE", "NINTENDO", "IAN FLEMING"], CreditsReel.Thanks.Select(credit => credit.Name));
        Assert.Contains("NOT AFFILIATED WITH OR ENDORSED BY", string.Join(' ', CreditsReel.NotAffiliated));

        // The card stays up long enough to read once its last line has landed, and fits a 4:3 picture.
        float left = CreditsReel.PartOf(ReelScene.Homage).Beats - 1f - CreditsReel.ThanksBeat - 4f;
        Assert.True(left * CreditsReel.BeatSeconds >= 4.5f, $"{left * CreditsReel.BeatSeconds} s");
        Assert.All(CreditsReel.Thanks.Select(credit => credit.Role).Concat(CreditsReel.NotAffiliated), line =>
        {
            Assert.True(line.Length <= CreditsReel.LongestRole, line);
            Assert.All(line, letter => Assert.True(PixelFont.Glyphs.ContainsKey(letter), $"no '{letter}' in the font"));
        });
    }

    [Fact]
    public void TheReel_IsOneToTwoMinutes_WithNoGaps()
    {
        Assert.InRange(CreditsReel.Seconds, 60f, 120f);
        Assert.Equal(Enum.GetValues<ReelScene>(), CreditsReel.Parts.Select(part => part.Scene));
        int bar = 0;
        foreach (ReelPart part in CreditsReel.Parts)
        {
            Assert.Equal(bar, part.Bar);
            Assert.All(part.Hits, hit => Assert.InRange(hit, 0f, part.Beats - 0.5f));
            bar += part.Bars;
        }

        Assert.Equal(ReelScene.Mark, CreditsReel.At(-1f, out _).Scene);
        Assert.Equal(ReelScene.Name, CreditsReel.At(CreditsReel.Seconds + 5f, out _).Scene);
    }

    [Fact]
    public void EveryPairedCredit_IsUpForThreeSecondsOrMore_AndFitsA4By3Picture()
    {
        foreach (ReelPart part in CreditsReel.Parts.Where(part => part.Credits.Count > 1))
        {
            Dictionary<ReelCredit, float> up = [];
            const float step = 1f / 16f;
            for (float beats = 0f; beats < part.Beats; beats += step)
            {
                for (int slot = 0; slot < 2; slot++)
                {
                    if (CreditsReel.CreditAt(part, beats, slot, out _) is ReelCredit credit)
                    {
                        up[credit] = up.GetValueOrDefault(credit) + step * CreditsReel.BeatSeconds;
                    }
                }
            }

            Assert.Equal(part.Credits.Count, up.Count);
            Assert.All(up.Values, seconds => Assert.True(seconds >= 2.99f, $"{part.Scene}: {seconds} s"));
        }

        Assert.All(All, credit =>
        {
            Assert.True(credit.Role.Length <= CreditsReel.LongestRole, credit.Role);
            Assert.True(HudCanvas.TextWidth(credit.Name.Length, 2) <= 200, credit.Name);
            Assert.All(credit.Role + credit.Name, letter => Assert.True(PixelFont.Glyphs.ContainsKey(letter), $"no '{letter}' in the font"));
        });
    }

    [Fact]
    public void TheMusic_IsAsLongAsTheReel_AndStrikesOnEveryHit_AndHoldsItsBreathBeforeTheMissiles()
    {
        short[] music = Music.RenderCredits();
        const int rate = Synth.DefaultSampleRate;
        Assert.Equal(CreditsReel.Seconds, music.Length / (float)rate, 2);

        // How loud it is for a stretch, from a time in beats.
        float Loud(float beat, float beats)
        {
            int from = Math.Max(0, (int)(beat * CreditsReel.BeatSeconds * rate)), to = Math.Min(music.Length, from + (int)(beats * CreditsReel.BeatSeconds * rate));
            double power = 0;
            for (int i = from; i < to; i++)
            {
                power += (double)music[i] * music[i];
            }

            return (float)Math.Sqrt(power / Math.Max(1, to - from));
        }

        // Something is struck on every hit: the moment after it is louder than the moment before.
        foreach (ReelPart part in CreditsReel.Parts)
        {
            foreach (float hit in part.Hits)
            {
                float at = part.StartBeat + hit;
                if (at > 0f)
                {
                    Assert.True(Loud(at, 0.16f) > 1.1f * Loud(at - 0.16f, 0.15f), $"{part.Scene} at beat {hit}: {Loud(at - 0.16f, 0.15f):0} then {Loud(at, 0.16f):0}");
                }
            }
        }

        // The breath, and the drop after it.
        float drop = CreditsReel.PartOf(ReelScene.Missiles).StartBeat;
        Assert.True(Loud(drop - 0.5f, 0.45f) * 4f < Loud(drop, 4f), $"{Loud(drop - 0.5f, 0.45f):0} against {Loud(drop, 4f):0}");

        // It builds: the colour half is louder than any of the black and white, and the end is quiet.
        float Of(ReelScene scene) => Loud(CreditsReel.PartOf(scene).StartBeat, CreditsReel.PartOf(scene).Beats);
        Assert.True(Of(ReelScene.Missiles) > Of(ReelScene.Duel));
        Assert.True(Of(ReelScene.Sparrows) < Of(ReelScene.Duel));
        Assert.True(Of(ReelScene.Volcano) > 1.5f * Of(ReelScene.Homage));
        Assert.True(Loud(CreditsReel.Seconds / CreditsReel.BeatSeconds - 0.5f, 0.5f) < 200f);
        Assert.InRange(Loud(0f, CreditsReel.Seconds / CreditsReel.BeatSeconds), Music.CreditsLevel * 0.9f, Music.CreditsLevel * 1.1f);
    }
}
