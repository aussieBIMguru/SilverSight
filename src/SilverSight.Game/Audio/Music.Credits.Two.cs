using SilverSight.Engine.Audio;
using SilverSight.Game.Screens;

namespace SilverSight.Game.Audio;

// Act Two's closing credits' piece (R59; Gavin, 30 Dec 2026: "new, both riffs"). It is laid out from its own reel (CreditsReel.ActTwo) as
// Act One's is from its. Both riffs are two bars over D minor and A, so either can answer the other or be played on top of it:
//
//   Frost      glass: single high notes of Eaglet's riff, far apart; a heartbeat; the crack, and a climb
//   Two birds  Sparrow's on horns; Eaglet's on a driven guitar; then each takes half of the other's
//   Cards      Eaglet's low and clipped, with brushes, and a snap for every card
//   Chairs     the long table's four notes, and one player fewer in every bar
//   Holiday    Sparrow's in the major on a flute, for two bars; then the drums come over the headland
//   Prison     Eaglet's on cellos, hardly moving; the window; and both riffs, running
//   Clouds     a machine that climbs a tone with each pair, with voices in it
//   Blast      a runway of side drums, a beat of nothing, and then everybody with both riffs at once
//   Together   one stroke; and both riffs again, on a piano and a celesta, very small
//   Dawn       Sparrow's slowly, Eaglet's answering it, and home to D major
//   Return     the last chord
//
// Written by measurement. Claude has not heard a note of it.
public static partial class Music
{
    /// <summary>Act Two's closing credits' piece: played once.</summary>
    public const string CreditsTwo = "music_credits_two";

    /// <summary>Beats of silence before the blast.</summary>
    public const float BlastBreathBeats = 1f;

    /// <summary>The name of an act's closing credits' piece.</summary>
    public static string CreditsOf(int act) => act == 2 ? CreditsTwo : Credits;

    /// <summary>Renders an act's closing credits' piece.</summary>
    public static short[] RenderCreditsOf(int act, int sampleRate = Synth.DefaultSampleRate) => act == 2 ? RenderCreditsTwo(sampleRate) : RenderCredits(sampleRate);

    /// <summary>Renders Act Two's closing credits' piece: exactly as long as its reel.</summary>
    public static short[] RenderCreditsTwo(int sampleRate = Synth.DefaultSampleRate)
    {
        CreditsReel reel = CreditsReel.ActTwo;
        Orchestra play = new(reel.BeatSeconds);
        PlayFrost(play, reel.PartOf(ReelScene.Frost));
        PlayTwoBirds(play, reel.PartOf(ReelScene.TwoBirds));
        PlayCards(play, reel.PartOf(ReelScene.Cards));
        PlayChairs(play, reel.PartOf(ReelScene.Chairs));
        PlayHoliday(play, reel.PartOf(ReelScene.Holiday));
        PlayPrison(play, reel.PartOf(ReelScene.Prison));
        PlayClouds(play, reel.PartOf(ReelScene.Clouds));
        PlayBlast(play, reel.PartOf(ReelScene.Blast));
        PlayTogether(play, reel.PartOf(ReelScene.Together));
        PlayDawn(play, reel.PartOf(ReelScene.Dawn));
        PlayReturn(play, reel.PartOf(ReelScene.Return));
        short[] rendered = Synth.Render(new SfxPreset(CreditsTwo, play.Voices) { Volume = 0.15f, TailSeconds = 1.2f, TailAmount = 0.3f }, sampleRate);
        return MasterPiece(ToLoop(rendered, reel.Seconds, sampleRate), CreditsLevel);
    }

    /// <summary>Eaglet's riff on the guitar, two bars of it, or as much of it as lies between two beats.</summary>
    private static void Surge(Orchestra play, float start, int raise, float loud, bool octave = false, float from = 0f, float until = RiffBeats)
    {
        foreach ((int note, float at, float held) in EagletMotif)
        {
            if (at >= from && at < until)
            {
                play.Guitar(note + raise, start + at, held, loud);
                if (octave)
                {
                    play.Guitar(note + raise + 12, start + at, held, loud * 0.6f);
                }
            }
        }
    }

