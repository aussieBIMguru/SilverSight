using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A plane that is already moving, to be got aboard by its ramp (AIRPORT; Gavin, 29 Dec 2026). It heads south, its ramp to the
/// north, and gathers speed from the moment the player comes out onto the field. Reaching the ramp ends the player's part: they
/// are taken up it and turned to look back while the ground falls away and the ramp comes up. Miss it and the mission is over.
/// </summary>
/// <remarks>
/// Rooms can't move, so the plane is only looked at: scenery drawn shifted (<see cref="LevelState.PropShift"/>), its ramp swung on
/// its hinge (<see cref="LevelState.PropTilt"/>). Every number is a first guess until played.
/// </remarks>
/// <param name="Rooms">Ids of rooms: it starts to move when the player first stands in one.</param>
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

    /// <summary>How fast it goes when it starts, in metres a second, by clearance, easiest first; and how much faster it gets each second.</summary>
    public float[] Speed { get; init; } = [2f, 2.1f, 2.2f];

    /// <inheritdoc cref="Speed"/>
    public float[] Quickens { get; init; } = [0.05f, 0.07f, 0.09f];

    /// <summary>How far it goes before it is gone for good, in metres.</summary>
    public float GoneMetres { get; init; } = 170f;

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

    /// <inheritdoc cref="Label"/>
    public string MissedWhy { get; init; } = "THE PLANE WENT WITHOUT YOU";
}
