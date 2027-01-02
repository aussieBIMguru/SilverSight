using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// How Haoran's twins get about (TwinsDef; HOTEL, R70): through the air for heights, over the floor by handsprings, and the turning and
// carrying the rest of what they do is made of. When each does which is in Guards.Twins.cs.
public sealed partial class Guards
{
    /// <summary>
    /// A run of handsprings (Gavin, 2 Jan 2027: "when they jump long distances, have them flip a few times instead"): the ground each covers
    /// in metres, how long it takes in seconds, how high it lifts her, and the least ground worth doing it for. First guesses.
    /// </summary>
    public const float HandspringMetres = 2.1f, HandspringSeconds = 0.46f, HandspringLift = 0.22f, LeastTumbleMetres = 3f;

    /// <summary>How near the player the line of a tumble may pass, in metres.</summary>
    private const float TumbleClearOfPlayer = 1.6f;

    /// <summary>Sends her through the air to a place.</summary>
    /// <param name="twin">Which.</param>
    /// <param name="to">Where.</param>
    /// <param name="flips">True to go over on the way, false for a plain jump.</param>
    /// <param name="lift">How far over the straight line she goes, in metres.</param>
    /// <param name="seconds">How long it takes.</param>
    /// <param name="lands">What she does when she is down.</param>
    /// <param name="hard">Whether the whole room hears it.</param>
    /// <param name="events">Where to report it.</param>
    internal void LeapTwin(TwinState twin, Vector3 to, bool flips, float lift, float seconds, PoseClip lands, bool hard, List<SimEvent> events)
    {
        GuardState guard = _guards[twin.Guard];
        FigureState body = BodyOf(twin.Guard);
        Halt(twin.Guard);
        PutTwinSword(twin, false);
        _figures.SetArms(guard.Figure, null);
        (twin.From, twin.To, twin.FlightSeconds, twin.Apex) = (body.Position, to, MathF.Max(0.1f, seconds), lift);
        (twin.Lands, twin.LandsHard) = (lands, hard);
        SetTwin(twin, TwinAct.Flying, twin.FlightSeconds);
        _figures.Play(guard.Figure, flips ? TwinClips.Somersault : TwinClips.Dropping, 0.06f);
        _figures.SetClipRate(guard.Figure, flips ? TwinClips.Somersault.Length / twin.FlightSeconds : 1f);
        events.Add(new SimEvent(SimEventKind.TwinLeapt, guard.Figure, body.Position, hard ? 1f : 0f));
    }

    private void FlyTwin(TwinState twin, GuardState guard, FigureState body, List<SimEvent> events)
    {
        float share = 1f - Math.Clamp(twin.Left / twin.FlightSeconds, 0f, 1f);
        Vector3 at = Vector3.Lerp(twin.From, twin.To, share) + Vector3.UnitY * (twin.Apex * 4f * share * (1f - share));
        Vector2 way = new(twin.To.X - twin.From.X, twin.To.Z - twin.From.Z);
        float yaw = way.LengthSquared() > 0.01f ? MathF.Atan2(-way.X, -way.Y) : body.Yaw;
        int room = _level.FindRoom(at + Vector3.UnitY * 0.3f, body.Room);
        _figures.Place(guard.Figure, at, TurnTowards(body.Yaw, yaw, 0.3f), room >= 0 ? room : body.Room);
        if (twin.Left <= 0f)
        {
            LandTwin(twin, guard, at, events);
        }
    }

    /// <summary>
    /// Sends her over the floor by handsprings, one after another with her back to where she is going. Returns false, and does nothing, if it
    /// is too near to be worth it or there is anything in the way.
    /// </summary>
    /// <param name="twin">Which.</param>
    /// <param name="to">Where, on the floor she is on.</param>
    /// <param name="lands">What she does at the end of it.</param>
    internal bool TumbleTwin(TwinState twin, Vector3 to, PoseClip lands)
    {
        FigureState body = BodyOf(twin.Guard);
        float metres = Vector3.Distance(body.Position, to);
        if (metres < LeastTumbleMetres || MathF.Abs(body.Position.Y - to.Y) > 0.1f || !LaneClear(body.Position, to, body.Room) || PassesPlayer(body.Position, to))
        {
            return false;
        }

        Halt(twin.Guard);
        PutTwinSword(twin, false);
        _figures.SetArms(_guards[twin.Guard].Figure, null);
        (twin.From, twin.To, twin.Lands, twin.LandsHard) = (body.Position, to, lands, false);
        (twin.Flips, twin.FlipsBegun) = (Math.Max(2, (int)MathF.Round(metres / HandspringMetres)), 0);
        SetTwin(twin, TwinAct.Tumbling, twin.Flips * HandspringSeconds);
        return true;
    }

    /// <summary>Sends her across the floor out of a fight, by handsprings if she is Yin and there is room, and running if not.</summary>
    internal void CrossTwin(TwinState twin, Vector3 to)
    {
        if (!twin.IsYang && TumbleTwin(twin, to, TwinClips.LightLanding))
        {
            return;
        }

        PutTwinSword(twin, false);
        SetTwin(twin, GoTo(twin.Guard, to, twin.IsYang ? _twinsDef!.YangSpeed : _twinsDef!.YinSpeed) ? TwinAct.Crossing : TwinAct.Watching, 0f);
    }

