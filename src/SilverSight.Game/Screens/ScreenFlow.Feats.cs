using SilverSight.Sim.Achievements;
using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

/// <summary>How much of one achievement a file is shown.</summary>
/// <param name="One">Which.</param>
/// <param name="Earned">Whether it has been earned.</param>
/// <param name="Named">Whether its name shows.</param>
/// <param name="Told">Whether what it is for shows.</param>
/// <param name="Where">The mission it belongs to, or what else; null where that is not to be known yet.</param>
public readonly record struct FeatLine(Achievement One, bool Earned, bool Named, bool Told, string? Where);

/// <summary>One page of them.</summary>
/// <param name="Heading">What they have in common.</param>
/// <param name="Lines">Them.</param>
public sealed record FeatPage(string Heading, IReadOnlyList<FeatLine> Lines);

// The achievements (R68): kept in the file as they are earned, with a folder to an act on the desk to read them in.
public sealed partial class ScreenFlow
{
    /// <summary>How many there are to a page: two missions' worth.</summary>
    public const int FeatsToAPage = 6;

    private List<FeatPage>? _featPages;
    private (PersonnelFile? File, int Act) _featPagesFor;

    /// <summary>The slips that say one has been earned. The window moves them on and draws them.</summary>
    public FeatToasts Toasts { get; } = new();

    /// <summary>How many the open file has earned, and how many there are: of the acts this copy shows.</summary>
    public (int Earned, int Of) FeatsInAll =>
        (AchievementBook.All.Count(one => one.Act <= Acts && File.HasFeat(one.Id)), AchievementBook.All.Count(one => one.Act <= Acts));

    /// <summary>How many of an act's own it has, and how many there are.</summary>
    public (int Earned, int Of) FeatsOfAct(int act) =>
        (AchievementBook.All.Count(one => one.Act == act && File.HasFeat(one.Id)), AchievementBook.All.Count(one => one.Act == act));

    /// <summary>
    /// Told each frame what the mission being played has earned so far. Anything new is saved there and then: several are for dying, and
    /// whoever quits has still done it. A level of the player's own earns nothing.
    /// </summary>
    public void NoteFeats(IReadOnlyList<string> earned)
    {
        if (earned.Count == 0 || Case is null || Case.Source == CaseSource.Custom)
        {
            return;
        }

        List<string>? fresh = null;
        for (int i = 0; i < earned.Count; i++)
        {
            if (!File.HasFeat(earned[i]))
            {
                (fresh ??= []).Add(earned[i]);
            }
        }

        if (fresh is not null)
        {
            KeepFeats(fresh);
        }
    }

    /// <summary>Keeps some, and whatever having them earns; then whatever the file as it stands has earned at the desk.</summary>
    private void KeepFeats(List<string> fresh)
    {
        File = File.WithFeats(fresh);
        List<string> desk = DeskFeats.New(File, BadgesFor);
        File = File.WithFeats(desk);
        fresh.AddRange(desk);
        if (fresh.Count > 0)
        {
            Save();
            Toasts.Add(fresh);
        }
    }

    /// <summary>The folder open on the desk: this act's, mission by mission, then the act's own, then those of any mission.</summary>
    public IReadOnlyList<FeatPage> FeatPages
    {
        get
        {
            if (_featPages is null || !ReferenceEquals(_featPagesFor.File, File) || _featPagesFor.Act != Act)
            {
                _featPagesFor = (File, Act);
                _featPages = [];
                string act = Act switch { 1 => "Act One", 2 => "Act Two", _ => "Act Three" };
                AddPages(act, AchievementBook.All.Where(one => one.Act == Act && one.Level is not null));
                AddPages(act + ", all of it", AchievementBook.All.Where(one => one.Act == Act && one.Level is null));
                AddPages("Any mission", AchievementBook.All.Where(one => one.Act == 0));
            }

            return _featPages;
        }
    }

    private void AddPages(string heading, IEnumerable<Achievement> some)
    {
        foreach (Achievement[] page in some.Chunk(FeatsToAPage))
        {
            _featPages!.Add(new FeatPage(heading, [.. page.Select(LineOf)]));
        }
    }

