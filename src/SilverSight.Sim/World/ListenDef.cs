namespace SilverSight.Sim.World;

/// <summary>
/// Somebody worth listening to from a long way off (R63): the distance microphone is held on them, through glass if need be,
/// until all of what they say has been heard. What has been heard stays heard when they are lost for a while. First guesses.
/// </summary>
/// <param name="Who">The id of the figure who talks.</param>
/// <param name="Seconds">How long they must be listened to, in all. Not used with <see cref="Said"/>, which takes as long as its lines do.</param>
public sealed record ListenDef(string Who, float Seconds = 0f)
{
    /// <summary>What they are heard to say, spread evenly over <see cref="Seconds"/>.</summary>
    public string[] Lines { get; init; } = [];

    /// <summary>
    /// What is heard where more than one of them speaks (FACTORY, R67), each line with whose it is: shown and said as a line on the radio is,
    /// and waiting for whoever is on it. The talk has been heard when the last line has been said, and no radio cue breaks into it. Used instead of <see cref="Lines"/>.
    /// </summary>
    public HeardLine[] Said { get; init; } = [];

    /// <summary>The id of an objective that must be done before they have anything to say, or null for none.</summary>
    public string? After { get; init; }

    /// <summary>How far the microphone picks them up, in metres.</summary>
    public float Metres { get; init; } = 35f;
}

/// <summary>One line of a talk overheard (<see cref="ListenDef.Said"/>).</summary>
/// <param name="Who">What the subtitle calls whoever says it, in capitals.</param>
/// <param name="Voice">The voice it is said in, by the name the game's voices know it by.</param>
/// <param name="Text">The words.</param>
public sealed record HeardLine(string Who, string Voice, string Text);
