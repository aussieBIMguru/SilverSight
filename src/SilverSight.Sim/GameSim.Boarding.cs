using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The plane (BoardingDef; AIRPORT). It heads south with its ramp to the north, first at a walk; the player has to be at the
// foot of the ramp before it is gone. After that it is a scene: up the ramp, turned to look back, the ground falling away and
// the ramp coming up. Everything drawn moves by one offset, and the player with it.
public sealed partial class GameSim
{
    /// <summary>How fast the view is turned aboard, in degrees a second, and where it tilts, in degrees.</summary>
    public const float BoardTurnDegreesPerSecond = 130f, BoardPitch = -7f;

    /// <summary>How far past level the ramp swings to shut the hold, in degrees.</summary>
    public const float RampShutDegrees = 62f;

    /// <summary>How squarely the player must look at the plane for it to start, as a cosine, and the seconds outside after which it goes anyway. First guesses.</summary>
    public const float SeenCosine = 0.8f, UnseenSeconds = 8f;

    private float _planeUnseen;
    private int[]? _planeProps, _rampProps;
    private int[] _planeRooms = [];
    private float _planeAt, _planeSpeed, _planeUp, _planeRise, _planeClock = -1f;
    private double _missedAt = double.PositiveInfinity;
    private Vector3 _boardedFrom;
    private bool _planeLifted, _planeShut, _undoneSaid;
    private float _rampDegrees;

    /// <summary>True once the plane has started to move.</summary>
    public bool PlaneRolling => _planeClock >= 0f;

    /// <summary>True from the step the player reaches the ramp.</summary>
    public bool Boarded { get; private set; }

    /// <summary>Seconds since the player got aboard; 0 before.</summary>
    public float BoardedSeconds { get; private set; }

    /// <summary>True once the scene aboard has played out: the mission's <see cref="ObjectiveKind.Board"/> is then done.</summary>
    public bool BoardingOver { get; private set; }

    /// <summary>True once the plane has gone without the player.</summary>
    public bool PlaneMissed { get; private set; }

    /// <summary>How far the plane is from where the level put it.</summary>
    public Vector3 PlaneOffset => new(0f, _planeUp, _planeAt);

    /// <summary>How fast the plane is going over the ground, in metres a second.</summary>
    public float PlaneSpeed => _planeSpeed;

    /// <summary>Where the foot of the ramp is now.</summary>
    public Vector3 RampFootNow => (Level.Def.Mission?.Boarding?.Foot ?? default) + PlaneOffset;

    /// <summary>How long until the plane is gone, while it is rolling and nobody is aboard.</summary>
    private Countdown? BoardingShown
    {
        get
        {
            if (Level.Def.Mission?.Boarding is not BoardingDef def || !PlaneRolling || Boarded || PlaneMissed)
            {
                return null;
            }

            return new Countdown(def.Label, MathF.Max(0f, Of(def.GoneSeconds) - _planeClock));
        }
    }

    private float Of(float[] byClearance) => byClearance.Length == 0 ? 0f : byClearance[Math.Min(Mission.Rank, byClearance.Length - 1)];

    /// <summary>One step of the plane. Called after the player has moved.</summary>
    private void StepBoarding(float stepSeconds)
    {
        if (Level.Def.Mission?.Boarding is not BoardingDef def)
        {
            return;
        }

        if (_planeProps is null)
        {
            _planeProps = PropsNamed(def.Plane);
            _rampProps = PropsNamed(def.Ramp);
            _planeRooms = [.. def.Rooms.Select(Level.RoomIndex).Where(room => room >= 0)];
            _rampDegrees = -def.RampDegrees;
            DrawPlane(def);
        }

        if (_planeClock < 0f)
        {
            if (PlayerDead || Array.IndexOf(_planeRooms, Player.Room) < 0 || (Hunt?.Runner is not null && !RunnerLoose))
            {
                return;
            }

            // Somebody quick enough to be through the door before he slammed it has left something behind: no ending is played over that.
            if (RunnerLeavesUndone)
            {
                if (!_undoneSaid)
                {
                    _undoneSaid = true;
                    Messages.Add(def.NotYet);
                }

                return;
            }

            // It waits to be looked at: a clock that starts behind the player's back is spent looking for what it is about.
            _planeUnseen += stepSeconds;
            if (_planeUnseen < UnseenSeconds && !PlaneInView(def))
            {
                return;
            }

            _planeClock = 0f;
            _planeSpeed = Of(def.Speed);
            Events.Add(new SimEvent(SimEventKind.PlaneMoved, -1, RampFootNow, Detail: 0));
        }

        if (BoardingOver)
        {
            return;
        }

        _planeClock += stepSeconds;
        _planeSpeed = Boarded || PlaneMissed ? MathF.Min(def.TakeOffSpeed, _planeSpeed + def.TakeOffQuickens * stepSeconds) : _planeSpeed;
        _planeAt += _planeSpeed * stepSeconds;
        if (Boarded)
        {
            FlyAway(def, stepSeconds);
        }
        else if (!PlaneMissed && !PlayerDead)
        {
            Vector3 foot = RampFootNow;
            bool atRamp = MathF.Abs(Player.Position.X - foot.X) <= def.ReachAcross && Player.Position.Z >= foot.Z - def.ReachAlong
                && Player.Position.Z <= def.Hinge.Z + _planeAt - 1f && MathF.Abs(Player.Position.Y - foot.Y) < 1.5f;
            if (atRamp)
            {
                Boarded = true;
                _boardedFrom = Player.Position - PlaneOffset;
                Devices.LeaveScreen();
                Weapons.StartHolstered();
                Events.Add(new SimEvent(SimEventKind.PlaneMoved, -1, foot, Detail: 1));
            }
            else if (_planeClock >= Of(def.GoneSeconds))
            {
                PlaneMissed = true;
                _missedAt = Seconds + 4.0;
                foreach (ObjectiveDef objective in Level.Def.Mission.Objectives)
                {
                    if (objective.Kind == ObjectiveKind.Board)
                    {
                        Mission.FailByClock(this, objective.Id, def.MissedWhy);
                    }
                }
            }
        }

        DrawPlane(def);
        if (Seconds >= _missedAt)
        {
            Mission.EndFailed(def.MissedWhy);
        }
    }

