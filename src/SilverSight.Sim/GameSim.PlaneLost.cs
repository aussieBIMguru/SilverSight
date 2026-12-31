using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A blast that is the end of the place the player is in: any at all aboard an aeroplane (PLANE, R52), or one of theirs in the fuel
// (FuelDef; COUNTDOWN). The first sets off others, closing in from both sides, and the last is where they stand (Gavin: "it needs to
// cause a chain reaction blast first then we die"). Nothing else can kill them meanwhile.
public sealed partial class GameSim
{
    /// <summary>When each blast of the chain goes, in seconds after the first: quicker and quicker. First guesses.</summary>
    private static readonly float[] LostBlastsAt = [0.45f, 0.8f, 1.1f, 1.35f, 1.55f, 1.75f, 1.9f];

    /// <summary>Seconds from the first blast to the last, which is the end of the player. A first guess.</summary>
    public const float PlaneLostSeconds = 2.2f;

    /// <summary>How far fore and aft of the player the chain begins on a plane; how far round from them it begins at the fuel, in degrees; and how high off the floor, in metres.</summary>
    private const float PlaneBlastsFrom = 15f, FuelBlastsFrom = 150f, LostBlastHeight = 1f;

    private float _placeGoing = -1f;
    private int _placeBlasts;
    private string _placeCause = string.Empty, _placeWhy = string.Empty;
    private bool[]? _isFuel;

    /// <summary>Whether the place the player is in is going up round them: seconds from now it is over, whatever they do.</summary>
    public bool LosingThePlace => _placeGoing >= 0f;

    private void LoseThePlace(string cause, string why)
    {
        if (LosingThePlace || PlayerDead)
        {
            return;
        }

        (_placeGoing, _placeBlasts, _placeCause, _placeWhy) = (0f, 0, cause, why);
    }

    /// <summary>Something has gone off: in the air that is the beginning of the end, however far away it was.</summary>
    private void LoseThePlane()
    {
        if (Level.Def.Mission?.Cabin?.LostToBlast is { Length: > 0 } why)
        {
            LoseThePlace(DeathCauses.PlaneExplosion, why);
        }
    }

    private bool IsFuel(int prop)
    {
        if (Level.Def.Mission?.Fuel is not FuelDef fuel)
        {
            return false;
        }

        _isFuel ??= [.. Level.Props.Select(one => Array.IndexOf(fuel.Props, one.Def.Id) >= 0)];
        return _isFuel[prop];
    }

    /// <summary>A round or a blast has got to some of the fuel: the player's sets it off, and nobody else's does anything.</summary>
    private void StrikeFuel(int prop, bool byPlayer)
    {
        if (!byPlayer || State.PropGone[prop])
        {
            return;
        }

        PropDef fuel = Level.Props[prop].Def;
        State.PropGone[prop] = true;
        _chain.Add((new Blast((fuel.Min + fuel.Max) / 2f, Level.Props[prop].Room, DrumRadius, DrumDamage), LosingThePlace ? ChainSeconds : 0f));
        LoseThePlace(DeathCauses.FuelExplosion, Level.Def.Mission!.Fuel!.Message);
    }

    private void StepLosingThePlace(float stepSeconds)
    {
        if (!LosingThePlace || PlayerDead)
        {
            return;
        }

        _placeGoing += stepSeconds;
        while (_placeBlasts < LostBlastsAt.Length && _placeGoing >= LostBlastsAt[_placeBlasts])
        {
            // One to one side, one to the other, each nearer than the last.
            float share = (1f - (float)_placeBlasts / LostBlastsAt.Length) * (_placeBlasts % 2 == 0 ? 1f : -1f);
            _placeBlasts++;
            BlastTowardsThePlayer(share);
        }

        if (_placeGoing >= PlaneLostSeconds)
        {
            BlastTowardsThePlayer(0f);
            KillPlayer(_placeWhy, Vector3.UnitY, _placeCause);
            _placeGoing = PlayerDead ? _placeGoing : -1f;
        }
    }

    /// <summary>One blast of the chain, at a share of the way from the player to where it began, or nearer if there is no room that far.</summary>
    private void BlastTowardsThePlayer(float share)
    {
        Vector3 here = Player.Position + Vector3.UnitY * LostBlastHeight, away = Vector3.UnitX * (PlaneBlastsFrom * share);
        if (Level.Def.Mission?.Fuel is FuelDef fuel)
        {
            Vector2 out2 = new Vector2(here.X, here.Z) - fuel.Round;
            Vector2 round = fuel.Round + Vector2.Transform(out2, Matrix3x2.CreateRotation(FuelBlastsFrom * share * MathF.PI / 180f));
            away = new Vector3(round.X, here.Y, round.Y) - here;
        }

        for (int halved = 0; halved < 3 && Level.FindRoom(here + away, Player.Room) < 0; halved++)
        {
            away /= 2f;
        }

        Explode(Level.FindRoom(here + away, Player.Room) < 0 ? here : here + away, DrumRadius, DrumDamage);
    }
}
