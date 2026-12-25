using SilverSight.Game.Screens;

namespace SilverSight.Game.Hud;

/// <summary>What a line of the pause menu does when chosen.</summary>
public enum PauseAction
{
    /// <summary>Nothing was chosen.</summary>
    None,
    /// <summary>Back to the game.</summary>
    Resume,
    /// <summary>Start the mission you are in again, from the top.</summary>
    Restart,
    /// <summary>Start in another bay. <see cref="PauseChoice.Bay"/> names it. Only with <c>--debug</c>.</summary>
    GoToBay,
    /// <summary>Step to the next difficulty. It applies when a bay next starts. Only with <c>--debug</c>.</summary>
    NextDifficulty,
    /// <summary>Swap day for night. It applies when a bay next starts. Only with <c>--debug</c>.</summary>
    SwitchTime,
    /// <summary>Give the mission up and go back to the cases (or the title, if no file is open). Asked twice.</summary>
    Abandon,
    /// <summary>Close the game.</summary>
    Quit,
    /// <summary>Open the options: the menu's lines become the settings.</summary>
    Options,
    /// <summary>A setting was chosen: it goes over, or up one. <see cref="PauseMenu.Settings"/> has the result.</summary>
    Setting,
    /// <summary>Leave the options for the menu's own lines.</summary>
    Back,
}

/// <summary>What was chosen from the pause menu.</summary>
/// <param name="Action">What to do.</param>
/// <param name="Bay">For <see cref="PauseAction.GoToBay"/>: the bay's name, as <c>--bay</c> takes it.</param>
public readonly record struct PauseChoice(PauseAction Action, string? Bay = null);

/// <summary>
/// The pause menu. As a player meets it (R35; Gavin, 25 Dec 2026: "the debug menu can go, and have actual
/// regular options only like restart, quit etc."): resume, restart the mission, options, quit to the desk,
/// quit the game. The options are the settings the file drawer's sheet has, changed here without leaving
/// the mission. It holds only what is listed and which line is picked out; the host does what is chosen.
/// </summary>
/// <remarks>
/// The list of test bays, the difficulty and the time of day that it first carried (23 Dec 2026) are
/// development tools: they are only listed when the game is started with <c>--debug</c>.
/// </remarks>
public sealed class PauseMenu
{
    /// <summary>The bays offered with <c>--debug</c>, in order, each with the words shown for it. The whole rig comes first, then the fights.</summary>
    public static IReadOnlyList<(string Bay, string Label)> Bays { get; } =
    [
        ("all", "THE WHOLE RIG"),
        ("ambush", "AMBUSH: FIVE ON THE DECK"),
        ("guards", "GUARDS: THE GARRISON"),
        ("dummy", "DUMMIES: SHOOT AND WATCH"),
        ("devices", "DEVICES: THE SECURE WING"),
        ("range", "RANGE"),
        ("move", "DRILL HALL"),
        ("deck", "DECK, EMPTY"),
        ("light", "LAMP STORE"),
    ];

    /// <summary>The difficulties, as <c>--difficulty</c> takes them, in the order the debug menu steps through.</summary>
    public static IReadOnlyList<string> Difficulties { get; } = ["agent", "secret", "covert"];

    private readonly List<PauseAction> _actions = [];
    private readonly List<string?> _bays = [];
    private readonly List<string> _main = [];
    private readonly List<string> _options = [];
    private readonly int _difficultyLine = -1;
    private readonly int _timeLine = -1;
    private readonly int _abandonLine;
    private GameSettings _settings;
    private int _picked;
    private int _pickedOption;

    /// <summary>Builds the menu.</summary>
    /// <param name="difficulty">The difficulty now set.</param>
    /// <param name="night">Whether it is set for night.</param>
    /// <param name="debug">List the development tools too: the test bays, the difficulty and the time of day.</param>
    /// <param name="settings">What the player has set; the defaults if none is given.</param>
    public PauseMenu(string difficulty, bool night, bool debug = false, GameSettings? settings = null)
    {
        Debug = debug;
        _settings = settings ?? new GameSettings();
        Add("RESUME", PauseAction.Resume);
        Add("RESTART MISSION", PauseAction.Restart);
        Add("OPTIONS", PauseAction.Options);
        if (debug)
        {
            foreach ((string bay, string label) in Bays)
            {
                Add(label, PauseAction.GoToBay, bay);
            }

            _difficultyLine = _main.Count;
            Add(string.Empty, PauseAction.NextDifficulty);
            _timeLine = _main.Count;
            Add(string.Empty, PauseAction.SwitchTime);
        }

        _abandonLine = _main.Count;
        Add(AbandonLine, PauseAction.Abandon);
        Add("QUIT GAME", PauseAction.Quit);
        Show(difficulty, night);
        WriteOptions();
    }