    /// <summary>Two bars of the band under either riff: D minor and A, or as far up from there as it is told.</summary>
    /// <param name="play">The players.</param>
    /// <param name="start">The beat it starts on.</param>
    /// <param name="raise">Semitones up.</param>
    /// <param name="push">How hard it is played, 0 to 1.</param>
    /// <param name="sixteenths">Whether the strings run at twice the pace.</param>
    private static void Drive(Orchestra play, float start, int raise, float push, bool sixteenths)
    {
        for (int bar = 0; bar < 2; bar++)
        {
            float at = start + bar * CreditsReel.BeatsPerBar;
            int root = (bar == 0 ? 38 : 33) + raise;
            Ostinato(play, at, (root, bar == 0), 0.16f + 0.12f * push, sixteenths);
            foreach (float beat in (float[])[0f, 0.75f, 1.5f, 2f, 2.75f, 3.5f])
            {
                play.Low(root, at + beat, 0.45f, 0.4f + 0.25f * push);
            }

            for (int step = 0; step < 8; step++)
            {
                play.SideDrum(at + step * 0.5f, (step % 4 == 2 ? 0.5f : 0.14f) * (0.5f + 0.5f * push));
            }

            play.Timpani(at, root, 0.6f * push + 0.1f);
            play.Timpani(at + 2.5f, root, 0.4f * push + 0.1f);
        }
    }

    private static void PlayFrost(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat, crack = part.Hits[0];
        play.Hold([38, 45], start, 15f, 0.2f);
        play.Hold([86, 93], start, crack - 0.5f, 0.05f);

        // Six of the riff's notes, two octaves up and a beat and a quarter apart: not a tune yet.
        int[] glass = [74, 86, 84, 81, 79, 81];
        for (int i = 0; i < glass.Length; i++)
        {
            play.Chime(glass[i], start + 0.5f + i * 1.25f, 3f, 0.5f);
        }

        for (float at = 0f; at < 14f; at += 2f)
        {
            play.Timpani(start + at, 38, 0.35f + at * 0.03f);
            play.Timpani(start + at + 0.4f, 38, 0.2f + at * 0.03f);
        }

        play.Shot(start + crack, 0.9f);
        play.Bell(62, start + crack, 0.4f);
        play.Swell(start + 10f, 6f, 0.5f);
        play.Roll(start + 12f, 4f, 0.08f, 0.45f);
        int[] climb = [50, 52, 53, 55, 57, 58, 60, 61];
        for (int i = 0; i < climb.Length; i++)
        {
            play.Bow(climb[i], start + 12f + i * 0.5f, 0.45f, 0.25f + i * 0.05f);
            play.Guitar(climb[i], start + 12f + i * 0.5f, 0.45f, 0.1f + i * 0.04f);
        }
    }

    private static void PlayTwoBirds(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat;
        for (int pair = 0; pair < 3; pair++)
        {
            Drive(play, start + pair * 8f, 0, 0.45f + pair * 0.15f, sixteenths: pair == 2);
        }

        Theme(play, start, 0, 0.52f, octave: false);
        Surge(play, start + 8f, 0, 0.5f);

        // Each takes half: Sparrow's first bar, and Eaglet's second after it.
        foreach ((int note, float at, float held) in Motif)
        {
            if (at < 4f)
            {
                play.Brass(note, start + 16f + at, held, 0.55f);
                play.Sing(note + 12, start + 16f + at, held, 0.2f);
            }
        }

        Surge(play, start + 16f, 0, 0.55f, octave: true, from: 4f);
        foreach (float hit in part.Hits)
        {
            play.Hit(start + hit, 38, 1f);
            play.Crash(start + hit, 0.8f);
            play.Whoosh(start + hit, 2f, 0.4f);
        }
    }

    private static void PlayCards(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat;
        for (int pair = 0; pair < 2; pair++)
        {
            float at = start + pair * 8f;
            foreach ((int note, float from, float held) in EagletMotif)
            {
                play.Low(note - 12, at + from, held * 0.5f, 0.5f);
                play.Spike(note, at + from, 0.36f);
                if (pair == 1)
                {
                    play.Pluck(note + 12, at + from, 0.3f);
                }
            }

            for (int step = 0; step < 16; step++)
            {
                play.SideDrum(at + step * 0.5f, step % 4 == 2 ? 0.26f : 0.08f);
                play.Tick(at + step * 0.5f, 0.12f, step % 2 == 0 ? 2100f : 1600f);
            }

            play.BrassChord([50, 53, 57], at + 7f, 0.35f, 0.3f);
        }

        foreach (float hit in part.Hits)
        {
            play.Shot(start + hit, 0.75f);
        }
    }

