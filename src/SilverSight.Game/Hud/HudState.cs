using SilverSight.Sim;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Hud;

/// <summary>
/// Everything the HUD shows, as plain values. The HUD is drawn from this and nothing else (ENGINE §6), so a
/// picture test can hand it made-up state with no game running.
/// </summary>
public readonly record struct HudState
{
    /// <summary>Whether a gun is in hand, so the ammo count shows.</summary>
    public bool ShowAmmo { get; init; }

    /// <summary>Rounds shown in the magazine. Counts back up after a reload's click.</summary>
    public int Magazine { get; init; }

    /// <summary>Rounds carried besides.</summary>
    public int Reserve { get; init; }

    /// <summary>True for a rifle round's icon, false for a pistol's.</summary>
    public bool RifleRound { get; init; }

    /// <summary>Whether the crosshair shows: only in precision aim.</summary>
    public bool Crosshair { get; init; }

    /// <summary>Where the crosshair is: tangents of its angle off the view's centre, X right and Y up.</summary>
    public N.Vector2 CrosshairTangents { get; init; }

    /// <summary>The view's vertical field of view, to place the crosshair.</summary>
    public float FieldOfViewDegrees { get; init; }

    /// <summary>The spread of a shot fired now, in degrees: the crosshair opens to show it.</summary>
    public float SpreadDegrees { get; init; }

    /// <summary>Whether the view is through a scope: the rest of the screen is masked.</summary>
    public bool Scope { get; init; }

    /// <summary>Whether that scope is a launcher's: a window with a bracket that closes on what it has hold of.</summary>
    public bool LauncherSight { get; init; }

    /// <summary>How far it is locked on, 0 to 1; where what it has hold of is, as tangents; and how far off, in metres.</summary>
    public float LockShare { get; init; }

    /// <inheritdoc cref="LockShare"/>
    public N.Vector2 LockTangents { get; init; }

    /// <inheritdoc cref="LockShare"/>
    public float LockMetres { get; init; }

    /// <summary>Health, 0 to 1.</summary>
    public float Health { get; init; }

    /// <summary>Armour, 0 to 1.</summary>
    public float Armour { get; init; }

    /// <summary>How visible the two dials are, 0 to 1: they sweep in when hit and fade.</summary>
    public float Dials { get; init; }

    /// <summary>The one message line, or null.</summary>
    public string? Message { get; init; }

    /// <summary>How visible the message is, 0 to 1.</summary>
    public float MessageAlpha { get; init; }

    /// <summary>What someone nearby has just said, or null. Shown in the middle, low down.</summary>
    public string? Subtitle { get; init; }

    /// <summary>How visible the subtitle is, 0 to 1.</summary>
    public float SubtitleAlpha { get; init; }

    /// <summary>True when the words were shouted: drawn brighter.</summary>
    public bool SubtitleShout { get; init; }

    /// <summary>What Use would do now, or null: the one prompt on screen ("Use card", "Needs amber card").</summary>
    public string? Prompt { get; init; }

    /// <summary>How far through a job that takes time the prompt's device is, 0 to 1; 0 shows no bar.</summary>
    public float PromptProgress { get; init; }

    /// <summary>True to draw the prompt lower, clear of what is going on in the middle of the view: two hands meeting (RETREAT).</summary>
    public bool PromptLow { get; init; }

    /// <summary>False when the prompt names something you lack: drawn dimmer.</summary>
    public bool PromptPossible { get; init; }

    /// <summary>How far the picture has faded to black after dying, 0 to 1.</summary>
    public float DeathFade { get; init; }

    /// <summary>How white a flashbang has left the view, 0 to 1. Grey and not white with flashes turned off.</summary>
    public float WhiteOut { get; init; }

    /// <summary>How strong the red edge flash is, 0 to 1.</summary>
    public float HitFlash { get; init; }

    /// <summary>Where the last hit came from, as an angle round the player: 0 ahead, positive to the left, in radians.</summary>
    public float HitAngle { get; init; }

    /// <summary>
    /// True once an objective has failed and the mission can no longer be completed: said at the lower left
    /// for as long as you play on, with how to give it up.
    /// </summary>
    public bool MissionFailed { get; init; }

    /// <summary>Why it failed, in capitals, or null: shown over the failed line for as long as it is.</summary>
    public string? MissionFailedWhy { get; init; }

    /// <summary>
    /// What the player is holding out for, if anything (a shutter rising, a fuse burning), and the seconds
    /// left of it: counted down at the top of the view (<see cref="SilverSight.Sim.GameSim.Waiting"/>).
    /// </summary>
    public string? Waiting { get; init; }

    /// <inheritdoc cref="Waiting"/>
    public float WaitingSeconds { get; init; }

    /// <summary>True for a chance that is open now, false for one still to come, null for time running out (<see cref="SilverSight.Sim.Countdown.Chance"/>).</summary>
    public bool? WaitingChance { get; init; }

    /// <summary>A count kept at the top of the view, in capitals (TRIAL's targets), or null.</summary>
    public string? Tally { get; init; }

    /// <summary>How much of a breath the player has left, 0 to 1, or null with a full one: there is nothing to show until it has begun to go (R64).</summary>
    public float? Breath { get; init; }

    /// <summary>The speed of the jet the player is flying, and what it must be; or null for none (R66).</summary>
    public JetGauge? Jet { get; init; }

    /// <summary>How many favours the player's partner has left to do, or null where there is no partner to ask; and whether one can be asked for now.</summary>
    public int? Favours { get; init; }

    /// <inheritdoc cref="Favours"/>
    public bool FavourReady { get; init; }

    /// <summary>The favour that is at work and the seconds left of it, or null.</summary>
    public (SilverSight.Sim.World.Favour Kind, float SecondsLeft)? FavourRunning { get; init; }

    /// <summary>What to say of the player's Overloader, or null where they have none (HOTEL); and whether pressing its button now would do something.</summary>
    public string? Overloader { get; init; }

    /// <inheritdoc cref="Overloader"/>
    public bool OverloaderReady { get; init; }

    /// <summary>The favours on the wheel while it is up, or null; why each can't be done, or null where it can; and which is picked out, or −1.</summary>
    public IReadOnlyList<SilverSight.Sim.World.Favour>? FavourWheel { get; init; }

    /// <inheritdoc cref="FavourWheel"/>
    public IReadOnlyList<string?> FavourRefusals { get; init; }

    /// <inheritdoc cref="FavourWheel"/>
    public int FavourPicked { get; init; }

    /// <summary>Whoever the player is covering, in capitals, or null; what they are doing; how far they have got, 0 to 1; and what they have left, 0 to 1, where they can be hurt (HAVEN).</summary>
    public string? Partner { get; init; }

    /// <inheritdoc cref="Partner"/>
    public PartnerDoing PartnerDoes { get; init; }

    /// <inheritdoc cref="Partner"/>
    public float PartnerProgress { get; init; }

    /// <inheritdoc cref="Partner"/>
    public float? PartnerHealth { get; init; }

    /// <summary>Whoever is working through what the player plugged in, in capitals; how that is getting on; and how far through it they are, 0 to 1 (CARRIER).</summary>
    public string? Plug { get; init; }

    /// <inheritdoc cref="Plug"/>
    public PlugStage PlugStage { get; init; }

    /// <summary>Whether what is plugged in is to be fought over, and not hidden beside (<see cref="PlugDef.UnderFire"/>).</summary>
    public bool PlugUnderFire { get; init; }

    /// <inheritdoc cref="Plug"/>
    public float PlugProgress { get; init; }

    /// <summary>Whoever is asking a favour of the player, in capitals, or null while nobody is; the favour; and how far round from where the player looks its panel is, in radians, to the right above zero (COMMAND).</summary>
    public string? Asker { get; init; }

    /// <inheritdoc cref="Asker"/>
    public AskOut Ask { get; init; }

    /// <inheritdoc cref="Asker"/>
    public float AskTurn { get; init; }

    /// <summary>How far off that panel is, in metres.</summary>
    public float AskMetres { get; init; }

    /// <summary>True while the player's uniform still fools the guards: said at the lower left, with how near one is to seeing through it.</summary>
    public bool Disguised { get; init; }

    /// <summary>True when the disguise is being one of the crowd, not a uniform: the label says so.</summary>
    public bool Passenger { get; init; }

    /// <summary>What the disguise is called: IN UNIFORM, PASSENGER, GUEST, WAITER. The mission says.</summary>
    public string? CoverLabel { get; init; }

    /// <summary>True while the player is sat in a seat.</summary>
    public bool Seated { get; init; }

    /// <summary>True while the player is crouched under a cover and nobody has them in sight: hidden, not at fault.</summary>
    public bool OutOfSight { get; init; }

    /// <summary>How near the most doubtful guard in sight is to seeing through the uniform, 0 to 1.</summary>
    public float Doubt { get; init; }

    /// <summary>True with the scanner in the hand; how near the metal it feels is, 0 to 1; and whether that is straight ahead. What the beeps say, for anybody who can't hear them.</summary>
    public bool Scanner { get; init; }

    /// <inheritdoc cref="Scanner"/>
    public float Radar { get; init; }

    /// <inheritdoc cref="Scanner"/>
    public bool RadarAhead { get; init; }

    /// <summary>What the player is doing that gives the uniform away, if anything: said beside the label.</summary>
    public SilverSight.Sim.Actors.DisguiseFault Fault { get; init; }

    /// <summary>True when the player has turned flashes off: a hit still shows at the edge it came from, but the whole view doesn't redden.</summary>
    public bool Calm { get; init; }

    /// <summary>Seconds the mission has run, for the failed line's slow pulse.</summary>
    public float Seconds { get; init; }

    /// <summary>True for a knife or grenades: the number is how many are left, and there is no reserve to show.</summary>
    public bool CountOnly { get; init; }

    /// <summary>The panel over the view, if any: a terminal's menu, a safe's dial, or what is carried.</summary>
    public HudScreen Screen { get; init; }

    /// <summary>The panel's lines: a terminal's menu, or the inventory.</summary>
    public IReadOnlyList<string>? ScreenLines { get; init; }

    /// <summary>The menu line picked out.</summary>
    public int ScreenSelected { get; init; }

    /// <summary>The terminal's bottom line: what the last choice did.</summary>
    public string? ScreenNote { get; init; }

    /// <summary>How far a job at the terminal has got, 0 to 1.</summary>
    public float ScreenProgress { get; init; }

    /// <summary>Where the safe's dial stands, in marks.</summary>
    public float Dial { get; init; }

    /// <summary>How many of the safe's numbers are set, and how many it has.</summary>
    public int DialStage { get; init; }

    /// <inheritdoc cref="DialStage"/>
    public int DialNumbers { get; init; }

    /// <summary>The wrist computer's heading, or the results page's.</summary>
    public string? ScreenTitle { get; init; }

    /// <summary>The wrist computer's tabs, and which one is showing.</summary>
    public IReadOnlyList<string>? ScreenTabs { get; init; }

    /// <inheritdoc cref="ScreenTabs"/>
    public int ScreenTab { get; init; }

    /// <summary>What the keys do, along the foot of a screen before a mission.</summary>
    public string? ScreenKeys { get; init; }

    private static readonly string[] DemoObjectives =
    [
        "(+) GET ABOARD UNSEEN", "(+) FIND A BLUE CARD", "( ) COPY THE SHIPPING FILES", "( ) FREE THE CREW", "(X) RAISE NO ALARM",
        "( ) REACH THE HELIPAD", string.Empty, "3 TO DO.   SECRET AGENT",
    ];

    private static readonly string[] DemoResults =
    [
        "DIFFICULTY      SECRET AGENT", "TIME            7:42   TO BEAT 9:00", "SHOTS           31", "ACCURACY        58%",
        "HITS            HEAD 6  BODY 9  LIMB 3", "KILLS           4", "KNOCKED OUT     3", "ALARMS          1", "HOSTAGES SAFE   3 OF 4", string.Empty,
        "TARGET TIME BEATEN.",
    ];

    private static readonly string[] DemoMenu =["LOBBY CAMERA", "VAULT DOOR", "LASER GRID", "ALARM", "COPY FILES"];
    private static readonly string[] DemoCarried = ["DECODER", "DATA COPIER", "BUG X2", "CHARGE", "AMBER CARD", "KEY: STORE", "LEDGER"];

    /// <summary>Made-up state showing one of the panels, for a picture of it. None gives <see cref="Demo"/>.</summary>
    public static HudState DemoOf(HudScreen screen) => screen switch
    {
        HudScreen.Terminal => new HudState { Screen = screen, ScreenLines = DemoMenu, ScreenSelected = 4, ScreenNote = "COPYING", ScreenProgress = 0.45f },
        HudScreen.Safe => new HudState { Screen = screen, Dial = 12.3f, DialStage = 1, DialNumbers = 3 },
        HudScreen.Inventory => new HudState { Screen = screen, ScreenLines = DemoCarried, ShowAmmo = true, Magazine = 7, Reserve = 21 },
        HudScreen.Wrist => new HudState
        {
            Screen = screen, ScreenLines = DemoObjectives, ScreenSelected = -1, ScreenTitle = "HALCYON PLATFORM", ScreenTabs = WristComputer.Tabs,
            Health = 0.7f, Armour = 0.4f,
        },
        HudScreen.Results => new HudState { Screen = screen, ScreenLines = DemoResults, ScreenTitle = "MISSION COMPLETE" },
        _ => Demo,
    };

    /// <summary>Made-up state with everything showing at once, for a picture of the whole HUD.</summary>
    public static HudState Demo => new()
    {
        ShowAmmo = true,
        Magazine = 23,
        Reserve = 120,
        RifleRound = true,
        Crosshair = true,
        CrosshairTangents = new N.Vector2(0.12f, 0.05f),
        FieldOfViewDegrees = 44f,
        SpreadDegrees = 1.2f,
        Health = 0.6f,
        Armour = 0.3f,
        Dials = 1f,
        Message = "PICKED UP BODY ARMOUR",
        MessageAlpha = 1f,
        Subtitle = "WHO'S THERE?",
        SubtitleAlpha = 1f,
        Prompt = "DECODE LOCK",
        PromptProgress = 0.6f,
        PromptPossible = true,
        HitFlash = 0.8f,
        HitAngle = -MathF.PI / 2f,
    };
}

