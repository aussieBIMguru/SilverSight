using System.Numerics;

namespace SilverSight.Sim;

// Falling (VIENNA's second review, 24 Dec 2026: walking off an eleven-metre roof cost nothing, so the
// ladders down were for show). A drop is measured from the highest point since the feet last had
// something under them to where they next do. Up to the safe drop it is free; beyond it each metre hurts.
public sealed partial class GameSim
{
    private float _fallFromY = float.NaN;

    private int _placedBefore;

    /// <summary>The length of the last drop that hurt, in metres; 0 if none has. For tests and the report.</summary>
    public float LastHardDropMetres { get; private set; }

    /// <summary>Measures a drop and hurts the player for the part of it beyond what is safe.</summary>
    private void StepFall()
    {
        float y = Player.Position.Y;
        // Stood somewhere lower by the level is not a fall.
        if (float.IsNaN(_fallFromY) || Player.TimesPlaced != _placedBefore)
        {
            _fallFromY = y;
            _placedBefore = Player.TimesPlaced;
        }

        if (Player.Swimming)
        {
            // Water breaks a fall, however far (R64).
            _fallFromY = y;
            return;
        }

        if (!Player.Grounded && !Player.OnLadder)
        {
            _fallFromY = MathF.Max(_fallFromY, y);
            return;
        }

        float drop = _fallFromY - y;
        _fallFromY = y;
        if (PlayerDead || Level.Def.NoFallDamage || drop <= Player.Tuning.SafeDropMetres)
        {
            return;
        }

        LastHardDropMetres = drop;
        HurtPlayer((drop - Player.Tuning.SafeDropMetres) * Player.Tuning.FallDamagePerMetre, -Vector3.UnitY, Player.Position, wound: false, DeathCauses.Fall);
        Messages.Add("A HARD FALL");
    }
}