    private static void PlayChairs(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat;

        // Four players to begin with; each bar has one fewer, and the last has the piano and nobody.
        int[] holds = [57, 53, 45];
        for (int player = 0; player < holds.Length; player++)
        {
            play.Hold([holds[player]], start, (3 - player) * 4f - 0.2f, 0.26f);
        }

        for (int i = 0; i < MeridianNotes.Count; i++)
        {
            play.PianoNote(MeridianNotes[i], start + i * 4f, 3.6f, 0.9f);
            play.PianoNote(MeridianNotes[i] - 24, start + i * 4f, 3.6f, 0.5f);
            for (int tick = 1; tick < 4; tick++)
            {
                play.Tick(start + i * 4f + tick, 0.1f, 1500f);
            }
        }

        foreach (float hit in part.Hits)
        {
            play.Hit(start + hit, 34, 0.75f);
        }

        play.Swell(start + 13f, 3f, 0.3f);
    }

    private static void PlayHoliday(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat;

        // Two bars of it, in F: Sparrow's tune with the sun on it, over something plucked that sways.
        for (int bar = 0; bar < 2; bar++)
        {
            int root = bar == 0 ? 41 : 36;
            foreach (float beat in (float[])[0f, 1.5f, 2f, 3.5f])
            {
                play.Pluck(root, start + bar * 4f + beat, 0.55f);
            }

            foreach (float beat in (float[])[0.5f, 1f, 2.5f, 3f])
            {
                play.Pluck(root + 16, start + bar * 4f + beat, 0.3f);
                play.Pluck(root + 19, start + bar * 4f + beat, 0.3f);
            }
        }

        int[] sunny = [65, 69, 72, 71, 67, 64];
        for (int i = 0; i < Motif.Count; i++)
        {
            play.Flute(sunny[i] + 12, start + Motif[i].At, Motif[i].For, 0.42f);
        }

        play.Timpani(start, 41, 0.8f);
        play.Crash(start, 0.5f);

        // And then they are heard, and then they are here.
        int[] raises = [0, 3, 5];
        for (int pair = 0; pair < raises.Length; pair++)
        {
            float at = start + 8f + pair * 8f;
            Drive(play, at, raises[pair], 0.6f + pair * 0.15f, sixteenths: true);
            for (int blade = 0; blade < 32; blade++)
            {
                play.Timpani(at + blade * 0.25f, 33, 0.12f + 0.04f * pair);
            }

            if (pair % 2 == 0)
            {
                Theme(play, at, raises[pair], 0.55f, octave: pair > 0);
            }
            else
            {
                Surge(play, at, raises[pair], 0.55f, octave: true);
            }
        }

        for (int hit = 1; hit < part.Hits.Count; hit++)
        {
            play.Shot(start + part.Hits[hit], 0.9f);
            play.Crash(start + part.Hits[hit], 0.4f);
        }

        play.Swell(start + part.Beats - 2f, 2f, 0.35f);
    }

    private static void PlayPrison(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat, window = part.Hits[2];

        // Cellos in a cold room, and water dripping in it.
        for (int pair = 0; pair < 2; pair++)
        {
            float at = start + pair * 8f;
            play.Hold([26, 38], at, 7.8f, 0.2f);
            foreach ((int note, float from, float held) in EagletMotif)
            {
                play.Bow(note - 12, at + from, held * 0.8f, 0.36f + pair * 0.1f);
            }

            for (int drip = 0; drip < 5; drip++)
            {
                play.Pluck(86 - drip % 3 * 5, at + 0.75f + drip * 1.5f, 0.16f);
            }

            for (int step = 0; step < 16; step++)
            {
                play.Tick(at + step * 0.5f, 0.1f + pair * 0.05f, 1300f);
            }
        }

        play.Swell(start + window - 4f, 4f, 0.45f);
        Drive(play, start + window, 0, 0.8f, sixteenths: true);
        Drive(play, start + window + 8f, 2, 1f, sixteenths: true);
        Theme(play, start + window, 0, 0.55f, octave: true);
        Theme(play, start + window + 8f, 2, 0.5f, octave: true);
        Surge(play, start + window + 8f, 2, 0.5f);
        for (int hit = 0; hit < part.Hits.Count; hit++)
        {
            float at = start + part.Hits[hit];
            if (part.Hits[hit] < window)
            {
                play.Hit(at, 38, 0.8f);
                play.Bell(50, at, 0.35f);
            }
            else
            {
                play.Shot(at, 1f);
                play.Crash(at, 0.9f);
            }
        }
    }