/// <summary>A panel the HUD can lay over the view.</summary>
public enum HudScreen
{
    /// <summary>None.</summary>
    None,
    /// <summary>A terminal's menu. It fills the view: at a terminal you can hear the room but not see it.</summary>
    Terminal,
    /// <summary>A safe's dial, over a dimmed view.</summary>
    Safe,
    /// <summary>What is carried, down the left side, while its button is held.</summary>
    Inventory,
    /// <summary>The pause menu, over a dimmed view. Its lines and the one picked out are the screen's.</summary>
    Pause,
    /// <summary>The wrist computer: what pausing shows now. Tabs, a title, a page of lines, and the two dials.</summary>
    Wrist,
    /// <summary>The results of a finished mission.</summary>
    Results,
    /// <summary>A screen before a mission: the title, the files, the mission list, a briefing.</summary>
    Front,
}

/// <summary>
/// Works out what the HUD should show from the sim and its events, and keeps the timing that is only about
/// the HUD: how long the dials stay after a hit, how long a message lasts, the magazine counting back up.
/// </summary>
public sealed class HudDirector
{
    /// <summary>Seconds the dials stay after a hit before fading (BRIEF §11).</summary>
    public const float DialSeconds = 2f;

    /// <summary>Seconds the dials take to fade out, and to sweep in.</summary>
    public const float DialFadeSeconds = 0.35f;

