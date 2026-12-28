using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A tide that comes in (CAVES; TideDef): the water's height from the clock, the slow wade through it,
// and what happens to someone who stays where it is over their head.
public sealed partial class GameSim
{
    /// <summary>Seconds between one hurt from drowning and the next: it comes in gulps, not every step.</summary>
    public const float DrownEverySeconds = 0.5f;

    private double _tideTurnedAt = -1.0;
    private bool _tideLetGo;
    private int _tideMarksSaid;
    private float _drownIn;

    /// <summary>True once the tide has turned and its clock is running.</summary>
    public bool TideTurned => _tideTurnedAt >= 0.0;

    /// <summary>Seconds since the tide turned; 0 before it has.</summary>
    public float TideSeconds => TideTurned ? (float)(Seconds - _tideTurnedAt) : 0f;

    /// <summary>True while the water waits at its holding height for the player to get past the last low place.</summary>
    public bool TideHeld => Level.Def.Tide is { HoldY: not null } tide && !_tideLetGo && HoldsAt(tide);

    /// <summary>The height of the water now. Far below everything where there is no tide.</summary>
    public float TideY => Level.Def.Tide is TideDef tide ? tide.LevelAt(TideTurned ? Seconds - _tideTurnedAt : -1.0, TideHeld) : float.MinValue;

    /// <summary>How deep the water is over the player's feet, in metres; 0 where there is none.</summary>
    public float WaterDepth { get; private set; }

    /// <summary>How much of their pace the water leaves the player: 1 on dry ground.</summary>
    public float WadeScale { get; private set; } = 1f;

    /// <summary>True while the water is over the player's eyes.</summary>
    public bool Drowning { get; private set; }

    private void StepTide(float stepSeconds)
    {
        if (Level.Def.Tide is not TideDef tide)
        {
            return;
        }

        float x = Player.Position.X, z = Player.Position.Z;
        if (!TideTurned && (tide.StartBox.Length != 4 || TideDef.In(tide.StartBox, x, z)))
        {
            _tideTurnedAt = Seconds;
            if (tide.TurnMessage.Length > 0)
            {
                Messages.Add(tide.TurnMessage);
            }
        }

        if (!_tideLetGo && TideDef.In(tide.HoldUntilBox, x, z))
        {
            _tideLetGo = true;
        }

        float water = TideY;
        while (_tideMarksSaid < tide.Marks.Length && water >= tide.Marks[_tideMarksSaid].Y)
        {
            Messages.Add(tide.Marks[_tideMarksSaid++].Message);
        }

        // The water is only where the tide's part of the level is: beyond it the ground is dry however low.
        bool inWater = tide.Covers(x, z);
        WaterDepth = inWater ? MathF.Max(0f, water - Player.Position.Y) : 0f;
        WadeScale = WaterDepth > tide.WadeDepth ? tide.WadeScale : 1f;
        Drowning = inWater && !PlayerDead && water > Player.Eye.Y;
        if (!Drowning)
        {
            _drownIn = DrownEverySeconds;
            return;
        }

        _drownIn -= stepSeconds;
        if (_drownIn <= 0f)
        {
            _drownIn = DrownEverySeconds;
            HurtPlayer(tide.DrownPerSecond * DrownEverySeconds, Vector3.UnitY, Player.Eye, wound: false, DeathCauses.Drowning);
        }
    }

    /// <summary>Whether this clearance is one the water waits on.</summary>
    private bool HoldsAt(TideDef tide)
    {
        IReadOnlyList<Difficulty> all = Difficulty.All;
        int limit = -1, rank = -1;
        for (int i = 0; i < all.Count; i++)
        {
            limit = all[i].Name == tide.HoldUpto ? i : limit;
            rank = all[i].Name == Difficulty.Name ? i : rank;
        }

        return limit >= 0 && rank <= limit;
    }
}
