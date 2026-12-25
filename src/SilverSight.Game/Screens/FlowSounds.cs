using SilverSight.Game.Audio;

namespace SilverSight.Game.Screens;

/// <summary>
/// What the front end sounds like (R14): which noise a key press makes by what it changed, and the noises
/// that belong to a moment of a sequence. Pure, so it is tested without a sound device; the window plays
/// what this names.
/// </summary>
public static class FlowSounds
{
    /// <summary>A jump in a screen's clock longer than this, in one frame, was a skip: only its last sound is played.</summary>
    public const float SkipSeconds = 0.5f;

    /// <summary>The noises that belong to a moment: the screen, seconds into it, and the sound.</summary>
    public static IReadOnlyList<(FlowScreen Screen, float At, string Sound)> Timed { get; } =
    [
        // Two slides.
        (FlowScreen.Credits, 0f, Sounds.Projector), (FlowScreen.Credits, ScreenFlow.CreditsSeconds / 2f, Sounds.Projector),

        // Three frames taken, then the shot, which is silenced, and the lens.
        (FlowScreen.Spy, 1.5f, Sounds.Shutter), (FlowScreen.Spy, 3f, Sounds.Shutter), (FlowScreen.Spy, 4.2f, Sounds.Shutter),
        (FlowScreen.Spy, 6.2f, Sounds.GunShot("halden_s")), (FlowScreen.Spy, 6.35f, Sounds.GlassBreak),

        // The bars, the last of them heavier, and the stamp on the form.
        (FlowScreen.Casualty, PaperScreens.DeathFreezeSeconds, Sounds.Shutter), (FlowScreen.Casualty, 0.7f, Sounds.MeleeThud), (FlowScreen.Casualty, 1f, Sounds.MeleeThud), (FlowScreen.Casualty, 1.4f, Sounds.DoorStop),
        (FlowScreen.Casualty, ScreenFlow.DeathFormSeconds, Sounds.Stamp),

        // The closing credits (R36): two slides, as the opening has. The title's chord, as the name comes up, is the window's to play.
        (FlowScreen.EndCredits, 0f, Sounds.Projector), (FlowScreen.EndCredits, ScreenFlow.EndCreditsCardSeconds, Sounds.Projector),
    ];

    /// <summary>
    /// The sound of a key press, by what it changed; null for none.
    /// </summary>
    /// <param name="before">The screen before the press.</param>
    /// <param name="pickBefore">What was picked before it.</param>
    /// <param name="spreadBefore">The dossier's spread before it.</param>
    /// <param name="key">The key.</param>
    /// <param name="shredded">True if the press was "yes" to shredding a file.</param>
    /// <param name="after">The flow after the press.</param>
    public static string? ForPress(FlowScreen before, int pickBefore, int spreadBefore, FlowKey key, bool shredded, ScreenFlow after)
    {
        if (after.Screen != before)
        {
            return after.Screen switch
            {
                // The intro's own sounds are the title's chord and the lens: a skip adds nothing.
                FlowScreen.Title or FlowScreen.Spy or FlowScreen.Credits => null,
                FlowScreen.Mission => Sounds.Stamp,
                FlowScreen.Files when shredded => Sounds.Shredder,
                FlowScreen.Files when before == FlowScreen.Title => Sounds.Drawer,
                FlowScreen.Casualty or FlowScreen.Report => null,

                // The ending has its own sounds, and a skipped scene adds none.
                FlowScreen.Ending or FlowScreen.EndCredits => null,
                _ => Sounds.PageTurn,
            };
        }

        if (after.Screen is FlowScreen.Dossier or FlowScreen.Story && after.Spread != spreadBefore)
        {
            return Sounds.PageTurn;
        }

        if (after.Picked != pickBefore)
        {
            return Sounds.PaperMove;
        }

        // A setting switched over: a typewriter key.
        if (after.Screen == FlowScreen.Settings && key is FlowKey.Confirm or FlowKey.Left or FlowKey.Right)
        {
            return Sounds.TerminalKey;
        }

        // Asked for something that can't be had: a case that isn't built, a file that can't be read.
        return key is FlowKey.Confirm or FlowKey.Start && after.Note.Length > 0 && after.HasThePicture ? Sounds.Refused : null;
    }

    /// <summary>
    /// The timed sounds a screen's clock has passed since last looked at. After a skip, only the last.
    /// </summary>
    /// <param name="screen">The screen showing.</param>
    /// <param name="before">Its clock when last looked at; below 0 if it has only just come up.</param>
    /// <param name="after">Its clock now.</param>
    /// <param name="into">Where the sounds' names are added.</param>
    public static void Passed(FlowScreen screen, float before, float after, List<string> into)
    {
        int first = into.Count;
        for (int i = 0; i < Timed.Count; i++)
        {
            (FlowScreen at, float seconds, string sound) = Timed[i];
            if (at == screen && seconds > before && seconds <= after)
            {
                into.Add(sound);
            }
        }

        if (after - MathF.Max(before, 0f) > SkipSeconds && into.Count - first > 1)
        {
            into.RemoveRange(first, into.Count - first - 1);
        }
    }
}
