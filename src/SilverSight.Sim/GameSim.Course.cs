using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>How a test stands (<see cref="StationDef"/>).</summary>
public enum StationStage
{
    /// <summary>Not come to yet.</summary>
    Waiting,
    /// <summary>Under way.</summary>
    Running,
    /// <summary>Failed: it starts again from the beginning.</summary>
    Failed,
    /// <summary>Passed, for good.</summary>
    Passed,
}

// Quill's tests (CourseDef; TRIAL, R47): each started, failed, begun again and passed, and what one mistake
// costs at the hardest clearance. The boards are in GameSim.Boards.cs, the rescue in GameSim.CourseRescue.cs.
public sealed partial class GameSim
{
    private StationStage[]? _stations;
    private int[]? _stationFails;
    private int _tripsSeen, _catchesSeen;
    private int[][]? _hostFigures;
    private float[][]? _hostHealth;
    private double _courseEndsAt = double.MaxValue;
    private string _courseEndsFor = string.Empty;

    /// <summary>How a test stands, by its id. One the level hasn't got is waiting.</summary>
    public StationStage StationOf(string id)
    {
        StationDef[] stations = Level.Def.Mission?.Course?.Stations ?? [];
        for (int i = 0; _stations is not null && i < stations.Length; i++)
        {
            if (stations[i].Id == id)
            {
                return _stations[i];
            }
        }

        return StationStage.Waiting;
    }

    /// <summary>How many times any test has been failed.</summary>
    public int StationFailures { get; private set; }

    /// <summary>True once a mistake that cannot be taken back has been made, and only the last word on it is still to be said.</summary>
    public bool CourseLost => _courseEndsAt < double.MaxValue;

    private bool CourseStrict(CourseDef course) => Mission.Rank >= Mission.RankOf(course.StrictFrom);

    private void StepCourse(float stepSeconds)
    {
        if (Level.Def.Mission?.Course is not CourseDef course || PlayerDead || Mission.Outcome != MissionOutcome.Playing)
        {
            return;
        }

        if (_stations is null)
        {
            SetUpCourse(course);
        }

        // A board on its way down goes on down, whatever has become of the test.
        if (_range is not null && (!_rescueOn || CourseLost) && StationOf(_range.Id) != StationStage.Running)
        {
            MoveBoards(stepSeconds);
        }

        if (CourseLost)
        {
            if (Seconds >= _courseEndsAt)
            {
                Mission.EndFailed(_courseEndsFor);
            }

            return;
        }

        WatchHosts(course);
        for (int i = 0; i < course.Stations.Length && !CourseLost; i++)
        {
            StepStation(course, i, stepSeconds);
        }

        StepCourseRescue(course, stepSeconds);
        (_tripsSeen, _catchesSeen) = (Devices.LaserTrips, Devices.CameraCatches);
    }

    private void SetUpCourse(CourseDef course)
    {
        _stations = new StationStage[course.Stations.Length];
        _stationFails = new int[course.Stations.Length];
        _hostFigures = [.. course.Hosts.Select(host => host.Figures.Select(FigureIndex).Where(figure => figure >= 0).ToArray())];
        _hostHealth = [.. _hostFigures.Select(figures => figures.Select(figure => Figures.States[figure].Health).ToArray())];
        Devices.Hushed = true;
        SetUpBoards(course);
        foreach (string id in course.Rescue?.Come ?? [])
        {
            SetAbsent(id, absent: true);
        }

        foreach (StationDef station in course.Stations)
        {
            HoldGate(station, locked: station is RangeDef);
            if (station is WatchedDef watched)
            {
                Guards.SetWatching(watched.Watcher, false);
            }
        }
    }

    /// <summary>For a picture of a course part-way through: a test is passed, with nothing said about it.</summary>
    private bool FinishStationForPicture(string id)
    {
        if (Level.Def.Mission?.Course is not CourseDef course || Array.FindIndex(course.Stations, station => station.Id == id) is not (>= 0 and int index))
        {
            return false;
        }

        if (_stations is null)
        {
            SetUpCourse(course);
        }

        _stations![index] = StationStage.Passed;
        HoldGate(course.Stations[index], locked: false);
        return true;
    }

