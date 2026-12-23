using SilverSight.Engine.Audio;
using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Audio;

/// <summary>How a sound should be played for a listener.</summary>
/// <param name="Volume">Loudness, 0 to 1.</param>
/// <param name="Pan">−1 hard left to 1 hard right.</param>
/// <param name="Muffled">Whether it comes through a shut door.</param>
public readonly record struct SoundPlacement(float Volume, float Pan, bool Muffled);

/// <summary>
/// Turns the sim's events into sound (BRIEF §12). The player's own gun is played straight; everything else
/// is placed: quieter with distance along the route sound takes through the rooms, panned to where it comes
/// from, and muffled through a shut door. The same route guards will hear by.
/// </summary>
public sealed partial class SoundDirector : IDisposable
{
    /// <summary>How far each kind of sound carries in the open, in metres. First guesses.</summary>
    public const float ImpactMetres = 22f;

    /// <summary>How far a door is heard.</summary>
    public const float DoorMetres = 16f;

    /// <summary>How far a button, a breaking lamp or a falling body is heard.</summary>
    public const float SmallSoundMetres = 14f;

    /// <summary>How far the dent in an alarm button is heard, and how much lower each one after the first is played (−1 is an octave).</summary>
    public const float DentMetres = 30f;

    /// <inheritdoc cref="DentMetres"/>
    public const float DentPitchPerHit = -0.3f;

    /// <summary>How far to one side a sound can be placed, 0 to 1. Short of 1 so nothing is in one ear only.</summary>
    public const float WidestPan = 0.8f;

    /// <summary>Landing speed, in metres a second, at which a landing is at full volume.</summary>
    private const float HardLanding = 9f;

    private readonly SoundPlayer _player = new();

    /// <summary>Renders every sound. Takes a moment; done once at start-up.</summary>
    public SoundDirector()
    {
        foreach (SfxPreset preset in Sounds.All)
        {
            _player.Load(preset.Name, Synth.Render(preset));
        }

        foreach (LoopPreset loop in Sounds.Loops)
        {
            _player.LoadLoop(loop.Name, LoopSynth.Render(loop));
        }

        // Music is not a short effect: it is loaded beside them, not among them.
        _player.Load(Music.TitleChord, Synth.Render(Music.TitlePreset));
        _player.LoadLoop(Music.Intro, Music.RenderIntro(), looped: false);
        _player.LoadLoop(Music.Desk, Music.RenderDesk());
    }

    /// <summary>How loud the music is beside everything else, 0 to 1. First guesses.</summary>
    public const float IntroVolume = 0.7f;

    /// <inheritdoc cref="IntroVolume"/>
    public const float DeskVolume = 0.45f;

    /// <summary>How far a cry carries, in metres: further than a body falling, nearer than a shout.</summary>
    public const float CryMetres = 24f;

    /// <summary>How loud your own round landing is at your ear, 0 to 1.</summary>
    public const float HitMarkVolume = 0.6f;

    /// <summary>How much higher a woman's cries are played (1 is an octave), and how far apart men's voices are spread.</summary>
    public const float WomanPitch = 0.45f;

    /// <inheritdoc cref="WomanPitch"/>
    public const float VoiceSpread = 0.07f;

    private int _cries;
    private int _hurts;
    private float _desk;

    /// <summary>A sound of the desk: a page, a stamp. Played straight, at your ear.</summary>
    public void Ui(string sound, float volume = 1f, float pitch = 0f) => _player.Play(sound, volume, pitch: pitch);

    /// <summary>Starts the theme from its first beat, or stops it where it is.</summary>
    public void Intro(bool playing)
    {
        if (playing)
        {
            _player.Restart(Music.Intro, IntroVolume);
        }
        else
        {
            _player.Stop(Music.Intro);
        }
    }

    /// <summary>Brings the desk's loop up or lets it down, a little each frame.</summary>
    public void Desk(bool wanted, float frameSeconds)
    {
        _desk = Math.Clamp(_desk + (wanted ? 1f : -1f) * frameSeconds * 1.5f, 0f, 1f);
        _player.SetLoop(Music.Desk, _desk * DeskVolume);
    }

    /// <summary>Stops the sound of the place: wind, sea, hum and the alarm. For when a mission is left for the desk.</summary>
    public void Hush()
    {
        Reset();
        _wind = _sea = _hum = 0f;
        _player.SetLoop(Sounds.Wind, 0f);
        _player.SetLoop(Sounds.Sea, 0f);
        _player.SetLoop(Sounds.Hum, 0f);
    }

