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
    private bool[]? _askDue;
    private int _askNow = -1;
    private double _askEnds;

    /// <summary>The favour the player is wanted for now, or null.</summary>
    public AskOut? Ask { get; private set; }

    /// <summary>How many have been done, and how many missed.</summary>
    public int AsksDone { get; private set; }

    /// <inheritdoc cref="AsksDone"/>
    public int AsksMissed { get; private set; }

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

        if (def.Until is string until && Mission.StateOf(until) == ObjectiveState.Done)
        {
            CallOffTheRest(def);
            return;
        }

        NoteWhereAsksAreDue(def);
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
        _askDue = new bool[def.Asks.Length];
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

    /// <summary>Kept from the moment the player comes by, so that a call held up by somebody else's talk is still made.</summary>
    private void NoteWhereAsksAreDue(AskedDef def)
    {
        for (int i = 0; i < def.Asks.Length; i++)
        {
            float[] box = def.Asks[i].Box;
            _askDue![i] |= _asks![i] == AskState.Waiting && (def.Asks[i].After is not string after || Mission.StateOf(after) == ObjectiveState.Done)
                && Player.Position.X >= box[0] && Player.Position.Z >= box[1] && Player.Position.X <= box[2] && Player.Position.Z <= box[3];
        }
    }

    /// <summary>One at a time, and never across somebody who is speaking: the clock starts with the words.</summary>
    private void AskNext(AskedDef def)
    {
        if (Seconds < _airClearAt || _radioWaiting is { Count: > 0 })
        {
            return;
        }

        int next = Array.IndexOf(_askDue!, true);
        if (next < 0)
        {
            return;
        }

        _askDue![next] = false;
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
