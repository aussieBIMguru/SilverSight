using System.Numerics;
using SilverSight.Engine.Audio;
using SilverSight.Game.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using Xunit.Abstractions;

namespace SilverSight.Tests.Levels;

/// <summary>
/// What Corvane says on the ride is heard (R36; Gavin: "Corvane's voice lines didn't play, and couldn't
/// be heard when you were on the monorail"). The clips were there and were asked for by the right name;
/// by the routes any sound takes they arrived at a fraction of a quiet clip's level, under the ride's
/// own rumble at full. A line of the story is now always heard, and the ride stands back for it.
/// </summary>
public sealed class LairRideSoundTests(ITestOutputHelper output)
{
    private static float Loudness(short[] samples)
    {
        double squares = 0;
        foreach (short sample in samples)
        {
            squares += (sample / 32768.0) * (sample / 32768.0);
        }

        return (float)Math.Sqrt(squares / Math.Max(1, samples.Length));
    }

    [Fact]
    public void EveryLineOfTheRideAndTheDuel_HasItsClip_InCorvanesVoice()
    {
        string? folder = Voices.FindFolder();
        Assert.NotNull(folder);
        Level level = LairTests.Build();
        MissionDef mission = level.Def.Mission!;
        int figure = LairRun.Figure(level, mission.Ride!.Speaker!);
        string voice = Voices.OfSpeaker(level, [], People.SpeakerOf(figure));
        Assert.Equal(Voices.CorvaneVoice, voice);
        string[] lines = [.. mission.Ride.Lines.Select(line => line.Text), mission.Ride.ShotLine, mission.Duel!.BeginLine, mission.Duel.BeatenLine, mission.Duel.SparedLine];
        Assert.All(lines, line => Assert.True(File.Exists(Path.Combine(folder, Voices.Name(voice, line) + ".wav")), $"No clip for: {line}"));
        Assert.Contains(Voices.AllLines(), line => line.Voice == voice && line.Text == Lair.Offer[0].Text);
    }

    [Fact]
    public void WhatHeSaysOnTheRide_IsRaisedAndHeardClearly_WhereverYouStandInTheCar_AndTheRideStandsBackForIt()
    {
        Level level = LairTests.Build();
        GameSim sim = LairTests.Quiet(level, "agent", new Vector3(236f, Lair.FloorY, 9f));
        LairRun run = new(sim);
        run.Walk((239f, 9f), (244.8f, 9f));
        run.Wait(8f, () => sim.Ride == RideStage.Riding);
        run.Wait(Lair.Offer[0].At + 0.5f, () => sim.Guards.Spoken.Exists(line => line.Story));
        SpokenLine said = sim.Guards.Spoken.Single(line => line.Story);
        Assert.Equal(Lair.Offer[0].Text, said.Text);
        Assert.Equal(Voices.CorvaneVoice, Voices.OfSpeaker(level, sim.Guards.All, said.Guard));

        // The middle of the car, each end of it, and against the far window from him.
        int car = level.RoomIndex(Lair.RideCar);
        float quietest = 1f, wasQuietest = 1f, wasLoudest = 0f;
        foreach ((float x, float z) in new[] { (244.8f, 9f), (241.2f, 9f), (248.4f, 9f), (244.8f, 7.6f), (241.2f, 7.6f), (244.8f, 10.4f) })
        {
            Vector3 ear = new(x, 1.6f, z);
            SoundPlacement heard = SoundDirector.PlaceSpoken(level, sim.State, said, ear, car, sim.Player.Yaw);
            Assert.False(heard.Muffled);
            quietest = MathF.Min(quietest, heard.Volume);

            // As any sound goes, which is how it was played until R36.
            float was = SoundDirector.Place(level, sim.State, said.Position, SoundDirector.TalkMetres, ear, car, sim.Player.Yaw).Volume;
            (wasQuietest, wasLoudest) = (MathF.Min(wasQuietest, was), MathF.Max(wasLoudest, was));
        }

        // The ride's rumble against his words, each as loud as it is rendered times what it is played at.
        float ride = Loudness(LoopSynth.Render(Sounds.LairLoops.Single(loop => loop.Name == Sounds.Ride)));
        float rideFull = ride * SoundDirector.RideVolume, rideDucked = rideFull * SoundDirector.DuckFor(1f);
        float speech = Voices.TalkLevel * quietest, speechWas = Voices.TalkLevel * wasLoudest;
        output.WriteLine($"His words arrived at {wasQuietest:0.00} to {wasLoudest:0.00} of their level by the routes of any sound; now at {quietest:0.00} or more. "
            + $"The ride's loop is {ride:0.000} rendered: at full {rideFull:0.000} against his words' {speechWas:0.000} at best (was), {rideFull / speechWas:0.0} times as loud; "
            + $"now {rideDucked:0.000} against {speech:0.000}, {rideDucked / speech:0.00} of them.");
        Assert.True(wasLoudest < 0.5f, "By the plain routes he was already loud: this test no longer shows the fault.");
        Assert.True(quietest >= SoundDirector.StoryLeastVolume);

        // While a line is spoken the ride is at most this fraction of the speech's level; after it, back to full.
        Assert.True(rideDucked <= RideMostOfSpeech * speech, $"The ride is {rideDucked / speech:0.00} of his words while he speaks; {RideMostOfSpeech} is the most allowed.");
        Assert.Equal(1f, SoundDirector.DuckFor(0f));
        Assert.True(SoundDirector.SpeechSeconds(said.Text.Length) is > 4f and < 9f);
    }