    /// <summary>Seconds a message stays, including its fade.</summary>
    public const float MessageSeconds = 3f;

    /// <summary>Seconds the red edge flash lasts.</summary>
    public const float HitFlashSeconds = 0.6f;

    /// <summary>Rounds a second the magazine number counts up after a reload.</summary>
    public const float CountUpPerSecond = 30f;

    private float _dialLeft;
    private float _dialIn;
    private float _messageLeft;
    private string? _message;
    private float _hitLeft;
    private float _hitAngle;
    private float _shownMagazine;
    private int _shownSlot = -1;

    /// <summary>Takes in what the sim reported since last time.</summary>
    public void ApplyEvents(GameSim sim)
    {
        foreach (SimEvent simEvent in sim.Events)
        {
            switch (simEvent.Kind)
            {
                case SimEventKind.PlayerHurt:
                    _dialLeft = DialSeconds + DialFadeSeconds;
                    _hitLeft = HitFlashSeconds;

                    // Turn the world direction of the harm into an angle round the player's view.
                    N.Vector3 forward = Spectator.Forward(sim.Player.Yaw, 0f), right = Spectator.Right(sim.Player.Yaw);
                    _hitAngle = MathF.Atan2(-N.Vector3.Dot(simEvent.Direction, right), N.Vector3.Dot(simEvent.Direction, forward));
                    break;

                case SimEventKind.FigureDown or SimEventKind.FigureKnockedOut:
                    if (_fugitiveSaid is not null && _subtitle == _fugitiveSaid && Audio.SoundDirector.IsFugitives(sim.Level, SilverSight.Sim.Actors.People.SpeakerOf(simEvent.Subject)))
                    {
                        // Put down in the middle of it: the words go as the voice does.
                        _subtitleLeft = 0f;
                        _subtitle = null;
                    }

                    break;

                case SimEventKind.WeaponSwitched or SimEventKind.FormChanged:
                    if (sim.Weapons.Phase != WeaponPhase.Holstered && sim.Weapons.Current is WeaponSlot slot)
                    {
                        Say(slot.Definition.Name);
                    }

                    break;
            }
        }

        foreach (string message in sim.Messages)
        {
            // What the handler or a loudspeaker says is speech: it goes where speech goes, wrapped and
            // held long enough to read (Gavin, 25 Dec 2026: "we need subtitles during the story based
            // lines"). On the one message line it ran off the edge and was gone in three seconds.
            if (message.StartsWith(SilverSight.Sim.Missions.Mission.RadioPrefix, StringComparison.Ordinal)
                || message.StartsWith(SilverSight.Sim.Missions.Mission.SpeakerPrefix, StringComparison.Ordinal))
            {
                ShowStory(Captioned(sim.Level.Def.Mission, message));
                continue;
            }

            Say(message);

            // Armour and health pick-ups show the dials too, so the change can be seen.
            _dialLeft = DialSeconds + DialFadeSeconds;
        }

        if (sim.LectureOver && _lectureSaid is not null)
        {
            // Interrupted in the middle of it: the words go as the voice does.
            _subtitleLeft = _subtitle == _lectureSaid ? 0f : _subtitleLeft;
            _lectureSaid = null;
        }

        // What guards say, if it carries to the player's ears by the same routes any sound takes: talk only
        // from close by, a shout from much further. A shout is never pushed off the screen by talk.
        N.Vector3 ear = sim.Player.Eye;
        int earRoom = sim.Level.FindRoom(ear, sim.Player.Room);
        foreach (SpokenLine line in sim.Guards.Spoken)
        {
            float carries = line.Shout ? sim.Guards.Tuning.ShoutMetres * ShoutCarries : sim.Guards.Tuning.OverhearMetres;
            if (line.Story)
            {
                ShowStory(line.Text);
                _lectureSaid = Audio.SoundDirector.IsLecture(sim.Level, line) ? _subtitle : _lectureSaid;
                _fugitiveSaid = Audio.SoundDirector.IsFugitives(sim.Level, line.Guard) ? _subtitle : _fugitiveSaid;
                continue;
            }

            // Nothing a guard says pushes a line of the story off the screen.
            int room = sim.Level.FindRoom(line.Position);
            bool kept = _subtitleLeft > 0f && (_subtitleStory || (_subtitleShout && !line.Shout));
            if (kept || earRoom < 0 || room < 0 || SoundPaths.Heard(sim.Level, sim.State, line.Position, room, carries, ear, earRoom).Strength <= 0f)
            {
                continue;
            }

            _subtitle = line.Text.ToUpperInvariant();
            _subtitleShout = line.Shout;
            _subtitleStory = false;
            _subtitleLeft = SubtitleSeconds;
        }
    }

