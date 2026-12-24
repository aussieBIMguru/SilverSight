namespace SilverSight.Game.Hud;

/// <summary>What a line of the pause menu does when chosen.</summary>
public enum PauseAction
{
    /// <summary>Nothing was chosen.</summary>
    None,
    /// <summary>Back to the game.</summary>
    Resume,
    /// <summary>Start the bay you are in again, from the top.</summary>
    Restart,
    /// <summary>Start in another bay. <see cref="PauseChoice.Bay"/> names it.</summary>
    GoToBay,
    /// <summary>Step to the next difficulty. It applies when a bay next starts.</summary>
    NextDifficulty,
    /// <summary>Swap day for night. It applies when a bay next starts.</summary>
    SwitchTime,
    /// <summary>Give the mission up and go back to the cases (or the title, if no file is open). Asked twice.</summary>
    Abandon,
    /// <summary>Close the game.</summary>
    Quit,
}

/// <summary>What was chosen from the pause menu.</summary>
/// <param name="Action">What to do.</param>
/// <param name="Bay">For <see cref="PauseAction.GoToBay"/>: the bay's name, as <c>--bay</c> takes it.</param>
public readonly record struct PauseChoice(PauseAction Action, string? Bay = null);

/// <summary>
/// The pause menu (Gavin, 23 Dec 2026): Escape stops the game instead of closing it, and offers the test
/// bays to start in, the fights first, with the difficulty and the time of day beside them. It holds only
/// what is listed and which line is picked out; the host does what is chosen.
/// </summary>
/// <remarks>
/// A stand-in until the real menus (after M5). The bays are the same ones <c>--bay</c> takes.
/// </remarks>
public sealed class PauseMenu
{
    /// <summary>The bays offered, in order, each with the words shown for it. The whole rig comes first, then the fights.</summary>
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

    /// <summary>The difficulties, as <c>--difficulty</c> takes them, in the order the menu steps through.</summary>
    public static IReadOnlyList<string> Difficulties { get; } = ["agent", "secret", "covert"];

    private readonly List<PauseAction> _actions = [];
    private readonly List<string?> _bays = [];
    private readonly List<string> _lines = [];
    private int _difficultyLine;
    private int _timeLine;

    /// <summary>Builds the menu.</summary>
    /// <param name="difficulty">The difficulty now set.</param>
    /// <param name="night">Whether it is set for night.</param>
    public PauseMenu(string difficulty, bool night)
    {
        Add("RESUME", PauseAction.Resume);
        Add("START AGAIN", PauseAction.Restart);
        foreach ((string bay, string label) in Bays)
        {
            Add(label, PauseAction.GoToBay, bay);
        }

        _difficultyLine = _lines.Count;
        Add(string.Empty, PauseAction.NextDifficulty);
        _timeLine = _lines.Count;
        Add(string.Empty, PauseAction.SwitchTime);
        _abandonLine = _lines.Count;
        Add(AbandonLine, PauseAction.Abandon);
        Add("QUIT", PauseAction.Quit);
        Show(difficulty, night);
    }

    /// <summary>The lines, top to bottom.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>The line picked out.</summary>
    public int Selected { get; private set; }

    private const string AbandonLine = "ABANDON THE CASE";
    private const string AbandonAskedLine = "ABANDON: ENTER TO CONFIRM";
    private readonly int _abandonLine;

    /// <summary>True once abandoning has been chosen once: choosing it again does it. Moving away, or opening the menu, forgets it.</summary>
    public bool AbandonAsked { get; private set; }

    /// <summary>Puts the pick back on the top line: for when the menu opens.</summary>
    public void Open()
    {
        Selected = 0;
        AskAbandon(false);
    }

    /// <summary>Moves the pick down (positive) or up, going round at the ends.</summary>
    public void Move(int lines)
    {
        Selected = ((Selected + lines) % _lines.Count + _lines.Count) % _lines.Count;
        AskAbandon(false);
    }

    /// <summary>Marks abandoning as asked for once, or not: the line says what a second press will do.</summary>
    public void AskAbandon(bool asked)
    {
        AbandonAsked = asked;
        _lines[_abandonLine] = asked ? AbandonAskedLine : AbandonLine;
    }

    /// <summary>What choosing the line picked out means.</summary>
    public PauseChoice Choose() => new(_actions[Selected], _bays[Selected]);

    /// <summary>Rewrites the two lines that show a setting.</summary>
    public void Show(string difficulty, bool night)
    {
        _lines[_difficultyLine] = "DIFFICULTY: " + difficulty.ToUpperInvariant();
        _lines[_timeLine] = night ? "TIME: NIGHT" : "TIME: DAY";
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

    private void Add(string line, PauseAction action, string? bay = null)
    {
        _lines.Add(line);
        _actions.Add(action);
        _bays.Add(bay);
    }
}
