using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Things that are taken away or brought in when an objective is done (MissionDef.Changes; FREIGHTER's
// boat in its davits and then on the water, its gangway hauled up and then down, its mast standing and then not).
public sealed partial class GameSim
{
    private bool[]? _changed;

    /// <summary>How many of the mission's changes have happened so far.</summary>
    public int ChangesMade { get; private set; }

    private void StepChanges()
    {
        SceneChangeDef[] changes = Level.Def.Mission?.Changes ?? [];
        if (changes.Length == 0)
        {
            return;
        }

        if (_changed is null)
        {
            // What a change brings in is not there until it has happened.
            _changed = new bool[changes.Length];
            foreach (SceneChangeDef change in changes)
            {
                SetGone(change.Shows, gone: true);
            }
        }

        for (int i = 0; i < changes.Length; i++)
        {
            SceneChangeDef change = changes[i];
            if (_changed[i] || (Mission.StateOf(change.After) != ObjectiveState.Done && !IsGone(change.WhenGone)))
            {
                continue;
            }

            _changed[i] = true;
            ChangesMade++;
            SetGone(change.Hides, gone: true);
            SetGone(change.Shows, gone: false);
            if (change.Message.Length > 0)
            {
                Messages.Add(change.Message);
            }
        }
    }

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
            for (int i = 0; i < Level.Props.Count; i++)
            {
                if (Level.Props[i].Def.Id == id)
                {
                    State.PropGone[i] = gone;
                }
            }
        }
    }
}