    /// <summary>The least a line of the story stays up, the seconds before reading starts, the letters read in a second, and the most it stays. First guesses.</summary>
    public const float StoryLeastSeconds = GameSim.ReadLeastSeconds, StoryLeadSeconds = GameSim.ReadLeadSeconds, StoryLettersPerSecond = GameSim.ReadLettersPerSecond, StoryMostSeconds = GameSim.ReadMostSeconds;

    /// <summary>Seconds a line of the story stays on screen: longer the more there is to read.</summary>
    public static float StorySeconds(int letters) => GameSim.ReadingSeconds(letters);

    /// <summary>A radio line as its subtitle: with the name of whoever is speaking, where it isn't the player's own radio (<see cref="RadioCueDef.Caption"/>).</summary>
    public static string Captioned(MissionDef? mission, string message)
    {
        // Over the radio, or over a building's loudspeakers, where somebody has them (HAVEN).
        string prefix = message.StartsWith(SilverSight.Sim.Missions.Mission.SpeakerPrefix, StringComparison.Ordinal) ? SilverSight.Sim.Missions.Mission.SpeakerPrefix : SilverSight.Sim.Missions.Mission.RadioPrefix;
        foreach (RadioCueDef cue in mission?.Cues ?? [])
        {
            if (cue.Caption is string who && message.StartsWith(prefix, StringComparison.Ordinal) && message.AsSpan(prefix.Length).Equals(cue.Line, StringComparison.OrdinalIgnoreCase))
            {
                return $"{who}: {message[prefix.Length..]}";
            }
        }

        if (mission?.Asked is AskedDef asked && message.StartsWith(prefix, StringComparison.Ordinal) && asked.Lines.Any(line => message.AsSpan(prefix.Length).Equals(line, StringComparison.OrdinalIgnoreCase)))
        {
            return $"{asked.Name}: {message[prefix.Length..]}";
        }

        foreach (ListenDef talk in mission?.Listening ?? [])
        {
            foreach (HeardLine line in talk.Said)
            {
                if (message.StartsWith(prefix, StringComparison.Ordinal) && message.AsSpan(prefix.Length).Equals(line.Text, StringComparison.OrdinalIgnoreCase))
                {
                    return $"{line.Who}: {message[prefix.Length..]}";
                }
            }
        }

        return mission?.RadioCaption is string always && prefix == SilverSight.Sim.Missions.Mission.RadioPrefix && message.StartsWith(prefix, StringComparison.Ordinal) ? $"{always}: {message[prefix.Length..]}" : message;
    }

