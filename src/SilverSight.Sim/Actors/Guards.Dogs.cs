using System.Numerics;

namespace SilverSight.Sim.Actors;

// A handler goes where his dog pulls him (GameSim.Dogs.cs). What he sees, and what he does about it, is his own affair.
public sealed partial class Guards
{
    /// <summary>Whether a guard has nothing more pressing to do than follow a dog.</summary>
    public bool MayFollowDog(int index)
    {
        GuardState guard = _guards[index];
        return !Frozen && !guard.Senseless && !guard.Posed && !guard.Asleep && !guard.HasSpotted && !guard.Blind && !guard.Lost
            && guard.Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Curious or GuardMind.Investigate or GuardMind.Search;
    }

    /// <summary>Whether a guard is still on his feet and holding a lead: not down, not absent, not with his hands up.</summary>
    public bool HoldsLead(int index)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        return !body.IsDown && guard.Mind is not (GuardMind.Down or GuardMind.HandsUp);
    }

    /// <summary>The dog pulls him on to a place on the trail.</summary>
    public void FollowDog(int index, Vector3 point, int room, float speed)
    {
        GuardState guard = _guards[index];
        EndChat(index);
        SetMind(index, GuardMind.Investigate);
        guard.MindSeconds = 0f;
        guard.ClosingIn = false;
        guard.Pausing = false;
        guard.Interest = point;
        guard.InterestRoom = room;
        GoTo(index, point, speed);
    }

    /// <summary>The dog has stopped to eat: he comes up to it and stands there until it has done.</summary>
    public void WaitForDog(int index, Vector3 point, int room, float speed)
    {
        Vector3 mine = BodyOf(index).Position;
        FollowDog(index, point, room, speed);
        if (Vector2.Distance(new Vector2(point.X, point.Z), new Vector2(mine.X, mine.Z)) < WaitsWithinMetres)
        {
            Halt(index);
            Face(index, point);
        }
    }

    private const float WaitsWithinMetres = 1.6f;

    /// <summary>The dog has lost it: he has one look round where the trail ends, and goes back to his round.</summary>
    public void DogLostIt(int index)
    {
        if (MayFollowDog(index))
        {
            StartSearch(index, 1);
        }
    }
}
