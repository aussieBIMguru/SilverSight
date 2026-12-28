namespace SilverSight.Sim.World;

/// <summary>
/// People asleep in their beds who may wake (MANSION; Gavin, 29 Dec 2026: "maybe just keycards in bedrooms and you have to sneak
/// to avoid waking them in their rooms"). Running in the room wakes one almost at once and walking near the bed before long;
/// crouched feet don't, short of the bedside itself. A gun does. Whoever wakes shouts: the house's alarm, or once that is cut
/// off, the nearest men. Every number is a first guess.
/// </summary>
/// <param name="Ids">Ids of the civilians who are asleep.</param>
public sealed record SleepersDef(string[] Ids)
{
    /// <summary>Seconds of running about in the room, and of walking near the bed, that wake one.</summary>
    public float RunSeconds { get; init; } = 0.7f;

    /// <inheritdoc cref="RunSeconds"/>
    public float WalkSeconds { get; init; } = 2.2f;

    /// <summary>Seconds of crouching about right against the bed that wake one.</summary>
    public float CreepSeconds { get; init; } = 6f;

    /// <summary>How near the bed walking is heard, and creeping, in metres. Running is heard all over the room.</summary>
    public float WalkMetres { get; init; } = 5f;

    /// <inheritdoc cref="WalkMetres"/>
    public float CreepMetres { get; init; } = 1f;

    /// <summary>What share of a loud shot's own carrying distance wakes a sleeper elsewhere in the house. In the room with them a silenced one does too, this near.</summary>
    public float ShotShare { get; init; } = 0.5f;

    /// <inheritdoc cref="ShotShare"/>
    public float QuietShotMetres { get; init; } = 7f;

    /// <summary>Seconds of quiet in which one who has all but woken settles again.</summary>
    public float SettleSeconds { get; init; } = 8f;

    /// <summary>How many men come to the shout when there is no alarm left to ring.</summary>
    public int Brings { get; init; } = 2;
}