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

    /// <summary>Seconds after that objective, or that clock.</summary>
    public float AfterSeconds { get; init; }

    /// <summary>The id of a clock whose running out cuts it as well (<see cref="SceneChangeDef.WhenClockOut"/>). Null for none.</summary>
    public string? WhenClockOut { get; init; }

    /// <summary>What the screen says as it goes; empty says nothing.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>Emergency lighting that comes on some way into it (FORTRESS, R55); null for none.</summary>
    public EmergencyDef? Emergency { get; init; }
}

/// <summary>Lamps on a supply of their own, dark until an objective is done with the power off: a house's emergency lighting.</summary>
/// <param name="After">The id of the objective.</param>
/// <param name="Lamps">Ids of the lamps: dark from the start of the level until then.</param>
public sealed record EmergencyDef(string After, string[] Lamps)
{
    /// <summary>Ids of the rooms that are less dark for it.</summary>
    public string[] Rooms { get; init; } = [];

    /// <summary>What there then is of those rooms' own light, 0 to 1. A first guess.</summary>
    public float AmbientShare { get; init; } = 0.4f;

    /// <summary>Seconds after the objective.</summary>
    public float AfterSeconds { get; init; } = 1.5f;

    /// <summary>What the screen says; empty says nothing.</summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>An alarm nobody presses: it rings of itself once an objective is done (FORTRESS, R55).</summary>
/// <param name="After">The id of the objective.</param>
/// <param name="AfterSeconds">Seconds after it.</param>
public sealed record BellDef(string After, float AfterSeconds = 0f);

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

    /// <summary>Ids of rooms lit too brightly for them, always: the picture is drowned until they come off. Emergency lighting does it wherever it is.</summary>
    public string[] TooBrightIn { get; init; } = [];

    /// <summary>What the screen says as it happens to somebody wearing them.</summary>
    public string TooBrightHint { get; init; } = "TOO BRIGHT FOR NIGHT VISION: PRESS G";
}