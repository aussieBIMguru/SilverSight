using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// A guard in a room full of smoke (Gavin, R40 play-test: "ideally guards stop and vaguely wander, currently
// they all sort of bunched together"). He stops, forgets what he was about, and feels his way a few steps at
// a time, away from the others. They had bunched because the bomb's own hiss was a noise worth going to, and
// every one of them went to the same spot. When it thins he searches from where he stands, not from there.
public sealed partial class Guards
{
    /// <summary>How fast a man feels his way through smoke, in metres a second. First guess.</summary>
    public const float LostSpeed = 0.8f;

    /// <summary>The shortest and longest he goes in one direction, in metres. First guesses.</summary>
    private const float LostLeast = 1.2f, LostMost = 3f;

    /// <summary>The shortest and longest he stands still between, in seconds. First guesses.</summary>
    private const float LostStandLeast = 0.5f, LostStandMost = 1.6f;

    /// <summary>The longest he keeps trying one direction, in seconds: something he can't see may be in the way.</summary>
    private const float LostWalkMost = 4f;

    /// <summary>How many directions he considers. He takes the one that leaves him furthest from the others.</summary>
    private const int LostTries = 5;

    /// <summary>Whether smoke has a guard groping about: he is in it, on his feet, and nobody has his hands up.</summary>
    private bool InSmoke(int index)
    {
        GuardState guard = _guards[index];
        int room = _figures.States[guard.Figure].Room;
        return room >= 0 && _state.SmokeHides(room) && !guard.Def.Dummy && !Unsuspecting && index != _duellist && guard.Mind != GuardMind.HandsUp;
    }

    /// <summary>One step of being lost in smoke, and of coming out of it.</summary>
    private void StepLost(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        guard.SeesPlayer = false;
        guard.ClearRays = 0;
        guard.Exposure = 0f;
        guard.UnseenSeconds += stepSeconds;
        if (!InSmoke(index))
        {
            FindsHimself(index);
            return;
        }

        // Just caught by it, or something he has heard since has set him off somewhere: he stops.
        if (!guard.Lost || guard.Mind != GuardMind.Search || (guard.WishSpeed > 0f && guard.Destination != guard.LostTo))
        {
            EndChat(index);
            StopFiring(guard);
            guard.FleeLeft = guard.ThrowIn = 0f;
            guard.FoundBody = guard.AlarmButton = -1;
            guard.ClosingIn = false;
            guard.Alert = true;
            guard.Lost = true;
            SetMind(index, GuardMind.Search);
            StandLost(index);
        }

        guard.LostIn -= stepSeconds;
        bool walking = guard.WishSpeed > 0f && !guard.Path.Done;
        if (walking && guard.LostIn > 0f)
        {
            return;
        }

        if (walking || guard.WishSpeed > 0f)
        {
            StandLost(index);
        }
        else if (guard.LostIn <= 0f)
        {
            FeelHisWay(index);
        }
    }

    /// <summary>He stands a moment, turned some way or other.</summary>
    private void StandLost(int index)
    {
        GuardState guard = _guards[index];
        Halt(index);
        guard.LostIn = LostStandLeast + (LostStandMost - LostStandLeast) * _random.NextFloat();
        guard.FaceYaw = _figures.States[guard.Figure].Yaw + (_random.NextFloat() * 2f - 1f) * MathF.PI / 2f;
        guard.Facing = true;
    }

    /// <summary>He sets off a few steps, by choice where nobody else is.</summary>
    private void FeelHisWay(int index)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        Vector3 best = body.Position;
        float clearest = -1f;
        for (int i = 0; i < LostTries; i++)
        {
            float way = _random.NextFloat() * MathF.Tau, far = LostLeast + (LostMost - LostLeast) * _random.NextFloat();
            Vector3 point = body.Position + new Vector3(MathF.Sin(way) * far, 0f, MathF.Cos(way) * far);
            if (!_level.Rooms[body.Room].ContainsPlan(new Vector2(point.X, point.Z), -_shape.Radius))
            {
                continue;
            }

            float clear = NearestOther(index, point);
            if (clear > clearest)
            {
                clearest = clear;
                best = point;
            }
        }

        if (clearest < 0f || !GoTo(index, best, LostSpeed))
        {
            StandLost(index);
            return;
        }

        guard.LostTo = best;
        guard.LostIn = LostWalkMost;
    }

    /// <summary>How far a point is from the nearest other guard on his feet, or from where one of them is feeling his way to.</summary>
    private float NearestOther(int index, Vector3 point)
    {
        float nearest = float.MaxValue;
        for (int i = 0; i < _guards.Length; i++)
        {
            FigureState body = _figures.States[_guards[i].Figure];
            if (i == index || body.IsDown || body.Absent)
            {
                continue;
            }

            nearest = MathF.Min(nearest, Vector3.Distance(point, body.Position));
            if (_guards[i].Lost && _guards[i].WishSpeed > 0f)
            {
                nearest = MathF.Min(nearest, Vector3.Distance(point, _guards[i].LostTo));
            }
        }

        return nearest;
    }

    /// <summary>It has thinned enough to see by: he looks about from where he is, unless he was storming the place, when he comes on.</summary>
    private void FindsHimself(int index)
    {
        GuardState guard = _guards[index];
        guard.Lost = false;
        guard.Notice = MathF.Max(guard.Notice, Suspicious);
        if (!guard.Armed && guard.DroppedGun >= 0)
        {
            SetMind(index, GuardMind.Post);
        }
        else if (guard.Wave >= SiegeDef.FirstWave)
        {
            GoTo(index, guard.Interest, Tuning.WarySpeed);
        }
        else if (guard.Mind != GuardMind.HandsUp)
        {
            FigureState body = _figures.States[guard.Figure];
            guard.Interest = body.Position;
            guard.InterestRoom = body.Room;
            StartSearch(index, Tuning.SearchPlaces);
        }
    }
}
