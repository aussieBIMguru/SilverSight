using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>Men who come at the player while the lift stands at a stop.</summary>
/// <param name="AtSeconds">Seconds after the doors begin to open.</param>
/// <param name="Wave">The <see cref="GuardDef.Wave"/> held in reserve for it.</param>
/// <param name="OnlyIfWarned">True for men who are there only because a call got out from below.</param>
/// <param name="CaughtOut">True for men who are already standing about as the doors open, and know of nobody unless a call got out from below.</param>
public sealed record LiftWave(float AtSeconds, int Wave, bool OnlyIfWarned = false, bool CaughtOut = false);

/// <summary>One place the lift stops: a car of its own, the same as every other car, at its own height.</summary>
/// <param name="Car">The id of the car's room.</param>
/// <param name="Door">A point in plan on its doors: made locked, with no reader, and never closing by themselves.</param>
/// <param name="Y">The height of its floor.</param>
public sealed record LiftStop(string Car, Vector2 Door, float Y)
{
    /// <summary>Seconds the doors stand open before they shut again; 0 for the last stop, where they stay open.</summary>
    public float HoldSeconds { get; init; }

    /// <summary>Who comes, and when.</summary>
    public LiftWave[] Waves { get; init; } = [];

    /// <summary>The id of a pad the men make for, in front of the doors; null for none.</summary>
    public string? Rally { get; init; }

    /// <summary>The id of a pad close up to the gate, where men come to look in if nobody can see the player; null for none.</summary>
    public string? Gate { get; init; }

    /// <summary>What is said over the radio before the doors open here, before they shut again, and what the screen says as they open. Empty for nothing.</summary>
    public string WarningRadio { get; init; } = string.Empty;

    /// <inheritdoc cref="WarningRadio"/>
    public string LeavingRadio { get; init; } = string.Empty;

    /// <inheritdoc cref="WarningRadio"/>
    public string OpenMessage { get; init; } = string.Empty;
}

/// <summary>
/// A lift somebody else is working (RAID, R43). Nothing moves: every stop has a car of its own, alike to the
/// last panel and at the same place in plan, and with every door shut the player is moved from one to the
/// next, keeping their place, their view and their speed (Gavin: "identical lift cars facing onto different
/// rooms that we move between"). The cars must therefore be alike, or the change is seen. At a stop with
/// something fenced across the way out the player is caged while the men outside come. Every number is a
/// first guess.
/// </summary>
/// <param name="Device">The id of the device that brings it: until that has been worked its doors stay shut.</param>
/// <param name="Stops">Where it goes, in order. The first is where the player gets in.</param>
public sealed record LiftDef(string Device, LiftStop[] Stops)
{
    /// <summary>Seconds between the device being worked and the first doors opening.</summary>
    public float ComesAfterSeconds { get; init; } = 3f;

    /// <summary>Seconds the player must stand in the car before the doors shut behind them.</summary>
    public float BoardSeconds { get; init; } = 1f;

    /// <summary>Seconds from one stop to the next, with the doors shut.</summary>
    public float TravelSeconds { get; init; } = 9f;

    /// <summary>
    /// The id of the objective after which it will take the player back the way it came, all the way and once (FORTRESS, R55); null for one that
    /// only goes one way. It waits open at its last stop until then, and goes when the player is standing in it.
    /// </summary>
    public string? ReturnsAfter { get; init; }

    /// <summary>What the screen says to a player who stands in it at the last stop before it will go back; empty for nothing.</summary>
    public string NotYetMessage { get; init; } = string.Empty;

    /// <summary>Seconds of warning before the doors open, and before they shut.</summary>
    public float WarnSeconds { get; init; } = 4f;

    /// <summary>Seconds between sending a stop's men on again, if they have lost interest.</summary>
    public float PressSeconds { get; init; } = 4f;

    /// <summary>Seconds without any of them seeing the player before somebody comes to the gate to look: keeping down is a rest and not a way through.</summary>
    public float LookInSeconds { get; init; } = 5f;
}
