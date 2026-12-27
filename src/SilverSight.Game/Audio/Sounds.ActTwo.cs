using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// Act Two's armoury and the window ambush (R40). All first guesses: rendered and measured, never heard.
public static partial class Sounds
{
    /// <summary>A silencer screwed on or off: three turns of thread and a stop.</summary>
    public const string SilencerTurn = "silencer_turn";

    /// <summary>A suitcase's two catches, one after the other.</summary>
    public const string CaseCatches = "case_catches";

    /// <summary>A flashbang: one flat crack and a ringing after it.</summary>
    public const string FlashbangBang = "flashbang";

    /// <summary>A stun grenade: a hard thump with the air sucked out of it.</summary>
    public const string StunThump = "stun_thump";

    /// <summary>A smoke bomb breaking: a pop, and a long hiss.</summary>
    public const string SmokeHiss = "smoke_hiss";

    /// <summary>A trip bomb pressed to a wall: a click and a clamp.</summary>
    public const string TripClamp = "trip_clamp";

    /// <summary>A trip bomb going live: two pips, the second higher.</summary>
    public const string TripLive = "trip_live";

    /// <summary>Boots on brick outside, and a rope against the glass: the warning before men come in by a window.</summary>
    public const string RopeOnGlass = "rope_on_glass";

    /// <summary>A man coming through a whole pane: bigger and longer than a pane shot out.</summary>
    public const string WindowCrash = "window_crash";

    /// <summary>His boots and his shoulder on the floor.</summary>
    public const string BootsLand = "boots_land";

    /// <summary>A lift taking up its load, and setting it down: a brake let go and a cable tightening; a clunk, a sag and a bell.</summary>
    public const string LiftStarts = "lift_starts";

    /// <inheritdoc cref="LiftStarts"/>
    public const string LiftStops = "lift_stops";

    /// <summary>Going over the edge of a roof: the wind coming up past you. And a parachute filling: a crack of cloth, and the lines taking your weight.</summary>
    public const string OverTheEdge = "over_the_edge";

    /// <inheritdoc cref="OverTheEdge"/>
    public const string CanopyFills = "canopy_fills";

