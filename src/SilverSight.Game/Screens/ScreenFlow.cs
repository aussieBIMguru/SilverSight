using SilverSight.Game.Design;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Story;
using SilverSight.Sim.World;

namespace SilverSight.Game.Screens;

/// <summary>The screens outside a mission, and the two a mission ends on (R14).</summary>
public enum FlowScreen
{
    /// <summary>Two index cards.</summary>
    Credits,
    /// <summary>The spy, watched by a camera.</summary>
    Spy,
    /// <summary>The title.</summary>
    Title,
    /// <summary>The drawer of personnel cards.</summary>
    Files,
    /// <summary>Choosing a card to shred, then confirming.</summary>
    Shred,
    /// <summary>The three passes.</summary>
    Clearance,
    /// <summary>The desk of folders.</summary>
    Cases,
    /// <summary>A folder open: three spreads.</summary>
    Dossier,
    /// <summary>In the mission. The flow waits to be told how it ended.</summary>
    Mission,
    /// <summary>Dead: the redaction, then the casualty form.</summary>
    Casualty,
    /// <summary>The after-action report.</summary>
    Report,
    /// <summary>What the player has set: flashes, voices, music. Reached from the drawer's label.</summary>
    Settings,
    /// <summary>The story so far: a folder of its own on the desk, read and not played (R22).</summary>
    Story,
    /// <summary>The achievements: a folder under the story's (R68).</summary>
    Feats,
    /// <summary>One of the ending's three scenes (R36): the set has the picture, with its words over it.</summary>
    Ending,
    /// <summary>The closing credits: the reel (R37), cut to its own music.</summary>
    EndCredits,
    /// <summary>Whose credits to watch: a slip over the drawer, once more than one act's have been earned.</summary>
    CreditsChoice,
}

/// <summary>What can be pressed outside a mission.</summary>
public enum FlowKey
{
    /// <summary>Up the list.</summary>
    Up,
    /// <summary>Down the list.</summary>
    Down,
    /// <summary>The one before; the page before.</summary>
    Left,
    /// <summary>The one after; the page after.</summary>
    Right,
    /// <summary>Confirm.</summary>
    Confirm,
    /// <summary>Back a step.</summary>
    Back,
    /// <summary>Start: straight into the mission.</summary>
    Start,
    /// <summary>Any other key: it skips a sequence and does nothing else.</summary>
    Other,
}

/// <summary>What the flow asks the game to do.</summary>
public enum FlowAction
{
    /// <summary>Nothing.</summary>
    None,
    /// <summary>Start the case named, at the clearance named. Also asked for when a case is re-opened after dying.</summary>
    StartMission,
    /// <summary>Close the game.</summary>
    Quit,
}

/// <summary>What a press led to.</summary>
/// <param name="Action">What to do.</param>
/// <param name="Case">For <see cref="FlowAction.StartMission"/>: which case.</param>
/// <param name="Difficulty">For <see cref="FlowAction.StartMission"/>: the clearance, as the sim names it.</param>
public readonly record struct FlowRequest(FlowAction Action, CaseEntry? Case = null, string Difficulty = "secret");

/// <summary>What a screen shows, as plain lines: the placeholder every screen has until its paper is drawn.</summary>
/// <param name="Screen">Which screen.</param>
/// <param name="Title">Its heading.</param>
/// <param name="Lines">Its lines.</param>
/// <param name="Selected">The line picked out; −1 for none.</param>
/// <param name="Note">A line under the list: a stamp, a reason, a best time.</param>
/// <param name="Keys">What the keys do, for the foot of the screen.</param>
public sealed record FlowView(FlowScreen Screen, string Title, IReadOnlyList<string> Lines, int Selected, string Note, string Keys);

/// <summary>
/// Everything outside a mission, as rules with no drawing (R14): credits, the spy, the title, the files,
/// clearance, the cases, the dossier; and how a mission is left, by finishing, dying or giving up. The
/// window presses its keys, tells it the time, and draws what it says. It reads and writes the save files.
/// </summary>
/// <remarks>What each screen says is in <c>ScreenFlow.Views.cs</c>.</remarks>
public sealed partial class ScreenFlow
{
    /// <summary>Seconds the credits and the spy run for, if nothing is pressed.</summary>
    public const float CreditsSeconds = 3f;

    /// <inheritdoc cref="CreditsSeconds"/>
    public const float SpySeconds = 7f;

    /// <summary>After dying: seconds before a key is listened to, and seconds before the casualty form comes up by itself.</summary>
    public const float DeathLockSeconds = 0.5f;

