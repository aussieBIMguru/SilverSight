using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// A man who only watches (GuardDef.Watcher; TRIAL's Pemberton, R47): he sees and hears as any guard does while a
// test is on, and all that comes of being seen is that whoever set it is told.
public sealed partial class Guards
{
    /// <summary>Whether a watcher has been sure of the player since he was last set to watch.</summary>
    internal bool WatcherSaw(string id) => WatcherOf(id) is GuardState watcher && watcher.SawPlayer;

    /// <summary>Sets a watcher to watch, or lets him go back to walking about.</summary>
    internal void SetWatching(string id, bool on)
    {
        int index = Array.FindIndex(_guards, guard => guard.Id == id);
        if (index < 0 || _figures.States[_guards[index].Figure].IsDown)
        {
            return;
        }

        GuardState guard = _guards[index];
        guard.Performing = !on;
        guard.SawPlayer = false;
        guard.Notice = 0f;
        guard.Alert = guard.Wary = guard.HasSpotted = guard.SeesPlayer = guard.Searches = false;
        ReturnToPost(index);
    }

    /// <summary>He stops where he is and waves, with the arm he has.</summary>
    internal void Wave(string id, float seconds)
    {
        int index = Array.FindIndex(_guards, guard => guard.Id == id);
        if (index < 0 || _figures.States[_guards[index].Figure].IsDown || _figures.States[_guards[index].Figure].Absent)
        {
            return;
        }

        Halt(index);
        (_guards[index].ReactionLeft, _guards[index].ReactionWeight) = (seconds, 0);
        _figures.Play(_guards[index].Figure, EndingClips.Wave, 0.2f);
    }

    /// <summary>Takes a guard out of the level for good, by his id. Somebody who isn't one is passed over.</summary>
    internal void SetAside(string id)
    {
        if (Array.FindIndex(_guards, guard => guard.Id == id) is >= 0 and int index)
        {
            CarryAway(index);
        }
    }

    private GuardState? WatcherOf(string id) => Array.Find(_guards, guard => guard.Id == id);

    /// <summary>He is sure of the player. True if that is all that comes of it.</summary>
    private bool OnlyTells(int index)
    {
        GuardState guard = _guards[index];
        if (!guard.Def.Watcher)
        {
            return false;
        }

        guard.SawPlayer = true;
        guard.Notice = 0f;
        Halt(index);
        return true;
    }
}
