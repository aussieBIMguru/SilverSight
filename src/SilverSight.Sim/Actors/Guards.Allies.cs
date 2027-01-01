using System.Numerics;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Actors;

// What a guard does about fighters on the player's side (JUNGLE's commandos). He has no mind for them
// of his own: the sim tells him where one is (GameSim.Allies.cs), and for as long as it keeps telling
// him, and he has not got the player in sight, he stands, faces that way and keeps his gun up. The sim
// fires his shots. The moment he sees the player he is the player's again.
public sealed partial class Guards
{
    /// <summary>Has a guard stand and hold his gun on an ally until a time.</summary>
    public void HoldOnAlly(int guard, Vector3 at, double untilSeconds)
    {
        _guards[guard].AllyAt = at;
        _guards[guard].AllyUntil = untilSeconds;
    }

    /// <summary>Tells a guard off to deal with the player's partner before the player, or takes that back.</summary>
    public void SetAllyFirst(int guard, bool first) => _guards[guard].AllyFirst = first;

    /// <summary>Whether a guard is in a state to fight anyone: on his feet, on duty, armed, hands down.</summary>
    public bool CanFight(int guard)
    {
        GuardState state = _guards[guard];
        FigureState body = _figures.States[state.Figure];
        return !body.IsDown && !body.Absent && !state.Posed && !state.Senseless && !state.Asleep && state.Armed && !state.Truce
            && state.Mind is not (GuardMind.Reserve or GuardMind.HandsUp or GuardMind.Down);
    }

    /// <summary>
    /// Everyone still standing gives up: guns down, hands up, and nobody thinks again. For a mission's
    /// staged end, when the place has fallen. Returns how many did.
    /// </summary>
    public int EveryoneGivesUp(List<SimEvent> events)
    {
        int gaveUp = 0;
        for (int i = 0; i < _guards.Length; i++)
        {
            gaveUp += GivesUp(i, events) ? 1 : 0;
        }

        Frozen = true;
        return gaveUp;
    }

    /// <summary>One man gives up: gun down, hands up. False if he was in no state to.</summary>
    private bool GivesUp(int index, List<SimEvent> events)
    {
        GuardState guard = _guards[index];
        FigureState body = _figures.States[guard.Figure];
        if (body.IsDown || body.Absent || guard.Posed || guard.Mind is GuardMind.Reserve or GuardMind.HandsUp or GuardMind.Down)
        {
            return false;
        }

        EndChat(index);
        Halt(index);
        StopFiring(guard);
        Vector2 aside = new(-MathF.Cos(body.Yaw), MathF.Sin(body.Yaw));
        DropGun(index, aside, nearby: true, events);
        SetMind(index, GuardMind.HandsUp);
        return true;
    }

    /// <summary>One step of a guard who is being told about an ally: true if that is all he does this step.</summary>
    private bool HoldsOnAlly(int index)
    {
        GuardState guard = _guards[index];
        if (_now >= guard.AllyUntil || (guard.SeesPlayer && !guard.AllyFirst) || !CanFight(index))
        {
            return false;
        }

        EndChat(index);
        Halt(index);
        Face(index, guard.AllyAt);
        _figures.SetArms(guard.Figure, GuardClips.AimArms);
        return true;
    }
}
