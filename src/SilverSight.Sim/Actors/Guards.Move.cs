using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

public sealed partial class Guards
{
    /// <summary>Above this speed, in metres per second, he runs rather than walks.</summary>
    public const float RunsAbove = 3f;

    /// <summary>Below this speed he counts as standing, and plays his standing clip.</summary>
    private const float StandsBelow = 0.2f;

    /// <summary>How many points ahead on his path he looks for a door to open.</summary>
    private const int DoorLookAhead = 3;

    /// <summary>How quickly a knock from a hit is paid out as movement: this share of what is left, each second.</summary>
    private const float KnockPerSecond = 12f;

    /// <summary>How far down a floor has to be before nobody is shoved, or rolls, over the edge on to it, in metres: more than a crate or a dock is high.</summary>
    public const float KnockDropMetres = 2f;

    /// <summary>The most points of his path he can tick off in one step: they are never that close together in practice.</summary>
    private const int MostPointsAStep = 3;

    /// <summary>The furthest other people can push a guard in one step, in metres: well under a door's thickness.</summary>
    private const float MostPushAStep = 0.1f;

    private static readonly PoseClip Idle = Poses.Find("idle");

    /// <summary>
    /// One step of a guard's body: along his path, opening doors, keeping off other people, out of walls and
    /// props, feet on the floor, turning to face where he goes or what he watches, and the right gait.
    /// </summary>
    private void Move(int index, in PlayerSeen player, float wishSpeed, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        Vector2 from = new(body.Position.X, body.Position.Z);
        Vector2 heading = default;
        float target = 0f;

        // On the step he reaches a point of his path he heads straight for the next one. Stopping for that
        // step would drop him to a standstill at every doorway and crate corner, and a runner takes half a
        // second to get back up to speed.
        for (int reached = 0; reached <= MostPointsAStep && wishSpeed > 0f && !guard.Path.Done; reached++)
        {
            Vector3 point = guard.Path.Point(guard.Path.Next);
            Vector2 to = new Vector2(point.X, point.Z) - from;
            float distance = to.Length();
            if (distance < Tuning.ArriveMetres)
            {
                guard.Path.Next++;
                continue;
            }

            if (!WaitsForDoor(guard, from, events))
            {
                heading = to / distance;
                target = MathF.Min(wishSpeed, distance / stepSeconds);
            }

            break;
        }

        guard.Speed = heading == default ? 0f : Approach(guard.Speed, target, Tuning.Acceleration * stepSeconds);
        Vector2 velocity = heading * guard.Speed;

        // A hit shoves him away from the shot over the next few steps.
        Vector2 knock = guard.Knock * MathF.Min(1f, KnockPerSecond * stepSeconds);
        guard.Knock -= knock;

        Vector2 plan = from + velocity * stepSeconds + knock;
        bool shoved = knock != default;
        if (guard.SqueezeLeft > 0f)
        {
            guard.SqueezeLeft -= stepSeconds;
        }
        else
        {
            // Off anyone he is standing in, but only so far in one step. A crowd at a shut door gave the
            // man in front a push of half a metre at once, which put him through the door: the collider
            // then stood him on the far side of it (SAFEHOUSE's barred street door, first review).
            Vector2 push = KeepApart(guard.Figure, plan) - plan;
            float pushed = push.Length();
            shoved |= pushed > 0f;
            plan += pushed > MostPushAStep ? push * (MostPushAStep / pushed) : push;
        }

        _collider.Gather(_level, _state, plan, body.Position.Y, _shape, body.Room, _shape.Radius + 0.3f);
        plan = _collider.PushOut(_level, plan, body.Position.Y, _shape, ref velocity);

        int room = _level.FindRoom(new Vector3(plan.X, body.Position.Y + 0.6f, plan.Y), body.Room);
        if (room < 0)
        {
            // Never leave the level: stay where he was.
            plan = from;
            room = body.Room;
        }

        // Nor is he shoved off an edge: he gets his footing on the brink. He would have sunk to the bottom of a chasm as if
        // on a lift, and taken with him whatever he carried (UNDERWORKS' only keycard).
        // It is the middle of him that must stay over the floor. Left with only his heels on it he belonged to the chasm, and
        // walked off into it with his next step.
        bool overEdge = body.Position.Y - _level.Rooms[room].FloorAt(plan) > KnockDropMetres && body.Position.Y - _level.Rooms[body.Room].FloorAt(from) <= KnockDropMetres;
        if (shoved && (overEdge || body.Position.Y - FloorUnder(plan, body.Position.Y, room) > KnockDropMetres))
        {
            plan = from;
            room = body.Room;
            guard.Knock = default;
        }

        float y = Approach(body.Position.Y, FloorUnder(plan, body.Position.Y, room), Tuning.ClimbSpeed * stepSeconds);
        float wantYaw = guard.Facing ? guard.FaceYaw : heading != default ? MathF.Atan2(-heading.X, -heading.Y) : body.Yaw;
        float yaw = TurnTowards(body.Yaw, wantYaw, Tuning.TurnDegreesPerSecond * MathF.PI / 180f * stepSeconds);
        _figures.Place(guard.Figure, new Vector3(plan.X, y, plan.Y), yaw, room);

        float walked = Vector2.Distance(plan - knock, from) / stepSeconds;
        NoteProgress(guard, body, target, walked, stepSeconds);
        ApplyGait(guard, walked);
    }

