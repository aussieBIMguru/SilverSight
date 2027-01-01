using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// The alarm: a body found, the run for a button, raising and stopping it, and what it brings (R6): two
// waves of guards who were waiting out of sight, a fixed time apart, and then no more. Shutting the alarm
// off cancels a wave that hasn't set out. A button that has been shot out can't be used by anyone.
public sealed partial class Guards
{
    /// <summary>A bullet landing this close to an alarm button breaks it, in metres.</summary>
    public const float ButtonHitRadius = 0.3f;

    /// <summary>Bullets an alarm button takes before it blows up (Gavin, 23 Dec 2026). A blast near it does it in one.</summary>
    public const int ButtonShots = 3;

    private bool[] _buttonBroken = [];
    private int[] _buttonHits = [];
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

    /// <summary>Buttons whose wire has been cut somewhere else, as a bit each: whole to look at, and they ring nothing.</summary>
    private long _buttonsCut;

    private bool ButtonWorks(int slot) => !AlarmsQuiet && !_buttonBroken[slot] && (_buttonsCut & (1L << slot)) == 0;

    /// <summary>Whether pressing an alarm button would do nothing: shot out, or its wire cut. The index is the button's in the level.</summary>
    public bool IsAlarmButtonDead(int button)
    {
        int slot = Array.IndexOf(_alarmButtons, button);
        return slot >= 0 && !ButtonWorks(slot);
    }

    /// <summary>Cuts an alarm button's wire: nobody can ring from it again. The index is the button's in the level.</summary>
    public void CutAlarmButton(int button)
    {
        int slot = Array.IndexOf(_alarmButtons, button);
        _buttonsCut |= slot >= 0 ? 1L << slot : 0L;
    }

    /// <summary>Set by the sim: the place the next wave would step out of is in front of the player's eyes, so it waits.</summary>
    internal bool HoldWave { get; set; }

    /// <summary>How many bullets an alarm button has taken. The index is the button's in the level.</summary>
    public int AlarmButtonHits(int button)
    {
        int slot = Array.IndexOf(_alarmButtons, button);
        return slot >= 0 ? _buttonHits[slot] : 0;
    }

    /// <summary>
    /// A bullet has struck the world here. If it is on an alarm button that still works, the button takes
    /// the hit; at the third it is destroyed for good: nobody can raise the alarm from it, or shut it off
    /// there. Returns true if a button was hit.
    /// </summary>
    /// <param name="point">Where the bullet landed.</param>
    /// <param name="events">Where to report a hit, and the button breaking.</param>
    /// <param name="at">The button struck.</param>
    /// <param name="destroyed">True if this was the hit that finished it: the caller blows it up.</param>
    public bool HitAlarmButtonNear(Vector3 point, List<SimEvent> events, out Vector3 at, out bool destroyed)
    {
        destroyed = false;
        for (int i = 0; i < _alarmButtons.Length; i++)
        {
            at = _level.Def.Buttons[_alarmButtons[i]].Position;
            if (_buttonBroken[i] || Vector3.DistanceSquared(at, point) >= ButtonHitRadius * ButtonHitRadius)
            {
                continue;
            }

            _buttonHits[i]++;
            destroyed = _buttonHits[i] >= ButtonShots;
            if (destroyed)
            {
                _buttonBroken[i] = true;
                events.Add(new SimEvent(SimEventKind.AlarmButtonBroken, _alarmButtons[i], at));
            }
            else
            {
                events.Add(new SimEvent(SimEventKind.AlarmButtonHit, _alarmButtons[i], at, _buttonHits[i]));
            }

            return true;
        }

        at = default;
        return false;
    }

    /// <summary>The longest a wave waits for the player to look or move away, in seconds. A first guess.</summary>
    private const float WaveHeldMostSeconds = 12f;

