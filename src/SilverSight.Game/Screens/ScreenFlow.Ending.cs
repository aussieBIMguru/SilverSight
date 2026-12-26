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

    /// <summary>Where "Credits" is on the drawer's label once it has been earned: after shred, designer and settings.</summary>
    private const int DrawerCredits = FileCabinet.Slots + 3;

    /// <summary>True once any card in the drawer has closed the last case, or it is pretended: the credits can be watched from the drawer (R37).</summary>
    public bool CreditsEarned => EndingPretend is not null || _cards.Any(card => card is not null && card.BestOf(LastCaseId) != CaseLadder.Never);

    /// <summary>What is written on the drawer's label, under the three cards.</summary>
    public IReadOnlyList<string> DrawerLabels => CreditsEarned
        ? ["SHRED A FILE", "LEVEL DESIGNER", "SETTINGS", "CREDITS", "QUIT"]
        : ["SHRED A FILE", "LEVEL DESIGNER", "SETTINGS", "QUIT"];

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

    /// <summary>True once the open file has closed the last case at any clearance: the ending can be seen again.</summary>
    public bool EndingEarned => File.BestOf(LastCaseId) != CaseLadder.Never;

    /// <summary>Starts the ending at a scene: the first, unless a picture of a later one is wanted.</summary>
    /// <param name="back">The folder the desk is opened on afterwards.</param>
    /// <param name="closed">True if a case was just closed, so its stamp lands when the desk comes back.</param>
    /// <param name="scene">The scene to start at.</param>
    private void BeginEnding(CaseEntry? back, bool closed, EndingScene scene = EndingScene.Escape)
    {
        _endingBack = back;
        _endingClosed = closed;
        _ending = EndingScript.For(scene, EndingPretend ?? EndingScript.FactsOf(File, _custom));
        Go(FlowScreen.Ending);
    }

    /// <summary>Time passing in the ending: each scene gives way to the next, the last to the credits, and the credits to the desk.</summary>
    private void AdvanceEnding()
    {
        if (Screen == FlowScreen.Ending && (_ending is null || _clock >= _ending.Seconds))
        {
            NextEndingScene();
        }
        else if (Screen == FlowScreen.EndCredits && _clock >= CreditsReel.Seconds)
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

    /// <summary>The credits, from their first beat.</summary>
    private void BeginCredits(bool fromTheDrawer)
    {
        _creditsFromTheDrawer = fromTheDrawer;
        _skipAskedAt = float.MinValue;
        Go(FlowScreen.EndCredits);
    }

    private void NextEndingScene()
    {
        if (_ending is null || _ending.Scene == EndingScene.Room)
        {
            BeginCredits(fromTheDrawer: false);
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
            _creditsFromTheDrawer = false;
            Go(FlowScreen.Files, DrawerCredits);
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
    /// Opens on a scene of the ending, or its credits, for a picture: <c>ending.escape</c>,
    /// <c>ending.office</c>, <c>ending.room</c>, <c>ending.credits</c>, or <c>ending</c> for the whole of it
    /// from the start; <c>ending.skip</c> is the credits with the question of skipping them already up.
    /// False for any other name.
    /// </summary>
    private bool JumpToEnding(string screen)
    {
        if (screen != "ending" && !screen.StartsWith("ending.", StringComparison.Ordinal))
        {
            return false;
        }

        string part = screen.Length > 7 ? screen[7..] : "escape";
        if (part is not ("escape" or "office" or "room" or "credits" or "skip"))
        {
            return false;
        }

        Slot = 0;
        File = _cabinet.Load(0, out _) ?? new PersonnelFile();
        Clearance = File.LastClearance;
        BeginEnding(Cases.Campaign[^1], closed: false, part switch { "office" => EndingScene.Office, "room" => EndingScene.Room, _ => EndingScene.Escape });
        if (part is "credits" or "skip")
        {
            BeginCredits(fromTheDrawer: false);
            _skipAskedAt = part == "skip" ? 0f : float.MinValue;
        }

        return true;
    }
}
