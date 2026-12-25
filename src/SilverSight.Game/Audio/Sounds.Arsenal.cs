using SilverSight.Engine.Audio;
using SilverSight.Sim.World;

namespace SilverSight.Game.Audio;

// R9's sounds: the shotgun, the knife, grenades, footsteps by what is underfoot, and the three background
// loops. Like every sound here they are first guesses until someone has heard them.
public static partial class Sounds
{
    /// <summary>The knife going in: a short wet cut, nothing like the gun butt's whack.</summary>
    public const string KnifeCut = "knife_cut";

    /// <summary>A grenade's pin coming out: a small ring of metal.</summary>
    public const string GrenadePin = "grenade_pin";

    /// <summary>A grenade, or a knife, striking something hard.</summary>
    public const string Clink = "clink";

    /// <summary>
    /// A bullet denting an alarm button that still works: a dull clank of thin steel. Played lower each
    /// time, so the ear hears it giving way.
    /// </summary>
    public const string Dent = "dent";

    /// <summary>Machinery humming through the walls. A loop.</summary>
    public const string Hum = "loop_hum";

    /// <summary>Wind across an open deck. A loop.</summary>
    public const string Wind = "loop_wind";

    /// <summary>The sea below. A loop.</summary>
    public const string Sea = "loop_sea";

    /// <summary>Name of the sound of a footfall on a surface. Glass and anything soft fall back to concrete.</summary>
    public static string Footstep(SurfaceKind kind) => kind switch
    {
        SurfaceKind.Metal => "step_metal",
        SurfaceKind.Wood => "step_wood",
        _ => "step_concrete",
    };

    /// <summary>The background loops.</summary>
    public static IReadOnlyList<LoopPreset> Loops { get; } =
    [
        // Mains hum and its harmonics, with a little air moving.
        new LoopPreset(Hum, 2f) { Tones = [(50f, 0.5f), (100f, 0.3f), (150f, 0.12f), (233f, 0.05f)], Noise = 0.05f, NoiseLowpass = 400f, Volume = 0.45f },

        // Wind: mid noise that rises and falls twice in the loop.
        new LoopPreset(Wind, 5f) { Noise = 0.5f, NoiseLowpass = 520f, Swells = 2, SwellDepth = 0.55f, Volume = 0.5f },

        // The sea: lower, slower, one long wash each loop.
        new LoopPreset(Sea, 7f) { Noise = 0.55f, NoiseLowpass = 260f, Swells = 1, SwellDepth = 0.8f, Volume = 0.5f },
    ];