    /// <summary>True if the development tools are listed.</summary>
    public bool Debug { get; }

    /// <summary>True while the options are up in place of the menu's own lines.</summary>
    public bool InOptions { get; private set; }

    /// <summary>The lines showing, top to bottom: the menu's, or the options'.</summary>
    public IReadOnlyList<string> Lines => InOptions ? _options : _main;

    /// <summary>The line picked out, of those showing.</summary>
    public int Selected => InOptions ? _pickedOption : _picked;

    /// <summary>What the player has set, as the options show it. Setting it rewrites their lines.</summary>
    public GameSettings Settings
    {
        get => _settings;
        set
        {
            _settings = value;
            WriteOptions();
        }
    }

    private const string AbandonLine = "QUIT TO DESK";
    private const string AbandonAskedLine = "QUIT TO DESK: ENTER TO CONFIRM";
    private const string BackLine = "BACK";

    /// <summary>True once quitting to the desk has been chosen once: choosing it again does it. Moving away, or opening the menu, forgets it.</summary>
    public bool AbandonAsked { get; private set; }

    /// <summary>Puts the pick back on the top line of the menu's own lines: for when the menu opens.</summary>
    public void Open()
    {
        InOptions = false;
        _picked = 0;
        _pickedOption = 0;
        AskAbandon(false);
    }

    /// <summary>Moves the pick down (positive) or up, going round at the ends.</summary>
    public void Move(int lines)
    {
        int count = Lines.Count;
        if (InOptions)
        {
            _pickedOption = ((_pickedOption + lines) % count + count) % count;
        }
        else
        {
            _picked = ((_picked + lines) % count + count) % count;
        }

        AskAbandon(false);
    }

    /// <summary>Marks quitting to the desk as asked for once, or not: the line says what a second press will do.</summary>
    public void AskAbandon(bool asked)
    {
        AbandonAsked = asked;
        _main[_abandonLine] = asked ? AbandonAskedLine : AbandonLine;
    }

    /// <summary>What choosing the line picked out means. Choosing a setting has already changed it by the time this returns.</summary>
    public PauseChoice Choose()
    {
        if (!InOptions)
        {
            return new PauseChoice(_actions[_picked], _bays[_picked]);
        }

        if (_pickedOption >= _settings.Lines.Count)
        {
            return new PauseChoice(PauseAction.Back);
        }

        Settings = _settings.Toggled(_pickedOption);
        return new PauseChoice(PauseAction.Setting);
    }

    /// <summary>
    /// Pushes the setting picked out up (positive) or down: a switch goes over, a number moves one and stops
    /// at its ends. True if anything changed. Nothing happens outside the options, or on the way back.
    /// </summary>
    public bool Adjust(int by)
    {
        if (!InOptions || _pickedOption >= _settings.Lines.Count)
        {
            return false;
        }

        GameSettings changed = _settings.Changed(_pickedOption, by);
        bool different = changed != _settings;
        Settings = changed;
        return different;
    }

    /// <summary>Shows the options in place of the menu's lines, picked at the top.</summary>
    public void EnterOptions()
    {
        InOptions = true;
        _pickedOption = 0;
        AskAbandon(false);
    }

    /// <summary>Back from the options to the menu's own lines, with OPTIONS still picked.</summary>
    public void LeaveOptions() => InOptions = false;

    /// <summary>Rewrites the two debug lines that show a setting. Without <c>--debug</c> there are none and nothing changes.</summary>
    public void Show(string difficulty, bool night)
    {
        if (_difficultyLine >= 0)
        {
            _main[_difficultyLine] = "DIFFICULTY: " + difficulty.ToUpperInvariant();
            _main[_timeLine] = night ? "TIME: NIGHT" : "TIME: DAY";
        }
    }

    /// <summary>The difficulty after one in the menu's order; an unknown one goes to the middle.</summary>
    public static string DifficultyAfter(string difficulty)
    {
        for (int i = 0; i < Difficulties.Count; i++)
        {
            if (string.Equals(Difficulties[i], difficulty, StringComparison.OrdinalIgnoreCase))
            {
                return Difficulties[(i + 1) % Difficulties.Count];
            }
        }

        return Difficulties[1];
    }

    private void WriteOptions()
    {
        _options.Clear();
        foreach ((string name, string value) in _settings.Lines)
        {
            _options.Add(WristComputer.Pair(name.ToUpperInvariant(), value, 20));
        }

        _options.Add(BackLine);
    }

    private void Add(string line, PauseAction action, string? bay = null)
    {
        _main.Add(line);
        _actions.Add(action);
        _bays.Add(bay);
    }
}
