using SilverSight.Sim;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Game.Hud;

/// <summary>The pages of the wrist computer, in the order they are turned through.</summary>
public enum WristPage
{
    /// <summary>What there is to do, and what is done.</summary>
    Objectives,
    /// <summary>The briefing.</summary>
    Briefing,
    /// <summary>What is carried.</summary>
    Kit,
    /// <summary>Health, armour, the clock and the count so far.</summary>
    Status,
    /// <summary>Resume, restart, options, quit to the desk, quit the game.</summary>
    Menu,
}

/// <summary>
/// The wrist computer (BRIEF §11): what pausing shows. Five pages of plain lines: objectives, briefing, what
/// you carry, how you are, and the menu the pause screen used to be. It holds which page is up and which
/// line is picked, and writes the lines; the host turns the pages and does what is chosen.
/// </summary>
public sealed class WristComputer
{
    /// <summary>The most characters a line of the screen holds; longer ones are wrapped.</summary>
    public const int LineWidth = 44;

    /// <summary>The most lines the screen shows at once.</summary>
    public const int ScreenRows = 14;

    private static readonly string[] Names = ["OBJECTIVES", "BRIEFING", "KIT", "STATUS", "MENU"];
    private readonly List<string> _lines = [];
    private readonly List<string> _carried = [];

    /// <summary>Makes one, with the menu it carries.</summary>
    public WristComputer(PauseMenu menu) => Menu = menu;

    /// <summary>The last page: the pause menu as it was.</summary>
    public PauseMenu Menu { get; }

    /// <summary>The page showing.</summary>
    public WristPage Page { get; private set; }

    /// <summary>The page's name on each tab, in order.</summary>
    public static IReadOnlyList<string> Tabs => Names;

    /// <summary>The lines of the page showing.</summary>
    public IReadOnlyList<string> Lines => _lines;

    /// <summary>The line picked out, on the menu page; −1 on the others, where nothing is chosen.</summary>
    public int Selected => Page != WristPage.Menu ? -1 : Sheets > 1 ? Menu.Selected - Sheet * SheetRows : Menu.Selected;

    /// <summary>What the page is headed with: the mission's name, or the page's.</summary>
    public string Title { get; private set; } = string.Empty;

    /// <summary>Opens it: on the objectives if there are any, on the menu if there is nothing to do here.</summary>
    public void Open(GameSim sim)
    {
        Menu.Open();
        Page = sim.Mission.Objectives.Count > 0 ? WristPage.Objectives : WristPage.Menu;
        Sheet = 0;
        Write(sim);
    }

    /// <summary>Turns to the next page (positive) or the one before, going round at the ends.</summary>
    public void Turn(int pages, GameSim sim)
    {
        Page = (WristPage)((((int)Page + pages) % Names.Length + Names.Length) % Names.Length);
        Sheet = 0;
        Write(sim);
    }

    /// <summary>
    /// Moves the pick on the menu page. On any other page it turns to the next or the last sheet of a page
    /// too long for the screen, so the whole of a long briefing can be read (Gavin, 24 Dec 2026: "cant
    /// scroll down or go next page to read the rest after ...").
    /// </summary>
    public void Move(int lines, GameSim sim)
    {
        if (Page == WristPage.Menu)
        {
            Menu.Move(lines);
        }
        else
        {
            Sheet += Math.Sign(lines);
        }

        Write(sim);
    }

    /// <summary>What heads the menu page while the options are up.</summary>
    public const string OptionsTitle = "OPTIONS    A D OR ENTER: CHANGE";

    /// <summary>
    /// A sideways key on the menu page's options changes the setting picked out, and is not a page turn.
    /// True if the key was taken; then <see cref="PauseMenu.Settings"/> may have changed.
    /// </summary>
    public bool Adjust(int by, GameSim sim)
    {
        if (Page != WristPage.Menu || !Menu.InOptions)
        {
            return false;
        }

        Menu.Adjust(by);
        Write(sim);
        return true;
    }

    /// <summary>Which sheet of a long page is showing, from 0. A page that fits the screen has one.</summary>
    public int Sheet { get; private set; }

    /// <summary>How many sheets the page showing has.</summary>
    public int Sheets { get; private set; } = 1;

    /// <summary>Lines of the page's own words on each sheet of a long page: the last row says which sheet it is.</summary>
    public const int SheetRows = ScreenRows - 1;

    /// <summary>What Enter means: the menu's choice on the menu page; back to the game on any other.</summary>
    public PauseChoice Choose() => Page == WristPage.Menu ? Menu.Choose() : new PauseChoice(PauseAction.Resume);