    /// <summary>
    /// What the open file is shown of one. All of it once it has been earned, or its mission closed at any clearance. Before that, as much
    /// as it gives away (<see cref="Reveal"/>); and while its case is still sealed nothing at all, since a sealed case shows not even its name.
    /// </summary>
    public FeatLine LineOf(Achievement one)
    {
        bool earned = File.HasFeat(one.Id);
        if (one.Level is null)
        {
            // Those of any mission that give something away open up with the end of Act One.
            bool known = earned || one.Reveal != Reveal.Hidden || Cases.Finished(File, 1);
            return new FeatLine(one, earned, known, known, one.Act == 0 ? "any mission" : "the act");
        }

        CaseEntry? entry = one.Level == Cases.RigId ? Cases.Rig : Cases.WithLevel(one.Level);
        bool isSealed = entry is null || (Cases.StateOf(entry, 0, File) == CaseState.Sealed && !(_pretendAct > 0)), closed = entry is not null && File.BestOf(entry.Id) != CaseLadder.Never;
        bool named = earned || closed || (!isSealed && one.Reveal != Reveal.Hidden), told = earned || closed || (!isSealed && one.Reveal == Reveal.Open);
        return new FeatLine(one, earned, named, told, isSealed && !earned ? null : entry?.Title);
    }

    private void OpenFeats(CaseEntry folder)
    {
        Case = folder;
        Spread = 0;
        Go(FlowScreen.Feats);
    }

    /// <summary>For a picture: the folder open at a page, for a file made up for it if it says how many it has earned.</summary>
    private bool JumpToFeats(string rest)
    {
        int mark = rest.IndexOf('@'), page = 1, earned = -1;
        string first = mark >= 0 ? rest[..mark] : rest;
        if ((first.Length > 0 && !int.TryParse(first, out page)) || (mark >= 0 && !int.TryParse(rest[(mark + 1)..], out earned)))
        {
            return false;
        }

        Slot = 0;
        File = _cabinet.Load(0, out _) ?? new PersonnelFile();
        if (earned >= 0)
        {
            File = new PersonnelFile().WithFeats([.. AchievementBook.All.Where(one => one.Act == Act).Take(earned).Select(one => one.Id)]);
        }

        LayOutTheDesk();
        if (page == 0)
        {
            // Shut, on the desk.
            Go(FlowScreen.Cases, _cases.FindIndex(entry => entry.Id == Cases.FeatsOf(Act).Id));
            return true;
        }

        OpenFeats(Cases.FeatsOf(Act));
        Spread = Math.Clamp(page - 1, 0, FeatPages.Count - 1);
        return true;
    }

    private void PressFeats(FlowKey key)
    {
        int last = FeatPages.Count - 1;
        if (key == FlowKey.Back || (key == FlowKey.Confirm && Spread >= last))
        {
            OpenCases(Cases.FeatsOf(Act));
        }
        else if (key is FlowKey.Confirm or FlowKey.Right && Spread < last)
        {
            Spread++;
            (_turnClock, PageTurnedForward) = (0f, true);
        }
        else if (key == FlowKey.Left && Spread > 0)
        {
            Spread--;
            (_turnClock, PageTurnedForward) = (0f, false);
        }
    }

    /// <summary>The open page as plain lines, for the tests and for a screen with no paper.</summary>
    private FlowView FeatsView()
    {
        int at = Math.Clamp(Spread, 0, FeatPages.Count - 1);
        List<string> lines = [];
        foreach (FeatLine line in FeatPages[at].Lines)
        {
            lines.Add((line.Earned ? "* " : "  ") + (line.Named ? line.One.Name : Bar(12)));
            lines.Add(line.Told ? line.One.For.ToUpperInvariant() : Bar(20));
        }

        return new FlowView(Screen, "ACHIEVEMENTS", lines, -1, $"PAGE {at + 1} OF {FeatPages.Count}", "A D: PAGES   ESC: CLOSE");
    }
}
