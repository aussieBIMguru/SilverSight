using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>A favour somebody is waiting for the player to do (<see cref="AskDef"/>).</summary>
/// <param name="Wants">What is wanted, in capitals.</param>
/// <param name="SecondsLeft">How long there is.</param>
/// <param name="Share">How much of the time is left, 0 to 1.</param>
/// <param name="Panel">Where it is done.</param>
public readonly record struct AskOut(string Wants, float SecondsLeft, float Share, Vector3 Panel);

/// <summary>What became of a favour asked of the player.</summary>
public enum AskState
{
    /// <summary>Not asked yet.</summary>
    Waiting,
    /// <summary>Asked, and the time is running.</summary>
    Out,
    /// <summary>Done in time.</summary>
    Done,
    /// <summary>Too late.</summary>
    Missed,
    /// <summary>Never asked at this clearance, or overtaken by what happened: it counts for nothing.</summary>
    Off,
}

// Favours asked of the player (AskedDef; COMMAND, R69).
public sealed partial class GameSim
{
    private AskState[]? _asks;
    private int[]? _askPanels;
    private double[]? _askFrom;
    private int _askNow = -1;
    private double _askEnds;

    /// <summary>The favour the player is wanted for now, or null.</summary>
    public AskOut? Ask { get; private set; }

    /// <summary>How many have been done, and how many missed.</summary>
    public int AsksDone { get; private set; }

    /// <inheritdoc cref="AsksDone"/>
    public int AsksMissed { get; private set; }

    /// <summary>How many were asked, and called off before they were done or too late: it costs nothing, and it isn't a favour done.</summary>
    public int AsksLeftUndone { get; private set; }

    /// <summary>What became of each, in the mission's order. Empty where nothing is asked.</summary>
    public IReadOnlyList<AskState> Asks => _asks ?? [];

    private static int By(int[] byClearance, int rank) => byClearance.Length == 0 ? 0 : byClearance[Math.Min(rank, byClearance.Length - 1)];

    private void StepAsked()
    {
        if (Level.Def.Mission?.Asked is not AskedDef def)
        {
            return;
        }

        if (_asks is null)
        {
            SetUpAsks(def);
        }

        if (PlayerDead)
        {
            Ask = null;
            return;
        }

        // Nobody goes on asking once it is over, nor once one too many has been missed.
        if ((def.Until is string until && Mission.StateOf(until) == ObjectiveState.Done) || Mission.StateOf(def.Objective) == ObjectiveState.Failed)
        {
            CallOffTheRest(def);
            return;
        }

        NoteWhenAsksMayBegin(def);
        if (_askNow < 0)
        {
            AskNext(def);
        }

        if (_askNow >= 0)
        {
            StepTheAsk(def, def.Asks[_askNow]);
        }
    }

    private void SetUpAsks(AskedDef def)
    {
        _asks = new AskState[def.Asks.Length];
        _askFrom = new double[def.Asks.Length];
        Array.Fill(_askFrom, double.NaN);
        _askPanels = new int[def.Asks.Length];
        for (int i = 0; i < def.Asks.Length; i++)
        {
            _askPanels[i] = DeviceNamed(def.Asks[i].Panel);
            _asks[i] = Mission.RankOf(def.Asks[i].From) > Mission.Rank || _askPanels[i] < 0 ? AskState.Off : AskState.Waiting;
            if (_askPanels[i] >= 0)
            {
                Devices.Status[_askPanels[i]].Call = PanelCall.Asleep;
            }
        }
    }

    private void NoteWhenAsksMayBegin(AskedDef def)
    {
        for (int i = 0; i < def.Asks.Length; i++)
        {
            if (double.IsNaN(_askFrom![i]) && (def.Asks[i].After is not string after || Mission.StateOf(after) == ObjectiveState.Done))
            {
                _askFrom[i] = Seconds + def.Asks[i].AfterSeconds;
            }
        }
    }

    /// <summary>
    /// The first that may be asked where the player stands now, or −1. Now, and not earlier: a call held up by somebody else's talk was
    /// made when its panel was rooms behind, and the vents' when it was three metres up a wall (R69's review).
    /// </summary>
    private int AskDueHere(AskedDef def)
    {
        for (int i = 0; i < def.Asks.Length; i++)
        {
            // Not yet a number compares as never.
            float[] box = def.Asks[i].Box;
            if (_asks![i] == AskState.Waiting && Seconds >= _askFrom![i]
                && Player.Position.X >= box[0] && Player.Position.Z >= box[1] && Player.Position.X <= box[2] && Player.Position.Z <= box[3])
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Whether the favour done at a panel has been dealt with, one way or another: done, missed, or not to be asked.</summary>
    private bool AskSettled(string panel)
    {
        AskDef[] asks = Level.Def.Mission?.Asked?.Asks ?? [];
        int index = Array.FindIndex(asks, ask => ask.Panel == panel);
        return index < 0 || (_asks is not null && _asks[index] is not (AskState.Waiting or AskState.Out));
    }

    /// <summary>One at a time, and never across somebody who is speaking: the clock starts with the words.</summary>
    private void AskNext(AskedDef def)
    {
        if (Seconds < _airClearAt || _radioWaiting is { Count: > 0 })
        {
            return;
        }

        int next = AskDueHere(def);
        if (next < 0)
        {
            return;
        }

        _asks![next] = AskState.Out;
        _askNow = next;
        _askEnds = Seconds + Of(def.Seconds);
        Devices.Status[_askPanels![next]].Call = PanelCall.Wanted;
        SayInTurn(def.Asks[next].Call);
    }

    private void StepTheAsk(AskedDef def, AskDef ask)
    {
        int panel = _askPanels![_askNow];
        float left = (float)(_askEnds - Seconds);
        if (Devices.Status[panel].Opened)
        {
            AsksDone++;
            EndTheAsk(AskState.Done);
            SayInTurn(ask.Thanks);
            SettleAsks(def);
        }
        else if (left <= 0f)
        {
            AsksMissed++;
            EndTheAsk(AskState.Missed);
            SayInTurn(ask.Missed);
            if (AsksMissed > By(def.MayMiss, Mission.Rank))
            {
                Mission.FailByClock(this, def.Objective, def.Why);
            }

            SettleAsks(def);
        }
        else
        {
            Ask = new AskOut(ask.Wants, left, left / Of(def.Seconds), Level.Def.Devices[panel].Position);
        }
    }

    private void EndTheAsk(AskState how)
    {
        _asks![_askNow] = how;
        Devices.Status[_askPanels![_askNow]].Call = how == AskState.Done ? PanelCall.Answered : PanelCall.Asleep;
        _askNow = -1;
        Ask = null;
    }

    /// <summary>Done when there is nothing left to be asked.</summary>
    private void SettleAsks(AskedDef def)
    {
        if (Array.IndexOf(_asks!, AskState.Waiting) < 0 && Array.IndexOf(_asks!, AskState.Out) < 0)
        {
            _heldOutByScene.Add(def.Objective);
        }
    }

    private void CallOffTheRest(AskedDef def)
    {
        if (_askNow >= 0)
        {
            AsksLeftUndone++;
            EndTheAsk(AskState.Off);
        }

        for (int i = 0; i < _asks!.Length; i++)
        {
            _asks[i] = _asks[i] == AskState.Waiting ? AskState.Off : _asks[i];
        }

        SettleAsks(def);
    }

    /// <summary>Puts a line on the air to take its turn with the rest.</summary>
    private void SayInTurn(string line)
    {
        if (line.Length > 0)
        {
            Messages.Add(Mission.RadioPrefix + line.ToUpperInvariant());
        }
    }
}
