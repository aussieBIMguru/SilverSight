namespace SilverSight.Sim.World;

/// <summary>
/// A street full of people who run (STREETS, R42). At the first shot or blast near enough, everyone who can
/// makes for the nearest way off (<see cref="MissionDef.FleeTo"/>) and is gone; a few drop where they are
/// first and run a moment later. Nobody comes back, so a street empties and stays empty. The sight of a gun
/// alone moves nobody: in the rain, on the way to work, who looks? Every number is a first guess.
/// </summary>
public sealed record CrowdDef
{
    /// <summary>How near a shot or a blast frightens them, in metres.</summary>
    public float FrightMetres { get; init; } = 25f;

    /// <summary>
    /// True if they only make for a way off that is on the floor they are on: in AIRPORT the passengers go back to the doors they
    /// came in by, and not down through the staff's rooms to where the shooting is going.
    /// </summary>
    public bool KeepsToItsFloor { get; init; }

    /// <summary>How fast they run, in metres a second.</summary>
    public float RunSpeed { get; init; } = 4.4f;

    /// <summary>One in this many drops to the ground before running; 0 for none.</summary>
    public int CrouchOneIn { get; init; } = 5;

    /// <summary>Seconds one who dropped stays down.</summary>
    public float CrouchSeconds { get; init; } = 2.5f;

    /// <summary>Seconds after reaching the way off before they are gone, if the player cannot see them.</summary>
    public float GoneSeconds { get; init; } = 0.4f;

    /// <summary>Seconds after which they are gone though the player can: in at the door they ran to.</summary>
    public float GoneInSightSeconds { get; init; } = 2f;
}