    /// <inheritdoc cref="DeathLockSeconds"/>
    public const float DeathFormSeconds = 1.7f;

    /// <summary>The fewest spreads a dossier has: orders, equipment, objectives. A long one has more (<see cref="SpreadCount"/>).</summary>
    public const int LeastSpreads = 3;

    private DossierLayout? _dossier;
    private (MissionDef? Mission, int Clearance, int PageWidth) _dossierFor;
    private IReadOnlyList<BadgeKind> _offered = [], _earnedNow = [], _newBadges = [];
    private LevelDef? _site;

    /// <summary>The width of the picture the screens are drawn on, in its own pixels: the window says. A dossier's pages are laid out for it.</summary>
    public int PaperWidth { get; set; } = 364;

    /// <summary>Where every word of the open dossier goes: laid out afresh when the case, the clearance or the picture's width changes.</summary>
    public DossierLayout Dossier
    {
        get
        {
            (MissionDef?, int, int) wanted = (_mission, Clearance, DossierLayout.PageWidthFor(PaperWidth));
            if (_dossier is null || wanted != _dossierFor)
            {
                _dossierFor = wanted;
                _dossier = new DossierLayout(_mission, Clearance, wanted.Item3, DossierLayout.Issued(_mission, Clearance));
            }

            return _dossier;
        }
    }

    private StoryLayout? _story;
    private (PersonnelFile? File, StoryProgress? Pretend, int PageWidth, int Act) _storyFor;
    private StoryProgress? _storyPretend;

    /// <summary>How far the open file has got through the story; or, for a picture of the story dossier, how far it was asked to pretend.</summary>
    public StoryProgress StoryProgress => _storyPretend ?? Cases.StoryProgressOf(File, _custom, Act);

    /// <summary>Where every word of the story dossier goes for the open file: laid out afresh when the file or the picture's width changes.</summary>
    public StoryLayout Story
    {
        get
        {
            (PersonnelFile?, StoryProgress?, int, int) wanted = (File, _storyPretend, DossierLayout.PageWidthFor(PaperWidth), Act);
            if (_story is null || !ReferenceEquals(wanted.Item1, _storyFor.File) || !ReferenceEquals(wanted.Item2, _storyFor.Pretend) || wanted.Item3 != _storyFor.PageWidth || wanted.Item4 != _storyFor.Act)
            {
                _storyFor = wanted;
                _story = new StoryLayout(StoryBook.Pages(StoryProgress, Act), wanted.Item3);
            }

            return _story;
        }
    }

    /// <summary>How many spreads the open dossier has.</summary>
    public int SpreadCount => Dossier.Spreads.Count;

    /// <summary>The badges up for grabs on the case whose folder is open, the SilverSight badge last; empty if it offers none.</summary>
    public IReadOnlyList<BadgeKind> BadgesOnOffer => _offered;

    private readonly Dictionary<string, IReadOnlyList<BadgeKind>> _offeredByCase = [];

    /// <summary>The badges up for grabs on any case on the desk; empty for one with no level. Worked out once each time the desk is opened.</summary>
    public IReadOnlyList<BadgeKind> BadgesFor(CaseEntry entry)
    {
        if (!_offeredByCase.TryGetValue(entry.Id, out IReadOnlyList<BadgeKind>? offered))
        {
            offered = entry.Built && Cases.LevelOf(entry, _custom) is LevelDef level ? Badges.OnOffer(level) : [];
            _offeredByCase[entry.Id] = offered;
        }

        return offered;
    }

    /// <summary>On the report: the badges the run just finished earned, and those of them never held before.</summary>
    public IReadOnlyList<BadgeKind> BadgesThisRun => _earnedNow;

    /// <inheritdoc cref="BadgesThisRun"/>
    public IReadOnlyList<BadgeKind> BadgesNew => _newBadges;

    /// <summary>The clearances, as the sim names them.</summary>
    public static IReadOnlyList<string> ClearanceIds { get; } = ["agent", "secret", "covert"];

    private readonly FileCabinet _cabinet;
    private readonly LevelFiles? _custom;
    private List<CaseEntry> _cases = [];
    private IReadOnlyList<string> _report = [];
    private MissionDef? _mission;
    private int _picked;
    private int _shredding = -1;
    private float _clock;
    private string _note = string.Empty;
    private string? _withdrawn;
    private string _cause = string.Empty;
    private (int Done, int Of) _objectives;
    private float _fieldSeconds;

