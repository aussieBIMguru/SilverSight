using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Somebody running for it along the walls while the player clears them with a rifle (WallRunDef; RESCUE), and whether anybody is left who
// knows the player's face (WitnessDef). The men on the walls are moved from here and think nothing: their business is with the runner.
public sealed partial class GameSim
{
    /// <summary>How far off the middle of the scope a man may be for the player to be looking at him, in radians, and how far in it must be, 0 to 1. First guesses.</summary>
    private const float MarkedWithin = 0.035f, MarkedZoom = 0.5f;

    private int _wallRunner = -2, _stretch, _stretchLeg, _marksNamed;
    private int[][] _wallMen = [];
    private bool[] _wallManNamed = [], _wallManCame = [];
    private bool _onStretch, _runnerHeld;
    private double _stretchSince;
    private float _runnerHeldFor;
    private bool[]? _witness, _knewBefore;
    private double _tellWitnessesAt;
    private bool _toldOfRunner;

    /// <summary>The figure running for it, while they are out there, or −1.</summary>
    public int WallRunner => _wallRunner >= 0 && !Figures.States[_wallRunner].Absent ? _wallRunner : -1;

    /// <summary>Which stretch they are on, from 0; the number of stretches once they are across.</summary>
    public int WallStretchNow => _stretch;

    /// <summary>True while one of the men has got to them.</summary>
    public bool RunnerHeld => _runnerHeld;

    private float ForClearance(float[] each) => each[Math.Min(Mission.RankOf(Difficulty.Name), each.Length - 1)];

    private void StepWallRun(float stepSeconds)
    {
        if (Level.Def.Mission?.WallRun is not WallRunDef def || _wallRunner == -1)
        {
            return;
        }

        if (_wallRunner == -2)
        {
            StartWallRun(def);
        }

        if (_wallRunner < 0 || _stretch >= def.Stretches.Length)
        {
            return;
        }

        FigureState runner = Figures.States[_wallRunner];
        if (runner.IsDown || (def.WhoBefore is string before && FigureIndex(before) is >= 0 and int earlier && Figures.States[earlier].IsDown))
        {
            Mission.EndFailed(def.ShotWhy);
            return;
        }

        if (runner.Absent)
        {
            if (!CellsOpen || !PlayerInOneOf(def.Rooms))
            {
                return;
            }

            runner.Absent = false;
        }

        Figures.RememberPlace(_wallRunner);
        WallStretch stretch = def.Stretches[_stretch];
        if (!_onStretch)
        {
            (_onStretch, _stretchLeg, _stretchSince) = (true, 0, Seconds);
            Array.Clear(_wallManCame);
            foreach (int man in _wallMen[_stretch])
            {
                Figures.States[man].Absent = false;
                Figures.SetArms(man, GuardClips.ReadyArms);
            }
        }

        (float nearest, bool anyLeft) = StepWallMen(def, stretch, Flat(runner.Position), stepSeconds);
        NameMarks(def);
        HoldRunner(def, nearest < def.ReachMetres, stepSeconds);
        if (_stretchLeg < stretch.Way.Length && nearest > def.StopsShort)
        {
            _stretchLeg += WalkToMark(_wallRunner, stretch.Way[_stretchLeg], def.Speed, null, stepSeconds) ? 1 : 0;
            return;
        }

        if (_stretchLeg < stretch.Way.Length)
        {
            Figures.Play(_wallRunner, Poses.Find("cower"), CastStopBlend, restart: false);
            return;
        }

        if (anyLeft)
        {
            return;
        }

        _onStretch = false;
        if (++_stretch >= def.Stretches.Length)
        {
            // In at the far door, and out of the player's hands.
            runner.Absent = true;
            _heldOutByScene.Add(def.Objective);
            if (def.AlsoDone is string also)
            {
                _heldOutByScene.Add(also);
            }
        }
    }

    private void StartWallRun(WallRunDef def)
    {
        _wallRunner = FigureIndex(def.Who);
        if (_wallRunner < 0)
        {
            return;
        }

        Figures.States[_wallRunner].Absent = true;
        _wallMen = [.. def.Stretches.Select(stretch => stretch.Men.Select(FigureIndex).Where(man => man >= 0).ToArray())];
        _wallManNamed = new bool[Level.Figures.Count];
        _wallManCame = new bool[Level.Figures.Count];
        foreach (int man in _wallMen.SelectMany(men => men))
        {
            Figures.States[man].Absent = true;
            if (Guards.GuardOf(man) is >= 0 and int guard)
            {
                Guards.All[guard].Posed = true;
            }
        }
    }

    /// <summary>The men of a stretch come on, one after another. Returns how near the nearest of them is, in plan, and whether any is left.</summary>
    private (float Nearest, bool AnyLeft) StepWallMen(WallRunDef def, WallStretch stretch, Vector2 runner, float stepSeconds)
    {
        float nearest = float.MaxValue;
        bool anyLeft = false;
        int[] men = _wallMen[_stretch];
        for (int i = 0; i < men.Length; i++)
        {
            FigureState body = Figures.States[men[i]];
            if (body.IsDown)
            {
                continue;
            }

            anyLeft = true;
            Vector2 at = Flat(body.Position);
            float metres = Vector2.Distance(at, runner);
            nearest = MathF.Min(nearest, metres);
            if (Seconds - _stretchSince < i * def.Between)
            {
                continue;
            }

            if (metres < def.ReachMetres)
            {
                Figures.Play(men[i], Poses.Find("idle"), CastStopBlend, restart: false);
                Figures.SetArms(men[i], GuardClips.AimArms);
                TurnFigure(men[i], YawTo(body.Position, Figures.States[_wallRunner].Position), stepSeconds);
                continue;
            }

            _wallManCame[men[i]] |= WalkToMark(men[i], _wallManCame[men[i]] ? runner : stretch.ComeBy, ForClearance(def.MenSpeed), null, stepSeconds);
        }

        return (nearest, anyLeft);
    }

