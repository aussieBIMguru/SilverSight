namespace SilverSight.Sim.World;

/// <summary>
/// Somebody worth listening to from a long way off (R63): the distance microphone is held on them, through glass if need be,
/// until all of what they say has been heard. What has been heard stays heard when they are lost for a while. First guesses.
/// </summary>
/// <param name="Who">The id of the figure who talks.</param>
/// <param name="Seconds">How long they must be listened to, in all.</param>
public sealed record ListenDef(string Who, float Seconds)
{
    /// <summary>What they are heard to say, spread evenly over <see cref="Seconds"/>.</summary>
    public string[] Lines { get; init; } = [];

    /// <summary>How far the microphone picks them up, in metres.</summary>
    public float Metres { get; init; } = 35f;
}
