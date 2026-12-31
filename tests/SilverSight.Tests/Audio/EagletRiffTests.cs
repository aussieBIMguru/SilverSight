using SilverSight.Engine.Audio;
using SilverSight.Game.Audio;

namespace SilverSight.Tests.Audio;

/// <summary>
/// Eaglet's three candidate riffs, measured and not heard: that each fits Sparrow's, that they differ in
/// shape, and that what is written out to listen to is loud enough and ends where it should.
/// </summary>
public sealed class EagletRiffTests
{
    /// <summary>Two notes a semitone apart, in any octave, may touch in passing for this many beats and no longer.</summary>
    private const float ClashBeats = 0.25f;

    private static IReadOnlyList<(int Note, float At, float For)> Sparrows => Music.Motif;

    [Fact]
    public void EachCandidate_IsTwoBarsOfFour_InOrder_WithNoNoteOverAnother()
    {
        Assert.InRange(Music.EagletPick, 0, Music.EagletCandidates.Count - 1);
        Assert.Same(Music.EagletCandidates[Music.EagletPick].Notes, Music.EagletMotif);
        foreach (Music.EagletCandidate riff in Music.EagletCandidates)
        {
            float free = 0f;
            foreach ((int note, float at, float held) in riff.Notes)
            {
                Assert.True(at >= free && held > 0f, $"{riff.Name}: {note} at {at}");
                free = at + held;
            }

            Assert.Equal(Music.RiffBeats, free);
        }
    }

    [Fact]
    public void EachCandidate_CanBePlayedOnTopOfSparrows_WithNothingGrating()
    {
        foreach (Music.EagletCandidate riff in Music.EagletCandidates)
        {
            foreach ((int note, float at, float held) in riff.Notes)
            {
                foreach ((int other, float otherAt, float otherFor) in Sparrows)
                {
                    float together = MathF.Min(at + held, otherAt + otherFor) - MathF.Max(at, otherAt);
                    int apart = Math.Abs(note - other) % 12;
                    Assert.False(apart is 1 or 11 && together > ClashBeats, $"{riff.Name}: {note} grates on {other} for {together} beats from {MathF.Max(at, otherAt)}.");
                }
            }
        }
    }

    [Fact]
    public void TheCandidates_DifferInRhythmAndShape_FromEachOtherAndFromSparrows()
    {
        IReadOnlyList<(int Note, float At, float For)>[] all = [Sparrows, .. Music.EagletCandidates.Select(riff => riff.Notes)];
        Assert.Equal(all.Length, all.Select(riff => string.Join(',', riff.Select(note => note.At))).Distinct().Count());

        // Its outline: up, down or level from each note to the next.
        Assert.Equal(all.Length, all.Select(riff => string.Join(',', riff.Skip(1).Select((note, i) => Math.Sign(note.Note - riff[i].Note)))).Distinct().Count());
        Assert.All(all.Skip(1), riff => Assert.True(riff.Count > Sparrows.Count, "Busier than Sparrow's: he is the restless one."));
    }

    [Fact]
    public void TheOneInUse_KnocksLikeHammer_AndJumpsAboutLessThanLeap()
    {
        // Gavin: "the drive of hammer and the general notes of leap, if a bit too all over the shop".
        static IReadOnlyList<(int Note, float At, float For)> Named(string name) => Music.EagletCandidates.Single(riff => riff.Name == name).Notes;
        static int Repeats(IReadOnlyList<(int Note, float At, float For)> riff) => riff.Skip(1).Where((note, i) => note.Note == riff[i].Note).Count();
        static double Step(IReadOnlyList<(int Note, float At, float For)> riff) => riff.Skip(1).Select((note, i) => Math.Abs(note.Note - riff[i].Note)).Average();
        Assert.True(Repeats(Music.EagletMotif) >= Repeats(Named("hammer")));
        Assert.True(Step(Music.EagletMotif) < Step(Named("leap")));
        Assert.True(Music.EagletMotif.Select(note => note.Note).Distinct().Intersect(Named("leap").Select(note => note.Note)).Count() >= 6);
    }

    [Fact]
    public void ATuneCarriesTheRiffItIsSaidTo_InAnyKey_AndBothMeansBoth()
    {
        int[] eaglets = [.. Music.EagletMotif.Select(note => note.Note + 5)], sparrows = [.. Sparrows.Select(note => note.Note - 3)];
        Assert.True(Music.Carries([40, .. eaglets, 41], Music.RiffOwner.Eaglet));
        Assert.False(Music.Carries(eaglets, Music.RiffOwner.Sparrow));
        Assert.False(Music.Carries(sparrows, Music.RiffOwner.Eaglet));
        Assert.False(Music.Carries(eaglets, Music.RiffOwner.Both));
        Assert.False(Music.Carries(sparrows, Music.RiffOwner.Both));
        Assert.True(Music.Carries([.. eaglets, .. sparrows], Music.RiffOwner.Both));

        // Unfinished, it is not his yet.
        Assert.False(Music.Carries(eaglets[..^2], Music.RiffOwner.Eaglet));
    }

    [Fact]
    public void EachPieceToListenTo_IsItsLength_AsLoudAsTheScore_AndADifferentPiece()
    {
        static double Level(short[] samples) => Math.Sqrt(samples.Sum(sample => (double)sample * sample) / samples.Length);
        int whole = (int)MathF.Round(Music.EagletBeats * 60f / Music.EagletTempo * Synth.DefaultSampleRate);
        List<short[]> pieces = [];
        foreach (Music.EagletCandidate riff in Music.EagletCandidates)
        {
            short[] alone = Music.RenderEagletAlone(riff);
            Assert.InRange(alone.Length, whole / 2 - 1, whole / 2 + 1);
            Assert.InRange(Level(alone), Music.ScoreCalmLevel * 0.94, Music.ScoreCalmLevel * 1.06);
            pieces.Add(alone);
            foreach (Music.ScoreTake take in (Music.ScoreTake[])[Music.RenderEagletBand(riff), Music.RenderEagletWithSparrow(riff)])
            {
                Assert.Equal(whole, take.Loop.Length);
                Assert.InRange(Level(take.Loop), Music.ScoreTenseLevel * 0.94, Music.ScoreTenseLevel * 1.06);
                Assert.True(take.DrumBeatShare >= 0.75f && take.Guitar > 0.15f && take.Bass > 0.15f, riff.Name);
                pieces.Add(take.Loop);
            }
        }

        Assert.Equal(pieces.Count, pieces.Select(piece => Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Runtime.InteropServices.MemoryMarshal.AsBytes<short>(piece)))).Distinct().Count());
    }
}
