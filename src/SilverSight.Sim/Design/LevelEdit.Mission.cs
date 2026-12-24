using SilverSight.Sim.World;

namespace SilverSight.Sim.Design;

// The mission in a level (R12): its title and briefing, and its objectives added, changed and taken away.
public static partial class LevelEdit
{
    /// <summary>Gives the level a mission, replaces it, or with null takes it away.</summary>
    public static Edit SetMission(LevelDef level, MissionDef? mission) => new(level with { Mission = mission });

    /// <summary>
    /// Adds an objective at the end of the list, starting a mission if the level has none. With an empty id
    /// it is given the next free one.
    /// </summary>
    public static Edit AddObjective(LevelDef level, ObjectiveDef objective)
    {
        MissionDef mission = level.Mission ?? new MissionDef(level.Id);
        string id = objective.Id;
        if (string.IsNullOrWhiteSpace(id))
        {
            int number = 1;
            while (mission.Objectives.Any(other => other.Id == $"objective.{number}"))
            {
                number++;
            }

            id = $"objective.{number}";
        }
        else if (mission.Objectives.Any(other => other.Id == id))
        {
            return new Edit(level, $"There is already an objective called '{id}'.");
        }

        return new Edit(level with { Mission = mission with { Objectives = [.. mission.Objectives, objective with { Id = id }] } }, Made: [id]);
    }

    /// <summary>Changes one objective. Its id can't be changed this way: other objectives refer to it.</summary>
    public static Edit ChangeObjective(LevelDef level, string id, Func<ObjectiveDef, ObjectiveDef> change)
    {
        if (level.Mission is not MissionDef mission || !mission.Objectives.Any(objective => objective.Id == id))
        {
            return new Edit(level, $"There is no objective '{id}'.");
        }

        return new Edit(level with
        {
            Mission = mission with { Objectives = [.. mission.Objectives.Select(objective => objective.Id == id ? change(objective) with { Id = id } : objective)] },
        });
    }

    /// <summary>Takes an objective away, and with it any other objective's wait for it or rule lasting until it.</summary>
    public static Edit RemoveObjective(LevelDef level, string id)
    {
        if (level.Mission is not MissionDef mission || !mission.Objectives.Any(objective => objective.Id == id))
        {
            return new Edit(level, $"There is no objective '{id}'.");
        }

        return new Edit(level with
        {
            Mission = mission with
            {
                Objectives =
                [
                    .. mission.Objectives.Where(objective => objective.Id != id).Select(objective => objective with
                    {
                        After = objective.After == id ? null : objective.After,
                        Until = objective.Until == id ? null : objective.Until,
                    }),
                ],
            },
        });
    }

    /// <summary>Moves an objective one place up the list (−1) or down (1). The order is the order the player reads them in.</summary>
    public static Edit MoveObjective(LevelDef level, string id, int by)
    {
        if (level.Mission is not MissionDef mission)
        {
            return new Edit(level, $"There is no objective '{id}'.");
        }

        List<ObjectiveDef> list = [.. mission.Objectives];
        int at = list.FindIndex(objective => objective.Id == id);
        int to = at + Math.Sign(by);
        if (at < 0 || to < 0 || to >= list.Count)
        {
            return new Edit(level, at < 0 ? $"There is no objective '{id}'." : "It is already at the end of the list.");
        }

        (list[at], list[to]) = (list[to], list[at]);
        return new Edit(level with { Mission = mission with { Objectives = [.. list] } });
    }
}
