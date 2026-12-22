using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// What the alarm brings (R6): two waves of guards who were waiting out of sight, a fixed time apart, and
// then no more. Shutting the alarm off cancels a wave that hasn't set out. A button that has been shot out
// can't be used by anyone.
public sealed partial class Guards
{
    /// <summary>A bullet landing this close to an alarm button breaks it, in metres.</summary>
    public const float ButtonHitRadius = 0.3f;

    private bool[] _buttonBroken = [];
    private int _nextWave;
    private float _waveIn;
    private Vector3 _alarmRaisedAt;
    private int _alarmRaisedRoom = -1;

    /// <summary>Which wave sets out next: 1 or 2, or 3 once both have gone. 0 before the alarm has ever rung.</summary>
    public int NextWave => _nextWave;

    /// <summary>Whether an alarm button has been shot out. The index is the button's in the level.</summary>
    public bool IsAlarmButtonBroken(int button)
    {
        int slot = Array.IndexOf(_alarmButtons, button);
        return slot >= 0 && _buttonBroken[slot];
    }

    /// <summary>
    /// A bullet has struck the world here. If it is on an alarm button, the button is broken for good:
    /// nobody can raise the alarm from it, or shut it off there. Returns true if one broke.
    /// </summary>
    public bool BreakAlarmButtonNear(Vector3 point, List<SimEvent> events)
    {
        for (int i = 0; i < _alarmButtons.Length; i++)
        {
            Vector3 at = _level.Def.Buttons[_alarmButtons[i]].Position;
            if (!_buttonBroken[i] && Vector3.DistanceSquared(at, point) < ButtonHitRadius * ButtonHitRadius)
            {
                _buttonBroken[i] = true;
                events.Add(new SimEvent(SimEventKind.AlarmButtonBroken, _alarmButtons[i], at));
                return true;
            }
        }

        return false;
    }

    /// <summary>Counts down to the next wave while the alarm rings, and sends it.</summary>
    private void StepWaves(float stepSeconds, List<SimEvent> events)
    {
        if (!AlarmOn || _nextWave is 0 or > 2)
        {
            return;
        }

        _waveIn -= stepSeconds;
        if (_waveIn > 0f)
        {
            return;
        }

        ReleaseWave(_nextWave, events);
        _nextWave++;
        _waveIn = Tuning.WaveGapSeconds;
    }

    /// <summary>
    /// A wave sets out: up to the difficulty's number of the guards held in reserve for it. They run to where
    /// the player was last seen, or to the button that was pressed if nobody has seen them.
    /// </summary>
    private void ReleaseWave(int wave, List<SimEvent> events)
    {
        int sent = 0;
        bool known = _lastKnownRoom >= 0;
        for (int i = 0; i < _guards.Length && sent < Tuning.WaveSize; i++)
        {
            GuardState guard = _guards[i];
            if (guard.Wave != wave || guard.Mind != GuardMind.Reserve || _figures.States[guard.Figure].IsDown)
            {
                continue;
            }

            sent++;
            guard.Alert = true;
            guard.Searches = true;
            guard.Notice = Suspicious;
            guard.Interest = known ? _lastKnownPlayer : _alarmRaisedAt;
            guard.InterestRoom = known ? _lastKnownRoom : _alarmRaisedRoom;
            guard.Mind = GuardMind.Post;
            SetMind(i, GuardMind.Investigate);
            if (!GoTo(i, guard.Interest, Tuning.RunSpeed))
            {
                StartSearch(i, Tuning.SearchPlaces);
            }
        }

        if (sent > 0)
        {
            events.Add(new SimEvent(SimEventKind.WaveSetOut, -1, _alarmRaisedAt, sent, Detail: wave));
        }
    }

    /// <summary>The alarm stand nearest a point that still works, or −1.</summary>
    private int NearestWorkingAlarm(Vector3 from, out float distance)
    {
        int nearest = -1;
        distance = float.MaxValue;
        for (int i = 0; i < _alarmStands.Length; i++)
        {
            float away = Vector3.Distance(_alarmStands[i], from);
            if (!_buttonBroken[i] && away < distance)
            {
                distance = away;
                nearest = i;
            }
        }

        return nearest;
    }
}
