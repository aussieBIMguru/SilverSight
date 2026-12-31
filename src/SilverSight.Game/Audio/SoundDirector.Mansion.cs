using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;

namespace SilverSight.Game.Audio;

// What MANSION is heard by (R49): its dogs. They belong to the rules, not the level.
public static partial class Sounds
{
    /// <summary>A dog on a trail: two barks, close together.</summary>
    public const string DogBark = "dog_bark";

    /// <summary>A dog with a biscuit.</summary>
    public const string DogEats = "dog_eats";

    /// <summary>Somebody turning over in bed: the covers, and half a word.</summary>
    public const string Stirs = "sleeper_stirs";

    /// <summary>The dogs, and whoever is asleep. First guesses, like every sound until it has been heard.</summary>
    public static IReadOnlyList<SfxPreset> Mansion { get; } =
    [
        new SfxPreset(DogBark, [.. Woof(0f, 1f), .. Woof(0.27f, 0.92f)]) { Volume = 1.25f, TailSeconds = 0.35f, TailAmount = 0.25f },
        new SfxPreset(DogEats, [.. Enumerable.Range(0, 6).Select(static i => new SynthVoice
        {
            Wave = Waveform.Noise, Frequency = 2600f - i % 2 * 700f, Volume = 0.6f, Delay = i * 0.19f, Attack = 0.002f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 2100f, Drive = 1.5f,
        })])
        { Volume = 0.8f },
        new SfxPreset(Stirs,
        [
            new SynthVoice { Wave = Waveform.Noise, Frequency = 1500f, Volume = 0.4f, Attack = 0.12f, Decay = 0.3f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 1100f },
            new SynthVoice { Wave = Waveform.Saw, Frequency = 128f, Sweep = 0.75f, Volume = 0.45f, Delay = 0.3f, Attack = 0.07f, Decay = 0.32f, Sustain = 0f, Hold = 0f, Release = 0.1f, Lowpass = 480f },
        ]) { Volume = 0.9f, TailSeconds = 0.2f, TailAmount = 0.1f },
    ];

    /// <summary>One bark: a rough low voice that jumps up and falls, with breath at the front of it.</summary>
    private static IEnumerable<SynthVoice> Woof(float at, float pitch)
    {
        yield return new SynthVoice { Wave = Waveform.Saw, Frequency = 330f * pitch, Sweep = 0.5f, Volume = 0.8f, Delay = at, Attack = 0.008f, Decay = 0.11f, Sustain = 0.15f, Hold = 0.01f, Release = 0.05f, Lowpass = 1300f, Drive = 3f };
        yield return new SynthVoice { Wave = Waveform.Square, Frequency = 168f * pitch, Sweep = 0.6f, Volume = 0.5f, Delay = at, Attack = 0.006f, Decay = 0.12f, Sustain = 0.1f, Hold = 0f, Release = 0.05f, Lowpass = 800f, Drive = 2f };
        yield return new SynthVoice { Wave = Waveform.Noise, Frequency = 1700f, Volume = 0.55f, Delay = at, Attack = 0.003f, Decay = 0.08f, Sustain = 0f, Hold = 0f, Release = 0.04f, Lowpass = 1600f };
    }
}

public sealed partial class SoundDirector
{
    /// <summary>How far a bark and a biscuit are heard, in metres. First guesses.</summary>
    public const float BarkMetres = 60f, EatsMetres = 14f, StirsMetres = 12f;

    private void LoadMansion()
    {
        foreach (SfxPreset preset in Sounds.Mansion)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }
    }

    private void ApplyMansionEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            (string? sound, float metres) = simEvent.Kind switch
            {
                SimEventKind.DogBarked => (Sounds.DogBark, BarkMetres), SimEventKind.DogFed => (Sounds.DogEats, EatsMetres), SimEventKind.SleeperStirred => (Sounds.Stirs, StirsMetres), _ => ((string?)null, 0f),
            };
            if (sound is not null)
            {
                // The second dog has a deeper voice than the first.
                Placed(sim, sound, simEvent.Position, metres, pitch: simEvent.Kind != SimEventKind.SleeperStirred && simEvent.Subject % 2 == 1 ? -0.18f : 0f);
            }
        }
    }
}
