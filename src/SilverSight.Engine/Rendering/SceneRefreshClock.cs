namespace SilverSight.Engine.Rendering;

/// <summary>
/// Decides when the 3D scene is redrawn. Late-90s consoles often redrew the 3D scene at 20 or 30 Hz while the
/// HUD and game ran at 60, which gives a choppy look. Only the 3D redraw is throttled; the sim and HUD never are.
/// </summary>
/// <remarks>Copied from PolyGunner.</remarks>
public sealed class SceneRefreshClock
{
    /// <summary>Rates at or above this are treated as "redraw every frame".</summary>
    public const int EveryFrameThreshold = 60;

    /// <summary>Tolerance so 3 × (1/60) counts as reaching 1/20 despite floating point error.</summary>
    private const double Epsilon = 1e-6;

    private double _accumulator;
    private bool _forceNext = true;

    /// <summary>Advances the clock by real elapsed time and returns true when the scene should be redrawn.</summary>
    /// <param name="elapsedSeconds">Real time since the previous call.</param>
    /// <param name="refreshHz">Target scene refresh rate in Hz.</param>
    public bool Tick(double elapsedSeconds, int refreshHz)
    {
        if (_forceNext)
        {
            _forceNext = false;
            _accumulator = 0;
            return true;
        }

        if (refreshHz >= EveryFrameThreshold || refreshHz <= 0)
        {
            return true;
        }

        double interval = 1.0 / refreshHz;
        _accumulator += Math.Max(0, elapsedSeconds);

        if (_accumulator + Epsilon < interval)
        {
            return false;
        }

        _accumulator -= interval;

        // If we fell more than a whole interval behind, don't burst-redraw; just resync.
        if (_accumulator >= interval)
        {
            _accumulator = 0;
        }

        return true;
    }

    /// <summary>Forces a redraw on the next tick (after a resolution or setting change).</summary>
    public void ForceRefresh() => _forceNext = true;
}
