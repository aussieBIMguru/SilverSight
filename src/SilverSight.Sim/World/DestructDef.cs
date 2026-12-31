using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A place coming apart round the player (R36; COUNTDOWN's way out. Gavin, 25 Dec 2026: "more dramatic,
/// with an alarm and self destruct alert, shaking, explosions as you head out as slabs drop"). From the
/// moment <see cref="After"/> is done until the mission is over: its beacons are lit and its alarm
/// sounds (the view and the sound do those, from <see cref="GameSim.DestructRunning"/>); the whole place
/// shudders every so often (<see cref="RumbleSeconds"/>); explosions go off behind the player as they
/// go (<see cref="Bursts"/>); and patches of floor burn (<see cref="Fires"/>). How long there is to get
/// out is a clock's business (<see cref="ClockDef.Kills"/>), and what falls is <see cref="FallDef"/>'s.
/// Every number is a first guess.
/// </summary>
/// <param name="After">The id of the objective that starts it.</param>
public sealed record DestructDef(string After)
{
    /// <summary>Seconds after that before it starts: a breath, for what has just happened to be seen and spoken of.</summary>
    public float AfterSeconds { get; init; }

    /// <summary>The explosions on the way out.</summary>
    public BurstDef[] Bursts { get; init; } = [];

    /// <summary>The patches of floor that burn: from the moment it starts, but for those a <see cref="Spreads"/> has catch later.</summary>
    public FireDef[] Fires { get; init; } = [];

    /// <summary>What goes a piece at a time, as the player comes to it (HAVEN; Gavin, 31 Dec 2026: "maybe its a more gradual breakdown as we ascend"). Empty for a place that goes all at once.</summary>
    public SpreadDef[] Spreads { get; init; } = [];

    /// <summary>
    /// Seconds between one shudder of the whole place and the next, taken in turn and gone round
    /// again: unequal gaps, so it does not tick like a clock. Empty for none.
    /// </summary>
    public float[] RumbleSeconds { get; init; } = [2.6f, 1.7f, 3.4f, 2.1f];

    /// <summary>How hard each shudder jolts the view, 0 to 1, taken in turn as <see cref="RumbleSeconds"/> is.</summary>
    public float[] RumbleStrength { get; init; } = [0.45f, 0.3f, 0.6f, 0.35f];

    /// <summary>What the screen says as it starts; empty says nothing.</summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>
/// One explosion of a <see cref="DestructDef"/>. It goes off when the player has first stood in
/// <see cref="Box"/> (which should be a little way past it, so that it is behind them: it chases, it does
/// not block), or when the place has been coming apart for <see cref="AtSeconds"/>, whichever is first:
/// someone who dawdles is caught up by them. It is a real explosion: it hurts whoever is within
/// <see cref="Radius"/> with a clear line to it, guards included.
/// </summary>
/// <param name="At">Where it goes off.</param>
public sealed record BurstDef(Vector3 At)
{
    /// <summary>A rectangle in plan, as west, north, east, south: it goes off once the player has stood in it. Empty for one that goes only by the clock.</summary>
    public float[] Box { get; init; } = [];

    /// <summary>Seconds since the place began to come apart at which it goes off anyway; 0 for one that waits for the player.</summary>
    public float AtSeconds { get; init; }

    /// <summary>Seconds after the player steps into the box before it goes off.</summary>
    public float DelaySeconds { get; init; }

    /// <summary>How far it reaches, in metres, and what it does at its centre.</summary>
    public float Radius { get; init; } = 4f;

    /// <inheritdoc cref="Radius"/>
    public float Damage { get; init; } = 40f;
}

/// <summary>
/// One piece of a place's going (<see cref="DestructDef.Spreads"/>): a fire that catches, or roof that comes down. It happens when the
/// player has come near it on its own floor, so that it is seen to, or by the clock if they have not. It never happens on top of
/// anybody: while somebody is within <see cref="ClearMetres"/> of it, it waits.
/// </summary>
/// <param name="At">Its middle, at floor height.</param>
public sealed record SpreadDef(Vector3 At)
{
    /// <summary>How near the player is, in plan, when it happens.</summary>
    public float WithinMetres { get; init; } = 9f;

    /// <summary>Seconds since the place began to come apart at which it happens anyway.</summary>
    public float AtSeconds { get; init; }

    /// <summary>How far from its middle everybody must be, in plan.</summary>
    public float ClearMetres { get; init; } = 2.2f;

    /// <summary>Ids of the props that are not there until it happens.</summary>
    public string[] Shows { get; init; } = [];

    /// <summary>How far those props are seen to drop, in metres; 0 for what is simply there, such as a flame.</summary>
    public float DropMetres { get; init; }

    /// <summary>The id of a lamp that is dark until then, or null.</summary>
    public string? Lamp { get; init; }

    /// <summary>Which of <see cref="DestructDef.Fires"/> it is that catches, or −1 for none.</summary>
    public int Fire { get; init; } = -1;
}

/// <summary>
/// A patch of floor that burns (<see cref="DestructDef.Fires"/>): whoever of the player stands in it is
/// hurt for as long as they do. It is drawn as flames; a level should leave a way round it.
/// </summary>
/// <param name="Box">A rectangle in plan, as west, north, east, south.</param>
/// <param name="Y">The height of the floor it burns on.</param>
public sealed record FireDef(float[] Box, float Y)
{
    /// <summary>What it does to the player for each second stood in it, taken a quarter of a second at a time.</summary>
    public float DamagePerSecond { get; init; } = 36f;

    /// <summary>How far above <see cref="Y"/> it still burns: a jump over the edge of it is not through it.</summary>
    public float HighMetres { get; init; } = 1.2f;

    /// <summary>Whether a point is in it.</summary>
    public bool Holds(Vector3 feet) =>
        Box.Length == 4 && feet.X >= Box[0] && feet.Z >= Box[1] && feet.X <= Box[2] && feet.Z <= Box[3] && feet.Y >= Y - 0.3f && feet.Y <= Y + HighMetres;
}
