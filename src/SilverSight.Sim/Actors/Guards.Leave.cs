using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// People who are on their way out of the level and mind nothing else: a manager with a call to take, and workers running for their lives
// (FACTORY, R67). They walk or run to a place and are gone.
public sealed partial class Guards
{
    /// <summary>How near the place counts as there, in metres, how long before another way is looked for, in seconds, and how often before they get down where they are. First guesses.</summary>
    private const float LeftMetres = 0.9f, LeaveAgainSeconds = 1.2f;

    /// <inheritdoc cref="LeftMetres"/>
    private const int LeaveTries = 6;

    /// <summary>How many of those who ran have got away.</summary>
    public int GotAway { get; private set; }

    /// <summary>Sends somebody off to a place, where they are gone. False if they can't go anywhere: down, or not there.</summary>
    /// <param name="index">Who.</param>
    /// <param name="to">Where to.</param>
    /// <param name="speed">How fast, in metres a second.</param>
    /// <param name="runs">True if they are running for it, and are to be counted when they get there.</param>
    public bool SendAway(int index, Vector3 to, float speed, bool runs = false)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (body.IsDown || body.Absent || guard.Mind == GuardMind.Reserve)
        {
            return false;
        }

        EndChat(index);
        StopFiring(guard);
        Halt(index);
        if (guard.Seated)
        {
            StandUp(index);
        }

        (guard.LeavesFor, guard.LeaveSpeed, guard.LeaveRuns, guard.LeaveTries) = (to, speed, runs, 0);
        guard.Responding = guard.ClosingIn = guard.SeesPlayer = guard.HasSpotted = false;
        guard.Notice = guard.ReplanIn = 0f;
        guard.Mind = GuardMind.Post;
        guard.Stance = null;
        guard.InHabit = false;
        _figures.SetArms(guard.Figure, null);
        return true;
    }

    /// <summary>Somebody held back takes their place as if they had been there all along. True if they did.</summary>
    public bool Appear(int index)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (guard.Mind != GuardMind.Reserve || body.IsDown)
        {
            return false;
        }

        body.Absent = false;
        guard.Mind = GuardMind.Post;
        return true;
    }

    private void StepLeaving(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        Vector3 at = _figures.States[guard.Figure].Position, to = guard.LeavesFor!.Value;
        if (Vector2.Distance(new Vector2(at.X, at.Z), new Vector2(to.X, to.Z)) < LeftMetres && MathF.Abs(at.Y - to.Y) < SameFloorMetres)
        {
            GotAway += guard.LeaveRuns ? 1 : 0;
            guard.LeavesFor = null;
            CarryAway(index);
            _figures.States[guard.Figure].Absent = true;
            return;
        }

        guard.ReplanIn -= stepSeconds;
        if (!guard.Path.Done || guard.ReplanIn > 0f)
        {
            return;
        }

        guard.ReplanIn = LeaveAgainSeconds;
        if (!GoTo(index, to, guard.LeaveSpeed) && ++guard.LeaveTries >= LeaveTries)
        {
            // No way out from there: they stay, and keep down if there is a reason to.
            guard.LeavesFor = null;
        }
    }
}