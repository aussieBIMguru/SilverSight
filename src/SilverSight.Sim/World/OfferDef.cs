using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Somebody who steps out as the player is taken (<see cref="TakenDef.Cast"/>): not there until then, and then
/// walking from where the level put them to where they are to stand, and facing the player from there.
/// </summary>
/// <param name="Who">The figure's id.</param>
/// <param name="Mark">Where they stop, as a point in plan. The way to it is a straight line with nothing in it.</param>
public sealed record TakenCast(string Who, Vector2 Mark)
{
    /// <summary>Seconds from the player's coming in to their setting off.</summary>
    public float At { get; init; }

    /// <summary>The gun they hold on the player from the first step, by its id; null for nothing in their hands.</summary>
    public string? Gun { get; init; }
}

/// <summary>
/// What a player who has been taken is offered, and the hand they shake on it (RETREAT, R53; Gavin: "You press E and hold to
/// shake Strauss' hand"). It can't be refused: nothing else the player presses does anything, and nobody fires. Every number is
/// a first guess until played.
/// </summary>
/// <param name="Who">The id of the figure who holds out a hand.</param>
/// <param name="AskAt">Seconds from the player's coming in to the hand being held out.</param>
public sealed record OfferDef(string Who, float AskAt)
{
    /// <summary>What the screen says to do about it.</summary>
    public string Prompt { get; init; } = "HOLD TO SHAKE HANDS";

    /// <summary>Seconds Use has to be held.</summary>
    public float HoldSeconds { get; init; } = 1.2f;

    /// <summary>What they say, once, to somebody who only stands there, and the seconds before they say it.</summary>
    public string Waiting { get; init; } = string.Empty;

    /// <inheritdoc cref="Waiting"/>
    public float WaitingSeconds { get; init; } = 9f;

    /// <summary>What is said once it has been shaken; the times are from then.</summary>
    public TakenLine[] Then { get; init; } = [];

    /// <summary>Seconds from the shake until it is over.</summary>
    public float EndSeconds { get; init; } = 9f;

    /// <summary>The start of the ids of the staged props that are the player's own arm, put by the level where it is as the hands meet.</summary>
    public string Arm { get; init; } = string.Empty;

    /// <summary>How far from there the arm starts and goes back to: down out of the view.</summary>
    public Vector3 ArmFrom { get; init; }
}