    private void SetAbsent(string id, bool absent)
    {
        if (FigureIndex(id) is >= 0 and int figure)
        {
            Figures.States[figure].Absent = absent;
        }
    }

    private void StepStation(CourseDef course, int index, float stepSeconds)
    {
        StationDef station = course.Stations[index];
        switch (_stations![index])
        {
            case StationStage.Waiting when PlayerIn(station.Start):
                _stations[index] = StationStage.Running;
                SayOnTheAir(station.Begins);
                BeginStation(station, again: false);
                break;

            // The range starts itself again where the player stands; the others wait for them to come back.
            case StationStage.Failed when station is RangeDef || PlayerIn(station.Start):
                _stations[index] = StationStage.Running;
                BeginStation(station, again: true);
                if (station.Again.Length > 0)
                {
                    Messages.Add(station.Again);
                }

                break;

            // The gate shuts on whoever fails, but politely: they may have been in it, and must be able to come back.
            case StationStage.Failed when BeyondOf(station) is string beyond && GateOf(station) is >= 0 and int gate && State.DoorLocked[gate] == PlayerIn(beyond):
                HoldGate(station, locked: !PlayerIn(beyond));
                break;

            case StationStage.Running:
                RunStation(course, index, station, stepSeconds);
                break;
        }
    }

    private static string? BeyondOf(StationDef station) => station is GridDef grid ? grid.Beyond : (station as WatchedDef)?.Beyond;

    private void BeginStation(StationDef station, bool again)
    {
        switch (station)
        {
            case RangeDef range:
                BeginRound(range, again ? range.AgainSeconds : range.FirstSeconds);
                break;
            case GridDef grid:
                HoldBeams(grid.Lasers, off: false);
                Devices.WatchBeamsAfresh();
                HoldGate(station, locked: false);
                break;
            case WatchedDef watched:
                Guards.SetWatching(watched.Watcher, true);
                HoldGate(station, locked: false);
                if (again)
                {
                    TakeBackLure();
                }

                break;
        }
    }

    private void RunStation(CourseDef course, int index, StationDef station, float stepSeconds)
    {
        switch (station)
        {
            case RangeDef range:
                RoundResult result = StepRound(range, stepSeconds);
                if (result == RoundResult.Enough)
                {
                    PassStation(index, station);
                }
                else if (result == RoundResult.TooFew)
                {
                    FailStation(course, index, station, station.Fails, station.FailsForGood);
                }

                break;

            case GridDef grid when Devices.LaserTrips != _tripsSeen:
                HoldBeams(grid.Lasers, off: true);
                HoldGate(station, locked: true);
                FailStation(course, index, station, station.Fails, station.FailsForGood);
                break;

            case GridDef grid when PlayerIn(grid.Beyond):
                HoldBeams(grid.Lasers, off: true);
                PassStation(index, station);
                break;

            case WatchedDef watched when Guards.WatcherSaw(watched.Watcher) || Devices.CameraCatches != _catchesSeen:
                bool camera = !Guards.WatcherSaw(watched.Watcher);
                Guards.SetWatching(watched.Watcher, false);
                Guards.Wave(watched.Watcher, watched.WavesFor);
                HoldGate(station, locked: true);
                FailStation(course, index, station, camera ? watched.CameraFails : station.Fails, camera ? watched.CameraFailsForGood : station.FailsForGood);
                break;

            case WatchedDef watched when PlayerIn(watched.Beyond):
                Guards.SetWatching(watched.Watcher, false);
                PassStation(index, station);
                break;
        }
    }

    private void PassStation(int index, StationDef station)
    {
        _stations![index] = StationStage.Passed;
        Events.Add(new SimEvent(SimEventKind.StationPassed, index, Player.Position));
        SayOnTheAir(station.Passes);
        HoldGate(station, locked: false);
        if (station is RangeDef && GateOf(station) is >= 0 and int door && Doors.Phase(door) == DoorPhase.Closed)
        {
            Doors.Use(door, Events);
        }
    }

    private void FailStation(CourseDef course, int index, StationDef station, string[] lines, string lastWord)
    {
        _stations![index] = StationStage.Failed;
        StationFailures++;
        Events.Add(new SimEvent(SimEventKind.StationFailed, index, Player.Position));
        if (CourseStrict(course))
        {
            EndCourse(course, lastWord, station.Why);
            return;
        }

        if (lines.Length > 0)
        {
            SayOnTheAir(lines[Math.Min(_stationFails![index], lines.Length - 1)]);
        }

        _stationFails![index]++;
    }

