using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Core;

namespace SilverSight.Game.Audio;

// What MANSION is heard by (R49): its dogs. They belong to the rules, not the level.
public static partial class Sounds
{
    /// <summary>A dog on a trail: two barks, close together.</summary>
    public const string DogBark = "dog_bark";

    /// <summary>A dog sitting by somebody who will not get up.</summary>
    public const string DogWhine = "dog_whine";

    /// <summary>A dog with a biscuit.</summary>
    public const string DogEats = "dog_eats";

    /// <summary>The dogs. First guesses, like every sound until it has been heard.</summary>
    public static IReadOnlyList<SfxPreset> Mansion { get; } =
    [
        new SfxPreset(DogBark, [.. Woof(0f, 1f), .. Woof(0.27f, 0.92f)]) { Volume = 1.25f, TailSeconds = 0.35f, TailAmount = 0.25f },
        new SfxPreset(DogWhine,
        [
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 760f, Sweep = 1.25f, Volume = 0.5f, Attack = 0.08f, Decay = 0.2f, Sustain = 0.7f, Hold = 0.18f, Release = 0.2f, VibratoRate = 9f, VibratoDepth = 0.03f, Lowpass = 2400f },
            new SynthVoice { Wave = Waveform.Triangle, Frequency = 900f, Sweep = 0.68f, Volume = 0.45f, Delay = 0.52f, Attack = 0.05f, Decay = 0.2f, Sustain = 0.6f, Hold = 0.2f, Release = 0.3f, VibratoRate = 8f, VibratoDepth = 0.04f, Lowpass = 2400f },
        ])
        { Volume = 0.7f },
        new SfxPreset(DogEats, [.. Enumerable.Range(0, 6).Select(static i => new SynthVoice
        {
            Wave = Waveform.Noise, Frequency = 2600f - i % 2 * 700f, Volume = 0.6f, Delay = i * 0.19f, Attack = 0.002f, Decay = 0.05f, Sustain = 0f, Hold = 0f, Release = 0.03f, Lowpass = 2100f, Drive = 1.5f,
        })])
        { Volume = 0.8f },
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
    /// <summary>How far a bark, a whine and a biscuit are heard, in metres. First guesses.</summary>
    public const float BarkMetres = 60f, WhineMetres = 18f, EatsMetres = 14f;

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
                SimEventKind.DogBarked => (Sounds.DogBark, BarkMetres), SimEventKind.DogWhined => (Sounds.DogWhine, WhineMetres), SimEventKind.DogFed => (Sounds.DogEats, EatsMetres), _ => ((string?)null, 0f),
            };
            if (sound is not null)
            {
                // The second dog has a deeper voice than the first.
                Placed(sim, sound, simEvent.Position, metres, pitch: simEvent.Subject % 2 == 1 ? -0.18f : 0f);
            }
        }
    }
}
