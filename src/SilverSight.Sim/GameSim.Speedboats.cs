using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Where the level's speedboats are and which way they point (SpeedboatDef; RETREAT), for whoever draws them and whoever sounds them.
public sealed partial class GameSim
{
    /// <summary>How near the end of its run one begins to turn to the way it will lie, in metres. A first guess.</summary>
    private const float BoatTurnMetres = 16f;

    private int[]? _boatProps, _boatMovers;

    /// <summary>Where one of the level's speedboats is, which way its bow points, in radians, and whether it is under way.</summary>
    /// <returns>False if it isn't there at all: not come yet, gone out of sight, or blown up.</returns>
    public bool SpeedboatAt(int boat, out Vector3 middle, out float yaw, out bool underWay)
    {
        if (_boatProps is null)
        {
            FindSpeedboats();
        }

        (middle, yaw, underWay) = (default, 0f, false);
        int prop = _boatProps![boat], mover = _boatMovers![boat];
        if (prop < 0 || State.PropGone[prop])
        {
            return false;
        }

        PropDef hull = Level.Props[prop].Def;
        Vector3 shift = State.PropShift[prop];
        middle = (hull.Min + hull.Max) / 2f + shift;
        yaw = Level.Def.Speedboats[boat].RestYawDegrees * MathF.PI / 180f;
        if (mover < 0 || !MoverStarted(mover) || MoverArrived(mover))
        {
            return true;
        }

        underWay = true;
        MoverDef way = Level.Def.Movers[mover];
        Vector3 going = way.To - way.From;
        float ahead = MathF.Atan2(-going.X, -going.Z), turned = way.GoneAfter ? 0f : 1f - Math.Clamp(Vector3.Distance(shift, way.To) / BoatTurnMetres, 0f, 1f);
        yaw = ahead + MathF.IEEERemainder(yaw - ahead, MathF.Tau) * turned;
        return true;
    }

    private void FindSpeedboats()
    {
        IReadOnlyList<SpeedboatDef> boats = Level.Def.Speedboats;
        (_boatProps, _boatMovers) = (new int[boats.Count], new int[boats.Count]);
        for (int i = 0; i < boats.Count; i++)
        {
            (_boatProps[i], _boatMovers[i]) = (-1, -1);
            for (int p = 0; p < Level.Props.Count; p++)
            {
                _boatProps[i] = Level.Props[p].Def.Id == boats[i].Hull ? p : _boatProps[i];
            }

            for (int m = 0; m < Level.Def.Movers.Count; m++)
            {
                _boatMovers[i] = Level.Def.Movers[m].Moves(boats[i].Hull) ? m : _boatMovers[i];
            }
        }
    }
}
