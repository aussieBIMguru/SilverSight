using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>What a dog is about.</summary>
public enum DogMood
{
    /// <summary>Off the lead and running ahead of its handler, nose down, to see what is there.</summary>
    Scouting,
    /// <summary>On the player's trail, and then on the player: it stands off and barks until somebody comes.</summary>
    Tracking,
    /// <summary>On its way to a biscuit that is its own, whatever it was at before.</summary>
    Fetching,
    /// <summary>Busy with the biscuit. Nothing else is of any interest.</summary>
    Eating,
    /// <summary>Its handler is down beside it: it stands over him and barks for the others.</summary>
    Calling,
    /// <summary>Its handler is down: it is off, and will not be back.</summary>
    Leaving,
}
/// <summary>What changes about one dog. There is no health here on purpose: nothing hurts one.</summary>
public sealed class DogState
{
    /// <summary>Where its feet are.</summary>
    public Vector3 Position { get; internal set; }

    /// <summary>Which way it faces, in radians; 0 faces -Z.</summary>
    public float Yaw { get; internal set; }

    /// <summary>How fast it is going, in metres a second.</summary>
    public float Speed { get; internal set; }

    /// <summary>What it is about.</summary>
    public DogMood Mood { get; internal set; }

    /// <summary>Seconds it has been about it.</summary>
    public float MoodSeconds { get; internal set; }

    /// <summary>The guard whose dog it is, by his place in <see cref="Guards.All"/>; -1 for a dog that is not here, or has gone.</summary>
    public int Handler { get; internal set; }

    /// <summary>Whether it has run the player down, and is holding them where they are with its noise.</summary>
    public bool HasFound { get; internal set; }

    /// <summary>The next footprint it is making for, and the unbroken stretch of trail that one belongs to.</summary>
    internal long Next, Leg;

    /// <summary>Footprints older than this one are nothing to it: it has lost that trail.</summary>
    internal long Forgets;

    internal float VoiceIn, PullIn, PlanIn, NoseIn, Stuck;
    internal int Called, Room = -1;
    internal Vector3 Biscuit, Bolts;
    internal readonly BodyCollider Solid = new();
    internal readonly RoutePath Path = new();
}
