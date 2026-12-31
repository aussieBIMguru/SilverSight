using SilverSight.Engine.Audio;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Audio;
using SilverSight.Game.Screens;

namespace SilverSight.Tests.Screens;

/// <summary>The closing credits (R37): who is in them, that they can be read, and that the music lands where the picture does.</summary>
public sealed class CreditsReelTests
{
    private static readonly string[] Claude = ["CODING BY", "DEVELOPMENT BY", "GRAPHICS BY", "SOUND AND MUSIC BY", "TESTING BY", "GAMEPLAY BY", "STUNT COORDINATION BY"];

    private static readonly CreditsReel One = CreditsReel.ActOne;

    private static List<ReelCredit> All => [.. One.Parts.SelectMany(part => part.Credits)];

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
        Assert.EndsWith("PEOPLE AND EVENTS ARE FICTITIOUS", string.Join(' ', CreditsReel.NotAffiliated));

        // The card stays up long enough to read once its last line has landed, and fits a 4:3 picture.
        foreach ((CreditsReel reel, ReelScene scene) in ((CreditsReel, ReelScene)[])[(One, ReelScene.Homage), (CreditsReel.ActTwo, ReelScene.Dawn)])
        {
            float left = reel.PartOf(scene).Beats - 1f - reel.ThanksBeat - 4f;
            Assert.True(left * reel.BeatSeconds >= 4.5f, $"{scene}: {left * reel.BeatSeconds} s");
        }

