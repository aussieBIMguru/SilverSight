using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Doors a friendly team blows in (StormDoorsDef; FORTRESS, R55).
public sealed partial class GameSim
{
    private float _teamSeconds, _fuseSeconds = -1f;

    /// <summary>True once the charges are on the doors and counting down.</summary>
    public bool ChargesSet => _fuseSeconds >= 0f;

    /// <summary>True once the doors have gone.</summary>
    public bool DoorsStormed { get; private set; }

    private void StepStormDoors(float stepSeconds)
    {
        if (Level.Def.Mission?.StormDoors is not StormDoorsDef storm || DoorsStormed || !People.AlliesIn)
        {
            return;
        }

        if (!ChargesSet)
        {
            _teamSeconds += stepSeconds;
            if (AlliesInPlace(storm.ReadyMetres) >= Math.Min(storm.Ready, AlliesStanding) || _teamSeconds >= storm.WaitSeconds)
            {
                _fuseSeconds = 0f;
                Messages.Add(storm.Message);
            }

            return;
        }

        _fuseSeconds += stepSeconds;
        if (_fuseSeconds < storm.FuseSeconds)
        {
            return;
        }

        DoorsStormed = true;
        SetGone(storm.Doors, gone: true);
        Events.Add(new SimEvent(SimEventKind.Explosion, -1, storm.At, storm.BlastMetres));
        Flash(storm.At, storm.BlastMetres * 2f);
        if (storm.Wave > 0)
        {
            Guards.CallOut(storm.Wave);
        }
    }

    /// <summary>How many of the allies stand where they were sent.</summary>
    private int AlliesInPlace(float metres)
    {
        int there = 0;
        for (int i = 0; _allies is not null && i < _allies.Length; i++)
        {
            Vector3 at = Figures.States[_allies[i].Figure].Position;
            there += Figures.States[_allies[i].Figure].Solid && Vector2.Distance(new Vector2(at.X, at.Z), new Vector2(_allies[i].AllyGoal.X, _allies[i].AllyGoal.Z)) < metres ? 1 : 0;
        }

        return there;
    }
}
