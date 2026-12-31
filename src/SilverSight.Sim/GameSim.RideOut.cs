using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Riding out on a snowmobile (RideOutDef; ESCAPE), from the player's own eyes. It is a scene from the moment they are on: the machine
// goes along its way and they go with it. And where the level's snowmobiles are, for whoever draws and sounds them.
public sealed partial class GameSim
{
    /// <summary>How far under standing on the ground somebody sat on the machine is, in metres. A first guess.</summary>
    private const float SatLowerMetres = 0.42f;

    /// <summary>How far behind the machine's middle they sit, in metres. A first guess.</summary>
    private const float SatBackMetres = 0.35f;

    /// <summary>How far ahead along the way the nose is pointed at, in metres, and how fast the view follows it, in radians a second. First guesses.</summary>
    private const float LooksAheadMetres = 5f, RideTurnRadians = 2.2f;

    /// <summary>Where the view tilts as they go, in radians. A first guess.</summary>
    private const float RidePitch = -0.06f;

    /// <summary>How fast somebody who was crouched straightens up to sit on it, in metres a second. A first guess.</summary>
    private const float StraightensSpeed = 1.5f;

    /// <summary>How near its middle somebody must be to be knocked down by it, in metres, and how fast it must be going, in metres a second. First guesses.</summary>
    private const float RunsDownMetres = 1.3f, RunsDownSpeed = 1.5f;

    /// <summary>How many short pieces each stretch of the way is measured in.</summary>
    private const int RidePieces = 24;

    private int[]? _sleds;
    private Vector3[] _wayLine = [];
    private float[] _wayMetres = [];
    private Vector3 _rideFrom;
    private float _rideAlong, _rideSpeed, _rideYaw;
    private int _rideSaid;

    /// <summary>What Use would do at the machine; empty when nowhere near it.</summary>
    public UsePrompt RidePrompt { get; private set; } = UsePrompt.None;

    /// <summary>True from the step the player gets on.</summary>
    public bool Riding { get; private set; }

    /// <summary>Seconds since then.</summary>
    public float RidingSeconds { get; private set; }

    /// <summary>How fast the machine is going, in metres a second.</summary>
    public float RideSpeed => _rideSpeed;

    /// <summary>True once the ride has played out: the mission's <see cref="ObjectiveKind.Board"/> is then done.</summary>
    public bool RideOver { get; private set; }

    /// <summary>The machine's lamp: how far it reaches in metres, half its width in degrees, how far down it points, and how far ahead of the seat it is. First guesses.</summary>
    private const float LampMetres = 42f, LampDegrees = 24f, LampDown = 0.07f, LampAhead = 1.4f;

    private static readonly Vector3 LampColour = new(1.5f, 1.42f, 1.15f);

    /// <summary>How high somebody's eyes are on the machine, in metres: its lamp is measured from them. A first guess.</summary>
    private const float SatEyeMetres = 1.25f;

    private LightBeam RideLamp(Vector3 eye)
    {
        Vector3 ahead = new(-MathF.Sin(_rideYaw), 0f, -MathF.Cos(_rideYaw));
        return new LightBeam(eye + ahead * LampAhead - Vector3.UnitY * 0.45f, Vector3.Normalize(ahead - Vector3.UnitY * LampDown), LampColour, LampMetres, MathF.Cos(LampDegrees * MathF.PI / 180f));
    }

    /// <summary>The rooms that lamp's light is drawn in: the one it is in, and those open to it and to them.</summary>
    private void LightTheWay(int from)
    {
        TorchRooms.Clear();
        TorchRooms.Add(from);
        for (int i = 0; i < TorchRooms.Count && i < 6; i++)
        {
            foreach (int portal in Level.Rooms[TorchRooms[i]].Portals)
            {
                int other = Level.Portals[portal].Other(TorchRooms[i]);
                if (TorchRooms.Count < MostTorchRooms && !TorchRooms.Contains(other))
                {
                    TorchRooms.Add(other);
                }
            }
        }
    }

