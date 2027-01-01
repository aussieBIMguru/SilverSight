namespace SilverSight.Sim.World;

/// <summary>
/// Fighters on the player's side (JUNGLE; Gavin, 24 Dec 2026: "six who push with you"). They are nowhere
/// until the objective named by <see cref="After"/> is done; then they appear where the level put them
/// and go forward a line at a time (<see cref="Lines"/>), each line taken when the player has gone on
/// towards it. They shoot the guards they can see, the guards shoot them, and they can die: losing them
/// never fails anything. Every number is a first guess until played.
/// </summary>
/// <param name="Who">The ids of the figures, each with <see cref="FigureRole.Ally"/>.</param>
/// <param name="After">The id of the objective that brings them in.</param>
public sealed record AlliesDef(string[] Who, string After)
{
    /// <summary>
    /// The lines they hold in turn: each a list of pad ids, one a man (shared round if there are fewer).
    /// They go to the first as they come in.
    /// </summary>
    public string[][] Lines { get; init; } = [];

    /// <summary>What the screen says as they come in; empty says nothing.</summary>
    public string Call { get; init; } = string.Empty;

    /// <summary>How near the middle of the next line the player must come for them to take it, in metres.</summary>
    public float AdvanceMetres { get; init; } = 7f;

    /// <summary>The least time they spend on one line before going on to the next, in seconds.</summary>
    public float AdvanceSeconds { get; init; } = 4f;

    /// <summary>What each of them can take: picked men, harder to put down than the camp's (whose is 100).</summary>
    public float Health { get; init; } = 180f;

    /// <summary>
    /// True for a team in helmets: a round in the head costs one of them what it would anywhere else. Without it one lucky shot in the
    /// hall took a man out of FORTRESS's team however much he could stand (the review of R55 lost between one and three in most runs).
    /// </summary>
    public bool Helmets { get; init; }

    /// <summary>How far they see and shoot, in metres.</summary>
    public float RangeMetres { get; init; } = 34f;

    /// <summary>Seconds between one man's shots.</summary>
    public float ShotSeconds { get; init; } = 0.9f;

    /// <summary>The chance one of their shots is aimed true, 0 to 1; the rest go wide.</summary>
    public float HitChance { get; init; } = 0.42f;

    /// <summary>How far off a shot that goes wide is thrown, as a share of the distance.</summary>
    public float MissSpread { get; init; } = 0.09f;

    /// <summary>Seconds between a guard's shots at one of them, and the chance each is aimed true.</summary>
    public float GuardShotSeconds { get; init; } = 1.4f;

    /// <inheritdoc cref="GuardShotSeconds"/>
    public float GuardHitChance { get; init; } = 0.14f;

    /// <summary>The id of the gun they carry.</summary>
    public string Gun { get; init; } = "kolt_varga_74";
}

/// <summary>
/// A party of men who set out after the player (JUNGLE; Gavin, 24 Dec 2026: "soldiers to kill, some coming
/// at you etc. actively"). They are every guard whose <see cref="GuardDef.Wave"/> is <see cref="Wave"/>:
/// nowhere until the player first stands in <see cref="Box"/>, or <see cref="After"/> is done and
/// <see cref="AfterSeconds"/> have gone by; then they appear where the level put them, which should be
/// out of sight, and come for the player wherever they are, and keep coming.
/// </summary>
/// <param name="Wave">The wave number: <see cref="SiegeDef.FirstWave"/> and up, since 1 and 2 answer an alarm.</param>
public sealed record PartyDef(int Wave)
{
    /// <summary>A rectangle in plan, as west, north, east, south: they set out when the player first stands in it. Empty for none.</summary>
    public float[] Box { get; init; } = [];

    /// <summary>The id of an objective that must be done before <see cref="Box"/> counts at all, as <see cref="DropDef.BoxAfter"/>. Null for none.</summary>
    public string? BoxAfter { get; init; }

    /// <summary>
    /// For a level with floors one over another: the lowest and highest the player's feet may be for
    /// <see cref="Box"/> to count, in metres. Empty for any height.
    /// </summary>
    public float[] Heights { get; init; } = [];

    /// <summary>The id of an objective: they set out once it is done. Null for none.</summary>
    public string? After { get; init; }

