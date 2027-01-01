using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A gun that works itself (FORTRESS, R55; Gavin, 30 Dec 2026: "drone guns that emerge from hidden areas behind sliding wall
/// panels, floors etc."). It lies behind a panel until the player comes near and could be seen from it. Then the panel slides, it
/// comes out, its barrels spin up, and it fires until it has to reload or cannot see the player: either way it is a second before
/// it can begin again, and that second is when to shoot back. It is worked by its own eye, so the dark is nothing to it, and it has
/// a supply of its own, so cutting a building's power does not stop it. A friend may take it over (<see cref="JoinsAfter"/>), and
/// then it fires on the guards and nothing of the player's hurts it. Every number is a first guess.
/// </summary>
/// <param name="Id">Its name.</param>
/// <param name="Room">The room it comes out into.</param>
/// <param name="Pivot">The point it turns about once it is out.</param>
public sealed record DroneGunDef(string Id, string Room, Vector3 Pivot)
{
    /// <summary>The way it faces as it comes out, in degrees: 0 north, positive left.</summary>
    public float RestYawDegrees { get; init; }

    /// <summary>The id of the prop it lies behind, made with <see cref="LevelBuilder.Staged"/>; null for one that stands in the open.</summary>
    public string? Panel { get; init; }

    /// <summary>How far, and which way, that panel slides: into the wall or under the floor beside it, where it is not seen again.</summary>
    public Vector3 PanelTravel { get; init; }

    /// <summary>Where it lies while it is hidden, from <see cref="Pivot"/>: back in the wall, or down under the floor.</summary>
    public Vector3 HiddenBy { get; init; }

    /// <summary>Seconds the panel and the gun take to come out: heard, and long enough to get behind something.</summary>
    public float EmergeSeconds { get; init; } = 1.1f;

    /// <summary>How near the player must be for it to come out, and to be fired at, in metres.</summary>
    public float RangeMetres { get; init; } = 24f;

    /// <summary>Degrees either side of <see cref="RestYawDegrees"/> it can turn: a gun in a wall cannot fire along it. 180 for one on a post.</summary>
    public float ArcDegrees { get; init; } = 85f;

    /// <summary>How fast it turns: a player who keeps moving close to it stays ahead of it.</summary>
    public float TurnDegreesPerSecond { get; init; } = 80f;

    /// <summary>Seconds its barrels take to spin up before the first round (Gavin: "a 0.5 or so").</summary>
    public float SpinSeconds { get; init; } = 0.5f;

    /// <summary>The longest it fires for before it must reload (Gavin: "maybe 3 seconds or so").</summary>
    public float BurstSeconds { get; init; } = 3f;

    /// <summary>Seconds without a sight of the player before it gives up a burst.</summary>
    public float LosesSeconds { get; init; } = 0.25f;

    /// <summary>Seconds it takes to reload, after any burst (Gavin: "a second or so").</summary>
    public float ReloadSeconds { get; init; } = 1f;

    /// <summary>Seconds between rounds, and what each does before the clearance is laid over it.</summary>
    public float ShotSeconds { get; init; } = 0.125f;

    /// <inheritdoc cref="ShotSeconds"/>
    public float Damage { get; init; } = 6f;

    /// <summary>How far off its line a round may go, in degrees.</summary>
    public float SpreadDegrees { get; init; } = 1.7f;

    /// <summary>What it can take: five rounds of the Crimson 8 (Gavin: "generally take about 5 shots to destroy").</summary>
    public float Health { get; init; } = 135f;

    /// <summary>How big it is to a bullet, in metres from its middle.</summary>
    public float RadiusMetres { get; init; } = 0.34f;

    /// <summary>
    /// The points its pivot goes round, over and over: with any, it is on tracks, a drone tank (R63; ACT3 §6). It is out from the
    /// start, sees only <see cref="ArcDegrees"/> either side of the way its hull faces, and stops and turns to whoever it sees.
    /// Nothing keeps it out of the furniture: a level gives it a clear round on a level floor.
    /// </summary>
    public Vector3[] Round { get; init; } = [];

    /// <summary>Whether it is on tracks.</summary>
    public bool IsTank => Round.Length > 0;

    /// <summary>How fast its tracks take it, in metres a second, and turn it: slowly enough that somebody close can keep behind it.</summary>
    public float MetresPerSecond { get; init; } = 1.1f;

    /// <inheritdoc cref="MetresPerSecond"/>
    public float HullDegreesPerSecond { get; init; } = 45f;

    /// <summary>Anything that does less than this at one blow does nothing to it. 0 for no plate at all.</summary>
    public float PlateDamage { get; init; }

    /// <summary>How far its barrels reach from <see cref="Pivot"/>, in metres.</summary>
    public float BarrelMetres { get; init; } = 0.62f;

    /// <summary>The id of the objective from which it is the player's friend, or null if it never is.</summary>
    public string? JoinsAfter { get; init; }

    /// <summary>Seconds after <see cref="JoinsAfter"/> is done before it is.</summary>
    public float JoinsAfterSeconds { get; init; }

    /// <summary>True for one that nobody meets as an enemy: it stays hidden until it is a friend.</summary>
    public bool OnlyAsFriend { get; init; }

    /// <summary>The id of an objective before which it stays hidden whoever comes near; null for one that is ready from the start (HAVEN).</summary>
    public string? WakesAfter { get; init; }

    /// <summary>The easiest clearance it is there at; below that its panel never opens (HAVEN).</summary>
    public string From { get; init; } = "agent";

    /// <summary>What each of its rounds does to a guard, once it is a friend.</summary>
    public float DamageToGuards { get; init; } = 9f;

    /// <summary>The way a gun points at a heading and tilt, both in radians.</summary>
    public static Vector3 Direction(float yaw, float pitch) => TurretDef.Direction(yaw, pitch);
}
