using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

// The ending in the flow (R36; STORY §5): when the last case is closed the report is followed by three
// scenes and the credits, and only then the desk. Once earned it can be seen again from the story's
// folder. A key moves on a scene at a time, but not in a scene's first second.
public sealed partial class ScreenFlow
{
    /// <summary>Seconds at the start of each scene, and of the credits, in which a key does nothing: so the press that closed the report skips nothing.</summary>
    public const float EndingSkipLockSeconds = 1f;

    /// <summary>Seconds the question of skipping the credits stays up if nobody answers it.</summary>
    public const float SkipQuestionSeconds = 4f;

    /// <summary>Seconds before the question takes an answer, so that one nervous double press is not both.</summary>
    public const float SkipAnswerLockSeconds = 0.25f;

    private EndingScript? _ending;
    private CaseEntry? _endingBack;
    private bool _endingClosed;
    private bool _creditsFromTheDrawer;
    private float _skipAskedAt = float.MinValue;

    /// <summary>Where "Settings" is on the drawer's label, after shred; and "Credits" after that, once it has been earned.</summary>
    private const int DrawerSettings = FileCabinet.Slots + 1, DrawerCredits = DrawerSettings + 1;

    /// <summary>True once any card in the drawer has closed the last case, or it is pretended: the credits can be watched from the drawer (R37).</summary>
    public bool CreditsEarned => CreditsActs.Count > 0;

    /// <summary>
    /// The acts whose credits can be watched from the drawer, in order: those any card in it has finished, or all of them for a picture that
    /// pretends to be in Act Two. Never Act Two's in a game that does not show Act Two.
    /// </summary>
    public IReadOnlyList<int> CreditsActs
    {
        get
        {
            List<int> acts = [];
            if (_pretendAct > 1 || EndingPretend is not null || AnyCardFinished(1))
            {
                acts.Add(1);
            }

            if (_pretendAct > 1 || (ShowsActTwo && AnyCardFinished(2)))
            {
                acts.Add(2);
            }

            return acts;
        }
    }

    /// <summary>The act whose credits are likely to be wanted next: the one picked where there is a choice, else the last one earned. Its music is written ahead.</summary>
    public int CreditsNextAct
    {
        get
        {
            IReadOnlyList<int> acts = CreditsActs;
            return acts.Count == 0 ? 1 : Screen == FlowScreen.CreditsChoice && _picked < acts.Count ? acts[_picked] : acts[^1];
        }
    }

    private bool AnyCardFinished(int act) => _cards.Any(card => card is not null && Cases.Finished(card, act));

    /// <summary>What the slip that asks whose credits says, a line to an act and then the way back.</summary>
    public IReadOnlyList<string> CreditsChoices => [.. CreditsActs.Select(act => act == 1 ? "Act One" : "Act Two"), "Back to the drawer"];

    /// <summary>"Credits" on the drawer's label: they play, or with more than one act's earned it asks whose, the latest picked (Gavin, 31 Dec 2026).</summary>
    private void OpenTheDrawersCredits()
    {
        IReadOnlyList<int> acts = CreditsActs;
        if (acts.Count > 1)
        {
            Go(FlowScreen.CreditsChoice, acts.Count - 1);
        }
        else
        {
            BeginCredits(fromTheDrawer: true, acts[0]);
        }
    }

    private void PressCreditsChoice(FlowKey key)
    {
        IReadOnlyList<int> acts = CreditsActs;
        Move(key, acts.Count + 1);
        if (key == FlowKey.Back || (key == FlowKey.Confirm && _picked >= acts.Count))
        {
            Go(FlowScreen.Files, DrawerCredits);
        }
        else if (key == FlowKey.Confirm)
        {
            BeginCredits(fromTheDrawer: true, acts[_picked]);
        }
    }

    /// <summary>What is written on the drawer's label, under the three cards.</summary>
    public IReadOnlyList<string> DrawerLabels => CreditsEarned
        ? ["SHRED A FILE", "SETTINGS", "CREDITS", "QUIT"]
        : ["SHRED A FILE", "SETTINGS", "QUIT"];

    /// <summary>True while the credits are asking whether they should really be skipped: a first key asks, and a second one, Confirm, does it.</summary>
    public bool SkipAsked => Screen == FlowScreen.EndCredits && _clock - _skipAskedAt < SkipQuestionSeconds;

    /// <summary>
    /// Set by the window to hold the credits at their first moment until their music is ready, since the
    /// two are cut to each other.
    /// </summary>
    public bool CreditsHeld { get; set; }

    /// <summary>
    /// Sets the credits' clock by the music's: a slow frame would otherwise leave the picture behind the
    /// beat for the rest of the reel. Does nothing on any other screen.
    /// </summary>
    public void KeepCreditsTime(float seconds)
    {
        if (Screen == FlowScreen.EndCredits)
        {
            _clock = MathF.Max(0f, seconds);
        }
    }

    /// <summary>The id of the last case, whose closing is followed by the ending.</summary>
    public static string LastCaseId { get; } = Cases.Campaign.First(entry => entry.Level == SilverSight.Sim.Levels.Countdown.Bay).Id;

    /// <summary>The scene showing, while the screen is <see cref="FlowScreen.Ending"/>; null otherwise.</summary>
    public EndingScript? EndingNow => Screen == FlowScreen.Ending ? _ending : null;

    /// <summary>
    /// For a picture, or to try a version out: what the player is pretended to have done, in place of
    /// what the open file says. Null for the file's own.
    /// </summary>
    public EndingFacts? EndingPretend { get; set; }

