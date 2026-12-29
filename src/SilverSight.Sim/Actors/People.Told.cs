using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;

namespace SilverSight.Sim.Actors;

// Somebody the sim is moving about for the story (AIRPORT): staff who go up to a courier, a courier led away, one who runs.
// They go by the same rooms and planner as everyone else, nothing frightens them, and nobody they meet holds them up.
public sealed partial class People
{
    /// <summary>Seconds between working out a way that has not worked yet.</summary>
    private const float ToldReplanSeconds = 0.5f;

    /// <summary>
    /// Sends somebody somewhere at a speed, whatever they were doing. False if they are not one of the level's people, are
    /// down, or there is no room there; the way itself is worked out as they go.
    /// </summary>
    public bool Tell(int figure, Vector3 to, float speed)
    {
        if (PersonOf(figure) is not Person person || _figures.States[figure].IsDown || person.State is PersonState.Dead)
        {
            return false;
        }

        int room = _level.FindRoom(to + Vector3.UnitY * 0.3f);
        if (room < 0)
        {
            return false;
        }

        person.State = PersonState.Told;
        person.Fleeing = false;
        person.ToldTo = to;
        person.ToldRoom = room;
        person.ToldSpeed = speed;
        person.ReplanIn = 0f;
        person.Path.Clear();
        return true;
    }

    /// <summary>Has somebody stop where they are and stand, turning to face a place.</summary>
    public void Stand(int figure, Vector3 facing)
    {
        if (PersonOf(figure) is Person person && person.State != PersonState.Dead)
        {
            person.State = PersonState.Told;
            person.Fleeing = false;
            person.ToldRoom = -1;
            person.ToldFacing = facing;
            person.Path.Clear();
        }
    }

    /// <summary>Somebody who was being told where to go is their own again: what frightens anyone frightens them.</summary>
    public void LetGo(int figure)
    {
        if (PersonOf(figure) is { State: PersonState.Told } person)
        {
            person.State = PersonState.Calm;
            person.FrightLeft = 0f;
            person.Path.Clear();
        }
    }

    /// <summary>How somebody holds themselves while they stand; null for simply standing.</summary>
    public void Pose(int figure, PoseClip? clip)
    {
        if (PersonOf(figure) is Person person)
        {
            person.Standing = clip;
        }
    }

    private void StepTold(Person person, FigureState body, float stepSeconds, List<SimEvent> events)
    {
        if (body.Absent)
        {
            return;
        }

        if (person.ToldRoom < 0)
        {
            Walk(person, body, 0f, stepSeconds, events);
            Vector3 to = person.ToldFacing - body.Position;
            if (to.X * to.X + to.Z * to.Z > 1e-4f)
            {
                float turn = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - body.Yaw, MathF.Tau), most = TurnRadiansPerSecond * stepSeconds;
                _figures.Place(person.Figure, body.Position, body.Yaw + Math.Clamp(turn, -most, most), body.Room);
            }

            return;
        }

        person.ReplanIn -= stepSeconds;
        bool there = Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(person.ToldTo.X, person.ToldTo.Z)) < ArriveMetres * 1.5f;
        if (!there && person.Path.Done && person.ReplanIn <= 0f)
        {
            person.ReplanIn = ToldReplanSeconds;
            if (!_planner.Plan(body.Position, body.Room, person.ToldTo, person.ToldRoom, person.Path))
            {
                person.Path.Clear();
            }
        }

        Walk(person, body, there ? 0f : person.ToldSpeed, stepSeconds, events);
    }
}
