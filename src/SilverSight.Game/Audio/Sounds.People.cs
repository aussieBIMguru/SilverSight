using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// What people sound like when they are hurt, and what the desk sounds like (R14 play-test: "we need a range
// of noises for when guards take a hit, and when they die, as well as get knocked out"; "noises as you move
// about like pages turning or stamps being made"). Voices are synth buzzes shaped like a cry, never words.
// All first guesses: none has been heard, only rendered.
public static partial class Sounds
{
    /// <summary>How many different grunts, death cries, knock-out groans and cries of your own there are.</summary>
    public const int Grunts = 4;

    /// <inheritdoc cref="Grunts"/>
    public const int Deaths = 8;

    /// <inheritdoc cref="Grunts"/>
    public const int KnockOuts = 3;

    /// <inheritdoc cref="Grunts"/>
    public const int Hurts = 3;

    /// <summary>Your round landing on somebody: a short dry smack heard at your own ear, so a hit is known at any range.</summary>
    public const string HitMark = "hit_mark";

    /// <summary>A round landing on you: a heavy punch to the body, under the cry.</summary>
    public const string HitTaken = "hit_taken";

    /// <summary>A page turning.</summary>
    public const string PageTurn = "page_turn";

    /// <summary>A card or a folder slid across the desk: moving the pick.</summary>
    public const string PaperMove = "paper_move";

    /// <summary>A rubber stamp coming down.</summary>
    public const string Stamp = "stamp";

    /// <summary>A filing drawer rolling out to its stop.</summary>
    public const string Drawer = "drawer";

    /// <summary>The shredder.</summary>
    public const string Shredder = "shredder";

    /// <summary>A camera's shutter.</summary>
    public const string Shutter = "shutter";

    /// <summary>A slide projector changing slides.</summary>
    public const string Projector = "projector";

    /// <summary>A grunt from someone hit and still standing; <paramref name="which"/> wraps round.</summary>
    public static string GruntOf(int which) => "grunt_" + (Math.Abs(which) % Grunts + 1);

    /// <summary>A cry from someone killed.</summary>
    public static string DeathOf(int which) => "death_" + (Math.Abs(which) % Deaths + 1);

    /// <summary>The breath going out of someone knocked cold.</summary>
    public static string KnockOutOf(int which) => "knockout_" + (Math.Abs(which) % KnockOuts + 1);

    /// <summary>Your own cry at being hit.</summary>
    public static string HurtOf(int which) => "hurt_" + (Math.Abs(which) % Hurts + 1);

    /// <summary>
    /// A cry: a buzz at a voice's pitch that slides as a cry does, a brighter layer above it that gives it a
    /// mouth, and breath.
    /// </summary>
    /// <param name="name">Sound name.</param>
    /// <param name="pitch">Where the voice starts, in hertz.</param>
    /// <param name="slide">Where it ends, as a share of that: below 1 falls, above 1 rises.</param>
    /// <param name="seconds">How long it lasts.</param>
    /// <param name="breath">How much air is in it, 0 to 1.</param>
    /// <param name="rough">How much the voice shakes, 0 to 1.</param>
    /// <param name="volume">Overall level.</param>
    /// <param name="tail">Seconds of room after it.</param>
    private static SfxPreset Cry(string name, float pitch, float slide, float seconds, float breath, float rough, float volume = 1f, float tail = 0.12f) =>
        new(name,
        [
            new SynthVoice
            {
                Wave = Waveform.Saw, Frequency = pitch, Sweep = slide, Volume = 0.8f, Attack = 0.008f, Decay = seconds * 0.35f, Sustain = 0.5f,
                Hold = seconds * 0.25f, Release = seconds * 0.4f, Lowpass = 1150f, VibratoRate = 26f * rough, VibratoDepth = 0.05f * rough,
            },
            new SynthVoice
            {
                Wave = Waveform.Square, Frequency = pitch * 2.02f, Sweep = slide, Duty = 0.3f, Volume = 0.3f, Attack = 0.008f, Decay = seconds * 0.3f,
                Sustain = 0.35f, Hold = seconds * 0.2f, Release = seconds * 0.3f, Lowpass = 1900f, VibratoRate = 26f * rough, VibratoDepth = 0.05f * rough,
            },
            new SynthVoice
            {
                Wave = Waveform.Noise, Frequency = 2200f, Volume = 0.45f * breath, Attack = 0.004f, Decay = seconds * 0.5f, Sustain = 0.2f,
                Hold = seconds * 0.1f, Release = seconds * 0.4f, Lowpass = 1300f,
            },
        ])
        { TailSeconds = tail, TailAmount = 0.25f, Volume = volume };

