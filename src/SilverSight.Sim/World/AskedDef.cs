namespace SilverSight.Sim.World;

/// <summary>
/// Favours the player is asked for, and not the other way about (COMMAND, R69; Gavin: "we get requests in from Sparrow for favors, that we
/// need to get to the nearest wall panel to trigger via hacking them"). Somebody on the radio calls, one panel wakes, and the player has so
/// long to work it. Some may be missed. Every number is a first guess but the thirty seconds, which are Gavin's.
/// Where there are three they are by clearance, the easiest first.
/// </summary>
/// <param name="Objective">The id of the objective, of the kind <see cref="ObjectiveKind.Hold"/>, that is done once the last has been dealt with, and fails with one miss too many.</param>
/// <param name="Asks">The favours, in the order they are asked.</param>
public sealed record AskedDef(string Objective, AskDef[] Asks)
{
    /// <summary>Who asks, in capitals, as the player's view has it.</summary>
    public string Name { get; init; } = "SPARROW";

    /// <summary>The voice of whoever asks (<see cref="RadioCueDef.Voice"/>).</summary>
    public string Voice { get; init; } = string.Empty;

    /// <summary>Seconds from the call to its being too late.</summary>
    public float[] Seconds { get; init; } = [30f, 30f, 30f];

    /// <summary>How many may be missed.</summary>
    public int[] MayMiss { get; init; } = [2, 1, 0];

    /// <summary>The id of the objective after which nothing more is asked: whatever is out is called off, and costs nothing. Null for never.</summary>
    public string? Until { get; init; }

    /// <summary>What the screen gives as the reason, in capitals, when one too many has been missed.</summary>
    public string Why { get; init; } = "TOO MANY MISSED";

    /// <summary>Everything that can be said for them, at any clearance.</summary>
    public IEnumerable<string> Lines => Asks.SelectMany(ask => (string[])[ask.Call, ask.Thanks, ask.Missed]).Where(line => line.Length > 0);
}

/// <summary>One favour asked of the player (<see cref="AskedDef"/>).</summary>
/// <param name="Panel">The id of the device it is done at, a <see cref="DeviceKind.Recorder"/>: dead until it is asked for.</param>
/// <param name="Kind">What it does for whoever asked.</param>
/// <param name="Box">The ground it is asked on, near its panel: least X, least Z, most X, most Z. Whoever has left it by the time the air is clear is not asked.</param>
public sealed record AskDef(string Panel, Favour Kind, float[] Box)
{
    /// <summary>What is said in asking.</summary>
    public required string Call { get; init; }

    /// <summary>What is said once it has been done.</summary>
    public string Thanks { get; init; } = string.Empty;

    /// <summary>What is said when it has been missed.</summary>
    public string Missed { get; init; } = string.Empty;

    /// <summary>What is wanted, in capitals and few words, as the player's view has it.</summary>
    public required string Wants { get; init; }

    /// <summary>The easiest clearance it is asked at.</summary>
    public string From { get; init; } = "agent";

    /// <summary>The objective that must be done before it is asked; null for none.</summary>
    public string? After { get; init; }

    /// <summary>Seconds after that before standing on <see cref="AskDef.Box"/> counts: nobody asks a favour of somebody who has just landed among ten guns.</summary>
    public float AfterSeconds { get; init; }
}
