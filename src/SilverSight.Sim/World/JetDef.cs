using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A jet the player flies off the end of a flight deck from their own eyes (CARRIER, R66; Gavin, 1 Jan 2027: "use E to start the jet,
/// push forward to accelerate, and have to time the takeoff moment with a speed gauge letting us know the sweet spot before we go off
/// the edge of the runway"). Use at the cockpit gets in, Use again starts it; from then on the throttle is theirs, and so is the moment.
/// The mission's <see cref="ObjectiveKind.Board"/> is done when it is well away; too slow off the edge is the sea, and the mission.
/// He wants it hard to fail: "its just for fun mainly". Every number is a first guess. Where there are three they are by clearance, the
/// easiest first.
/// </summary>
/// <param name="Hull">The id of the prop that stands for it: a box on the deck, with the jet's middle over its own.</param>
/// <param name="RunMetres">How far its middle goes before there is no deck under it.</param>
public sealed record JetDef(string Hull, float RunMetres)
{
    /// <summary>The way its nose points, and the deck runs: 0 is −Z, positive turns left.</summary>
    public float YawDegrees { get; init; }

    /// <summary>How near the cockpit the player must be to get in, in metres in plan.</summary>
    public float ReachMetres { get; init; } = 3.2f;

    /// <summary>The speed from which it will fly, in metres a second: where the gauge's green begins.</summary>
    public float[] FliesAt { get; init; } = [42f, 47f, 50f];

    /// <summary>Seconds past the edge, if it was going fast enough, in which pulling up still saves it.</summary>
    public float[] EdgeGraceSeconds { get; init; } = [0.8f, 0.5f, 0.3f];

    /// <summary>How much faster it goes each second with the throttle open, how much slower with it let go, and with it pulled back while it is still slow.</summary>
    public float Accelerates { get; init; } = 7f;

    /// <inheritdoc cref="Accelerates"/>
    public float Coasts { get; init; } = 2f;

    /// <inheritdoc cref="Accelerates"/>
    public float Brakes { get; init; } = 9f;

    /// <summary>The fastest it goes on the deck, in metres a second.</summary>
    public float TopSpeed { get; init; } = 66f;

    /// <summary>How far either side of the middle it can be steered, in metres. It can't be driven off the side.</summary>
    public float SteersMetres { get; init; } = 7f;

    /// <summary>How fast it goes across as it is steered, in metres a second.</summary>
    public float AsideSpeed { get; init; } = 5f;

    /// <summary>
    /// True for one that leaves from a strip on open ground (FACTORY, R67): there is no edge to go off. Past the end of the strip is rough
    /// ground, where it gains speed at <see cref="RoughGains"/> of the usual and can still be flown off.
    /// </summary>
    public bool OpenGround { get; init; }

    /// <inheritdoc cref="OpenGround"/>
    public float RoughGains { get; init; } = 0.5f;

    /// <summary>The start of the ids of the props that stand on the strip in its way: lorries, and what is left of other things. Empty for none.</summary>
    public string InTheWay { get; init; } = string.Empty;

    /// <summary>Half as wide as it is where it would catch something, in metres; the share of its speed it keeps when it does; and how long the throttle does nothing after, in seconds.</summary>
    public float HalfWide { get; init; } = 1.9f;

    /// <inheritdoc cref="HalfWide"/>
    public float KnockKeeps { get; init; } = 0.6f;

    /// <inheritdoc cref="HalfWide"/>
    public float KnockSeconds { get; init; } = 0.7f;

    /// <summary>How many of them it takes at each clearance before it is a wreck itself; 0 for any number. "Hard to fail": only the harder two can.</summary>
    public int[] Knocks { get; init; } = [0, 5, 4];

    /// <summary>Pulled up too soon, the nose drops back: the share of its speed that it keeps, and how long the throttle does nothing, in seconds.</summary>
    public float TooSoonKeeps { get; init; } = 0.88f;

    /// <inheritdoc cref="TooSoonKeeps"/>
    public float TooSoonSeconds { get; init; } = 0.6f;

    /// <summary>Seconds to climb in, for the engines to come up, and in the air before it is over.</summary>
    public float MountSeconds { get; init; } = 1.6f;

    /// <inheritdoc cref="MountSeconds"/>
    public float StartSeconds { get; init; } = 2.6f;

    /// <inheritdoc cref="MountSeconds"/>
    public float AwaySeconds { get; init; } = 7f;

    /// <summary>Whether a prop is the box that stands for a level's jet, and so isn't drawn itself.</summary>
    public static bool Hides(LevelDef level, string propId) => level.Mission?.Jet is JetDef jet && jet.Hull == propId;
}