    /// <summary>
    /// The floor his feet rest on: the highest floor under his body that is no more than a step above where
    /// he stands. Taking only the floor under his centre would leave him at the foot of a flight of steps for
    /// ever: with his toes against the second step, his centre has not yet crossed onto the first.
    /// </summary>
    private float FloorUnder(Vector2 plan, float feetY, int room)
    {
        float floor = _level.Rooms[room].FloorAt(plan);
        float foot = _shape.Radius * BodyCollider.SupportFraction;

        // By index: walking the list through its interface would allocate every step.
        IReadOnlyList<int> reached = _collider.Rooms;
        for (int i = 0; i < reached.Count; i++)
        {
            int index = reached[i];
            Room near = _level.Rooms[index];
            float there = near.FloorAt(plan);
            bool tallEnough = near.Top - there >= _shape.Height - 1e-3f;
            if (index != room && there > floor && there <= feetY + _shape.StepUp + 1e-3f && tallEnough && near.ContainsPlan(plan, foot))
            {
                floor = there;
            }
        }

        return floor;
    }

    /// <summary>
    /// Looks a few points ahead for a shut door on the path. Near enough, he sets it opening; nearer still,
    /// he stops and waits for it rather than walking into it.
    /// </summary>
    private bool WaitsForDoor(GuardState guard, Vector2 from, List<SimEvent> events)
    {
        float along = 0f;
        Vector2 at = from;
        int last = Math.Min(guard.Path.Count - 1, guard.Path.Next + DoorLookAhead - 1);
        for (int i = guard.Path.Next; i <= last; i++)
        {
            Vector3 point = guard.Path.Point(i);
            Vector2 next = new(point.X, point.Z);
            along += Vector2.Distance(at, next);
            at = next;
            if (along > Tuning.DoorReachMetres)
            {
                break;
            }

            int portal = guard.Path.Portal(i);
            int door = portal >= 0 ? _level.Portals[portal].Door : -1;
            if (door < 0 || _state.DoorOpen[door] >= DoorRules.BlocksBodiesBelow)
            {
                continue;
            }

            // A barred door does not open for him: he stands at it, and his weight on it is what breaks the bar.
            if (!_state.DoorBarred[door] && _doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
            {
                _doors.Use(door, events);
            }

            return along < Tuning.DoorWaitMetres;
        }

        return false;
    }

    /// <summary>
    /// Moves a guard's plan position off anyone standing in it. Two guards each give half; someone who isn't
    /// a walking guard doesn't give at all. A small push to the right of the line between them stops two men
    /// who meet head on from standing nose to nose.
    /// </summary>
    private Vector2 KeepApart(int figure, Vector2 plan)
    {
        const float apart = Figures.BodyRadius * 2f;
        IReadOnlyList<FigureState> states = _figures.States;
        float y = states[figure].Position.Y;
        for (int other = 0; other < states.Count; other++)
        {
            FigureState them = states[other];
            if (other == figure || !them.Solid || MathF.Abs(them.Position.Y - y) > 1f)
            {
                continue;
            }

            Vector2 offset = plan - new Vector2(them.Position.X, them.Position.Z);
            float distanceSquared = offset.LengthSquared();
            if (distanceSquared >= apart * apart)
            {
                continue;
            }

            float distance = MathF.Sqrt(distanceSquared);
            Vector2 away = distance > 1e-4f ? offset / distance : Vector2.UnitX;
            bool theyWalk = GuardOf(other) >= 0 && _guards[GuardOf(other)].Speed > StandsBelow;
            float overlap = apart - distance;
            plan += away * (overlap * (theyWalk ? 0.5f : 1f)) + new Vector2(-away.Y, away.X) * (overlap * 0.35f);
        }

        return plan;
    }

    /// <summary>
    /// Notices when he is getting nowhere. After a while he plans his way again and, for a moment, stops
    /// minding who is in the way, so two guards in a doorway always get past each other in the end.
    /// </summary>
    private void NoteProgress(GuardState guard, FigureState body, float target, float walked, float stepSeconds)
    {
        if (target < 0.3f || walked >= target * 0.25f)
        {
            guard.StuckFor = 0f;
            return;
        }

        guard.StuckFor += stepSeconds;
        if (guard.StuckFor < Tuning.StuckSeconds)
        {
            return;
        }

        guard.StuckFor = 0f;
        guard.SqueezeLeft = Tuning.SqueezeSeconds;
        guard.Replans++;
        if (guard.DestinationRoom >= 0)
        {
            _planner.Plan(body.Position, body.Room, guard.Destination, guard.DestinationRoom, guard.Path);
        }
    }

    /// <summary>
    /// Picks the clip for how he is moving: standing, walking, running or limping. A moving clip is run at
    /// the speed that matches the ground covered, so his feet stay where they are planted.
    /// </summary>
    private void ApplyGait(GuardState guard, float speed)
    {
        if (guard.ReactionLeft > 0f)
        {
            return;
        }

        if (speed < StandsBelow)
        {
            _figures.Play(guard.Figure, guard.Stance ?? Idle, 0.25f, restart: false);
            return;
        }

        Gait gait = guard.Limping ? GuardClips.Limp : speed > RunsAbove ? GuardClips.Run : GuardClips.Walk;
        _figures.Play(guard.Figure, gait.Clip, 0.2f, restart: false);
        _figures.SetClipRate(guard.Figure, speed / gait.StrideMetres * gait.Clip.Length);
    }

    private static float Approach(float value, float target, float step) =>
        value < target ? MathF.Min(target, value + step) : MathF.Max(target, value - step);

    private static float TurnTowards(float yaw, float target, float step)
    {
        float turn = MathF.IEEERemainder(target - yaw, MathF.Tau);
        return yaw + Math.Clamp(turn, -step, step);
    }
}
