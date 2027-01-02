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

        LoadVoices();
        LoadStorm();
        LoadWorkshop();
        LoadLair();
        LoadSubway();
        LoadQuarry();
        LoadMansion();
        LoadUnderworks();
        LoadAirport();
        LoadPlane();
        LoadRetreat();
        LoadEscape();
        LoadFortress();
        LoadSurface();
        LoadHaven();
        LoadJet();

        // Music is not a short effect: it is loaded beside them, not among them.
        _player.Load(Music.TitleChord, Synth.Render(Music.TitlePreset));
        _player.LoadLoop(Music.Intro, Music.RenderIntro(), looped: false);
        _player.LoadLoop(Music.Desk, Music.RenderDesk());
        _player.LoadLoop(Music.Dossier, Music.RenderDossier());

        // Every mission's theme, from the score's own list so none can be left out, rendered side by side:
        // one after another they were most of the wait at start-up.
        foreach ((string name, short[] loop) in Music.RenderScore())
        {
            _player.LoadLoop(name, loop);
        }

        _player.LoadLoop(Sounds.DataLoop, Sounds.RenderDataLoop());
    }

    /// <summary>How loud a level's theme is, calm and with the alarm up. First guesses.</summary>
    public const float LevelVolume = 0.44f;

    /// <summary>How loud the click of the player's torch is. A first guess.</summary>
    public const float TorchClickVolume = 0.35f;

    /// <inheritdoc cref="LevelVolume"/>
    public const float TenseVolume = 0.56f;

    /// <summary>How much of the tense theme is left in between waves once a siege's last wave has come, 0 to 1. A first guess.</summary>
    public const float SiegeTension = 0.7f;

    /// <summary>How fast the theme tightens when you are found, and how slowly it lets go, per second.</summary>
    public const float TenseRise = 1.6f;

    /// <inheritdoc cref="TenseRise"/>
    public const float TenseFall = 0.16f;

    /// <summary>How loud the data loop is while files copy.</summary>
    public const float DataVolume = 0.35f;

    private bool _levelMusic;
    private float _tension;
    private float _dossier;
    private float _data;
    private float _lastCopy;
    private int _lastSelected = -1;
    private int _lastTerminal = -1;

    /// <summary>How tight the level's theme is now, 0 calm to 1 with everyone after you.</summary>
    public float Tension => _tension;

    /// <summary>The sound of a thing picked up, by what it is.</summary>
    public static string PickUpSound(ItemKind kind) => kind switch
    {
        ItemKind.Card => Sounds.PickCard,
        ItemKind.Key => Sounds.PickKey,
        ItemKind.Decoder or ItemKind.Jammer or ItemKind.Bug or ItemKind.Tracker or ItemKind.Copier or ItemKind.Charge => Sounds.PickGadget,
        ItemKind.Code or ItemKind.Quest => Sounds.PickPaper,
        ItemKind.Uniform => Sounds.PaperMove,
        ItemKind.Armour => Sounds.PickArmour,
        _ => Sounds.PickUp,
    };

    /// <summary>The sound of a device doing its job, by what it is.</summary>
    public static string DeviceSound(DeviceKind kind) => kind switch
    {
        DeviceKind.CardReader => Sounds.CardSwipe,
        DeviceKind.KeyLock => Sounds.KeyTurn,
        DeviceKind.Terminal => Sounds.TerminalDone,
        DeviceKind.BreakerBox or DeviceKind.Generator => Sounds.Breaker,
        DeviceKind.Safe => Sounds.SafeOpen,
        _ => Sounds.Beep,
    };

    /// <summary>
    /// Whether the level's theme should be the tense one: the alarm is ringing, or a guard still on his feet
    /// has spotted you. Pure, so it can be tested.
    /// </summary>
    public static bool Hunted(GameSim sim, bool alarm)
    {
        // People are talking, and the theme comes in at the full when they stop: nobody left alive in the rooms before may bring it in early (UNDERWORKS).
        if (sim.DuelScene)
        {
            return false;
        }

        if (alarm)
        {
            return true;
        }

        IReadOnlyList<GuardState> guards = sim.Guards.All;
        for (int i = 0; i < guards.Count; i++)
        {
            if (guards[i].HasSpotted && !sim.Figures.States[guards[i].Figure].IsDown)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// Whether the theme is played at the full whoever knows of you: in a lift that is being fought over, and
    /// from the objective a mission names (<see cref="MissionDef.FullMusicFrom"/>) to its end. Pure.
    /// </summary>
    public static bool WideOpen(GameSim sim) =>
        sim.Lift is LiftStage.Moving or LiftStage.Stopped
        || sim.CellsOpen
        || ActWideOpen(sim)
        || sim.TwinsFight
        || (sim.DuelBegun && !sim.DuelBeaten && Music.DuelThemeOf(sim.Level.Def.Id) is not null)
        || (sim.Level.Def.Mission?.FullMusicFrom is string from && sim.Mission.StateOf(from) == SilverSight.Sim.Missions.ObjectiveState.Done);

    /// <summary>The pair of loops that should be playing: the level's own, or its duel's from the moment its scene begins to the end, or whichever of HAVEN's or of the twins' it has come to. Pure.</summary>
    public static (string Calm, string Tense) ThemeNow(GameSim sim) =>
        ThemeOfTheAct(sim) is (string, string) act ? act
        : ThemeOfTheTwins(sim) is (string, string) twins ? twins
        : (sim.DuelScene || sim.DuelBegun) && Music.DuelThemeOf(sim.Level.Def.Id) is (string, string) duel ? duel : Music.ThemeOf(sim.Level.Def.Id);

    /// <summary>
    /// Asks for the level's theme, or for none. Asked for, it starts with the next moment of play: calm,
    /// both versions in step, one of them silent. Asked for none, it stops at once.
    /// </summary>
    public void LevelMusic(bool on)
    {
        _wantLevelMusic = on;
        if (!on && _levelMusic)
        {
            _levelMusic = false;
            _tension = 0f;
            _data = 0f;
            _player.Stop(_theme.Calm);
            _player.Stop(_theme.Tense);
            _player.SetLoop(Sounds.DataLoop, 0f);
        }
    }

    private bool _wantLevelMusic = true, _heldBreath, _duelling;

    // The pair of loops playing: the level's own theme, chosen when its music starts.
    private (string Calm, string Tense) _theme = (Music.LevelCalm, Music.LevelTense);

    /// <summary>Brings the dossier's loop up or lets it down, a little each frame.</summary>
    public void DossierMusic(bool wanted, float frameSeconds)
    {
        _dossier = Math.Clamp(_dossier + (wanted ? 1f : -1f) * frameSeconds * 1.5f, 0f, 1f);
        _player.SetLoop(Music.Dossier, MusicOn ? _dossier * DeskVolume : 0f);
    }

    /// <summary>The level's theme following the danger, a terminal's keys, and data going down the wire.</summary>
    private void UpdateMusicAndGear(GameSim sim, float frameSeconds)
    {
        if (_wantLevelMusic && !_levelMusic)
        {
            _levelMusic = true;
            _tension = 0f;
            _theme = ThemeNow(sim);
            _duelling = sim.DuelBegun || CaptureBroken(sim);
            _player.Restart(_theme.Calm, LevelVolume);
            _player.Restart(_theme.Tense, 0f);
        }

        // A duel with a theme of its own, and HAVEN's scene at gunpoint: calm from the first word, and at the full from its first note with the first shot.
        if (_levelMusic && (Music.DuelThemeOf(sim.Level.Def.Id) is not null || ThemeOfTheAct(sim) is not null || ThemeOfTheTwins(sim) is not null))
        {
            (string Calm, string Tense) wanted = ThemeNow(sim);
            bool begun = sim.DuelBegun || CaptureBroken(sim);
            if (wanted != _theme || (begun && !_duelling))
            {
                _player.Stop(_theme.Calm);
                _player.Stop(_theme.Tense);
                _theme = wanted;
                _tension = (sim.DuelBegun && !sim.DuelBeaten) || ActWideOpen(sim) ? 1f : 0f;
                _player.Restart(_theme.Calm, 0f);
                _player.Restart(_theme.Tense, 0f);
            }

            _duelling = begun;
        }

        if (_levelMusic)
        {
            bool hunted = !sim.PlayerDead && (Hunted(sim, _alarmOn) || WideOpen(sim));
            // Under siege the theme never settles all the way back: each wave that has come leaves it fuller.
            float least = sim.Level.Def.Siege is { WaveSeconds.Length: > 0 } siege && !sim.SiegeOver
                ? SiegeTension * sim.SiegeWavesOut / siege.WaveSeconds.Length
                : 0f;
            _tension = Math.Clamp(_tension + (hunted ? TenseRise : -TenseFall) * frameSeconds, least, 1f);

            // A mission's staged last moment is played in silence: the shooting has stopped, and so has the band.
            // It stands back, as the place's own loops do, while a line of the story is spoken (SoundDirector.Speech.cs).
            // So is a stand-off, from the moment he stops you until the shot; and then it comes in from its first note.
            // And so is a cell, until it opens.
            bool locked = BeforeTheBreakout(sim), holding = locked || sim.Standoff is StandoffStage.Stopped or StandoffStage.Counting or StandoffStage.Lost;
            if (_heldBreath && !holding && (sim.Standoff == StandoffStage.Broken || sim.CellsOpen))
            {
                _tension = 1f;
                _player.Restart(_theme.Calm, 0f);
                _player.Restart(_theme.Tense, TenseVolume);
            }

            _heldBreath = holding;
            float heard = MusicOn && !sim.FinaleBegun && !TakenMusic(sim) && !WirelessPlaying(sim) && !BlastHasTheAir(sim) && !holding ? MusicDuckFor(_duck) : 0f;
            if (sim.Captive && !CaptureBroken(sim) && heard > 0f)
            {
                // Already thin, and what the words are heard against: it doesn't stand back for them.
                heard = 1f;
            }

            _player.SetLoop(_theme.Calm, heard * (1f - _tension) * LevelVolume, keepRunning: true);
            _player.SetLoop(_theme.Tense, heard * _tension * TenseVolume, keepRunning: true);
        }

        // At a terminal: a key for each line of its menu passed, and the wire while it copies.
        int active = sim.Devices.Active;
        bool copying = false;
        if (active >= 0 && active < sim.Devices.Status.Count)
        {
            if (active == _lastTerminal && sim.Devices.Selected != _lastSelected)
            {
                _player.Play(Sounds.TerminalKey, 0.7f);
            }

            float copy = sim.Devices.Status[active].Copy;
            copying = copy > _lastCopy && copy < 1f;
            if (copy >= 1f && _lastCopy < 1f && _lastCopy > 0f && active == _lastTerminal)
            {
                _player.Play(Sounds.CopyDone);
            }

            _lastCopy = copy;
            _lastSelected = sim.Devices.Selected;
        }
        else
        {
            _lastCopy = 0f;
        }

        _lastTerminal = active;
        _data = Math.Clamp(_data + (copying ? 6f : -6f) * frameSeconds, 0f, 1f);
        _player.SetLoop(Sounds.DataLoop, _data * DataVolume);
    }

    /// <summary>How far one guard's voice is pitched from the next with the same voice, as a share of an octave, a step.</summary>
    public const float ClipPitchSpread = 0.025f;

    /// <summary>Whether guards and the radio speak words where there is a clip, or only murmur. The player's setting.</summary>
    public bool SpokenWords { get; set; } = true;

    /// <summary>Whether any music plays. The player's setting.</summary>
    public bool MusicOn { get; set; } = true;

    /// <summary>Spoken clips loaded: none until they have been made (<c>--make-voices</c>).</summary>
    public int VoiceClips { get; private set; }

    /// <summary>Loads whatever spoken clips there are. A missing folder or a bad file only means a murmur instead.</summary>
    private void LoadVoices()
    {
        if (Voices.FindFolder() is not string folder)
        {
            return;
        }

        try
        {
            foreach (string file in Directory.EnumerateFiles(folder, "say_*.wav"))
            {
                if (WavFile.TryRead(file, out short[] samples, out int rate, out _))
                {
                    string name = Path.GetFileNameWithoutExtension(file);
                    _player.Load(name, VoiceEffects.For(name, samples, rate), rate);
                    VoiceClips++;
                }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Couldn't read the voice clips: {error.Message}");
        }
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
    public void Ui(string sound, float volume = 1f, float pitch = 0f)
    {
        if (MusicOn || sound != Music.TitleChord)
        {
            _player.Play(sound, volume, pitch: pitch);
        }
    }

    /// <summary>Starts the theme from its first beat, or stops it where it is.</summary>
    public void Intro(bool playing)
    {
        if (playing && MusicOn)
        {
            _player.Restart(Music.Intro, IntroVolume);
        }
        else if (playing)
        {
            // Asked for, but music is off: nothing starts.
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
        _player.SetLoop(Music.Desk, MusicOn ? _desk * DeskVolume : 0f);
    }

    /// <summary>Stops the sound of the place: wind, sea, hum and the alarm. For when a mission is left for the desk.</summary>
    public void Hush()
    {
        Reset();
        LevelMusic(false);
        _wind = _sea = _hum = 0f;
        _player.SetLoop(Sounds.Wind, 0f);
        _player.SetLoop(Sounds.Sea, 0f);
        _player.SetLoop(Sounds.Hum, 0f);
        HushStorm();
        HushLair();
        HushSubway();
        HushQuarry();
        HushAirport();
        HushPlane();
        HushRetreat();
        HushEscape();
        HushFortress();
        HushWater();
        HushSurface();
        HushHaven();
        HushJet();
        HushSpeech();
        _lastWords = null;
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
        ApplyStormEvents(sim);
        ApplyWorkshopEvents(sim);
        ApplyLairEvents(sim);
        ApplyActTwoEvents(sim);
        ApplyActThreeEvents(sim);
        ApplySubwayEvents(sim);
        ApplyQuarryEvents(sim);
        ApplyMansionEvents(sim);
        ApplyUnderworksEvents(sim);
        ApplyAirportEvents(sim);
        ApplyPlaneEvents(sim);
        ApplyRetreatEvents(sim);
        ApplyEscapeEvents(sim);
        ApplyFortressEvents(sim);
        ApplySurfaceEvents(sim);
        ApplyHavenEvents(sim);
        ApplyJetEvents(sim);
        foreach (SimEvent simEvent in sim.Events)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.ShotFired:
                    if (simEvent.Detail >= 0 && simEvent.Detail < sim.Weapons.Slots.Count)
                    {
                        // The shot, and then the room's answer to it. A silenced gun gets none.
                        string shot = Sounds.GunShot(sim.Weapons.Slots[simEvent.Detail].Definition.Id);
                        float low = RunningLow(sim.Weapons.Slots[simEvent.Detail].Magazine, sim.Weapons.Slots[simEvent.Detail].Definition.MagazineSize);
                        _player.Play(shot, pitch: LastRoundsPitch * low);
                        if (low > 0f)
                        {
                            _player.Play(Sounds.LastRounds, 0.4f + 0.5f * low);
                        }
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

                case SimEventKind.TorchSwitched:
                    // The click of its switch, in the hand.
                    _player.Play(Sounds.Button, TorchClickVolume, pitch: simEvent.Amount > 0f ? 0.3f : 0.1f);
                    break;

                case SimEventKind.GogglesSwitched:
                    _player.Play(Sounds.Button, TorchClickVolume, pitch: simEvent.Amount > 0f ? 0.6f : 0.4f);
                    break;

                case SimEventKind.PowerSwitched:
                    // The whole place letting go, or taking hold again.
                    _player.Play(Sounds.DoorStop, 0.8f, pitch: simEvent.Amount > 0f ? -0.2f : -0.6f);
                    break;

                case SimEventKind.LampBroken:
                    Placed(sim, Sounds.LampBreak, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.FigureDown or SimEventKind.FigureKnockedOut:
                    SilenceFallen(sim, simEvent.Subject);
                    Placed(sim, Sounds.BodyFall, simEvent.Position, SmallSoundMetres);
                    if (!HasLastWords(sim, simEvent.Subject))
                    {
                        // Each kind takes its own turns: sharing them with the grunts, the same two or three were nearly all that was heard.
                        Cried(sim, simEvent.Kind == SimEventKind.FigureDown ? Sounds.DeathOf(_deaths++) : Sounds.KnockOutOf(_knockOuts++), simEvent.Subject, simEvent.Position);
                    }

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
                    // Whatever is in his hand; a shot with nobody's hand on it (a nest, an ambush) is a rifle's.
                    if (simEvent.Subject < 0 && simEvent.Detail == GameSim.DoorGunShot)
                    {
                        Placed(sim, Sounds.DoorGun, simEvent.Position, GuardGunMetres);
                        break;
                    }

                    string theirs = simEvent.Subject >= 0 && sim.Figures.States[simEvent.Subject].Gun is string held
                        ? held
                        : simEvent.Detail == 1 ? "kolt_varga_74" : "wren9";
                    Placed(sim, Sounds.GunShot(theirs), simEvent.Position, GuardGunMetres);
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
                    _player.Play(PickUpSound((ItemKind)simEvent.Detail), 0.9f);
                    break;

                case SimEventKind.DeviceUsed:
                    Placed(sim, DeviceSound((DeviceKind)simEvent.Detail), simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.DecoderBeep:
                    Placed(sim, Sounds.DecoderChirp, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.LureWhistle:
                    Placed(sim, Sounds.LureWhistle, simEvent.Position, ImpactMetres);
                    break;

                case SimEventKind.FinaleBegan:
                    // The shooting has stopped: birds.
                    _player.Play(Sounds.Birds, 0.85f);
                    break;

                case SimEventKind.FinaleTurned:
                    // Guns brought up, all round.
                    _player.Play(Sounds.ReloadClick, 0.9f);
                    break;

                case SimEventKind.LureChirp:
                    Placed(sim, Sounds.LureChirp, simEvent.Position, ImpactMetres);
                    break;

                case SimEventKind.StunBuzz:
                    Placed(sim, Sounds.StunBuzz, simEvent.Position, SmallSoundMetres);
                    break;

                case SimEventKind.CameraJammed:
                    Placed(sim, Sounds.Jammed, simEvent.Position, SmallSoundMetres);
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

                case SimEventKind.StationPassed:
                    _player.Play(Sounds.SafeSet);
                    break;

                case SimEventKind.StationFailed:
                    _player.Play(Sounds.Refused, 0.9f, pitch: -0.5f);
                    break;

                case SimEventKind.BoardUp:
                    Placed(sim, Sounds.DoorStop, simEvent.Position, ImpactMetres);
                    break;

                case SimEventKind.BoardDown:
                    // A bell on every board: it is his range, and he likes to be told.
                    Placed(sim, Sounds.SafeSet, simEvent.Position, ExplosionMetres);
                    break;

                case SimEventKind.LaserTripped:
                    _player.Play(Sounds.LaserTrip);
                    break;

                case SimEventKind.GadgetPlanted:
                    _player.Play(Sounds.Plant);
                    break;

                case SimEventKind.ClockAdded or SimEventKind.ClockStopped:
                    // The count put back, or stopped (COUNTDOWN): the same chime as anything done.
                    _player.Play(Sounds.SafeSet);
                    break;

                case SimEventKind.ClockRanOut:
                    // The missile going, or the base: there is no louder noise in the game.
                    _player.Play(Sounds.Explosion, 1f);
                    break;

                case SimEventKind.PaneStarred:
                    Placed(sim, Sounds.Impact(SurfaceKind.Glass), simEvent.Position, ImpactMetres);
                    break;

                case SimEventKind.Rumble:
                    // The whole place shuddering (DestructDef): a deep bang from everywhere, by how hard.
                    _player.Play(Sounds.Explosion, 0.35f + 0.5f * simEvent.Amount, pitch: RumblePitch);
                    break;

                case SimEventKind.RockFell:
                    // A piece of the roof landing (COUNTDOWN's trench): the same bang, where it fell, lower.
                    Placed(sim, Sounds.Explosion, simEvent.Position, ExplosionMetres, pitch: -0.35f);
                    break;

                case SimEventKind.FireCaught:
                    // A fire going up: a soft thump of its own, and the crackle of it after (SoundDirector.Haven.cs).
                    Placed(sim, Sounds.Explosion, simEvent.Position, ExplosionMetres / 2f, pitch: 0.2f);
                    break;
            }
        }

        // What guards say: a murmur where they stand. Two voices take turns by who is speaking.
        foreach (SpokenLine line in sim.Guards.Spoken)
        {
            if (IsLastWords(line))
            {
                // Once the shot is out of the way; or not at all, and they cried out instead.
                (_lastWords, _lastWordsIn) = CanSay(sim, line) ? (line, LastWordsWait) : (_lastWords, _lastWordsIn);
                continue;
            }

            // The words themselves if there is a clip of them, in his voice; the old murmur if not.
            string clip = Voices.Name(Voices.OfLine(sim.Level, sim.Guards.All, line), line.Text);
            string voice = SpokenWords && _player.Has(clip) ? clip : line.Shout ? Sounds.VoiceShout : line.Guard % 2 == 0 ? Sounds.VoiceLow : Sounds.VoiceHigh;

            // No two men quite alike, even with the same voice: each a shade higher or lower.
            // (A line of the story is always heard, and the place's loops stand back for it: SoundDirector.Speech.cs.)
            PlaySpoken(sim, voice, line, (Math.Abs(line.Guard) * 5 % 7 - 3) * ClipPitchSpread);
        }

        // Your handler, at your ear: the words if there is a clip, and the radio's click either way.
        foreach (string message in sim.Messages)
        {
            if (message.StartsWith(Voices.RadioPrefix, StringComparison.Ordinal))
            {
                _player.CutSpeech();
                _player.Play(Sounds.RadioClick, 0.8f);
                if (SpokenWords)
                {
                    // In the voice of whoever is on this mission's radio, or of whoever else has said it.
                    string words = message[Voices.RadioPrefix.Length..], said = Voices.RadioClip(sim.Level.Def.Mission, words, _player.Has);
                    if (sim.Level.Def.Mission is { RadioTakesTurns: true })
                    {
                        // So that somebody breaking in really does cut it off.
                        _player.PlaySpeech(said, 0.9f);
                    }
                    else
                    {
                        _player.Play(said, 0.9f);
                    }

                    SpeechBegins(said, words.Length);
                }
            }
            else if (message.StartsWith(SilverSight.Sim.Missions.Mission.SpeakerPrefix, StringComparison.Ordinal) && SpokenWords)
            {
                // A loudspeaker in the building (PRISON): the same voice, no click, and everywhere at once.
                // Where the place has a voice of its own for the line (COUNTDOWN's counts), that one.
                _player.CutSpeech();
                string said = message[SilverSight.Sim.Missions.Mission.SpeakerPrefix.Length..], own = Voices.Name(Voices.BaseVoice, said);
                string clip = _player.Has(own) ? own : Voices.RadioClip(sim.Level.Def.Mission, said, _player.Has);
                if (Voices.IsSomebody(sim.Level.Def.Mission, said))
                {
                    // Somebody has the loudspeakers (HAVEN): it is speech, so it can be cut off, and the rest stands back for it.
                    _player.PlaySpeech(clip, 1f);
                    SpeechBegins(clip, said.Length);
                }
                else
                {
                    _player.Play(clip, 1f);
                }
            }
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
        _lastCopy = 0f;
        _lastTerminal = _lastSelected = -1;
        HushRetreat();
        HushEscape();
        HushFortress();
        HushWater();
        HushSurface();
        HushHaven();
        HushJet();

        // A new place: its theme from the top, calm.
        LevelMusic(false);
        LevelMusic(true);
    }

    /// <summary>True while the alarm bell is ringing, for tests of what a restart leaves behind.</summary>
    public bool AlarmRinging => _alarmOn;

    /// <summary>
    /// What goes on between events: echoes coming back, the background loops, other people's footsteps, and
    /// the alarm ringing from where it was raised for as long as it is on.
    /// </summary>
    public void Update(GameSim sim, float frameSeconds)
    {
        UpdateSpeech(frameSeconds);
        SilenceLecture(sim);
        UpdateRoomSound(sim, frameSeconds);
        UpdateStorm(sim, frameSeconds);
        UpdateLair(sim, frameSeconds);
        UpdateSubway(sim, frameSeconds);
        UpdateQuarry(sim, frameSeconds);
        UpdateAirport(sim, frameSeconds);
        UpdatePlane(sim, frameSeconds);
        UpdateRetreat(sim, frameSeconds);
        UpdateEscape(sim, frameSeconds);
        UpdateFortress(sim, frameSeconds);
        UpdateWater(sim, frameSeconds);
        UpdateSurface(sim, frameSeconds);
        UpdateHaven(sim, frameSeconds);
        UpdateJet(sim, frameSeconds);
        UpdateMusicAndGear(sim, frameSeconds);
        UpdateDestruct(sim, frameSeconds);
        UpdateLastWords(sim, frameSeconds);
        UpdateHeart(sim, frameSeconds);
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