    private static void PlayClouds(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat;
        for (int pair = 0; pair < 4; pair++)
        {
            // Up a tone each time, and closer.
            float at = start + pair * 8f, push = 0.55f + pair * 0.13f;
            int raise = pair * 2 - 2;
            Drive(play, at, raise, push, sixteenths: pair > 0);
            play.Voices4([50 + raise, 53 + raise, 57 + raise, 62 + raise], at, 3.9f, 0.1f + 0.04f * pair);
            play.Voices4([49 + raise, 52 + raise, 57 + raise, 61 + raise], at + 4f, 3.9f, 0.1f + 0.04f * pair);
            for (int step = 0; step < 32; step++)
            {
                play.Tick(at + step * 0.25f, 0.1f, step % 4 == 0 ? 2400f : 1800f);
            }

            if (pair % 2 == 0)
            {
                Surge(play, at, raise, 0.5f, octave: pair > 0);
            }
            else
            {
                Theme(play, at, raise, 0.55f, octave: true);
            }
        }

        foreach (float hit in part.Hits)
        {
            play.Boom(start + hit, 1f);
            play.Whoosh(start + hit, 3f, 0.4f);
        }

        // It closes over: everything goes down into the runway but one low note.
        play.Hold([26, 38], start + 28f, 4f, 0.3f);
    }

    private static void PlayBlast(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat, blast = part.Hits[1], breath = blast - BlastBreathBeats;
        play.Hit(start, 38, 1f);
        play.Crash(start, 0.7f);
        for (float at = 0f; at < breath - 0.01f; at += 0.25f)
        {
            float share = at / breath;
            int step = (int)MathF.Round(at * 4f);
            play.SideDrum(start + at, 0.12f + 0.4f * share);
            play.Spike(38 + (step % 4 == 3 ? 7 : 0) + (int)(share * 6f), start + at, 0.24f + 0.2f * share);
            if (step % 2 == 0)
            {
                play.Low(38 + (int)(share * 6f), start + at, 0.4f, 0.4f + 0.3f * share);
                play.Bow(50 + step / 2, start + at, 0.46f, 0.18f + 0.25f * share);
            }
        }

        play.Swell(start, breath, 0.7f);

        // Both of them at once, three times: home, up a fourth, and home again with everybody.
        int[] raises = [0, 5, 0];
        for (int pair = 0; pair < raises.Length; pair++)
        {
            float at = start + blast + pair * 8f;
            int raise = raises[pair];
            Drive(play, at, raise, 1f, sixteenths: true);
            Theme(play, at, raise, 0.62f + pair * 0.03f, octave: true);
            Surge(play, at, raise, 0.5f + pair * 0.04f, octave: pair == 2);
            play.Voices4([62 + raise, 65 + raise, 69 + raise, 74 + raise], at, 3.9f, 0.2f);
            play.Voices4([61 + raise, 64 + raise, 69 + raise, 73 + raise], at + 4f, 3.9f, 0.2f);
            play.BrassChord([50 + raise, 53 + raise, 57 + raise], at, 1.2f, 0.32f);
            play.BrassChord([45 + raise, 49 + raise, 52 + raise], at + 4f, 1.2f, 0.32f);
        }

        for (int hit = 1; hit < part.Hits.Count; hit++)
        {
            play.Boom(start + part.Hits[hit], hit == 1 ? 1.5f : 1.1f);
            play.Crash(start + part.Hits[hit], 1f);
        }

        play.Roll(start + part.Beats - 2f, 2f, 0.2f, 0.6f);
        play.Swell(start + part.Beats - 3f, 3f, 0.5f);
    }

