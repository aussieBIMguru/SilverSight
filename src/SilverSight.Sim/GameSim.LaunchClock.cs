using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Clocks a mission is played against (ClockDef; COUNTDOWN). Each counts down from its start, is added to
// as things are done, is stopped by one objective and fails another if it runs out. The one with least
// left is what the top of the screen counts (see Waiting, in GameSim.Countdown.cs, which is about doors
// and fuses and reads this first).
public sealed partial class GameSim
{
    /// <summary>Where one of the mission's clocks stands.</summary>
    public enum ClockPhase
    {
        /// <summary>Not started: it waits for an objective, or this clearance has no such clock.</summary>
        Waiting,
        /// <summary>Counting down.</summary>
        Running,
        /// <summary>Stopped in time, for good.</summary>
        Stopped,
        /// <summary>It ran out.</summary>
        RanOut,
    }

    private float[]? _clockLeft;
    private double[]? _clockBegan, _clockDue;
    private ClockPhase[]? _clockPhase;
    private bool[][]? _clockAdded;
    private int[]? _clockWarned;

    /// <summary>How many times a clock that kills (<see cref="ClockDef.Kills"/>) has run out on the player.</summary>
    public int ClockDeaths { get; private set; }

    /// <summary>How far the blast reaches that takes the player when such a clock runs out, in metres: it is the whole place going.</summary>
    public const float ClockBlastMetres = 14f;

    /// <summary>How many times time has been added to any clock so far.</summary>
    public int ClockAdds { get; private set; }

    /// <summary>Where the clock with an id stands; <see cref="ClockPhase.Waiting"/> if the mission has none of that name.</summary>
    public ClockPhase ClockPhaseOf(string id) => ClockIndex(id) is >= 0 and int clock && _clockPhase is not null ? _clockPhase[clock] : ClockPhase.Waiting;

    /// <summary>The seconds left on the clock with an id: what it stopped at once stopped, 0 once run out or if there is none.</summary>
    public float ClockLeft(string id) => ClockIndex(id) is >= 0 and int clock && _clockLeft is not null ? MathF.Max(0f, _clockLeft[clock]) : 0f;

    /// <summary>The running clock with the least time left, for the screen to count down; null when none is running.</summary>
    public Countdown? ClockShown
    {
        get
        {
            ClockDef[] clocks = Level.Def.Mission?.Clocks ?? [];
            int least = -1;
            for (int i = 0; _clockPhase is not null && i < clocks.Length; i++)
            {
                if (_clockPhase[i] == ClockPhase.Running && (least < 0 || _clockLeft![i] < _clockLeft[least]))
                {
                    least = i;
                }
            }

            return least >= 0 ? new Countdown(clocks[least].Label, MathF.Max(0f, _clockLeft![least])) : null;
        }
    }

    // When the mission ends for a clock that has run out, and what it says of why.
    private double _failsAt = double.MaxValue;
    private string _failsFor = string.Empty;

    /// <summary>Seconds before a clock with a <see cref="ClockDef.Taunt"/> runs out from which the loudspeakers' man holds his tongue: longer than any line of his. A first guess.</summary>
    public const float TauntHushSeconds = 10f;

