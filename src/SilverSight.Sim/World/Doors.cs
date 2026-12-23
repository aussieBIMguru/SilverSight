using System.Numerics;
using SilverSight.Sim.Core;

namespace SilverSight.Sim.World;

/// <summary>What a door is doing.</summary>
public enum DoorPhase
{
    /// <summary>Shut.</summary>
    Closed,
    /// <summary>On its way open.</summary>
    Opening,
    /// <summary>Fully open, counting down to closing if it closes by itself.</summary>
    Open,
    /// <summary>On its way shut.</summary>
    Closing,
}

/// <summary>Where a body stands, for doors to avoid shutting on it.</summary>
/// <param name="Plan">Its centre in plan.</param>
/// <param name="Radius">Its radius.</param>
public readonly record struct BodyFootprint(Vector2 Plan, float Radius);

/// <summary>
/// Moves every door: opens on use, holds, then closes unless someone is standing in the way. How far each is
/// open lives in <see cref="LevelState.DoorOpen"/>, where rays and bodies read it.
/// </summary>
public sealed class Doors
{
    /// <summary>A door won't shut while a body is within this distance of touching its opening, in metres.</summary>
    public const float ClearMargin = 0.1f;

    /// <summary>
    /// A locked or one-way door shuts unless a body overlaps its line by more than this, in metres: someone
    /// pressed against its face (a radius away, give or take) doesn't count as standing in it.
    /// </summary>
    public const float SecureMargin = 0.06f;

    private readonly Level _level;
    private readonly LevelState _state;
    private readonly DoorPhase[] _phase;
    private readonly float[] _holdLeft;

    /// <summary>Creates the door mover for a level.</summary>
    public Doors(Level level, LevelState state)
    {
        _level = level;
        _state = state;
        _phase = new DoorPhase[level.Doors.Count];
        _holdLeft = new float[level.Doors.Count];
        for (int i = 0; i < _phase.Length; i++)
        {
            _phase[i] = state.DoorOpen[i] >= 1f ? DoorPhase.Open : DoorPhase.Closed;

            // A door that starts open stays open until someone uses it: it was left that way on purpose.
            // (Its hold time counts only from when it is next opened.)
            _holdLeft[i] = float.PositiveInfinity;
        }
    }

    /// <summary>What a door is doing.</summary>
    public DoorPhase Phase(int door) => _phase[door];

    /// <summary>Use a door: opens one that is shut or shutting, shuts one that is open or opening.</summary>
    public void Use(int door, List<SimEvent>? events = null)
    {
        if (_phase[door] is DoorPhase.Closed or DoorPhase.Closing)
        {
            _phase[door] = DoorPhase.Opening;
            events?.Add(new SimEvent(SimEventKind.DoorOpening, door, Centre(door)));
        }
        else
        {
            _phase[door] = DoorPhase.Closing;
            events?.Add(new SimEvent(SimEventKind.DoorClosing, door, Centre(door)));
        }
    }

    /// <summary>
    /// The door a body could use from here: within reach, roughly ahead, and in this room or the next. −1 if none.
    /// </summary>
    /// <param name="eye">Where the body's eye is.</param>
    /// <param name="yaw">Which way it faces.</param>
    /// <param name="room">The room it is in.</param>
    /// <param name="reach">How far it can reach, in metres.</param>
    /// <param name="coneCosine">How far off its centre line the door may be, as a cosine.</param>
    public int FindUsable(Vector3 eye, float yaw, int room, float reach, float coneCosine)
    {
        if (room < 0)
        {
            return -1;
        }

        Vector2 plan = new(eye.X, eye.Z);
        Vector2 forward = new(-MathF.Sin(yaw), -MathF.Cos(yaw));
        int best = -1;
        float bestDistance = reach;
        for (int door = 0; door < _phase.Length; door++)
        {
            Portal portal = _level.Portals[_level.Doors[door]];
            if (!IsNearRoom(portal, room) || eye.Y < portal.Sill || eye.Y > portal.Head + 1f)
            {
                continue;
            }

            Vector2 closest = BodyCollider.ClosestOnSegment(plan, portal.A, portal.B);
            float distance = Vector2.Distance(plan, closest);
            bool ahead = distance < 0.3f || Vector2.Dot((closest - plan) / distance, forward) >= coneCosine;
            if (ahead && distance <= bestDistance)
            {
                bestDistance = distance;
                best = door;
            }
        }

        return best;
    }