    private static void PlayTogether(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat;
        play.Boom(start, 1.1f);
        play.Hit(start, 38, 1f);
        play.Crash(start, 0.9f);
        play.Bell(50, start, 0.9f);
        play.BrassChord([38, 45, 50, 57], start, 1f, 0.45f);
        play.Hold([38, 45], start + 2f, 13f, 0.16f);

        // The two of them, as small as they go, from the beat the name lands on.
        const float from = 4f;
        foreach ((int note, float at, float held) in Motif)
        {
            play.PianoNote(note, start + from + at, held + 1f, 0.9f);
        }

        foreach ((int note, float at, float held) in EagletMotif)
        {
            play.Chime(note + 24, start + from + at, held + 0.5f, 0.3f);
        }

        play.PianoNote(62, start + from + 8f, 4f, 0.8f);
        play.PianoNote(50, start + from + 8f, 4f, 0.6f);
        play.Chime(86, start + from + 8f, 3f, 0.3f);
    }

    private static void PlayDawn(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat;
        (int[] Notes, float At, float For)[] chords =
            [([38, 45, 50, 53], 0f, 4f), ([33, 45, 49, 52], 4f, 4f), ([34, 46, 50, 53], 8f, 4f), ([41, 48, 53, 57], 12f, 4f), ([43, 50, 55, 59], 16f, 4f), ([33, 45, 49, 52], 20f, 4f), ([38, 45, 50, 54, 57], 24f, 7.6f)];
        foreach ((int[] notes, float at, float held) in chords)
        {
            play.Hold(notes, start + at, held, 0.21f);
        }

        play.Bell(62, start, 0.35f);
        foreach ((int note, float at, float held) in Motif)
        {
            play.Brass(note, start + at, held, 0.42f);
        }

        // Eaglet's, which has only ever been hammered out, sung by the violins.
        foreach ((int note, float at, float held) in EagletMotif)
        {
            play.Sing(note + 12, start + 8f + at, held, 0.24f);
        }

        // Up through G and A, and home, horns and violins on the same notes.
        foreach ((int note, float at, float held) in ((int, float, float)[])[(62, 16f, 2f), (67, 18f, 2f), (69, 20f, 2f), (73, 22f, 2f), (74, 24f, 6.5f)])
        {
            play.Brass(note, start + at, held, 0.42f);
            play.Sing(note + 12, start + at, held, 0.2f);
        }

        play.Bell(67, start + 16f, 0.3f);
        play.Chime(90, start + 26f, 4f, 0.2f);
        play.Swell(start + part.Beats - 4f, 4f, 0.45f);
        play.Roll(start + part.Beats - 3f, 3f, 0.06f, 0.35f);
    }

    private static void PlayReturn(Orchestra play, ReelPart part)
    {
        float start = part.StartBeat;
        play.Boom(start, 1.1f);
        play.Hit(start, 38, 1f);
        play.Crash(start, 1f);
        play.BrassChord([38, 50, 57, 62, 65, 69], start, 4.6f, 0.4f);
        play.Voices4([62, 65, 69, 76], start, 6f, 0.24f);
        play.Hold([26, 38, 50, 57, 65, 76], start, 8.5f, 0.22f);
        play.Bell(62, start, 0.6f);

        // Three notes of Eaglet's, as if there were more to come.
        play.PianoNote(50, start + 8f, 1f, 0.45f);
        play.PianoNote(50, start + 8.5f, 1f, 0.45f);
        play.PianoNote(62, start + 9f, 3f, 0.55f);
    }

    private sealed partial class Orchestra
    {
        /// <summary>A driven guitar: two strings a hair apart, through an amplifier that is turned up.</summary>
        public void Guitar(int note, float at, float beats, float loud)
        {
            foreach (float apart in (float[])[0.998f, 1.003f])
            {
                _voices.Add(new SynthVoice
                {
                    Wave = Waveform.Saw, Frequency = Hertz(note) * apart, Volume = loud * 0.6f, Delay = At(at), Attack = 0.003f, Decay = 0.14f, Sustain = 0.6f,
                    Hold = MathF.Max(0f, At(beats) - 0.2f), Release = 0.05f, Lowpass = 2700f, Highpass = 110f, Drive = 3f,
                });
            }
        }
    }
}