    /// <summary>Starts at the credits.</summary>
    /// <param name="cabinet">The save files.</param>
    /// <param name="custom">The player's own levels, or null for none.</param>
    public ScreenFlow(FileCabinet cabinet, LevelFiles? custom)
    {
        _cabinet = cabinet;
        _custom = custom;
        _settingsFolder = Path.GetDirectoryName(cabinet.PathOf(0)) ?? string.Empty;
        Settings = GameSettings.Load(_settingsFolder);
    }

    private readonly string _settingsFolder;
    private float _turnClock = 10f;

    /// <summary>What the player has set. Read at launch; saved whenever one is changed.</summary>
    public GameSettings Settings { get; private set; }

    /// <summary>Seconds since the dossier's page was last turned, and which way it went: for the turn's quarter second of motion.</summary>
    public float SincePageTurn => _turnClock;

    /// <inheritdoc cref="SincePageTurn"/>
    public bool PageTurnedForward { get; private set; }

    /// <summary>The file just shredded, while the drawer still shows it going; −1 for none.</summary>
    public int LastShredded { get; private set; } = -1;

    /// <summary>The id of the case just closed, while the desk still shows its stamp landing; null for none.</summary>
    public string? JustClosed { get; private set; }

    /// <summary>The screen showing.</summary>
    public FlowScreen Screen { get; private set; }

    /// <summary>The save file open, from 0; −1 before one is chosen.</summary>
    public int Slot { get; private set; } = -1;

    /// <summary>What the open file holds.</summary>
    public PersonnelFile File { get; private set; } = new();

    /// <summary>The clearance chosen: 0 Agent, 1 Secret Agent, 2 Covert Agent.</summary>
    public int Clearance { get; private set; } = 1;

    /// <summary>The case whose folder is open, or that is being played.</summary>
    public CaseEntry? Case { get; private set; }

    /// <summary>Which spread of the dossier is open, from 0.</summary>
    public int Spread { get; private set; }

    // What the screens' drawing needs to know beyond the plain lines of View(): all of it read only.

    /// <summary>The line or thing picked out on the screen showing.</summary>
    public int Picked => _picked;

    /// <summary>Seconds the screen showing has been up.</summary>
    public float Clock => _clock;

    /// <summary>The note under the screen: a stamp, a reason, or nothing.</summary>
    public string Note => _note;

    /// <summary>On the shred screen: the file being asked about, or −1 while one is still being chosen.</summary>
    public int Shredding => _shredding;

    /// <summary>The folders on the desk, in order.</summary>
    public IReadOnlyList<CaseEntry> Desk => _cases;

    /// <summary>The id of the case just abandoned, whose folder is stamped; null for none.</summary>
    public string? Withdrawn => _withdrawn;

    /// <summary>The briefing and objectives of the case whose folder is open; null if it has none.</summary>
    public MissionDef? Mission => _mission;

    /// <summary>The level of the case whose folder is open, for the plan of the site; null if it can't be had.</summary>
    public LevelDef? Site
    {
        get => _site;
        private set
        {
            _site = value;
            _offered = value is null ? [] : Badges.OnOffer(value);
        }
    }

    /// <summary>The after-action report's lines.</summary>
    public IReadOnlyList<string> Report => _report;

    /// <summary>Where the run's shots landed, drawn on the report in place of its line of hits.</summary>
    public HitCount? Hits { get; private set; }

    /// <summary>For the casualty form: what did it, the time in the field, and objectives done out of how many.</summary>
    public (string Cause, float Seconds, int Done, int Of) Casualty => (_cause, _fieldSeconds, _objectives.Done, _objectives.Of);

    /// <summary>What a card in the drawer holds, as last read: null for a blank card. <paramref name="damaged"/> is true if it can't be read.</summary>
    public PersonnelFile? CardAt(int slot, out bool damaged)
    {
        damaged = slot is >= 0 and < FileCabinet.Slots && _cardDamaged[slot];
        return slot is >= 0 and < FileCabinet.Slots ? _cards[slot] : null;
    }

    private readonly PersonnelFile?[] _cards = new PersonnelFile?[FileCabinet.Slots];
    private readonly bool[] _cardDamaged = new bool[FileCabinet.Slots];

    /// <summary>Reads the three cards afresh: on reaching the drawer, and after anything that changes one.</summary>
    private void ReadTheCards()
    {
        for (int slot = 0; slot < FileCabinet.Slots; slot++)
        {
            _cards[slot] = _cabinet.Load(slot, out string note);
            _cardDamaged[slot] = _cards[slot] is null && note.Length > 0;
        }
    }

    /// <summary>True on the casualty screen once the form is up: before that the view is still the mission's.</summary>
    public bool FormIsUp => Screen == FlowScreen.Casualty && _clock >= DeathFormSeconds;

