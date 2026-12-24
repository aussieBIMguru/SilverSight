using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Parties who come looking for the player as they get on (JUNGLE; PartyDef), and the rule that a freed
// hostage waits until the way to safety is open (MissionDef.SafeAfter).
public sealed partial class GameSim
{
    /// <summary>Seconds between sending a party's men on again to where the player now is. A first guess.</summary>
    public const float PartyPressSeconds = 5f;

    private bool[]? _partyOut;
    private double[]? _partyDue;
    private float _partyPressIn;

    /// <summary>How many parties have set out so far.</summary>
    public int PartiesOut { get; private set; }

    private void StepParties(float stepSeconds)
    {
        if (Level.Def.Mission is not MissionDef mission)
        {
            return;
        }

        People.WayOutShut = mission.SafeAfter is string opens && Mission.StateOf(opens) != ObjectiveState.Done;
        PartyDef[] parties = mission.Parties;
        if (parties.Length == 0 || PlayerDead || Guards.Frozen || FinaleBegun)
        {
            return;
        }

        _partyOut ??= new bool[parties.Length];
        _partyDue ??= new double[parties.Length];
        for (int i = 0; i < parties.Length; i++)
        {
            if (_partyOut[i])
            {
                continue;
            }

            PartyDef party = parties[i];
            bool inBox = party.Box.Length == 4 && Player.Position.X >= party.Box[0] && Player.Position.Z >= party.Box[1] && Player.Position.X <= party.Box[2] && Player.Position.Z <= party.Box[3]
                && (party.Heights.Length != 2 || (Player.Position.Y >= party.Heights[0] && Player.Position.Y <= party.Heights[1]));
            bool after = false;
            if (party.After is string id && Mission.StateOf(id) == ObjectiveState.Done)
            {
                // The clock starts when the objective is first seen done.
                _partyDue[i] = _partyDue[i] > 0.0 ? _partyDue[i] : Seconds + party.AfterSeconds + 1e-3;
                after = Seconds >= _partyDue[i];
            }

            if (!inBox && !after)
            {
                continue;
            }

            _partyOut[i] = true;
            PartiesOut++;
            if (party.Alarm && !Guards.AlarmOn)
            {
                Guards.RaiseAlarmAt(Player.Position, Player.Room, Events);
            }

            if ((Guards.SendWave(party.Wave, Player.Position, Player.Room, Events) > 0 || party.Alarm) && party.Call.Length > 0)
            {
                Messages.Add(party.Call);
            }
        }

        // Men of a party who have lost the player, or never found them, are sent on to where they are now.
        _partyPressIn -= stepSeconds;
        if (PartiesOut > 0 && _partyPressIn <= 0f)
        {
            _partyPressIn = PartyPressSeconds;
            Guards.PressOn(SiegeDef.FirstWave, Player.Position, Player.Room);
        }
    }
}
