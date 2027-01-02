using System.Text;
using SilverSight.Engine.Audio;
using SilverSight.Game.Audio;
using Xunit.Abstractions;

namespace SilverSight.Tests.Audio;

/// <summary>Every mission's theme rendered once, calm and tense, for all the tests that measure them.</summary>
public sealed class ScoreFixture
{
    /// <summary>Each theme with its two takes.</summary>
    public IReadOnlyList<(Music.ScoreTheme Theme, Music.ScoreTake Calm, Music.ScoreTake Tense)> Takes { get; } = Music.PerformScore();
}

/// <summary>
/// The score, measured and not heard: nobody has listened to these themes, and the tests cannot say whether
/// they are good. What they can say is what Gavin found wrong (25 Dec 2026: the music "becomes very quiet in
/// later levels"; "driving beat and riffs" wanted everywhere but the missions played by stealth): that every
/// theme is as loud as PLATFORM's, has a drum on most of its beats, has a riff of its own, and loops exactly.
/// </summary>
public sealed class ScoreTests(ScoreFixture score, ITestOutputHelper output) : IClassFixture<ScoreFixture>
{
    /// <summary>How far from the level it is made to a loop's loudness may be, as a share of it.</summary>
    private const double LevelMargin = 0.06;

    /// <summary>How many of the score's themes are the first act's: they are listed first.</summary>
    private const int ActOne = 17;

    /// <summary>The least share of beats with a drum on them: a loud mission calm, any mission tense, a stealth mission calm.</summary>
    private const float CalmDrumShare = 0.5f, TenseDrumShare = 0.75f, StealthDrumShare = 0.25f;

    private static double Level(short[] samples) => Math.Sqrt(samples.Sum(sample => (double)sample * sample) / samples.Length);

    private static int Peak(short[] samples) => samples.Max(sample => Math.Abs((int)sample));

    /// <summary>
    /// How a loop's power is shared between four bands: under 150 Hz (the kick and the bass's weight), to 600
    /// (the body), to 2500 (the guitar's bite and the tune), and over that (cymbals, and fizz). Split with
    /// gentle filters, so the shares are for comparing one loop with another and nothing finer.
    /// </summary>
    private static double[] Bands(short[] samples)
    {
        double[] cuts = [150, 600, 2500], state = new double[6], power = new double[4];
        double[] blend = [.. cuts.Select(cut => 1 - Math.Exp(-Math.Tau * cut / Synth.DefaultSampleRate))];
        foreach (short sample in samples)
        {
            double below = 0;
            for (int band = 0; band < 3; band++)
            {
                state[band * 2] += blend[band] * (sample - state[band * 2]);
                state[band * 2 + 1] += blend[band] * (state[band * 2] - state[band * 2 + 1]);
                double passed = state[band * 2 + 1] - below;
                power[band] += passed * passed;
                below = state[band * 2 + 1];
            }

            power[3] += (sample - below) * (sample - below);
        }

        double all = power.Sum();
        return [.. power.Select(part => part / all)];
    }