    private static readonly SfxPreset[] People =
    [
        // Hit and still up: short, each a different man's noise. The last one rises: a yelp.
        Cry(GruntOf(0), 148f, 0.72f, 0.17f, 0.5f, 0.4f),
        Cry(GruntOf(1), 124f, 0.8f, 0.22f, 0.7f, 0.2f),
        Cry(GruntOf(2), 178f, 0.6f, 0.14f, 0.4f, 0.6f),
        Cry(GruntOf(3), 160f, 1.22f, 0.15f, 0.5f, 0.5f),

        // Killed: longer, falling a long way. A sharp cry, a long groan, a short choke, a cry that breaks.
        Cry(DeathOf(0), 205f, 0.42f, 0.5f, 0.5f, 0.8f, 1.1f, 0.25f),
        Cry(DeathOf(1), 138f, 0.5f, 0.75f, 0.8f, 0.5f, 1.1f, 0.25f),
        Cry(DeathOf(2), 170f, 0.55f, 0.28f, 0.9f, 1f, 1.1f, 0.2f),
        new SfxPreset(DeathOf(3),
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 190f, Sweep = 0.8f, Volume = 0.8f, Attack = 0.008f, Decay = 0.08f, Sustain = 0.5f, Hold = 0.06f, Release = 0.05f, Lowpass = 1200f, VibratoRate = 24f, VibratoDepth = 0.05f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 150f, Sweep = 0.45f, Volume = 0.8f, Delay = 0.22f, Attack = 0.01f, Decay = 0.16f, Sustain = 0.4f, Hold = 0.1f, Release = 0.22f, Lowpass = 1000f, VibratoRate = 19f, VibratoDepth = 0.06f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2000f, Volume = 0.4f, Delay = 0.2f, Attack = 0.01f, Decay = 0.2f, Sustain = 0.2f, Hold = 0.05f, Release = 0.25f, Lowpass = 1200f },
        ])
        { TailSeconds = 0.25f, TailAmount = 0.25f, Volume = 1.1f },

        // Four more (Gavin, 1 Jan 2027: "maybe make a few variants of that noise"): a deep grunt that gives way, a gasp that is mostly air,
        // a cry that goes up before it falls, and two short breaths.
        Cry(DeathOf(4), 112f, 0.58f, 0.42f, 0.6f, 0.7f, 1.1f, 0.25f),
        Cry(DeathOf(5), 186f, 0.7f, 0.36f, 1f, 0.3f, 1.1f, 0.2f),
        new SfxPreset(DeathOf(6),
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 158f, Sweep = 1.35f, Volume = 0.8f, Attack = 0.01f, Decay = 0.06f, Sustain = 0.7f, Hold = 0.05f, Release = 0.04f, Lowpass = 1250f, VibratoRate = 18f, VibratoDepth = 0.03f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 208f, Sweep = 0.44f, Volume = 0.8f, Delay = 0.13f, Attack = 0.02f, Decay = 0.2f, Sustain = 0.4f, Hold = 0.1f, Release = 0.2f, Lowpass = 1050f, VibratoRate = 22f, VibratoDepth = 0.05f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2100f, Volume = 0.35f, Delay = 0.1f, Attack = 0.02f, Decay = 0.25f, Sustain = 0.2f, Hold = 0.05f, Release = 0.2f, Lowpass = 1250f },
        ])
        { TailSeconds = 0.25f, TailAmount = 0.25f, Volume = 1.1f },
        new SfxPreset(DeathOf(7),
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 144f, Sweep = 0.75f, Volume = 0.8f, Attack = 0.006f, Decay = 0.07f, Sustain = 0.3f, Hold = 0.02f, Release = 0.05f, Lowpass = 1150f, VibratoRate = 20f, VibratoDepth = 0.04f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2300f, Volume = 0.45f, Delay = 0.02f, Attack = 0.01f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 1400f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 118f, Sweep = 0.6f, Volume = 0.6f, Delay = 0.24f, Attack = 0.015f, Decay = 0.12f, Sustain = 0.25f, Hold = 0.05f, Release = 0.15f, Lowpass = 900f, VibratoRate = 16f, VibratoDepth = 0.05f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1800f, Volume = 0.45f, Delay = 0.25f, Attack = 0.02f, Decay = 0.18f, Sustain = 0.15f, Hold = 0.04f, Release = 0.2f, Lowpass = 1100f },
        ])
        { TailSeconds = 0.25f, TailAmount = 0.25f, Volume = 1.1f },

        // Knocked cold: the breath goes out of him. Low, soft, mostly air.
        Cry(KnockOutOf(0), 118f, 0.6f, 0.24f, 1f, 0.1f, 0.9f),
        Cry(KnockOutOf(1), 102f, 0.7f, 0.34f, 1f, 0.2f, 0.9f),
        Cry(KnockOutOf(2), 134f, 0.5f, 0.2f, 0.9f, 0.1f, 0.9f),

        // You, hit: close and dry, with no room on it.
        Cry(HurtOf(0), 172f, 0.62f, 0.2f, 0.6f, 0.4f, 0.9f, 0f),
        Cry(HurtOf(1), 150f, 0.7f, 0.24f, 0.7f, 0.3f, 0.9f, 0f),
        Cry(HurtOf(2), 192f, 0.55f, 0.16f, 0.5f, 0.5f, 0.9f, 0f),

        // Your round landing: a tick you can pick out of gunfire, and a small dull thump after it.
        new SfxPreset(HitMark,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.9f, Attack = 0.0005f, Decay = 0.009f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3600f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 250f, Sweep = 0.5f, Volume = 0.8f, Attack = 0.001f, Decay = 0.045f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.6f, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 800f },
        ])
        { Volume = 1f },

        // A round landing on you: a punch low in the body. Driven hard so it is felt under gunfire.
        new SfxPreset(HitTaken,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 92f, Sweep = 0.5f, Volume = 1f, Attack = 0.001f, Decay = 0.09f, Sustain = 0.1f, Hold = 0f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1000f, Volume = 0.9f, Attack = 0.001f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 520f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 0.5f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 2600f },
        ])
        { Volume = 1.8f },

        // The desk. A page: a rising rush of paper and the flick as it lands.
        new SfxPreset(PageTurn,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Sweep = 2.2f, Volume = 0.5f, Attack = 0.04f, Decay = 0.1f, Sustain = 0.3f, Hold = 0.03f, Release = 0.07f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6200f, Volume = 0.35f, Delay = 0.2f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 4200f },
        ])
        { Volume = 0.55f },

        new SfxPreset(PaperMove,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2800f, Sweep = 1.3f, Volume = 0.4f, Attack = 0.012f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 2000f },
        ])
        { Volume = 0.45f },

        // A stamp: the handle's knock, the pad's thump, and the desk under it.
        new SfxPreset(Stamp,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 112f, Sweep = 0.5f, Volume = 1f, Attack = 0.001f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1400f, Volume = 0.7f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 650f },
        ])
        { TailSeconds = 0.12f, TailAmount = 0.25f, Volume = 1.3f },

        // A drawer: runners rumbling, then the stop.
        new SfxPreset(Drawer,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 520f, Volume = 0.6f, Attack = 0.03f, Decay = 0.06f, Sustain = 0.8f, Hold = 0.2f, Release = 0.04f, Lowpass = 380f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 96f, Sweep = 0.6f, Volume = 0.9f, Delay = 0.31f, Attack = 0.001f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Volume = 0.5f, Delay = 0.31f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 1500f },
        ])
        { Volume = 0.8f },

        // The shredder: a motor, and paper going through its teeth.
        new SfxPreset(Shredder,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 96f, Sweep = 1.1f, Volume = 0.4f, Attack = 0.06f, Decay = 0.1f, Sustain = 0.8f, Hold = 0.55f, Release = 0.15f, Lowpass = 500f, VibratoRate = 31f, VibratoDepth = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3400f, Volume = 0.5f, Delay = 0.08f, Attack = 0.03f, Decay = 0.1f, Sustain = 0.7f, Hold = 0.45f, Release = 0.12f, Lowpass = 2400f },
        ])
        { Volume = 0.7f },

        // A shutter: open, shut.
        new SfxPreset(Shutter,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.7f, Attack = 0.0005f, Decay = 0.01f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 5000f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1200f, Sweep = 0.7f, Volume = 0.15f, Decay = 0.015f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5600f, Volume = 0.6f, Delay = 0.07f, Attack = 0.0005f, Decay = 0.014f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 4000f },
        ])
        { Volume = 0.6f },

        // A slide projector: the tray drops and the slide seats.
        new SfxPreset(Projector,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 150f, Sweep = 0.6f, Volume = 0.8f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f, Lowpass = 1600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3400f, Volume = 0.5f, Delay = 0.1f, Attack = 0.0005f, Decay = 0.016f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 2200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 120f, Sweep = 0.7f, Volume = 0.5f, Delay = 0.1f, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f },
        ])
        { TailSeconds = 0.1f, TailAmount = 0.2f, Volume = 0.8f },
    ];
}
