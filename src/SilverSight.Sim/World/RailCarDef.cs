namespace SilverSight.Sim.World;

/// <summary>
/// Floors nobody stands on and lives (LAIR's lava): whoever's feet come down on one is dead, the player
/// and anyone else alike. The level should fence such a floor off, or leave it open only where stepping
/// in is plainly a choice.
/// </summary>
/// <param name="Rooms">The ids of the rooms whose floors kill.</param>
public sealed record DeadlyFloorDef(string[] Rooms)
{
    /// <summary>How far above the floor the feet may be and still be in it, in metres. A first guess.</summary>
    public float ReachMetres { get; init; } = 0.3f;

    /// <summary>What the screen says when it is the player.</summary>
    public string Message { get; init; } = string.Empty;
}

/// <summary>One place a <see cref="RailCarDef"/> stands for a while.</summary>
/// <param name="X">Where the middle of the car stops along the line.</param>
/// <param name="Prop">
/// The id of a prop the size of the car, standing there: it is in the level only while the car stands
/// at this stop, so that the car is cover then and nothing is in the way when it has gone.
/// </param>
public sealed record RailStopDef(float X, string Prop);

/// <summary>
/// A car that runs a line on a clock (LAIR's works car; Gavin, 25 Dec 2026: "Car kills"). The line lies
/// along X. Each pass the car comes on at one end, runs to each stop in turn, stands there, and goes off
/// at the other end; the next pass comes back the other way. Where it is at any moment is a pure
/// function of the sim's clock (<see cref="At"/>). Moving, it kills whoever it reaches. Standing, the
/// stop's prop is there in its place and is as solid as any wall. Every number is a first guess.
/// </summary>
public sealed record RailCarDef
{
    /// <summary>The ids of the rooms the line runs through: anyone in one of them, in the car's way, is struck.</summary>
    public required string[] Rooms { get; init; }

    /// <summary>
    /// The ids of the props that are the car while it moves, one for each of <see cref="Rooms"/>: scenery,
    /// each drawn where the car is while it is in that room, and not there otherwise.
    /// </summary>
    public string[] Ghosts { get; init; } = [];

    /// <summary>The X the car comes on at, at the line's low end, and the X it goes off at, at its high end.</summary>
    public required float FromX { get; init; }

    /// <inheritdoc cref="FromX"/>
    public required float ToX { get; init; }

    /// <summary>The car's two sides, as Z, and the height of the bed it runs over.</summary>
    public required float Z0 { get; init; }

    /// <inheritdoc cref="Z0"/>
    public required float Z1 { get; init; }

    /// <inheritdoc cref="Z0"/>
    public float FloorY { get; init; }

    /// <summary>How long the car is, and how high, in metres.</summary>
    public float Length { get; init; } = 6f;

    /// <inheritdoc cref="Length"/>
    public float Height { get; init; } = 2.4f;

    /// <summary>How fast it runs, in metres a second.</summary>
    public float Speed { get; init; } = 16f;

    /// <summary>Where it stands, in order from the low end of the line to the high.</summary>
    public RailStopDef[] Stops { get; init; } = [];

    /// <summary>Seconds it stands at each stop.</summary>
    public float StopSeconds { get; init; } = 5f;

    /// <summary>Seconds from the start of one pass to the start of the next.</summary>
    public float PeriodSeconds { get; init; } = 40f;

    /// <summary>Seconds into the level at which the first pass starts.</summary>
    public float FirstSeconds { get; init; } = 14f;

    /// <summary>How long before it comes into a room the player on the line there is warned, in seconds.</summary>
    public float WarnSeconds { get; init; } = 3f;

    /// <summary>What the screen says as it comes, and when it strikes the player.</summary>
    public string WarnMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="WarnMessage"/>
    public string StruckMessage { get; init; } = string.Empty;

    /// <summary>
    /// The ids of props that are shutters across the line where it goes through a wall: each is gone
    /// while the car is within <see cref="ShutterMetres"/> of it along the line, and back when the car
    /// has passed. Put something dark behind each: an open shutter shows the tunnel.
    /// </summary>
    public string[] Shutters { get; init; } = [];

    /// <inheritdoc cref="Shutters"/>
    public float ShutterMetres { get; init; } = 16f;

    /// <summary>
    /// What the top of the screen calls the car while it counts the seconds until the car reaches someone
    /// on the line or beside it (in a room that opens onto the line); empty counts nothing.
    /// </summary>
    public string DueLabel { get; init; } = string.Empty;

    /// <summary>How many seconds off the car is when that count begins.</summary>
    public float DueSeconds { get; init; } = 6f;

    /// <summary>How long one pass takes from coming on to going off, in seconds.</summary>
    public float PassSeconds => MathF.Abs(ToX - FromX) / Speed + Stops.Length * StopSeconds;

    /// <summary>Where the car is at a time.</summary>
    /// <param name="seconds">The sim's clock.</param>
    /// <returns>
    /// Whether it is on the line at all; where its middle is; the stop it is standing at, or −1 while it
    /// moves; which way it is going (1 towards the high end, −1 towards the low); and which pass this is.
    /// </returns>
    public (bool Present, float X, int Stop, int Way, int Pass) At(double seconds)
    {
        double since = seconds - FirstSeconds;
        if (since < 0.0 || PeriodSeconds <= 0f || Speed <= 0f)
        {
            return (false, FromX, -1, 1, -1);
        }

        int pass = (int)Math.Floor(since / PeriodSeconds);
        float into = (float)(since - pass * (double)PeriodSeconds);
        bool up = pass % 2 == 0;
        float from = up ? FromX : ToX, to = up ? ToX : FromX, way = MathF.Sign(to - from);
        float at = from;
        for (int i = 0; i <= Stops.Length; i++)
        {
            // The next place it makes for: each stop in the order it meets them, then the far end.
            int stop = i < Stops.Length ? (up ? i : Stops.Length - 1 - i) : -1;
            float next = stop >= 0 ? Stops[stop].X : to;
            float run = MathF.Abs(next - at) / Speed;
            if (into < run)
            {
                return (true, at + way * into * Speed, -1, (int)way, pass);
            }

            into -= run;
            at = next;
            if (stop >= 0)
            {
                if (into < StopSeconds)
                {
                    return (true, at, stop, (int)way, pass);
                }

                into -= StopSeconds;
            }
        }

        // Gone off the far end until the next pass.
        return (false, to, -1, (int)way, pass);
    }
}
