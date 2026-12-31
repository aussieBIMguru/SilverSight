using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Glass tanks that must not be broken (TanksDef; FORTRESS, R55), and the gas that comes out of one.
public sealed partial class GameSim
{
    /// <summary>Seconds the gas takes to fill the room a tank broke in. A first guess.</summary>
    public const float GasFillsSeconds = 2f;

    private bool[]? _isTank;
    private float _tankGone = -1f;
    private int _tankRoom = -1;

    /// <summary>True once the player has broken a tank: there is nothing to be done about it.</summary>
    public bool TankBroken => _tankGone >= 0f;

    /// <summary>True once the shields are up round the tanks, and nothing breaks one.</summary>
    public bool TanksShielded { get; private set; }

    private bool IsTank(int prop)
    {
        if (Level.Def.Mission?.Tanks is not TanksDef tanks)
        {
            return false;
        }

        _isTank ??= [.. Level.Props.Select(one => Array.IndexOf(tanks.Props, one.Def.Id) >= 0)];
        return _isTank[prop];
    }

    /// <summary>A round or a blast of the player's has got to a tank.</summary>
    private void BreakTank(int prop)
    {
        if (TanksShielded || PlayerDead || State.PropGone[prop])
        {
            return;
        }

        PropDef tank = Level.Props[prop].Def;
        Vector3 middle = (tank.Min + tank.Max) / 2f;
        State.PropGone[prop] = true;
        Events.Add(new SimEvent(SimEventKind.GlassBroken, prop, middle));
        Events.Add(new SimEvent(SimEventKind.GasVented, -1, middle, 3f));
        if (TankBroken)
        {
            return;
        }

        _tankGone = 0f;
        _tankRoom = Level.Props[prop].Room;
        Messages.Add(Level.Def.Mission!.Tanks!.Message);
    }

    /// <summary>A blast of the player's reaches the tanks near it.</summary>
    private void BlastTanks(in Blast blast)
    {
        for (int i = 0; i < Level.Props.Count && !blast.ByGuard && Level.Def.Mission?.Tanks is not null; i++)
        {
            if (IsTank(i) && ReachesThing(blast, (Level.Props[i].Def.Min + Level.Props[i].Def.Max) / 2f))
            {
                BreakTank(i);
            }
        }
    }

    private void StepTanks(float stepSeconds)
    {
        if (Level.Def.Mission?.Tanks is not TanksDef tanks)
        {
            return;
        }

        TanksShielded |= !TankBroken && tanks.ShieldedAfter is string after && ObjectiveDoneFor(after, tanks.ShieldedAfterSeconds);
        if (!TankBroken || PlayerDead)
        {
            return;
        }

        _tankGone += stepSeconds;
        float full = Math.Clamp(_tankGone / GasFillsSeconds, 0f, 1f);
        State.Gas[_tankRoom] = full;
        if (Player.Room >= 0)
        {
            // It goes where the player goes: a door is not a way out of this.
            State.Gas[Player.Room] = MathF.Max(State.Gas[Player.Room], full);
        }

        if (_tankGone >= tanks.LostSeconds)
        {
            KillPlayer(DeathCauses.TanksCompromised, Vector3.UnitY, DeathCauses.TanksCompromised);
        }
    }
}
