using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Customs (AIRPORT; Gavin, 29 Dec 2026): everything the player carries goes in a tray and along a belt through a
/// scanner while they walk through the arch beside it. A friend can blind the scanner, but only for a short window that
/// comes round again and is counted down on screen. Put in outside it, the tray is stopped and handed back with a remark.
/// </summary>
/// <param name="Rooms">Ids of the rooms the count is shown in; it starts the first time the player stands in one.</param>
/// <param name="Tray">Where the tray is put on the belt, at the height of the belt.</param>
/// <param name="End">Where the tray comes out.</param>
public sealed record ScreeningDef(string[] Rooms, Vector3 Tray, Vector3 End)
{
    /// <summary>What the ids of the staged props that are the tray and the case in it start with: drawn only while the case is out of the player's hands.</summary>
    public string Case { get; init; } = "tray.";

    /// <summary>The arch's door, as a point in plan, and the height of its floor: let go when the case is on its way through.</summary>
    public Vector2 Arch { get; init; }

    /// <inheritdoc cref="Arch"/>
    public float ArchY { get; init; }

    /// <summary>Seconds before the first window, once the player is there.</summary>
    public float FirstSeconds { get; init; } = 14f;

    /// <summary>Seconds the scanner is blind for, by clearance, easiest first.</summary>
    public float[] BlindSeconds { get; init; } = [16f, 12f, 9f];

    /// <summary>Seconds it sees for between two windows.</summary>
    public float SeesSeconds { get; init; } = 16f;

    /// <summary>Seconds the tray takes along the belt.</summary>
    public float BeltSeconds { get; init; } = 6f;

    /// <summary>How far along the belt a tray is stopped when the scanner can see, as a share; and the seconds until it is handed back.</summary>
    public float StoppedAt { get; init; } = 0.4f;

    /// <inheritdoc cref="StoppedAt"/>
    public float StoppedSeconds { get; init; } = 3.5f;

    /// <summary>The figure at the scanner, what they say as the tray goes in, and what they say each time they stop it, in turn.</summary>
    public string Officer { get; init; } = string.Empty;

    /// <inheritdoc cref="Officer"/>
    public string ThroughLine { get; init; } = string.Empty;

    /// <inheritdoc cref="Officer"/>
    public string[] StopLines { get; init; } = [];

    /// <summary>The figure who sees the player off once they have their case again, and what they say.</summary>
    public string Greeter { get; init; } = string.Empty;

    /// <inheritdoc cref="Greeter"/>
    public string GreetLine { get; init; } = string.Empty;
}