    /// <summary>Writes the page afresh from the sim. Call after anything that changes what it would say.</summary>
    public void Write(GameSim sim)
    {
        _lines.Clear();
        Mission mission = sim.Mission;
        Title = (mission.Def?.Title ?? Names[(int)Page]).ToUpperInvariant();
        switch (Page)
        {
            case WristPage.Objectives:
                WriteObjectives(mission, sim.Difficulty.Name);
                break;

            case WristPage.Briefing:
                foreach (string paragraph in mission.Def?.Briefing ?? [])
                {
                    Wrap(paragraph.ToUpperInvariant(), _lines);
                    _lines.Add(string.Empty);
                }

                // Then what each of the people who briefed you had to say, under their name (R35).
                foreach (DossierNote note in mission.Def?.Notes ?? [])
                {
                    _lines.Add(Screens.DossierLayout.SectionName(note.From) + ":");
                    Wrap(note.Text.ToUpperInvariant(), _lines);
                    _lines.Add(string.Empty);
                }

                if (_lines.Count == 0)
                {
                    _lines.Add("NO BRIEFING FOR THIS PLACE.");
                }

                break;

            case WristPage.Kit:
                _carried.Clear();
                sim.Devices.ListInventory(_carried);
                _lines.AddRange(_carried.Select(line => line.ToUpperInvariant()));
                if (_lines.Count == 0)
                {
                    _lines.Add("NOTHING BUT YOUR GUNS.");
                }

                break;

            case WristPage.Status:
                MissionStats stats = mission.Stats;
                _lines.Add(Pair("HEALTH", $"{MathF.Ceiling(sim.Vitals.Health):0}"));
                _lines.Add(Pair("ARMOUR", $"{MathF.Ceiling(sim.Vitals.Armour):0}"));
                _lines.Add(string.Empty);
                _lines.Add(Pair("TIME", MissionReport.Clock(stats.Seconds)));
                _lines.Add(Pair("SHOTS", $"{stats.Shots}"));
                _lines.Add(Pair("KILLS", $"{stats.Kills}"));
                _lines.Add(Pair("KNOCKED OUT", $"{stats.KnockOuts}"));
                _lines.Add(Pair("ALARMS", $"{stats.Alarms}"));
                if (sim.People.Hostages > 0)
                {
                    _lines.Add(Pair("HOSTAGES SAFE", $"{sim.People.HostagesSafe} OF {sim.People.Hostages}"));
                }

                _lines.Add(Pair("DIFFICULTY", MissionReport.DifficultyName(sim.Difficulty.Name)));
                break;

            default:
                // In the options the sideways keys change a setting, so the heading says so.
                Title = Menu.InOptions ? OptionsTitle : Title;
                _lines.AddRange(Menu.Lines);
                break;
        }

        // A page longer than the screen is cut into sheets, and its last row says which is up and how to
        // turn them. Nothing is dropped: it used to end in "..." with the rest out of reach.
        while (_lines.Count > 0 && _lines[^1].Length == 0)
        {
            _lines.RemoveAt(_lines.Count - 1);
        }

        Sheets = _lines.Count <= ScreenRows ? 1 : (_lines.Count + SheetRows - 1) / SheetRows;

        // A menu too long for the screen (the debug list) shows the sheet its pick is on.
        Sheet = Page == WristPage.Menu && Sheets > 1 ? Menu.Selected / SheetRows : Math.Clamp(Sheet, 0, Sheets - 1);
        if (Sheets > 1)
        {
            int from = Sheet * SheetRows, count = Math.Min(SheetRows, _lines.Count - from);
            _lines.RemoveRange(from + count, _lines.Count - from - count);
            _lines.RemoveRange(0, from);
            while (_lines.Count < SheetRows)
            {
                _lines.Add(string.Empty);
            }

            _lines.Add($"SHEET {Sheet + 1} / {Sheets}     W S: MORE");
        }
    }

    /// <summary>A label and its value, the value starting at a fixed column.</summary>
    public static string Pair(string label, string value, int column = 16) => label.PadRight(column) + value;

    /// <summary>The mark an objective is listed with.</summary>
    public static string MarkOf(ObjectiveState state) => state switch
    {
        ObjectiveState.Done => "(+)",
        ObjectiveState.Failed => "(X)",
        _ => "( )",
    };

    /// <summary>What an objective's second and later rows start with, which puts them under its words and not its mark.</summary>
    private const string UnderTheWords = "    ";

