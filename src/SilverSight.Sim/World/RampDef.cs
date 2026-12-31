using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// The back of a plane, held until it goes (HAVEN, R57; Gavin, 30 Dec 2026: "we have to hold down the plane from the back as guards
/// advance on us, with about 20 seconds left on the timer the plane begins taking off ... we see the missile land"). First a run
/// to it that is a scene; then a stand in its hold with the player's own hands; then it rolls, and they only look and fire; then
/// the clock is out, and what it was counting to lands behind them. It ends the mission (<see cref="ObjectiveKind.Board"/>).
/// Every number is a first guess.
/// </summary>
/// <param name="Room">The id of the room at the top of the way out where the run begins.</param>
/// <param name="After">The id of the objective before which it does not.</param>
/// <param name="Objective">The id of the objective, of the kind <see cref="ObjectiveKind.Hold"/>, that is done as the run begins: the way out.</param>
/// <param name="Clock">The id of the clock it is played against (<see cref="ClockDef"/>).</param>
public sealed record RampDef(string Room, string After, string Objective, string Clock)
{
    /// <summary>The way the player is run along, feet on the ground, ending where they stand in the hold.</summary>
    public Vector3[] Way { get; init; } = [];

    /// <summary>How fast, in metres a second, and how far ahead of them whoever is with them runs (<see cref="PartnerDef"/>), in metres.</summary>
    public float RunSpeed { get; init; } = 6.4f;

    /// <inheritdoc cref="RunSpeed"/>
    public float AheadMetres { get; init; } = 3f;

    /// <summary>
    /// Where whoever is with them goes on to from the end of the way, feet on the ground: through the door to the front of the plane, and
    /// out of sight past it. The player watches them through it before turning round. Empty for somebody who is simply gone.
    /// </summary>
    public Vector3[] Through { get; init; } = [];

    /// <summary>What the ids of the leaf of that door begin with, among the <see cref="Hull"/>'s; empty for none; and how far it slides to be open.</summary>
    public string Door { get; init; } = string.Empty;

    /// <inheritdoc cref="Door"/>
    public Vector3 DoorSlides { get; init; }

    /// <summary>What is said on the run; the times are from its beginning.</summary>
    public TakenLine[] RunLines { get; init; } = [];

    /// <summary>What the view is turned to at the end of the run: back out over the ramp.</summary>
    public Vector3 LooksAt { get; init; }

    /// <summary>What the clock is put to as the stand begins: whatever is left on it, but no less than the first of these and no more than the second, in seconds.</summary>
    public float LeastSeconds { get; init; } = 38f;

    /// <inheritdoc cref="LeastSeconds"/>
    public float MostSeconds { get; init; } = 60f;

    /// <summary>The health the stand is begun with at the least: a mission of a quarter of an hour is not to be lost to the first round at the end of it.</summary>
    public float LeastHealth { get; init; }

    /// <summary>What is said as the stand begins, over the radio, and as it rolls.</summary>
    public string StandLine { get; init; } = string.Empty;

    /// <inheritdoc cref="StandLine"/>
    public string RollLine { get; init; } = string.Empty;

    /// <summary>The floor of the hold the player may stand on, in plan: west, north, east, south. They do not leave it.</summary>
    public float[] Hold { get; init; } = [];

    /// <summary>The waves that come, and how many seconds into the stand (<see cref="GuardDef.Wave"/>).</summary>
    public RampWave[] Waves { get; init; } = [];

    /// <summary>Seconds left on the clock at which it rolls (Gavin: "about 20 seconds left").</summary>
    public float RollsAt { get; init; } = 20f;

    /// <summary>What the ids of the props the plane is drawn as begin with, and how far above where they are drawn the level put them.</summary>
    public string Hull { get; init; } = string.Empty;

    /// <inheritdoc cref="Hull"/>
    public float BuiltAbove { get; init; } = 30f;

    /// <summary>What the ids of the plane's solid parts begin with, which are only there while it stands; empty for none.</summary>
    public string Stops { get; init; } = string.Empty;

    /// <summary>The way it goes, flat and one metre long; how fast it gains, in metres a second each second; and the most it does.</summary>
    public Vector3 Heading { get; init; } = Vector3.UnitX;

    /// <inheritdoc cref="Heading"/>
    public float Quickens { get; init; } = 1.7f;

    /// <inheritdoc cref="Heading"/>
    public float TopSpeed { get; init; } = 46f;

    /// <summary>Seconds after it rolls that it leaves the ground, and how fast it then climbs, in metres a second.</summary>
    public float LiftSeconds { get; init; } = 15f;

    /// <inheritdoc cref="LiftSeconds"/>
    public float ClimbSpeed { get; init; } = 4f;

    /// <summary>Where what the clock counts to comes down.</summary>
    public Vector3 Lands { get; init; }

    /// <summary>How fast the wave of it comes after them, in metres a second.</summary>
    public float WaveSpeed { get; init; } = 170f;

    /// <summary>Seconds after it lands that the mission is over.</summary>
    public float EndSeconds { get; init; } = 14f;
}

/// <summary>Men who come at a <see cref="RampDef"/>.</summary>
/// <param name="At">Seconds into the stand.</param>
/// <param name="Wave">Their wave number.</param>
public sealed record RampWave(float At, int Wave);
