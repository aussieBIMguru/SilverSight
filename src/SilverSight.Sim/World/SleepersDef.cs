using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// People asleep in their beds who may wake (MANSION; Gavin, 29 Dec 2026: "maybe just keycards in bedrooms and you have to sneak
/// to avoid waking them in their rooms"). Running in the room wakes one almost at once and walking near the bed before long;
/// crouched feet don't, short of the bedside itself. A gun does. Whoever wakes gets out of bed and
/// runs for the front door, and once out of their own room raises the alarm, or when that is cut off, the nearest men. A blow
/// on the way stops them, and does not count as hurting them. Every number is a first guess.
/// </summary>
/// <param name="All">Who is asleep.</param>
public sealed record SleepersDef(SleeperDef[] All)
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

    /// <summary>Ids of the pads they run to, one after another. Name the head of a stair if there is a shorter way through a door that is locked: they don't know that it is.</summary>
    public string[] RunsTo { get; init; } = [];

    /// <summary>How many men come to the shout when there is no alarm left to ring.</summary>
    public int Brings { get; init; } = 2;
}

/// <summary>Somebody asleep, and which side of the bed they get out of.</summary>
/// <param name="Id">The civilian's id.</param>
/// <param name="Beside">The floor beside the bed, clear to stand on.</param>
/// <param name="YawDegrees">Which way they face, sitting on the edge.</param>
public sealed record SleeperDef(string Id, Vector3 Beside, float YawDegrees);
