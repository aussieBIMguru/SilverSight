namespace SilverSight.Sim.World;

/// <summary>
/// A sea that leans and lifts round a level that is a ship (FREIGHTER, R34). The level stands still and
/// level, as it must for everything that is walked on; what a roll looks like from her own deck is the
/// sea coming up on one side as it goes down on the other, and the sky leaning with it. So the sea's
/// sheet and the sky are turned a little about a line along the ship, back and forth, and the sheet
/// lifts and falls: only looked at, never stood in. Pure of the level's clock. Every number is a first
/// guess until played.
/// </summary>
/// <param name="AxisZ">The line the sea leans about, as a Z: the ship's middle line, which runs along X.</param>
public sealed record SeaSwayDef(float AxisZ)
{
    /// <summary>How far the sea leans each way at the most, in degrees, and the seconds one whole roll takes.</summary>
    public float RollDegrees { get; init; } = 1.4f;

    /// <inheritdoc cref="RollDegrees"/>
    public float RollSeconds { get; init; } = 9f;

    /// <summary>How far the whole sea lifts and falls each way, in metres, and the seconds one lift and fall takes.</summary>
    public float HeaveMetres { get; init; } = 0.12f;

    /// <inheritdoc cref="HeaveMetres"/>
    public float HeaveSeconds { get; init; } = 6.3f;

    /// <summary>The sea's lean at a moment, in radians: positive lifts the water on the side of greater Z.</summary>
    public float RollAt(double seconds) =>
        RollSeconds <= 0f ? 0f : RollDegrees * MathF.PI / 180f * MathF.Sin((float)(seconds % RollSeconds) / RollSeconds * MathF.Tau);

    /// <summary>How far the whole sea is lifted at a moment, in metres.</summary>
    public float HeaveAt(double seconds) =>
        HeaveSeconds <= 0f ? 0f : HeaveMetres * MathF.Sin((float)(seconds % HeaveSeconds) / HeaveSeconds * MathF.Tau);

    /// <summary>How far above its own level the sea's surface is at a Z, at a moment, in metres.</summary>
    public float LiftAt(float z, double seconds) => HeaveAt(seconds) + MathF.Tan(RollAt(seconds)) * (z - AxisZ);

    /// <summary>The most the surface is ever lifted, or dropped, at a Z.</summary>
    public float MostLiftAt(float z) => HeaveMetres + MathF.Tan(RollDegrees * MathF.PI / 180f) * MathF.Abs(z - AxisZ);
}
