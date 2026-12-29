using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A blast aboard an aeroplane (PLANE, R52): the first sets off others, fore and aft of the player and closing in, and the last is
// where they stand (Gavin: "it needs to cause a chain reaction blast first then we die"). Nothing else can kill them meanwhile.
public sealed partial class GameSim
{
    /// <summary>When each blast of the chain goes, in seconds after the first: quicker and quicker. First guesses.</summary>
    private static readonly float[] PlaneBlastsAt = [0.45f, 0.8f, 1.1f, 1.35f, 1.55f, 1.75f, 1.9f];

    /// <summary>Seconds from the first blast to the last, which is the end of the player. A first guess.</summary>
    public const float PlaneLostSeconds = 2.2f;

    /// <summary>How far fore and aft of the player the chain begins, and how high off the floor, in metres.</summary>
    private const float PlaneBlastsFrom = 15f, PlaneBlastHeight = 1f;

    private float _planeGoing = -1f;
    private int _planeBlasts;

    /// <summary>Whether the plane is coming apart: seconds from now it is over, whatever the player does.</summary>
    public bool LosingThePlane => _planeGoing >= 0f;

    /// <summary>Something has gone off: in the air that is the beginning of the end, however far away it was.</summary>
    private void LoseThePlane()
    {
        if (!LosingThePlane && !PlayerDead && Level.Def.Mission?.Cabin?.LostToBlast is { Length: > 0 })
        {
            _planeGoing = 0f;
        }
    }

    private void StepLosingThePlane(float stepSeconds)
    {
        if (!LosingThePlane || PlayerDead)
        {
            return;
        }

        _planeGoing += stepSeconds;
        while (_planeBlasts < PlaneBlastsAt.Length && _planeGoing >= PlaneBlastsAt[_planeBlasts])
        {
            // One ahead, one behind, each nearer than the last.
            float away = PlaneBlastsFrom * (1f - (float)_planeBlasts / PlaneBlastsAt.Length) * (_planeBlasts % 2 == 0 ? 1f : -1f);
            _planeBlasts++;
            BlastAlongThePlane(away);
        }

        if (_planeGoing >= PlaneLostSeconds)
        {
            BlastAlongThePlane(0f);
            KillPlayer(Level.Def.Mission?.Cabin?.LostToBlast ?? string.Empty, Vector3.UnitY, DeathCauses.PlaneExplosion);
        }
    }

    /// <summary>One blast so far along the plane from the player, or nearer if there is no room that far.</summary>
    private void BlastAlongThePlane(float away)
    {
        Vector3 here = Player.Position + Vector3.UnitY * PlaneBlastHeight;
        Vector3 at = here + Vector3.UnitX * away;
        for (int halved = 0; halved < 3 && Level.FindRoom(at, Player.Room) < 0; halved++)
        {
            away /= 2f;
            at = here + Vector3.UnitX * away;
        }

        Explode(Level.FindRoom(at, Player.Room) < 0 ? here : at, DrumRadius, DrumDamage);
    }
}
