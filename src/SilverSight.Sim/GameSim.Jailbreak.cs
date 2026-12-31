using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Every cell let go at once (JailbreakDef; ESCAPE): the alarm, everybody running, and the guards outside set upon by those they kept.
public sealed partial class GameSim
{
    /// <summary>How often those who are after a guard are told again where he is, in seconds.</summary>
    private const float RushAgainSeconds = 0.4f;

    private double _breakDue, _rushAgainAt;
    private bool _brokenForPicture;
    private int[]? _uponGuards;
    private int[][] _uponBy = [];
    private bool[] _uponOver = [];

    /// <summary>True from the step the cells are let go.</summary>
    public bool CellsOpen { get; private set; }

    /// <summary>Whether a guard's round does a prisoner no harm: they run across everybody's fire, and none of them is shot for it. It stops there all the same.</summary>
    private bool JailbreakSpares(int figure) => Level.Def.Mission?.Jailbreak is not null && Guards.GuardOf(figure) < 0;

    private void StepJailbreak()
    {
        if (Level.Def.Mission?.Jailbreak is not JailbreakDef def || (_breakDue <= 0.0 && Mission.StateOf(def.After) != ObjectiveState.Done))
        {
            return;
        }

        if (_uponGuards is null)
        {
            _breakDue = Seconds + (_brokenForPicture ? 0f : def.AfterSeconds);
            _uponGuards = [.. def.SetUpon.Select(one => FigureIndex(one.Guard))];
            _uponBy = [.. def.SetUpon.Select(one => one.By.Select(FigureIndex).Where(figure => figure >= 0).ToArray())];
            _uponOver = new bool[def.SetUpon.Length];
        }

        if (Seconds < _breakDue)
        {
            return;
        }

        if (!CellsOpen)
        {
            CellsOpen = true;
            Guards.RaiseAlarmAt(def.AlarmAt ?? Player.Position, def.AlarmAt is Vector3 at ? Level.FindRoom(at + Vector3.UnitY * 0.5f) : Player.Room, Events);
            People.Panic(Player.Position);
        }

        bool tellAgain = Seconds >= _rushAgainAt;
        _rushAgainAt = tellAgain ? Seconds + RushAgainSeconds : _rushAgainAt;
        for (int i = 0; i < _uponGuards.Length; i++)
        {
            if (!_uponOver[i])
            {
                SetUpon(def, i, tellAgain);
            }
        }
    }

    /// <summary>One step of one guard being gone for.</summary>
    private void SetUpon(JailbreakDef def, int index, bool tellAgain)
    {
        int figure = _uponGuards![index];
        if (figure < 0)
        {
            _uponOver[index] = true;
            return;
        }

        FigureState him = Figures.States[figure];
        bool down = him.IsDown || him.Absent;
        Vector3 from = him.Position + Vector3.UnitX;
        if (!down)
        {
            bool reached = Seconds - _breakDue >= def.SurelySeconds;
            foreach (int prisoner in _uponBy[index])
            {
                FigureState one = Figures.States[prisoner];
                if (one.IsDown || one.Absent)
                {
                    continue;
                }

                if (Vector3.Distance(one.Position, him.Position) < def.ReachMetres)
                {
                    reached = true;
                    from = one.Position;
                }
                else if (tellAgain)
                {
                    People.Tell(prisoner, him.Position, def.RushSpeed);
                }
            }

            if (!reached)
            {
                return;
            }

            // Theirs and not the player's: it goes on nobody's record.
            Mission.NoteGuardHit(figure, Tick);
            Guards.OnStruck(figure, from, Seconds, Events, certain: true);
        }

        // Done with him, they run with the rest.
        _uponOver[index] = true;
        foreach (int prisoner in _uponBy[index])
        {
            People.LetGo(prisoner);
        }

        People.Panic(him.Position);
    }
}
