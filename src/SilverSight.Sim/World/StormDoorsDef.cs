using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Doors a friendly team blows in and goes through (FORTRESS, R55; Gavin, 30 Dec 2026: "a forward assault team, who use charges and half
/// the team either side to storm the main villa"). The team is the mission's <see cref="AlliesDef"/>: once enough of them stand at the
/// first of their lines, or it has been long enough, the charges are set and counted down, and the doors go. The blast is for the doors:
/// it hurts nobody, since nobody can be asked to know how far off to stand. Every number is a first guess.
/// </summary>
/// <param name="Doors">The ids of the props that are the doors, made with <see cref="LevelBuilder.Barrier"/>.</param>
/// <param name="At">Where the charges go off.</param>
public sealed record StormDoorsDef(string[] Doors, Vector3 At)
{
    /// <summary>How many of the team must be at their places.</summary>
    public int Ready { get; init; } = 4;

    /// <summary>How near its place each must be to count, in metres.</summary>
    public float ReadyMetres { get; init; } = 1.6f;

    /// <summary>The longest they wait for that once they have come in, in seconds.</summary>
    public float WaitSeconds { get; init; } = 14f;

    /// <summary>Seconds from the charges being set to the doors going.</summary>
    public float FuseSeconds { get; init; } = 4f;

    /// <summary>What the screen says as they are set.</summary>
    public string Message { get; init; } = "CHARGES SET: STAND CLEAR";

    /// <summary>How big the blast is drawn, in metres.</summary>
    public float BlastMetres { get; init; } = 5f;

    /// <summary>The <see cref="GuardDef.Wave"/> of the men inside, who are up and ready as the doors go; 0 for none.</summary>
    public int Wave { get; init; }
}
