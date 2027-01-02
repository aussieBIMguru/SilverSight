namespace SilverSight.Sim.World;

/// <summary>
/// Somebody on the radio works through something the player has plugged in, while the player stays near it and out of sight (CARRIER, R66).
/// Found, and it is pulled out: what has been done is kept, and it goes on once it has been put back. Every number is a first guess.
/// Where there are three they are by clearance, the easiest first.
/// </summary>
/// <param name="Device">The id of the device it is plugged into, a <see cref="DeviceKind.Recorder"/>.</param>
/// <param name="Objective">The id of the objective, of the kind <see cref="ObjectiveKind.Hold"/>, that is done when it is.</param>
public sealed record PlugDef(string Device, string Objective)
{
    /// <summary>Whose work it is, in capitals, as the player's view has it.</summary>
    public string Name { get; init; } = "QUILL";

    /// <summary>Seconds of it.</summary>
    public float[] Seconds { get; init; } = [35f, 40f, 45f];

    /// <summary>How far from it the player can be before it waits for them, in metres.</summary>
    public float Metres { get; init; } = 14f;

    /// <summary>The id of the room the player must stay in as well, or null for anywhere that near: CARRIER's could be sat out in the duct, where nobody can come.</summary>
    public string? Room { get; init; }

    /// <summary>The men who come through while it runs (<see cref="GuardDef.Wave"/>), knowing nothing, and how far through it is when they do, 0 to 1. 0 for nobody.</summary>
    public int Patrol { get; init; }

    /// <inheritdoc cref="Patrol"/>
    public float PatrolAt { get; init; } = 0.15f;

    /// <summary>
    /// True for one that is fought over and not hidden by (COMMAND's mainframe): nobody pulls it out, whoever has found the player. It waits
    /// while they are too far off, and no more than that.
    /// </summary>
    public bool UnderFire { get; init; }

    /// <summary>What the radio says as it begins, as the patrol comes, and each time it is pulled out, in turn.</summary>
    public string Begins { get; init; } = string.Empty;

    /// <inheritdoc cref="Begins"/>
    public string PatrolComes { get; init; } = string.Empty;

    /// <inheritdoc cref="Begins"/>
    public string[] Pulled { get; init; } = [];

    /// <summary>What the radio says the first time the player goes too far from it.</summary>
    public string TooFar { get; init; } = string.Empty;
}

/// <summary>
/// The moment the people aboard stop being against the player (CARRIER, R66): a worse lot have come. Whoever isn't one of
/// <paramref name="Enemies"/> forgets the player, any alarm stops, those with guns fire at the newcomers, badly, and the rest keep down.
/// To kill one of them still counts. The newcomers never fire back at them: everybody aboard is to wake up in the morning (Gavin's rule
/// for the crew), and a sailor shot by somebody else would be lost with nothing the player could have done.
/// </summary>
/// <param name="After">The id of the objective from which it holds.</param>
/// <param name="Enemies">The ids of the figures who are still against the player, and whom the rest now fire at.</param>
public sealed record TruceDef(string After, string[] Enemies)
{
    /// <summary>How far one of them shoots at the newcomers, in metres; seconds between shots; the chance one is aimed true; and how wide the rest go, as a share of the distance. First guesses.</summary>
    public float RangeMetres { get; init; } = 45f;

    /// <inheritdoc cref="RangeMetres"/>
    public float ShotSeconds { get; init; } = 1.6f;

    /// <inheritdoc cref="RangeMetres"/>
    public float HitChance { get; init; } = 0.12f;

    /// <inheritdoc cref="RangeMetres"/>
    public float MissSpread { get; init; } = 0.06f;

    /// <summary>Seconds after <see cref="After"/> is done before it holds.</summary>
    public float AfterSeconds { get; init; }

    /// <summary>
    /// True where the newcomers have come for the people as well (FACTORY, R67; Gavin: "workers running away ... factory guards with pistols
    /// also generally run or get gunned down"): whoever has no gun, and every other one who has, runs for the nearest of
    /// <see cref="MissionDef.FleeTo"/> and is gone, and the newcomers fire at them when they have no sight of the player.
    /// </summary>
    public bool Hunted { get; init; }

    /// <summary>With <see cref="Hunted"/>: how far the newcomers see and shoot at them, in metres, seconds between shots, the chance one is aimed true, and how fast people run, in metres a second. First guesses.</summary>
    public float HuntMetres { get; init; } = 32f;

    /// <inheritdoc cref="HuntMetres"/>
    public float HuntSeconds { get; init; } = 1.1f;

    /// <inheritdoc cref="HuntMetres"/>
    public float HuntChance { get; init; } = 0.3f;

    /// <inheritdoc cref="HuntMetres"/>
    public float RunSpeed { get; init; } = 4.6f;

    /// <summary>With <see cref="Hunted"/>: the id of the objective at whose doing the screen says how many got out; null for never. Nobody is asked to save them, but it is counted.</summary>
    public string? CountedAt { get; init; }
}
