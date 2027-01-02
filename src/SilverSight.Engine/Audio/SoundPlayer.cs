using Microsoft.Xna.Framework.Audio;

namespace SilverSight.Engine.Audio;

/// <summary>
/// Plays rendered sounds through MonoGame. Each sound is kept twice: clear, and muffled for when it is heard
/// through a shut door. If the machine has no sound device the player stays silent and nothing fails.
/// </summary>
public sealed class SoundPlayer : IDisposable
{
    private readonly Dictionary<string, (SoundEffect Clear, SoundEffect Muffled)> _sounds = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, (SoundEffect Effect, SoundEffectInstance Voice)> _loops = new(StringComparer.OrdinalIgnoreCase);
    private bool _silent;

    /// <summary>True if no sound device could be used; every call then does nothing.</summary>
    public bool Silent => _silent;

    /// <summary>Sounds loaded.</summary>
    public int Count => _sounds.Count;

    /// <summary>Whether a sound of this name is loaded: a voice clip may or may not have been made.</summary>
    public bool Has(string name) => _sounds.ContainsKey(name);

    /// <summary>How long a loaded sound lasts, in seconds; 0 for one that is not loaded (or with no sound device).</summary>
    public float SecondsOf(string name) =>
        !_silent && _sounds.TryGetValue(name, out (SoundEffect Clear, SoundEffect Muffled) sound) ? (float)sound.Clear.Duration.TotalSeconds : 0f;

    /// <summary>Master level, 0 to 1.</summary>
    public float Volume { get; set; } = 0.8f;

    /// <summary>
    /// What the names of the sounds that are music begin with; null if none is told apart. Those are levelled
    /// by <see cref="MusicVolume"/>, everything else by <see cref="EffectsVolume"/>.
    /// </summary>
    public string? MusicPrefix { get; set; }

    /// <summary>The level of music, 0 to 1, under the master level: the player's setting.</summary>
    public float MusicVolume { get; set; } = 1f;

    /// <summary>The level of every sound that is not music, 0 to 1, under the master level: the player's setting.</summary>
    public float EffectsVolume { get; set; } = 1f;