    private bool PassesPlayer(Vector3 from, Vector3 to)
    {
        Vector2 a = new(from.X, from.Z), way = new Vector2(to.X, to.Z) - a, player = new Vector2(_twinPlayer.X, _twinPlayer.Z) - a;
        float along = Math.Clamp(Vector2.Dot(player, way) / MathF.Max(0.01f, way.LengthSquared()), 0f, 1f);
        return Vector2.Distance(player, way * along) < TumbleClearOfPlayer;
    }

    /// <summary>One step of a run of handsprings.</summary>
    private void TumbleOn(TwinState twin, GuardState guard, FigureState body, List<SimEvent> events)
    {
        float gone = MathF.Max(0f, twin.Flips * HandspringSeconds - twin.Left), flips = gone / HandspringSeconds;
        if (twin.FlipsBegun < twin.Flips && flips >= twin.FlipsBegun)
        {
            twin.FlipsBegun++;
            _figures.Play(guard.Figure, TwinClips.Backflip, 0.05f);
            _figures.SetClipRate(guard.Figure, TwinClips.Backflip.Length / HandspringSeconds);
            events.Add(new SimEvent(SimEventKind.TwinLeapt, guard.Figure, body.Position));
        }

        float share = Math.Clamp(flips / twin.Flips, 0f, 1f), over = flips - MathF.Floor(flips);
        Vector3 at = Vector3.Lerp(twin.From, twin.To, share) + Vector3.UnitY * (share < 1f ? HandspringLift * 4f * over * (1f - over) : 0f);
        int room = _level.FindRoom(at + Vector3.UnitY * 0.3f, body.Room);

        // Her back to where she is going: the opposite of how she faces in FlyTwin.
        float yaw = MathF.Atan2(twin.To.X - twin.From.X, twin.To.Z - twin.From.Z);
        _figures.Place(guard.Figure, at, TurnTowards(body.Yaw, yaw, 0.3f), room >= 0 ? room : body.Room);
        if (twin.Left <= 0f)
        {
            LandTwin(twin, guard, twin.To, events);
        }
    }

    private void LandTwin(TwinState twin, GuardState guard, Vector3 at, List<SimEvent> events)
    {
        PoseClip lands = twin.Lands ?? TwinClips.LightLanding;
        _figures.Play(guard.Figure, lands, 0.06f);
        SetTwin(twin, TwinAct.Landing, lands.Length);
        events.Add(new SimEvent(SimEventKind.TwinLanded, guard.Figure, at, twin.LandsHard ? 1f : 0f));
    }

    /// <summary>Turns her on the spot, whatever she is playing.</summary>
    private void TurnTwin(TwinState twin, Vector3 towards, float stepSeconds)
    {
        FigureState body = BodyOf(twin.Guard);
        Vector2 to = new(towards.X - body.Position.X, towards.Z - body.Position.Z);
        if (to.LengthSquared() > 0.04f)
        {
            float yaw = TurnTowards(body.Yaw, MathF.Atan2(-to.X, -to.Y), TwinTurnDegrees * MathF.PI / 180f * stepSeconds);
            _figures.Place(_guards[twin.Guard].Figure, body.Position, yaw, body.Room);
        }
    }

    /// <summary>Carries her over the floor the way she is going, off walls and furniture. Returns what share of it she got.</summary>
    private float CarryTwin(TwinState twin, float stepSeconds)
    {
        float metres = MathF.Min(twin.CarryLeft, twin.CarrySpeed * stepSeconds);
        if (metres <= 1e-5f)
        {
            return 1f;
        }

        FigureState body = BodyOf(twin.Guard);
        Vector2 from = new(body.Position.X, body.Position.Z), plan = from + twin.Way * metres, velocity = twin.Way * twin.CarrySpeed;
        twin.CarryLeft -= metres;
        float floorY = _level.Rooms[body.Room].FloorAt(from);
        _collider.Gather(_level, _state, plan, floorY, _shape, body.Room, _shape.Radius + 0.3f);
        plan = _collider.PushOut(_level, plan, floorY, _shape, ref velocity);
        int room = _level.FindRoom(new Vector3(plan.X, floorY + 0.6f, plan.Y), body.Room);
        if (room < 0 || MathF.Abs(_level.Rooms[room].FloorAt(plan) - floorY) > _shape.StepUp)
        {
            return 0f;
        }

        _figures.Place(_guards[twin.Guard].Figure, new Vector3(plan.X, _level.Rooms[room].FloorAt(plan), plan.Y), body.Yaw, room);
        return Vector2.Dot(plan - from, twin.Way) / metres;
    }

    /// <summary>Puts her so far over the floor she is above.</summary>
    private void LiftTwin(TwinState twin, FigureState body, float over)
    {
        float floor = _level.Rooms[body.Room].FloorAt(new Vector2(body.Position.X, body.Position.Z));
        _figures.Place(_guards[twin.Guard].Figure, body.Position with { Y = floor + over }, body.Yaw, body.Room);
    }
}