    private static readonly SfxPreset[] Later =
    [
        // Harrow 12: the biggest bang there is: a wide crack, a full-bodied blast of noise with a short dead
        // thump under it, then the pump's two clacks inside the same sound, so the rhythm of the gun is in
        // the ear.
        //
        // Gavin found the first version "too pew pewy" (play-test of R9). Two things read as pitched in it:
        // a long sine that slid down for a quarter of a second, and two pump clacks made of slow, filtered
        // noise, the second higher than the first: two rising blips. Now the sine is a short thump that
        // hardly moves, the body is all noise in three bands, and each clack is a bright click on a dull
        // knock, the second lower than the first.
        new SfxPreset(GunShot("harrow12"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 1f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.9f, Decay = 0.09f, Sustain = 0.25f, Hold = 0.03f, Release = 0.12f, Lowpass = 3200f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Volume = 1f, Attack = 0.001f, Decay = 0.12f, Sustain = 0.25f, Hold = 0.03f, Release = 0.14f, Lowpass = 1100f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 800f, Volume = 1f, Attack = 0.001f, Decay = 0.18f, Sustain = 0.2f, Hold = 0.03f, Release = 0.16f, Lowpass = 340f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 70f, Sweep = 0.9f, Volume = 0.9f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f },

            // The pump: back, then forward. Each is a click and a knock together.
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 0.26f, Delay = 0.38f, Attack = 0.0005f, Decay = 0.01f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 5000f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4000f, Volume = 0.3f, Delay = 0.38f, Attack = 0.001f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.015f, Lowpass = 900f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 0.3f, Delay = 0.55f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 4200f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4000f, Volume = 0.36f, Delay = 0.55f, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 650f },
        ])
        { TailSeconds = 0.6f, TailAmount = 0.55f, Volume = 2.4f },

        // R35's guns. Unheard: first guesses, built from the same parts as the four above.

        // Krieg SMG: lighter and tighter than the rifle, made to run together at twelve a second: a
        // bright snap, a short mid bark, a small thump, almost no tail.
        new SfxPreset(GunShot("krieg"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 10000f, Volume = 1f, Attack = 0.0005f, Decay = 0.006f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.9f, Decay = 0.025f, Sustain = 0.15f, Hold = 0.008f, Release = 0.03f, Lowpass = 4200f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2000f, Volume = 0.9f, Decay = 0.03f, Sustain = 0.15f, Hold = 0.008f, Release = 0.03f, Lowpass = 1200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 105f, Sweep = 0.65f, Volume = 0.9f, Decay = 0.045f, Sustain = 0.1f, Hold = 0f, Release = 0.025f },
        ])
        { TailSeconds = 0.25f, TailAmount = 0.3f, Volume = 1.5f },

        // The same gun silenced: a dry cough and the bolt's clatter, a little busier than the Halden's.
        new SfxPreset(GunShot("krieg_s"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2000f, Volume = 0.6f, Attack = 0.002f, Decay = 0.025f, Sustain = 0.1f, Hold = 0f, Release = 0.025f, Lowpass = 750f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 100f, Sweep = 0.7f, Volume = 0.55f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3400f, Volume = 0.2f, Delay = 0.02f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 2200f },
        ])
        { Volume = 0.8f },

        // Opus Magnum: one enormous flat crack with a long boom under it that rolls away: the loudest
        // thing in the hand after the shotgun, and nothing after it but the echo.
        new SfxPreset(GunShot("opus_magnum"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9500f, Volume = 1f, Attack = 0.0005f, Decay = 0.01f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 1f, Decay = 0.08f, Sustain = 0.25f, Hold = 0.02f, Release = 0.1f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1600f, Volume = 1f, Attack = 0.001f, Decay = 0.1f, Sustain = 0.2f, Hold = 0.02f, Release = 0.1f, Lowpass = 900f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 74f, Sweep = 0.6f, Volume = 1f, Decay = 0.16f, Sustain = 0.15f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 600f, Volume = 1f, Attack = 0.001f, Decay = 0.15f, Sustain = 0.15f, Hold = 0f, Release = 0.12f, Lowpass = 280f },
        ])
        { TailSeconds = 0.9f, TailAmount = 0.6f, Volume = 2.3f },

        // The Longacre with its silencer on: a heavy thud and the bolt worked by hand.
        new SfxPreset(GunShot("longacre_s"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1600f, Volume = 0.7f, Attack = 0.003f, Decay = 0.05f, Sustain = 0.1f, Hold = 0f, Release = 0.04f, Lowpass = 600f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 70f, Sweep = 0.7f, Volume = 0.7f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.3f, Delay = 0.5f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 4500f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5000f, Volume = 0.34f, Delay = 0.7f, Attack = 0.0005f, Decay = 0.016f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 3800f },
        ])
        { Volume = 0.9f },

        // A dent: the knock of the bullet, a short clank of the plate buckling, and a rattle of loose parts.
        // Unheard: a first guess.
        new SfxPreset(Dent,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.7f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.004f, Lowpass = 3600f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 420f, Sweep = 0.9f, Volume = 0.6f, Attack = 0.001f, Decay = 0.06f, Sustain = 0.15f, Hold = 0.01f, Release = 0.07f, VibratoRate = 31f, VibratoDepth = 0.03f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 150f, Sweep = 0.8f, Volume = 0.7f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2200f, Volume = 0.3f, Delay = 0.05f, Attack = 0.002f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 1300f },
        ])
        { TailSeconds = 0.12f, TailAmount = 0.25f, Volume = 0.9f },

        new SfxPreset(KnifeCut,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.8f, Attack = 0.002f, Decay = 0.05f, Sustain = 0.1f, Hold = 0.01f, Release = 0.04f, Lowpass = 3400f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = 0.7f, Attack = 0.004f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 500f },
        ])
        { Volume = 0.8f },

        new SfxPreset(GrenadePin,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 3100f, Sweep = 1.1f, Duty = 0.2f, Volume = 0.3f, Attack = 0.001f, Decay = 0.04f, Sustain = 0.1f, Hold = 0.01f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 0.5f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.004f, Lowpass = 4200f },
        ])
        { Volume = 0.55f },

        new SfxPreset(Clink,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 1900f, Sweep = 0.92f, Duty = 0.3f, Volume = 0.4f, Attack = 0.0005f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4800f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.018f, Sustain = 0f, Hold = 0f, Release = 0.006f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 240f, Sweep = 0.8f, Volume = 0.4f, Attack = 0.001f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.015f },
        ])
        { TailSeconds = 0.1f, TailAmount = 0.25f, Volume = 0.7f },

        // Footsteps: a heel and a scuff. Concrete is dull, steel plate rings a little, wood knocks.
        new SfxPreset(Footstep(SurfaceKind.Concrete),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1400f, Volume = 0.8f, Attack = 0.002f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 650f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 92f, Sweep = 0.7f, Volume = 0.5f, Attack = 0.002f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.015f },
        ])
        { Volume = 0.6f },

        new SfxPreset(Footstep(SurfaceKind.Metal),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.7f, Attack = 0.001f, Decay = 0.025f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 410f, Sweep = 0.97f, Duty = 0.4f, Volume = 0.18f, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 1200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 120f, Sweep = 0.8f, Volume = 0.5f, Attack = 0.002f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f },
        ])
        { TailSeconds = 0.08f, TailAmount = 0.2f, Volume = 0.6f },

        new SfxPreset(Footstep(SurfaceKind.Wood),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1800f, Volume = 0.6f, Attack = 0.002f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.015f, Lowpass = 900f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 170f, Sweep = 0.75f, Volume = 0.7f, Attack = 0.001f, Decay = 0.045f, Sustain = 0f, Hold = 0f, Release = 0.02f },
        ])
        { Volume = 0.6f },
    ];
}
