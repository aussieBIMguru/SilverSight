using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// What guards notice in Act Three and in no earlier act (R63, D-652): a door the player has left standing open, a friend
// missing from his post, and a lamp that is out. Each is something to go and look at, never the alarm by itself: that takes
// finding something. All of it is off unless the level asks (SensesDef.Vigilant).
public sealed partial class Guards
{
    /// <summary>How far off a guard makes out a door standing open, or that nobody is at a post, in metres. First guesses.</summary>
    public const float OpenDoorSightMetres = 12f, EmptyPostSightMetres = 12f;

    /// <summary>A man within this of his post is at it, in metres, if only on the floor there: then it is his body that is found.</summary>
    public const float AtPostMetres = 3f;

    /// <summary>Height at which he looks for a friend at his post, and at a doorway, in metres.</summary>
    private const float VigilantLooksAt = 1.2f;

    private bool _vigilant;
    private bool[] _leftOpen = [];

    // Which guards have made up their minds about each open door, and about each empty post: a bit for each, as for traces.
    private ulong[] _doorConsidered = [], _postConsidered = [];

    /// <summary>Whether this level's guards notice open doors, empty posts and dead lamps.</summary>
    public bool Vigilant => _vigilant;

    /// <summary>Turns it on. Before the first step.</summary>
    internal void BeVigilant()
    {
        _vigilant = true;
        _leftOpen = new bool[_level.Doors.Count];
        _doorConsidered = new ulong[_level.Doors.Count];
        _postConsidered = new ulong[_guards.Length];
        for (int i = 0; i < _guards.Length; i++)
        {
            KeepsHisPost(i);
        }
    }

    /// <summary>The player has worked a door by hand. Left standing open, it is out of place until it is shut.</summary>
    internal void NoteDoorUsed(int door, DoorPhase phase)
    {
        if (_vigilant)
        {
            _leftOpen[door] = phase is DoorPhase.Opening or DoorPhase.Open;
            _doorConsidered[door] = 0UL;
        }
    }

    /// <summary>
    /// A guard with nothing on his mind looks for what is out of place, in front of him, near enough and in plain sight. He
    /// goes to look once for each.
    /// </summary>
    private void LookForWhatIsWrong(int index, Vector3 eye)
    {
        GuardState guard = _guards[index];
        if (!_vigilant || index >= 64 || guard.Mind is not (GuardMind.Post or GuardMind.Patrol or GuardMind.Chat))
        {
            return;
        }

        FigureState body = _figures.States[guard.Figure];
        ulong me = 1UL << index;
        for (int i = 0; i < _leftOpen.Length; i++)
        {
            if (!_leftOpen[i])
            {
                continue;
            }

            // Shut again, by itself or by anybody: nothing to see.
            if (_state.DoorOpen[i] <= 0f)
            {
                _leftOpen[i] = false;
                continue;
            }

            Portal portal = _level.Portals[_level.Doors[i]];
            Vector2 middle = (portal.A + portal.B) / 2f;
            float floor = _level.Rooms[portal.RoomA].FloorAt(middle);
            if ((_doorConsidered[i] & me) == 0 && InView(body, eye, new Vector3(middle.X, floor + VigilantLooksAt, middle.Y), OpenDoorSightMetres))
            {
                _doorConsidered[i] |= me;
                GoAndSee(guard, new Vector3(middle.X, floor, middle.Y), portal.RoomA, searches: false);
                return;
            }
        }

        for (int i = 0; i < _guards.Length; i++)
        {
            // Only a man who stands at a post is missed from it, and by nobody who knows already that he is down.
            GuardState other = _guards[i];
            FigureState his = _figures.States[other.Figure];
            if (i == index || !his.IsDown || (_postConsidered[i] & me) != 0 || guard.BodiesSeen[other.Figure]
                || other.Def.Hidden || other.Def.Route is { Length: > 0 })
            {
                continue;
            }

            Vector3 post = _level.Figures[other.Figure].Def.Position;
            if ((his.Stowed || Vector3.Distance(his.Position, post) > AtPostMetres)
                && InView(body, eye, post + Vector3.UnitY * VigilantLooksAt, EmptyPostSightMetres))
            {
                _postConsidered[i] |= me;
                GoAndSee(guard, post, _level.Figures[other.Figure].Room, searches: true);
                return;
            }
        }
    }

    /// <summary>A lamp out of reach of everybody's eyes when it broke is found dark by whoever next comes by. Those who saw it go have been to look already.</summary>
    private void LeaveDeadLamp(Vector3 position, int room, ulong seenBy)
    {
        if (_vigilant)
        {
            int trace = _nextTrace;
            AddTrace(position, room, loud: false);
            _traces[trace].Considered = seenBy;
        }
    }

    private void GoAndSee(GuardState guard, Vector3 where, int room, bool searches)
    {
        guard.Interest = where;
        guard.InterestRoom = room;
        guard.Notice = MathF.Max(guard.Notice, Suspicious);
        guard.Searches |= searches;
    }

    /// <summary>Whether a point is ahead of a man, near enough, and in plain sight.</summary>
    private bool InView(FigureState body, Vector3 eye, Vector3 point, float within)
    {
        Vector3 to = point - eye;
        float distance = to.Length();
        Vector2 flat = new(to.X, to.Z), forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        bool ahead = flat.LengthSquared() < 0.25f || Vector2.Dot(Vector2.Normalize(flat), forward) >= MathF.Cos(Tuning.EdgeDegrees * MathF.PI / 180f);

        // A door is itself in the way of its own doorway while it swings: look at a point just this side of it.
        return distance > 0.01f && distance <= within && ahead
            && _level.HasClearSight(_state, eye, point - to / distance * MathF.Min(0.4f, distance / 2f), body.Room);
    }
}
