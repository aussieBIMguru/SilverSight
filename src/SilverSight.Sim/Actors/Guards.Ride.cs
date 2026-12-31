using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

/// <summary>Where a man is on a machine that carries him about.</summary>
public enum RideSeat
{
    /// <summary>He is on his own feet.</summary>
    None,
    /// <summary>He drives it, and does nothing else.</summary>
    Driver,
    /// <summary>He is on the back, and fires from there.</summary>
    Passenger,
}

// Men on a snowmobile (SledDef; SURFACE, R56). Where the machine goes is GameSim.Sleds.cs, which says each step where each man's seat is;
// here is what he does in it. He never gets off: killed, he falls off it and slides, and lies where he stops. First guesses throughout.
public sealed partial class Guards
{
    /// <summary>How much of his usual aim a man has on the back of one.</summary>
    public const float RidingHitScale = 0.32f;

    /// <summary>How far round from straight ahead he can turn to fire, in degrees: not back past his own shoulder.</summary>
    public const float RideTurnDegrees = 120f;

    /// <summary>How fast a man who has come off slows down along the snow, in metres a second squared.</summary>
    private const float SlidesToStop = 14f;

    /// <summary>Who gets out of a machine's way: how far behind its middle and to the side of its line, in metres; and how hard he goes each step, in metres a second.</summary>
    private const float AsideBehind = 1.5f, AsideWide = 1.3f, AsideShove = 0.12f;

    /// <summary>Puts a hidden man on a machine.</summary>
    internal void BeginRide(int index, RideSeat seat)
    {
        GuardState guard = _guards[index];
        guard.Mind = GuardMind.Post;
        guard.Ride = seat;
        guard.Alert = true;
        guard.RideFall = 0f;
        _figures.States[guard.Figure].Absent = false;
        _figures.Play(guard.Figure, seat == RideSeat.Driver ? RideClips.Drive : RideClips.Pillion, 0f);
        _figures.SetArms(guard.Figure, seat == RideSeat.Passenger && guard.Armed ? GuardClips.AimArms : null);
    }

    /// <summary>
    /// Whether a figure is a man on a machine: his own side fire past him, and never into him. It was only so for the two sharing one, until
    /// the machines came after the player: then they crossed every other man's line, and most of their drivers were shot by a friend.
    /// </summary>
    internal bool FiredPast(int figure)
    {
        int other = GuardOf(figure);
        return other >= 0 && _guards[other].Ride != RideSeat.None;
    }

    /// <summary>Tells a man on a machine where his seat is now.</summary>
    internal void SetRide(int index, Vector3 at, float yaw, int room, Vector3 going)
    {
        GuardState guard = _guards[index];
        (guard.RideAt, guard.RideYaw, guard.RideRoom, guard.RideGoing) = (at, yaw, room, going);
    }

    /// <summary>He has ridden off, and is not coming back.</summary>
    internal void RideAway(int index)
    {
        GuardState guard = _guards[index];
        StopFiring(guard);
        guard.Ride = RideSeat.None;
        guard.Mind = GuardMind.Reserve;
        _figures.States[guard.Figure].Absent = true;
    }