    /// <summary>True when a screen of the flow has the picture: anything but the mission itself, and the moment of dying before the form.</summary>
    public bool HasThePicture => Screen != FlowScreen.Mission && (Screen != FlowScreen.Casualty || FormIsUp);

    /// <summary>Time passing: the credits and the spy move on by themselves, and the casualty form comes up.</summary>
    public void Advance(float seconds)
    {
        if (Screen == FlowScreen.EndCredits && CreditsHeld)
        {
            return;
        }

        _clock += seconds;
        _turnClock += seconds;
        if (Screen == FlowScreen.Credits && _clock >= CreditsSeconds)
        {
            Go(FlowScreen.Spy);
        }
        else if (Screen == FlowScreen.Spy && _clock >= SpySeconds)
        {
            Go(FlowScreen.Title);
        }
        else
        {
            AdvanceEnding();
        }
    }

    /// <summary>Goes straight to the title, as a key does during the credits or the spy.</summary>
    public void SkipIntro()
    {
        if (Screen is FlowScreen.Credits or FlowScreen.Spy)
        {
            Go(FlowScreen.Title);
        }
    }

    /// <summary>One press of a key. Returns what the game should do about it, if anything.</summary>
    public FlowRequest Press(FlowKey key)
    {
        if (key is FlowKey.Up or FlowKey.Down or FlowKey.Back)
        {
            _note = string.Empty;
        }

        switch (Screen)
        {
            case FlowScreen.Credits or FlowScreen.Spy:
                Go(FlowScreen.Title);
                break;

            case FlowScreen.Title:
                // Any key but back. There is nothing behind the title to go back to.
                if (key != FlowKey.Back)
                {
                    Go(FlowScreen.Files, Math.Max(0, Slot));
                }

                break;

            case FlowScreen.Files:
                return PressFiles(key);

            case FlowScreen.Shred:
                PressShred(key);
                break;

            case FlowScreen.CreditsChoice:
                PressCreditsChoice(key);
                break;

            case FlowScreen.Clearance:
                if (key is FlowKey.Left or FlowKey.Up)
                {
                    _picked = Math.Max(0, _picked - 1);
                }
                else if (key is FlowKey.Right or FlowKey.Down)
                {
                    _picked = Math.Min(CaseLadder.Clearances - 1, _picked + 1);
                }
                else if (key == FlowKey.Back)
                {
                    Go(FlowScreen.Files, Slot);
                }
                else if (key is FlowKey.Confirm or FlowKey.Start)
                {
                    Clearance = _picked;
                    File = File with { LastClearance = Clearance };
                    Save();
                    OpenCases(null);
                }

                break;

            case FlowScreen.Cases:
                return PressCases(key);

            case FlowScreen.Dossier:
                return PressDossier(key);

            case FlowScreen.Story:
                PressStory(key);
                break;

            case FlowScreen.Feats:
                PressFeats(key);
                break;

            case FlowScreen.Casualty:
                return PressCasualty(key);

            case FlowScreen.Report:
                // An act's last case: its ending first, and the desk and its stamp after the credits (R36, R59).
                if (ActEndedBy(Case) is int ended and > 0)
                {
                    BeginEnding(Case, closed: true, Ending.ScenesOf(ended)[0]);
                    break;
                }

                // Continue, by any key: back to the desk, with the stamp on the folder.
                OpenCases(Case);
                _note = "CLOSED.";
                JustClosed = Case?.Id;
                break;

            case FlowScreen.Ending or FlowScreen.EndCredits:
                PressEnding(key);
                break;

            case FlowScreen.Settings:
                // Each setting, then the way back. Confirm, left or right switches the one picked.
                Move(key, Settings.Lines.Count + 1);
                if (key == FlowKey.Back || (key == FlowKey.Confirm && _picked == Settings.Lines.Count))
                {
                    Go(FlowScreen.Files, DrawerSettings);
                }
                else if (key is FlowKey.Confirm or FlowKey.Left or FlowKey.Right && _picked < Settings.Lines.Count)
                {
                    Settings = key == FlowKey.Confirm ? Settings.Toggled(_picked) : Settings.Changed(_picked, key == FlowKey.Left ? -1 : 1);
                    _note = Settings.Save(_settingsFolder) ? string.Empty : "COULDN'T BE SAVED. IT HOLDS UNTIL YOU QUIT.";
                }

                break;
        }

        return default;
    }

    /// <summary>
    /// Sets the settings from somewhere other than the drawer's sheet (the pause menu's options, R35) and
    /// keeps them, as the sheet does. False if they couldn't be written; they still hold for this run.
    /// </summary>
    public bool ChangeSettings(GameSettings settings)
    {
        Settings = settings;
        return Settings.Save(_settingsFolder);
    }