    /// <summary>One step of getting on, and of the ride. Returns true if it took the press of Use.</summary>
    private bool StepRideOut(bool usePressed, float stepSeconds)
    {
        RidePrompt = UsePrompt.None;
        if (Level.Def.Mission?.RideOut is not RideOutDef def)
        {
            return false;
        }

        if (RideOver)
        {
            // Stopped where it is, so that the view between one step and the next is still too.
            Player.Fly(Level, Vector3.Zero, belowFloor: SatLowerMetres * 2f);
            return false;
        }

        if (Riding)
        {
            RideOn(def, stepSeconds);
            return false;
        }

        if (PlayerDead || PropNamed(def.Hull) is not (>= 0 and int hull) || State.PropGone[hull])
        {
            return false;
        }

        PropDef box = Level.Props[hull].Def;
        Vector3 middle = (box.Min + box.Max) / 2f;
        Vector2 to = new(middle.X - Player.Position.X, middle.Z - Player.Position.Z), facing = new(-MathF.Sin(Player.Yaw), -MathF.Cos(Player.Yaw));
        if (to.Length() > def.ReachMetres || MathF.Abs(middle.Y - Player.Position.Y) > 1.5f || Vector2.Dot(to, facing) < 0.3f * to.Length())
        {
            return false;
        }

        if (!Mission.OnlyBoardingLeft)
        {
            // What is missing is said in the mission's own words, as at any way out.
            RidePrompt = new UsePrompt("NOT YET", 0f, false);
            if (usePressed && Mission.NotYet() is string left)
            {
                Messages.Add(left);
            }

            return usePressed;
        }

        RidePrompt = new UsePrompt(def.Prompt, 0f, true);
        if (!usePressed)
        {
            return false;
        }

        Riding = Boarded = true;
        _rideFrom = Player.Position;
        _rideYaw = SledYaw(hull);
        MeasureWay(def.Way);
        OpenTheWay();
        Devices.LeaveScreen();
        Weapons.StartHolstered();
        RidePrompt = UsePrompt.None;
        Events.Add(new SimEvent(SimEventKind.RideBegan, hull, middle));
        return true;
    }

