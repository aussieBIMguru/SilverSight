using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// People who were against the player until somebody worse came (TruceDef; CARRIER, R66). How they stand is Guards.Truce.cs; who they
// fire at is settled here, as it is for the player's allies.
public sealed partial class GameSim
{
    private bool[] _enemyInTruce = [];
    private int[] _truceTarget = [];
    private float[] _truceShotIn = [];
    private AlliesDef? _truceFights, _truceHunts;
    private double _truceAt;
    private bool _truceCounted;

    /// <summary>How many there were to get out, where the newcomers have come for them too (<see cref="TruceDef.Hunted"/>).</summary>
    public int TruceRan { get; private set; }

    /// <summary>True once the people aboard have something worse than the player to think about.</summary>
    public bool Truce { get; private set; }

    private void StepTruce(float stepSeconds)
    {
        if (Level.Def.Mission?.Truce is not TruceDef def || (!Truce && Mission.StateOf(def.After) != ObjectiveState.Done))
        {
            return;
        }

        if (!Truce)
        {
            _truceAt = _truceAt == 0.0 ? Seconds + def.AfterSeconds : _truceAt;
            if (Seconds < _truceAt)
            {
                return;
            }

            BeginTruce(def);
        }

        if (def.Hunted)
        {
            StepHunted(def, stepSeconds);
            if (!_truceCounted && def.CountedAt is string last && Mission.StateOf(last) == ObjectiveState.Done)
            {
                _truceCounted = true;
                Messages.Add($"{Guards.GotAway} OF {TruceRan} GOT OUT ALIVE");
            }
        }

        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (_enemyInTruce[g] || !Guards.FightsInTruce(g))
            {
                continue;
            }

            if (Guards.All[g].LeavesFor is not null)
            {
                continue;
            }

            FigureState body = Guards.BodyOf(g);
            if ((Tick + g) % AllyLookEverySteps == 0)
            {
                _truceTarget[g] = NearestGuardFor(body, def.RangeMetres);
            }

            int target = _truceTarget[g];
            _truceShotIn[g] -= stepSeconds;
            if (target < 0 || !Guards.CanFight(target))
            {
                _truceTarget[g] = -1;
                continue;
            }

            FigureState him = Guards.BodyOf(target);
            Guards.AimInTruce(g, him.Position, Seconds + AllyHoldSeconds);
            if (_truceShotIn[g] <= 0f)
            {
                _truceShotIn[g] = def.ShotSeconds * (0.75f + 0.5f * Roll(g, 1));
                _truceFights = _truceFights! with { Gun = Guards.GunOf(g) };
                AllyFires(Guards.All[g].Figure, body, him, _truceFights, g);
            }
        }
    }

    /// <summary>Begins it now, whatever has been done. For pictures and tests.</summary>
    public void BeginTruceForPicture()
    {
        if (!Truce && Level.Def.Mission?.Truce is TruceDef def)
        {
            BeginTruce(def);
        }
    }

    private void BeginTruce(TruceDef def)
    {
        Truce = true;
        int count = Guards.All.Count;
        (_enemyInTruce, _truceTarget, _truceShotIn) = (new bool[count], new int[count], new float[count]);
        Array.Fill(_truceTarget, -1);
        for (int g = 0; g < count; g++)
        {
            _enemyInTruce[g] = Array.IndexOf(def.Enemies, Level.Figures[Guards.All[g].Figure].Def.Id) >= 0;
            if (!_enemyInTruce[g])
            {
                Guards.StandDown(g);
                SendRunning(def, g);
            }
        }

        Guards.StopAlarm(Events);
        Guards.AlarmsOver = true;
        _truceFights = new AlliesDef([], def.After) { RangeMetres = def.RangeMetres, HitChance = def.HitChance, MissSpread = def.MissSpread };
        _truceHunts = _truceFights with { RangeMetres = def.HuntMetres, HitChance = def.HuntChance };
    }

    /// <summary>Sets somebody running for the nearest way out, where there are any: all who have no gun, and every other one who has.</summary>
    private void SendRunning(TruceDef def, int guard)
    {
        FigureState body = Guards.BodyOf(guard);
        if (!def.Hunted || body.IsDown || body.Absent)
        {
            return;
        }

        if ((Guards.FightsInTruce(guard) && guard % 2 == 0) || Guards.All[guard].LeavesFor is not null)
        {
            // They stand and fight, or were on their way already, and are not among those who run for it.
            return;
        }

        TruceRan++;

        PadDef? nearest = null;
        foreach (string id in Level.Def.Mission?.FleeTo ?? [])
        {
            if (Level.FindPad(id) is PadDef pad && (nearest is null || Vector3.Distance(pad.Position, body.Position) < Vector3.Distance(nearest.Position, body.Position)))
            {
                nearest = pad;
            }
        }

        if (nearest is not null)
        {
            Guards.SendAway(guard, nearest.Position, def.RunSpeed, runs: true);
        }
    }

    /// <summary>The newcomers fire at whoever is running, those of them who have no sight of the player.</summary>
    private void StepHunted(TruceDef def, float stepSeconds)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (!_enemyInTruce[g])
            {
                continue;
            }

            _truceShotIn[g] -= stepSeconds;
            if (!Guards.CanFight(g) || Guards.All[g].SeesPlayer)
            {
                _truceTarget[g] = -1;
                continue;
            }

            FigureState body = Guards.BodyOf(g);
            if ((Tick + g) % AllyLookEverySteps == 0)
            {
                _truceTarget[g] = NearestInTruce(body, def.HuntMetres);
            }

            int target = _truceTarget[g];
            if (target < 0 || Guards.BodyOf(target) is { IsDown: true } or { Absent: true })
            {
                _truceTarget[g] = -1;
                continue;
            }

            FigureState them = Guards.BodyOf(target);
            Guards.HoldOnAlly(g, them.Position, Seconds + AllyHoldSeconds);
            if (_truceShotIn[g] <= 0f)
            {
                _truceShotIn[g] = def.HuntSeconds * (0.75f + 0.5f * Roll(g, 1));
                _truceHunts = _truceHunts! with { Gun = Guards.GunOf(g) };
                AllyFires(Guards.All[g].Figure, body, them, _truceHunts, g, atTruce: true, HuntedHeight(target));
            }
        }
    }

    /// <summary>How high over the floor somebody keeping down is aimed at, in metres: at the chest every round went over them. A first guess.</summary>
    private const float CoweringHeight = 0.45f;

    /// <summary>How high somebody hunted is aimed at: lower for whoever is keeping down, which is everybody but those running and those firing back.</summary>
    private float HuntedHeight(int guard) => Guards.All[guard].LeavesFor is null && !Guards.FightsInTruce(guard) ? CoweringHeight : AllyChestHeight;

    /// <summary>The nearest of those who have stood down that somebody has a clear shot at, or −1.</summary>
    private int NearestInTruce(FigureState body, float metres)
    {
        int found = -1;
        float best = metres * metres;
        Vector3 eye = body.Position + Vector3.UnitY * Guards.Tuning.EyeHeight;
        for (int g = 0; g < Guards.All.Count; g++)
        {
            FigureState them = Guards.BodyOf(g);
            float away = Vector3.DistanceSquared(them.Position, body.Position);
            if (!_enemyInTruce[g] && Guards.All[g].Truce && !them.IsDown && !them.Absent && !Guards.All[g].Asleep && away < best
                && Level.HasClearSight(State, eye, them.Position + Vector3.UnitY * HuntedHeight(g), body.Room))
            {
                (found, best) = (g, away);
            }
        }

        return found;
    }
}