    /// <summary>Whether the player is looking at the back of the plane, with nothing between.</summary>
    private bool PlaneInView(BoardingDef def)
    {
        Vector3 to = def.Hinge - Player.Eye;
        Vector2 way = new(to.X, to.Z), facing = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        return Vector2.Dot(way, facing) >= SeenCosine * way.Length() && Level.HasLineOfSight(State, Player.Eye, RampFootNow + Vector3.UnitY * 1.5f, Player.Room);
    }

    private void FlyAway(BoardingDef def, float stepSeconds)
    {
        BoardedSeconds += stepSeconds;
        if (BoardedSeconds >= def.LiftSeconds)
        {
            if (!_planeLifted)
            {
                _planeLifted = true;
                Events.Add(new SimEvent(SimEventKind.PlaneMoved, -1, RampFootNow, Detail: 2));
            }

            _planeRise = MathF.Min(def.ClimbSpeed, _planeRise + def.ClimbSpeed / 2.5f * stepSeconds);
            _planeUp += _planeRise * stepSeconds;
        }

        float shutting = Math.Clamp((BoardedSeconds - def.RampSeconds) / (def.ShutSeconds - def.RampSeconds), 0f, 1f);
        _rampDegrees = -def.RampDegrees + (def.RampDegrees + RampShutDegrees) * Smooth(shutting);
        if (shutting >= 1f && !_planeShut)
        {
            _planeShut = true;
            Events.Add(new SimEvent(SimEventKind.PlaneMoved, -1, RampFootNow, Detail: 3));
        }

        // Up the ramp and in, then stood there: all of it in the plane's own terms, and carried along with it.
        Vector3 top = def.Hinge, stand = def.Hinge + Vector3.UnitZ * def.StandsInMetres;
        float share = Math.Clamp(BoardedSeconds / def.ClimbSeconds, 0f, 1f), split = 0.55f;
        Vector3 want = share < split ? Vector3.Lerp(_boardedFrom, top, share / split) : Vector3.Lerp(top, stand, Smooth((share - split) / (1f - split)));
        Player.Fly(Level, want + PlaneOffset - Player.Position);
        if (share >= split)
        {
            Player.TurnTowards(0f, BoardPitch * MathF.PI / 180f, BoardTurnDegreesPerSecond * MathF.PI / 180f * stepSeconds);
        }

        BoardingOver = BoardedSeconds >= def.EndSeconds;
        if (BoardingOver && !Mission.OnlyBoardingLeft)
        {
            // In the air with something left undone on the ground, or a rule broken: there is no going back for it.
            Mission.EndFailed(Mission.FailedBecause ?? "SOMETHING WAS LEFT UNDONE");
        }
    }

    private static float Smooth(float share) => share * share * (3f - 2f * share);

    /// <summary>
    /// Where everything the plane is made of is drawn. The ramp's pieces lie flat in the level, running north from the hinge, and
    /// are swung about it: each turns about its own middle, so it is also shifted to where the swing takes that middle.
    /// </summary>
    private void DrawPlane(BoardingDef def)
    {
        Vector3 down = Vector3.UnitY * -def.BuiltAbove;
        foreach (int prop in _planeProps!)
        {
            State.PropShift[prop] = PlaneOffset + down;
        }

        float angle = _rampDegrees * MathF.PI / 180f;
        (float sin, float cos) = MathF.SinCos(angle);
        foreach (int prop in _rampProps!)
        {
            PropDef box = Level.Props[prop].Def;
            Vector3 middle = (box.Min + box.Max) / 2f, arm = middle + down - def.Hinge;
            Vector3 swung = new(arm.X, arm.Y * cos - arm.Z * sin, arm.Y * sin + arm.Z * cos);
            State.PropTilt[prop] = angle;
            State.PropShift[prop] = def.Hinge + swung - middle + PlaneOffset;
            State.PropHingeY[prop] = middle.Y + State.PropShift[prop].Y;
        }
    }
}