    /// <summary>The mission was completed: the case is closed in the file at once, and the report comes up.</summary>
    /// <param name="seconds">How long it took.</param>
    /// <param name="report">The report's lines, as the mission loop writes them.</param>
    /// <param name="earned">The badges the run earned (<see cref="Badges.Earned"/>); null for none.</param>
    /// <param name="found">The quest items held at the end, by the level's names for them; null for none. Kept for the story dossier.</param>
    /// <param name="choices">The story's choices this run made, by name (<see cref="StoryChoices.Made"/>); null for none. The latest run's stand.</param>
    /// <param name="hits">Where its shots landed; null to leave them in the report's own words.</param>
    public void Completed(float seconds, IReadOnlyList<string> report, IReadOnlyList<BadgeKind>? earned = null, IReadOnlyList<string>? found = null,
        IReadOnlyList<(string Name, bool Made)>? choices = null, HitCount? hits = null)
    {
        Hits = hits;
        _earnedNow = earned ?? [];
        _newBadges = [];
        if (Case is CaseEntry closed)
        {
            _newBadges = [.. _earnedNow.Where(badge => !File.HasBadge(closed.Id, badge))];
            File = File.WithClosed(closed.Id, Clearance, seconds).WithBadges(closed.Id, _earnedNow).WithFound(closed.Id, found ?? []);
            foreach ((string name, bool made) in choices ?? [])
            {
                File = File.WithChoice(closed.Id, name, made);
            }

            Save();
            KeepFeats([]);
        }

        _report = report;
        _withdrawn = null;
        Go(FlowScreen.Report);
    }

    /// <summary>Whether the long scene of the case being played has been sat through before, by whoever's file this is.</summary>
    public bool SceneSeen => Case is CaseEntry playing && File.HasSeenScene(playing.Id);

    /// <summary>The long scene of the case being played has been sat through. Kept at once: whoever quits before the end has still seen it.</summary>
    public void NoteSceneSeen()
    {
        if (Case is CaseEntry playing && !SceneSeen)
        {
            File = File.WithSceneSeen(playing.Id);
            Save();
        }
    }

    /// <summary>The player died. The view stays the mission's for a moment; then the casualty form.</summary>
    /// <param name="cause">What did it, in a word or two: GUNFIRE, BLAST, FALL.</param>
    /// <param name="seconds">Time in the field this attempt.</param>
    /// <param name="done">Objectives done.</param>
    /// <param name="of">Objectives there were.</param>
    public void Died(string cause, float seconds, int done, int of)
    {
        FailedAlive = false;
        _cause = cause;
        _fieldSeconds = seconds;
        _objectives = (done, of);
        File = File with { FieldSeconds = File.FieldSeconds + MathF.Max(0f, seconds) };
        Save();
        Go(FlowScreen.Casualty);
    }

    /// <summary>The mission ended with the player alive and nothing left to play for (<see cref="MissionOutcome.Failed"/>): the same form, saying so.</summary>
    /// <param name="cause">What happened: THE MISSILE HAS GONE.</param>
    /// <param name="seconds">Time in the field this attempt.</param>
    /// <param name="done">Objectives done.</param>
    /// <param name="of">Objectives there were.</param>
    public void Failed(string cause, float seconds, int done, int of)
    {
        Died(cause, seconds, done, of);
        FailedAlive = true;
    }

    /// <summary>On the casualty screen: true when nobody died, and the form is a failed mission's.</summary>
    public bool FailedAlive { get; private set; }

    /// <summary>The mission was given up from the pause menu: back to the desk, the folder stamped, nothing lost.</summary>
    public void Abandon(float seconds)
    {
        File = File with { FieldSeconds = File.FieldSeconds + MathF.Max(0f, seconds) };
        Save();
        _withdrawn = Case?.Id;
        OpenCases(Case);
        _note = "WITHDRAWN. NOTHING IS HELD AGAINST YOU.";
    }

