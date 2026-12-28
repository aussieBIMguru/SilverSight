using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// People asleep who wake to a noise in their room (SleepersDef; MANSION, R49).
public sealed partial class GameSim
{
    /// <summary>What the screen says as one stirs, and as one wakes.</summary>
    public const string StirsMessage = "SOMEBODY STIRS", WokeMessage = "YOU WOKE THEM";

    private int[]? _sleepers;
    private float[] _waking = [];
    private bool[] _stirred = [], _woken = [];

    /// <summary>How near to waking a sleeper is, 0 to 1, by their place in the mission's list; 1 for one who has woken.</summary>
    public float WakingOf(int sleeper) => sleeper >= _waking.Length ? 0f : _woken[sleeper] ? 1f : _waking[sleeper];

    private void StepSleepers(float stepSeconds)
    {
        if (Level.Def.Mission?.Sleepers is not SleepersDef def || PlayerDead || Guards.AlarmOn)
        {
            // Once the bells are going nobody has to be told anything: they pull the covers up.
            _shotCarried = 0f;
            return;
        }

        if (_sleepers is null)
        {
            _sleepers = [.. def.Ids.Select(FigureNamed)];
            _waking = new float[_sleepers.Length];
            _stirred = new bool[_sleepers.Length];
            _woken = new bool[_sleepers.Length];
        }

        float speed = PlanSpeed;
        bool moves = Player.Grounded && speed >= SpeedCountsAsMoving;
        for (int i = 0; i < _sleepers.Length; i++)
        {
            if (_sleepers[i] < 0 || _woken[i])
            {
                continue;
            }

            FigureState body = Figures.States[_sleepers[i]];
            if (body.IsDown || body.Absent)
            {
                continue;
            }

            float far = Vector3.Distance(body.Position, Player.Position);
            bool near = Player.Room == body.Room;
            float seconds = !near || !moves ? 0f
                : Player.Crouched ? (far < def.CreepMetres ? def.CreepSeconds : 0f)
                : speed > Guards.Tuning.RunningAbove ? def.RunSeconds
                : far < def.WalkMetres ? def.WalkSeconds : 0f;
            _waking[i] = seconds > 0f ? _waking[i] + stepSeconds / seconds : MathF.Max(0f, _waking[i] - stepSeconds / def.SettleSeconds);
            if (_shotCarried > 0f && ((near && far < def.QuietShotMetres) || (_shotCarried > GiveAwayAboveMetres && far < _shotCarried * def.ShotShare)))
            {
                _waking[i] = 1f;
            }

            if (_waking[i] >= 1f)
            {
                Wake(i, body, def);
            }
            else if (_waking[i] >= 0.4f && !_stirred[i])
            {
                _stirred[i] = true;
                Messages.Add(StirsMessage);
                Events.Add(new SimEvent(SimEventKind.SleeperStirred, _sleepers[i], body.Position + Vector3.UnitY * 0.3f));
            }
            else if (_waking[i] <= 0f)
            {
                _stirred[i] = false;
            }
        }

        _shotCarried = 0f;
    }

    /// <summary>How far the player's last shot carried, in metres, until the sleepers have heard it.</summary>
    private float _shotCarried;

    private void Wake(int sleeper, FigureState body, SleepersDef def)
    {
        _woken[sleeper] = true;
        People.Wake(_sleepers![sleeper]);
        Messages.Add(WokeMessage);
        Events.Add(new SimEvent(SimEventKind.SleeperStirred, _sleepers[sleeper], body.Position + Vector3.UnitY * 0.3f, 1f));
        if (_floorsOff)
        {
            Guards.SendNearest(def.Brings, body.Position, body.Room);
        }
        else if (!Guards.AlarmOn)
        {
            Guards.RaiseAlarmAt(body.Position, body.Room, Events);
        }
    }

    private int FigureNamed(string id)
    {
        for (int i = 0; i < Level.Figures.Count; i++)
        {
            if (Level.Figures[i].Def.Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}