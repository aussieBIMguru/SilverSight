using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A board on a wall that shows one of the mission's clocks, live, as lit digits (R36; Gavin, 25 Dec
/// 2026: "the countdown timers seemed generally wrong and out of alignment with the actual timer": they
/// were a picture that read 03:59). It shows minutes and seconds of whichever of <see cref="Clocks"/> is
/// running with least left, which is what the top of the screen counts (<see cref="GameSim.ClockShown"/>),
/// by the same rounding (<see cref="Countdown.WholeOf"/>); with none running, what the last of them
/// stopped at. It is only looked at: it stops nobody and no bullet.
/// </summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">The id of the room it hangs in.</param>
/// <param name="Centre">The middle of its face.</param>
/// <param name="Faces">Which way its face looks, in plan (X, Z): a unit vector out from the wall it is on.</param>
public sealed record ClockBoardDef(string Id, string Room, Vector3 Centre, Vector2 Faces)
{
    /// <summary>The ids of the clocks it can show (<see cref="ClockDef.Id"/>).</summary>
    public string[] Clocks { get; init; } = [];

    /// <summary>How wide and how high the board is, in metres.</summary>
    public float Width { get; init; } = 3f;

    /// <inheritdoc cref="Width"/>
    public float Height { get; init; } = 1.5f;
}

/// <summary>What a <see cref="ClockBoardDef"/> shows at one moment.</summary>
/// <param name="Whole">The whole seconds it shows.</param>
/// <param name="Clock">Which of the mission's clocks it is showing, by its place in the list; −1 if none of its clocks has started.</param>
/// <param name="Running">True while that clock is counting down; false for one that is stopped, has run out, or has not started.</param>
public readonly record struct BoardReading(int Whole, int Clock, bool Running)
{
    /// <summary>The four digits it shows: tens of minutes, minutes, tens of seconds, seconds. Past 99:59 it shows 99:59.</summary>
    public (int M10, int M1, int S10, int S1) Digits
    {
        get
        {
            int whole = Math.Clamp(Whole, 0, 99 * 60 + 59), minutes = whole / 60, seconds = whole % 60;
            return (minutes / 10, minutes % 10, seconds / 10, seconds % 10);
        }
    }

    /// <summary>The same as text, "02:45": for tests, and for anything that would rather read than draw.</summary>
    public override string ToString()
    {
        (int m10, int m1, int s10, int s1) = Digits;
        return $"{m10}{m1}:{s10}{s1}";
    }
}
