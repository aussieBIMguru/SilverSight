using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// How the few who go to where a shot came from get there (R39): level with each other, stopping short to aim
// at the place, and only then searching. Who is sent, and what the rest do, is in Guards.Group.cs.
public sealed partial class Guards
{
    /// <summary>A new shot this far from the last is a new place to go, in metres.</summary>
    private const float NewPlaceMetres = 4f;

    /// <summary>How far above where the shot came from he looks to say he can see the place, in metres.</summary>
    private const float SpotLookHeight = 0.4f;

    /// <summary>
    /// One of those going to where a shot came from. They keep level with each other, stop short once they can
    /// see the place, aim at it, and only then search. Returns true while he has something of this to do that
    /// isn't walking.
    /// </summary>
    private bool ThinkCloseIn(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (guard.ReplanIn <= 0f && !guard.SeesPlayer && Vector3.Distance(guard.Destination, guard.Interest) > NewPlaceMetres)
        {
            // Fired on again from somewhere else: that is where they go now.
            guard.ReplanIn = ChaseReplanSeconds;
            guard.AimLeft = 0f;
            guard.Pausing = false;
            GoTo(index, guard.Interest, Tuning.WarySpeed);
            CarryGunFor(index);
        }

        if (guard.AimLeft > 0f)
        {
            Face(index, guard.Interest);
            guard.AimLeft -= stepSeconds;
            if (guard.AimLeft <= 0f)
            {
                SearchAsTeam(index);
            }

            return true;
        }

        if (guard.SeesPlayer)
        {
            return false;
        }

        if (SeesTheSpot(guard, body))
        {
            guard.AimLeft = Tuning.CloseInAimSeconds;
            guard.Pausing = false;
            StepAside(index, body);
            Face(index, guard.Interest);
            _figures.SetArms(guard.Figure, guard.Armed ? Bodies.GuardClips.AimArms : null);
            return true;
        }

        return WaitsForOthers(index, stepSeconds);
    }

    /// <summary>Whether he is near enough to where the shot came from to stop, and can see it.</summary>
    private bool SeesTheSpot(GuardState guard, FigureState body)
    {
        Vector3 to = guard.Interest - body.Position;
        float stop = Tuning.CloseInStopMetres + guard.TeamPlace * Tuning.CloseInStaggerMetres;
        return to.X * to.X + to.Z * to.Z <= stop * stop && MathF.Abs(to.Y) < SameFloorMetres + 1f
            && _level.HasLineOfSight(_state, body.Position + Vector3.UnitY * Tuning.EyeHeight, guard.Interest + Vector3.UnitY * SpotLookHeight, body.Room);
    }

    /// <summary>The second and third step out to either side as they stop, where there is floor.</summary>
    private void StepAside(int index, FigureState body)
    {
        GuardState guard = _guards[index];
        Halt(index);
        Vector2 to = new(guard.Interest.X - body.Position.X, guard.Interest.Z - body.Position.Z);
        if (guard.TeamPlace == 0 || body.Room < 0 || to.LengthSquared() < 0.01f)
        {
            return;
        }

        to = Vector2.Normalize(to);
        Vector2 side = new Vector2(-to.Y, to.X) * (guard.TeamPlace == 1 ? Tuning.CloseInSpreadMetres : -Tuning.CloseInSpreadMetres);
        Vector2 there = new Vector2(body.Position.X, body.Position.Z) + side;
        Room room = _level.Rooms[body.Room];
        if (room.ContainsPlan(there, -(Figures.BodyRadius + 0.05f)))
        {
            GoTo(index, new Vector3(there.X, room.FloorAt(there), there.Y), Tuning.WarySpeed);
        }
    }

    /// <summary>Holds the man in front until those behind him are nearly level, for so long and no longer.</summary>
    private bool WaitsForOthers(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        if (guard.WaitLeft <= 0f || guard.Path.Done)
        {
            return Resume(index);
        }

        float mine = PathLeft(guard), furthest = mine;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState other = _guards[i];
            if (i != index && other.ClosingIn && other.Mind == GuardMind.Investigate && other.AimLeft <= 0f && !other.Path.Done
                && !_figures.States[other.Figure].IsDown && Vector3.DistanceSquared(other.Interest, guard.Interest) < NewPlaceMetres * NewPlaceMetres)
            {
                furthest = MathF.Max(furthest, PathLeft(other));
            }
        }

        if (furthest - mine <= (guard.Pausing ? Tuning.AbreastAgainMetres : Tuning.AbreastMetres))
        {
            return Resume(index);
        }

        guard.Pausing = true;
        guard.WaitLeft -= stepSeconds;
        guard.WishSpeed = 0f;
        Face(index, guard.Interest);
        return true;
    }

    /// <summary>Sets a man who was waiting on his way again. Always false: he has nothing to do but walk.</summary>
    private bool Resume(int index)
    {
        GuardState guard = _guards[index];
        if (guard.Pausing)
        {
            guard.Pausing = false;
            guard.Facing = false;
            guard.WishSpeed = Tuning.WarySpeed;
        }

        return false;
    }

    /// <summary>How far he still has to walk, in metres.</summary>
    private float PathLeft(GuardState guard)
    {
        float left = 0f;
        Vector3 from = _figures.States[guard.Figure].Position;
        for (int i = guard.Path.Next; i < guard.Path.Count; i++)
        {
            Vector3 to = guard.Path.Point(i);
            left += Vector3.Distance(from, to);
            from = to;
        }

        return left;
    }

    /// <summary>Done aiming: the first of them walks up to the place itself, and the others take the rooms round it.</summary>
    private void SearchAsTeam(int index)
    {
        GuardState guard = _guards[index];
        bool leads = true;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState other = _guards[i];
            leads &= i == index || !other.ClosingIn || !other.Responding || _figures.States[other.Figure].IsDown || other.TeamPlace > guard.TeamPlace;
        }

        if (leads)
        {
            StartSearch(index, Tuning.SearchPlaces);
        }
        else
        {
            SearchRoundAbout(index, Tuning.SearchPlaces, guard.InterestRoom);
        }
    }
}
