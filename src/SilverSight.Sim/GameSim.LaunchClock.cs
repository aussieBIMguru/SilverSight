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
    private double[]? _clockBegan;
    private ClockPhase[]? _clockPhase;
    private bool[][]? _clockAdded;
    private int[]? _clockWarned;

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
        if (clocks.Length == 0 || PlayerDead || Mission.Outcome != MissionOutcome.Playing)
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

                _clockPhase[i] = ClockPhase.Running;
                _clockLeft[i] = start;
                _clockBegan![i] = Seconds - stepSeconds;
                Events.Add(new SimEvent(SimEventKind.ClockStarted, i, Player.Position, start));
                if (clock.StartMessage.Length > 0)
                {
                    Messages.Add(clock.StartMessage);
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
                float seconds = ClockDef.Pick(add.Seconds, Mission.Rank);
                _clockLeft[i] += seconds;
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

            _clockLeft[i] -= stepSeconds;
            if (_clockWarned![i] < clock.WarnAt.Length && _clockLeft[i] <= clock.WarnAt[_clockWarned[i]])
            {
                // Only the nearest warning is said, when several are passed at once.
                while (_clockWarned[i] < clock.WarnAt.Length && _clockLeft[i] <= clock.WarnAt[_clockWarned[i]])
                {
                    _clockWarned[i]++;
                }

                Messages.Add($"{clock.Label}: {clock.WarnAt[_clockWarned[i] - 1]:0} SECONDS");
            }

            if (_clockLeft[i] > 0f)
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
        }
    }
}