    /// <summary>Shows a line of the story as a subtitle: it replaces whatever was there and no guard's talk replaces it.</summary>
    private void ShowStory(string text)
    {
        _subtitle = text.ToUpperInvariant();
        _subtitleShout = false;
        _subtitleStory = true;
        _subtitleLeft = StorySeconds(text.Length);
    }

    /// <summary>After dying: seconds before the fade starts, seconds it takes, and how dark it gets.</summary>
    public const float DeathFadeAfter = 0.4f;

    /// <inheritdoc cref="DeathFadeAfter"/>
    public const float DeathFadeSeconds = 2f;

    /// <inheritdoc cref="DeathFadeAfter"/>
    public const float DeathFadeMost = 0.85f;

    /// <summary>Seconds a line someone said stays on screen, including its fade.</summary>
    public const float SubtitleSeconds = 2.8f;

    /// <summary>How much further the words of a shout can be made out than other guards react to it.</summary>
    public const float ShoutCarries = 1.4f;

    /// <summary>What the man who runs (<see cref="FugitiveDef"/>) was last shown saying.</summary>
    private string? _fugitiveSaid;

    /// <summary>What of a lecture (<see cref="LectureDef"/>) was last shown.</summary>
    private string? _lectureSaid;

    private string? _subtitle;
    private float _subtitleLeft;
    private bool _subtitleShout, _subtitleStory;