        Assert.All(CreditsReel.Thanks.Select(credit => credit.Role).Concat(CreditsReel.NotAffiliated), line =>
        {
            Assert.True(line.Length <= CreditsReel.LongestRole, line);
            Assert.All(line, letter => Assert.True(PixelFont.Glyphs.ContainsKey(letter), $"no '{letter}' in the font"));
        });
    }

    [Fact]
    public void TheReel_IsOneToTwoMinutes_WithNoGaps()
    {
        // Every scene there is belongs to one act's reel, in order.
        Assert.Equal(Enum.GetValues<ReelScene>(), One.Parts.Concat(CreditsReel.ActTwo.Parts).Select(part => part.Scene));
        Assert.InRange(One.Seconds, 60f, 120f);

        // Gavin, 31 Dec 2026, of Act Two's: "About 2 minutes".
        Assert.InRange(CreditsReel.ActTwo.Seconds, 115f, 125f);
        foreach (CreditsReel reel in (CreditsReel[])[One, CreditsReel.ActTwo])
        {
            int bar = 0;
            foreach (ReelPart part in reel.Parts)
            {
                Assert.Equal(bar, part.Bar);
                Assert.Same(part, reel.PartOf(part.Scene));
                Assert.All(part.Hits, hit => Assert.InRange(hit, 0f, part.Beats - 0.5f));
                bar += part.Bars;
            }

            Assert.Same(reel.Parts[0], reel.At(-1f, out _));
            Assert.Same(reel.Parts[^1], reel.At(reel.Seconds + 5f, out _));
        }
    }

    /// <summary>
    /// Gavin, 31 Dec 2026: "same credits, but maybe for the sillier ones customize them ... stunt coordinator and onwards can change. The pretty
    /// much everything by claude can change to LITERALLY EVERYTHING maybe".
    /// </summary>
    [Fact]
    public void ActTwos_HasTheSameTenFirst_ThenItsOwn_AndLiterallyEverythingLast()
    {
        List<ReelCredit> two = [.. CreditsReel.ActTwo.Parts.SelectMany(part => part.Credits)];
        Assert.Equal(All.TakeWhile(credit => credit.Role != "STUNT COORDINATION BY"), two.Take(10));
        Assert.Equal(new ReelCredit("LITERALLY EVERYTHING BY", "CLAUDE CODE"), two[^1]);
        Assert.InRange(two.Count - 11, 28, 40);
        Assert.Equal(two.Count, two.Select(credit => credit.Role).Distinct().Count());
        Assert.Equal("THE REGISTRY WILL RETURN IN ACT 3", CreditsReel.ActTwo.LastLine);

        // No joke is told twice.
        Assert.Empty(two.Skip(10).Select(credit => credit.Role).Intersect(All.Select(credit => credit.Role)));
    }

    /// <summary>Half of the first six were a name with nothing over it: black on black by day, and white on white by night.</summary>
    [Theory]
    [InlineData(false, 0)]
    [InlineData(false, 1)]
    [InlineData(true, 0)]
    [InlineData(true, 1)]
    public void OverTheTwoBirds_EveryCreditShowsOnWhatItLiesOn(bool night, int slot)
    {
        Microsoft.Xna.Framework.Color ground = ReelPainter.BirdsGround(night, slot), ink = ReelPainter.BirdsInk(night, slot);
        Assert.True(Math.Abs(ground.R - ink.R) > 150 && Math.Abs(ground.G - ink.G) > 150, $"{ink} on {ground}");
    }

    /// <summary>"viral clouds behind that fill the screen" (Gavin): they went off the top, and the end of the scene was empty.</summary>
    [Theory]
    [InlineData(320)]
    [InlineData(426)]
    public void TheClouds_FillThePicture_AndStay(int width)
    {
        const int height = 240, cell = 10;
        foreach (float filled in (float[])[0.88f, 1f])
        {
            List<(Microsoft.Xna.Framework.Vector2 At, float Size)> clouds =
            [
                .. Enumerable.Range(0, ReelPainter.FarClouds).Select(i => ReelPainter.FarCloud(i, filled, width, height)),
                .. Enumerable.Range(0, ReelPainter.NearClouds).Select(i => ReelPainter.NearCloud(i, filled, width, height)),
            ];
            int cells = 0, covered = 0;
            for (int x = cell / 2; x < width; x += cell)
            {
                for (int y = cell / 2; y < height; y += cell)
                {
                    cells++;
                    covered += clouds.Any(cloud => Microsoft.Xna.Framework.Vector2.Distance(cloud.At, new(x, y)) < cloud.Size * 0.8f) ? 1 : 0;
                }
            }

            Assert.True(covered > cells * 0.95f, $"{covered} of {cells} covered at {filled}.");
        }
    }

    [Fact]
    public void EveryPairedCredit_IsUpForThreeSecondsOrMore_AndFitsA4By3Picture()
    {
        foreach (ReelPart part in One.Parts.Concat(CreditsReel.ActTwo.Parts).Where(part => part.Credits.Count > 1))
        {
            Dictionary<ReelCredit, float> up = [];
            const float step = 1f / 16f;
            for (float beats = 0f; beats < part.Beats; beats += step)
            {
                for (int slot = 0; slot < 2; slot++)
                {
                    if (CreditsReel.CreditAt(part, beats, slot, out _) is ReelCredit credit)
                    {
                        up[credit] = up.GetValueOrDefault(credit) + step * part.BeatSeconds;
                    }
                }
            }

            Assert.Equal(part.Credits.Count, up.Count);
            Assert.All(up.Values, seconds => Assert.True(seconds >= 2.99f, $"{part.Scene}: {seconds} s"));
        }

        Assert.All(All.Concat(CreditsReel.ActTwo.Parts.SelectMany(part => part.Credits)), credit =>
        {
            Assert.True(credit.Role.Length <= CreditsReel.LongestRole, credit.Role);
            Assert.True(HudCanvas.TextWidth(credit.Name.Length, 2) <= 200, credit.Name);
            Assert.All(credit.Role + credit.Name, letter => Assert.True(PixelFont.Glyphs.ContainsKey(letter), $"no '{letter}' in the font"));
        });
    }

    [Fact]
    public void TheMusic_IsAsLongAsTheReel_AndStrikesOnEveryHit_AndHoldsItsBreathBeforeTheMissiles()
    {
        Func<float, float, float> Loud = StruckOnEveryHit(1);

        // The breath, and the drop after it.
        float drop = One.PartOf(ReelScene.Missiles).StartBeat;
        Assert.True(Loud(drop - 0.5f, 0.45f) * 4f < Loud(drop, 4f), $"{Loud(drop - 0.5f, 0.45f):0} against {Loud(drop, 4f):0}");

        // It builds: the colour half is louder than any of the black and white, and the end is quiet.
        float Of(ReelScene scene) => Loud(One.PartOf(scene).StartBeat, One.PartOf(scene).Beats);
        Assert.True(Of(ReelScene.Missiles) > Of(ReelScene.Duel));
        Assert.True(Of(ReelScene.Sparrows) < Of(ReelScene.Duel));
        Assert.True(Of(ReelScene.Volcano) > 1.5f * Of(ReelScene.Homage));
        Assert.True(Loud(One.Seconds / One.BeatSeconds - 0.5f, 0.5f) < 200f);
        Assert.InRange(Loud(0f, One.Seconds / One.BeatSeconds), Music.CreditsLevel * 0.9f, Music.CreditsLevel * 1.1f);
    }

    [Fact]
    public void ActTwosMusic_StrikesOnEveryHit_AndHoldsItsBreathBeforeTheBlast_WhichIsTheLoudestThingInIt()
    {
        CreditsReel two = CreditsReel.ActTwo;
        Func<float, float, float> Loud = StruckOnEveryHit(2);
        ReelPart blast = two.PartOf(ReelScene.Blast);
        float drop = blast.StartBeat + blast.Hits[1];
        Assert.True(Loud(drop - 0.5f, 0.45f) * 4f < Loud(drop, 4f), $"{Loud(drop - 0.5f, 0.45f):0} against {Loud(drop, 4f):0}");

        float Of(ReelScene scene) => Loud(two.PartOf(scene).StartBeat, two.PartOf(scene).Beats);
        Assert.True(Of(ReelScene.Chairs) < Of(ReelScene.Holiday));
        Assert.All(two.Parts.Where(part => part.Scene != ReelScene.Blast), part => Assert.True(Loud(drop, blast.Beats - blast.Hits[1]) > Of(part.Scene), $"{part.Scene}: {Of(part.Scene):0}"));
        Assert.True(Loud(two.Seconds / two.BeatSeconds - 0.5f, 0.5f) < 200f);
        Assert.InRange(Loud(0f, two.Seconds / two.BeatSeconds), Music.CreditsLevel * 0.9f, Music.CreditsLevel * 1.1f);
    }

    /// <summary>Renders an act's music, and sees that it is as long as its reel and strikes wherever the picture does. Gives back how loud it is for a stretch, in beats.</summary>
    private static Func<float, float, float> StruckOnEveryHit(int act)
    {
        CreditsReel reel = CreditsReel.Of(act);
        short[] music = Music.RenderCreditsOf(act);
        const int rate = Synth.DefaultSampleRate;
        Assert.Equal(reel.Seconds, music.Length / (float)rate, 2);

        float Loud(float beat, float beats)
        {
            int from = Math.Max(0, (int)(beat * reel.BeatSeconds * rate)), to = Math.Min(music.Length, from + (int)(beats * reel.BeatSeconds * rate));
            double power = 0;
            for (int i = from; i < to; i++)
            {
                power += (double)music[i] * music[i];
            }

            return (float)Math.Sqrt(power / Math.Max(1, to - from));
        }

        // Something is struck on every hit: the moment after it is louder than the moment before.
        List<string> missed = [];
        foreach (ReelPart part in reel.Parts)
        {
            foreach (float hit in part.Hits)
            {
                float at = part.StartBeat + hit;
                if (at > 0f && Loud(at, 0.16f) <= 1.1f * Loud(at - 0.16f, 0.15f))
                {
                    missed.Add($"{part.Scene} at beat {hit}: {Loud(at - 0.16f, 0.15f):0} then {Loud(at, 0.16f):0}");
                }
            }
        }

        Assert.True(missed.Count == 0, string.Join("; ", missed));
        return Loud;
    }
}