    /// <summary>
    /// Whether a figure has a voice, and how its cries are pitched: every man a little different, a woman
    /// higher. Practice targets and the drill hall's dummies have none.
    /// </summary>
    public static bool VoiceOf(Level level, int figure, out float pitch)
    {
        pitch = 0f;
        if (figure < 0 || figure >= level.Figures.Count)
        {
            return false;
        }

        FigureDef def = level.Figures[figure].Def;
        bool woman = def.Outfit.Contains("woman", StringComparison.OrdinalIgnoreCase) || def.Outfit.Contains("dress", StringComparison.OrdinalIgnoreCase);
        pitch = woman ? WomanPitch : (figure * 7 % 5 - 2) * VoiceSpread;
        return def.Role != FigureRole.None || def.Guard is { Dummy: false };
    }

    private void Cried(GameSim sim, string sound, int figure, N.Vector3 position)
    {
        if (VoiceOf(sim.Level, figure, out float pitch))
        {
            Placed(sim, sound, position + N.Vector3.UnitY * 1.5f, CryMetres, pitch: pitch);
        }
    }

    /// <summary>The player underneath, for its master level and whether it is silent.</summary>
    public SoundPlayer Player => _player;

    /// <summary>Plays a sound for each thing the sim reported since last time.</summary>
    public void ApplyEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.ShotFired:
                    if (simEvent.Detail >= 0 && simEvent.Detail < sim.Weapons.Slots.Count)
                    {
                        // The shot, and then the room's answer to it. A silenced gun gets none.
                        string shot = Sounds.GunShot(sim.Weapons.Slots[simEvent.Detail].Definition.Id);
                        _player.Play(shot);
                        AddEcho(sim, shot, sim.Weapons.Slots[simEvent.Detail].Definition.NoiseMetres);
                    }

                    break;

                case SimEventKind.Footstep:
                    // Your own feet: quiet at a walk, plain at a run, never quite the same twice.
                    _footfalls++;
                    _player.Play(Sounds.Footstep((SurfaceKind)simEvent.Detail), 0.2f + 0.4f * simEvent.Amount, pitch: (_footfalls % 3 - 1) * 0.06f);
                    break;

                case SimEventKind.GrenadePin:
                    _player.Play(Sounds.GrenadePin);
                    break;

