using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Things that are taken away or brought in when an objective is done (MissionDef.Changes; FREIGHTER's
// boat in its davits and then on the water, its gangway hauled up and then down, its mast standing and then not).
// A change may take time (R34): what it moves travels first, and what it hides and shows waits for that.
public sealed partial class GameSim
{
    private bool[]? _changed;
    private float[]? _changeBegan;

    /// <summary>How many of the mission's changes have happened so far: for one that takes time, once its travel is over.</summary>
    public int ChangesMade { get; private set; }

    /// <summary>How many of the mission's changes are under way just now: begun, with something still travelling.</summary>
    public int ChangesUnderWay { get; private set; }

    private void StepChanges()
    {
        SceneChangeDef[] changes = Level.Def.Mission?.Changes ?? [];
        if (changes.Length == 0)
        {
            return;
        }

        if (_changed is null || _changeBegan is null)
        {
            // What a change brings in is not there until it has happened.
            _changed = new bool[changes.Length];
            _changeBegan = new float[changes.Length];
            Array.Fill(_changeBegan, -1f);
            foreach (SceneChangeDef change in changes)
            {
                SetGone(change.Shows, gone: true);
            }
        }

        for (int i = 0; i < changes.Length; i++)
        {
            SceneChangeDef change = changes[i];
            if (_changed[i])
            {
                continue;
            }

            if (_changeBegan[i] < 0f)
            {
                if (!ChangeIsDue(i, change) && !IsGone(change.WhenGone) && !DeviceWorked(change.WhenWorked))
                {
                    continue;
                }

                _changeBegan[i] = (float)Seconds;
                ChangesUnderWay++;
                if (change.Rumble > 0f)
                {
                    Events.Add(new SimEvent(SimEventKind.Rumble, -1, Player.Position, change.Rumble));
                }
            }

            // What travels is drawn part of the way there, and the rest waits for it to arrive.
            float gone = (float)Seconds - _changeBegan[i];
            Shift(change.Moves, change.Travel * change.TravelShare(gone));
            if (change.Moves.Length > 0 && gone < change.TravelSeconds)
            {
                continue;
            }

            _changed[i] = true;
            ChangesMade++;
            ChangesUnderWay--;
            SetGone(change.Hides, gone: true);
            SetGone(change.Shows, gone: false);
            bool lostAny = false;
            foreach (string lost in change.Loses)
            {
                lostAny |= !IsTaken(lost);
                Devices.WithholdItem(lost);
            }

            foreach (string ruined in change.Ruins)
            {
                Devices.Ruin(ruined);
            }

            if (lostAny && change.LosesMessage.Length > 0)
            {
                Messages.Add(change.LosesMessage);
            }

            if (change.Message.Length > 0)
            {
                Messages.Add(change.Message);
            }
        }
    }

    /// <summary>Whether a change's objective has been done, or enough of its devices have, for as long as the change waits.</summary>
    private bool ChangeIsDue(int index, SceneChangeDef change)
    {
        if (change.AfterCount <= 0)
        {
            return ObjectiveDoneFor(change.After, change.AfterSeconds) || (change.WhenClockOut is string clock && ClockOutFor(clock, change.AfterSeconds));
        }

        if (!HasReached(change.After, change.AfterCount))
        {
            return false;
        }

        // Counted from the step it was first seen to be enough.
        _changeReached ??= new double[Level.Def.Mission!.Changes.Length];
        _changeReached[index] = _changeReached[index] > 0.0 ? _changeReached[index] : Math.Max(Seconds, 1e-3);
        return Seconds - _changeReached[index] >= change.AfterSeconds;
    }

    private double[]? _changeReached;

    /// <summary>Whether a prop, by id, is gone. Null, or a name the level has no prop for, is not.</summary>
    private bool IsGone(string? prop)
    {
        for (int i = 0; prop is not null && i < Level.Props.Count; i++)
        {
            if (Level.Props[i].Def.Id == prop)
            {
                return State.PropGone[i];
            }
        }

        return false;
    }

    /// <summary>Takes away, or puts back, each prop of a list by its id. A name the level has no prop for is passed over.</summary>
    private void SetGone(string[] props, bool gone)
    {
        foreach (string id in props)
        {
            foreach (int prop in PropsCalled(id))
            {
                State.PropGone[prop] = gone;
            }
        }
    }

    private Dictionary<string, int[]>? _propsCalled;

    /// <summary>
    /// The places in the level's list of every prop of an id. Kept: a change that moves a hundred of them did it by looking through
    /// three thousand for each, sixty times a second.
    /// </summary>
    private int[] PropsCalled(string id)
    {
        _propsCalled ??= Enumerable.Range(0, Level.Props.Count).GroupBy(prop => Level.Props[prop].Def.Id).ToDictionary(group => group.Key, group => group.ToArray());
        return _propsCalled.TryGetValue(id, out int[]? found) ? found : [];
    }

    /// <summary>Draws each prop of a list, by its id, this far from its own place.</summary>
    private void Shift(string[] props, Vector3 by)
    {
        if (props.Length == 0)
        {
            return;
        }

        foreach (string id in props)
        {
            foreach (int prop in PropsCalled(id))
            {
                State.PropShift[prop] = by;
            }
        }
    }
}