    private void HoldRunner(WallRunDef def, bool held, float stepSeconds)
    {
        if (held && !_runnerHeld)
        {
            Messages.Add(def.ReachedMessage);
        }

        _runnerHeld = held;
        _runnerHeldFor = held ? _runnerHeldFor + stepSeconds : 0f;
        if (_runnerHeldFor > ForClearance(def.HoldsOut))
        {
            Mission.EndFailed(def.Why);
        }
    }

    /// <summary>Whether one of the mission's lines has been given, and has left the queue for the air.</summary>
    private bool CueWasSaid(string line)
    {
        RadioCueDef[] cues = Level.Def.Mission?.Cues ?? [];
        for (int i = 0; i < cues.Length; i++)
        {
            if (cues[i].Line == line)
            {
                return _cueSaid is not null && _cueSaid[i] && _radioWaiting is not { Count: > 0 };
            }
        }

        return true;
    }

    /// <summary>A word over the radio as the scope first rests on each of them: what whoever is out there hears before the shot.</summary>
    private void NameMarks(WallRunDef def)
    {
        if (def.Lines.Length == 0 || Aim.Zoom < MarkedZoom || (def.LinesAfter is string first && !CueWasSaid(first)))
        {
            return;
        }

        Vector3 aim = Aim.Direction(Player.Yaw, Player.Pitch);
        foreach (int man in _wallMen[_stretch])
        {
            if (_wallManNamed[man] || Figures.States[man].IsDown || Vector3.Dot(aim, Vector3.Normalize(MarkChest(man) - ViewEye)) < MathF.Cos(MarkedWithin)
                || !Level.HasLineOfSight(State, ViewEye, MarkChest(man), Player.Room))
            {
                continue;
            }

            _wallManNamed[man] = true;
            bool last = _stretch == _wallMen.Length - 1 && _wallMen[_stretch].Count(one => !Figures.States[one].IsDown) == 1;
            SayNow(def.Lines[last ? ^1 : Math.Min(_marksNamed, Math.Max(0, def.Lines.Length - 2))]);
            _marksNamed++;
            return;
        }
    }

    /// <summary>How many of those who have seen the player since the cells opened are still on their feet.</summary>
    public int Witnesses
    {
        get
        {
            int left = 0;
            for (int i = 0; _witness is not null && i < _witness.Length; i++)
            {
                left += _witness[i] && !Guards.BodyOf(i).IsDown ? 1 : 0;
            }

            return left;
        }
    }

    /// <summary>A man who has spotted the player, or is looking down their gun with his hands up, knows their face.</summary>
    private static bool KnowsThem(GuardState guard) => guard.HasSpotted || guard.Mind == GuardMind.HandsUp;

    /// <summary>Before the cells are open: on the hardest clearance being known is the end, and on any the bell is.</summary>
    private void StepNotYetKnown(WitnessDef def)
    {
        // A box that has been seen ends it by itself, in its own words.
        if (Guards.AlarmOn && !PushWasSeen)
        {
            Mission.EndFailed(def.AlarmWhy);
            return;
        }

        bool ends = Mission.RankOf(Difficulty.Name) >= Mission.RankOf("covert"), running = false;
        for (int i = 0; i < Guards.All.Count; i++)
        {
            if (ends && KnowsThem(Guards.All[i]))
            {
                Mission.EndFailed(def.SeenWhy);
                return;
            }

            running |= Guards.All[i].Mind == GuardMind.RunForAlarm && !Guards.BodyOf(i).IsDown;
        }

        if (running && !_toldOfRunner)
        {
            Messages.Add(def.RunningMessage);
        }

        _toldOfRunner = running;
    }

    private void StepWitnesses()
    {
        if (Level.Def.Mission?.Witness is not WitnessDef def || PlayerDead)
        {
            return;
        }

        if (!CellsOpen)
        {
            StepNotYetKnown(def);
            return;
        }

        // Whoever had seen the player before that is behind them, and doesn't count unless he sees them again.
        _witness ??= new bool[Guards.All.Count];
        _knewBefore ??= [.. Guards.All.Select(KnowsThem)];
        for (int i = 0; i < _witness.Length; i++)
        {
            bool knows = KnowsThem(Guards.All[i]);
            _knewBefore[i] &= knows && !Guards.All[i].SeesPlayer;
            _witness[i] |= knows && !_knewBefore[i];
        }

        int left = Witnesses;
        if (Devices.DoorNear(Level, def.Door, def.DoorY) is >= 0 and int door && !InScene && !(def.Behind is string behind && PlayerIn(behind)))
        {
            State.DoorLocked[door] = left > 0;
        }

        if (left > 0 && Seconds >= _tellWitnessesAt && PlayerInOneOf(def.Rooms))
        {
            _tellWitnessesAt = Seconds + def.TellAgainSeconds;
            Messages.Add(left == 1 ? "ONE OF THEM STILL KNOWS YOUR FACE" : $"{left} OF THEM STILL KNOW YOUR FACE");
        }
    }
}