    /// <summary>The id of a plant spot: they set out once something has been put on it, a copier say (UNDERWORKS). Null for none.</summary>
    public string? AfterPlanting { get; init; }

    /// <summary>Seconds after <see cref="After"/> is done, or <see cref="AfterPlanting"/>, before they set out.</summary>
    public float AfterSeconds { get; init; }

    /// <summary>What the screen says as they set out; empty says nothing.</summary>
    public string Call { get; init; } = string.Empty;

    /// <summary>True if the alarm rings as they set out: the building knows (TOWER, when what you came for is taken).</summary>
    public bool Alarm { get; init; }

    /// <summary>
    /// True for a party that only sets out from <see cref="Box"/> while somebody is after the player or
    /// the alarm is ringing: nobody comes for someone they have not noticed (PRISON; Gavin, 25 Dec
    /// 2026, chose "sneak to gear, then loud"). A player who goes through the box unnoticed is let be.
    /// </summary>
    public bool NeedsNotice { get; init; }

    /// <summary>
    /// With <see cref="After"/>, for an objective about several devices: they set out once this many of
    /// them are dealt with, and do not wait for the rest (COUNTDOWN: two more for each junction box
    /// broken). 0 waits for the objective to be done.
    /// </summary>
    public int AfterCount { get; init; }

    /// <summary>
    /// A door, as a point in plan on its doorway and the height of its floor (x, z, y): they set out
    /// once it has risen or opened far enough to get through, and not before (R36; COUNTDOWN's gates,
    /// Gavin: "the guards that are behind the slow blast doors just hang out there and can get shot,
    /// maybe they spawn at stair base ... after the doors are almost up properly"). Nobody stands behind
    /// a rising door waiting to be shot under it. Empty for none.
    /// </summary>
    public float[] DoorUp { get; init; } = [];
}

/// <summary>
/// A mission that ends in a staged moment and not at a way out (JUNGLE's last minute; Gavin: "mission
/// ends on it"). It begins when everything else there is to do is done and the fighting has died down
/// (or <see cref="WaitSeconds"/> have gone by, when whoever is left gives up). Then the level goes quiet,
/// the player can do nothing more, the allies turn their guns on the player, a line is said, and the
/// objective of kind <see cref="ObjectiveKind.Finale"/> is done, which ends the mission as completed.
/// Nobody is shot. Every number is a first guess.
/// </summary>
public sealed record FinaleDef
{
    /// <summary>Seconds with nobody after the player before it begins.</summary>
    public float QuietSeconds { get; init; } = 3f;

    /// <summary>The longest it waits for quiet once everything is done; then the guards left standing give up.</summary>
    public float WaitSeconds { get; init; } = 25f;

    /// <summary>What the screen says as it begins.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>Seconds from the beginning until the player can do nothing more and the allies turn.</summary>
    public float TurnSeconds { get; init; } = 4f;

    /// <summary>Seconds from the beginning until the line is said.</summary>
    public float LineSeconds { get; init; } = 7f;

    /// <summary>The line, as the radio says it.</summary>
    public string Line { get; init; } = string.Empty;

    /// <summary>Seconds from the beginning until it is over.</summary>
    public float EndSeconds { get; init; } = 12f;

    /// <summary>
    /// True where the allies come up to the player before they turn, and the player is turned to face the
    /// nearest of them (JUNGLE; Gavin, 25 Dec 2026: "ideally at least one commando comes up to you before
    /// you get captured and you face them, as otherwise you just cant see why the mission ends that
    /// way"). The seconds above are then counted from the moment one of them has reached the player.
    /// </summary>
    public bool AlliesClose { get; init; }

    /// <summary>With <see cref="AlliesClose"/>: how near, in plain sight, one of them must come for that, in metres.</summary>
    public float MeetMetres { get; init; } = 3.4f;

    /// <summary>With <see cref="AlliesClose"/>: how far from the player each of them stops, in metres.</summary>
    public float StandOffMetres { get; init; } = 2.3f;

    /// <summary>With <see cref="AlliesClose"/>: the longest the end waits for one of them to arrive, in seconds; then it goes on without.</summary>
    public float MeetWaitSeconds { get; init; } = 25f;

    /// <summary>With <see cref="AlliesClose"/>: how fast the player is turned to face them, in degrees a second.</summary>
    public float FaceDegreesPerSecond { get; init; } = 140f;
}
