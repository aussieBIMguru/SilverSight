using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The tests turned against somebody else (CourseRescueDef; TRIAL, R47): who comes and who goes, beams that let
// the player by and put a man down, and boards that come up among real men.
public sealed partial class GameSim
{
    private const float WavesAfterSeconds = 0.8f;
    private bool _rescueOn, _waved;
    private double _rescueWonAt = -1.0;
    private float _beamsFor, _beamsRest, _boardIn;
    private int _boardTurn;

    /// <summary>True from the call for help until those it is about are safe.</summary>
    public bool CourseRescueOn => _rescueOn && _rescueWonAt < 0.0;

    /// <summary>Seconds the beams will stay on against the other side; 0 when they are off.</summary>
    public float BeamsLeft => _beamsFor;

    /// <summary>How many men the beams have put down.</summary>
    public int BeamedMen { get; private set; }

    /// <summary>Whether the last word of the rescue is still being said.</summary>
    internal bool CourseClosing => Level.Def.Mission?.Course?.Rescue is { ClosingSeconds: > 0f } rescue
        && Mission.StateOf(rescue.Until) == ObjectiveState.Done && (_rescueWonAt < 0.0 || Seconds < _rescueWonAt + rescue.ClosingSeconds);

    private void StepCourseRescue(CourseDef course, float stepSeconds)
    {
        if (course.Rescue is not CourseRescueDef rescue || Mission.StateOf(rescue.After) != ObjectiveState.Done)
        {
            return;
        }

        if (!_rescueOn)
        {
            BeginCourseRescue(course, rescue);
        }

        if (_rescueWonAt < 0.0 && Mission.StateOf(rescue.Until) == ObjectiveState.Done)
        {
            _rescueWonAt = Seconds;
        }

        // Once they have got their hands back.
        if (_rescueWonAt >= 0.0 && !_waved && Seconds >= _rescueWonAt + WavesAfterSeconds)
        {
            _waved = true;
            if (rescue.Waves is string glad && FigureIndex(glad) is >= 0 and int waving && Figures.States[waving] is { IsDown: false })
            {
                Figures.Play(waving, EndingClips.Wave, 0.3f);
                if (People.PersonOf(waving) is Person person)
                {
                    person.Standing = EndingClips.Wave;
                }
            }
        }

        _beamsRest = MathF.Max(0f, _beamsRest - stepSeconds);
        if (_beamsFor > 0f)
        {
            BeamTheMen();
            _beamsFor -= stepSeconds;
            if (_beamsFor <= 0f)
            {
                _beamsFor = 0f;
                _beamsRest = rescue.BeamRestSeconds;
                HoldEveryBeam(course, off: true);
            }
        }

        StepGunnery(rescue);
        MoveBoards(stepSeconds);
        _boardIn -= stepSeconds;
        if (_range is not null && _boardIn <= 0f && PlayerIn(_range.Room))
        {
            _boardIn = rescue.BoardEverySeconds;
            RaiseBoard(_range.Order[_boardTurn++ % _range.Order.Length], rescue.BoardEverySeconds * 1.6f);
        }
    }

    private void BeginCourseRescue(CourseDef course, CourseRescueDef rescue)
    {
        _rescueOn = true;
        Devices.BeamsSpareThePlayer = true;
        HoldEveryBeam(course, off: true);
        foreach (string id in rescue.Leave)
        {
            SetAbsent(id, absent: true);
            Guards.SetAside(id);
        }

        foreach (string id in rescue.Come)
        {
            SetAbsent(id, absent: false);
        }

        foreach (int wave in rescue.Posts)
        {
            Guards.PostUnwarned(wave);
        }

        foreach (StationDef station in course.Stations)
        {
            HoldGate(station, locked: false);
        }

        if (rescue.Guns is GunneryDef guns)
        {
            BarTheGunsDoor(guns);
        }
    }

    private void HoldEveryBeam(CourseDef course, bool off)
    {
        foreach (StationDef station in course.Stations)
        {
            if (station is GridDef grid)
            {
                HoldBeams(grid.Lasers, off);
            }
        }
    }

    /// <summary>The button by the beams.</summary>
    private void PressBeams()
    {
        if (Level.Def.Mission?.Course is not CourseDef { Rescue: CourseRescueDef rescue } course || !CourseRescueOn)
        {
            Messages.Add("NOT WHILE YOU ARE BEING MARKED");
            return;
        }

        if (_beamsFor > 0f || _beamsRest > 0f)
        {
            Messages.Add(_beamsFor > 0f ? "THE BEAMS ARE ON" : "THE BEAMS ARE WARMING UP");
            return;
        }

        _beamsFor = rescue.BeamSeconds;
        HoldEveryBeam(course, off: false);
        Messages.Add("BEAMS ON: THEY WILL LET YOU BY");
    }

    private void BeamTheMen()
    {
        for (int i = 0; i < Guards.All.Count; i++)
        {
            FigureState body = Figures.States[Guards.All[i].Figure];
            if (body.IsDown || body.Absent)
            {
                continue;
            }

            for (int l = 0; l < Level.Def.Lasers.Count; l++)
            {
                if (!Devices.LaserIsOff(l) && Devices.Touches(Devices.BeamAt(Level.Def.Lasers[l], Seconds), body.Position, Guards.Tuning.Height, steppingOver: false))
                {
                    BeamedMen++;
                    Events.Add(new SimEvent(SimEventKind.StunBuzz, Guards.All[i].Figure, Figures.StrikePoint(Guards.All[i].Figure)));
                    Guards.OnStruck(Guards.All[i].Figure, body.Position, Seconds, Events, certain: true);
                    break;
                }
            }
        }
    }
}