    /// <summary>Whether the man on the loudspeakers is saving his breath for a clock about to run out, or has had his last word on one that did.</summary>
    private bool TauntHush()
    {
        ClockDef[] clocks = Level.Def.Mission?.Clocks ?? [];
        for (int i = 0; _clockPhase is not null && i < clocks.Length; i++)
        {
            if (clocks[i].Taunt.Length > 0 && (_clockPhase[i] == ClockPhase.RanOut || (_clockPhase[i] == ClockPhase.Running && _clockLeft![i] < TauntHushSeconds)))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a clock with last words of its own (<see cref="RadioCueDef.WhenClockOut"/>) has run out: all that is left is to hear them.</summary>
    public bool LastWordsBeingSaid
    {
        get
        {
            RadioCueDef[] cues = _failsAt < double.MaxValue ? Level.Def.Mission?.Cues ?? [] : [];
            for (int i = 0; i < cues.Length; i++)
            {
                if (cues[i].WhenClockOut is string clock && ClockPhaseOf(clock) == ClockPhase.RanOut)
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>Seconds after the last of a clock's last words has been said that the mission is lost. A first guess.</summary>
    private const float LastWordsBreathSeconds = 2f;

    private bool _lastWordsBegun;

    /// <summary>
    /// Whether a clock's last words may be said now. Whatever was waiting to be said is dropped as they begin, once, and whoever is speaking is
    /// cut in on; after that each waits for the one before it to have been heard. (They used to clear the air each time, and so lost the first of themselves.)
    /// </summary>
    private bool LastWordsMayBeSaid()
    {
        if (!_lastWordsBegun)
        {
            _lastWordsBegun = true;
            _radioWaiting?.Clear();
            _airClearAt = Math.Min(_airClearAt, Math.Max(Seconds, _cutInAt));
        }

        return _radioWaiting is not { Count: > 0 };
    }

    private int ClockIndex(string id)
    {
        ClockDef[] clocks = Level.Def.Mission?.Clocks ?? [];
        for (int i = 0; i < clocks.Length; i++)
        {
            if (clocks[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private void StepClocks(float stepSeconds)
    {
        ClockDef[] clocks = Level.Def.Mission?.Clocks ?? [];
        if (PlayerDead || Mission.Outcome != MissionOutcome.Playing)
        {
            return;
        }

        // A clock's doing, or the loss of a partner (GameSim.Partner.cs).
        if (Seconds >= _failsAt)
        {
            Mission.EndFailed(_failsFor);
            return;
        }

        if (clocks.Length == 0)
        {
            return;
        }

        if (_clockLeft is null)
        {
            _clockLeft = new float[clocks.Length];
            _clockBegan = new double[clocks.Length];
            _clockPhase = new ClockPhase[clocks.Length];
            _clockWarned = new int[clocks.Length];
            _clockAdded = new bool[clocks.Length][];
            for (int i = 0; i < clocks.Length; i++)
            {
                _clockAdded[i] = new bool[clocks[i].Adds.Length];
            }
        }

        for (int i = 0; i < clocks.Length; i++)
        {
            ClockDef clock = clocks[i];
            if (_clockPhase![i] == ClockPhase.Waiting)
            {
                float start = clock.StartFor(Mission.Rank);
                if (start <= 0f || (clock.After is string after && Mission.StateOf(after) != ObjectiveState.Done))
                {
                    continue;
                }

                if (clock.AfterSeconds > 0f)
                {
                    _clockDue ??= new double[clocks.Length];
                    _clockDue[i] = _clockDue[i] > 0.0 ? _clockDue[i] : Seconds + clock.AfterSeconds;
                    if (Seconds < _clockDue[i] - 1e-3)
                    {
                        continue;
                    }
                }

                _clockPhase[i] = ClockPhase.Running;
                _clockLeft[i] = start;
                _clockBegan![i] = Seconds - stepSeconds;

                // A warning at or above what it starts with is not one: a clock of a minute does not say
                // "one minute" in the same breath as it starts.
                while (_clockWarned![i] < clock.WarnAt.Length && clock.WarnAt[_clockWarned[i]] >= start)
                {
                    _clockWarned[i]++;
                }

                Events.Add(new SimEvent(SimEventKind.ClockStarted, i, Player.Position, start));
                if (clock.StartMessage.Length > 0)
                {
                    Messages.Add(clock.StartMessage);
                }

                if (clock.StartLine(Mission.Rank) is { Length: > 0 } said)
                {
                    Messages.Add(Mission.SpeakerPrefix + said.ToUpperInvariant());
                }
            }

            if (_clockPhase[i] != ClockPhase.Running)
            {
                continue;
            }

            // Whatever buys time is counted before the clock is, and what stops it before either: the
            // last terminal worked on the last second is in time.
            if (clock.Stops is string stops && Mission.StateOf(stops) == ObjectiveState.Done)
            {
                _clockPhase[i] = ClockPhase.Stopped;
                Events.Add(new SimEvent(SimEventKind.ClockStopped, i, Player.Position, _clockLeft[i]));
                if (clock.StopMessage.Length > 0)
                {
                    Messages.Add(clock.StopMessage);
                }

                continue;
            }

            for (int a = 0; a < clock.Adds.Length; a++)
            {
                ClockAddDef add = clock.Adds[a];
                bool due = add.After is string done ? Mission.StateOf(done) == ObjectiveState.Done : Seconds - _clockBegan![i] >= add.AtSeconds;
                if (_clockAdded![i][a] || !due)
                {
                    continue;
                }

                _clockAdded[i][a] = true;
                // No more can be banked than the clock allows: what is bought past that is lost. Nothing
                // already on the clock is taken off it, and a gift (OverMost) is added whole.
                float seconds = ClockDef.Pick(add.Seconds, Mission.Rank), before = _clockLeft[i];
                _clockLeft[i] += seconds;
                if (!add.OverMost && clock.MostFor(Mission.Rank) is > 0f and float most)
                {
                    _clockLeft[i] = MathF.Max(before, MathF.Min(_clockLeft[i], most));
                    seconds = _clockLeft[i] - before;
                }

                ClockAdds++;
                Events.Add(new SimEvent(SimEventKind.ClockAdded, i, Player.Position, seconds));
                if (add.Radio.Length > 0)
                {
                    Messages.Add(Mission.RadioPrefix + add.Radio.ToUpperInvariant());
                }

                if (add.Message.Length > 0)
                {
                    Messages.Add(add.Message);
                }

                // Time bought puts the warnings back: they are said again on the way down.
                while (_clockWarned![i] > 0 && _clockLeft[i] > clock.WarnAt[_clockWarned[i] - 1])
                {
                    _clockWarned[i]--;
                }
            }

            // Stood still while the player is in no position to do anything about it (GameSim.Ramp.cs).
            _clockLeft[i] -= _clockHeld ? 0f : stepSeconds;
            if (_clockWarned![i] < clock.WarnAt.Length && _clockLeft[i] <= clock.WarnAt[_clockWarned[i]])
            {
                // Only the nearest warning is said, when several are passed at once.
                while (_clockWarned[i] < clock.WarnAt.Length && _clockLeft[i] <= clock.WarnAt[_clockWarned[i]])
                {
                    _clockWarned[i]++;
                }

                // Aloud, in the place's own voice, where the clock has one; on screen as a line if not.
                float warned = clock.WarnAt[_clockWarned[i] - 1];
                Messages.Add(clock.WarnLine(warned) is { Length: > 0 } aloud ? Mission.SpeakerPrefix + aloud.ToUpperInvariant() : $"{clock.Label}: {warned:0} SECONDS");
            }

            // On the very step it reaches nothing the mission has still to judge what was finished in it: a last dose given then is in time.
            if (_clockLeft[i] > stepSeconds * -0.5f)
            {
                continue;
            }

            _clockLeft[i] = 0f;
            _clockPhase[i] = ClockPhase.RanOut;
            if (clock.RiseSeconds > 0f)
            {
                // Seen to go: it climbs, faster and faster, and is gone when it is out of the top.
                MoveProps(clock.Gone, clock.RisePull, clock.RiseSeconds, thenGone: true);
            }

            for (int prop = 0; clock.RiseSeconds <= 0f && prop < Level.Props.Count; prop++)
            {
                if (Array.IndexOf(clock.Gone, Level.Props[prop].Def.Id) >= 0)
                {
                    State.PropGone[prop] = true;
                }
            }

            Events.Add(new SimEvent(SimEventKind.ClockRanOut, i, Player.Position));
            Mission.FailByClock(this, clock.Fails, clock.Why);
            if (clock.Taunt.Length > 0 && Level.Def.Mission?.Tannoy is TannoyDef tannoy && FigureIndex(tannoy.Who) is >= 0 and int who && Figures.States[who].IsAlive)
            {
                TannoyLast = clock.Taunt;
                SayOverSpeakers(who, clock.Taunt);
            }

            if (clock.EndsAfterSeconds > 0f)
            {
                (_failsAt, _failsFor) = (Seconds + clock.EndsAfterSeconds, clock.Why);
                if (LastWordsBeingSaid)
                {
                    // All the screen says until they have been said: what the mission failed for is told when it is over.
                    Messages.Add(clock.Why);
                }
            }

            if (clock.Kills)
            {
                // The place goes up with whoever is still in it (R36). R31 let the player walk on so
                // that the reason stayed on screen; here the reason is the last thing the screen says.
                // Killed first and blown up after: the blast alone would do it without a word said.
                ClockDeaths++;
                KillPlayer(clock.Why, System.Numerics.Vector3.UnitY, DeathCauses.Blast);
                Explode(Player.Position + System.Numerics.Vector3.UnitY * 0.6f, ClockBlastMetres, CertainDeath);
            }
        }
    }
}
