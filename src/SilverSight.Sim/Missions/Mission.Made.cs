using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Missions;

// "Don't be made" (TRAIN; Gavin, 24 Dec 2026: "secret and upward should fail if you get 'made' before
// decoupling the guard car I think, unless by someone on the roof"). A man who sees the player for what
// they are breaks the rule at that moment, unless he is standing somewhere he can tell nobody from.
// What counts is where he stood when he saw: if he then comes down and the others find the player
// because of him, it is those others who break it.
public sealed partial class Mission
{
    private bool _ruleMade, _madeWherePlayerIs;
    private bool[] _toldNobodyFrom = [];
    private bool[] _hadSpotted = [];

    /// <summary>Notes the rooms a "don't be made" rule in play excuses.</summary>
    private void SetUpMade(Level level)
    {
        foreach (ObjectiveDef objective in _objectives)
        {
            if (objective is not { Kind: ObjectiveKind.Avoid, Rule: AvoidRule.Made })
            {
                continue;
            }

            if (_toldNobodyFrom.Length == 0)
            {
                _toldNobodyFrom = new bool[level.Rooms.Count];
            }

            _madeWherePlayerIs |= objective.WherePlayerIs;
            foreach (string id in objective.ExceptRooms)
            {
                int room = level.RoomIndex(id);
                if (room >= 0)
                {
                    _toldNobodyFrom[room] = true;
                }
                else
                {
                    _problems.Add($"Objective '{objective.Id}' excuses room '{id}', and the level has no such room.");
                }
            }
        }
    }

    /// <summary>Looks for anyone who has just seen the player for what they are, and where he stood.</summary>
    private void NoteMade(GameSim sim)
    {
        if (_toldNobodyFrom.Length == 0)
        {
            return;
        }

        IReadOnlyList<GuardState> guards = sim.Guards.All;
        if (_hadSpotted.Length != guards.Count)
        {
            _hadSpotted = new bool[guards.Count];
        }

        for (int i = 0; _madeWherePlayerIs && i < sim.Events.Count; i++)
        {
            _ruleMade |= sim.Events[i].Kind == SimEventKind.CameraAlarm && (sim.Player.Room < 0 || !_toldNobodyFrom[sim.Player.Room]);
        }

        for (int i = 0; i < guards.Count; i++)
        {
            bool spotted = guards[i].HasSpotted && !guards[i].Senseless;
            if (spotted && !_hadSpotted[i])
            {
                int room = _madeWherePlayerIs ? sim.Player.Room : sim.Figures.States[guards[i].Figure].Room;
                _ruleMade |= room < 0 || !_toldNobodyFrom[room];
            }

            _hadSpotted[i] = spotted;
        }
    }
}