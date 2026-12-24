namespace SilverSight.Game.Debug;

/// <summary>Counts frames, scene redraws and sim steps, and reports rates averaged over a short window.</summary>
public sealed class FrameStats
{
    /// <summary>How often the rates update, in seconds. Long enough to read, short enough to notice a hitch.</summary>
    public const double WindowSeconds = 0.5;

    private double _elapsed;
    private int _frames;
    private int _redraws;
    private int _steps;

    /// <summary>Frames presented per second.</summary>
    public double FramesPerSecond { get; private set; }

    /// <summary>3D scene redraws per second.</summary>
    public double RedrawsPerSecond { get; private set; }

    /// <summary>Sim steps per second; 60 when the game keeps up.</summary>
    public double StepsPerSecond { get; private set; }

    /// <summary>True when the rates changed on the last <see cref="AddFrame"/>, so text only needs rebuilding then.</summary>
    public bool Updated { get; private set; }

    /// <summary>Records one frame.</summary>
    /// <param name="frameSeconds">Real time the frame took.</param>
    /// <param name="steps">Sim steps run this frame.</param>
    /// <param name="redrew">Whether the 3D scene was redrawn.</param>
    public void AddFrame(double frameSeconds, int steps, bool redrew)
    {
        _elapsed += Math.Max(0, frameSeconds);
        _frames++;
        _steps += steps;
        _redraws += redrew ? 1 : 0;
        Updated = false;

        // A little tolerance, so 30 frames of 1/60 s count as half a second despite rounding.
        if (_elapsed + 1e-9 < WindowSeconds)
        {
            return;
        }

        FramesPerSecond = _frames / _elapsed;
        RedrawsPerSecond = _redraws / _elapsed;
        StepsPerSecond = _steps / _elapsed;
        _elapsed = 0;
        _frames = 0;
        _redraws = 0;
        _steps = 0;
        Updated = true;
    }
}