    /// <summary>Anybody on his feet that a machine is about to run into gets out of its way, to the side he is already on.</summary>
    internal void StandAside(Vector3 at, Vector3 going, float within)
    {
        Vector2 way = new(going.X, going.Z);
        if (way.LengthSquared() < 1f)
        {
            return;
        }

        way = Vector2.Normalize(way);
        Vector2 across = new(-way.Y, way.X);
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            FigureState body = _figures.States[guard.Figure];
            Vector2 to = new(body.Position.X - at.X, body.Position.Z - at.Z);
            float ahead = Vector2.Dot(to, way), side = Vector2.Dot(to, across);
            if (guard.Ride == RideSeat.None && body.Solid && ahead > -AsideBehind && ahead < within && MathF.Abs(side) < AsideWide)
            {
                guard.Knock += across * ((side < 0f ? -1f : 1f) * AsideShove);
            }
        }
    }

    /// <summary>One step of a man on a machine.</summary>
    private void StepRide(int index, in PlayerSeen player, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        guard.MindSeconds += stepSeconds;
        guard.SinceReaction += stepSeconds;
        guard.ReactionLeft = MathF.Max(0f, guard.ReactionLeft - stepSeconds);
        guard.BlindLeft = MathF.Max(0f, guard.BlindLeft - stepSeconds);
        guard.UnderFireLeft = MathF.Max(0f, guard.UnderFireLeft - stepSeconds);
        guard.Knock = default;
        if (guard.Ride == RideSeat.Driver)
        {
            _figures.Place(guard.Figure, guard.RideAt, guard.RideYaw, guard.RideRoom);
            if (guard.ReactionLeft <= 0f)
            {
                _figures.Play(guard.Figure, RideClips.Drive, 0.2f, restart: false);
            }

            return;
        }

        // He turns on the seat to face them, as far round as he can, whichever way the machine is going.
        Vector3 to = player.Feet - guard.RideAt;
        float most = RideTurnDegrees * MathF.PI / 180f, wanted = MathF.IEEERemainder(MathF.Atan2(-to.X, -to.Z) - guard.RideYaw, MathF.Tau);
        bool canTurn = MathF.Abs(wanted) <= most;
        float yaw = guard.RideYaw + (guard.HasSpotted && player.Alive ? Math.Clamp(wanted, -most, most) : 0f);
        float turn = MathF.IEEERemainder(yaw - body.Yaw, MathF.Tau), step = Tuning.TurnDegreesPerSecond * MathF.PI / 180f * stepSeconds;
        _figures.Place(guard.Figure, guard.RideAt, body.Yaw + Math.Clamp(turn, -step, step), guard.RideRoom);
        if (guard.ReactionLeft > 0f)
        {
            return;
        }

        _figures.Play(guard.Figure, RideClips.Pillion, 0.2f, restart: false);
        if (Frozen || guard.Blind || InSmoke(index) || !player.Alive)
        {
            StopFiring(guard);
            return;
        }

        Sense(index, player, stepSeconds, _now);
        StepReload(guard, stepSeconds, events);
        if (!guard.HasSpotted)
        {
            // He was sent for them, and knows where they are.
            guard.HasSpotted = true;
            guard.Notice = 1f;
            guard.UnseenSeconds = 0f;
            SetMind(index, GuardMind.Spotted);
            StartFight(index);
        }

        if (!guard.SeesPlayer || !canTurn)
        {
            StopFiring(guard);
            return;
        }

        guard.ReactionDelay -= stepSeconds;
        if (Tuning.Shoots && !CatchesNotShoots && guard.Armed && guard.ReactionDelay <= 0f && guard.ReloadLeft <= 0f)
        {
            // Sat down he neither steps aside nor kneels, whatever he was last going to do.
            guard.Move = FightMove.Stand;
            FireInBursts(index, player, Vector3.Distance(body.Position, player.Feet), stepSeconds, events);
        }
    }

    /// <summary>One step of a man killed on it: off the seat, and along the snow until he stops.</summary>
    private void FallFromRide(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        guard.Knock = default;
        float speed = guard.RideGoing.Length(), slower = MathF.Max(0f, speed - SlidesToStop * stepSeconds);
        guard.RideGoing = speed > 1e-3f ? guard.RideGoing * (slower / speed) : Vector3.Zero;
        guard.RideFall += DeadFallGravity * stepSeconds;
        Vector3 next = body.Position + guard.RideGoing * stepSeconds;
        int room = _level.FindRoom(next + Vector3.UnitY * 0.4f, body.Room);
        Vector3 along = guard.RideGoing * stepSeconds;
        bool blocked = room < 0 || (along.LengthSquared() > 1e-6f
            && _level.RayCast(_state, body.Position + Vector3.UnitY * 0.5f, Vector3.Normalize(along), along.Length() + 0.5f, body.Room, out RayHit hit) && hit.Kind != RayHitKind.Floor);
        if (blocked)
        {
            (next, room, guard.RideGoing) = (body.Position, body.Room, Vector3.Zero);
        }

        float floor = room >= 0 ? _level.Rooms[room].FloorAt(new Vector2(next.X, next.Z)) : next.Y;
        next.Y = MathF.Max(floor, next.Y - guard.RideFall * stepSeconds);
        _figures.Place(guard.Figure, next, body.Yaw, room);
        if (next.Y <= floor + 1e-3f && guard.RideGoing.LengthSquared() < 0.01f)
        {
            guard.Ride = RideSeat.None;
        }
    }
}
