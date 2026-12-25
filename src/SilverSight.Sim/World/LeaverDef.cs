namespace SilverSight.Sim.World;

/// <summary>
/// Someone who makes for the way out by themselves once an objective is done (WORKSHOP: Quill, when he
/// has packed). They must be a civilian. They walk to the mission's way out as a freed hostage does,
/// stand a moment, and are gone; a shot near them puts them on the floor for a few seconds first.
/// </summary>
/// <param name="Who">The figure's id.</param>
/// <param name="After">The id of the objective that sends them.</param>
public sealed record LeaverDef(string Who, string After)
{
    /// <summary>What they say as they set off, as a line of the story; empty for nothing.</summary>
    public string Line { get; init; } = string.Empty;
}