    /// <summary>Whether the way passes within a metre and a half of a point in plan.</summary>
    private bool OnTheWay(Vector2 at)
    {
        foreach (Vector3 point in _wayLine)
        {
            if (Vector2.DistanceSquared(new Vector2(point.X, point.Z), at) < 1.5f * 1.5f)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>A door on the way that the mission has opened, and somebody has shut again since, goes up once more.</summary>
    private void OpenTheWay()
    {
        UnlockDef[] unlocks = Level.Def.Mission?.Unlocks ?? [];
        for (int i = 0; i < unlocks.Length; i++)
        {
            int door = unlocks[i].Opens && _unlocked?[i] == true ? Devices.DoorNear(Level, unlocks[i].Door, unlocks[i].Y) : -1;
            if (door >= 0 && OnTheWay(unlocks[i].Door) && Doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
            {
                Doors.Use(door, Events);
            }
        }
    }

    /// <summary>Whoever stands in the machine's way is knocked down by it. It is on nobody's record, like the rest of the scene.</summary>
    private void RunDown(Vector3 at)
    {
        if (_rideSpeed < RunsDownSpeed)
        {
            return;
        }

        foreach (GuardState guard in Guards.All)
        {
            FigureState body = Figures.States[guard.Figure];
            if (!body.IsDown && !body.Absent && Vector3.DistanceSquared(body.Position, at) < RunsDownMetres * RunsDownMetres)
            {
                KillFigure(guard.Figure);
            }
        }
    }

    private float SledYaw(int prop)
    {
        foreach (SnowmobileDef machine in Level.Def.Snowmobiles)
        {
            if (machine.Hull == Level.Props[prop].Def.Id)
            {
                return machine.YawDegrees * MathF.PI / 180f;
            }
        }

        return 0f;
    }

    /// <summary>The way as a smooth line, and how far along it each point of that is.</summary>
    private void MeasureWay(Vector3[] way)
    {
        List<Vector3> line = [way[0]];
        for (int i = 0; i + 1 < way.Length; i++)
        {
            Vector3 before = i > 0 ? way[i - 1] : way[0] * 2f - way[1], after = i + 2 < way.Length ? way[i + 2] : way[i + 1] * 2f - way[i];
            for (int k = 1; k <= RidePieces; k++)
            {
                float t = k / (float)RidePieces, t2 = t * t, t3 = t2 * t;
                line.Add(0.5f * (2f * way[i] + (way[i + 1] - before) * t + (2f * before - 5f * way[i] + 4f * way[i + 1] - after) * t2 + (3f * way[i] - before - 3f * way[i + 1] + after) * t3));
            }
        }

        _wayLine = [.. line];
        _wayMetres = new float[_wayLine.Length];
        for (int i = 1; i < _wayLine.Length; i++)
        {
            _wayMetres[i] = _wayMetres[i - 1] + Vector3.Distance(_wayLine[i - 1], _wayLine[i]);
        }
    }

    private Vector3 AlongWay(float metres)
    {
        int next = 1;
        while (next < _wayMetres.Length - 1 && _wayMetres[next] < metres)
        {
            next++;
        }

        float length = _wayMetres[next] - _wayMetres[next - 1];
        return Vector3.Lerp(_wayLine[next - 1], _wayLine[next], length > 1e-4f ? Math.Clamp((metres - _wayMetres[next - 1]) / length, 0f, 1f) : 0f);
    }

    /// <summary>Puts a machine where it has got to along the way, nose to where it is going. Returns the ground under its middle.</summary>
    private Vector3 MoveSled(int hull)
    {
        Vector3 at = AlongWay(_rideAlong), ahead = AlongWay(_rideAlong + LooksAheadMetres) - at;
        _rideYaw = MathF.Atan2(-ahead.X, -ahead.Z);
        PropDef box = Level.Props[hull].Def;
        State.PropShift[hull] = at - new Vector3((box.Min.X + box.Max.X) / 2f, box.Min.Y, (box.Min.Z + box.Max.Z) / 2f);
        return at;
    }

    private void RideOn(RideOutDef def, float stepSeconds)
    {
        RidingSeconds += stepSeconds;
        float moving = RidingSeconds - def.MountSeconds - def.StartSeconds, most = _wayMetres[^1] - LooksAheadMetres;
        if (moving > 0f)
        {
            _rideSpeed = MathF.Min(def.Speed, _rideSpeed + def.Quickens * stepSeconds);
            _rideAlong = MathF.Min(most, _rideAlong + _rideSpeed * stepSeconds);
        }

        Vector3 at = MoveSled(PropNamed(def.Hull));
        Vector3 seat = at + new Vector3(MathF.Sin(_rideYaw), 0f, MathF.Cos(_rideYaw)) * SatBackMetres - Vector3.UnitY * SatLowerMetres;
        float on = Smooth(Math.Clamp(RidingSeconds / def.MountSeconds, 0f, 1f));
        Player.Fly(Level, Vector3.Lerp(_rideFrom, seat, on) - Player.Position, belowFloor: SatLowerMetres * 2f, straighten: StraightensSpeed * stepSeconds);
        RunDown(at);
        Player.TurnTowards(_rideYaw, RidePitch, RideTurnRadians * stepSeconds);
        LightTheWay(Player.Room);

        while (_rideSaid < def.Lines.Length && RidingSeconds >= def.Lines[_rideSaid].At)
        {
            SayNow(def.Lines[_rideSaid++].Text);
        }

        RideOver = RidingSeconds >= def.EndSeconds;
        if (RideOver && !Mission.OnlyBoardingLeft)
        {
            Mission.EndFailed(Mission.FailedBecause ?? "SOMETHING WAS LEFT UNDONE");
        }
    }

    /// <summary>Where one of the level's snowmobiles stands, on the ground under its middle, which way its nose points, in radians, and whether it is a wreck.</summary>
    public void SnowmobileAt(int machine, out Vector3 foot, out float yaw, out bool wrecked)
    {
        _sleds ??= [.. Level.Def.Snowmobiles.Select(one => PropNamed(one.Hull))];
        (foot, yaw, wrecked) = (default, Level.Def.Snowmobiles[machine].YawDegrees * MathF.PI / 180f, false);
        int prop = _sleds[machine];
        if (prop < 0)
        {
            return;
        }

        PropDef box = Level.Props[prop].Def;
        foot = new Vector3((box.Min.X + box.Max.X) / 2f, box.Min.Y, (box.Min.Z + box.Max.Z) / 2f) + State.PropShift[prop];
        wrecked = State.PropGone[prop];
        yaw = prop == SceneSledHull || (Riding && box.Id == Level.Def.Mission?.RideOut?.Hull) ? _rideYaw : yaw;
    }
}