    /// <summary>
    /// How the objective a row belongs to stands: '+' done, 'X' failed, or a space for anything else. A row that carries on from the
    /// one above stands as that one does, so that the whole of a long objective is coloured and not only its first row.
    /// </summary>
    public static char StandingOf(IReadOnlyList<string> lines, int row)
    {
        while (row > 0 && lines[row].StartsWith(UnderTheWords, StringComparison.Ordinal))
        {
            row--;
        }

        return lines[row].StartsWith("(+)", StringComparison.Ordinal) ? '+' : lines[row].StartsWith("(X)", StringComparison.Ordinal) ? 'X' : ' ';
    }

    /// <summary>Breaks a line at spaces so no piece is wider than the screen.</summary>
    public static void Wrap(string text, List<string> into, int width = LineWidth, string indent = "")
    {
        string rest = text.Trim();
        bool first = true;
        while (rest.Length > 0)
        {
            int room = width - (first ? 0 : indent.Length);
            if (rest.Length <= room)
            {
                into.Add((first ? string.Empty : indent) + rest);
                return;
            }

            int cut = rest.LastIndexOf(' ', room);
            cut = cut <= 0 ? room : cut;
            into.Add((first ? string.Empty : indent) + rest[..cut].TrimEnd());
            rest = rest[cut..].TrimStart();
            first = false;
        }
    }

    private void WriteObjectives(Mission mission, string difficulty)
    {
        if (mission.Objectives.Count == 0)
        {
            _lines.Add("NOTHING TO DO HERE BUT LOOK ROUND.");
            return;
        }

        for (int i = 0; i < mission.Objectives.Count; i++)
        {
            // One that waits for another isn't shown until it is given.
            ObjectiveState state = mission.StateOf(i);
            if (state != ObjectiveState.Waiting)
            {
                Wrap($"{MarkOf(state)} {mission.Objectives[i].Text.ToUpperInvariant()}", _lines, LineWidth, UnderTheWords);
            }
        }

        _lines.Add(string.Empty);
        _lines.Add(mission.Outcome == MissionOutcome.Complete ? "ALL DONE."
            : !mission.CanBeCompleted ? "THE MISSION HAS FAILED. START AGAIN."
            : $"{mission.Remaining} TO DO.   {MissionReport.DifficultyName(difficulty)}");
    }
}

/// <summary>The results page (BRIEF §10): what the player did, as lines.</summary>
public static class MissionReport
{
    /// <summary>What the line of hits begins with: the after-action form draws that one as figures.</summary>
    public const string HitsLabel = "HITS";

    /// <summary>A time as minutes and seconds.</summary>
    public static string Clock(float seconds)
    {
        // The count of sixtieths drifts a hair under the true time; a hundredth puts each second back in its place.
        int whole = (int)(seconds + 0.01f);
        return $"{whole / 60}:{whole % 60:00}";
    }

    /// <summary>A difficulty's name as the player is shown it.</summary>
    public static string DifficultyName(string name) => name.ToLowerInvariant() switch
    {
        "agent" => "AGENT",
        "covert" => "COVERT AGENT",
        _ => "SECRET AGENT",
    };

    /// <summary>Writes the results of a finished mission.</summary>
    public static List<string> Lines(GameSim sim)
    {
        Mission mission = sim.Mission;
        MissionStats stats = mission.Stats;
        float target = mission.Def?.TargetSeconds ?? 0f;
        List<string> lines =
        [
            WristComputer.Pair("DIFFICULTY", DifficultyName(sim.Difficulty.Name)),
            WristComputer.Pair("TIME", Clock(stats.Seconds) + (target > 0f ? $"   TO BEAT {Clock(target)}" : string.Empty)),
            WristComputer.Pair("SHOTS", $"{stats.Shots}"),
            WristComputer.Pair("ACCURACY", stats.Shots == 0 ? "NO SHOT FIRED" : $"{MathF.Round(stats.Accuracy * 100f):0}%"),
            WristComputer.Pair(HitsLabel, $"HEAD {stats.HeadHits}  BODY {stats.BodyHits}  LIMB {stats.LimbHits}"),
            WristComputer.Pair("KILLS", $"{stats.Kills}"),
            WristComputer.Pair("KNOCKED OUT", $"{stats.KnockOuts}"),
            WristComputer.Pair("ALARMS", $"{stats.Alarms}"),
        ];
        if (sim.People.Hostages > 0)
        {
            lines.Add(WristComputer.Pair("HOSTAGES SAFE", $"{stats.HostagesSaved} OF {sim.People.Hostages}"));
        }

        lines.Add(string.Empty);
        if (stats.NoKills)
        {
            lines.Add("NOBODY KILLED.");
        }

        if (!stats.Seen && stats.Alarms == 0)
        {
            lines.Add("NEVER SEEN.");
        }

        if (target > 0f && stats.Seconds <= target)
        {
            lines.Add("TARGET TIME BEATEN.");
        }

        return lines;
    }
}
