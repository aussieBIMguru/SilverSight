using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A plane that is already moving, to be got aboard by its ramp (AIRPORT; Gavin, 29 Dec 2026). It heads south, its ramp to the
/// north, from the moment the player is out on the field and has seen it. Reaching the ramp ends the player's part: they
/// are taken up it and turned to look back while the ground falls away and the ramp comes up. Miss it and the mission is over.
/// </summary>
/// <remarks>
/// Rooms can't move, so the plane is only looked at: scenery drawn shifted (<see cref="LevelState.PropShift"/>), its ramp swung on
/// its hinge (<see cref="LevelState.PropTilt"/>). Every number is a first guess until played.
/// </remarks>
/// <param name="Rooms">Ids of rooms: it starts to move once the player stands in one and looks its way, or soon after if they never do.</param>
/// <param name="Plane">What the ids of the props it is made of start with.</param>
/// <param name="Ramp">What the ids of the ramp's props start with. They are laid flat at the hold's height, running north from the hinge.</param>
/// <param name="Foot">The middle of the ramp's foot on the ground, before the plane has moved.</param>
/// <param name="Hinge">The middle of the ramp's hinge, at the height of the hold's floor.</param>
public sealed record BoardingDef(string[] Rooms, string Plane, string Ramp, Vector3 Foot, Vector3 Hinge)
{
    /// <summary>
    /// How far above its place the level builds it, in metres. Bodies and rounds meet a prop where it was built, whatever the sim
    /// draws: built on the ground, the plane would still be in the way after it had left.
    /// </summary>
    public float BuiltAbove { get; init; } = 30f;

    /// <summary>
    /// How fast it taxis, in metres a second, by clearance, easiest first. It keeps to that: one that gathered speed could be out of
    /// reach with forty seconds still showing, and nobody who had stopped to shoot could know it.
    /// </summary>
    public float[] Speed { get; init; } = [2f, 2.2f, 2.4f];

    /// <summary>Seconds from when it starts until it opens up and is gone, by clearance: what the screen counts down, and the last moment to be at the ramp.</summary>
    public float[] GoneSeconds { get; init; } = [48f, 42f, 38f];

    /// <summary>How near the ramp's foot counts as aboard: metres either side of its middle, and metres along.</summary>
    public float ReachAcross { get; init; } = 2.2f;

    /// <inheritdoc cref="ReachAcross"/>
    public float ReachAlong { get; init; } = 2f;

    /// <summary>How far the ramp hangs down while it is open, in degrees.</summary>
    public float RampDegrees { get; init; } = 17f;

    /// <summary>How far south of the hinge the player ends up standing, in metres, and the seconds they take to get there from the foot.</summary>
    public float StandsInMetres { get; init; } = 5f;

    /// <inheritdoc cref="StandsInMetres"/>
    public float ClimbSeconds { get; init; } = 2.6f;

    /// <summary>Seconds after boarding at which the wheels leave the ground, the ramp starts to come up, it is shut, and it is all over.</summary>
    public float LiftSeconds { get; init; } = 6f;

    /// <inheritdoc cref="LiftSeconds"/>
    public float RampSeconds { get; init; } = 11f;

    /// <inheritdoc cref="LiftSeconds"/>
    public float ShutSeconds { get; init; } = 16f;

    /// <inheritdoc cref="LiftSeconds"/>
    public float EndSeconds { get; init; } = 17.5f;

    /// <summary>How much faster it gets each second once the player is aboard, its most, and how fast it climbs in the end, in metres a second.</summary>
    public float TakeOffQuickens { get; init; } = 4f;

    /// <inheritdoc cref="TakeOffQuickens"/>
    public float TakeOffSpeed { get; init; } = 27f;

    /// <inheritdoc cref="TakeOffQuickens"/>
    public float ClimbSpeed { get; init; } = 4.2f;

    /// <summary>What the count at the top of the screen is called, and why the mission ended if it runs out.</summary>
    public string Label { get; init; } = "TAKE-OFF";

    /// <summary>What the screen says to somebody who has come out with something still to do behind them: the plane stays where it is until they have been back.</summary>
    public string NotYet { get; init; } = "NOT YET: SOMETHING IS LEFT TO DO INSIDE";

    /// <inheritdoc cref="Label"/>
    public string MissedWhy { get; init; } = "THE PLANE WENT WITHOUT YOU";
}