    /// <summary>
    /// Forgets everything that belonged to the sim that was playing: messages, subtitles, the hit flash, and
    /// the lines of whatever panel was up. Call it whenever the sim is replaced: the panel's lines are kept
    /// by device number, and another level's device 3 is not this one's.
    /// </summary>
    public void Reset()
    {
        _dialLeft = _dialIn = _messageLeft = _hitLeft = _subtitleLeft = 0f;
        _message = _subtitle = null;
        _subtitleShout = _subtitleStory = false;
        _shownSlot = -1;
        _shownMagazine = 0f;
        _lines.Clear();
        _linesFor = -1;
    }

    /// <summary>Shows a message on the one line, replacing any that was there.</summary>
    public void Say(string message)
    {
        _message = message.ToUpperInvariant();
        _messageLeft = MessageSeconds;
    }

    /// <summary>Advances the HUD's own timers by one frame.</summary>
    public void Update(GameSim sim, float frameSeconds)
    {
        _dialIn = _dialLeft > 0f ? MathF.Min(1f, _dialIn + frameSeconds / DialFadeSeconds) : 0f;
        _dialLeft = MathF.Max(0f, _dialLeft - frameSeconds);
        _messageLeft = MathF.Max(0f, _messageLeft - frameSeconds);
        _subtitleLeft = MathF.Max(0f, _subtitleLeft - frameSeconds);
        _hitLeft = MathF.Max(0f, _hitLeft - frameSeconds);

        // The magazine number drops at once when a shot is fired, and counts up after a reload's click.
        int actual = sim.Weapons.Current?.Magazine ?? 0;
        if (_shownSlot != sim.Weapons.CurrentIndex || actual <= _shownMagazine)
        {
            _shownSlot = sim.Weapons.CurrentIndex;
            _shownMagazine = actual;
        }
        else
        {
            _shownMagazine = MathF.Min(actual, _shownMagazine + CountUpPerSecond * frameSeconds);
        }
    }

    /// <summary>What the player's Overloader is doing, and how many shocks it has: ready to go on this wall, set and waiting, or gone off and wanting to be fetched (HOTEL).</summary>
    private static string OverloaderLine(GameSim sim) => (sim.Overloader, sim.ShocksLeft) switch
    {
        ({ Spent: false }, _) => "OVERLOADER SET: READY",
        ({ Spent: true }, > 0) => "OVERLOADER: COLLECT IT",
        (_, 0) => "OVERLOADER SPENT",
        (_, 1) => "OVERLOADER 1",
        (_, 2) => "OVERLOADER 2",
        _ => "OVERLOADER 3",
    };

