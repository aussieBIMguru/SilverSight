using System.Numerics;

namespace SilverSight.Sim.World;

// What SURFACE (R56) brought: a start on a rope, ice that a helicopter goes through, and snowmobiles with men on them.

/// <summary>
/// A place where the ground is ice over water, and a helicopter that is brought down goes through it (SURFACE; Gavin, 30 Dec 2026:
/// "it crashes through the ice dramatically, then sinks and expodlodes underater kicking up a water geyser"). Each is used once.
/// </summary>
/// <param name="Broken">The start of the ids of the props that are the hole and the slabs round it: not there until something has gone through.</param>
/// <param name="At">Its middle, on the ground.</param>
public sealed record IceSiteDef(string Broken, Vector3 At)
{
    /// <summary>How far out the slabs stand, in metres: whoever is inside that when it breaks is hurt, and moved out of it.</summary>
    public float Metres { get; init; } = 5f;
}

/// <summary>
/// A mission that begins in a helicopter (SURFACE; Gavin: "you begin from a helicopter, then rapel down to kick offthe mission").
/// The player rides in at its door, looking about as they like, and goes down a rope when it stops. Nothing can hurt them until
/// their boots are on the ground, and it flies off. Every number is a first guess until played.
/// </summary>
/// <param name="Helicopter">The id of the <see cref="HelicopterDef"/> that brings them. It is called as the level starts, and hovers over the player's start.</param>
public sealed record RopeInDef(string Helicopter)
{
    /// <summary>
    /// Where their feet are, from the middle of its body: nose to −Z, the door on the left. Under its floor, because they sit: it puts the
    /// eye far enough back in the cabin, and low enough, that the door is a frame round what is below.
    /// </summary>
    public Vector3 Stand { get; init; } = new(-0.12f, -1.34f, 0.1f);

    /// <summary>Seconds it hangs there before they go.</summary>
    public float WaitSeconds { get; init; } = 1.2f;

    /// <summary>How fast they slide, in metres a second.</summary>
    public float SlideSpeed { get; init; } = 7f;

    /// <summary>What the screen says at the door: how to go sooner. Empty for nothing.</summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>
/// A snowmobile with men on it who fight from it (SURFACE; Gavin: "we can either hit the mobile a fair few times, or the driver
/// alternatively which makes it drive off straight ahead until it crashes at the edge of the arena or the centre. There's passengers
/// on the back shooting"). It comes in along <see cref="Enters"/>, then goes round and round <see cref="Way"/>. The men are guards of
/// the level, <see cref="GuardDef.Hidden"/> and of a wave of their own. Every number is a first guess until played.
/// </summary>
/// <param name="Id">Its name.</param>
/// <param name="Driver">The id of the guard who drives.</param>
/// <param name="Way">The round it goes, as points in plan. A smooth line is drawn through them, and the last joins the first.</param>
public sealed record SledDef(string Id, string Driver, Vector2[] Way)
{
    /// <summary>The fewest places that make a round.</summary>
    public const int FewestPlaces = 3;

    /// <summary>The id of the guard on the back, who fires; null for nobody. With him gone the machine finishes its round and leaves the way it came, so it needs <see cref="Enters"/>.</summary>
    public string? Passenger { get; init; }

    /// <summary>The way in, as points in plan, ending where the round begins.</summary>
    public Vector2[] Enters { get; init; } = [];

    /// <summary>The id of the objective that calls it, how many of its devices must be dealt with (0 for all of it done), and seconds after that.</summary>
    public required string After { get; init; }

    /// <inheritdoc cref="After"/>
    public int AfterCount { get; init; }

    /// <inheritdoc cref="After"/>
    public float AfterSeconds { get; init; }

    /// <summary>Rectangles in plan, each as west, north, east, south: the player must have entered one of them as well. Empty for none.</summary>
    public float[][] Boxes { get; init; } = [];

    /// <summary>
    /// The open ground it hunts the player over, as west, north, east, south (Gavin, 30 Dec 2026: "Snowmobiules should try to close in on
    /// your as they sort of hang out in zones currently"): while they are out on it, it leaves its round and makes one pass by them after
    /// another. Empty for one that only goes round. Everything solid on that ground it steers round, and it never goes on ice that may break.
    /// </summary>
    public float[] Hunts { get; init; } = [];

    /// <summary>The easiest clearance it comes at, by id.</summary>
    public string From { get; init; } = "agent";

    /// <summary>Its speed, in metres a second.</summary>
    public float Speed { get; init; } = 11f;

    /// <summary>What it takes to stop the machine itself.</summary>
    public float Health { get; init; } = 300f;

    /// <summary>What it crashes into with nobody to steer it, as circles in plan: X, Z and how wide in metres. The edge of the level always stops it.</summary>
    public Vector3[] Obstacles { get; init; } = [];

    /// <summary>What the screen says as it comes; empty for nothing.</summary>
    public string Message { get; init; } = string.Empty;
}