    /// <summary>The mission is lost; it ends when the last word on it has been heard.</summary>
    private void EndCourse(CourseDef course, string line, string why)
    {
        // Counted from when it starts: whoever is speaking is let finish their sentence.
        (_courseEndsAt, _courseEndsFor) = (Math.Max(Seconds, _cutInAt) + course.EndsAfterSeconds, why);
        SayOnTheAir(line);
    }

    /// <summary>Whether the player has hurt somebody they were told not to. A guard's stray round is not the player's doing.</summary>
    private void WatchHosts(CourseDef course)
    {
        for (int h = 0; h < _hostFigures!.Length; h++)
        {
            for (int i = 0; i < _hostFigures[h].Length; i++)
            {
                int figure = _hostFigures[h][i];
                FigureState body = Figures.States[figure];
                bool hurt = body.Health < _hostHealth![h][i] || body.KnockedOut;
                _hostHealth[h][i] = body.Health;
                if (!hurt || body.Absent)
                {
                    continue;
                }

                // The guards' rounds land after this in a step, so theirs is the step before's.
                if (!Mission.GuardHitNow(figure, Tick) && !Mission.GuardHitNow(figure, Tick - 1))
                {
                    EndForHarming(course, course.Hosts[h]);
                    return;
                }
            }
        }
    }

    /// <summary>Whether a guard's round is let pass somebody the player answers for: nobody should lose for where a captor was pointing.</summary>
    private bool CourseSpares(int figure)
    {
        for (int h = 0; h < (_hostFigures?.Length ?? 0); h++)
        {
            if (Array.IndexOf(_hostFigures![h], figure) >= 0)
            {
                return true;
            }
        }

        return false;
    }

    private void EndForHarming(CourseDef course, CourseHostDef host)
    {
        EndCourse(course, host.Line, host.Why);
        Mission.FailByClock(this, host.Breaks, host.Why);
    }

    /// <summary>A blow that does no harm to anybody else is still harm to somebody the player was told not to touch.</summary>
    private void NoteBlow(int figure)
    {
        for (int h = 0; !CourseLost && h < (_hostFigures?.Length ?? 0); h++)
        {
            if (Array.IndexOf(_hostFigures![h], figure) >= 0 && Level.Def.Mission?.Course is CourseDef course)
            {
                EndForHarming(course, course.Hosts[h]);
            }
        }
    }

    /// <summary>Said at once, over whatever else is being said: it answers what the player has just done.</summary>
    private void SayOnTheAir(string line)
    {
        if (line.Length > 0)
        {
            _radioWaiting?.Clear();
            _cutsIn = Mission.RadioPrefix + line.ToUpperInvariant();
            Messages.Add(_cutsIn);
        }
    }

    private int GateOf(StationDef station) => Devices.DoorNear(Level, station.Gate, Level.Rooms[Math.Max(0, Level.RoomIndex(station.Start))].Def.FloorY);

    private void HoldGate(StationDef station, bool locked)
    {
        int door = GateOf(station);
        if (door < 0)
        {
            return;
        }

        State.DoorLocked[door] = locked;
        if (locked && Doors.Phase(door) is DoorPhase.Open or DoorPhase.Opening)
        {
            Doors.Use(door, Events);
        }
    }

    private void HoldBeams(string[] lasers, bool off)
    {
        for (int i = 0; i < Level.Def.Lasers.Count; i++)
        {
            if (Array.IndexOf(lasers, Level.Def.Lasers[i].Id) >= 0)
            {
                Devices.HoldLaser(i, off);
            }
        }
    }

    /// <summary>The cricket back in the hand, wherever it was thrown: a test that starts again starts whole.</summary>
    private void TakeBackLure()
    {
        for (int i = _thrown.Count - 1; i >= 0; i--)
        {
            if (_thrown[i].Kind == Sim.Weapons.WeaponKind.Tool)
            {
                _thrown.RemoveAt(i);
                Weapons.SetUses(Sim.Weapons.Arsenal.Cricket.Id, 1);
            }
        }

        _lureClock = -1f;
    }
}
