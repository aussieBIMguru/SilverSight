using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Conveyors (BeltsDef; FACTORY, R67). The line has a clock of its own, which stands still while the line does: every load and machine is
// worked out from it, so that they all stop and go on together. The first touch of a machine jams the line and brings somebody to look;
// the next is the alarm.
public sealed partial class GameSim
{
    /// <summary>How far above or below a belt's top the feet may be and still be carried, in metres.</summary>
    private const float OnBeltMetres = 0.06f;

    /// <summary>How long a partner stops the line for, in seconds (<see cref="Favour.Line"/>).</summary>
    public const float LineStoppedSeconds = 12f;

    private bool _lineRan = true;
    private int[]? _beltProps;
    private int[][] _beltLoads = [], _machineProps = [];
    private bool[] _metMachine = [];
    private double _lineClock, _lineStoppedUntil;

    /// <summary>Whether the level's conveyors are moving.</summary>
    public bool LineRuns => Level.Def.Belts is BeltsDef def && Seconds >= _lineStoppedUntil && !LineIsOver(def);

    /// <summary>How many times a machine has been met, by the player or by a body they sent along a belt.</summary>
    public int MachinesMet { get; private set; }

    /// <summary>The belt the player is stood on, by its place in <see cref="BeltsDef.Belts"/>, or −1.</summary>
    public int BeltUnderfoot { get; private set; } = -1;

    /// <summary>Stops every belt and machine for so many seconds.</summary>
    public void StopLine(float seconds)
    {
        if (LineRuns)
        {
            Events.Add(new SimEvent(SimEventKind.LineStopped, -1, Player.Position, seconds));
        }

        _lineStoppedUntil = Math.Max(_lineStoppedUntil, Seconds + seconds);
    }

    /// <summary>How far a place is from the nearest belt, in metres: what they are heard by. Infinite where there are none.</summary>
    public float MetresToBelt(Vector3 from)
    {
        float nearest = float.PositiveInfinity;
        foreach (int prop in _beltProps ?? [])
        {
            if (prop >= 0)
            {
                PropDef belt = Level.Props[prop].Def;
                nearest = MathF.Min(nearest, Vector3.Distance(from, Vector3.Clamp(from, belt.Min, belt.Max)));
            }
        }

        return nearest;
    }

    private bool LineIsOver(BeltsDef def) => def.Until is string until && Mission.StateOf(until) == ObjectiveState.Done;

    private void StepBelts(float stepSeconds)
    {
        if (Level.Def.Belts is not BeltsDef def)
        {
            return;
        }

        if (_beltProps is null)
        {
            FindBelts(def);
        }

        bool ran = _lineRan;
        _lineRan = LineRuns;
        if (_lineRan)
        {
            _lineClock += stepSeconds;
            if (!ran)
            {
                Events.Add(new SimEvent(SimEventKind.LineStarted, -1, Player.Position));
            }
        }
        else if (ran && LineIsOver(def))
        {
            // For good, and heard to: nobody stopped it, so nobody else says so.
            Events.Add(new SimEvent(SimEventKind.LineStopped, -1, Player.Position));
        }

        BeltUnderfoot = PlayerDead || !Player.Grounded ? -1 : BeltUnder(Player.Position);
        if (_lineRan && BeltUnderfoot >= 0)
        {
            Player.Nudge(Level, State, def.Belts[BeltUnderfoot].Speed * stepSeconds);
        }

        MoveLoads(def);
        for (int m = 0; m < def.Machines.Length; m++)
        {
            BeltMachineDef machine = def.Machines[m];
            Vector3 shift = machine.ShiftAt(_lineClock);
            foreach (int prop in _machineProps[m])
            {
                State.PropShift[prop] = shift;
            }

            // Only as it is met: somebody still inside one when the line starts again has a moment to get out of it.
            bool met = !PlayerDead && Meets(machine, shift);
            if (met && !_metMachine[m] && _lineRan)
            {
                MeetMachine(def, m, (machine.Min + machine.Max) / 2f + shift, Player.Position, Player.Room);
            }

            _metMachine[m] = met;
        }
    }

