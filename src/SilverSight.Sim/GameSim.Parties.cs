using System.Numerics;
using SilverSight.Sim.Actors;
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
    private double[]? _partyDue, _partyHeld;

    // For a party that waits on a door: the door's index plus one, 0 until looked up.
    private int[]? _partyDoor;

    /// <summary>
    /// A party does not appear where the player is looking, inside this many metres and with a clear
    /// line; it waits to be out of view, but no longer than <see cref="PartyHoldSeconds"/>. First guesses.
    /// </summary>
    public const float PartySeenMetres = 40f;

    /// <inheritdoc cref="PartySeenMetres"/>
    public const float PartyHoldSeconds = 8f;

    /// <summary>How far off the middle of the view still counts as looking at a place, as a cosine (about 55 degrees).</summary>
    public const float PartySeenCosine = 0.57f;
    private float _partyPressIn;

    /// <summary>How many parties have set out so far.</summary>
    public int PartiesOut { get; private set; }

    /// <summary>Whether the party of a wave has set out.</summary>
    private bool IsPartyOut(int wave)
    {
        PartyDef[] parties = Level.Def.Mission?.Parties ?? [];
        for (int i = 0; i < parties.Length; i++)
        {
            if (parties[i].Wave == wave && _partyOut is not null && _partyOut[i])
            {
                return true;
            }
        }

        return false;
    }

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
        _partyHeld ??= new double[parties.Length];
        for (int i = 0; i < parties.Length; i++)
        {
            if (_partyOut[i])
            {
                continue;
            }

            PartyDef party = parties[i];
            bool inBox = BoxCounts(party.BoxAfter) && PlayerWithin(party.Box, party.Heights) && (!party.NeedsNotice || Guards.Hunting || Guards.AlarmOn);
            bool after = false;
            if (party.After is string id && (party.AfterCount > 0 ? Mission.DevicesDealtWith(this, id) >= party.AfterCount : Mission.StateOf(id) == ObjectiveState.Done))
            {
                // The clock starts when the objective is first seen done.
                _partyDue[i] = _partyDue[i] > 0.0 ? _partyDue[i] : Seconds + party.AfterSeconds + 1e-3;
                after = Seconds >= _partyDue[i];
            }

            // Or so long after something was planted. It may have been taken off again by then: they come all the same.
            // Where the copy has to be stayed with they come by how far it has got: nobody is sent while the player is out of the
            // room, and what is still to come waits for the minute that began again.
            if (party.AfterPlanting is string stayed && mission.Stay is StayDef stay && stay.Device == stayed)
            {
                after = CopyRunFor(stay) >= party.AfterSeconds;
            }
            else if (party.AfterPlanting is string spot && (_partyDue[i] > 0.0 || Devices.IsPlanted(spot)))
            {
                _partyDue[i] = _partyDue[i] > 0.0 ? _partyDue[i] : Seconds + party.AfterSeconds + 1e-3;
                after = Seconds >= _partyDue[i];
            }

            // Or a door they are to come through has come up far enough to get under (PartyDef.DoorUp).
            bool doorUp = false;
            if (party.DoorUp.Length == 3)
            {
                _partyDoor ??= new int[parties.Length];
                _partyDoor[i] = _partyDoor[i] > 0 ? _partyDoor[i] : 1 + Gear.Devices.DoorNear(Level, new Vector2(party.DoorUp[0], party.DoorUp[1]), party.DoorUp[2]);
                doorUp = _partyDoor[i] > 0 && State.DoorOpen[_partyDoor[i] - 1] >= DoorRules.BlocksBodiesBelow;
            }

            if (!inBox && !after && !doorUp)
            {
                continue;
            }

            // Nobody steps out of thin air in front of the player: while the place a party would appear
            // is in plain view it waits, for a few seconds at most.
            if (PartyInView(party.Wave))
            {
                _partyHeld[i] = _partyHeld[i] > 0.0 ? _partyHeld[i] : Seconds + 1e-3;
                if (Seconds - _partyHeld[i] < PartyHoldSeconds)
                {
                    continue;
                }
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
        if (PartiesOut > 0 && _partyPressIn <= 0f && !HallHoldsThemOff)
        {
            _partyPressIn = PartyPressSeconds;
            Guards.PressOn(mission.PartiesPressFrom > 0 ? mission.PartiesPressFrom : SiegeDef.FirstWave, Player.Position, Player.Room);
        }
    }

    /// <summary>How near the player a man of an alarm's wave would have to step out of nothing to be noticed whichever way they look, in metres.</summary>
    private const float WaveNearMetres = 9f;

    /// <summary>Whether the next wave the alarm brings would step out of thin air beside the player or before their eyes.</summary>
    private bool WaveWouldBeSeen()
    {
        if (!Guards.AlarmOn || Guards.NextWave is 0 or > 2)
        {
            return false;
        }

        for (int g = 0; g < Guards.All.Count; g++)
        {
            GuardState guard = Guards.All[g];
            if (guard.Wave == Guards.NextWave && guard.Mind == GuardMind.Reserve)
            {
                Vector3 chest = Figures.States[guard.Figure].Position + Vector3.UnitY * 1.2f;
                if (Vector3.Distance(chest, ViewEye) < WaveNearMetres && Level.HasLineOfSight(State, ViewEye, chest, Player.Room))
                {
                    return true;
                }
            }
        }

        return PartyInView(Guards.NextWave);
    }

    /// <summary>Whether the player is looking, from near and with a clear line, at where any man of a waiting wave would appear.</summary>
    private bool PartyInView(int wave)
    {
        Vector3 eye = ViewEye, look = Aim.Direction(Player.Yaw, Player.Pitch);
        IReadOnlyList<GuardState> guards = Guards.All;
        for (int g = 0; g < guards.Count; g++)
        {
            if (guards[g].Wave != wave || guards[g].Mind != GuardMind.Reserve)
            {
                continue;
            }

            Vector3 chest = Figures.States[guards[g].Figure].Position + Vector3.UnitY * 1.2f, to = chest - eye;
            float metres = to.Length();
            if (metres < PartySeenMetres && metres > 0.05f && Vector3.Dot(to / metres, look) > PartySeenCosine && Level.HasLineOfSight(State, eye, chest, Player.Room))
            {
                return true;
            }
        }

        return false;
    }
}