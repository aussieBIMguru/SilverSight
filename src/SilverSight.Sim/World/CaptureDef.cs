using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A scene in the middle of a mission in which the player is held at gunpoint, and freed (HAVEN, R57; Gavin: "we get a cutscene where
/// we're taken hostage ... Sparrow rapidly crackshots the two guards that have us at gunpoint"). The player has no hands in it, is
/// walked to a spot, is turned to whoever matters, and cannot be hurt. Everybody else on their feet is gone from the level as it
/// begins. Times are in seconds from its beginning, and first guesses.
/// </summary>
/// <param name="Room">The id of the room it begins in.</param>
/// <param name="After">The id of the objective before which it does not.</param>
/// <param name="Objective">The id of the objective, of the kind <see cref="ObjectiveKind.Hold"/>, that is done when it is over.</param>
public sealed record CaptureDef(string Room, string After, string Objective)
{
    /// <summary>A rectangle in plan the player must have come into, as west, north, east, south; empty for anywhere in the room.</summary>
    public float[] Box { get; init; } = [];

    /// <summary>Where the player is walked to, in plan.</summary>
    public Vector2 Stand { get; init; }

    /// <summary>A door shut and locked behind them, in plan.</summary>
    public Vector2 Door { get; init; }

    /// <summary>When that is: late enough for whoever comes in by it to be through.</summary>
    public float DoorShutsAt { get; init; }

    /// <summary>Those who are in it, not there until then.</summary>
    public TakenCast[] Cast { get; init; } = [];

    /// <summary>What is said.</summary>
    public TakenLine[] Lines { get; init; } = [];

    /// <summary>Whom the player is turned to, and from when.</summary>
    public CaptureLook[] Looks { get; init; } = [];

    /// <summary>The shots that end it.</summary>
    public CaptureShot[] Shots { get; init; } = [];

    /// <summary>Doors that open of themselves in it, for somebody to come in by.</summary>
    public CaptureDoor[] Opens { get; init; } = [];

    /// <summary>When it is over, and the player has their hands and guns back.</summary>
    public float EndSeconds { get; init; } = 40f;

    /// <summary>Where somebody who has sat through it before may go straight on to (<c>GameSim.CaptureSeenBefore</c>): everybody is on their mark by then. 0 for a scene always played whole.</summary>
    public float SkipsTo { get; init; }
}

/// <summary>A door that opens in a <see cref="CaptureDef"/>.</summary>
/// <param name="At">When.</param>
/// <param name="Door">A point in plan on its doorway.</param>
public sealed record CaptureDoor(float At, Vector2 Door);

/// <summary>Whom the player is turned to in a <see cref="CaptureDef"/>.</summary>
/// <param name="At">From when.</param>
/// <param name="Who">The figure's id.</param>
public sealed record CaptureLook(float At, string Who);

/// <summary>A shot fired in a <see cref="CaptureDef"/>. It does not miss.</summary>
/// <param name="At">When.</param>
/// <param name="By">The id of the figure who fires.</param>
/// <param name="Hits">The id of the figure it hits.</param>
public sealed record CaptureShot(float At, string By, string Hits)
{
    /// <summary>False for one that only finds an arm.</summary>
    public bool Kills { get; init; } = true;
}

/// <summary>
/// Somebody who keeps ahead of the player from room to room (HAVEN's Stroud, booth to booth), out of reach of any harm until
/// they have nowhere left to go, and then nobody's to protect: killed or knocked out, it is all one.
/// </summary>
/// <param name="Who">The figure's id. It has no role and no guard's mind.</param>
public sealed record FugitiveDef(string Who)
{
    /// <summary>Their runs in turn, each from where the last one ended.</summary>
    public FugitiveRun[] Runs { get; init; } = [];

    /// <summary>The id of the objective from which they can be hurt.</summary>
    public string HurtAfter { get; init; } = string.Empty;

    /// <summary>How fast they run, in metres a second.</summary>
    public float Speed { get; init; } = 4.6f;
}

/// <summary>One run of a <see cref="FugitiveDef"/>.</summary>
/// <param name="Way">The points they pass, in plan, straight from one to the next with nothing between.</param>
public sealed record FugitiveRun(Vector2[] Way)
{
    /// <summary>The id of the objective that sets them off, or null for a time in the <see cref="CaptureDef"/>.</summary>
    public string? After { get; init; }

    /// <summary>Seconds after that, or into the scene.</summary>
    public float AfterSeconds { get; init; }

    /// <summary>A door shut and locked behind them once they have passed the first point of the way, in plan; null for none.</summary>
    public Vector2? Shuts { get; init; }

    /// <summary>What they say, in the open, once they are there; the times are from arriving.</summary>
    public TakenLine[] Lines { get; init; } = [];
}
