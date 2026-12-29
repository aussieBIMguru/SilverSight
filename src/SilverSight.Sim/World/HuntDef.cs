using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// People to be found in a crowd (AIRPORT; Gavin, 29 Dec 2026): a radar that beeps faster near anybody with metal on them, a
/// scanner held on a face, and staff who come and take away whoever it knows. Until the last of them runs the player is in
/// public: a weapon seen or heard, anybody hurt, or too many wrong faces, and the mission is over a moment later.
/// </summary>
/// <param name="Tool">The id of the weapon that is the radar and scanner.</param>
/// <param name="Wanted">Who is wanted, in the order they are approached if all are known at once. The last one listed runs.</param>
public sealed record HuntDef(string Tool, WantedDef[] Wanted)
{
    /// <summary>Ids of figures who also have metal on them and are not wanted: security, and anybody else the radar is to be fooled by.</summary>
    public string[] Metal { get; init; } = [];

    /// <summary>Bags that can be scanned as faces can: the couriers' marked ones, each lost among others.</summary>
    public WantedBagDef[] Bags { get; init; } = [];

    /// <summary>
    /// True if whoever runs is not in the level until the rest are known (Gavin, 29 Dec 2026: "the third only appears once youve
    /// got the first 2"). They come in where the player isn't looking.
    /// </summary>
    public bool LastComesLast { get; init; }

    /// <summary>What the radio says as they come in. Empty for nothing.</summary>
    public string LastRadio { get; init; } = string.Empty;

    /// <summary>The id of an objective that must be done before any face can be scanned, or null; and what the screen says until then.</summary>
    public string? After { get; init; }

    /// <inheritdoc cref="After"/>
    public string NotYet { get; init; } = "NOT YET";

    /// <summary>How far off the radar feels metal, in metres.</summary>
    public float RadarMetres { get; init; } = 26f;

    /// <summary>How near a face must be to be scanned, in metres, and the seconds it takes.</summary>
    public float ScanMetres { get; init; } = 6f;

    /// <inheritdoc cref="ScanMetres"/>
    public float ScanSeconds { get; init; } = 1.3f;

    /// <summary>How much warier security is for each wrong face, by clearance, easiest first: at 1 the player is caught.</summary>
    public float[] WrongScan { get; init; } = [0.3f, 0.4f, 0.55f];

    /// <summary>Seconds for all of it to be forgotten, from full to none.</summary>
    public float ForgetSeconds { get; init; } = 150f;

    /// <summary>How far off somebody notices a gun, in metres, and the seconds they need to be sure of it.</summary>
    public float GunSeenMetres { get; init; } = 16f;

    /// <inheritdoc cref="GunSeenMetres"/>
    public float GunSeenSeconds { get; init; } = 0.35f;

    /// <summary>Seconds between the public being frightened, or the player caught, and the end of the mission.</summary>
    public float EndsAfterSeconds { get; init; } = 4.5f;

    /// <summary>What whoever is nearest in security says to somebody caught.</summary>
    public string CaughtLine { get; init; } = string.Empty;

    /// <summary>Ids of the security staff, one of whom says it.</summary>
    public string[] Security { get; init; } = [];

    /// <summary>How the last of them runs.</summary>
    public RunnerDef? Runner { get; init; }
}

/// <summary>Somebody wanted, and the two who come for them.</summary>
/// <param name="Who">What the mission calls them, and the figure's id where there is no choice of figures.</param>
/// <param name="Officers">Ids of the staff who come.</param>
/// <param name="Line">What the first of them says.</param>
/// <param name="Reply">What is said back; empty for nothing.</param>
public sealed record WantedDef(string Who, string[] Officers, string Line, string Reply)
{
    /// <summary>
    /// Ids of the figures it may be: one is picked by the sim's seed each time the level starts, so that place, clothes and face
    /// are never known beforehand. The rest are what they look like. Empty for always <see cref="Who"/>.
    /// </summary>
    public string[] Among { get; init; } = [];

    /// <summary>Every figure it may be.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string[] Candidates => Among.Length > 0 ? Among : [Who];

    /// <summary>The pad they all leave by, and are gone at.</summary>
    public string LeaveBy { get; init; } = string.Empty;
}

/// <summary>
/// A marked bag. It is one of several props, picked by the sim's seed. Props called the same with <see cref="Mark"/> after it are
/// the mark, shown on that one only; those with <see cref="Plain"/> after it are what the others have in its place.
/// </summary>
/// <param name="Id">What the mission calls it.</param>
/// <param name="Among">Ids of the props it may be; none for the prop called <paramref name="Id"/>.</param>
public sealed record WantedBagDef(string Id, params string[] Among)
{
    /// <summary>What comes after a bag's id in the ids of its mark, and of what it has if it is not the one.</summary>
    public const string Mark = ".mark", Plain = ".tag";

    /// <summary>Every prop it may be.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string[] Candidates => Among.Length > 0 ? Among : [Id];
}

/// <summary>
/// Somebody who shoots the men who come for them and runs, a place at a time, always about a room ahead of the player. Nothing
/// stops them: a hit only makes them flinch.
/// </summary>
/// <param name="Gun">The id of the gun they pull.</param>
/// <param name="Stops">Where they run, in order.</param>
public sealed record RunnerDef(string Gun, RunnerStopDef[] Stops)
{
    /// <summary>How fast they run, in metres a second: faster than the player does.</summary>
    public float Speed { get; init; } = 6.6f;

    /// <summary>How near the player may come before they are off again whatever else, in metres.</summary>
    public float LeadMetres { get; init; } = 9f;

    /// <summary>What they shout as they draw, and what the radio says the first time the player hits them.</summary>
    public string Shout { get; init; } = string.Empty;

    /// <inheritdoc cref="Shout"/>
    public string HitRadio { get; init; } = string.Empty;
}

/// <summary>One place a runner makes for, and waits at.</summary>
/// <param name="Pad">The pad.</param>
/// <param name="Until">Ids of rooms: they go on from here the first time the player stands in any of them.</param>
public sealed record RunnerStopDef(string Pad, params string[] Until)
{
    /// <summary>A door on the way here that was locked, as a point in plan and the height of its floor: it lets go as they set out for this place.</summary>
    public Vector2? Opens { get; init; }

    /// <inheritdoc cref="Opens"/>
    public float DoorY { get; init; }

    /// <summary>True if they shut and lock it behind them. It lets go again after <see cref="ShutSeconds"/>, or once <see cref="ShutUntil"/> is done where that is one of the mission's.</summary>
    public bool Shuts { get; init; }

    /// <inheritdoc cref="Shuts"/>
    public float ShutSeconds { get; init; } = 12f;

    /// <inheritdoc cref="Shuts"/>
    public string? ShutUntil { get; init; }

    /// <summary>What is said over the radio as it shuts: where only the wait counts, and while <see cref="ShutUntil"/> is still to do. Empty for nothing.</summary>
    public string ShutRadio { get; init; } = string.Empty;

    /// <inheritdoc cref="ShutRadio"/>
    public string ShutUntilRadio { get; init; } = string.Empty;

    /// <summary>What the screen says when it lets go.</summary>
    public string OpenMessage { get; init; } = string.Empty;
}