    /// <summary>The state to draw now.</summary>
    /// <param name="sim">The sim, read only.</param>
    /// <param name="crosshair">Where the crosshair is, with look the sim hasn't yet taken in.</param>
    /// <param name="scoped">Whether the gun view has given way to the scope.</param>
    public HudState Build(GameSim sim, N.Vector2 crosshair, bool scoped)
    {
        Devices gear = sim.Devices;
        UsePrompt prompt = sim.ScenePrompt.Text.Length > 0 ? sim.ScenePrompt : sim.StowPrompt.Text.Length > 0 ? sim.StowPrompt : sim.OfferPrompt.Text.Length > 0 ? sim.OfferPrompt : gear.Prompt.Text.Length > 0 ? gear.Prompt
            : sim.TrayPrompt.Text.Length > 0 ? sim.TrayPrompt : sim.ScanPrompt.Text.Length > 0 ? sim.ScanPrompt : sim.People.Prompt.Text.Length > 0 ? sim.People.Prompt
            : sim.AmbushPrompt.Text.Length > 0 ? sim.AmbushPrompt : sim.RidePrompt.Text.Length > 0 ? sim.RidePrompt
            : sim.JetPrompt.Text.Length > 0 ? sim.JetPrompt
            : sim.TripPrompt.Text.Length > 0 ? sim.TripPrompt : sim.OverloaderPrompt.Text.Length > 0 ? sim.OverloaderPrompt : sim.SitPrompt.Text.Length > 0 ? sim.SitPrompt
            : sim.ButtonPrompt.Text.Length > 0 ? sim.ButtonPrompt
            : sim.ListenPrompt.Text.Length > 0 ? sim.ListenPrompt : sim.GrapplePrompt.Text.Length > 0 ? sim.GrapplePrompt : sim.CarryPrompt;
        HudScreen screen = sim.PlayerDead ? HudScreen.None
            : gear.Mode == ScreenMode.Terminal ? HudScreen.Terminal
            : gear.Mode == ScreenMode.Safe ? HudScreen.Safe
            : sim.ShowInventory ? HudScreen.Inventory : HudScreen.None;
        DeviceDef? active = gear.Active >= 0 ? sim.Level.Def.Devices[gear.Active] : null;
        if (screen == HudScreen.Terminal && active is not null && _linesFor != gear.Active)
        {
            _linesFor = gear.Active;
            _lines.Clear();
            foreach (TerminalEntry entry in active.Menu)
            {
                _lines.Add(entry.Label.ToUpperInvariant());
            }
        }
        else if (screen == HudScreen.Inventory && _linesFor != -2 - gear.InventoryStamp)
        {
            _linesFor = -2 - gear.InventoryStamp;
            gear.ListInventory(_lines);
        }

        WeaponSlot? slot = sim.Weapons.Phase == WeaponPhase.Holstered ? null : sim.Weapons.Current;
        N.Vector3 held = sim.LockOn >= 0 ? sim.HelicopterAt(sim.LockOn) - sim.ViewEye : N.Vector3.Zero;
        bool moving = new N.Vector2(sim.Player.Velocity.X, sim.Player.Velocity.Z).Length() > 1f;
        AskOut asked = sim.Ask ?? default;
        N.Vector3 toPanel = asked.Panel - sim.Player.Eye;
        return new HudState
        {
            ShowAmmo = slot is { Definition.Inert: false },
            Magazine = (int)_shownMagazine,
            Reserve = slot?.Reserve ?? 0,
            RifleRound = slot is not null && slot.Definition.Mode != FireMode.Single,
            CountOnly = slot is not null && slot.Definition.Kind != WeaponKind.Gun,
            Crosshair = sim.Aim.Aiming,
            CrosshairTangents = crosshair,
            FieldOfViewDegrees = sim.Aim.FieldOfViewDegrees,
            SpreadDegrees = sim.Weapons.SpreadDegrees(moving, sim.Aim.Aiming),
            Scope = scoped,
            LauncherSight = slot is { Definition.Rocket: true },
            LockShare = sim.Locked ? 1f : sim.LockOn >= 0 ? MathF.Min(sim.LockShare, 0.99f) : 0f,
            LockTangents = TangentsOf(held, sim.Player.Yaw, sim.Player.Pitch),
            LockMetres = held.Length(),
            Health = sim.Vitals.Health / PlayerVitals.MaxHealth,
            Armour = sim.Vitals.Armour / PlayerVitals.MaxArmour,
            // Dead: the dials stay up, empty, and the picture fades slowly; the way back is any key.
            Dials = sim.PlayerDead ? 1f : MathF.Min(_dialIn, MathF.Min(1f, _dialLeft / DialFadeSeconds)),
            DeathFade = Math.Clamp((sim.DeadSeconds - DeathFadeAfter) / DeathFadeSeconds, 0f, DeathFadeMost),
            Message = sim.PlayerDead ? "YOU ARE DOWN - PRESS ANY KEY" : _messageLeft > 0f ? _message : null,
            MessageAlpha = sim.PlayerDead ? 1f : MathF.Min(1f, _messageLeft / 0.5f),
            // A device's prompt if there is one; if not, a hostage's.
            Prompt = sim.PlayerDead || prompt.Text.Length == 0 ? null : prompt.Text,
            PromptProgress = prompt.Progress,
            PromptLow = sim.OfferPrompt.Text.Length > 0,
            PromptPossible = prompt.Possible,
            Subtitle = _subtitleLeft > 0f ? _subtitle : null,
            SubtitleAlpha = MathF.Min(1f, _subtitleLeft / 0.5f),
            SubtitleShout = _subtitleShout,
            WhiteOut = sim.WhiteOut,
            HitFlash = _hitLeft / HitFlashSeconds,
            HitAngle = _hitAngle,
            MissionFailed = sim.Mission.Def is not null && !sim.Mission.CanBeCompleted && !sim.PlayerDead && !sim.LastWordsBeingSaid,
            MissionFailedWhy = sim.Mission.Def is not null && !sim.PlayerDead ? sim.Mission.FailedBecause : null,
            Waiting = sim.PlayerDead ? null : sim.Waiting?.Label,
            WaitingSeconds = sim.Waiting?.Seconds ?? 0f,
            WaitingChance = sim.Waiting?.Chance,
            Tally = sim.PlayerDead ? null : sim.RoundShown,
            Breath = sim.PlayerDead || sim.BreathSeconds >= GameSim.AirFullSeconds ? null : sim.BreathSeconds / GameSim.AirFullSeconds,
            Jet = JetGauge.Of(sim),
            Favours = sim.PlayerDead || sim.FavoursLeft < 0 ? null : sim.FavoursLeft,
            FavourReady = sim.FavourWait <= 0f,
            FavourRunning = sim.PlayerDead ? null : sim.FavourRunning,
            Overloader = sim.PlayerDead || !sim.HasOverloader ? null : OverloaderLine(sim),
            OverloaderReady = sim.Overloader is { Spent: false } || sim.OverloaderFits,
            FavourWheel = sim.FavourWheelOpen ? sim.Level.Def.Mission?.Favours?.Kinds : null,
            FavourRefusals = sim.FavourRefusals,
            FavourPicked = sim.FavourPicked,
            Partner = !sim.PlayerDead && sim.Level.Def.Mission?.Partner is { Name.Length: > 0 } beside ? beside.Name : null,
            PartnerDoes = sim.PartnerDoes,
            PartnerProgress = sim.PartnerProgress,
            PartnerHealth = sim.PartnerHealth,
            Plug = sim.PlayerDead ? null : sim.Level.Def.Mission?.Plug?.Name,
            PlugStage = sim.PlugStage,
            PlugUnderFire = sim.Level.Def.Mission?.Plug?.UnderFire ?? false,
            PlugProgress = sim.PlugProgress,
            Asker = sim.Ask is null ? null : sim.Level.Def.Mission?.Asked?.Name,
            Ask = asked,
            AskTurn = MathF.IEEERemainder(MathF.Atan2(toPanel.X, -toPanel.Z) + sim.Player.Yaw, MathF.Tau),
            AskMetres = toPanel.Length(),
            Disguised = sim.Guards.Disguised && !sim.PlayerDead,
            Passenger = !gear.HasUniform && sim.Level.Def.Mission?.PassengerCover == true,
            Seated = sim.PlayerSeated,
            CoverLabel = gear.HasUniform ? sim.Level.Def.Mission?.UniformName ?? "IN UNIFORM" : sim.Level.Def.Mission?.CoverName ?? "IN UNIFORM",
            Doubt = MathF.Max(sim.Guards.Doubt, sim.Suspicion),
            Scanner = sim.ScannerUp && !sim.PlayerDead,
            Radar = sim.RadarNear,
            RadarAhead = sim.RadarFaced,
            Fault = sim.Guards.Fault == SilverSight.Sim.Actors.DisguiseFault.Crouching && !sim.Guards.AnyoneSees ? SilverSight.Sim.Actors.DisguiseFault.None : sim.Guards.Fault,
            OutOfSight = sim.Guards.Fault == SilverSight.Sim.Actors.DisguiseFault.Crouching && !sim.Guards.AnyoneSees,
            Seconds = (float)sim.Seconds,
            Screen = screen,
            ScreenLines = screen is HudScreen.Terminal or HudScreen.Inventory ? _lines : null,
            ScreenSelected = gear.Selected,
            ScreenNote = gear.ScreenNote.Length > 0 ? gear.ScreenNote : null,
            ScreenProgress = gear.Active >= 0 && screen == HudScreen.Terminal ? gear.Status[gear.Active].Copy : 0f,
            Dial = gear.Dial,
            DialStage = gear.DialStage,
            DialNumbers = active?.Combination.Length ?? 0,
        };
    }

    /// <summary>Where something is in the view, as tangents off its centre: X right and Y up. Zero for something behind.</summary>
    public static N.Vector2 TangentsOf(N.Vector3 to, float yaw, float pitch)
    {
        N.Vector3 forward = Spectator.Forward(yaw, pitch), right = Spectator.Right(yaw), up = N.Vector3.Cross(right, forward);
        float ahead = N.Vector3.Dot(to, forward);
        return ahead > 0.1f ? new N.Vector2(N.Vector3.Dot(to, right), N.Vector3.Dot(to, up)) / ahead : N.Vector2.Zero;
    }

    // The lines of the panel showing, kept between frames and rebuilt only when what they list changes.
    private readonly List<string> _lines = new(12);
    private int _linesFor = -1;
}
