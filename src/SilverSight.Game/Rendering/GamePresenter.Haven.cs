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

    /// <summary>
    /// What a missile throws off behind it, like an explosion that goes on for as long as it is lit: pieces of fire and of smoke a second,
    /// how wide each gets in metres, how fast it is thrown down in metres a second, and how near the player must be for any. First guesses.
    /// </summary>
    public const float LaunchFires = 85f, LaunchPuffs = 26f, LaunchFireWide = 3f, LaunchPuffWide = 5.5f, LaunchThrown = 13f, LaunchSeenWithin = 60f;

    /// <summary>How big a puff a patch of floor goes up with, as an explosion's reach in metres. A first guess.</summary>
    public const float CatchPuffMetres = 2.4f;

    private float _launchFiresDue, _launchPuffsDue, _launchFlickerIn, _launchWasUp;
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

    /// <summary>The trail of whichever missile the player is near enough to see go: fire out of its foot, and the smoke that is left of it.</summary>
    private void LaunchTrail(GameSim sim, float frameSeconds)
    {
        if (!ReferenceEquals(_launchOf, sim.Level))
        {
            _launchOf = sim.Level;
            _launchFlames = sim.Level.Def.Mission?.Ramp is null ? []
                : [.. Enumerable.Range(0, sim.Level.Props.Count).Where(i => sim.Level.Props[i].Def.Id.StartsWith("flame.", StringComparison.Ordinal))];
        }

        // The nearest that is lit. There is only ever one in sight, and the pieces are wanted for that one.
        int nearest = -1;
        float metres = LaunchSeenWithin;
        foreach (int prop in _launchFlames)
        {
            PropDef one = sim.Level.Props[prop].Def;
            N.Vector3 along = (one.Min + one.Max) / 2f - sim.Player.Eye;
            float away = new N.Vector2(along.X, along.Z).Length();
            if (!sim.State.PropGone[prop] && sim.Seconds > 1.0 && away < metres)
            {
                (nearest, metres) = (prop, away);
            }
        }

        if (nearest < 0)
        {
            (_launchFiresDue, _launchPuffsDue, _launchFlickerIn, _launchWasUp) = (0f, 0f, 0f, 0f);
            return;
        }

        PropDef flame = sim.Level.Props[nearest].Def;
        float up = sim.State.PropShift[nearest].Y, rose = MathF.Max(0f, up - _launchWasUp), across = (flame.Max.X - flame.Min.X) / 2f;
        _launchWasUp = up;
        N.Vector3 mouth = new((flame.Min.X + flame.Max.X) / 2f, flame.Max.Y + up, (flame.Min.Z + flame.Max.Z) / 2f);
        _launchFiresDue = MathF.Min(6f, _launchFiresDue + LaunchFires * frameSeconds);
        for (; _launchFiresDue >= 1f; _launchFiresDue -= 1f)
        {
            _effects.AddThrownFire(mouth, across, rose, LaunchThrown, LaunchFireWide);
        }

        _launchPuffsDue = MathF.Min(3f, _launchPuffsDue + LaunchPuffs * frameSeconds);
        for (; _launchPuffsDue >= 1f; _launchPuffsDue -= 1f)
        {
            // One this side and one that, each of its own size: in a line they looked like a stack of plates.
            float turn = ++_launchPuff * 2.4f, off = across * (0.6f + 0.5f * MathF.Sin(_launchPuff * 1.7f));
            N.Vector3 at = new(mouth.X + off * MathF.Cos(turn), mouth.Y - (flame.Max.Y - flame.Min.Y) + MathF.Sin(_launchPuff * 5.3f), mouth.Z + off * MathF.Sin(turn));
            _effects.AddSmoke(at, LaunchPuffWide * (0.8f + 0.3f * MathF.Sin(_launchPuff * 3.1f)), 2.8f, new Color(206, 200, 196), burning: false);
        }

        // It lights the shaft, and not steadily.
        _launchFlickerIn -= frameSeconds;
        if (_launchFlickerIn <= 0f && !Calm)
        {
            _launchFlickerIn = 0.09f;
            _lights.AddFlash(sim.Level, sim.State, mouth - N.Vector3.UnitY * 2f, 12f);
        }
    }
}
