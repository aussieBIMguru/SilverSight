using SilverSight.Sim.Actors;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Missions;

// How many times guards have been sure of the player (AvoidRule.Sightings; HOTEL: "on SECRET don't be seen more than once").
public sealed partial class Mission
{
    /// <summary>Seconds with nobody sure of the player and looking at them before the next time is another time. A first guess.</summary>
    public const float SightingGapSeconds = 10f;

    private double _lastSure = double.NegativeInfinity;

    /// <summary>How many times guards have been sure of the player.</summary>
    public int Sightings { get; private set; }

    private void NoteSightings(GameSim sim)
    {
        bool sure = false;
        IReadOnlyList<GuardState> guards = sim.Guards.All;
        for (int i = 0; i < guards.Count && !sure; i++)
        {
            sure = guards[i].HasSpotted && guards[i].SeesPlayer && !guards[i].Senseless && guards[i].Mind is not (GuardMind.Down or GuardMind.Reserve);
        }

        if (!sure)
        {
            return;
        }

        if (sim.Seconds - _lastSure >= SightingGapSeconds)
        {
            Sightings++;
            for (int i = 0; i < _objectives.Length; i++)
            {
                // Only while the rule holds, and only where it forgives this one: the one that breaks it says so itself.
                if (_objectives[i] is { Kind: ObjectiveKind.Avoid, Rule: AvoidRule.Sightings } rule && _states[i] == ObjectiveState.Open && _rank < rule.Allowed.Length && Sightings <= rule.Allowed[_rank])
                {
                    sim.Messages.Add(Sightings == rule.Allowed[_rank] ? "SEEN: NOT AGAIN" : "SEEN");
                }
            }
        }

        _lastSure = sim.Seconds;
    }
}
