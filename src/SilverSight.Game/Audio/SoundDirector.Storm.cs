using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;

namespace SilverSight.Game.Audio;

// A storm's sounds (SHIPYARD): rain on everything while you are out in it, a dry crack with each flash,
// and the thunder that follows it, which is what the player counts to and fires under.
public static partial class Sounds
{
    /// <summary>Rain on concrete and steel. A loop.</summary>
    public const string Rain = "loop_rain";

    /// <summary>Lightning near enough to hear: a short dry tearing crack.</summary>
    public const string LightningCrack = "lightning_crack";

    /// <summary>
    /// A roll of thunder, as long as a storm's thunder lasts (<see cref="Sim.World.StormDef.ThunderSeconds"/>):
    /// a clap, then a rumble that holds for exactly that long and stops.
    /// </summary>
    public const string Thunder = "thunder";

    /// <summary>A blizzard's wind rising to a howl over a few seconds, before a whiteout.</summary>
    public const string WindGust = "wind_gust";

    /// <summary>The rain's loop.</summary>
    public static LoopPreset RainLoop { get; } = new(Rain, 4f) { Noise = 0.6f, NoiseLowpass = 5200f, Swells = 3, SwellDepth = 0.18f, Volume = 0.5f };

    /// <summary>The storm's two sounds. First guesses, like every sound until it has been heard.</summary>
    public static IReadOnlyList<SfxPreset> Storm { get; } =
    [
        new SfxPreset(LightningCrack,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 9000f, Volume = 0.5f, Attack = 0.001f, Decay = 0.05f, Sustain = 0.2f, Hold = 0.08f, Release = 0.2f, Lowpass = 7000f },
            new SynthVoice { Wave = Waveform.Noise, Frequency = 3000f, Volume = 0.3f, Delay = 0.06f, Attack = 0.002f, Decay = 0.1f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 2500f },
        ])
        { Volume = 0.35f },

        new SfxPreset(Thunder,
        [
            // The clap that opens it: bright enough to be heard over rain and music on small speakers.
            new SynthVoice { Wave = Waveform.Noise, Frequency = 4000f, Volume = 1f, Attack = 0.003f, Decay = 0.18f, Sustain = 0.35f, Hold = 0.15f, Release = 0.25f, Lowpass = 2400f },

            // The roll: a mid rumble that holds for the whole window and then stops short, so that the
            // end of the sound is the end of the cover.
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1400f, Volume = 1f, Attack = 0.02f, Decay = 0.3f, Sustain = 0.75f, Hold = 1f, Release = 0.3f, Lowpass = 700f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 52f, Volume = 0.55f, Attack = 0.01f, Decay = 0.3f, Sustain = 0.7f, Hold = 1f, Release = 0.3f, VibratoRate = 11f, VibratoDepth = 0.35f, Lowpass = 420f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 62f, Sweep = 0.6f, Volume = 0.9f, Attack = 0.005f, Decay = 0.4f, Sustain = 0.6f, Hold = 0.9f, Release = 0.3f },
        ])
        { Volume = 1f },

        // A blizzard's gust (SUMMIT): the wind heard rising before a whiteout closes in.
        new SfxPreset(WindGust,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 2600f, Volume = 0.9f, Attack = 1.4f, Decay = 0.3f, Sustain = 0.8f, Hold = 0.8f, Release = 1.2f, Lowpass = 1100f },
            new SynthVoice { Wave = Waveform.Sine, Frequency = 420f, Sweep = 1.6f, Volume = 0.12f, Attack = 1.2f, Decay = 0.3f, Sustain = 0.7f, Hold = 0.8f, Release = 1.2f, VibratoRate = 3f, VibratoDepth = 0.06f },
        ])
        { Volume = 0.8f },
    ];
}

public sealed partial class SoundDirector
{
    /// <summary>
    /// How loud the rain is under the open sky, and each of the storm's sounds. The rain was 0.34 and
    /// drowned the rest (Gavin, 24 Dec 2026: "rain is way too loud, needs to be like at least half as loud").
    /// </summary>
    public const float RainVolume = 0.1f;

    /// <inheritdoc cref="RainVolume"/>
    public const float ThunderVolume = 1f;

    /// <inheritdoc cref="RainVolume"/>
    public const float CrackVolume = 0.5f;

    /// <summary>How loud a blizzard's gust is, and how many times louder the wind blows at the full of a whiteout. First guesses.</summary>
    public const float GustVolume = 0.7f, WhiteoutWindScale = 2.4f;

    /// <summary>How loud the storm is under a roof, one doorway in and deeper than that, against the open air. First guesses.</summary>
    public const float StormNextDoor = 0.8f, StormIndoors = 0.6f;

    private float _rain;

    /// <summary>How loud lightning and thunder are for somebody with so much of the open air about them (<see cref="OpenAir"/>), and whether it comes through a roof (Gavin, of SIEGE).</summary>
    public static (float Share, bool Muffled) StormFrom(float air) => air >= 1f ? (1f, false) : (air > 0f ? StormNextDoor : StormIndoors, true);

    private void LoadStorm()
    {
        foreach (SfxPreset preset in Sounds.Storm)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        _player.LoadLoop(Sounds.Rain, LoopSynth.Render(Sounds.RainLoop));
    }

    /// <summary>The crack of each flash and the thunder after it, from what the sim reported.</summary>
    private void ApplyStormEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            if (simEvent.Kind is SimEventKind.Lightning or SimEventKind.Thunder)
            {
                (string sound, float volume) = simEvent.Kind == SimEventKind.Thunder ? (Sounds.Thunder, ThunderVolume) : (Sounds.LightningCrack, CrackVolume);
                (float share, bool muffled) = StormFrom(OpenAir(sim.Level, sim.Level.FindRoom(sim.Player.Eye, sim.Player.Room)));
                _player.Play(sound, volume * share, muffled: muffled);
            }
            else if (simEvent.Kind == SimEventKind.WhiteoutWarned)
            {
                _player.Play(Sounds.WindGust, GustVolume);
            }
        }
    }

    /// <summary>The rain: all of it under the sky, some of it one doorway in, none of it deeper inside.</summary>
    private void UpdateStorm(GameSim sim, float frameSeconds)
    {
        bool raining = sim.Level.Def.Storm is { Rain: true };
        float air = raining ? OpenAir(sim.Level, sim.Level.FindRoom(sim.Player.Eye, sim.Player.Room)) : 0f;
        _rain += (air * RainVolume - _rain) * (1f - MathF.Exp(-LoopEase * frameSeconds));
        _player.SetLoop(Sounds.Rain, _rain * _duck);
    }

    private void HushStorm()
    {
        _rain = 0f;
        _player.SetLoop(Sounds.Rain, 0f);
    }
}