    private static readonly SfxPreset[] ActTwo =
    [
        new SfxPreset(LiftStarts,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1700f, Volume = 0.7f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 900f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 74f, Sweep = 0.7f, Volume = 0.8f, Attack = 0.002f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.08f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 58f, Sweep = 1.6f, Volume = 0.3f, Delay = 0.12f, Attack = 0.25f, Decay = 0.2f, Sustain = 0.7f, Hold = 0.4f, Release = 0.5f, Lowpass = 420f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.14f, Delay = 0.2f, Attack = 0.2f, Decay = 0.3f, Sustain = 0.3f, Hold = 0.2f, Release = 0.3f, Lowpass = 1500f },
        ])
        { Volume = 0.9f },

        new SfxPreset(LiftStops,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 68f, Sweep = 0.6f, Volume = 0.9f, Attack = 0.002f, Decay = 0.18f, Sustain = 0f, Hold = 0f, Release = 0.08f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2000f, Volume = 0.6f, Attack = 0.001f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 1100f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.35f, Delay = 0.2f, Attack = 0.004f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 700f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 1318f, Volume = 0.3f, Delay = 0.3f, Attack = 0.002f, Decay = 0.5f, Sustain = 0f, Hold = 0f, Release = 0.2f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 2637f, Volume = 0.1f, Delay = 0.3f, Attack = 0.002f, Decay = 0.3f, Sustain = 0f, Hold = 0f, Release = 0.1f },
        ])
        { Volume = 0.9f },

        new SfxPreset(OverTheEdge,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3800f, Volume = 0.8f, Attack = 0.5f, Decay = 0.3f, Sustain = 0.9f, Hold = 0.8f, Release = 0.25f, Lowpass = 1900f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = 0.6f, Attack = 0.7f, Decay = 0.2f, Sustain = 0.9f, Hold = 0.6f, Release = 0.3f, Lowpass = 420f },
        ])
        { Volume = 0.9f },

        new SfxPreset(CanopyFills,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Volume = 1f, Attack = 0.001f, Decay = 0.05f, Sustain = 0.1f, Hold = 0.02f, Release = 0.1f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 90f, Sweep = 0.6f, Volume = 1f, Attack = 0.004f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1800f, Volume = 0.5f, Delay = 0.14f, Attack = 0.03f, Decay = 0.2f, Sustain = 0.2f, Hold = 0.2f, Release = 0.6f, Lowpass = 900f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 210f, Sweep = 0.8f, Volume = 0.2f, Delay = 0.2f, Attack = 0.02f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.1f },
        ])
        { Volume = 1.4f, TailSeconds = 0.4f, TailAmount = 0.3f },

        // The Crimson 8: sharper than the small pistol, with a longer bark for its longer barrel and an
        // old gun's loose clatter behind it.
        new SfxPreset(GunShot("crimson8"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 10500f, Volume = 1f, Attack = 0.0005f, Decay = 0.009f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5600f, Volume = 1f, Decay = 0.045f, Sustain = 0.2f, Hold = 0.012f, Release = 0.06f, Lowpass = 3600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1700f, Volume = 0.9f, Decay = 0.05f, Sustain = 0.15f, Hold = 0.01f, Release = 0.05f, Lowpass = 950f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 118f, Sweep = 0.6f, Volume = 0.8f, Decay = 0.06f, Sustain = 0.1f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6200f, Volume = 0.22f, Delay = 0.055f, Attack = 0.0005f, Decay = 0.014f, Sustain = 0f, Hold = 0f, Release = 0.004f, Lowpass = 4400f },
        ])
        { TailSeconds = 0.4f, TailAmount = 0.42f, Volume = 1.7f },

        // Silenced: a spit, and the bolt, which is now the loudest part of it.
        new SfxPreset(GunShot("crimson8_s"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1900f, Volume = 0.6f, Attack = 0.002f, Decay = 0.034f, Sustain = 0.1f, Hold = 0f, Release = 0.03f, Lowpass = 820f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 88f, Sweep = 0.7f, Volume = 0.5f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.26f, Delay = 0.03f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.004f, Lowpass = 3400f },
        ])
        { Volume = 0.8f },

        // The suitcase gun: the sub-machine gun's bark with a box round it, all middle and no top.
        new SfxPreset(GunShot("suitcase_gun"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.8f, Attack = 0.001f, Decay = 0.018f, Sustain = 0.1f, Hold = 0.004f, Release = 0.02f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 1f, Decay = 0.045f, Sustain = 0.2f, Hold = 0.01f, Release = 0.04f, Lowpass = 760f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 210f, Sweep = 0.8f, Volume = 0.5f, Decay = 0.05f, Sustain = 0.1f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 92f, Sweep = 0.7f, Volume = 0.9f, Decay = 0.05f, Sustain = 0.1f, Hold = 0f, Release = 0.03f },
        ])
        { TailSeconds = 0.2f, TailAmount = 0.3f, Volume = 1.6f },

        new SfxPreset(SilencerTurn,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3200f, Volume = 0.35f, Attack = 0.02f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 2400f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3400f, Volume = 0.35f, Delay = 0.16f, Attack = 0.02f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 2500f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3600f, Volume = 0.35f, Delay = 0.32f, Attack = 0.02f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1250f, Sweep = 0.9f, Duty = 0.3f, Volume = 0.3f, Delay = 0.46f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f },
        ])
        { Volume = 0.6f },

        new SfxPreset(CaseCatches,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6500f, Volume = 0.7f, Attack = 0.0005f, Decay = 0.014f, Sustain = 0f, Hold = 0f, Release = 0.004f, Lowpass = 4600f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1700f, Sweep = 0.9f, Duty = 0.25f, Volume = 0.3f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6200f, Volume = 0.7f, Delay = 0.13f, Attack = 0.0005f, Decay = 0.014f, Sustain = 0f, Hold = 0f, Release = 0.004f, Lowpass = 4400f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1560f, Sweep = 0.9f, Duty = 0.25f, Volume = 0.3f, Delay = 0.13f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1200f, Volume = 0.5f, Delay = 0.42f, Attack = 0.004f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 600f },
        ])
        { Volume = 0.8f },

        new SfxPreset(FlashbangBang,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 11000f, Volume = 1f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4800f, Volume = 1f, Attack = 0.0005f, Decay = 0.09f, Sustain = 0.15f, Hold = 0.02f, Release = 0.12f, Lowpass = 3400f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 95f, Sweep = 0.6f, Volume = 0.9f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 3150f, Volume = 0.16f, Delay = 0.05f, Attack = 0.05f, Decay = 0.5f, Sustain = 0.4f, Hold = 0.2f, Release = 0.6f },
        ])
        { TailSeconds = 0.5f, TailAmount = 0.5f, Volume = 2.2f },

        new SfxPreset(StunThump,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.9f, Attack = 0.0005f, Decay = 0.05f, Sustain = 0.1f, Hold = 0.01f, Release = 0.06f, Lowpass = 1300f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 82f, Sweep = 0.45f, Volume = 1f, Attack = 0.001f, Decay = 0.22f, Sustain = 0.15f, Hold = 0.02f, Release = 0.15f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 900f, Volume = 0.5f, Delay = 0.1f, Attack = 0.12f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 700f },
        ])
        { TailSeconds = 0.35f, TailAmount = 0.4f, Volume = 2f },

        new SfxPreset(SmokeHiss,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2800f, Volume = 0.9f, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.45f, Delay = 0.03f, Attack = 0.06f, Decay = 0.5f, Sustain = 0.5f, Hold = 0.5f, Release = 0.85f, Lowpass = 4200f },
        ])
        { Volume = 0.9f },

        new SfxPreset(TripClamp,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.7f, Attack = 0.001f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.015f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6500f, Volume = 0.5f, Delay = 0.11f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.004f, Lowpass = 4600f },
        ])
        { Volume = 0.8f },

        new SfxPreset(TripLive,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 1320f, Duty = 0.3f, Volume = 0.3f, Attack = 0.002f, Decay = 0.04f, Sustain = 0.4f, Hold = 0.03f, Release = 0.02f, Lowpass = 3000f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1980f, Duty = 0.3f, Volume = 0.3f, Delay = 0.12f, Attack = 0.002f, Decay = 0.04f, Sustain = 0.4f, Hold = 0.06f, Release = 0.03f, Lowpass = 3600f },
        ])
        { Volume = 0.6f },

        new SfxPreset(RopeOnGlass,
        [
            // Boots: two scuffs on brick. Rope: a slither. A tap on the pane.
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.8f, Attack = 0.003f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 760f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 0.35f, Delay = 0.08f, Attack = 0.08f, Decay = 0.14f, Sustain = 0.2f, Hold = 0.05f, Release = 0.1f, Lowpass = 2400f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1400f, Volume = 0.8f, Delay = 0.3f, Attack = 0.003f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 700f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 1150f, Sweep = 0.92f, Volume = 0.4f, Delay = 0.42f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.04f },
        ])
        { Volume = 1f },

        new SfxPreset(WindowCrash,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 10000f, Volume = 1f, Attack = 0.0005f, Decay = 0.05f, Sustain = 0.2f, Hold = 0.03f, Release = 0.08f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.9f, Attack = 0.001f, Decay = 0.08f, Sustain = 0.1f, Hold = 0f, Release = 0.06f, Lowpass = 800f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 2700f, Sweep = 1.25f, Duty = 0.2f, Volume = 0.25f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7500f, Volume = 0.7f, Delay = 0.12f, Attack = 0.002f, Decay = 0.2f, Sustain = 0.2f, Hold = 0.12f, Release = 0.3f, Lowpass = 6200f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 3500f, Sweep = 0.9f, Duty = 0.15f, Volume = 0.18f, Delay = 0.28f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 4100f, Sweep = 0.92f, Duty = 0.15f, Volume = 0.14f, Delay = 0.43f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.04f },
        ])
        { TailSeconds = 0.4f, TailAmount = 0.4f, Volume = 1.5f },

        new SfxPreset(BootsLand,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 96f, Sweep = 0.6f, Volume = 0.9f, Attack = 0.001f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.8f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 800f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1000f, Volume = 0.6f, Delay = 0.18f, Attack = 0.01f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.06f, Lowpass = 520f },
        ])
        { Volume = 1f },
    ];
}
