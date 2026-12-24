namespace SilverSight.Game.Input;

/// <summary>How devices turn into look. All first guesses until played.</summary>
/// <param name="MouseRadiansPerCount">Turn per mouse count. 0.0022 is about 0.13° a count.</param>
/// <param name="StickYawRadiansPerSecond">Turn speed with the right stick fully over.</param>
/// <param name="StickPitchRadiansPerSecond">Tilt speed with the right stick fully up or down.</param>
/// <param name="StickCurve">Power applied to stick travel, so small pushes aim finely. 1 is linear.</param>
/// <param name="InvertY">Pushing forward looks down.</param>
public sealed record LookTuning(
    float MouseRadiansPerCount,
    float StickYawRadiansPerSecond,
    float StickPitchRadiansPerSecond,
    float StickCurve,
    bool InvertY)
{
    /// <summary>The defaults.</summary>
    public static LookTuning Default { get; } = new(
        MouseRadiansPerCount: 0.0022f,
        StickYawRadiansPerSecond: 3.0f,
        StickPitchRadiansPerSecond: 2.0f,
        StickCurve: 2.0f,
        InvertY: false);
}
