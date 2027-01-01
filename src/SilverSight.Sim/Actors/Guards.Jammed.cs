using System.Numerics;

namespace SilverSight.Sim.Actors;

// What a partner's interference does to the guards (R66): for a while they can't reach each other, can't ring for anybody, or have all
// turned to look at something else. Nobody is moved from his post by any of it.
public sealed partial class Guards
{
    private float _jammedLeft, _quietLeft;

    /// <summary>True while their radios are jammed: a shout or a shot brings nobody who isn't in the same room.</summary>
    public bool Jammed => _jammedLeft > 0f;

    /// <summary>True while no alarm can be raised, by a button or anything else.</summary>
    public bool AlarmsQuiet => _quietLeft > 0f;

    /// <summary>Whether the level has an alarm button anywhere.</summary>
    public bool HasAlarms => _alarmButtons.Length > 0;

    /// <summary>Jams their radios for so many seconds.</summary>
    public void Jam(float seconds) => _jammedLeft = MathF.Max(_jammedLeft, seconds);

    /// <summary>Silences every alarm for so many seconds, and stops one that is ringing. Whoever heard it stays alert.</summary>
    public void QuietAlarms(float seconds, List<Core.SimEvent> events)
    {
        _quietLeft = MathF.Max(_quietLeft, seconds);
        StopAlarm(events);
    }

    /// <summary>Seconds between one press of a dead button and the next, the fewest presses before he gives up, and how long he then leaves the alarms alone. First guesses.</summary>
    public const float PressAgainSeconds = 1.2f, LeavesAlarmsSeconds = 25f;

    /// <inheritdoc cref="PressAgainSeconds"/>
    public const int PressesAtLeast = 2;

    private float _deadLeft;

    /// <summary>
    /// Jams the alarms for so many seconds (FACTORY): as <see cref="QuietAlarms"/>, but nobody knows. Whoever would ring still runs to a button,
    /// finds it dead, presses it once or twice more, and then leaves the alarms alone for a while (Gavin, 1 Jan 2027).
    /// </summary>
    public void JamAlarms(float seconds, List<Core.SimEvent> events)
    {
        _deadLeft = MathF.Max(_deadLeft, seconds);
        QuietAlarms(seconds, events);
    }

    /// <summary>The alarms work again, before their time: whoever is still pressing one rings it.</summary>
    public void EndJam() => _deadLeft = _quietLeft = 0f;

    /// <summary>A button that rings nothing just now and looks as if it would.</summary>
    private bool LooksWhole(int slot) => _deadLeft > 0f && !_buttonBroken[slot] && (_buttonsCut & (1L << slot)) == 0;

    private bool WorthRunningTo(GuardState guard, int slot) => guard.LeavesAlarms <= 0f && (ButtonWorks(slot) || LooksWhole(slot));

    /// <summary>
    /// One step at a button that may be dead. True while he is still at it. Should the alarms come back before he has given up, his next press
    /// rings; so this is time bought, and not safety.
    /// </summary>
    private bool PressesInVain(int index, float stepSeconds, List<Core.SimEvent> events)
    {
        GuardState guard = _guards[index];
        guard.PressIn -= stepSeconds;
        if (guard.PressIn > 0f)
        {
            Halt(index);
            return true;
        }

        if (!LooksWhole(guard.AlarmButton))
        {
            return false;
        }

        int button = _alarmButtons[guard.AlarmButton], most = PressesAtLeast + index % 2;
        if (guard.DeadPresses >= most)
        {
            guard.LeavesAlarms = LeavesAlarmsSeconds;
            Say(index, Pick(GuardLines.AlarmGivenUp), shout: false);
            return false;
        }

        Halt(index);
        Face(index, _level.Def.Buttons[button].Position);
        events.Add(new Core.SimEvent(Core.SimEventKind.AlarmPressedDead, button, _level.Def.Buttons[button].Position));
        if (guard.DeadPresses++ == 0)
        {
            Say(index, Pick(GuardLines.AlarmDead), shout: false);
        }

        guard.PressIn = PressAgainSeconds;
        return true;
    }