    [Fact]
    public void TheTable_OfEveryThemesLoudnessAndDrums()
    {
        StringBuilder table = new();
        table.AppendLine("| Theme | Beats a minute | Seconds | RMS | dB | Peak | Beats with a drum | Kit | Bass | Guitar | Lead | Under 150 Hz | To 600 | To 2500 | Over |");
        table.AppendLine("|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|");
        foreach ((Music.ScoreTheme theme, Music.ScoreTake calm, Music.ScoreTake tense) in score.Takes)
        {
            foreach ((string which, Music.ScoreTake take) in ((string, Music.ScoreTake)[])[("calm", calm), ("tense", tense)])
            {
                double level = Level(take.Loop);
                double[] bands = Bands(take.Loop);
                table.AppendLine(
                    $"| {theme.Level} {which} | {theme.Tempo:0} | {take.Loop.Length / (float)Synth.DefaultSampleRate:0.0} | {level:0} | {20 * Math.Log10(level / 32768):0.0} | {Peak(take.Loop)} "
                    + $"| {take.DrumBeatShare * theme.Beats:0}/{theme.Beats} | {take.Drums:0.00} | {take.Bass:0.00} | {take.Guitar:0.00} | {take.Lead:0.00} "
                    + $"| {bands[0]:0.00} | {bands[1]:0.00} | {bands[2]:0.00} | {bands[3]:0.00} |");
            }
        }

        output.WriteLine(table.ToString());

        // Kept beside the build so the table in the round's notes can be made again; and, asked for, the loops themselves to listen to.
        string folder = Path.Combine(AppContext.BaseDirectory, "score");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, "score.md"), table.ToString());
        if (Environment.GetEnvironmentVariable("SILVERSIGHT_SCORE_WAVS") is { Length: > 0 } wavs)
        {
            foreach ((Music.ScoreTheme theme, Music.ScoreTake calm, Music.ScoreTake tense) in score.Takes)
            {
                Synth.SaveWav(Path.Combine(wavs, theme.Calm + ".wav"), calm.Loop);
                Synth.SaveWav(Path.Combine(wavs, theme.Tense + ".wav"), tense.Loop);
            }
        }
    }

    [Fact]
    public void EveryMission_HasATheme_AndTheScoreListsThemInTheCampaignsOrder()
    {
        string[] campaign = ["platform", "train", "barracks", "vienna", "safehouse", "embassy", "archive", "shipyard", "jungle", "prison", "workshop", "summit", "tower", "freighter", "caves", "lair", "countdown", "siege", "streets", "raid", "chambers", "subway", "trial", "quarry", "mansion", "underworks", Music.SparrowDuelName, "airport", "plane", "retreat", "escape", "fortress", "surface", "haven", Music.HavenLastName, Music.HavenClimbName, "rescue", "carrier", "factory", "command", Music.YinName, Music.YangName];
        Assert.Equal(campaign, score.Takes.Select(take => take.Theme.Level));
        foreach ((Music.ScoreTheme theme, _, _) in score.Takes)
        {
            Assert.Equal((theme.Calm, theme.Tense), Music.ThemeOf(theme.Level));
        }

        // The stealth missions, as the round settled them, and the two made biggest.
        Assert.Equal(["train", "embassy", "archive", "prison", "tower", "caves", "chambers", "mansion", Music.HavenLastName, "rescue", "carrier", "factory", "command", Music.YinName, Music.YangName], score.Takes.Where(take => take.Theme.StealthCalm).Select(take => take.Theme.Level));
        Assert.Equal(["lair", "countdown", Music.HavenClimbName], score.Takes.Where(take => take.Theme.Finale).Select(take => take.Theme.Level));
    }

    [Fact]
    public void EveryLoop_IsExactlyItsBeats_CalmAndTenseTheSame_SoOneFadesIntoTheOther_AndNeverClips()
    {
        foreach ((Music.ScoreTheme theme, Music.ScoreTake calm, Music.ScoreTake tense) in score.Takes)
        {
            Assert.Equal(theme.Samples(Synth.DefaultSampleRate), calm.Loop.Length);
            Assert.Equal(calm.Loop.Length, tense.Loop.Length);
            Assert.True(Peak(calm.Loop) <= 30500 && Peak(tense.Loop) <= 30500, $"{theme.Level} clips.");
            Assert.NotEqual(calm.Loop, tense.Loop);
        }

        // Rendered side by side at start-up, and the same every time whichever finishes first: one theme
        // made again on its own is sample for sample what the whole score's rendering gave.
        (Music.ScoreTheme workshop, Music.ScoreTake _, Music.ScoreTake hunted) = score.Takes.Single(take => take.Theme.Level == "workshop");
        Assert.Equal(hunted.Loop, workshop.Perform(true, Synth.DefaultSampleRate).Loop);
        Assert.Equal(hunted.Loop, Music.RenderWorkshopTense());
    }

    [Fact]
    public void NoMissionIsQuieterThanPlatform_ButTheStealthOnesWhileCalm_AndTheLastTwoAreTheLoudest()
    {
        (Music.ScoreTheme _, Music.ScoreTake platformCalm, Music.ScoreTake platformTense) = score.Takes[0];
        double calmYard = Level(platformCalm.Loop), tenseYard = Level(platformTense.Loop);

        // The levels the others are made to are PLATFORM's own, measured.
        Assert.InRange(Music.ScoreCalmLevel, calmYard * (1 - LevelMargin), calmYard * (1 + LevelMargin));
        Assert.InRange(Music.ScoreTenseLevel, tenseYard * (1 - LevelMargin), tenseYard * (1 + LevelMargin));

        foreach ((Music.ScoreTheme theme, Music.ScoreTake calm, Music.ScoreTake tense) in score.Takes)
        {
            double calmLevel = Level(calm.Loop), tenseLevel = Level(tense.Loop), boost = theme.Finale ? Music.ScoreFinaleBoost : 1f;
            Assert.InRange(tenseLevel, tenseYard * boost * (1 - LevelMargin), tenseYard * boost * (1 + LevelMargin));
            Assert.True(tenseLevel >= calmLevel, $"{theme.Level}: tense {tenseLevel:0} is quieter than calm {calmLevel:0}.");

            // And each is at the level the score's list says it is made to.
            Assert.InRange(calmLevel, theme.LevelOf(false) * (1 - LevelMargin), theme.LevelOf(false) * (1 + LevelMargin));
            Assert.InRange(tenseLevel, theme.LevelOf(true) * (1 - LevelMargin), theme.LevelOf(true) * (1 + LevelMargin));
            if (theme.StealthCalm)
            {
                // Under the others, and plainly there: no quieter than TRAIN's was, which Gavin found fine.
                Assert.InRange(calmLevel, Music.ScoreStealthLevel * (1 - LevelMargin), Music.ScoreStealthLevel * (1 + LevelMargin));
                Assert.True(calmLevel < calmYard);
            }
            else
            {
                Assert.InRange(calmLevel, calmYard * boost * (1 - LevelMargin), calmYard * boost * (1 + LevelMargin));
            }
        }
    }

    [Fact]
    public void NoLoopGoesQuietPartWay_EveryTwoSecondsOfItIsHeard()
    {
        // A theme that is loud on average and silent for eight bars is the fault Gavin heard. Every stretch
        // of two seconds is at least a third as loud as the loop as a whole.
        int window = Synth.DefaultSampleRate * 2;
        foreach ((Music.ScoreTheme theme, Music.ScoreTake calm, Music.ScoreTake tense) in score.Takes)
        {
            foreach (Music.ScoreTake take in (Music.ScoreTake[])[calm, tense])
            {
                double whole = Level(take.Loop);
                for (int from = 0; from + window <= take.Loop.Length; from += window / 2)
                {
                    double part = Level(take.Loop[from..(from + window)]);
                    Assert.True(part > whole / 3, $"{theme.Level}: quiet at {from / (float)Synth.DefaultSampleRate:0} s ({part:0} of {whole:0}).");
                }
            }
        }
    }

    [Fact]
    public void EveryLoopHasADrivingBeat_AndAStealthMissionsCalmLoopStillHasAPulse()
    {
        foreach ((Music.ScoreTheme theme, Music.ScoreTake calm, Music.ScoreTake tense) in score.Takes)
        {
            float calmBar = theme.StealthCalm ? StealthDrumShare : CalmDrumShare;
            Assert.True(calm.DrumBeatShare >= calmBar, $"{theme.Level} calm: a drum on {calm.DrumBeatShare:P0} of its beats, {calmBar:P0} wanted.");
            Assert.True(tense.DrumBeatShare >= TenseDrumShare, $"{theme.Level} tense: a drum on {tense.DrumBeatShare:P0} of its beats, {TenseDrumShare:P0} wanted.");
        }
    }

    [Fact]
    public void FromEmbassyOn_EveryTenseLoopIsABand_KitBassGuitarAndLeadAllInTheMix()
    {
        // The themes played by the band say how much of their mix each part is. Under fire none is left out.
        foreach ((Music.ScoreTheme theme, _, Music.ScoreTake tense) in score.Takes.Skip(5))
        {
            Assert.True(tense.Drums > 0.15f, $"{theme.Level}: the kit is {tense.Drums:0.00} of the mix.");
            Assert.True(tense.Bass > 0.15f, $"{theme.Level}: the bass is {tense.Bass:0.00} of the mix.");
            Assert.True(tense.Guitar > 0.15f, $"{theme.Level}: the guitar is {tense.Guitar:0.00} of the mix.");
            Assert.True(tense.Lead > 0.08f, $"{theme.Level}: the lead is {tense.Lead:0.00} of the mix.");
        }
    }

    [Fact]
    public void NoTwoThemes_HaveTheSameRiff_InAnyKey_NorTheSamePaceAndLength()
    {
        // A riff moved to another key is the same riff: compare each as steps from its own first note.
        static string Shape(IReadOnlyList<int> riff) => string.Join(',', riff.Select(note => note - riff[0]));
        Music.ScoreTheme[] themes = [.. score.Takes.Select(take => take.Theme)];
        Assert.All(themes, theme => Assert.True(theme.Riff.Count >= 6 && theme.Riff.Distinct().Count() >= 3, $"{theme.Level}'s riff is too short to be one."));
        Assert.Equal(themes.Length, themes.Select(theme => Shape(theme.Riff)).Distinct().Count());
        Assert.Equal(themes.Length, themes.Select(theme => (theme.Tempo, theme.Beats)).Distinct().Count());

        // Many riffs chug on their root between the notes that make them. Those notes alone are each theme's own too.
        static string Moves(IReadOnlyList<int> riff) => string.Join(',', riff.Select(note => note - riff[0]).Where(step => step != 0));
        Assert.Equal(themes.Length, themes.Select(theme => Moves(theme.Riff)).Distinct().Count());
    }

    [Fact]
    public void TheRightRiff_TurnsUpInEveryTheme_InItsOwnKey()
    {
        // The motif as steps from note to note: up a minor third, up a major third, down a tone, and down two minor thirds.
        int[] motif = [.. Music.Motif.Skip(1).Select((note, i) => note.Note - Music.Motif[i].Note)];
        Assert.Equal([3, 4, -2, -3, -3], motif);
        foreach ((Music.ScoreTheme theme, _, _) in score.Takes)
        {
            Assert.True(Music.Carries(theme.Melody, theme.Whose), $"{theme.Level}'s tune has not {theme.Whose}'s riff in it.");
        }

        // Every theme of the first act is Sparrow's, and has nothing of Eaglet's in it.
        Assert.All(score.Takes.Take(ActOne), take => Assert.Equal(Music.RiffOwner.Sparrow, take.Theme.Whose));
        Assert.All(score.Takes.Take(ActOne), take => Assert.False(Music.Carries(take.Theme.Melody, Music.RiffOwner.Eaglet), take.Theme.Level));

        // SIEGE's is Eaglet's, in ARCHIVE's key, and Sparrow's motif is not in it.
        Music.ScoreTheme siege = score.Takes.Single(take => take.Theme.Level == "siege").Theme;
        Assert.Equal(Music.RiffOwner.Eaglet, siege.Whose);
        Assert.False(Music.Carries(siege.Melody, Music.RiffOwner.Sparrow));
        Assert.Equal(Music.ArchiveRiff[0], Music.SiegeRiff[0] % 12 - 7);

        // STREETS' is his too, in another key and at another pace, with a hook of its own over it (Gavin: tracks were sounding alike).
        Music.ScoreTheme streets = score.Takes.Single(take => take.Theme.Level == "streets").Theme;
        Assert.Equal(Music.RiffOwner.Eaglet, streets.Whose);
        Assert.False(Music.Carries(streets.Melody, Music.RiffOwner.Sparrow));
        Assert.NotEqual(siege.Melody[0] % 12, streets.Melody[0] % 12);
        Assert.False(Music.HasRiff(streets.Riff, Music.EagletMotif));

        // RAID's again: a third key, much the slowest of the three, and a drum on every beat even while it is calm.
        (Music.ScoreTheme raid, Music.ScoreTake raidCalm, _) = score.Takes.Single(take => take.Theme.Level == "raid");
        Assert.Equal(Music.RiffOwner.Eaglet, raid.Whose);
        Assert.False(Music.Carries(raid.Melody, Music.RiffOwner.Sparrow));
        Assert.Equal(3, ((int[])[siege.Melody[0] % 12, streets.Melody[0] % 12, raid.Melody[0] % 12]).Distinct().Count());
        Assert.False(Music.HasRiff(raid.Riff, Music.EagletMotif));
        Assert.True(raid.Tempo < siege.Tempo - 30f && raid.Tempo < streets.Tempo - 30f);
        Assert.Equal(1f, raidCalm.DrumBeatShare);

        // CHAMBERS' is his in a fourth key, slower than any of them, and its fight opens on the riff's first note.
        (Music.ScoreTheme chambers, _, _) = score.Takes.Single(take => take.Theme.Level == "chambers");
        Assert.Equal(Music.RiffOwner.Eaglet, chambers.Whose);
        Assert.False(Music.Carries(chambers.Melody, Music.RiffOwner.Sparrow));
        Assert.Equal(4, ((int[])[siege.Melody[0] % 12, streets.Melody[0] % 12, raid.Melody[0] % 12, chambers.Melody[0] % 12]).Distinct().Count());
        Assert.False(Music.HasRiff(chambers.Riff, Music.EagletMotif));
        Assert.True(chambers.Tempo < raid.Tempo - 20f);

        // SUBWAY's is his in a fifth key, quicker than the two before it, with a drum on every beat even while it is calm.
        (Music.ScoreTheme subway, Music.ScoreTake subwayCalm, _) = score.Takes.Single(take => take.Theme.Level == "subway");
        Assert.Equal(Music.RiffOwner.Eaglet, subway.Whose);
        Assert.False(Music.Carries(subway.Melody, Music.RiffOwner.Sparrow));
        Assert.DoesNotContain(subway.Melody[0] % 12, (int[])[siege.Melody[0] % 12, streets.Melody[0] % 12, raid.Melody[0] % 12, chambers.Melody[0] % 12]);
        Assert.False(Music.HasRiff(subway.Riff, Music.EagletMotif));
        Assert.True(subway.Tempo > raid.Tempo && subway.Tempo < siege.Tempo);
        Assert.Equal(1f, subwayCalm.DrumBeatShare);

        // TRIAL's is his in a sixth key, at a pace of its own between CHAMBERS' and RAID's, with a clock and a drum on every beat.
        (Music.ScoreTheme trial, Music.ScoreTake trialCalm, _) = score.Takes.Single(take => take.Theme.Level == "trial");
        Assert.Equal(Music.RiffOwner.Eaglet, trial.Whose);
        Assert.False(Music.Carries(trial.Melody, Music.RiffOwner.Sparrow));
        Assert.DoesNotContain(trial.Melody[0] % 12, (int[])[siege.Melody[0] % 12, streets.Melody[0] % 12, raid.Melody[0] % 12, chambers.Melody[0] % 12, subway.Melody[0] % 12]);
        Assert.False(Music.HasRiff(trial.Riff, Music.EagletMotif));
        Assert.True(trial.Tempo > chambers.Tempo && trial.Tempo < raid.Tempo);
        Assert.Equal(1f, trialCalm.DrumBeatShare);

        // QUARRY's is his in a seventh key, slower than TRIAL's.
        (Music.ScoreTheme quarry, _, _) = score.Takes.Single(take => take.Theme.Level == "quarry");
        Assert.Equal(Music.RiffOwner.Eaglet, quarry.Whose);
        Assert.False(Music.Carries(quarry.Melody, Music.RiffOwner.Sparrow));
        Assert.DoesNotContain(quarry.Melody[0] % 12, (int[])[siege.Melody[0] % 12, streets.Melody[0] % 12, raid.Melody[0] % 12, chambers.Melody[0] % 12, subway.Melody[0] % 12, trial.Melody[0] % 12]);
        Assert.False(Music.HasRiff(quarry.Riff, Music.EagletMotif));
        Assert.True(quarry.Tempo > chambers.Tempo && quarry.Tempo < trial.Tempo);

        // MANSION's is his in an eighth key, and the slowest of them.
        (Music.ScoreTheme mansion, _, _) = score.Takes.Single(take => take.Theme.Level == "mansion");
        Assert.Equal(Music.RiffOwner.Eaglet, mansion.Whose);
        Assert.False(Music.Carries(mansion.Melody, Music.RiffOwner.Sparrow));
        Assert.DoesNotContain(mansion.Melody[0] % 12, (int[])[siege.Melody[0] % 12, streets.Melody[0] % 12, raid.Melody[0] % 12, chambers.Melody[0] % 12, subway.Melody[0] % 12, trial.Melody[0] % 12, quarry.Melody[0] % 12]);
        Assert.False(Music.HasRiff(mansion.Riff, Music.EagletMotif));
        Assert.True(mansion.Tempo < chambers.Tempo);

        // UNDERWORKS has both riffs, in a ninth key; and the fight at its end has both, and is the quickest of the act's.
        (Music.ScoreTheme caves, _, _) = score.Takes.Single(take => take.Theme.Level == "underworks");
        (Music.ScoreTheme duel, _, _) = score.Takes.Single(take => take.Theme.Level == Music.SparrowDuelName);
        Assert.Equal((Music.RiffOwner.Both, Music.RiffOwner.Both), (caves.Whose, duel.Whose));
        Assert.DoesNotContain(caves.Melody[0] % 12, (int[])[siege.Melody[0] % 12, streets.Melody[0] % 12, raid.Melody[0] % 12, chambers.Melody[0] % 12, subway.Melody[0] % 12, trial.Melody[0] % 12, quarry.Melody[0] % 12, mansion.Melody[0] % 12]);
        Assert.All(score.Takes.Skip(ActOne).Where(take => take.Theme != duel), take => Assert.True(take.Theme.Tempo < duel.Tempo, take.Theme.Level));
        Assert.Equal((Music.SparrowDuelCalm, Music.SparrowDuelTense), Music.DuelThemeOf("underworks"));
        Assert.Null(Music.DuelThemeOf("lair"));

        // AIRPORT's is his in a tenth key, and between SUBWAY's pace and SIEGE's or RAID's and never the same as any.
        (Music.ScoreTheme airport, _, _) = score.Takes.Single(take => take.Theme.Level == "airport");
        Assert.Equal(Music.RiffOwner.Eaglet, airport.Whose);
        Assert.False(Music.Carries(airport.Melody, Music.RiffOwner.Sparrow));
        Assert.DoesNotContain(airport.Melody[0] % 12, score.Takes.Skip(ActOne).Where(take => take.Theme != airport).Select(take => take.Theme.Melody[0] % 12));
        Assert.DoesNotContain(airport.Tempo, score.Takes.Skip(ActOne).Where(take => take.Theme != airport).Select(take => take.Theme.Tempo));
        Assert.False(Music.HasRiff(airport.Riff, Music.EagletMotif));

        // PLANE's is his in an eleventh, quicker than AIRPORT's, with a drum on every beat even while it is calm (Gavin: "upbeat, action like
        // theme throughout, doubled notes to drive it"); and what comes in when you are taken is nothing like it: slow, and under it.
        (Music.ScoreTheme plane, Music.ScoreTake planeCalm, _) = score.Takes.Single(take => take.Theme.Level == "plane");
        Assert.Equal(Music.RiffOwner.Eaglet, plane.Whose);
        Assert.False(Music.Carries(plane.Melody, Music.RiffOwner.Sparrow));
        Assert.DoesNotContain(plane.Melody[0] % 12, score.Takes.Skip(ActOne).Where(take => take.Theme != plane).Select(take => take.Theme.Melody[0] % 12));
        Assert.DoesNotContain(plane.Tempo, score.Takes.Skip(ActOne).Where(take => take.Theme != plane).Select(take => take.Theme.Tempo));
        Assert.False(Music.HasRiff(plane.Riff, Music.EagletMotif));
        Assert.True(plane.Tempo > airport.Tempo);
        Assert.Equal(1f, planeCalm.DrumBeatShare);
        Assert.True(Music.PlaneTakenTempo < plane.Tempo / 2f);
        Assert.InRange(Level(Music.RenderPlaneTaken()), Music.ScoreStealthLevel * (1 - LevelMargin), Music.ScoreStealthLevel * (1 + LevelMargin));

        // RETREAT's is Sparrow's again, and nobody else's: ACT2_STORY says no trace of Eaglet's. A key and a pace of its own, like the rest.
        (Music.ScoreTheme retreat, _, _) = score.Takes.Single(take => take.Theme.Level == "retreat");
        Assert.Equal(Music.RiffOwner.Sparrow, retreat.Whose);
        Assert.False(Music.HasRiff(retreat.Melody, Music.EagletMotif));
        Assert.DoesNotContain(retreat.Tempo, score.Takes.Where(take => take.Theme != retreat).Select(take => take.Theme.Tempo));
        Assert.False(Music.HasRiff(retreat.Riff, Music.Motif));

        // ESCAPE's is both of theirs, at a pace no other theme has, and its hook is neither's riff.
        (Music.ScoreTheme escape, Music.ScoreTake escapeCalm, _) = score.Takes.Single(take => take.Theme.Level == "escape");
        Assert.Equal(Music.RiffOwner.Both, escape.Whose);
        Assert.DoesNotContain(escape.Tempo, score.Takes.Where(take => take.Theme != escape).Select(take => take.Theme.Tempo));
        Assert.False(Music.HasRiff(escape.Riff, Music.Motif) || Music.HasRiff(escape.Riff, Music.EagletMotif));
        Assert.Equal(1f, escapeCalm.DrumBeatShare);

        // RESCUE's is ESCAPE's from the other side: both riffs again, in another key and at another pace, with a hook that goes down where that one goes up.
        (Music.ScoreTheme rescue, _, _) = score.Takes.Single(take => take.Theme.Level == "rescue");
        Assert.Equal(Music.RiffOwner.Both, rescue.Whose);
        Assert.DoesNotContain(rescue.Tempo, score.Takes.Where(take => take.Theme != rescue).Select(take => take.Theme.Tempo));
        Assert.NotEqual(escape.Melody[0] % 12, rescue.Melody[0] % 12);
        Assert.False(Music.HasRiff(rescue.Riff, Music.Motif) || Music.HasRiff(rescue.Riff, Music.EagletMotif));
        Assert.True(escape.Riff[3] > escape.Riff[0] && rescue.Riff[3] < rescue.Riff[0]);

        // CARRIER's is Sparrow's alone, at its own pace, and its hook is no other theme's.
        (Music.ScoreTheme carrier, _, _) = score.Takes.Single(take => take.Theme.Level == "carrier");
        Assert.True(Music.Carries(carrier.Melody, Music.RiffOwner.Sparrow));
        Assert.DoesNotContain(carrier.Tempo, score.Takes.Where(take => take.Theme != carrier).Select(take => take.Theme.Tempo));
        Assert.DoesNotContain(score.Takes, take => take.Theme != carrier && take.Theme.Riff.SequenceEqual(carrier.Riff));

        // FACTORY's is Sparrow's too, in another key and at another pace than any of Sparrow's others, and its hook is neither riff nor CARRIER's.
        (Music.ScoreTheme factory, _, _) = score.Takes.Single(take => take.Theme.Level == "factory");
        Assert.True(Music.Carries(factory.Melody, Music.RiffOwner.Sparrow));
        Assert.DoesNotContain(factory.Tempo, score.Takes.Where(take => take.Theme != factory).Select(take => take.Theme.Tempo));
        Assert.DoesNotContain(factory.Melody[0] % 12, score.Takes.Skip(ActOne).Where(take => take.Theme != factory && take.Theme.Whose == Music.RiffOwner.Sparrow).Select(take => take.Theme.Melody[0] % 12));
        Assert.False(Music.HasRiff(factory.Riff, Music.Motif));
        Assert.NotEqual(carrier.Riff.Select(note => note - carrier.Riff[0]), factory.Riff.Select(note => note - factory.Riff[0]));

        // COMMAND's is Eaglet's, at a pace nothing else has, and its hook says everything twice: the second time lower, by everybody.
        (Music.ScoreTheme command, _, _) = score.Takes.Single(take => take.Theme.Level == "command");
        Assert.Equal(Music.RiffOwner.Eaglet, command.Whose);
        Assert.DoesNotContain(command.Tempo, score.Takes.Where(take => take.Theme != command).Select(take => take.Theme.Tempo));
        Assert.False(Music.HasRiff(command.Riff, Music.EagletMotif));
        bool Answers(IReadOnlyList<int> hook) => hook.Count % 2 == 0 && hook.Take(hook.Count / 2).Select(note => note - 12).SequenceEqual(hook.Skip(hook.Count / 2));
        Assert.Equal(["command"], score.Takes.Where(take => Answers(take.Theme.Riff)).Select(take => take.Theme.Level));

        // The twins' are both Sparrow's, each in a key and at a pace of its own; Yang's hook begins as Yin's does and goes lower and far slower.
        (Music.ScoreTheme yin, _, _) = score.Takes.Single(take => take.Theme.Level == Music.YinName);
        (Music.ScoreTheme yang, _, _) = score.Takes.Single(take => take.Theme.Level == Music.YangName);
        foreach (Music.ScoreTheme theme in (Music.ScoreTheme[])[yin, yang])
        {
            Assert.Equal(Music.RiffOwner.Sparrow, theme.Whose);
            Assert.DoesNotContain(theme.Tempo, score.Takes.Where(take => take.Theme != theme).Select(take => take.Theme.Tempo));
            Assert.False(Music.HasRiff(theme.Riff, Music.Motif));
        }

        Assert.NotEqual(yin.Melody[0] % 12, yang.Melody[0] % 12);
        Assert.Equal(yin.Riff.Take(3).Select(note => note - yin.Riff[0]), yang.Riff.Take(3).Select(note => note - yang.Riff[0]));
        Assert.True(yang.Tempo < yin.Tempo - 40f && yang.Riff.Max() < yin.Riff.Min());

        // FORTRESS's is Eaglet's, in a key and at a pace no other theme of the act has, with a drum on every beat of it.
        (Music.ScoreTheme fortress, Music.ScoreTake fortressCalm, _) = score.Takes.Single(take => take.Theme.Level == "fortress");
        Assert.Equal(Music.RiffOwner.Eaglet, fortress.Whose);
        Assert.False(Music.Carries(fortress.Melody, Music.RiffOwner.Sparrow));
        Assert.DoesNotContain(fortress.Melody[0] % 12, score.Takes.Skip(ActOne).Where(take => take.Theme != fortress && take.Theme.Whose == Music.RiffOwner.Eaglet).Select(take => take.Theme.Melody[0] % 12));
        Assert.DoesNotContain(fortress.Tempo, score.Takes.Where(take => take.Theme != fortress).Select(take => take.Theme.Tempo));
        Assert.False(Music.HasRiff(fortress.Riff, Music.EagletMotif));
        Assert.Equal(1f, fortressCalm.DrumBeatShare);

        // SURFACE's is Eaglet's, at a pace no other theme has, and its hook isn't the riff.
        (Music.ScoreTheme surface, Music.ScoreTake surfaceCalm, _) = score.Takes.Single(take => take.Theme.Level == "surface");
        Assert.Equal(Music.RiffOwner.Eaglet, surface.Whose);
        Assert.False(Music.Carries(surface.Melody, Music.RiffOwner.Sparrow));
        Assert.DoesNotContain(surface.Tempo, score.Takes.Where(take => take.Theme != surface).Select(take => take.Theme.Tempo));
        Assert.False(Music.HasRiff(surface.Riff, Music.EagletMotif));
        Assert.Equal(1f, surfaceCalm.DrumBeatShare);

        // HAVEN's three: Eaglet's alone on the way down, and both from Sparrow's shot on, each at a pace nothing else has. Down there and
        // on the climb it never lets up, seen or not; at gunpoint there is hardly a drum in it.
        (Music.ScoreTheme haven, Music.ScoreTake havenCalm, _) = score.Takes.Single(take => take.Theme.Level == "haven");
        (Music.ScoreTheme last, Music.ScoreTake lastCalm, _) = score.Takes.Single(take => take.Theme.Level == Music.HavenLastName);
        (Music.ScoreTheme climb, _, _) = score.Takes.Single(take => take.Theme.Level == Music.HavenClimbName);
        Assert.Equal((Music.RiffOwner.Eaglet, Music.RiffOwner.Both, Music.RiffOwner.Both), (haven.Whose, last.Whose, climb.Whose));
        Assert.False(Music.Carries(haven.Melody, Music.RiffOwner.Sparrow));
        foreach (Music.ScoreTheme theme in (Music.ScoreTheme[])[haven, last, climb])
        {
            Assert.DoesNotContain(theme.Tempo, score.Takes.Where(take => take.Theme != theme).Select(take => take.Theme.Tempo));
            Assert.False(Music.HasRiff(theme.Riff, Music.Motif) || Music.HasRiff(theme.Riff, Music.EagletMotif));
        }

        Assert.Equal(1f, havenCalm.DrumBeatShare);
        Assert.True(lastCalm.DrumBeatShare < havenCalm.DrumBeatShare);
        Assert.All((short[][])[Music.RenderRetreatTaken(), Music.RenderRetreatWireless()], loop => Assert.InRange(Level(loop), Music.ScoreStealthLevel * (1 - LevelMargin), Music.ScoreStealthLevel * (1 + LevelMargin)));
    }

    [Fact]
    public void NoLoopSitsOffCentre_OrThumpsBelowWhatCanBeHeard()
    {
        // A voice that is not centred on zero (a narrow pulse, a lopsided clip) thumps as its notes start and
        // stop, and eats the room the music needs. Found by measuring FREIGHTER's reeds: more than half of that
        // loop's power was under 150 Hz and none of it was music. What is left under 20 Hz is a small share of any
        // loop the band plays. (The five themes written before it are not held to this: PLATFORM's own tense loop
        // has 7% of its power down there, and it is the one Gavin likes, so it is left exactly as it was.)
        double blend = 1 - Math.Exp(-Math.Tau * 20 / Synth.DefaultSampleRate);
        foreach ((Music.ScoreTheme theme, Music.ScoreTake calm, Music.ScoreTake tense) in score.Takes.Skip(5))
        {
            foreach ((string which, short[] loop) in ((string, short[])[])[("calm", calm.Loop), ("tense", tense.Loop)])
            {
                // Twice round, so the filter has settled before anything is counted.
                double first = 0, second = 0, under = 0, all = 0;
                for (int i = 0; i < loop.Length * 2; i++)
                {
                    short sample = loop[i % loop.Length];
                    first += blend * (sample - first);
                    second += blend * (first - second);
                    if (i >= loop.Length)
                    {
                        under += second * second;
                        all += (double)sample * sample;
                    }
                }

                output.WriteLine($"{theme.Level} {which}: {under / all:P1} under 20 Hz, mean {loop.Average(sample => (double)sample):0}");
                Assert.True(under / all < 0.015, $"{theme.Level} {which}: {under / all:P1} of its power is under 20 Hz.");
                Assert.InRange(loop.Average(sample => (double)sample), -150, 150);
            }
        }
    }

    [Fact]
    public void Mastering_BringsAnyMixToTheLevelAskedFor_AndNeverPastTheTop()
    {
        // A quiet mix and one a hundred times louder come out the same loudness.
        float[] quiet = new float[Synth.DefaultSampleRate], loud = new float[Synth.DefaultSampleRate];
        for (int i = 0; i < quiet.Length; i++)
        {
            quiet[i] = 0.01f * MathF.Sin(i * 0.05f) * (i % 4000 < 2000 ? 1f : 0.3f);
            loud[i] = quiet[i] * 100f;
        }

        foreach (float level in (float[])[Music.ScoreStealthLevel, Music.ScoreCalmLevel, Music.ScoreTenseLevel * Music.ScoreFinaleBoost])
        {
            short[] one = Music.Master(quiet, level), other = Music.Master(loud, level);
            Assert.InRange(Level(one), level * 0.98, level * 1.02);
            Assert.InRange(Level(other), level * 0.98, level * 1.02);
            Assert.True(Peak(one) <= 30000);
        }

        // Silence stays silence.
        Assert.All(Music.Master(new float[100], Music.ScoreCalmLevel), sample => Assert.Equal(0, sample));
    }

    [Fact]
    public void TheBandsAmplifier_GrowlsMoreTheHarderItIsDriven_NeverClips_AndRunsOnAcrossTheLoopsSeam()
    {
        const int rate = Synth.DefaultSampleRate;
        float[] Chord()
        {
            // A string left ringing over the end of a loop, so its tail is at the start.
            float[] strings = new float[rate / 2];
            uint seed = 9;
            Music.AddString(strings, rate, 40, 0.3f, 0.45f, 0.5f, 1.4f, ref seed);
            Music.AddString(strings, rate, 47, 0.3f, 0.45f, 0.45f, 1.4f, ref seed);
            return strings;
        }

        float[] soft = Chord(), hard = Chord();
        Music.Overdrive(soft, 1.5f, rate, Music.GuitarTightHertz);
        Music.Overdrive(hard, Music.RhythmDriveTense, rate, Music.GuitarTightHertz);
        Assert.All(hard, sample => Assert.InRange(sample, -1f, 1f));
        static double Loud(float[] samples) => Math.Sqrt(samples.Sum(sample => (double)sample * sample) / samples.Length);
        Assert.True(Loud(hard) > Loud(soft) * 1.5, $"{Loud(soft)} then {Loud(hard)}");

        // The note is sounding across the seam, and the speaker's filters were run in over the end of the loop:
        // the step from the last sample to the first is no bigger than the steps beside it.
        float seam = MathF.Abs(hard[0] - hard[^1]), beside = 0f;
        for (int i = 1; i < 200; i++)
        {
            beside = MathF.Max(beside, MathF.Max(MathF.Abs(hard[i] - hard[i - 1]), MathF.Abs(hard[^i] - hard[^(i + 1)])));
        }

        Assert.True(seam <= beside * 1.5f, $"{seam} at the seam, {beside} beside it");
    }

    [Fact]
    public void ALoopRepeatsWithoutAClick_ItsLastSampleLeadsIntoItsFirst()
    {
        // Across the seam the wave moves no further than it does anywhere else in the loop.
        foreach ((Music.ScoreTheme theme, Music.ScoreTake calm, Music.ScoreTake tense) in score.Takes.Skip(5))
        {
            foreach (short[] loop in (short[][])[calm.Loop, tense.Loop])
            {
                int seam = Math.Abs(loop[0] - loop[^1]), largest = 0;
                for (int i = 1; i < loop.Length; i++)
                {
                    largest = Math.Max(largest, Math.Abs(loop[i] - loop[i - 1]));
                }

                Assert.True(seam <= largest, $"{theme.Level}: a step of {seam} at the seam, {largest} the largest elsewhere.");
            }
        }
    }
}
