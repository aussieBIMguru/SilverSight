using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A run of tests somebody sets the player, each to be passed before the next (TRIAL, R47), and a rescue back
/// through them. Failing a test starts it again; from <see cref="StrictFrom"/> up it ends the mission. While the
/// tests last nothing in the level rings an alarm: a beam or a camera only fails its test.
/// Every number here is a first guess until played.
/// </summary>
/// <param name="Stations">The tests, in order.</param>
public sealed record CourseDef(StationDef[] Stations)
{
    /// <summary>The easiest clearance at which one mistake ends the mission, by name.</summary>
    public string StrictFrom { get; init; } = "covert";

    /// <summary>People the player may not hurt at any clearance, whichever figure of them is there at the time.</summary>
    public CourseHostDef[] Hosts { get; init; } = [];

    /// <summary>Seconds from the last word on a failure beginning to be said to the mission ending: long enough to hear it.</summary>
    public float EndsAfterSeconds { get; init; } = 8f;

    /// <summary>What happens to the course once the tests are over, or null.</summary>
    public CourseRescueDef? Rescue { get; init; }

    /// <summary>Everything that can be said of it, once each: for whoever records the lines, and whoever checks they were.</summary>
    public IEnumerable<string> Lines =>
        Stations.SelectMany(station => (string[])[station.Begins, .. station.Fails, .. (station as WatchedDef)?.CameraFails ?? [], (station as WatchedDef)?.CameraFailsForGood ?? string.Empty, station.FailsForGood, station.Passes])
            .Concat(Hosts.Select(host => host.Line))
            .Concat(Rescue?.Guns is GunneryDef guns ? [guns.OnLine, guns.SpareLine, guns.ClearLine] : [])
            .Where(line => line.Length > 0).Distinct();
}

/// <summary>Somebody who is not to be hurt.</summary>
/// <param name="Figures">Ids of the figures that are them.</param>
/// <param name="Line">What is said over the radio when they are.</param>
/// <param name="Why">Why the mission ended, in capitals.</param>
public sealed record CourseHostDef(string[] Figures, string Line, string Why)
{
    /// <summary>Id of the objective that has failed when the player hurts them.</summary>
    public string Breaks { get; init; } = string.Empty;
}

/// <summary>One test: where it starts, what is said, and the door it holds shut.</summary>
/// <param name="Id">Stable name: an objective of kind <see cref="ObjectiveKind.Station"/> targets it.</param>
/// <param name="Start">Id of the room it starts in, and starts again from.</param>
/// <param name="Gate">A point in plan on the doorway to the next.</param>
public abstract record StationDef(string Id, string Start, Vector2 Gate)
{
    /// <summary>What is said as it starts, the first time.</summary>
    public string Begins { get; init; } = string.Empty;

    /// <summary>What is said each time it is failed, in turn, the last again and again.</summary>
    public string[] Fails { get; init; } = [];

    /// <summary>What is said when failing it ends the mission; and why, in capitals.</summary>
    public string FailsForGood { get; init; } = string.Empty;

    /// <inheritdoc cref="FailsForGood"/>
    public string Why { get; init; } = string.Empty;

    /// <summary>What is said when it is passed.</summary>
    public string Passes { get; init; } = string.Empty;

    /// <summary>What the screen says when it has started again.</summary>
    public string Again { get; init; } = string.Empty;
}

/// <summary>Painted boards that swing up and go down again: enough of them must be shot in the head.</summary>
/// <param name="Id">Stable name.</param>
/// <param name="Start">The room it is shot from.</param>
/// <param name="Gate">The doorway it holds shut.</param>
/// <param name="Boards">The boards.</param>
/// <param name="Order">Which board comes up each time, in order: as many as are shown in a round.</param>
public sealed record RangeDef(string Id, string Start, Vector2 Gate, BoardDef[] Boards, int[] Order) : StationDef(Id, Start, Gate)
{
    /// <summary>How many must go down, and how many seconds each stays up, by clearance, easiest first.</summary>
    public int[] Needs { get; init; } = [10, 11, 12];

    /// <inheritdoc cref="Needs"/>
    public float[] UpSeconds { get; init; } = [2.9f, 2.4f, 2.1f];

    /// <summary>Seconds between one going down and the next coming up; before the first; and after a failed round before the next.</summary>
    public float GapSeconds { get; init; } = 0.55f;

    /// <inheritdoc cref="GapSeconds"/>
    public float FirstSeconds { get; init; } = 6.5f;

    /// <inheritdoc cref="GapSeconds"/>
    public float AgainSeconds { get; init; } = 5.5f;

    /// <summary>Id of the room the boards stand in: during the rescue they come up while the player is there.</summary>
    public string Room { get; init; } = string.Empty;
}

