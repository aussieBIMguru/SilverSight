using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// How guards live beside trains (SUBWAY, R46; TrainDef). They know the timetable: one on the line when a
// train is due steps aside into the nearest refuge, whatever he was doing, and one who is safe does not
// step out in front of it. LAIR's works car kills some of its own garrison; these men work here.
public sealed partial class Guards
{
    /// <summary>How far clear of a train's side he wants to be, in metres, beyond his own body.</summary>
    public const float TrainClearance = 0.15f;

    /// <summary>How long after a train has gone by he is content to step out again, in seconds, as its tail draws away.</summary>
    private const float TrainAfterSeconds = 0.4f;

    /// <summary>How many points ahead on his path he looks for a line to cross, and how far, in metres.</summary>
    private const int LineLookAhead = 2;

    /// <inheritdoc cref="LineLookAhead"/>
    private const float LineLookMetres = 1.6f;

    /// <summary>The headlamps of the trains on their lines now; the sim's own list.</summary>
    internal List<TrainHeadlamp>? Headlamps { get; set; }

    /// <summary>What the trains' headlamps throw on a point, each only if nothing stands between.</summary>
    private Vector3 HeadlampLightOn(Vector3 point, int room)
    {
        Vector3 total = Vector3.Zero;
        for (int i = 0; i < (Headlamps?.Count ?? 0); i++)
        {
            TrainHeadlamp lamp = Headlamps![i];
            float strength = room >= 0 && lamp.Rooms[room] ? MovingLights.Strength(lamp.Beam, point) : 0f;
            Vector3 from = lamp.Beam.Position with { X = Math.Clamp(lamp.Beam.Position.X, lamp.FromX + 0.1f, lamp.ToX - 0.1f) };
            Vector3 offset = from - point;
            float far = offset.Length();
            if (strength > 0f && (far < 0.1f || !_level.RayCast(null, point, offset / far, far - LightSampler.SurfaceOffset, room, out _, light: true)))
            {
                total += lamp.Beam.Colour * strength;
            }
        }

        return total;
    }

    private bool[][]? _lineRooms;
    private Vector3[][]? _refuges;

    private void SetUpLines()
    {
        IReadOnlyList<TrainDef> lines = _level.Def.Trains;
        _lineRooms = new bool[lines.Count][];
        _refuges = new Vector3[lines.Count][];
        for (int line = 0; line < lines.Count; line++)
        {
            bool[] rooms = _lineRooms[line] = new bool[_level.Rooms.Count];
            foreach (string id in lines[line].Rooms)
            {
                if (_level.RoomIndex(id) is >= 0 and int room)
                {
                    rooms[room] = true;
                }
            }

            List<Vector3> refuges = [];
            foreach (string id in lines[line].Refuges)
            {
                if (_level.FindPad(id) is PadDef pad)
                {
                    refuges.Add(pad.Position);
                }
            }

            _refuges[line] = [.. refuges];
        }
    }

    /// <summary>
    /// The line a body would be struck on at a place, or −1: it is in one of the line's rooms and within
    /// reach of the train's side.
    /// </summary>
    public int LineAt(Vector3 feet, int room)
    {
        IReadOnlyList<TrainDef> lines = _level.Def.Trains;
        if (lines.Count == 0 || room < 0)
        {
            return -1;
        }

        if (_lineRooms is null)
        {
            SetUpLines();
        }

        float reach = Figures.BodyRadius + TrainClearance;
        for (int line = 0; line < lines.Count; line++)
        {
            if (_lineRooms![line][room] && feet.Z > lines[line].Z0 - reach && feet.Z < lines[line].Z1 + reach)
            {
                return line;
            }
        }

        return -1;
    }

    /// <summary>Whether a train is due at a place on a line, passing it, or only just past.</summary>
    private bool TrainDueAt(int line, float x)
    {
        TrainDef def = _level.Def.Trains[line];
        return def.SecondsUntil(x, _now, Figures.BodyRadius) <= def.DueSeconds || def.SecondsUntil(x, _now - TrainAfterSeconds, Figures.BodyRadius) <= 0f;
    }

    /// <summary>Whether a roll would carry him on to a line, or further along one, with a train due: once he is over, he can't change his mind.</summary>
    private bool TrainDueOver(FigureState body, Vector2 by)
    {
        if (_level.Def.Trains.Count == 0)
        {
            return false;
        }

        for (float share = 0.5f; share <= 1f; share += 0.5f)
        {
            Vector3 at = body.Position + new Vector3(by.X, 0f, by.Y) * share;
            int line = LineAt(at, _level.FindRoom(at + Vector3.UnitY * 0.5f, body.Room));
            if (line >= 0 && TrainDueAt(line, at.X))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// If he is on a line with a train due, he drops everything and makes for the refuge he can reach
    /// soonest. Returns true if that is what he is doing this step.
    /// </summary>
    private bool StepsAside(int index)
    {
        if (_level.Def.Trains.Count == 0)
        {
            return false;
        }

        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        int line = LineAt(body.Position, body.Room);
        if (line < 0 || !TrainDueAt(line, body.Position.X))
        {
            if (guard.SteppingAside)
            {
                // In it, and out of the way: whatever he was about has to be thought of again.
                guard.SteppingAside = false;
                Halt(index);
                guard.ReplanIn = 0f;
                guard.MoveLeft = 0f;
            }

            return false;
        }

        // Still on his way there, and not sent somewhere else since.
        if (guard.SteppingAside && !guard.Path.Done && guard.Destination == guard.AsideTo)
        {
            return true;
        }

        Vector3? best = null;
        float nearest = float.MaxValue;
        foreach (Vector3 refuge in _refuges![line])
        {
            float far = Vector3.DistanceSquared(refuge, body.Position);
            if (far < nearest)
            {
                (nearest, best) = (far, refuge);
            }
        }

        if (best is Vector3 to && GoTo(index, to, guard.Limping ? Tuning.LimpSpeed : Tuning.RunSpeed))
        {
            StopFiring(guard);
            guard.SteppingAside = true;
            guard.AsideTo = to;
            return true;
        }

        return false;
    }

    /// <summary>Whether he should stand where he is because the next few steps of his path would take him in front of a train.</summary>
    private bool WaitsForTrain(int index)
    {
        if (_level.Def.Trains.Count == 0)
        {
            return false;
        }

        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (guard.SteppingAside || guard.Path.Done || LineAt(body.Position, body.Room) >= 0)
        {
            return false;
        }

        Vector3 at = body.Position;
        float along = 0f;
        for (int i = guard.Path.Next; i < guard.Path.Count && i < guard.Path.Next + LineLookAhead; i++)
        {
            Vector3 point = guard.Path.Point(i);
            float leg = Vector3.Distance(at, point);
            float look = MathF.Min(leg, LineLookMetres - along);
            Vector3 ahead = leg > 0.01f ? Vector3.Lerp(at, point, look / leg) : point;
            int line = LineAt(ahead, _level.FindRoom(ahead + Vector3.UnitY * 0.5f, body.Room));
            if (line >= 0 && TrainDueAt(line, ahead.X))
            {
                return true;
            }

            along += leg;
            at = point;
            if (along >= LineLookMetres)
            {
                break;
            }
        }

        return false;
    }
}
