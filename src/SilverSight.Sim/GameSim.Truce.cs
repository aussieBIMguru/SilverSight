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
    private AlliesDef? _truceFights;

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
            BeginTruce(def);
        }

        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (_enemyInTruce[g] || !Guards.FightsInTruce(g))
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
            }
        }

        Guards.StopAlarm(Events);
        Guards.AlarmsOver = true;
        _truceFights = new AlliesDef([], def.After) { RangeMetres = def.RangeMetres, HitChance = def.HitChance, MissSpread = def.MissSpread };
    }
}