    /// <summary>Advances every door one step.</summary>
    /// <param name="stepSeconds">Length of the step.</param>
    /// <param name="bodies">Everyone a door must not shut on.</param>
    /// <param name="events">Where to report doors starting and finishing; may be null.</param>
    public void Step(float stepSeconds, ReadOnlySpan<BodyFootprint> bodies, List<SimEvent>? events = null)
    {
        for (int door = 0; door < _phase.Length; door++)
        {
            DoorDef def = _level.Portals[_level.Doors[door]].Def.Door!;
            float travel = stepSeconds / MathF.Max(def.OpenSeconds, 0.01f);
            switch (_phase[door])
            {
                case DoorPhase.Opening:
                    _state.DoorOpen[door] = MathF.Min(1f, _state.DoorOpen[door] + travel);
                    if (_state.DoorOpen[door] >= 1f)
                    {
                        _phase[door] = DoorPhase.Open;
                        _holdLeft[door] = def.HoldSeconds;
                        events?.Add(new SimEvent(SimEventKind.DoorOpened, door, Centre(door)));
                    }

                    break;

                case DoorPhase.Open:
                    if (def.HoldSeconds <= 0f)
                    {
                        break;
                    }

                    _holdLeft[door] -= stepSeconds;
                    if (_holdLeft[door] <= 0f && !IsBlocked(door, bodies))
                    {
                        _phase[door] = DoorPhase.Closing;
                        events?.Add(new SimEvent(SimEventKind.DoorClosing, door, Centre(door)));
                    }

                    break;

                case DoorPhase.Closing:
                    if (IsBlocked(door, bodies))
                    {
                        // Someone stepped into the doorway: open again rather than trap them.
                        _phase[door] = DoorPhase.Opening;
                        events?.Add(new SimEvent(SimEventKind.DoorOpening, door, Centre(door)));
                        break;
                    }

                    _state.DoorOpen[door] = MathF.Max(0f, _state.DoorOpen[door] - travel);
                    if (_state.DoorOpen[door] <= 0f)
                    {
                        _phase[door] = DoorPhase.Closed;
                        events?.Add(new SimEvent(SimEventKind.DoorClosed, door, Centre(door)));
                    }

                    break;
            }
        }
    }

    private bool IsBlocked(int door, ReadOnlySpan<BodyFootprint> bodies)
    {
        Portal portal = _level.Portals[_level.Doors[door]];

        // An ordinary door is polite: it waits for anyone near enough to touch it. A locked or one-way door
        // waits only for someone actually standing in it, or leaning on it as it closed behind a guard
        // would open it again from the wrong side.
        float margin = _state.DoorLocked[door] || portal.Def.Door!.OneWay ? -SecureMargin : ClearMargin;
        foreach (BodyFootprint body in bodies)
        {
            if (BodyCollider.DistanceToSegment(body.Plan, portal.A, portal.B) < body.Radius + margin)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsNearRoom(Portal portal, int room)
    {
        if (portal.RoomA == room || portal.RoomB == room)
        {
            return true;
        }

        foreach (int index in _level.Rooms[room].Portals)
        {
            int next = _level.Portals[index].Other(room);
            if (portal.RoomA == next || portal.RoomB == next)
            {
                return true;
            }
        }

        return false;
    }

    private Vector3 Centre(int door)
    {
        Portal portal = _level.Portals[_level.Doors[door]];
        Vector2 middle = (portal.A + portal.B) / 2f;
        return new Vector3(middle.X, (portal.Sill + portal.Head) / 2f, middle.Y);
    }
}