    /// <summary>Counts down to the next wave while the alarm rings, and sends it.</summary>
    private void StepWaves(float stepSeconds, List<SimEvent> events)
    {
        if (!AlarmOn || _nextWave is 0 or > 2)
        {
            return;
        }

        _waveIn -= stepSeconds;
        if (_waveIn > 0f || (HoldWave && _waveIn > -WaveHeldMostSeconds))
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
            _figures.States[guard.Figure].Absent = false;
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

    /// <summary>How near a body he stops to kneel over it, in metres.</summary>
    private const float KneelByMetres = 1.3f;

    /// <summary>Seconds after which he gives up reaching a body, and reaching an alarm button.</summary>
    private const float CheckBodyMostSeconds = 20f;

    /// <inheritdoc cref="CheckBodyMostSeconds"/>
    private const float RunForAlarmMostSeconds = 60f;

    /// <summary>How far below a button its floor is, in metres: buttons are fixed at hand height.</summary>
    private const float ButtonHeight = 1.3f;

    /// <summary>He has seen a body, or someone asleep on the floor: shouts, and runs to it.</summary>
    private void StartCheckBody(int index)
    {
        GuardState guard = _guards[index];
        EndChat(index);
        guard.Alert = true;
        guard.Searches = true;
        guard.CheckLeft = Tuning.CheckBodySeconds;
        SetMind(index, GuardMind.CheckBody);
        Say(index, Pick(GuardLines.Body), shout: true);

        // It is the body he is shouting about, whatever he had on his mind before.
        guard.Interest = _figures.States[guard.FoundBody].Position;
        guard.InterestRoom = _figures.States[guard.FoundBody].Room;
        RaiseOthers(index, Cause.Body);
        if (!GoTo(index, _figures.States[guard.FoundBody].Position, Tuning.RunSpeed))
        {
            AfterTheBody(index);
        }
    }

    /// <summary>
    /// What a guard does once he has looked at a body: a long search for whoever did it, or, by the old
    /// rule, a run for the alarm.
    /// </summary>
    private void AfterTheBody(int index)
    {
        if (Tuning.BodyRaisesAlarm)
        {
            StartRunForAlarm(index);
            return;
        }

        GuardState guard = _guards[index];
        guard.FoundBody = -1;
        guard.Alert = true;
        guard.Searches = true;
        if (guard.InterestRoom < 0)
        {
            FigureState body = _figures.States[guard.Figure];
            guard.Interest = body.Position;
            guard.InterestRoom = body.Room;
        }

        StartSearch(index, Tuning.BodySearchPlaces);
    }

    private void ThinkCheckBody(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        Vector3 lying = _figures.States[guard.FoundBody].Position, mine = _figures.States[guard.Figure].Position;
        bool beside = Vector2.Distance(new Vector2(lying.X, lying.Z), new Vector2(mine.X, mine.Z)) < KneelByMetres;
        if (!beside && guard.MindSeconds < CheckBodyMostSeconds)
        {
            // Still on his way; or knocked off it (he ran from a grenade), in which case he sets off again.
            // A finished path is not the same as having arrived.
            if (!guard.Path.Done || GoTo(index, lying, Tuning.RunSpeed))
            {
                return;
            }
        }

        // Kneel over him for a moment, then go for the alarm.
        Halt(index);
        Face(index, lying);
        guard.Stance = ReactionClips.KneeRight;
        guard.CheckLeft -= stepSeconds;
        if (guard.CheckLeft <= 0f)
        {
            guard.Interest = lying;
            guard.InterestRoom = _figures.States[guard.FoundBody].Room;
            guard.FoundBody = -1;
            AfterTheBody(index);
        }
    }

    /// <summary>
    /// Runs for the nearest alarm button he can reach. Returns true if he has set off for one. With none, or
    /// the alarm already ringing, he searches instead, unless the caller has something better for him to do.
    /// </summary>
    /// <param name="index">Which guard.</param>
    /// <param name="searchIfNone">False to leave him doing what he was when there is no button to run for.</param>
    private bool StartRunForAlarm(int index, bool searchIfNone = true)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        guard.FoundBody = -1;
        guard.Alert = true;
        guard.AlarmButton = -1;
        if (!AlarmOn && !AlarmsOver)
        {
            // Nearest first, by the straight line; the first he can find a way to is the one.
            Span<bool> tried = stackalloc bool[_alarmStands.Length];
            for (int i = 0; i < tried.Length; i++)
            {
                tried[i] = !WorthRunningTo(guard, i);
            }

            for (int n = 0; n < _alarmStands.Length && guard.AlarmButton < 0; n++)
            {
                int nearest = -1;
                float best = float.MaxValue;
                for (int i = 0; i < _alarmStands.Length; i++)
                {
                    float distance = Vector3.DistanceSquared(_alarmStands[i], body.Position);
                    if (!tried[i] && distance < best)
                    {
                        best = distance;
                        nearest = i;
                    }
                }

                if (nearest < 0)
                {
                    break;
                }

                tried[nearest] = true;
                if (GoTo(index, _alarmStands[nearest], guard.Limping ? Tuning.LimpSpeed : Tuning.RunSpeed))
                {
                    guard.AlarmButton = nearest;
                    guard.DeadPresses = 0;
                    guard.PressIn = 0f;
                    SetMind(index, GuardMind.RunForAlarm);
                }
            }
        }

        if (guard.AlarmButton >= 0)
        {
            return true;
        }

        if (searchIfNone)
        {
            SearchForTheCause(index);
        }

        return false;
    }

    /// <summary>A man who knows the player is there, and has for long enough, leaves the others to it and goes for the alarm, unless one of them is on his way already.</summary>
    private void BreakOffForAlarm(int index, float after, float stepSeconds)
    {
        GuardState guard = _guards[index];
        guard.KnownFor = guard.HasSpotted ? guard.KnownFor + stepSeconds : 0f;
        if (guard.KnownFor < after || AlarmOn || guard.Mind is not (GuardMind.Spotted or GuardMind.Cover or GuardMind.Search))
        {
            return;
        }

        for (int i = 0; i < _guards.Length; i++)
        {
            if (_guards[i].Mind == GuardMind.RunForAlarm && !_figures.States[_guards[i].Figure].IsDown)
            {
                return;
            }
        }

        // With no way to a button he fights on, and thinks of it again as long after.
        guard.KnownFor = 0f;
        StartRunForAlarm(index, searchIfNone: false);
    }

