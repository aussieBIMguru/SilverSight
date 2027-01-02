using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// The Overloader (HOTEL; Gavin, 2 Jan 2027): a box that goes on a wall and puts the building's wiring through whoever is standing by it.
/// The Gadget button fixes it there, and the same button, from anywhere, sets it off. It is taken back with Use, before or after, and has
/// to be taken back to be used again. Only setting it off costs a shock. Nobody is killed by it. Every number is a first guess.
/// </summary>
/// <param name="Item">The id of the quest item it is picked up as: until then there isn't one.</param>
public sealed record OverloaderDef(string Item)
{
    /// <summary>How many times it can be set off in all.</summary>
    public int Shocks { get; init; } = 3;

    /// <summary>How far from it somebody is still caught, in metres across the floor.</summary>
    public float ShockMetres { get; init; } = 1.9f;

    /// <summary>What the screen says, once, as it is picked up: which button it is on.</summary>
    public string Hint { get; init; } = "THE OVERLOADER: GADGET SETS IT ON A WALL, AND SETS IT OFF";
}

/// <summary>A switchboard on a wall that a partner can blow (<see cref="Favour.Switchboard"/>): once, and no more than one to a room.</summary>
/// <param name="Id">The id of its prop. One with the same id and <see cref="BlownSuffix"/> is there instead once it has blown.</param>
/// <param name="Room">The id of the room it is in.</param>
/// <param name="At">Its middle, just off the wall.</param>
public sealed record SwitchboardDef(string Id, string Room, Vector3 At)
{
    /// <summary>What is put after <see cref="Id"/> for the prop that is burnt out.</summary>
    public const string BlownSuffix = ".blown";

    /// <summary>How far from it somebody is still caught, in metres across the floor. A first guess.</summary>
    public float ShockMetres { get; init; } = 2.2f;
}

/// <summary>
/// A cradle on the outside of a building, which the player takes down and not up again (HOTEL). It is in the level twice, alike: at the
/// top (<see cref="Top"/>), there to be stood in until it sets off, and where it stops, there from the moment it does and drawn on its
/// way down to there. The player is carried with it, looking about and doing nothing else. Whoever is left above has been left behind.
/// Every number is a first guess.
/// </summary>
/// <param name="Props">The start of the ids of its props where it stops. None of <see cref="Top"/> may start so.</param>
/// <param name="Device">The id of the device that sends it down.</param>
/// <param name="Metres">How far it goes.</param>
public sealed record CradleDef(string Props, string Device, float Metres)
{
    /// <summary>The start of the ids of the same props at the top.</summary>
    public required string Top { get; init; }

    /// <summary>How fast it goes, in metres a second, and seconds to get up to that.</summary>
    public float MetresPerSecond { get; init; } = 2f;

    /// <inheritdoc cref="MetresPerSecond"/>
    public float RampSeconds { get; init; } = 1.5f;

    /// <summary>What the screen says as it sets off, and as it stops: a radio line if it begins as one does.</summary>
    public string StartMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="StartMessage"/>
    public string StopMessage { get; init; } = string.Empty;
}

/// <summary>
/// For a mission in which the player passes for one of the crowd to begin with and again at the end, and is an intruder in between
/// (HOTEL: a guest as far as the room, and a guest again on the way out).
/// </summary>
/// <param name="From">The id of the objective after which nobody is fooled.</param>
/// <param name="Until">The id of the objective after which everybody is again, whoever saw what meanwhile.</param>
public sealed record CoverGapDef(string From, string Until);