    /// <summary>True once the open file has closed the last case of the act on the desk at any clearance: that act's ending, where it has one yet, can be seen again.</summary>
    public bool EndingEarned => Ending.ScenesOf(Act).Count > 0 && Cases.Finished(File, Act);

    /// <summary>The act that ends when a case is closed; 0 for a case that ends none.</summary>
    private static int ActEndedBy(CaseEntry? entry) => entry is null ? 0 : entry.Id == LastCaseId ? 1 : entry.Id == Cases.ActTwo[^1].Id ? 2 : 0;

    /// <summary>Starts the ending at a scene: the first, unless a picture of a later one is wanted.</summary>
    /// <param name="back">The folder the desk is opened on afterwards.</param>
    /// <param name="closed">True if a case was just closed, so its stamp lands when the desk comes back.</param>
    /// <param name="scene">The scene to start at.</param>
    private void BeginEnding(CaseEntry? back, bool closed, EndingScene scene = EndingScene.Escape)
    {
        _endingBack = back;
        _endingClosed = closed;
        _ending = EndingScript.For(scene, EndingPretend ?? EndingScript.FactsOf(File, _custom, Ending.ActOf(scene)));
        Go(FlowScreen.Ending);
    }

    /// <summary>Time passing in the ending: each scene gives way to the next, the last to the credits, and the credits to the desk.</summary>
    private void AdvanceEnding()
    {
        if (Screen == FlowScreen.Ending && (_ending is null || _clock >= _ending.Seconds))
        {
            NextEndingScene();
        }
        else if (Screen == FlowScreen.EndCredits && _clock >= CreditsReel.Of(CreditsAct).Seconds)
        {
            LeaveTheEnding();
        }
    }

    /// <summary>
    /// A key in the ending: after the first second it moves on to the next scene. The credits ask first:
    /// any key brings the question up, Confirm then skips them, and any other key puts it away.
    /// </summary>
    private void PressEnding(FlowKey key)
    {
        if (_clock < EndingSkipLockSeconds)
        {
            return;
        }

        if (Screen == FlowScreen.Ending)
        {
            NextEndingScene();
        }
        else if (!SkipAsked)
        {
            _skipAskedAt = _clock;
        }
        else if (_clock - _skipAskedAt >= SkipAnswerLockSeconds)
        {
            _skipAskedAt = float.MinValue;
            if (key == FlowKey.Confirm)
            {
                LeaveTheEnding();
            }
        }
    }

    /// <summary>The act whose credits are showing, or were last.</summary>
    public int CreditsAct { get; private set; } = 1;

    /// <summary>An act's credits, from their first beat.</summary>
    private void BeginCredits(bool fromTheDrawer, int act)
    {
        CreditsAct = act;
        _creditsFromTheDrawer = fromTheDrawer;
        _skipAskedAt = float.MinValue;
        Go(FlowScreen.EndCredits);
    }

    private void NextEndingScene()
    {
        int act = _ending is null ? CreditsAct : Ending.ActOf(_ending.Scene);
        if (_ending is null || _ending.Scene == Ending.ScenesOf(act)[^1])
        {
            BeginCredits(fromTheDrawer: false, act);
            return;
        }

        _ending = EndingScript.For(_ending.Scene + 1, _ending.Facts);
        Go(FlowScreen.Ending);
    }

    private void LeaveTheEnding()
    {
        _ending = null;
        if (_creditsFromTheDrawer)
        {
            // Back to where they were asked for: the choice, on the act just watched, or the drawer's label.
            _creditsFromTheDrawer = false;
            int watched = CreditsActs.ToList().IndexOf(CreditsAct);
            bool chosen = CreditsActs.Count > 1 && watched >= 0;
            Go(chosen ? FlowScreen.CreditsChoice : FlowScreen.Files, chosen ? watched : DrawerCredits);
            return;
        }

        OpenCases(_endingBack);
        if (_endingClosed && _endingBack is CaseEntry closed)
        {
            _note = "CLOSED.";
            JustClosed = closed.Id;
        }
    }

    /// <summary>
    /// Opens on a scene of an act's ending, or its credits, for a picture: <c>ending.escape</c> or any other
    /// scene by name (<see cref="Ending.NameOf"/>), <c>ending.credits</c>, or <c>ending</c> for the whole of it
    /// from the start; <c>ending.skip</c> is the credits with the question of skipping them already up. Act
    /// Two's whole, credits and question are asked for with <see cref="ActTwoPrefix"/>. False for any other name.
    /// </summary>
    private bool JumpToEnding(string screen)
    {
        if (screen != "ending" && !screen.StartsWith("ending.", StringComparison.Ordinal))
        {
            return false;
        }

        string part = screen.Length > 7 ? screen[7..] : string.Empty;
        int found = Array.FindIndex(Enum.GetValues<EndingScene>(), one => Ending.NameOf(one) == screen);
        if (found < 0 && (part is not ("" or "credits" or "skip") || Ending.ScenesOf(Act).Count == 0))
        {
            return false;
        }

        EndingScene scene = found >= 0 ? (EndingScene)found : Ending.ScenesOf(Act)[0];
        int act = Ending.ActOf(scene);
        Slot = 0;
        File = _cabinet.Load(0, out _) ?? new PersonnelFile();
        Clearance = File.LastClearance;
        BeginEnding(Cases.CasesOf(act)[^1], closed: false, scene);
        if (part is "credits" or "skip")
        {
            BeginCredits(fromTheDrawer: false, act);
            _skipAskedAt = part == "skip" ? 0f : float.MinValue;
        }

        return true;
    }
}
