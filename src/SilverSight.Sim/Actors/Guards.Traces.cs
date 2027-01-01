using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// What devices tell the guards (R7): a camera that has seen someone, a microphone that has heard something,
// a spotlight with someone in it, and the traces left behind: a dead camera, a dark spotlight, broken glass.
// Each trace has a chance to be checked by a guard who comes within sight of it, so quiet methods matter.
public sealed partial class Guards
{
    /// <summary>Most traces remembered at once; the oldest is forgotten.</summary>
    public const int MaxTraces = 16;

    /// <summary>How far away a guard can make out that something is wrong with a device, in metres.</summary>
    public const float TraceSightMetres = 12f;

    /// <summary>Chance that a guard who sees a trace goes to check it. He decides once for each trace.</summary>
    public const float TraceCheckChance = 0.5f;

    private readonly (Vector3 Position, int Room, bool Loud, ulong Considered)[] _traces = new (Vector3, int, bool, ulong)[MaxTraces];
    private int _traceCount;
    private int _nextTrace;

    /// <summary>How many traces are remembered.</summary>
    public int TraceCount => _traceCount;

    /// <summary>
    /// Something has been left that a guard might notice: a broken camera, a spotlight gone dark, a smashed
    /// pane. Nothing happens until a guard comes within sight of it.
    /// </summary>
    /// <param name="position">Where it is.</param>
    /// <param name="room">The room that is in.</param>
    /// <param name="loud">True when it means real trouble (something shot), so whoever checks it searches properly.</param>
    public void AddTrace(Vector3 position, int room, bool loud)
    {
        _traces[_nextTrace] = (position, room, loud, 0UL);
        _nextTrace = (_nextTrace + 1) % MaxTraces;
        _traceCount = Math.Min(_traceCount + 1, MaxTraces);
    }

    /// <summary>
    /// The nearest guard who is doing nothing else goes to look at a place: what a microphone that hears
    /// something does. Returns false if nobody is free or can get there.
    /// </summary>
    public bool SendNearestToLook(Vector3 position, int room)
    {
        // The nearest who has a way there; where nobody has, the nearest, who goes as far as they can.
        int nearest = NearestFree(position, room, withAWay: true) is >= 0 and int walks ? walks : NearestFree(position, room, withAWay: false);
        if (nearest < 0)
        {
            return false;
        }

        GuardState sent = _guards[nearest];
        sent.Interest = position;
        sent.InterestRoom = room;
        sent.Notice = MathF.Max(sent.Notice, Suspicious);
        LastSentToLook = nearest;
        return true;
    }

    /// <summary>Whoever was last sent, by place in <see cref="All"/>; −1 before anybody has been.</summary>
    internal int LastSentToLook { get; private set; } = -1;

    private readonly RoutePath _looksAlong = new();

    private int NearestFree(Vector3 position, int room, bool withAWay)
    {
        int nearest = -1;
        float best = float.MaxValue;
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            bool free = guard.Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Curious;
            float distance = Vector3.DistanceSquared(body.Position, position);
            if (free && !guard.Senseless && !guard.Posed && !body.IsDown && !Frozen && distance < best && (!withAWay || Planner.Plan(body.Position, body.Room, position, room, _looksAlong)))
            {
                best = distance;
                nearest = i;
            }
        }

        return nearest;
    }

    /// <summary>The player is standing in a spotlight's beam: every guard who can see them has spotted them.</summary>
    public void CaughtInSpotlight()
    {
        for (int i = 0; i < _guards.Length; i++)
        {
            if (_guards[i].SeesPlayer && !_guards[i].HasSpotted && _guards[i].Mind != GuardMind.HandsUp)
            {
                _guards[i].Notice = 1f;
            }
        }
    }

    /// <summary>A camera has seen the player: the waves, if the alarm follows, know where to run to.</summary>
    public void NotePlayerSeenAt(Vector3 feet, int room)
    {
        _lastKnownPlayer = feet;
        _lastKnownRoom = room;
    }

    /// <summary>
    /// A guard with nothing on his mind looks for traces he hasn't yet considered: in front of him, near
    /// enough, in plain sight. For each he sees he decides once whether to go and check.
    /// </summary>
    private void LookForTraces(int index, Vector3 eye)
    {
        GuardState guard = _guards[index];
        if (_traceCount == 0 || index >= 64 || guard.Mind is not (GuardMind.Post or GuardMind.Patrol or GuardMind.Chat))
        {
            return;
        }

        FigureState body = _figures.States[guard.Figure];
        Vector2 forward = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
        float cone = MathF.Cos(Tuning.EdgeDegrees * MathF.PI / 180f);
        for (int i = 0; i < _traceCount; i++)
        {
            (Vector3 position, int room, bool loud, ulong considered) = _traces[i];
            if ((considered & (1UL << index)) != 0)
            {
                continue;
            }

            Vector3 to = position - eye;
            Vector2 flat = new(to.X, to.Z);
            bool ahead = flat.LengthSquared() < 0.25f || Vector2.Dot(Vector2.Normalize(flat), forward) >= cone;

            // Most traces are on a wall: look at a point just this side of it.
            Vector3 nearSide = position - Vector3.Normalize(to) * 0.3f;
            if (to.Length() > TraceSightMetres || !ahead || !_level.HasClearSight(_state, eye, nearSide, body.Room))
            {
                continue;
            }

            _traces[i].Considered = considered | (1UL << index);
            if (_vigilant || _random.NextFloat() < TraceCheckChance)
            {
                guard.Interest = new Vector3(position.X, body.Position.Y, position.Z);
                guard.InterestRoom = room;
                guard.Notice = MathF.Max(guard.Notice, Suspicious);
                guard.Searches |= loud;
                return;
            }
        }
    }
}