    private void FindBelts(BeltsDef def)
    {
        _beltProps = [.. def.Belts.Select(belt => PropIndex(belt.Prop))];
        _beltLoads = [.. def.Belts.Select(belt => Enumerable.Range(0, Level.Props.Count).Where(prop => belt.Carries(Level.Props[prop].Def.Id)).ToArray())];
        _machineProps = [.. def.Machines.Select(machine => Enumerable.Range(0, Level.Props.Count).Where(prop => machine.Moves(Level.Props[prop].Def.Id)).ToArray())];
        _metMachine = new bool[def.Machines.Length];
    }

    private int BeltUnder(Vector3 feet)
    {
        for (int i = 0; i < _beltProps!.Length; i++)
        {
            if (_beltProps[i] < 0)
            {
                continue;
            }

            PropDef belt = Level.Props[_beltProps[i]].Def;
            if (feet.X >= belt.Min.X && feet.X <= belt.Max.X && feet.Z >= belt.Min.Z && feet.Z <= belt.Max.Z && MathF.Abs(feet.Y - belt.Max.Y) <= OnBeltMetres)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Everything that rides, where the line's clock puts it: off one end, and on again at the other.</summary>
    private void MoveLoads(BeltsDef def)
    {
        for (int i = 0; i < def.Belts.Length; i++)
        {
            if (_beltProps![i] < 0)
            {
                continue;
            }

            PropDef belt = Level.Props[_beltProps[i]].Def;
            Vector2 speed = def.Belts[i].Speed;
            bool alongX = speed.X != 0f;
            float from = alongX ? belt.Min.X : belt.Min.Z, length = (alongX ? belt.Max.X : belt.Max.Z) - from;
            float gone = (float)(_lineClock * (alongX ? speed.X : speed.Y) % length);
            foreach (int prop in _beltLoads[i])
            {
                PropDef load = Level.Props[prop].Def;
                float built = (alongX ? load.Min.X + load.Max.X : load.Min.Z + load.Max.Z) / 2f - from;
                float now = ((built + gone) % length + length) % length;
                State.PropShift[prop] = alongX ? new Vector3(now - built, 0f, 0f) : new Vector3(0f, 0f, now - built);
            }
        }
    }

    private bool Meets(BeltMachineDef machine, Vector3 shift)
    {
        Vector3 min = machine.Min + shift, max = machine.Max + shift, feet = Player.Position;
        if (feet.Y >= max.Y || feet.Y + Player.Height <= min.Y)
        {
            return false;
        }

        Vector2 plan = new(feet.X, feet.Z), nearest = Vector2.Clamp(plan, new Vector2(min.X, min.Z), new Vector2(max.X, max.Z));
        return Vector2.DistanceSquared(plan, nearest) < Player.Tuning.Radius * Player.Tuning.Radius;
    }

    /// <summary>A machine has been met, by the player or by a body sent along the belt: it is all one to the machine.</summary>
    private void MeetMachine(BeltsDef def, int machine, Vector3 at, Vector3 who, int room)
    {
        MachinesMet++;
        Events.Add(new SimEvent(SimEventKind.MachineMet, machine, at));
        StopLine(def.JamSeconds);
        if (MachinesMet >= def.AlarmAtTouch[Math.Min(Mission.RankOf(Difficulty.Name), def.AlarmAtTouch.Length - 1)])
        {
            bool ringing = Guards.AlarmOn;
            Guards.RaiseAlarmAt(who, room, Events);
            if (Guards.AlarmOn && !ringing)
            {
                return;
            }

            // The bells are dead, or ringing already: the line has jammed all the same, and somebody comes for that.
        }

        // Where nobody can walk to it, they look along the belt from the nearer end.
        (Vector3 look, int lookRoom) = (who, room);
        float best = float.MaxValue;
        foreach (string id in def.LookFrom)
        {
            if (Level.FindPad(id) is PadDef pad && Vector3.DistanceSquared(pad.Position, who) < best)
            {
                best = Vector3.DistanceSquared(pad.Position, who);
                (look, lookRoom) = (pad.Position, Level.FindRoom(pad.Position + Vector3.UnitY * 0.5f));
            }
        }

        Messages.Add(Guards.SendNearestToLook(look, lookRoom) ? "THE LINE HAS JAMMED. SOMEBODY IS COMING" : "THE LINE HAS JAMMED");
    }
}