    /// <summary>
    /// Jumps to a screen, for a picture of it, choosing whatever it needs on the way: the first file, the
    /// middle clearance, the stand-in case. Returns false if there is no such screen.
    /// </summary>
    /// <param name="bay">A built campaign level's one-word name, to open its case instead of the stand-in's; null for the stand-in.</param>
    public bool JumpTo(string screen, string? bay = null)
    {
        // "act2.cases", "act3.story@1e", "act2.dossier": the same screens in a later act, whatever the file has closed;
        // "act3.cases@4" is its desk with four cases closed.
        screen = PretendFrom(screen);
        CaseEntry opened = Cases.WithLevel(bay) ?? (Act == 1 ? Cases.Rig : Cases.CasesOf(Act)[screen.StartsWith("cases", StringComparison.OrdinalIgnoreCase) ? Math.Min(_storyPretend?.ClosedCount ?? 0, StoryProgress.Missions - 1) : 0]);

        // "dossier2" and "dossier3" are the dossier's second and third spreads, and so on up to nine.
        int spread = 0;
        if (screen.StartsWith("dossier", StringComparison.OrdinalIgnoreCase) && screen.Length == 8 && screen[7] is >= '1' and <= '9')
        {
            spread = screen[7] - '1';
            screen = "dossier";
        }

        // "story", "story3" for its third spread, and "story3@6e" for that spread as a file would see it
        // with the first six missions closed and their evidence found ("@6" without).
        if (screen.StartsWith("story", StringComparison.OrdinalIgnoreCase))
        {
            string rest = screen[5..];
            int mark = rest.IndexOf('@');
            string page = mark >= 0 ? rest[..mark] : rest, stage = mark >= 0 ? rest[(mark + 1)..] : string.Empty;
            bool withEvidence = stage.EndsWith('e');
            if ((page.Length > 0 && !int.TryParse(page, out spread)) || (mark >= 0 && !int.TryParse(stage.TrimEnd('e'), out _)))
            {
                return false;
            }

            Slot = 0;
            File = _cabinet.Load(0, out _) ?? new PersonnelFile();
            Clearance = File.LastClearance;
            _storyPretend = mark >= 0 ? StoryProgress.Through(int.Parse(stage.TrimEnd('e')), withEvidence) : null;
            OpenCases(Cases.StoryOf(Act));
            Case = Cases.StoryOf(Act);
            Go(FlowScreen.Story);
            Spread = Math.Clamp(spread - 1, 0, Story.Spreads.Count - 1);
            return true;
        }

        // "feats", "feats4" for its fourth page, "feats0" for the folder shut, and "feats4@20" for that page as a file with the first twenty of the act's earned would see it.
        if (screen.StartsWith("feats", StringComparison.OrdinalIgnoreCase))
        {
            return JumpToFeats(screen[5..]);
        }

        // "ending.escape", "ending.office", "ending.room", "ending.credits": a scene of the ending, or its credits.
        if (JumpToEnding(screen.ToLowerInvariant()))
        {
            return true;
        }

        // An act with no ending yet has no such screen: it must not open an empty one.
        if (string.Equals(screen, "ending", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (!Enum.TryParse(screen, ignoreCase: true, out FlowScreen wanted) &&screen.ToLowerInvariant() is not ("death" or "failed"))
        {
            return false;
        }

        FailedAlive = string.Equals(screen, "failed", StringComparison.OrdinalIgnoreCase);
        if (FailedAlive || string.Equals(screen, "death", StringComparison.OrdinalIgnoreCase))
        {
            wanted = FlowScreen.Casualty;
        }

        Go(wanted);
        if (wanted is FlowScreen.Credits or FlowScreen.Spy or FlowScreen.Title or FlowScreen.Files or FlowScreen.Shred or FlowScreen.CreditsChoice)
        {
            return true;
        }

        Slot = 0;
        File = _cabinet.Load(0, out _) ?? new PersonnelFile();
        Clearance = _picked = File.LastClearance;
        if (wanted != FlowScreen.Clearance)
        {
            OpenCases(opened);
            Case = opened;
            _mission = Cases.MissionOf(opened, _custom);
            Site = Cases.LevelOf(opened, _custom);
            Hits ??= new HitCount(12, 34, 105);
            _report = _report.Count > 0 ? _report : ["DIFFICULTY      COVERT AGENT", "TIME            17:42   TO BEAT 10:00", "SHOTS           231", "ACCURACY        65%", Hud.MissionReport.HitsLabel, "KILLS           24", "KNOCKED OUT     3", "ALARMS          1", "HOSTAGES SAFE   2 OF 3"];
            Screen = wanted;
            Spread = wanted == FlowScreen.Dossier ? Math.Min(spread, SpreadCount - 1) : 0;
            if (wanted == FlowScreen.Report && _earnedNow.Count == 0 && _offered.Count > 1)
            {
                // A picture of the report: the first two badges on offer earned, the first of them new.
                _earnedNow = [_offered[0], _offered[1]];
                _newBadges = [_offered[0]];
            }
            _picked = wanted == FlowScreen.Cases ? _picked : 0;
            _clock = wanted == FlowScreen.Casualty ? DeathFormSeconds : 0f;
            _cause = FailedAlive ? "THE MISSILE HAS GONE" : "GUNFIRE";
            _objectives = (1, _mission?.Objectives.Length ?? 0);
        }

        return true;
    }

    private FlowRequest PressFiles(FlowKey key)
    {
        // Three cards; under them, what sits on the drawer's label.
        const int shred = FileCabinet.Slots;

        // Quit is always last; the credits come before it once they have been earned (R37).
        bool credits = CreditsEarned;
        int quit = shred + DrawerLabels.Count - 1;
        Move(key, quit + 1);
        if (key == FlowKey.Back)
        {
            Go(FlowScreen.Title);
        }
        else if (key != FlowKey.Confirm)
        {
            return default;
        }
        else if (_picked == quit)
        {
            return new FlowRequest(FlowAction.Quit);
        }
        else if (_picked == DrawerSettings)
        {
            Go(FlowScreen.Settings);
        }
        else if (credits && _picked == DrawerCredits)
        {
            OpenTheDrawersCredits();
        }
        else if (_picked == shred)
        {
            _shredding = -1;
            Go(FlowScreen.Shred);
        }
        else
        {
            // A card: an empty one is started by choosing it.
            Slot = _picked;
            PersonnelFile? read = _cabinet.Load(Slot, out string note);
            if (read is null && note.Length > 0)
            {
                // Damaged beyond its backup: say so, and leave it for the player to shred.
                _note = note.ToUpperInvariant();
                Slot = -1;
                return default;
            }

            File = read ?? new PersonnelFile();
            Save();

            // What it had done before there was anybody counting (R68).
            KeepFeats([]);
            Go(FlowScreen.Clearance, File.LastClearance);
            _note = note.ToUpperInvariant();
        }

        return default;
    }

    private void PressShred(FlowKey key)
    {
        if (_shredding < 0)
        {
            // Which card.
            Move(key, FileCabinet.Slots + 1);
            if (key == FlowKey.Back || (key == FlowKey.Confirm && _picked == FileCabinet.Slots))
            {
                Go(FlowScreen.Files, FileCabinet.Slots);
            }
            else if (key == FlowKey.Confirm && _cabinet.Exists(_picked))
            {
                // Confirm first, with "no" picked.
                _shredding = _picked;
                _picked = 0;
            }
            else if (key == FlowKey.Confirm)
            {
                _note = "THAT CARD IS BLANK.";
            }

            return;
        }

        Move(key, 2);
        if (key == FlowKey.Back || (key == FlowKey.Confirm && _picked == 0))
        {
            _shredding = -1;
            Go(FlowScreen.Shred);
        }
        else if (key == FlowKey.Confirm)
        {
            int gone = _shredding;
            string result = _cabinet.Shred(gone, out string problem) ? $"FILE {gone + 1} SHREDDED." : problem.ToUpperInvariant();
            if (Slot == gone)
            {
                Slot = -1;
                File = new PersonnelFile();
            }

            _shredding = -1;
            Go(FlowScreen.Files, gone);
            _note = result;
            LastShredded = result.EndsWith("SHREDDED.", StringComparison.Ordinal) ? gone : -1;
        }
    }

    private FlowRequest PressCases(FlowKey key)
    {
        if (key is FlowKey.Left or FlowKey.Right)
        {
            TurnAct(key == FlowKey.Right ? 1 : -1);
            return default;
        }

        Move(key, _cases.Count);
        if (key == FlowKey.Back)
        {
            Go(FlowScreen.Clearance, Clearance);
            return default;
        }

        if (key is not (FlowKey.Confirm or FlowKey.Start) || _cases.Count == 0)
        {
            return default;
        }

        CaseEntry picked = _cases[_picked];
        if (picked.Source == CaseSource.Story)
        {
            // Not a case: a folder to read. Either key opens it.
            Case = picked;
            Spread = 0;
            Go(FlowScreen.Story);
            return default;
        }

        if (picked.Source == CaseSource.Feats)
        {
            OpenFeats(picked);
            return default;
        }

        if (Cases.StateOf(picked, Clearance, File) == CaseState.Sealed)
        {
            _note = picked.Bonus ? Cases.BonusSealedNote : $"SEALED. CLOSE CASE {picked.Number - 1:00} AT THIS CLEARANCE FIRST.";
            return default;
        }

        MissionDef? mission = Cases.MissionOf(picked, _custom);
        if (!picked.Built && (mission is null || key == FlowKey.Start))
        {
            _note = NotBuiltNote;
            return default;
        }

        Case = picked;
        _mission = mission;
        Site = Cases.LevelOf(picked, _custom);
        _withdrawn = null;
        if (key == FlowKey.Start)
        {
            return StartMission();
        }

        Spread = 0;
        Go(FlowScreen.Dossier);
        return default;
    }

    private FlowRequest PressDossier(FlowKey key)
    {
        switch (key)
        {
            case FlowKey.Back:
                OpenCases(Case);
                break;

            case FlowKey.Start:
                return StartMission();

            // Confirm turns the page; on the last one it starts the mission.
            case FlowKey.Confirm when Spread >= SpreadCount - 1:
                return StartMission();

            case FlowKey.Confirm or FlowKey.Right when Spread < SpreadCount - 1:
                Spread++;
                (_turnClock, PageTurnedForward) = (0f, true);
                break;

            case FlowKey.Left when Spread > 0:
                Spread--;
                (_turnClock, PageTurnedForward) = (0f, false);
                break;
        }

        return default;
    }

    /// <summary>The story dossier: the same keys as a mission's, and nothing to start. Confirm on the last spread closes it.</summary>
    private void PressStory(FlowKey key)
    {
        int count = Story.Spreads.Count;
        switch (key)
        {
            // Once the act's last case is closed, Start plays its ending again (R36, R59).
            case FlowKey.Start when EndingEarned:
                BeginEnding(Cases.StoryOf(Act), closed: false, Ending.ScenesOf(Act)[0]);
                break;

            case FlowKey.Back:
            case FlowKey.Confirm when Spread >= count - 1:
                OpenCases(Cases.StoryOf(Act));
                break;

            // Past either end lies the next act's folder, where there is one.
            case FlowKey.Right when Spread >= count - 1:
                TurnStory(1);
                break;

            case FlowKey.Left when Spread == 0:
                TurnStory(-1);
                break;

            case FlowKey.Confirm or FlowKey.Right when Spread < count - 1:
                Spread++;
                (_turnClock, PageTurnedForward) = (0f, true);
                break;

            case FlowKey.Left when Spread > 0:
                Spread--;
                (_turnClock, PageTurnedForward) = (0f, false);
                break;
        }
    }

    private FlowRequest PressCasualty(FlowKey key)
    {
        // Nothing for the first half second, so the press that was being held when the shot landed doesn't count.
        if (_clock < DeathLockSeconds)
        {
            return default;
        }

        // Before the form is up, any key brings it up. A second press then re-opens the case.
        if (_clock < DeathFormSeconds)
        {
            _clock = DeathFormSeconds;
            _picked = 0;
            return default;
        }

        Move(key, 3);
        if (key == FlowKey.Back || (key == FlowKey.Confirm && _picked == 1))
        {
            OpenCases(Case);
        }
        else if (key == FlowKey.Confirm && _picked == 2)
        {
            Go(FlowScreen.Title);
        }
        else if (key is FlowKey.Confirm or FlowKey.Start)
        {
            return StartMission();
        }

        return default;
    }

    private FlowRequest StartMission()
    {
        if (Case is { Built: false })
        {
            return NotBuiltYet();
        }

        Go(FlowScreen.Mission);
        return new FlowRequest(FlowAction.StartMission, Case, ClearanceIds[Clearance]);
    }

    /// <summary>Opens the desk for the clearance chosen, on the case just left, or the newest there is to do.</summary>
    private void OpenCases(CaseEntry? left)
    {
        Act = left?.Act ?? NewestAct();
        LayOutTheDesk();
        int at = left is null ? -1 : _cases.FindIndex(entry => entry.Id == left.Id);
        if (at < 0)
        {
            at = NewestOpen();
        }

        Go(FlowScreen.Cases, at);
    }

    private void Save()
    {
        if (Slot >= 0 && !_cabinet.Save(Slot, File, out string problem))
        {
            _note = problem.ToUpperInvariant();
        }
    }

    private void Go(FlowScreen screen, int pick = 0)
    {
        LastShredded = -1;
        JustClosed = null;
        Screen = screen;
        _picked = pick;
        _clock = 0f;
        _note = string.Empty;
        if (screen is FlowScreen.Files or FlowScreen.Shred)
        {
            // A picture's pretended progress does not outlive a visit to the drawer.
            _storyPretend = null;
            _pretendAct = 0;
            ReadTheCards();
        }
    }

    private void Move(FlowKey key, int count)
    {
        if (count > 0 && key is FlowKey.Up or FlowKey.Down)
        {
            _picked = (_picked + (key == FlowKey.Down ? 1 : count - 1)) % count;
        }
    }
}
