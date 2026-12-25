using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A gun on a mount that turns to a target and fires (R36; COUNTDOWN's booth, where the base's own
/// remote guns end Varrick). It is a thing in the level from the start: at rest it points where the level
/// set it, or follows the player about without firing (<see cref="WatchesPlayer"/>), until something
/// gives it an order (<see cref="ReckoningDef"/>). Then it swings to whoever it was given, at its own
/// pace, and fires only once it is on them. It is drawn as a mount and a barrel; it stops nobody and
/// cannot be shot out. Every number is a first guess.
/// </summary>
/// <param name="Id">Stable name.</param>
/// <param name="Room">The id of the room it is mounted in.</param>
/// <param name="Pivot">Where it turns about: the middle of its mount.</param>
public sealed record TurretDef(string Id, string Room, Vector3 Pivot)
{
    /// <summary>Where it points with nothing to do: heading (0 faces −Z, positive turns left) and tilt (negative is down), in degrees.</summary>
    public float RestYawDegrees { get; init; }

    /// <inheritdoc cref="RestYawDegrees"/>
    public float RestPitchDegrees { get; init; }

    /// <summary>
    /// True for one that turns to follow the player while it has no order and they are within
    /// <see cref="WatchMetres"/>: it never fires at them. A gun that has had you in its sights all along.
    /// </summary>
    public bool WatchesPlayer { get; init; }

    /// <inheritdoc cref="WatchesPlayer"/>
    public float WatchMetres { get; init; } = 30f;

    /// <summary>The most it may turn either side of <see cref="RestYawDegrees"/> while only watching: its slot in the wall. Under an order it turns as far as it must.</summary>
    public float WatchArcDegrees { get; init; } = 50f;

    /// <summary>How fast it turns, in degrees a second.</summary>
    public float TurnDegreesPerSecond { get; init; } = 110f;

    /// <summary>How long its barrel is, from the pivot to the muzzle, in metres.</summary>
    public float BarrelMetres { get; init; } = 0.7f;

    /// <summary>Seconds between its shots, and what each does to whoever it is turned on.</summary>
    public float ShotSeconds { get; init; } = 0.1f;

    /// <inheritdoc cref="ShotSeconds"/>
    public float Damage { get; init; } = 30f;

    /// <summary>One round in this many goes wide and marks whatever is behind its target; 0 for none.</summary>
    public int WideEvery { get; init; } = 3;

    /// <summary>The unit direction a heading and a tilt point in.</summary>
    public static Vector3 Direction(float yawRadians, float pitchRadians)
    {
        float level = MathF.Cos(pitchRadians);
        return new Vector3(-MathF.Sin(yawRadians) * level, MathF.Sin(pitchRadians), -MathF.Cos(yawRadians) * level);
    }
}

/// <summary>How somebody's staged end comes (<see cref="ReckoningDef"/>).</summary>
public enum ReckoningMeans
{
    /// <summary>The place's own guns (<see cref="TurretDef"/>) turn on him and fire.</summary>
    Guns,
    /// <summary>Gas is let into the room he is in, and he chokes.</summary>
    Gas,
}

/// <summary>
/// Somebody's end, staged, and not by the player's hand (R36; COUNTDOWN: STORY's last scene stamps
/// Varrick's file WRITTEN OFF). When <see cref="After"/> is done a short scene is played out in lines of
/// the story, said by <see cref="Who"/> at set moments; then whoever he answered to deals with him, by
/// <see cref="Means"/>. He dies where he stands and stays there to be seen. It is nobody's kill.
/// It takes the place of R31's floor that went (Gavin, 25 Dec 2026: "It might make more sense for the
/// ending to not have a floor drop, maybe a gas and Varrick chokes in the fumes and dies, or machine
/// guns that turn on him and fire, showing someone took him out"). Every number is a first guess.
/// </summary>
/// <param name="After">The id of the objective that starts it.</param>
public sealed record ReckoningDef(string After)
{
    /// <summary>The id of the figure it happens to; his lines stop if he is dead before they are said.</summary>
    public string Who { get; init; } = string.Empty;

    /// <summary>What is said, and when, in seconds since it began.</summary>
    public SceneLine[] Lines { get; init; } = [];

    /// <summary>How it is done.</summary>
    public ReckoningMeans Means { get; init; } = ReckoningMeans.Guns;

    /// <summary>With <see cref="ReckoningMeans.Guns"/>: the ids of the turrets that turn on him.</summary>
    public string[] Turrets { get; init; } = [];

    /// <summary>
    /// Seconds from the start at which it turns on him: the guns begin to swing round, or the gas
    /// begins to come in. He is seen to notice (<see cref="NoticeClip"/>).
    /// </summary>
    public float TurnSeconds { get; init; } = 20f;

    /// <summary>Seconds from the start at which the guns open fire (they hold until then even if they are on him already).</summary>
    public float FireSeconds { get; init; } = 22f;

    /// <summary>Seconds from the start by which he is dead whatever else has happened: the gas has done its work, or a gun that could not bear on him is not waited for.</summary>
    public float DeadSeconds { get; init; } = 26f;

    /// <summary>The name of a clip he takes up as it turns on him; empty leaves him as he was.</summary>
    public string NoticeClip { get; init; } = string.Empty;

    /// <summary>With <see cref="ReckoningMeans.Gas"/>: seconds between one puff of it and the next, and how wide each is in metres.</summary>
    public float GasEverySeconds { get; init; } = 0.35f;

    /// <inheritdoc cref="GasEverySeconds"/>
    public float GasMetres { get; init; } = 2.2f;

    /// <summary>
    /// With <see cref="ReckoningMeans.Guns"/>: ids of panes that star while the guns fire and do not
    /// break (armoured glass he is behind): a mark is put on the face of each that is towards the
    /// player, about where they are looking at him through it, every <see cref="StarSeconds"/>.
    /// </summary>
    public string[] Stars { get; init; } = [];

    /// <inheritdoc cref="Stars"/>
    public float StarSeconds { get; init; } = 0.16f;

    /// <summary>What the screen says as it begins, as it turns on him, and when he is dead; empty says nothing.</summary>
    public string StartMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="StartMessage"/>
    public string TurnMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="StartMessage"/>
    public string EndMessage { get; init; } = string.Empty;
}

/// <summary>One line of a staged scene.</summary>
/// <param name="AtSeconds">Seconds since the scene began.</param>
/// <param name="Text">The words.</param>
public sealed record SceneLine(float AtSeconds, string Text)
{
    /// <summary>The name of a clip the speaker takes up as he says it (<c>telephone</c>); empty leaves him as he was.</summary>
    public string Clip { get; init; } = string.Empty;
}
