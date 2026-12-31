using System.Numerics;

namespace SilverSight.Sim.Actors;

// A handler goes after his dog (GameSim.Dogs.cs). What he sees, and what he does about it, is his own affair.
public sealed partial class Guards
{
    /// <summary>Whether a guard has nothing more pressing to do than follow a dog.</summary>
    public bool MayFollowDog(int index)
    {
        GuardState guard = _guards[index];
        return !Frozen && !guard.Senseless && !guard.Posed && !guard.Asleep && !guard.HasSpotted && !guard.Blind && !guard.Lost
            && guard.Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Curious or GuardMind.Investigate or GuardMind.Search;
    }

    /// <summary>Whether a guard is still one to have a dog: not down, not absent, not with his hands up.</summary>
    public bool HasHisDog(int index)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        return !body.IsDown && guard.Mind is not (GuardMind.Down or GuardMind.HandsUp);
    }

    /// <summary>He goes after the dog, to a place on the trail.</summary>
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

    /// <summary>
    /// A dog is calling over a man who is down: the nearest who is free, and within earshot, comes at a run and looks about him there.
    /// Marksmen stay where they are, and whoever is indoors stays there. False if nobody can.
    /// </summary>
    public bool ComeToDog(Vector3 position, int room, float within)
    {
        int nearest = -1;
        float best = within * within;
        for (int i = 0; i < _guards.Length; i++)
        {
            float away = Vector3.DistanceSquared(_figures.States[_guards[i].Figure].Position, position);
            if (MayFollowDog(i) && _guards[i].Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Curious && _guards[i].Def.Nest is null && HasHisDog(i) && _figures.States[_guards[i].Figure].Room is >= 0 and int stands && _level.Rooms[stands].Def.OpenSky && away < best)
            {
                (nearest, best) = (i, away);
            }
        }

        if (nearest < 0)
        {
            return false;
        }

        EndChat(nearest);
        Hunt(nearest, position, room);
        return true;
    }

    /// <summary>The dog has lost it: he has one look round where the trail ends, and goes back to his round.</summary>
    public void DogLostIt(int index)
    {
        if (MayFollowDog(index))
        {
            StartSearch(index, 1);
        }
    }
}
