using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Design;

/// <summary>
/// The part of the validator that looks at machines with people in them (R56): snowmobiles whose men aren't there or whose way leaves the
/// ground, helicopters that come down on ice nobody has laid, and a mission that begins on a rope out of nothing.
/// </summary>
internal static class MachineCheck
{
    public static void Problems(LevelDef level, Level built, List<CheckProblem> problems)
    {
        void Error(string text, Vector3? at = null) => problems.Add(new CheckProblem(CheckSeverity.Error, text, At: at));

        foreach (SledDef sled in level.Sleds)
        {
            foreach (string? man in (string?[])[sled.Driver, sled.Passenger])
            {
                if (man is not null && !level.Figures.Any(figure => figure.Id == man && figure.Guard is { Hidden: true }))
                {
                    Error($"The snowmobile '{sled.Id}' carries '{man}', who isn't a hidden guard in this level.");
                }
            }

            if (sled.Way.Length < SledDef.FewestPlaces)
            {
                Error($"The snowmobile '{sled.Id}' needs at least three places to go round.");
            }

            if (sled.Passenger is not null && sled.Enters.Length == 0)
            {
                Error($"The snowmobile '{sled.Id}' has no way in, so its driver has no way out once the man on the back is gone.");
            }

            foreach (Vector2 at in sled.Enters.Concat(sled.Way))
            {
                if (!built.Rooms.Any(room => room.ContainsPlan(at)))
                {
                    Error($"The snowmobile '{sled.Id}' goes to {at.X:0.#}, {at.Y:0.#}, where there is no ground.", new Vector3(at.X, 0f, at.Y));
                }
            }

            if (sled.After is string after && !(level.Mission?.Objectives.Any(objective => objective.Id == after) ?? false))
            {
                Error($"The snowmobile '{sled.Id}' comes after '{after}', which isn't an objective.");
            }
        }

        foreach (HelicopterDef helicopter in level.Helicopters)
        {
            foreach (IceSiteDef site in helicopter.Ice)
            {
                if (!level.Props.Any(prop => prop.Id.StartsWith(site.Broken, StringComparison.Ordinal)))
                {
                    Error($"The helicopter '{helicopter.Id}' may go through ice at '{site.Broken}', and nothing there is called that.", site.At);
                }
            }
        }

        if (level.Mission?.RopeIn is RopeInDef rope)
        {
            HelicopterDef? brings = level.Helicopters.FirstOrDefault(helicopter => helicopter.Id == rope.Helicopter);
            if (brings is null)
            {
                Error($"The mission starts in the helicopter '{rope.Helicopter}', and there isn't one.");
            }
            else if (level.Props.FirstOrDefault(prop => prop.Id == brings.Body) is PropDef body)
            {
                Vector3 from = (body.Min + body.Max) / 2f + brings.From;
                if (!built.Rooms.Any(room => room.ContainsPlan(new Vector2(from.X, from.Z))))
                {
                    Error($"The mission starts in the helicopter '{brings.Id}', which comes from {from.X:0.#}, {from.Z:0.#}: off the edge of the level, where the player can't be carried.", from);
                }
            }
        }
    }
}
