using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.Achievements;

namespace SilverSight.Game.Screens;

/// <summary>
/// The slip of paper that comes in at the top of the screen when an achievement is earned (R68): one at a time, in the order they were
/// earned. It runs on the window's clock and not the mission's, and waits while something else has the screen to itself.
/// </summary>
public sealed class FeatToasts
{
    /// <summary>Seconds a slip is up for, and of those the seconds it takes to come and to go. First guesses until played.</summary>
    public const float Seconds = 4.5f, SlideSeconds = 0.3f;

    /// <summary>More than this many at once, and they are told of in one slip: a file from before there were achievements has earned a lot.</summary>
    public const int MostInARow = 4;

    private const int High = 30, Margin = 8, Words = 30;

    private readonly Queue<(Achievement? One, int Count)> _waiting = new();
    private float _clock;

    /// <summary>The one whose slip is up; null if none is, or if it tells of several.</summary>
    public Achievement? Up { get; private set; }

    /// <summary>How many the slip that is up tells of; 0 if none is.</summary>
    public int Count { get; private set; }

    /// <summary>How many slips are still to come.</summary>
    public int Waiting => _waiting.Count;

    /// <summary>Puts some in line.</summary>
    public void Add(IReadOnlyList<string> earned)
    {
        if (earned.Count > MostInARow)
        {
            _waiting.Enqueue((null, earned.Count));
            return;
        }

        foreach (string id in earned)
        {
            if (AchievementBook.Find(id) is Achievement one)
            {
                _waiting.Enqueue((one, 1));
            }
        }
    }

    /// <summary>Moves the slip on. Returns true on the frame a new one comes in, for its sound.</summary>
    /// <param name="seconds">Since last time.</param>
    /// <param name="held">True while the screen is somebody else's: one that is up finishes, and the next waits.</param>
    public bool Step(float seconds, bool held)
    {
        if (Count > 0)
        {
            _clock += seconds;
            if (_clock < Seconds)
            {
                return false;
            }

            (Up, Count) = (null, 0);
        }

        if (held || _waiting.Count == 0)
        {
            return false;
        }

        ((Up, Count), _clock) = (_waiting.Dequeue(), 0f);
        return true;
    }

    /// <summary>Draws the slip, if one is up: at the top, a little right of the middle, clear of the messages and of the counters below.</summary>
    public void Draw(HudCanvas canvas)
    {
        if (Count == 0)
        {
            return;
        }

        string name = Up?.Name ?? $"{Count} ACHIEVEMENTS";
        const string earned = "ACHIEVEMENT", several = "ALREADY EARNED";
        int letters = Math.Min(Words, Math.Max(name.Length, several.Length)), width = letters * PixelFont.Advance + 38;
        float share = Math.Clamp(MathF.Min(_clock, Seconds - _clock) / SlideSeconds, 0f, 1f);
        int x = canvas.Width - width - Margin, y = (int)MathF.Round(-(High + 4) + (High + 4 + Margin) * share * (2f - share));
        Paper.Page(canvas, new Rectangle(x, y, width, High), Paper.Card);
        canvas.Rect(x, y, 3, High, Paper.StampRed);
        canvas.Rect(x + 8, y + 6, 20, 20, new Color(206, 196, 168));
        if (Up is Achievement one)
        {
            AchievementIcons.Draw(canvas, one.Id, x + 10, y + 8);
        }
        else
        {
            AchievementIcons.Draw(canvas, AchievementBook.Everything, x + 10, y + 8);
        }

        Paper.Type(canvas, Up is null ? several : earned, x + 34, y + 6, Paper.StampRed);
        Paper.Type(canvas, name, x + 34, y + 17);
    }
}
