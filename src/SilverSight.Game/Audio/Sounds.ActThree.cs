using SilverSight.Engine.Audio;

namespace SilverSight.Game.Audio;

// Act Three's armoury, helmets and swords (R62). All first guesses: rendered and measured, never heard.
public static partial class Sounds
{
    /// <summary>A pulse disc going off: a whine that falls away, and the crackle of everything near it stopping.</summary>
    public const string PulseBurst = "pulse_burst";

    /// <summary>A round off a helmet: a bell with a crack in it.</summary>
    public const string HelmetRing = "helmet_ring";

    /// <summary>A sword leaving its scabbard: the warning that somebody is coming.</summary>
    public const string SwordDrawn = "sword_drawn";

    /// <summary>A sword coming down through the air.</summary>
    public const string SwordSwing = "sword_swing";

    /// <summary>One blade stopped by another.</summary>
    public const string SwordsClash = "swords_clash";

    /// <summary>A body taken hold of or let go of, and one shut in a locker (R63).</summary>
    public const string BodyDragged = "body_dragged", LockerShut = "locker_shut";

    /// <summary>The opening of Sparrow's riff and of Eagle's: whose favour is on its way.</summary>
    public const string SparrowComing = "favour_sparrow", EagleComing = "favour_eagle";

    /// <summary>A favour that can't be done: two low notes, on the radio.</summary>
    public const string FavourRefused = "favour_refused";

    /// <summary>A false voice on a guard's radio: a squelch, and somebody talking too far off to make out.</summary>
    public const string RadioVoice = "radio_voice";

    /// <summary>A line going out and biting, and boots landing at the end of it.</summary>
    public const string GrappleShot = "grapple_shot", GrappleEnds = "grapple_ends";

    /// <summary>Going into deep water from a height; the water closing over your head; coming up with no breath left (R64).</summary>
    public const string BigSplash = "big_splash", GoesUnder = "goes_under", Gasp = "gasp";

    /// <summary>Your air is running out: two beats, low and close.</summary>
    public const string AirLow = "air_low";

    /// <summary>What there is to hear under water. A loop.</summary>
    public const string UnderWater = "loop_under_water";

    /// <summary>Conveyors going round (R67). A loop.</summary>
    public const string BeltRuns = "loop_belt";

    /// <summary>The line winding down and winding up again; a machine coming on somebody it should not have; a button with nothing behind it (R67).</summary>
    public const string LineStops = "line_stops", LineStarts = "line_starts", MachineJams = "machine_jams", DeadButton = "dead_button";

    /// <summary>The twins (R70): a round turned on a blade; cloth going over in the air; soft shoes on a carpet; both feet and no grace; and a hit that counts.</summary>
    public const string RoundTurned = "round_turned", TwinLeaps = "twin_leaps", TwinLands = "twin_lands", YangLands = "yang_lands", TwinCaught = "twin_caught";

    /// <summary>HOTEL's wiring and its cradle (R70): the Overloader gripping a wall, and let go of it; a board blowing; and the cradle coming up short.</summary>
    public const string OverloaderOn = "overloader_on", OverloaderOff = "overloader_off", WiringBlows = "wiring_blows", CradleStops = "cradle_stops";

    /// <summary>The first three notes of a riff, a quarter of a second to the beat, on a plucked string.</summary>
    private static SfxPreset Tune(string name, IReadOnlyList<(int Note, float At, float For)> riff, Waveform wave) =>
        new(name, [.. riff.Take(3).Select(note => new SynthVoice
        {
            Wave = wave, Frequency = 440f * MathF.Pow(2f, (note.Note - 69) / 12f), Volume = 0.5f, Delay = (note.At - riff[0].At) * 0.25f,
            Attack = 0.004f, Decay = 0.3f, Sustain = 0.15f, Hold = MathF.Min(0.25f, note.For * 0.1f), Release = 0.15f, Lowpass = 2600f,
        })])
        { Volume = 0.9f, TailSeconds = 0.3f, TailAmount = 0.25f };

