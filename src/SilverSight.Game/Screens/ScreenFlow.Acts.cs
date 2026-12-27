using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

// The acts, as tabs over the desk's cases (Gavin, 27 Dec 2026: "act 2 is like a dossier tab to the right of
// act 1, with room for an act 3 as well. Going left/right on the dossier takes you between acts").
public sealed partial class ScreenFlow
{
    /// <summary>What a jump to one of Act Two's screens is asked for with, before the screen's own name.</summary>
    public const string ActTwoPrefix = "act2.";

    private bool _actTwoPretend;

    /// <summary>
    /// Whether there is an Act Two at all as far as the player is told. False in a released copy until it is
    /// finished (<see cref="Cases.ActTwoReady"/>); the window sets it.
    /// </summary>
    public bool ShowsActTwo { get; init; }

    /// <summary>How many acts have a tab: the second one's comes with the first one's last case closed.</summary>
    public int Acts => _actTwoPretend || (ShowsActTwo && Cases.CampaignFinished(File)) ? 2 : 1;

    /// <summary>True while one of Act Two's screens has been jumped to for a picture, whatever the file has closed.</summary>
    public bool PretendsActTwo => _actTwoPretend;

    /// <summary>The act whose cases are on the desk, from 1.</summary>
    public int Act { get; private set; } = 1;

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
        int at = _cases.FindIndex(entry => entry.Built && entry.Source != CaseSource.Story && Cases.StateOf(entry, Clearance, File) == CaseState.Open);
        return at >= 0 ? at : CaseLadder.NewestOpen(Cases.CampaignBest(File, Act), Clearance);
    }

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