                case SimEventKind.Thrown:
                    Placed(sim, Sounds.MeleeSwing, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.ThrownLanded:
                    Placed(sim, Sounds.Clink, simEvent.Position, ImpactMetres, Math.Clamp(simEvent.Amount / 8f, 0.3f, 1f));
                    break;

                case SimEventKind.BulletHit:
                    Placed(sim, Sounds.Impact((SurfaceKind)simEvent.Detail), simEvent.Position, ImpactMetres);

                    // A round landing on somebody is also heard at your own ear, so a hit is known at any range.
                    if (simEvent.Subject >= 0 && (SurfaceKind)simEvent.Detail == SurfaceKind.Flesh)
                    {
                        _player.Play(Sounds.HitMark, HitMarkVolume);
                    }

                    break;

                case SimEventKind.DryFire:
                    _player.Play(Sounds.DryFire, 0.8f);
                    break;

                case SimEventKind.ReloadStarted:
                    _player.Play(Sounds.ReloadStart, 0.8f);
                    break;

                case SimEventKind.ReloadClicked:
                    _player.Play(Sounds.ReloadClick, 0.9f);
                    break;

                case SimEventKind.WeaponSwitched:
                    _player.Play(Sounds.WeaponSwitch, 0.7f);
                    break;

                case SimEventKind.DoorOpening or SimEventKind.DoorClosing:
                    Placed(sim, Sounds.DoorMove, simEvent.Position, DoorMetres);
                    break;

                case SimEventKind.DoorOpened or SimEventKind.DoorClosed:
                    Placed(sim, Sounds.DoorStop, simEvent.Position, DoorMetres);
                    break;

                case SimEventKind.ButtonPressed:
                    Placed(sim, Sounds.Button, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.LampBroken:
                    Placed(sim, Sounds.LampBreak, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.FigureDown or SimEventKind.FigureKnockedOut:
                    Placed(sim, Sounds.BodyFall, simEvent.Position, SmallSoundMetres);
                    Cried(sim, simEvent.Kind == SimEventKind.FigureDown ? Sounds.DeathOf(_cries++) : Sounds.KnockOutOf(_cries++), simEvent.Subject, simEvent.Position);
                    break;

                case SimEventKind.MeleeSwing:
                    _player.Play(Sounds.MeleeSwing, 0.8f);
                    break;

                case SimEventKind.MeleeHit:
                    // On a person, the whack at full volume; on a wall or a crate, a quieter knock.
                    // The knife (Amount 1) cuts instead.
                    if (simEvent.Subject >= 0)
                    {
                        Placed(sim, simEvent.Amount >= 1f ? Sounds.KnifeCut : Sounds.MeleeWhack, simEvent.Position, SmallSoundMetres);
                    }
                    else if (simEvent.Amount >= 1f)
                    {
                        _player.Play(Sounds.Clink, 0.6f);
                    }
                    else
                    {
                        _player.Play(Sounds.MeleeThud, 0.7f);
                    }

                    break;

                case SimEventKind.PlayerHurt:
                    // The punch of it, louder for a bigger hit, and your own voice, never the same twice running.
                    _player.Play(Sounds.HitTaken, Math.Clamp(simEvent.Amount / 20f, 0.5f, 1f));
                    _player.Play(Sounds.HurtOf(_hurts++), 0.9f);
                    break;

                case SimEventKind.Landed:
                    _player.Play(Sounds.Land, Math.Clamp(simEvent.Amount / HardLanding, 0.25f, 1f));
                    break;

                case SimEventKind.FigureFlinched:
                    // Hit and still up. A man going down makes his last noise instead, in FigureDown.
                    if (simEvent.Subject >= 0 && simEvent.Subject < sim.Figures.States.Count && !sim.Figures.States[simEvent.Subject].IsDown)
                    {
                        Cried(sim, Sounds.GruntOf(_cries++), simEvent.Subject, simEvent.Position);
                    }

                    break;

                case SimEventKind.GunDropped:
                    Placed(sim, Sounds.GunClatter, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.GunPickedUp:
                    _player.Play(Sounds.ReloadClick, 0.9f);
                    break;

                case SimEventKind.GunRetrieved:
                    Placed(sim, Sounds.ReloadClick, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.AlarmRaised:
                    _alarmAt = simEvent.Position;
                    _alarmOn = true;
                    _alarmIn = 0f;
                    break;

                case SimEventKind.AlarmStopped:
                    _alarmOn = false;
                    break;

                case SimEventKind.GuardFired:
                    // The same guns as yours, heard from where he stands.
                    Placed(sim, Sounds.GunShot(simEvent.Detail == 1 ? "kolt_varga_74" : "wren9"), simEvent.Position, GuardGunMetres);
                    break;

                case SimEventKind.GuardReloading:
                    Placed(sim, Sounds.ReloadStart, simEvent.Position + N.Vector3.UnitY * 1.3f, SmallSoundMetres);
                    break;

                case SimEventKind.GuardReloaded:
                    Placed(sim, Sounds.ReloadClick, simEvent.Position + N.Vector3.UnitY * 1.3f, SmallSoundMetres);
                    break;

                case SimEventKind.AlarmButtonBroken:
                    Placed(sim, Sounds.LampBreak, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.AlarmButtonHit:
                    // Dented but working: a clank on top of the bullet's own strike, lower at each hit, so
                    // you can hear it giving way.
                    Placed(sim, Sounds.Dent, simEvent.Position, DentMetres, pitch: DentPitchPerHit * (simEvent.Amount - 1f));
                    break;

                case SimEventKind.ItemPickedUp:
                    _player.Play(Sounds.PickUp, 0.9f);
                    break;

                case SimEventKind.DeviceUsed or SimEventKind.DecoderBeep or SimEventKind.CameraJammed:
                    Placed(sim, Sounds.Beep, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.Refused:
                    _player.Play(Sounds.Refused, 0.8f);
                    break;

                case SimEventKind.DeviceBroken or SimEventKind.GlassBroken or SimEventKind.SpotlightBroken:
                    Placed(sim, Sounds.GlassBreak, simEvent.Position, ImpactMetres);
                    break;

                case SimEventKind.Explosion:
                    Placed(sim, Sounds.Explosion, simEvent.Position, ExplosionMetres);
                    break;

                case SimEventKind.SafeTick:
                    _player.Play(simEvent.Detail == 1 ? Sounds.SafeClick : Sounds.SafeTick);
                    break;

                case SimEventKind.SafeNumberSet:
                    _player.Play(Sounds.SafeSet);
                    break;

                case SimEventKind.LaserTripped:
                    _player.Play(Sounds.LaserTrip);
                    break;

                case SimEventKind.GadgetPlanted:
                    _player.Play(Sounds.Plant);
                    break;
            }
        }

        // What guards say: a murmur where they stand. Two voices take turns by who is speaking.
        foreach (SpokenLine line in sim.Guards.Spoken)
        {
            string voice = line.Shout ? Sounds.VoiceShout : line.Guard % 2 == 0 ? Sounds.VoiceLow : Sounds.VoiceHigh;
            Placed(sim, voice, line.Position, line.Shout ? ShoutMetres : TalkMetres);
        }
    }

    /// <summary>How far an explosion is heard, in metres.</summary>
    public const float ExplosionMetres = 120f;

    /// <summary>How far a guard's gunfire is heard, in metres.</summary>
    public const float GuardGunMetres = 70f;

    /// <summary>How far a guard's talk and a guard's shout are heard, in metres.</summary>
    public const float TalkMetres = 14f;

    /// <inheritdoc cref="TalkMetres"/>
    public const float ShoutMetres = 40f;

    /// <summary>How far the alarm bell is heard, and the seconds from one ring to the next.</summary>
    public const float AlarmMetres = 90f;

    /// <inheritdoc cref="AlarmMetres"/>
    public const float AlarmEverySeconds = 0.95f;

    private N.Vector3 _alarmAt;
    private bool _alarmOn;
    private float _alarmIn;

    /// <summary>
    /// Forgets everything that belonged to the sim that was playing: the alarm that was ringing, echoes on
    /// their way back, where everyone's feet were. Call it whenever the sim is replaced (a restart, another
    /// bay), or the old one's alarm rings on in the new.
    /// </summary>
    public void Reset()
    {
        _alarmOn = false;
        _alarmIn = 0f;
        Array.Clear(_echoes);
        _lastSeenAt = [];
        _walked = [];
    }

    /// <summary>True while the alarm bell is ringing, for tests of what a restart leaves behind.</summary>
    public bool AlarmRinging => _alarmOn;

    /// <summary>
    /// What goes on between events: echoes coming back, the background loops, other people's footsteps, and
    /// the alarm ringing from where it was raised for as long as it is on.
    /// </summary>
    public void Update(GameSim sim, float frameSeconds)
    {
        UpdateRoomSound(sim, frameSeconds);
        if (!_alarmOn)
        {
            return;
        }

        _alarmIn -= frameSeconds;
        if (_alarmIn <= 0f)
        {
            _alarmIn = AlarmEverySeconds;
            Placed(sim, Sounds.AlarmBell, _alarmAt, AlarmMetres);
        }
    }

    /// <summary>
    /// Works out how a sound made at a point should be played for a listener: how loud, how far to one side,
    /// and whether muffled. Pure, so it can be tested without a sound device.
    /// </summary>
    /// <param name="level">The level.</param>
    /// <param name="state">Door positions.</param>
    /// <param name="source">Where the sound is made.</param>
    /// <param name="loudnessMetres">How far it carries in the open.</param>
    /// <param name="ear">Where the listener's head is.</param>
    /// <param name="earRoom">The room the listener is in.</param>
    /// <param name="yaw">Which way the listener faces.</param>
    public static SoundPlacement Place(
        Level level, LevelState state, N.Vector3 source, float loudnessMetres, N.Vector3 ear, int earRoom, float yaw)
    {
        // A point on a wall or floor can sit on a room's boundary; nudge towards the listener to find its room.
        N.Vector3 towardsEar = ear - source;
        N.Vector3 inside = towardsEar.LengthSquared() > 1e-6f ? source + N.Vector3.Normalize(towardsEar) * 0.05f : source;
        int sourceRoom = level.FindRoom(inside, earRoom);
        HeardSound heard = SoundPaths.Heard(level, state, source, sourceRoom, loudnessMetres, ear, earRoom);
        if (heard.Strength <= 0f)
        {
            return default;
        }

        // Pan by where it seems to come from: the source, or the opening it came through.
        N.Vector3 direction = heard.From - ear;
        N.Vector2 flat = new(direction.X, direction.Z);
        float pan = 0f;
        if (flat.LengthSquared() > 0.01f)
        {
            N.Vector3 right = Spectator.Right(yaw);
            pan = N.Vector2.Dot(N.Vector2.Normalize(flat), new N.Vector2(right.X, right.Z)) * WidestPan;
        }

        return new SoundPlacement(heard.Strength, pan, heard.Muffled);
    }

    /// <inheritdoc />
    public void Dispose() => _player.Dispose();

    private void Placed(GameSim sim, string sound, N.Vector3 position, float loudnessMetres, float scale = 1f, float pitch = 0f)
    {
        SoundPlacement placement = Place(
            sim.Level, sim.State, position, loudnessMetres, sim.Player.Eye, sim.Level.FindRoom(sim.Player.Eye, sim.Player.Room), sim.Player.Yaw);
        _player.Play(sound, placement.Volume * scale, placement.Pan, placement.Muffled, pitch);
    }
}
