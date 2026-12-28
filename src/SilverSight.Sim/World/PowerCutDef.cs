namespace SilverSight.Sim.World;

/// <summary>
/// The lights of a whole building going out in one moment, and coming back (CHAMBERS, R44). Every lamp in
/// the rooms it names goes dark, and with them the light those rooms have of their own
/// (<see cref="RoomDef.Ambient"/>). A breaker box, an objective or the sim's own say-so
/// (<see cref="GameSim.SetPower"/>) can each bring it about.
/// </summary>
/// <param name="Id">Stable name.</param>
public sealed record PowerCutDef(string Id)
{
    /// <summary>Ids of the rooms it darkens. Empty for every room that has a roof over it.</summary>
    public string[] Rooms { get; init; } = [];

    /// <summary>Ids of lamps that stay lit: on a supply of their own.</summary>
    public string[] Keeps { get; init; } = [];

    /// <summary>What is left of the rooms' own light, 0 to 1. A first guess: shapes near by, and no more.</summary>
    public float AmbientShare { get; init; } = 0.07f;

    /// <summary>The id of a breaker box: the power is off while the box is, and back when it is switched back. Null for none.</summary>
    public string? Breaker { get; init; }

    /// <summary>The id of an objective that cuts it when done. Null for none.</summary>
    public string? After { get; init; }

    /// <summary>What the screen says as it goes; empty says nothing.</summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>
/// Night vision goggles (CHAMBERS, R44): the Gadget button pulls them down and pushes them up. Through
/// them the dark can be seen in, green and grainy, and anything bright is too bright.
/// </summary>
public sealed record GogglesDef
{
    /// <summary>The id of the item that is them: they can't be worn until it has been picked up. Null has them from the start.</summary>
    public string? Item { get; init; }

    /// <summary>What the screen says once they can be worn: which button.</summary>
    public string Hint { get; init; } = "NIGHT VISION: PRESS G";
}