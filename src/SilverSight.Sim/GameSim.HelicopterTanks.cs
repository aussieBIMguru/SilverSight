using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The fuel tanks a helicopter that fights carries under its wings (HelicopterDef.TankHealth; SURFACE, R56): the broad mark, where its
// pilot is the narrow one. They share what they can take, so it doesn't matter which side it shows.
public sealed partial class GameSim
{
    /// <summary>The middle of the right-hand tank from the middle of the body, and half its size, in metres. The left is its mirror. The game's model is drawn to these.</summary>
    public static readonly Vector3 TankPlace = new(2.35f, -0.12f, 1.75f), TankHalf = new(0.38f, 0.36f, 1.55f);

    /// <summary>At this share of what they can take or less, one of them is alight.</summary>
    public const float TankBurnsAt = 0.5f;

    /// <summary>What the screen says as one catches light, and as it goes up.</summary>
    public const string TankBurnsMessage = "ITS TANK IS ALIGHT", TankGoneMessage = "ITS TANK HAS GONE UP";

    /// <summary>How far the ball of fire reaches as a tank goes up, in metres. It is in the air, and hurts nobody on the ground.</summary>
    private const float TankFireMetres = 4.5f;

    /// <summary>Whether a helicopter has its tanks: only one that has come to fight.</summary>
    public bool HasTanks(int index) => Level.Def.Helicopters[index].TankHealth > 0f && GunnersOf(index) > 0;

    /// <summary>Whether one of its tanks is burning.</summary>
    public bool TankBurns(int index) =>
        HasTanks(index) && _heliCrew is not null && _heliCrew[index].TankHit != 0 && _heliCrew[index].TankHealth <= Level.Def.Helicopters[index].TankHealth * TankBurnsAt;

    /// <summary>The partner has put a round where it does most good (<see cref="HelicopterDef.PartnerHits"/>).</summary>
    private void PartnerHitsTank(int index)
    {
        Vector3 at = HelicopterPoint(index, TankPlace), from = Figures.States[_partnerFigure].Position + Vector3.UnitY * AllyMuzzleHeight, way = Vector3.Normalize(at - from);
        Events.Add(new SimEvent(SimEventKind.GuardFired, _partnerFigure, from, 0f, way, 1));
        Events.Add(new SimEvent(SimEventKind.Tracer, _partnerFigure, from, Vector3.Distance(from, at), way, Detail: 1));
        Messages.Add(TankGoneMessage);
        Events.Add(new SimEvent(SimEventKind.Explosion, -1, at, TankFireMetres));
        Flash(at, TankFireMetres * 3f);
        BringDown(index);
    }

    private bool TankMet(int index, Vector3 near, Vector3 along, float within, out int which, out float at)
    {
        (which, at) = (0, within);
        if (!HasTanks(index))
        {
            return false;
        }

        for (int side = -1; side <= 1; side += 2)
        {
            Vector3 middle = TankPlace with { X = TankPlace.X * side };
            if (Crosses(near, along, middle - TankHalf, middle + TankHalf, at, out float to))
            {
                (which, at) = (side, to);
            }
        }

        return which != 0;
    }

    private void HurtTank(int index, int which, float damage)
    {
        HelicopterCrew crew = _heliCrew![index];
        bool burning = TankBurns(index);
        crew.TankHit = which;
        crew.TankHealth -= damage;
        NoteTankHit(index);
        Vector3 at = HelicopterPoint(index, TankPlace with { X = TankPlace.X * which });
        if (crew.TankHealth <= 0f)
        {
            NoteHelicopterEnd(index, _tankTouchedByOther![index] ? Achievements.HelicopterEnd.Tanks : Achievements.HelicopterEnd.TanksByCrimson);
            Messages.Add(TankGoneMessage);
            Events.Add(new SimEvent(SimEventKind.Explosion, -1, at, TankFireMetres));
            Flash(at, TankFireMetres * 3f);
            BringDown(index);
        }
        else if (!burning && TankBurns(index))
        {
            Messages.Add(TankBurnsMessage);
            Flash(at, TankFireMetres);
        }
    }
}