/// <summary>One board: two pieces of scenery that swing up together about the body's foot.</summary>
/// <param name="Body">The body's prop id.</param>
/// <param name="Head">The head's.</param>
/// <param name="Slide">How far to either side it runs while it is up, in metres; 0 stands still.</param>
public sealed record BoardDef(string Body, string Head, float Slide = 0f);

/// <summary>Beams to be crossed without touching one. Touch one and they go dark until the player is back at the start.</summary>
/// <param name="Id">Stable name.</param>
/// <param name="Start">The room before them.</param>
/// <param name="Gate">The doorway beyond them, shut once one is broken.</param>
/// <param name="Beyond">Id of the room past the door: coming into it passes the test.</param>
/// <param name="Lasers">The beams' ids.</param>
public sealed record GridDef(string Id, string Start, Vector2 Gate, string Beyond, string[] Lasers) : StationDef(Id, Start, Gate);

/// <summary>A room to be crossed without being seen by one unarmed man or a camera.</summary>
/// <param name="Id">Stable name.</param>
/// <param name="Start">The room before it.</param>
/// <param name="Gate">The doorway out of it, shut once the player has been seen.</param>
/// <param name="Beyond">Id of the room past the door: coming into it passes the test.</param>
/// <param name="Watcher">Id of the man: a guard with <see cref="GuardDef.Watcher"/>.</param>
public sealed record WatchedDef(string Id, string Start, Vector2 Gate, string Beyond, string Watcher) : StationDef(Id, Start, Gate)
{
    /// <summary>What is said when it was a camera that saw them and not the man, in turn; empty for the same as for him.</summary>
    public string[] CameraFails { get; init; } = [];

    /// <summary>The same where that ends the mission.</summary>
    public string CameraFailsForGood { get; init; } = string.Empty;

    /// <summary>Seconds the man waves for when he has seen the player.</summary>
    public float WavesFor { get; init; } = 2.6f;
}

/// <summary>
/// Mounted guns (<see cref="TurretDef"/>) the player works from behind glass that is only glass from their side:
/// switched on at a <see cref="ButtonAction.Guns"/> button, they fire on whichever man the player looks at, and on
/// nobody who is to be spared. The men wake up to it at the first shot, and set about the door.
/// </summary>
/// <param name="Room">Id of the room the guns are in.</param>
/// <param name="From">Id of the room they are worked from.</param>
/// <param name="Door">A point in plan on the doorway between: it lets go once nobody in there is standing.</param>
/// <param name="Spare">Ids of figures the guns will not fire on.</param>
public sealed record GunneryDef(string Room, string From, Vector2 Door, string[] Spare)
{
    /// <summary>How far off the line of sight a man may be and still be the one looked at, as a cosine (about six degrees). A first guess.</summary>
    public float AimCosine { get; init; } = 0.994f;

    /// <summary>What is said over the radio as they are switched on, when somebody to be spared is looked at, and once the room is clear.</summary>
    public string OnLine { get; init; } = string.Empty;

    /// <inheritdoc cref="OnLine"/>
    public string SpareLine { get; init; } = string.Empty;

    /// <inheritdoc cref="OnLine"/>
    public string ClearLine { get; init; } = string.Empty;
}

/// <summary>The course turned against somebody else.</summary>
/// <param name="After">Id of the objective whose doing begins it.</param>
/// <param name="Until">Id of the objective whose doing ends it.</param>
public sealed record CourseRescueDef(string After, string Until)
{
    /// <summary>Ids of figures who are gone from that moment, and of those who are there only from then.</summary>
    public string[] Leave { get; init; } = [];

    /// <inheritdoc cref="Leave"/>
    public string[] Come { get; init; } = [];

    /// <summary>The <see cref="GuardDef.Wave"/> numbers of the men who are at their posts from then, knowing nothing.</summary>
    public int[] Posts { get; init; } = [];

    /// <summary>Seconds the beams stay on for each press of a <see cref="ButtonAction.Beams"/> button, and until they can be used again. They put down any man they touch and let the player by.</summary>
    public float BeamSeconds { get; init; } = 10f;

    /// <inheritdoc cref="BeamSeconds"/>
    public float BeamRestSeconds { get; init; } = 6f;

    /// <summary>Seconds between one board coming up among the men and the next.</summary>
    public float BoardEverySeconds { get; init; } = 1.7f;

    /// <summary>Id of the figure who waves once it is over, or null.</summary>
    public string? Waves { get; init; }

    /// <summary>The place's own guns, for the player to use at the last, or null.</summary>
    public GunneryDef? Guns { get; init; }

    /// <summary>Seconds after <see cref="Until"/> is done before the mission may end: for the last word.</summary>
    public float ClosingSeconds { get; init; }
}
