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

    /// <summary>True for somebody in a hurry (COMMAND's squads, off to the works next door).</summary>
    public bool Runs { get; init; }

    /// <summary>
    /// The id of a hidden figure who is there from then on: the same person, somewhere else. They have got there once so many seconds have gone by since
    /// they set off and the player isn't looking at them, or as soon after that as they are out of sight. Null for nobody.
    /// </summary>
    public string? Becomes { get; init; }

    /// <summary>What the screen says if they were put to sleep on the way, and have been found and woken so that they can be in the other place.</summary>
    public string Found { get; init; } = "SOMEBODY HAS BEEN FOUND ASLEEP, AND WOKEN";

    /// <inheritdoc cref="Becomes"/>
    public float BecomesSeconds { get; init; } = 5f;
}