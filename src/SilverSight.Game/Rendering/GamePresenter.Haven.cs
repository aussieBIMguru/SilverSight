using Microsoft.Xna.Framework;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// What HAVEN adds to the picture (R57): the smoke a missile leaves in its silo, and what the player feels in the back of the plane as it
// rolls and as the wave catches it. What comes down behind it is BlastView's.
public sealed partial class GamePresenter
{
    /// <summary>How hard a plane rolling flat out shakes, and how far the snow the wave throws up hides everything at its thickest, each 0 to 1. First guesses.</summary>
    public const float RollShake = 0.32f, WaveHides = 0.72f;

    /// <summary>Puffs of smoke a second under a missile that is lit, how wide each gets in metres, and how near the player must be for any. First guesses.</summary>
    public const float LaunchPuffs = 14f, LaunchPuffWide = 6f, LaunchSeenWithin = 34f;

    private float _launchPuffsDue;
    private int _launchPuff;
    private Level? _launchOf;
    private int[] _launchFlames = [];

    /// <summary>How hard the plane shakes the view at this moment, 0 to 1: the runway while it is on it, and then the wave. Pure.</summary>
    public static float PlaneShake(GameSim sim)
    {
        if (!sim.RampMoving || sim.Level.Def.Mission?.Ramp is not RampDef ramp)
        {
            return 0f;
        }

        float rolling = sim.RampOffset.Y <= 0.01f ? RollShake * sim.RampSpeed / ramp.TopSpeed : 0f;
        return MathF.Max(rolling, sim.RampShake);
    }

    /// <summary>How far the wave's snow hides what is behind the plane, 0 to 1. Pure.</summary>
    public static float WaveWhite(GameSim sim) => WaveHides * sim.RampShake * sim.RampShake;

    /// <summary>Smoke round the foot of whichever missile the player is near enough to see go.</summary>
    private void LaunchSmoke(GameSim sim, float frameSeconds)
    {
        if (!ReferenceEquals(_launchOf, sim.Level))
        {
            _launchOf = sim.Level;
            _launchFlames = sim.Level.Def.Mission?.Ramp is null ? []
                : [.. Enumerable.Range(0, sim.Level.Props.Count).Where(i => sim.Level.Props[i].Def.Id.StartsWith("flame.", StringComparison.Ordinal))];
        }

        if (_launchFlames.Length == 0)
        {
            return;
        }

        _launchPuffsDue = MathF.Min(3f, _launchPuffsDue + LaunchPuffs * frameSeconds);
        while (_launchPuffsDue >= 1f)
        {
            _launchPuffsDue -= 1f;
            int prop = _launchFlames[_launchPuff++ % _launchFlames.Length];
            if (sim.State.PropGone[prop])
            {
                continue;
            }

            PropDef flame = sim.Level.Props[prop].Def;
            N.Vector3 at = (flame.Min + flame.Max) / 2f + sim.State.PropShift[prop];
            if (N.Vector3.Distance(at, sim.Player.Eye) <= LaunchSeenWithin)
            {
                _effects.AddSmoke(at with { Y = flame.Min.Y + sim.State.PropShift[prop].Y }, LaunchPuffWide, 2.6f, new Color(206, 200, 196), burning: true);
            }
        }
    }
}
