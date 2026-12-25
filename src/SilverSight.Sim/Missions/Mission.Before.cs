using SilverSight.Sim.World;

namespace SilverSight.Sim.Missions;

// Something that must be done before the player gets somewhere (ObjectiveDef.Before; FREIGHTER, Covert
// Agent: "bring down the radio mast before you reach the bridge"). Stand in one of its rooms with the
// thing still to do and it has failed, and the reason given says so.
public sealed partial class Mission
{
    /// <summary>What the reason for a failure ends with when the player went on past where a thing had to be done by.</summary>
    public const string TooLateReason = ": YOU WENT ON WITHOUT DOING IT";

    // For each objective, the rooms it must be done before, by index; null until first asked for.
    private int[][]? _before;

    // True while an objective is being failed for being too late, so the reason says so.
    private bool _tooLate;

    /// <summary>Whether the player now stands somewhere an open objective had to be done before reaching.</summary>
    private bool TooLate(GameSim sim, int index)
    {
        if (_objectives[index].Before.Length == 0)
        {
            return false;
        }

        _before ??= new int[_objectives.Length][];
        int[] rooms = _before[index] ??= RoomsOf(sim.Level, _objectives[index]);
        for (int i = 0; i < rooms.Length; i++)
        {
            if (rooms[i] == sim.Player.Room)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The rooms an objective must be done before, by index. A name the level has no room for is said once.</summary>
    private int[] RoomsOf(Level level, ObjectiveDef objective)
    {
        List<int> found = [];
        foreach (string id in objective.Before)
        {
            int room = level.RoomIndex(id);
            if (room >= 0)
            {
                found.Add(room);
            }
            else
            {
                _problems.Add($"Objective '{objective.Id}' must be done before '{id}', and the level has no room of that name.");
            }
        }

        return [.. found];
    }
}