    private void ThinkRunForAlarm(int index, float stepSeconds, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (!AlarmOn && guard.AlarmButton >= 0 && guard.MindSeconds < RunForAlarmMostSeconds)
        {
            Vector3 stand = _alarmStands[guard.AlarmButton];
            bool there = Vector2.Distance(new Vector2(body.Position.X, body.Position.Z), new Vector2(stand.X, stand.Z)) < AtPadMetres;
            if (!there)
            {
                // Still running; or knocked off his way (he ran from a grenade), in which case he sets off
                // again. The alarm is raised at the button, never from wherever his path happened to end.
                if (!guard.Path.Done || GoTo(index, stand, guard.Limping ? Tuning.LimpSpeed : Tuning.RunSpeed))
                {
                    return;
                }
            }
            else if (PressesInVain(index, stepSeconds, events))
            {
                return;
            }
            else if (ButtonWorks(guard.AlarmButton))
            {
                // A button shot out while he was on his way is no use to him.
                RaiseAlarm(_alarmButtons[guard.AlarmButton], events);
            }
        }

        // Raised, by him or by someone else on the way: now he looks for whoever caused it.
        guard.AlarmButton = -1;
        SearchForTheCause(index);
    }

    /// <summary>
    /// Searches where the trouble was: the body he found, the place he last saw or heard you. Only a guard
    /// with nothing to go on searches round where he stands.
    /// </summary>
    private void SearchForTheCause(int index)
    {
        GuardState guard = _guards[index];
        if (guard.InterestRoom < 0)
        {
            FigureState body = _figures.States[guard.Figure];
            guard.Interest = body.Position;
            guard.InterestRoom = body.Room;
        }

        StartSearch(index, Tuning.SearchPlaces);
    }

    /// <summary>True once there is nobody left who would answer an alarm (GameSim.Truce.cs): none is raised from then on, and nobody leaves a fight to run for one.</summary>
    internal bool AlarmsOver { get; set; }

    /// <summary>The alarm goes off: it rings, the beacons light, and every guard is on alert from now on.</summary>
    public void RaiseAlarm(int button, List<SimEvent> events)
    {
        ButtonDef def = _level.Def.Buttons[button];
        RaiseAlarmAt(def.Position with { Y = def.Position.Y - ButtonHeight }, _level.RoomIndex(def.Room), events, button);
    }

    /// <summary>
    /// The alarm goes off from somewhere that isn't a button: a camera that has seen enough. The waves run
    /// to that place unless a guard has seen where the player is.
    /// </summary>
    /// <param name="position">Where it was raised, at floor level.</param>
    /// <param name="room">The room that is in.</param>
    /// <param name="events">Where to report it.</param>
    /// <param name="button">The button pressed, or −1.</param>
    public void RaiseAlarmAt(Vector3 position, int room, List<SimEvent> events, int button = -1)
    {
        if (AlarmOn || AlarmsQuiet || AlarmsOver)
        {
            return;
        }

        AlarmOn = true;
        _state.AlarmOn = true;
        // Where it was raised is known before anyone is woken by it: a man got out of bed goes to look there.
        _alarmRaisedAt = position;
        _alarmRaisedRoom = room;
        AlarmEndsDisguiseAndSleep();

        // The first wave sets out in a moment; raised again after being shut off, the next one does.
        _nextWave = Math.Max(1, _nextWave);
        _waveIn = Tuning.WaveDelaySeconds;
        events.Add(new SimEvent(SimEventKind.AlarmRaised, button, position + Vector3.UnitY * ButtonHeight));
        for (int i = 0; i < _guards.Length; i++)
        {
            GuardState guard = _guards[i];
            if (!guard.Senseless && guard.Mind is not (GuardMind.Down or GuardMind.Reserve))
            {
                guard.Alert = true;
                CarryGunFor(i);
            }
        }
    }

    /// <summary>Shuts the alarm off. Guards who heard it stay alert.</summary>
    public void StopAlarm(List<SimEvent> events)
    {
        if (!AlarmOn)
        {
            return;
        }

        AlarmOn = false;
        _state.AlarmOn = false;
        events.Add(new SimEvent(SimEventKind.AlarmStopped, -1, default));
    }

    /// <summary>The alarm stand nearest a point that still works, or −1.</summary>
    private int NearestWorkingAlarm(Vector3 from, out float distance)
    {
        int nearest = -1;
        distance = float.MaxValue;
        for (int i = 0; i < _alarmStands.Length; i++)
        {
            float away = Vector3.Distance(_alarmStands[i], from);
            if ((ButtonWorks(i) || LooksWhole(i)) && away < distance)
            {
                distance = away;
                nearest = i;
            }
        }

        return nearest;
    }
}
