using SilverSight.Sim.Missions;
using SilverSight.Sim.Story;

namespace SilverSight.Game.Screens;

// The acts, as tabs over the desk's cases (Gavin, 27 Dec 2026: "act 2 is like a dossier tab to the right of
// act 1, with room for an act 3 as well. Going left/right on the dossier takes you between acts").
public sealed partial class ScreenFlow
{
    /// <summary>What a jump to one of a later act's screens is asked for with, before the screen's own name.</summary>
    public const string ActTwoPrefix = "act2.", ActThreePrefix = "act3.";

    /// <summary>The act whose screen has been jumped to for a picture, whatever the file has closed; 0 for none.</summary>
    private int _pretendAct;

    /// <summary>
    /// Whether there is an Act Two at all as far as the player is told. The window sets it (<see cref="Cases.ActTwoReady"/>).
    /// </summary>
    public bool ShowsActTwo { get; init; }

    /// <summary>The same for Act Three: false in a released copy until it is finished (<see cref="Cases.ActThreeReady"/>).</summary>
    public bool ShowsActThree { get; init; }

    /// <summary>How many acts have a tab for the open file.</summary>
    public int Acts => ActsOf(File);

    /// <summary>How many acts a file has a tab for: each act's comes with the last case of the one before it closed. A picture of an act's screen has it and those before.</summary>
    public int ActsOf(PersonnelFile file) => _pretendAct > 0 ? _pretendAct
        : !ShowsActTwo || !Cases.Finished(file, 1) ? 1
        : !ShowsActThree || !Cases.Finished(file, 2) ? 2 : 3;

    /// <summary>The act whose cases are on the desk, from 1.</summary>
    public int Act { get; private set; } = 1;

    /// <summary>True once the two of them have the jet: Act Three's desk is its cockpit from then on, and loose papers before (Gavin, 1 Jan 2027).</summary>
    public bool InTheCockpit => Act == 3 && StoryProgress.Closed(1);

    /// <summary>Where a case on the desk stands for the open file; or, in a picture, for the stage it was asked to pretend.</summary>
    public CaseState StateOf(CaseEntry entry) => _storyPretend is StoryProgress stage && entry.Source == CaseSource.Campaign && !entry.Bonus
        ? CaseLadder.StateOf(stage.Best, entry.Number - 1, Clearance)
        : Cases.StateOf(entry, Clearance, File);

    /// <summary>Takes an act's prefix off the name of a screen to jump to, and the stage to pretend off a desk's or a dossier's (<c>act3.cases@1</c>).</summary>
    private string PretendFrom(string screen)
    {
        _pretendAct = screen.StartsWith(ActThreePrefix, StringComparison.OrdinalIgnoreCase) ? 3
            : screen.StartsWith(ActTwoPrefix, StringComparison.OrdinalIgnoreCase) ? 2 : 0;
        Act = Math.Max(1, _pretendAct);
        _storyPretend = null;
        screen = _pretendAct > 0 ? screen[ActTwoPrefix.Length..] : screen;
        int mark = screen.IndexOf('@');
        if (mark > 0 && !screen.StartsWith("story", StringComparison.OrdinalIgnoreCase) && !screen.StartsWith("feats", StringComparison.OrdinalIgnoreCase) && int.TryParse(screen[(mark + 1)..], out int closed))
        {
            _storyPretend = StoryProgress.Through(closed, evidence: false);
            return screen[..mark];
        }

        return screen;
    }

    /// <summary>Puts another act's cases on the desk. False if there is no tab that way.</summary>
    private bool TurnAct(int by)
    {
        int wanted = Act + by;
        if (wanted < 1 || wanted > Acts)
        {
            return false;
        }

        Act = wanted;
        LayOutTheDesk();
        Go(FlowScreen.Cases, NewestOpen());
        return true;
    }

    private void LayOutTheDesk()
    {
        _cases = Cases.All(_custom, Act);
        _offeredByCase.Clear();
    }

    /// <summary>The act to open the desk on with no case in mind: the first with something in it still to be done.</summary>
    private int NewestAct()
    {
        for (int act = 1; act <= Acts; act++)
        {
            if (Cases.CasesOf(act).Any(entry => entry.Built && Cases.StateOf(entry, Clearance, File) == CaseState.Open))
            {
                return act;
            }
        }

        return Acts;
    }

    /// <summary>The first case on the desk that is open and can be played; failing that, the newest open on its act's ladder.</summary>
    private int NewestOpen()
    {
        int at = _cases.FindIndex(entry => entry.Built && !entry.IsToRead && StateOf(entry) == CaseState.Open);
        return at >= 0 ? at : CaseLadder.NewestOpen(_storyPretend?.Best ?? Cases.CampaignBest(File, Act), Clearance);
    }

    /// <summary>A case with a folder and no level yet was told to start: back to the desk, which says why not.</summary>
    private FlowRequest NotBuiltYet()
    {
        OpenCases(Case);
        _note = NotBuiltNote;
        return default;
    }

    /// <summary>What the desk says of a case that is open and has no level.</summary>
    public const string NotBuiltNote = "OPEN, BUT THIS MISSION ISN'T BUILT YET.";

    /// <summary>Turns from one act's story folder into the next one's, at its first page or its last. False if there is none that way.</summary>
    private bool TurnStory(int by)
    {
        int wanted = Act + by;
        if (wanted < 1 || wanted > Acts)
        {
            return false;
        }

        Act = wanted;
        LayOutTheDesk();
        Case = Cases.StoryOf(Act);
        Spread = by > 0 ? 0 : Story.Spreads.Count - 1;
        (_turnClock, PageTurnedForward) = (0f, by > 0);
        return true;
    }
}
