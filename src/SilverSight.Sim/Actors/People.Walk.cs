using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// How civilians and hostages get about: the same rooms, portals and route planner the guards use, and the
// same rules for doors, walls and steps, without a guard's knocks, squeezes and stances.
public sealed partial class People
{
    /// <summary>Seconds between a follower working out the way to the player afresh, and someone leaving doing the same.</summary>
    private const float FollowReplanSeconds = 0.4f;
    private const float LeaveReplanSeconds = 2f;

    /// <summary>How quickly they get up to speed, how near a point counts as reached, how fast they turn and climb.</summary>
    private const float Acceleration = 9f;
    private const float ArriveMetres = 0.25f;
    private const float TurnRadiansPerSecond = 6f;
    private const float ClimbSpeed = 3f;

    /// <summary>How far ahead along the path a shut door is opened, and how near they stop to wait for it. Metres.</summary>
    private const float DoorReachMetres = 2.2f;
    private const float DoorWaitMetres = 1.1f;

    private readonly BodyCollider _collider = new();
    private readonly RoutePlanner _planner;
    private readonly BodyShape _shape;

    /// <summary>Keeps a follower a few paces behind the player: walking, running to catch up, standing when near.</summary>
    private void Follow(Person person, FigureState body, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        float gap = Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(player.Feet.X, player.Feet.Z));
        bool sameFloor = MathF.Abs(body.Position.Y - player.Feet.Y) < 1.5f;

        // At the way out they don't hang back: a player standing just inside it would leave them just
        // outside, a pace short of safe, for ever.
        bool playerIsOut = Array.IndexOf(_exitRooms, player.Room) >= 0;
        if ((gap < FollowGap && sameFloor && !playerIsOut) || !player.Alive || player.Room < 0)
        {
            person.Path.Clear();
            Walk(person, body, 0f, stepSeconds, events);
            return;
        }

        person.ReplanIn -= stepSeconds;
        if (person.ReplanIn <= 0f || person.Path.Done)
        {
            person.ReplanIn = FollowReplanSeconds;
            if (!_planner.Plan(body.Position, body.Room, player.Feet, player.Room, person.Path))
            {
                person.Path.Clear();
            }
        }