    /// <summary>How many times longer a man staring at a noise takes to notice somebody beside him, and how near the line to it they must be for him to see them as well as ever, as a cosine (about 37°). First guesses.</summary>
    private const float DrawnTimeScale = 6f, DrawnConeCosine = 0.8f;

    /// <summary>Whether he is staring at a noise, and somebody stands well to the side of it.</summary>
    private static bool LooksPast(GuardState guard, Vector3 stands, Vector3 player)
    {
        if (guard.DrawnLeft <= 0f)
        {
            return false;
        }

        Vector2 to = new(player.X - stands.X, player.Z - stands.Z), noise = new(guard.DrawnTo.X - stands.X, guard.DrawnTo.Z - stands.Z);
        return Vector2.Dot(to, noise) < DrawnConeCosine * to.Length() * noise.Length();
    }

    private void StepJammed(float stepSeconds)
    {
        _jammedLeft = MathF.Max(0f, _jammedLeft - stepSeconds);
        _quietLeft = MathF.Max(0f, _quietLeft - stepSeconds);
        _deadLeft = MathF.Max(0f, _deadLeft - stepSeconds);
        foreach (GuardState guard in _guards)
        {
            guard.LeavesAlarms = MathF.Max(0f, guard.LeavesAlarms - stepSeconds);
        }
    }

    /// <summary>Whether somebody in one room can be reached by what is heard in another, as far as their radios go.</summary>
    private bool Reached(int room, int heardRoom) => !Jammed || room == heardRoom;

    /// <summary>A man with nothing on his mind, who would look round at a noise.</summary>
    private bool WouldTurn(int index, Vector3 at, float metres)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        return guard.Mind is GuardMind.Post or GuardMind.Patrol or GuardMind.Chat or GuardMind.Curious
            && !guard.Senseless && !guard.Posed && !guard.Seated && !body.IsDown && !body.Absent && !Frozen
            && Vector3.Distance(body.Position, at) <= metres
            && MathF.Abs(body.Position.Y - at.Y) < OwnFloorMetres + Tuning.EyeHeight;
    }

    /// <summary>How many men <see cref="TurnHeads"/> would turn.</summary>
    public int WouldTurnTo(Vector3 at, float metres)
    {
        int count = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            count += WouldTurn(i, at, metres) ? 1 : 0;
        }

        return count;
    }

    /// <summary>Whoever is near a place and has nothing on his mind stops, turns to it and looks for so many seconds. He doesn't go to it. Returns how many did.</summary>
    public int TurnHeads(Vector3 at, float metres, float seconds)
    {
        int count = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            if (!WouldTurn(i, at, metres))
            {
                continue;
            }

            GuardState guard = _guards[i];
            EndChat(i);
            Halt(i);
            SetMind(i, GuardMind.Post);
            guard.DrawnLeft = seconds;
            guard.DrawnTo = at;
            guard.Notice = MathF.Min(guard.Notice, Tuning.CuriousAt * CuriousEndsShare);
            if (count++ == 0)
            {
                Say(i, Pick(GuardLines.Curious), shout: false);
            }
        }

        return count;
    }

    /// <summary>One step of looking at it. Returns false once it is over, or once he has seen something that matters more.</summary>
    private bool ThinkDrawn(int index, float stepSeconds)
    {
        GuardState guard = _guards[index];
        if (guard.DrawnLeft <= 0f)
        {
            return false;
        }

        guard.DrawnLeft -= stepSeconds;
        if (guard.Notice >= Tuning.CuriousAt || guard.Mind != GuardMind.Post)
        {
            guard.DrawnLeft = 0f;
            return false;
        }

        Face(index, guard.DrawnTo);
        if (guard.DrawnLeft <= 0f)
        {
            // Back the way he was looking; and a man with a round sets off on it again.
            guard.Facing = false;
            if (_routes[index].Length > 0)
            {
                ArriveAtPost(index);
            }
            else
            {
                guard.FaceYaw = _level.Figures[guard.Figure].Def.YawDegrees * MathF.PI / 180f;
                guard.Facing = true;
            }
        }

        return true;
    }
}
