namespace SilverSight.Sim.World;

/// <summary>
/// More about a hostage in a level where people are held on several floors and go to safety by themselves
/// while the player goes on (SIEGE, R41): what the screen calls them, and when they set off. Every number
/// is a first guess.
/// </summary>
/// <param name="Name">What the screen calls them when they are freed, safe or dead: "HASK", "A READER". Empty for one of a number, whom nothing is to pick out.</param>
public sealed record HeldDef(string Name)
{
    /// <summary>
    /// Once freed they stay put while anyone set against the player is on his feet at this height or
    /// above, in metres: their own floor and the way up from it. Null sets off at once.
    /// </summary>
    public float? ClearFromY { get; init; }

    /// <summary>
    /// How far above or below them the player must be, in metres, to have left them to it. After
    /// <see cref="AwaySeconds"/> of that they are counted safe wherever they had got to: nobody has to go
    /// back and see them up the stairs. 0 for never.
    /// </summary>
    public float AwayMetres { get; init; } = 2.5f;

    /// <inheritdoc cref="AwayMetres"/>
    public float AwaySeconds { get; init; } = 5f;

    /// <summary>True for somebody who is safe the moment they are untied and stays where they are: they bolt the door behind the player (CHAMBERS).</summary>
    public bool Stays { get; init; }

    /// <summary>
    /// The outfit they are seen in until they are untied, on the same build as their own, or null: a bag over the
    /// head that comes off with the ropes (UNDERWORKS).
    /// </summary>
    public string? UntilFreedWears { get; init; }

    /// <summary>What they say as they are untied; empty for nothing.</summary>
    public string Says { get; init; } = string.Empty;
}
