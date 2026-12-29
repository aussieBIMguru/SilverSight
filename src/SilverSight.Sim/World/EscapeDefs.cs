using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Every cell in a place let go at once (ESCAPE; Gavin, 29 Dec 2026: "opening our cell and all cells for that matter via an override, so
/// we'll be going through a crowd of prisoners that will be somewhat chaotic"). The doors are <see cref="UnlockDef"/>s on the same
/// objective and the same wait. This is what goes with them: the alarm, everybody running, and the guards outside set upon.
/// </summary>
/// <param name="After">The id of the objective that begins it.</param>
/// <param name="AfterSeconds">Seconds after that until the doors go. A first guess.</param>
public sealed record JailbreakDef(string After, float AfterSeconds)
{
    /// <summary>The guards who are pulled down, and by whom.</summary>
    public SetUponDef[] SetUpon { get; init; } = [];

    /// <summary>How fast those who go for a guard run at him, in metres a second. A first guess.</summary>
    public float RushSpeed { get; init; } = 5f;

    /// <summary>How near one of them must get to have him down, in metres. A first guess.</summary>
    public float ReachMetres { get; init; } = 1.3f;

    /// <summary>Seconds after which he is down however far they have got: a crowd in a doorway must not leave an unarmed player to face him. A first guess.</summary>
    public float SurelySeconds { get; init; } = 4.5f;
}

/// <summary>One guard set upon by prisoners. Make him <see cref="GuardDef.Performs"/>, so that he minds nothing until it happens.</summary>
/// <param name="Guard">His id.</param>
/// <param name="By">The ids of those who go for him.</param>
public sealed record SetUponDef(string Guard, string[] By);

/// <summary>
/// A friend with a rifle, a long way off, who clears the way as the player goes forward (ESCAPE; Gavin, 29 Dec 2026: "a laser sight
/// fixes on each in succession when we're close enough to each and Sparrow announces point marks on them as he takes them out").
/// One man at a time: the light settles on him, the friend says so, and he is shot. It can't miss, and it waits for the player to come on.
/// </summary>
/// <param name="From">Where the rifle is. It may be anywhere: nothing between it and a mark is asked about.</param>
/// <param name="Marks">The ids of those to be shot, in the order they are looked at.</param>
public sealed record OverwatchDef(Vector3 From, string[] Marks)
{
    /// <summary>
    /// What the friend says as the light settles: the first for whoever is marked first, and so on, since who that is depends on how the
    /// player goes. The last is kept for the last of them. Empty for nothing said.
    /// </summary>
    public string[] Lines { get; init; } = [];

    /// <summary>Seconds the light rests on a man before the shot, and from one shot to the next light. First guesses.</summary>
    public float SettleSeconds { get; init; } = 1.3f;

    /// <inheritdoc cref="SettleSeconds"/>
    public float BetweenSeconds { get; init; } = 0.8f;

    /// <summary>How near the player must have come to a man for it to be his turn, in metres in plan, where he doesn't say otherwise. A first guess.</summary>
    public float NearMetres { get; init; } = 15f;
}

/// <summary>
/// The way out driven from the player's own eyes (ESCAPE; Gavin, 29 Dec 2026: "finishing the mission from the perspective of us driving
/// out into the blizzard/night"). Use at the machine starts it, once nothing else is left to do; from then on it is a scene, and
/// the mission's <see cref="ObjectiveKind.Board"/> is done when it ends.
/// </summary>
/// <param name="Hull">The id of the prop that stands for the machine: one of the level's <see cref="SnowmobileDef"/>s.</param>
/// <param name="Way">The way it goes, on the ground, from where it stands. A smooth line is drawn through the points.</param>
public sealed record RideOutDef(string Hull, Vector3[] Way)
{
    /// <summary>How near the player must be to get on, in metres from the machine's middle in plan. A first guess.</summary>
    public float ReachMetres { get; init; } = 2f;

    /// <summary>What Use would do, in capitals.</summary>
    public string Prompt { get; init; } = "RIDE OUT";

    /// <summary>Seconds to get on, and then until it moves off. First guesses.</summary>
    public float MountSeconds { get; init; } = 0.9f;

    /// <inheritdoc cref="MountSeconds"/>
    public float StartSeconds { get; init; } = 2f;

    /// <summary>How much faster it goes each second, and its most, in metres a second. First guesses.</summary>
    public float Quickens { get; init; } = 3f;

    /// <inheritdoc cref="Quickens"/>
    public float Speed { get; init; } = 14f;

    /// <summary>Seconds from getting on until it is all over. It stops short of the end of the way if that comes first.</summary>
    public float EndSeconds { get; init; } = 17f;

    /// <summary>What is said over the radio on the way, and when, in seconds from getting on.</summary>
    public RideLine[] Lines { get; init; } = [];
}

/// <summary>
/// A snowmobile (ESCAPE). In the sim it is one box, a prop, which stops bodies and rounds and may be blown up; what is drawn in its place
/// is the game's own model, or what is left of it.
/// </summary>
/// <param name="Hull">The id of the prop that stands for it.</param>
/// <param name="YawDegrees">The way its nose points: 0 is −Z, positive turns left.</param>
public sealed record SnowmobileDef(string Hull, float YawDegrees)
{
    /// <summary>Whether a prop is the box that stands for one of a level's snowmobiles, and so isn't drawn itself.</summary>
    public static bool Hides(LevelDef level, string propId)
    {
        foreach (SnowmobileDef machine in level.Snowmobiles)
        {
            if (machine.Hull == propId)
            {
                return true;
            }
        }

        return false;
    }
}