        Walk(person, body, gap > CatchUpGap ? RunSpeed : WalkSpeed, stepSeconds, events);
    }

    /// <summary>Runs for the way out: the middle of the first exit room there is a way to.</summary>
    private void Leave(Person person, FigureState body, float stepSeconds, List<SimEvent> events)
    {
        person.ReplanIn -= stepSeconds;
        if (person.ReplanIn <= 0f || person.Path.Done)
        {
            person.ReplanIn = LeaveReplanSeconds;
            person.Path.Clear();
            int nearest = -1;
            float least = float.MaxValue;
            bool wantsNearest = _level.Def.Mission?.NearestSafeRoom == true;
            for (int i = 0; i < _exitRooms.Length; i++)
            {
                Room exit = _level.Rooms[_exitRooms[i]];
                Vector3 middle = new(exit.Centre.X, exit.FloorAt(exit.Centre), exit.Centre.Y);
                if (!_planner.Plan(body.Position, body.Room, middle, _exitRooms[i], person.Path))
                {
                    continue;
                }

                if (!wantsNearest)
                {
                    break;
                }

                // The least walk of them all (MissionDef.NearestSafeRoom): measured, and planned again below.
                float walk = 0f;
                Vector3 from = body.Position;
                for (int point = 0; point < person.Path.Count; point++)
                {
                    walk += Vector3.Distance(from, person.Path.Point(point));
                    from = person.Path.Point(point);
                }

                (nearest, least) = walk < least ? (i, walk) : (nearest, least);
            }

            if (wantsNearest)
            {
                person.Path.Clear();
                if (nearest >= 0)
                {
                    Room exit = _level.Rooms[_exitRooms[nearest]];
                    _planner.Plan(body.Position, body.Room, new Vector3(exit.Centre.X, exit.FloorAt(exit.Centre), exit.Centre.Y), _exitRooms[nearest], person.Path);
                }
            }
        }

        Walk(person, body, RunSpeed, stepSeconds, events);
    }

    /// <summary>One step along a path: opening doors, staying out of walls and props, feet on the floor, the right gait.</summary>
    private void Walk(Person person, FigureState body, float wishSpeed, float stepSeconds, List<SimEvent> events)
    {
        Vector2 from = new(body.Position.X, body.Position.Z);
        Vector2 heading = default;
        float target = 0f;
        for (int reached = 0; reached <= 3 && wishSpeed > 0f && !person.Path.Done; reached++)
        {
            Vector3 point = person.Path.Point(person.Path.Next);
            Vector2 to = new Vector2(point.X, point.Z) - from;
            float distance = to.Length();
            if (distance < ArriveMetres)
            {
                person.Path.Next++;
                continue;
            }

            if (!WaitsForDoor(person, from, events))
            {
                heading = to / distance;
                target = MathF.Min(wishSpeed, distance / stepSeconds);
            }

            break;
        }

        float change = Acceleration * stepSeconds;
        float wanted = heading == default ? 0f : target;
        person.Speed = person.Speed < wanted ? MathF.Min(wanted, person.Speed + change) : MathF.Max(wanted, person.Speed - change);
        Vector2 velocity = heading * person.Speed;
        // People running from a fright do not wait their turn at a doorway: held apart, a roomful of them
        // jammed in the first one for good.
        // Nor does somebody the story is waiting for: held up by a stranger they could stand there for good.
        Vector2 plan = person.Fleeing || person.State == PersonState.Told ? from + velocity * stepSeconds : KeepApart(person, from + velocity * stepSeconds, body.Position.Y);

        _collider.Gather(_level, _state, plan, body.Position.Y, _shape, body.Room, _shape.Radius + 0.3f);
        plan = _collider.PushOut(_level, plan, body.Position.Y, _shape, ref velocity);
        int room = _level.FindRoom(new Vector3(plan.X, body.Position.Y + 0.6f, plan.Y), body.Room);
        if (room < 0)
        {
            // Never leave the level: stay put.
            plan = from;
            room = body.Room;
        }

        float floor = FloorUnder(plan, body.Position.Y, room);
        float climb = ClimbSpeed * stepSeconds;
        float y = body.Position.Y < floor ? MathF.Min(floor, body.Position.Y + climb) : MathF.Max(floor, body.Position.Y - climb);
        float wantYaw = heading != default ? MathF.Atan2(-heading.X, -heading.Y) : body.Yaw;
        float turn = MathF.IEEERemainder(wantYaw - body.Yaw, MathF.Tau);
        float yaw = body.Yaw + Math.Clamp(turn, -TurnRadiansPerSecond * stepSeconds, TurnRadiansPerSecond * stepSeconds);
        _figures.Place(person.Figure, new Vector3(plan.X, y, plan.Y), yaw, room);

        // The clip for the ground covered, run at the rate that keeps the feet where they are planted.
        float walked = Vector2.Distance(plan, from) / stepSeconds;
        if (walked < 0.2f)
        {
            _figures.Play(person.Figure, person.Standing ?? Idle, 0.25f, restart: false);
            return;
        }

        Gait gait = walked > Guards.RunsAbove ? GuardClips.Run : GuardClips.Walk;
        _figures.Play(person.Figure, gait.Clip, 0.2f, restart: false);
        _figures.SetClipRate(person.Figure, walked / gait.StrideMetres * gait.Clip.Length);
    }

    /// <summary>
    /// Moves someone's next position off any other civilian or hostage standing in it, each giving half, so
    /// two who follow the same player don't end up as one.
    /// </summary>
    private Vector2 KeepApart(Person person, Vector2 plan, float y)
    {
        const float apart = Figures.BodyRadius * 2f;
        for (int i = 0; i < _people.Length; i++)
        {
            Person other = _people[i];
            FigureState them = _figures.States[other.Figure];
            // Someone already safe is never in the way of someone who isn't yet.
            if (ReferenceEquals(other, person) || !them.Solid || other.State == PersonState.Safe || MathF.Abs(them.Position.Y - y) > 1f)
            {
                continue;
            }

            Vector2 offset = plan - new Vector2(them.Position.X, them.Position.Z);
            float distanceSquared = offset.LengthSquared();
            if (distanceSquared >= apart * apart)
            {
                continue;
            }

            // Exactly on top of each other: part along a line that depends on who they are, so each goes its own way.
            float distance = MathF.Sqrt(distanceSquared);
            Vector2 away = distance > 1e-4f ? offset / distance : new Vector2(person.Figure > other.Figure ? 1f : -1f, 0f);
            plan += away * ((apart - distance) * 0.5f);
        }

        return plan;
    }

    /// <summary>The highest floor under their body that is no more than a step up: what lets them climb stairs.</summary>
    private float FloorUnder(Vector2 plan, float feetY, int room)
    {
        float floor = _level.Rooms[room].FloorAt(plan);
        float foot = _shape.Radius * BodyCollider.SupportFraction;
        IReadOnlyList<int> reached = _collider.Rooms;
        for (int i = 0; i < reached.Count; i++)
        {
            Room near = _level.Rooms[reached[i]];
            float there = near.FloorAt(plan);
            bool tallEnough = near.Top - there >= _shape.Height - 1e-3f;
            if (reached[i] != room && there > floor && there <= feetY + _shape.StepUp + 1e-3f && tallEnough && near.ContainsPlan(plan, foot))
            {
                floor = there;
            }
        }

        return floor;
    }

    /// <summary>Opens a shut door a little way ahead on the path, and waits for it rather than walking into it.</summary>
    private bool WaitsForDoor(Person person, Vector2 from, List<SimEvent> events)
    {
        float along = 0f;
        Vector2 at = from;
        int last = Math.Min(person.Path.Count - 1, person.Path.Next + 2);
        for (int i = person.Path.Next; i <= last; i++)
        {
            Vector3 point = person.Path.Point(i);
            Vector2 next = new(point.X, point.Z);
            along += Vector2.Distance(at, next);
            at = next;
            if (along > DoorReachMetres)
            {
                break;
            }

            int portal = person.Path.Portal(i);
            int door = portal >= 0 ? _level.Portals[portal].Door : -1;
            if (door < 0 || _state.DoorOpen[door] >= DoorRules.BlocksBodiesBelow)
            {
                continue;
            }

            // A locked door stays shut to them: they wait at it for the player to open it.
            if (!_state.DoorLocked[door] && !_state.DoorBarred[door] && _doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
            {
                _doors.Use(door, events);
            }

            return along < DoorWaitMetres;
        }

        return false;
    }
}
