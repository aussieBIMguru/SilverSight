namespace SilverSight.Sim.World;

/// <summary>
/// One of the place's own people who has somewhere else to be once an objective is done, and may be met again there (FACTORY, R67: the
/// manager has finished with the mirrors and goes up to take a call; and has finished with the call, and walks away from the window).
/// They walk to a pad, which should be out of sight, and are gone. Unlike a <see cref="LeaverDef"/> they need not be a bystander.
/// </summary>
/// <param name="Who">The figure's id: one with a <see cref="GuardDef"/>.</param>
/// <param name="After">The id of the objective.</param>
/// <param name="Pad">The id of the pad they make for.</param>
public sealed record WalkOffDef(string Who, string After, string Pad)
{
    /// <summary>Seconds after <see cref="After"/> is done.</summary>
    public float AfterSeconds { get; init; } = 1.5f;

    /// <summary>The id of a hidden figure who is there from then on, so many seconds after they set off: the same person, somewhere else. Null for nobody.</summary>
    public string? Becomes { get; init; }

    /// <inheritdoc cref="Becomes"/>
    public float BecomesSeconds { get; init; } = 5f;
}