    /// <summary>What a sound's own loudness is multiplied by: the master level and the level of its kind.</summary>
    public float GainOf(string name) =>
        Volume * (MusicPrefix is string prefix && name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) ? MusicVolume : EffectsVolume);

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
        float level = Math.Clamp(volume * GainOf(name), 0f, 1f);
        if (_silent || volume <= 0.005f || level <= 0f || !_sounds.TryGetValue(name, out (SoundEffect Clear, SoundEffect Muffled) sound))
        {
            return;
        }

        try
        {
            (muffled ? sound.Muffled : sound.Clear).Play(level, Math.Clamp(pitch, -1f, 1f), Math.Clamp(pan, -1f, 1f));
        }
        catch (Exception error) when (error is InstancePlayLimitException or NoAudioHardwareException or InvalidOperationException)
        {
            // Too many at once, or the device went away: drop this one.
        }
    }

    private SoundEffectInstance? _speech;

    /// <summary>The speech last asked for (<see cref="PlaySpeech"/>) and not cut off since, whether or not there was a device or a clip to hear it by; null for none.</summary>
    public string? Speech { get; private set; }

    /// <summary>Plays a sound once, as <see cref="Play"/> does, but so that <see cref="CutSpeech"/> can stop it. One at a time: a new one stops the last.</summary>
    public void PlaySpeech(string name, float volume, float pan = 0f, float pitch = 0f)
    {
        CutSpeech();
        Speech = name;
        _speech = Started(name, volume, pan, pitch);
    }

    /// <summary>Stops what <see cref="PlaySpeech"/> started, if it is still going.</summary>
    public void CutSpeech()
    {
        End(_speech);
        _speech = null;
        Speech = null;
    }

    private SoundEffectInstance? _talk;

    /// <summary>Talk going on in the room, which <see cref="PlaySpeech"/> doesn't stop and <see cref="CutTalk"/> does; null for none. As <see cref="Speech"/>, whether or not it can be heard.</summary>
    public string? Talk { get; private set; }

    /// <summary>Plays a sound once, as <see cref="PlaySpeech"/> does, but behind it: the radio is heard over it. One at a time.</summary>
    public void PlayTalk(string name, float volume, float pan = 0f, float pitch = 0f)
    {
        CutTalk();
        Talk = name;
        _talk = Started(name, volume, pan, pitch);
    }

    /// <summary>Stops what <see cref="PlayTalk"/> started, if it is still going.</summary>
    public void CutTalk()
    {
        End(_talk);
        _talk = null;
        Talk = null;
    }

    /// <summary>A sound begun in such a way that it can be stopped, or null if it can't be played.</summary>
    private SoundEffectInstance? Started(string name, float volume, float pan, float pitch)
    {
        float level = Math.Clamp(volume * GainOf(name), 0f, 1f);
        if (_silent || level <= 0f || !_sounds.TryGetValue(name, out (SoundEffect Clear, SoundEffect Muffled) sound))
        {
            return null;
        }

        SoundEffectInstance? started = null;
        try
        {
            started = sound.Clear.CreateInstance();
            started.Volume = level;
            started.Pan = Math.Clamp(pan, -1f, 1f);
            started.Pitch = Math.Clamp(pitch, -1f, 1f);
            started.Play();
        }
        catch (Exception error) when (error is InstancePlayLimitException or NoAudioHardwareException or InvalidOperationException)
        {
            // Too many at once, or the device went away: drop this one.
        }

        return started;
    }

    private static void End(SoundEffectInstance? sound)
    {
        try
        {
            sound?.Stop();
            sound?.Dispose();
        }
        catch (Exception error) when (error is NoAudioHardwareException or InvalidOperationException)
        {
            // The device went away: carry on without it.
        }
    }

    /// <summary>
    /// Adds a background loop under a name. It makes no sound until <see cref="SetLoop"/> gives it a level.
    /// With <paramref name="looped"/> false it is a track that plays once and can be stopped: a piece of music.
    /// </summary>
    public void LoadLoop(string name, short[] samples, int sampleRate = Synth.DefaultSampleRate, bool looped = true)
    {
        if (_silent)
        {
            return;
        }

        try
        {
            SoundEffect effect = new(Synth.ToBytes(samples), sampleRate, AudioChannels.Mono);
            SoundEffectInstance voice = effect.CreateInstance();
            voice.IsLooped = looped;
            voice.Volume = 0f;
            _loops[name] = (effect, voice);
        }
        catch (Exception error) when (error is NoAudioHardwareException or InvalidOperationException or DllNotFoundException)
        {
            _silent = true;
            Console.WriteLine($"Sound is off: {error.Message}");
        }
    }

    /// <summary>
    /// Sets how loud a background loop is, 0 to 1 before the master level. It starts when first given a
    /// level and pauses at none, so a silent loop costs nothing.
    /// </summary>
    /// <param name="name">The loop.</param>
    /// <param name="volume">Its level.</param>
    /// <param name="keepRunning">Keep it playing, silently, at no level: for two loops that must stay in step with each other.</param>
    public void SetLoop(string name, float volume, bool keepRunning = false)
    {
        if (_silent || !_loops.TryGetValue(name, out (SoundEffect Effect, SoundEffectInstance Voice) loop))
        {
            return;
        }

        try
        {
            float level = Math.Clamp(volume * GainOf(name), 0f, 1f);
            if (level <= 0.003f && keepRunning && loop.Voice.State == SoundState.Playing)
            {
                loop.Voice.Volume = 0f;
                return;
            }

            if (level <= 0.003f)
            {
                if (loop.Voice.State == SoundState.Playing)
                {
                    loop.Voice.Pause();
                }

                return;
            }

            loop.Voice.Volume = level;
            if (loop.Voice.State != SoundState.Playing)
            {
                loop.Voice.Play();
            }
        }
        catch (Exception error) when (error is InstancePlayLimitException or NoAudioHardwareException or InvalidOperationException)
        {
            // The device went away: carry on without it.
        }
    }

    /// <summary>Plays a loop or a track from its beginning at a level, 0 to 1 before the master level.</summary>
    public void Restart(string name, float volume)
    {
        if (_silent || !_loops.TryGetValue(name, out (SoundEffect Effect, SoundEffectInstance Voice) loop))
        {
            return;
        }

        try
        {
            loop.Voice.Stop();
            loop.Voice.Volume = Math.Clamp(volume * GainOf(name), 0f, 1f);
            loop.Voice.Play();
        }
        catch (Exception error) when (error is InstancePlayLimitException or NoAudioHardwareException or InvalidOperationException)
        {
            // The device went away: carry on without it.
        }
    }

    /// <summary>Stops a loop or a track where it is; the next <see cref="Restart"/> or <see cref="SetLoop"/> begins it again from the start.</summary>
    public void Stop(string name)
    {
        if (_silent || !_loops.TryGetValue(name, out (SoundEffect Effect, SoundEffectInstance Voice) loop))
        {
            return;
        }

        try
        {
            loop.Voice.Stop();
        }
        catch (Exception error) when (error is NoAudioHardwareException or InvalidOperationException)
        {
            // The device went away: carry on without it.
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        CutSpeech();
        foreach ((SoundEffect effect, SoundEffectInstance voice) in _loops.Values)
        {
            voice.Dispose();
            effect.Dispose();
        }

        _loops.Clear();
        foreach ((SoundEffect clear, SoundEffect muffled) in _sounds.Values)
        {
            clear.Dispose();
            muffled.Dispose();
        }

        _sounds.Clear();
    }
}