    [Fact]
    public void EachOfHisClips_IsLouderThanTheRideAndTheMusicTogether_OnceTheyHaveStoodBack()
    {
        // The clips themselves this time, off the disk, against everything else that is playing on the
        // ride: its rumble, and the theme, calm or (straight from a fight at the red door) tense.
        string folder = Voices.FindFolder()!;
        float ride = Loudness(LoopSynth.Render(Sounds.LairLoops.Single(loop => loop.Name == Sounds.Ride))) * SoundDirector.RideVolume;
        float calm = Music.ScoreCalmLevel / 32768f * SoundDirector.LevelVolume, tense = Music.ScoreTenseLevel / 32768f * SoundDirector.TenseVolume;

        // Half a second into a line, by the director's own easing, sixty frames a second.
        float duck = 1f;
        for (int frame = 0; frame < 30; frame++)
        {
            duck = SoundDirector.DuckAfter(duck, 5f, 1f / 60f);
        }

        float music = SoundDirector.MusicDuckFor(duck);
        Assert.Equal(1f, SoundDirector.MusicDuckFor(1f), 4);
        Assert.Equal(SoundDirector.SpeechMusicDuckTo, SoundDirector.MusicDuckFor(SoundDirector.SpeechDuckTo), 4);
        float Together(float rideAt, float musicAt) => MathF.Sqrt(rideAt * rideAt + musicAt * musicAt);
        float before = Together(ride, tense), withCalm = Together(ride * duck, calm * music), withTense = Together(ride * duck, tense * music);
        foreach (string text in Lair.Offer.Select(line => line.Text).Append(Lair.OfferShot))
        {
            float clip = Loudness(ReadWav(Path.Combine(folder, Voices.Name(Voices.CorvaneVoice, text) + ".wav"))) * SoundDirector.StoryLeastVolume;
            output.WriteLine($"{clip:0.000} for his words; ride {ride:0.000}, music {calm:0.000} calm, {tense:0.000} tense: {before:0.000} together at full, {withCalm:0.000} or {withTense:0.000} stood back. '{text}'");
            Assert.True(clip < before, "At full they would not drown him: this test no longer shows the fault.");
            Assert.True(clip > withCalm * 1.9f, $"His words are {clip / withCalm:0.0} times the ride and the calm theme.");
            Assert.True(clip > withTense * 1.4f, $"His words are {clip / withTense:0.0} times the ride and the tense theme.");
        }
    }

    /// <summary>The samples of a 16-bit mono clip.</summary>
    private static short[] ReadWav(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        for (int at = 12; at + 8 <= bytes.Length;)
        {
            int length = BitConverter.ToInt32(bytes, at + 4);
            if (bytes.AsSpan(at, 4).SequenceEqual("data"u8))
            {
                return System.Runtime.InteropServices.MemoryMarshal.Cast<byte, short>(bytes.AsSpan(at + 8, Math.Min(length, bytes.Length - at - 8))).ToArray();
            }

            at += 8 + length + (length & 1);
        }

        throw new InvalidDataException(path);
    }

    /// <summary>The most the ride's rumble may be, beside a line of speech being spoken over it.</summary>
    private const float RideMostOfSpeech = 1f / 3f;
}