    private static readonly SfxPreset[] ActThree =
    [
        // Magnets, and then a small rising note: it is waiting.
        new SfxPreset(OverloaderOn,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3200f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 210f, Sweep = 0.6f, Volume = 0.6f, Attack = 0.001f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 620f, Sweep = 1.8f, Duty = 0.25f, Volume = 0.16f, Delay = 0.09f, Attack = 0.01f, Decay = 0.22f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 2400f },
        ])
        { Volume = 0.9f },

        new SfxPreset(OverloaderOff,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.5f, Attack = 0.0005f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.01f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 880f, Sweep = 0.5f, Duty = 0.25f, Volume = 0.14f, Delay = 0.03f, Attack = 0.005f, Decay = 0.14f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 2200f },
        ])
        { Volume = 0.8f },

        // A crack, the mains behind it, and bits still falling.
        new SfxPreset(WiringBlows,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 1f, Attack = 0.0005f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f, Drive = 2f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 100f, Volume = 0.7f, Attack = 0.001f, Decay = 0.34f, Sustain = 0.1f, Hold = 0.05f, Release = 0.1f, Drive = 2.4f, Lowpass = 1900f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Sweep = 0.7f, Volume = 0.35f, Delay = 0.14f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4300f, Sweep = 0.7f, Volume = 0.25f, Delay = 0.27f, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f },
        ])
        { Volume = 1.3f, TailSeconds = 0.4f, TailAmount = 0.25f },

        new SfxPreset(CradleStops,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 88f, Sweep = 0.6f, Volume = 1f, Attack = 0.001f, Decay = 0.22f, Sustain = 0f, Hold = 0f, Release = 0.08f, Drive = 1.6f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1700f, Volume = 0.5f, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 1300f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 340f, Sweep = 0.8f, Duty = 0.3f, Volume = 0.16f, Delay = 0.1f, Attack = 0.04f, Decay = 0.4f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 1400f },
        ])
        { Volume = 1.1f, TailSeconds = 0.3f, TailAmount = 0.2f },

        new SfxPreset(RoundTurned,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 10000f, Volume = 0.8f, Attack = 0.0005f, Decay = 0.014f, Sustain = 0f, Hold = 0f, Release = 0.006f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 4100f, Sweep = 0.55f, Volume = 0.5f, Attack = 0.0005f, Decay = 0.24f, Sustain = 0f, Hold = 0f, Release = 0.08f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 2670f, Duty = 0.3f, Volume = 0.2f, Attack = 0.0005f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.05f },
        ])
        { Volume = 1.2f },

        new SfxPreset(TwinLeaps,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1300f, Sweep = 1.9f, Volume = 0.6f, Attack = 0.06f, Decay = 0.22f, Sustain = 0f, Hold = 0f, Release = 0.08f, Lowpass = 2200f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Sweep = 0.6f, Volume = 0.3f, Delay = 0.2f, Attack = 0.04f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 2600f },
        ])
        { Volume = 0.9f },

        new SfxPreset(TwinLands,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 120f, Sweep = 0.6f, Volume = 0.7f, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1800f, Volume = 0.35f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 1200f },
        ])
        { Volume = 0.9f },

        // The floor takes it, and then everything on the tables does.
        new SfxPreset(YangLands,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 66f, Sweep = 0.5f, Volume = 1f, Attack = 0.001f, Decay = 0.34f, Sustain = 0f, Hold = 0f, Release = 0.12f, Drive = 1.8f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Sweep = 0.5f, Volume = 0.8f, Attack = 0.001f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.08f, Lowpass = 900f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 2950f, Volume = 0.14f, Delay = 0.09f, Attack = 0.001f, Decay = 0.14f, Sustain = 0f, Hold = 0f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 3720f, Volume = 0.1f, Delay = 0.15f, Attack = 0.001f, Decay = 0.18f, Sustain = 0f, Hold = 0f, Release = 0.05f },
        ])
        { Volume = 1.5f, TailSeconds = 0.5f, TailAmount = 0.3f },

        new SfxPreset(TwinCaught,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 92f, Sweep = 0.5f, Volume = 1f, Attack = 0.001f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.08f, Drive = 1.6f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 880f, Volume = 0.35f, Delay = 0.02f, Attack = 0.002f, Decay = 0.5f, Sustain = 0f, Hold = 0f, Release = 0.2f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 1318.5f, Volume = 0.25f, Delay = 0.02f, Attack = 0.002f, Decay = 0.6f, Sustain = 0f, Hold = 0f, Release = 0.2f },
        ])
        { Volume = 1.2f, TailSeconds = 0.5f, TailAmount = 0.3f },

        new SfxPreset(BodyDragged,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Sweep = 0.7f, Volume = 0.6f, Attack = 0.03f, Decay = 0.2f, Sustain = 0.1f, Hold = 0.05f, Release = 0.1f, Lowpass = 900f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 95f, Sweep = 0.6f, Volume = 0.5f, Attack = 0.002f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.04f },
        ])
        { Volume = 0.8f },

        new SfxPreset(LockerShut,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.6f, Attack = 0.001f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 1800f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 210f, Sweep = 0.8f, Duty = 0.3f, Volume = 0.4f, Attack = 0.001f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.08f, Lowpass = 1300f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1900f, Duty = 0.2f, Volume = 0.2f, Delay = 0.11f, Attack = 0.0005f, Decay = 0.015f, Sustain = 0f, Hold = 0f, Release = 0.006f },
        ])
        { Volume = 0.8f, TailSeconds = 0.25f, TailAmount = 0.2f },

        new SfxPreset(LineStops,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 196f, Sweep = 0.3f, Volume = 0.5f, Attack = 0.01f, Decay = 0.7f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 1200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 70f, Sweep = 0.7f, Volume = 0.6f, Delay = 0.55f, Attack = 0.002f, Decay = 0.14f, Sustain = 0f, Hold = 0f, Release = 0.05f },
        ])
        { Volume = 0.9f },

        new SfxPreset(LineStarts,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 140f, Duty = 0.3f, Volume = 0.35f, Attack = 0.001f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 62f, Sweep = 3f, Volume = 0.5f, Delay = 0.08f, Attack = 0.05f, Decay = 0.7f, Sustain = 0f, Hold = 0f, Release = 0.15f, Lowpass = 1200f },
        ])
        { Volume = 0.9f },

        new SfxPreset(MachineJams,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3800f, Volume = 0.7f, Attack = 0.001f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 2400f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 620f, Duty = 0.4f, Volume = 0.35f, Delay = 0.12f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.8f, Hold = 0.16f, Release = 0.03f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 620f, Duty = 0.4f, Volume = 0.35f, Delay = 0.42f, Attack = 0.002f, Decay = 0.02f, Sustain = 0.8f, Hold = 0.16f, Release = 0.03f, Lowpass = 2600f },
        ])
        { Volume = 1f },

        new SfxPreset(DeadButton,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 900f, Sweep = 0.8f, Duty = 0.25f, Volume = 0.3f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 620f, Sweep = 0.8f, Duty = 0.25f, Volume = 0.25f, Delay = 0.09f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f },
        ])
        { Volume = 0.9f },

        Tune(SparrowComing, Music.Motif, Waveform.Triangle),
        Tune(EagleComing, Music.EagletMotif, Waveform.Saw),

        new SfxPreset(FavourRefused,
        [
            new SynthVoice { Wave = Waveform.Square, Frequency = 330f, Duty = 0.4f, Volume = 0.35f, Attack = 0.002f, Decay = 0.09f, Sustain = 0.2f, Hold = 0.02f, Release = 0.04f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 247f, Duty = 0.4f, Volume = 0.35f, Delay = 0.15f, Attack = 0.002f, Decay = 0.14f, Sustain = 0.2f, Hold = 0.03f, Release = 0.06f, Lowpass = 1500f },
        ])
        { Volume = 0.7f },

        new SfxPreset(RadioVoice,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Volume = 0.4f, Attack = 0.001f, Decay = 0.05f, Sustain = 0.15f, Hold = 0.7f, Release = 0.05f, Lowpass = 3000f, Highpass = 700f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 150f, Volume = 0.5f, Delay = 0.1f, Attack = 0.02f, Decay = 0.1f, Sustain = 0.7f, Hold = 0.45f, Release = 0.06f, Lowpass = 1500f, Highpass = 500f, VibratoRate = 7f, VibratoDepth = 0.18f },
        ])
        { Volume = 0.8f },

        new SfxPreset(GrappleShot,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 0.8f, Attack = 0.001f, Decay = 0.06f, Sustain = 0.1f, Hold = 0.02f, Release = 0.05f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6000f, Sweep = 1.5f, Volume = 0.25f, Delay = 0.05f, Attack = 0.03f, Decay = 0.2f, Sustain = 0.3f, Hold = 0.15f, Release = 0.1f, Highpass = 1800f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1250f, Sweep = 0.95f, Duty = 0.3f, Volume = 0.3f, Delay = 0.24f, Attack = 0.0005f, Decay = 0.12f, Sustain = 0f, Hold = 0f, Release = 0.05f },
        ])
        { Volume = 0.9f },

        new SfxPreset(GrappleEnds,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 110f, Sweep = 0.6f, Volume = 0.8f, Attack = 0.001f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2200f, Volume = 0.4f, Attack = 0.001f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 1600f },
        ])
        { Volume = 0.8f },

        new SfxPreset(BigSplash,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Sweep = 0.5f, Volume = 0.9f, Attack = 0.004f, Decay = 0.22f, Sustain = 0.25f, Hold = 0.1f, Release = 0.4f, Lowpass = 3200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 120f, Sweep = 0.5f, Volume = 0.8f, Attack = 0.002f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.06f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.25f, Delay = 0.3f, Attack = 0.08f, Decay = 0.3f, Sustain = 0f, Hold = 0f, Release = 0.2f, Highpass = 2200f },
        ])
        { Volume = 1.1f },

        new SfxPreset(GoesUnder,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1400f, Sweep = 0.5f, Volume = 0.5f, Attack = 0.02f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 800f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 260f, Sweep = 1.8f, Volume = 0.35f, Delay = 0.06f, Attack = 0.005f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.03f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 340f, Sweep = 1.8f, Volume = 0.3f, Delay = 0.17f, Attack = 0.005f, Decay = 0.06f, Sustain = 0f, Hold = 0f, Release = 0.03f },
        ])
        { Volume = 0.8f },

        new SfxPreset(Gasp,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4200f, Volume = 0.5f, Attack = 0.003f, Decay = 0.15f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 2600f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Sweep = 1.5f, Volume = 0.8f, Delay = 0.12f, Attack = 0.14f, Decay = 0.12f, Sustain = 0.5f, Hold = 0.16f, Release = 0.12f, Lowpass = 2400f, Highpass = 600f },
        ])
        { Volume = 0.9f },

        new SfxPreset(AirLow,
        [
            new SynthVoice { Wave = Waveform.Sine, Frequency = 88f, Sweep = 0.7f, Volume = 1f, Attack = 0.004f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 88f, Sweep = 0.7f, Volume = 0.9f, Delay = 0.3f, Attack = 0.004f, Decay = 0.18f, Sustain = 0f, Hold = 0f, Release = 0.05f },
        ])
        { Volume = 1f },

        // The dart pistol: a puff of gas, and the click of the breech.
        new SfxPreset(GunShot("lullaby"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3200f, Volume = 0.55f, Attack = 0.001f, Decay = 0.05f, Sustain = 0.1f, Hold = 0f, Release = 0.04f, Lowpass = 1500f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 1400f, Sweep = 0.9f, Duty = 0.3f, Volume = 0.14f, Delay = 0.05f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.006f },
        ])
        { Volume = 0.7f },

        // The Wren with its silencer on: shorter and higher than the Halden's, for a smaller gun.
        new SfxPreset(GunShot("wren9_s"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2500f, Volume = 0.55f, Attack = 0.002f, Decay = 0.024f, Sustain = 0.1f, Hold = 0f, Release = 0.025f, Lowpass = 900f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 125f, Sweep = 0.7f, Volume = 0.5f, Decay = 0.035f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3600f, Volume = 0.16f, Delay = 0.03f, Attack = 0.0005f, Decay = 0.008f, Sustain = 0f, Hold = 0f, Release = 0f, Lowpass = 2200f },
        ])
        { Volume = 0.72f },

        // The harpoon gun: rubber let go, and a shaft leaving a tube.
        new SfxPreset(GunShot("narwhal"),
        [
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 190f, Sweep = 0.55f, Volume = 0.9f, Attack = 0.001f, Decay = 0.12f, Sustain = 0.1f, Hold = 0f, Release = 0.06f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2400f, Volume = 0.6f, Attack = 0.002f, Decay = 0.07f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 1300f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 620f, Sweep = 0.94f, Duty = 0.2f, Volume = 0.16f, Delay = 0.03f, Attack = 0.001f, Decay = 0.14f, Sustain = 0f, Hold = 0f, Release = 0.06f },
        ])
        { Volume = 1f },

        // The belt-fed gun: lower and heavier than the rifle, with the belt's links rattling after each.
        new SfxPreset(GunShot("thresher"),
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 1f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3600f, Volume = 1f, Decay = 0.06f, Sustain = 0.2f, Hold = 0.01f, Release = 0.05f, Lowpass = 2300f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 84f, Sweep = 0.55f, Volume = 1f, Decay = 0.09f, Sustain = 0.1f, Hold = 0f, Release = 0.04f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 6800f, Volume = 0.25f, Delay = 0.05f, Attack = 0.0005f, Decay = 0.014f, Sustain = 0f, Hold = 0f, Release = 0.006f, Lowpass = 5000f },
        ])
        { TailSeconds = 0.35f, TailAmount = 0.4f, Volume = 1.9f },

        new SfxPreset(PulseBurst,
        [
            new SynthVoice { Wave = Waveform.Saw, Frequency = 1900f, Sweep = 0.12f, Volume = 0.45f, Attack = 0.002f, Decay = 0.4f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 3200f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 62f, Sweep = 0.7f, Volume = 1f, Attack = 0.002f, Decay = 0.3f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 8000f, Volume = 0.3f, Delay = 0.12f, Attack = 0.001f, Decay = 0.03f, Sustain = 0f, Hold = 0f, Release = 0.02f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.22f, Delay = 0.24f, Attack = 0.001f, Decay = 0.04f, Sustain = 0f, Hold = 0f, Release = 0.02f },
        ])
        { Volume = 1.2f },

        new SfxPreset(HelmetRing,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 7000f, Volume = 0.8f, Attack = 0.0005f, Decay = 0.012f, Sustain = 0f, Hold = 0f, Release = 0.004f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 1480f, Volume = 0.6f, Attack = 0.0005f, Decay = 0.32f, Sustain = 0f, Hold = 0f, Release = 0.1f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 2290f, Volume = 0.4f, Attack = 0.0005f, Decay = 0.2f, Sustain = 0f, Hold = 0f, Release = 0.08f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 3410f, Duty = 0.2f, Volume = 0.1f, Attack = 0.0005f, Decay = 0.09f, Sustain = 0f, Hold = 0f, Release = 0.04f },
        ])
        { Volume = 1.3f },

        new SfxPreset(SwordDrawn,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 5200f, Sweep = 1.6f, Volume = 0.55f, Attack = 0.06f, Decay = 0.16f, Sustain = 0f, Hold = 0f, Release = 0.05f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 2750f, Sweep = 1.1f, Volume = 0.3f, Delay = 0.14f, Attack = 0.01f, Decay = 0.35f, Sustain = 0f, Hold = 0f, Release = 0.12f },
        ])
        { Volume = 1f },

        new SfxPreset(SwordSwing,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3400f, Sweep = 0.6f, Volume = 0.8f, Attack = 0.05f, Decay = 0.13f, Sustain = 0f, Hold = 0f, Release = 0.05f, Lowpass = 2400f },
        ])
        { Volume = 1f },

        new SfxPreset(SwordsClash,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9500f, Volume = 0.9f, Attack = 0.0005f, Decay = 0.02f, Sustain = 0f, Hold = 0f, Release = 0.01f },
            new SynthVoice { Wave = Waveform.Square, Frequency = 2140f, Duty = 0.3f, Volume = 0.3f, Attack = 0.0005f, Decay = 0.22f, Sustain = 0f, Hold = 0f, Release = 0.08f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 3320f, Volume = 0.4f, Attack = 0.0005f, Decay = 0.45f, Sustain = 0f, Hold = 0f, Release = 0.15f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 130f, Sweep = 0.7f, Volume = 0.5f, Attack = 0.001f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.04f },
        ])
        { Volume = 1.3f },
    ];
}
