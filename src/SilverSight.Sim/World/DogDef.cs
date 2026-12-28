namespace SilverSight.Sim.World;

/// <summary>
/// A guard's dog (MANSION; Gavin, 28 Dec 2026: "guards with torches patrolling and dogs mighty be an
/// interesting mechanic, like they hunt you down? i dont like the idea of hurting animals though"). It runs
/// ahead of its handler, finds where the player is or has walked, runs them down and barks until somebody comes. A biscuit
/// is the way out of it. It never bites, and nothing in the game can hurt it.
/// </summary>
/// <param name="Id">Its name.</param>
/// <param name="Handler">The id of the guard whose dog it is.</param>
public sealed record DogDef(string Id, string Handler)
{
    /// <summary>Ids of the rooms that hold a scent: the grounds, and not the house.</summary>
    public string[] Ground { get; init; } = [];
}

/// <summary>
/// Floors that ring the alarm when the player treads on them, until an objective is done (MANSION; Gavin, 28 Dec 2026:
/// "floors are pressure alarmed on ground floor until then"). Furniture is not floor: whoever stands on a table rings nothing.
/// </summary>
/// <param name="Rooms">Ids of the rooms whose floors are wired.</param>
/// <param name="Until">The id of the objective that shuts them off.</param>
public sealed record PressureDef(string[] Rooms, string Until)
{
    /// <summary>What the screen says as one is trodden on.</summary>
    public string Message { get; init; } = "PRESSURE FLOOR";

    /// <summary>Ids of the lamps that say the floors are live. They go out when it is shut off.</summary>
    public string[] Lamps { get; init; } = [];

    /// <summary>Ids of the alarm buttons and cameras that go dead with it, for good. An alarm that is ringing stops.</summary>
    public string[] Bells { get; init; } = [];
}
