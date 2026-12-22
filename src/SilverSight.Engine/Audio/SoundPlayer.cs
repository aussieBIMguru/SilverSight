using Microsoft.Xna.Framework.Audio;

namespace SilverSight.Engine.Audio;

/// <summary>
/// Plays rendered sounds through MonoGame. Each sound is kept twice: clear, and muffled for when it is heard
/// through a shut door. If the machine has no sound device the player stays silent and nothing fails.
/// </summary>
public sealed class SoundPlayer : IDisposable
{
    private readonly Dictionary<string, (SoundEffect Clear, SoundEffect Muffled)> _sounds = new(StringComparer.OrdinalIgnoreCase);
    private bool _silent;

    /// <summary>True if no sound device could be used; every call then does nothing.</summary>
    public bool Silent => _silent;

    /// <summary>Sounds loaded.</summary>
    public int Count => _sounds.Count;

    /// <summary>Master level, 0 to 1.</summary>
    public float Volume { get; set; } = 0.8f;

    /// <summary>Adds a sound under a name, rendering its muffled copy too.</summary>
    public void Load(string name, short[] samples, int sampleRate = Synth.DefaultSampleRate)
    {
        if (_silent)
        {
            return;
        }

        try
        {
            SoundEffect clear = new(Synth.ToBytes(samples), sampleRate, AudioChannels.Mono);
            SoundEffect muffled = new(Synth.ToBytes(Synth.Muffle(samples, sampleRate)), sampleRate, AudioChannels.Mono);
            _sounds[name] = (clear, muffled);
        }
        catch (Exception error) when (error is NoAudioHardwareException or InvalidOperationException or DllNotFoundException)
        {
            // No device, or no audio library: carry on without sound.
            _silent = true;
            Console.WriteLine($"Sound is off: {error.Message}");
        }
    }

    /// <summary>Plays a sound once. An unknown name, or too many sounds at once, is ignored.</summary>
    /// <param name="name">The sound.</param>
    /// <param name="volume">Loudness, 0 to 1, before the master level.</param>
    /// <param name="pan">−1 hard left, 0 centre, 1 hard right.</param>
    /// <param name="muffled">Play the copy heard through a door.</param>
    /// <param name="pitch">−1 an octave down, 0 as rendered, 1 an octave up.</param>
    public void Play(string name, float volume = 1f, float pan = 0f, bool muffled = false, float pitch = 0f)
    {
        if (_silent || volume <= 0.005f || !_sounds.TryGetValue(name, out (SoundEffect Clear, SoundEffect Muffled) sound))
        {
            return;
        }

        try
        {
            (muffled ? sound.Muffled : sound.Clear).Play(
                Math.Clamp(volume * Volume, 0f, 1f), Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
        }
        catch (Exception error) when (error is InstancePlayLimitException or NoAudioHardwareException or InvalidOperationException)
        {
            // Too many at once, or the device went away: drop this one.
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach ((SoundEffect clear, SoundEffect muffled) in _sounds.Values)
        {
            clear.Dispose();
            muffled.Dispose();
        }

        _sounds.Clear();
    }
}
