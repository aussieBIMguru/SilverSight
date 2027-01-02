using System.Numerics;
using SilverSight.Sim.Bodies;

namespace SilverSight.Sim.Actors;

/// <summary>What one of the twins is doing (<see cref="World.TwinsDef"/>).</summary>
public enum TwinAct
{
    /// <summary>Standing and looking at the player, with nothing to do: on the balcony, or waiting for her turn.</summary>
    Watching,
    /// <summary>In the air, on her way to a place.</summary>
    Flying,
    /// <summary>Yin, crossing the floor by one handspring after another: she can be hit.</summary>
    Tumbling,
    /// <summary>Running somewhere, out of a fight.</summary>
    Crossing,
    /// <summary>Down, and getting up from it: she can be hit.</summary>
    Landing,
    /// <summary>Running to a place.</summary>
    Moving,
    /// <summary>At a place, taking aim.</summary>
    Aiming,
    /// <summary>Firing from it: she can be hit.</summary>
    Firing,
    /// <summary>Yin, getting out of the way of a round.</summary>
    Evading,
    /// <summary>Yang, turning one.</summary>
    Turning,
    /// <summary>The blade is out and she has called: she is about to come.</summary>
    Warning,
    /// <summary>Coming.</summary>
    Charging,
    /// <summary>Yin, at the end of her run: one strike after another, each a step forward.</summary>
    Striking,
    /// <summary>It is over and she is caught out: the moment that counts.</summary>
    Open,
    /// <summary>Hit in that moment.</summary>
    Struck,
    /// <summary>Beaten, and on her way to where she kneels.</summary>
    Withdrawing,
    /// <summary>Beaten, on one knee.</summary>
    Kneeling,
    /// <summary>On her way out.</summary>
    Leaving,
    /// <summary>Gone.</summary>
    Gone,
}

/// <summary>What a round fired at one of the twins has come to.</summary>
public enum TwinHit
{
    /// <summary>It found her.</summary>
    Struck,
    /// <summary>She is not where it went: it flies on.</summary>
    Missed,
    /// <summary>It met her blade.</summary>
    Turned,
}

/// <summary>What changes about one of the twins while the level runs.</summary>
public sealed class TwinState
{
    /// <summary>Creates one.</summary>
    /// <param name="guard">Which guard she is.</param>
    /// <param name="yang">Whether she is Yang.</param>
    public TwinState(int guard, bool yang)
    {
        Guard = guard;
        IsYang = yang;
    }

    /// <summary>Which guard she is.</summary>
    public int Guard { get; }

    /// <summary>True for Yang, false for Yin.</summary>
    public bool IsYang { get; }

    /// <summary>What she is doing, and seconds left of it where it has an end of its own.</summary>
    public TwinAct Act { get; internal set; }

    /// <inheritdoc cref="Act"/>
    public float Left { get; internal set; }

    /// <summary>True from her first move in her own fight until she is beaten.</summary>
    public bool Fighting { get; internal set; }

    /// <summary>True once she has lost the last of her phases.</summary>
    public bool Beaten { get; internal set; }

    /// <summary>How many phases she has lost.</summary>
    public int PhasesLost { get; internal set; }

    /// <summary>What is left of this phase before she comes at the player, in points of health.</summary>
    public float Health { get; internal set; }

    /// <summary>How many times she has come at the player; and how many rounds she has got out of the way of, or turned.</summary>
    public int Charges { get; internal set; }

    /// <inheritdoc cref="Charges"/>
    public int Evasions { get; internal set; }

    /// <summary>True when she has lost what there was to this phase, and only the charge is left of it.</summary>
    public bool ChargeDue { get; internal set; }

    // When she may come, and when she may next get out of the way of something, in sim time.
    internal double ChargeAt, EvadeAt;

    // A flight: from where to where, how long, how high over the straight line, and what she does on landing.
    internal Vector3 From, To;
    internal float FlightSeconds, Apex;
    internal PoseClip? Lands;
    internal bool LandsHard;

    // A run of handsprings from the one to the other: how many, and how many of them she has begun.
    internal int Flips, FlipsBegun;

    // Where she is going over the floor in one go: the way, how fast, and how much further.
    internal Vector2 Way;
    internal float CarrySpeed, CarryLeft;
    internal int Spot = -1, ShotsLeft, Strike, Tries;
    internal float ReplanIn, FlinchLeft;
    internal bool SwungYet;
}
