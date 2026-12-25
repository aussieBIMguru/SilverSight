namespace SilverSight.Sim.World;

/// <summary>
/// Something heavy that goes over the level on a rhythm: a train on the viaduct above (WORKSHOP). Each
/// time it is heard as a long roll, and what is seen of it is the level's own passing scenery
/// (<see cref="PassingDef"/>), set to come round at the same moment. Pure of the sim's clock.
/// </summary>
/// <param name="FirstSeconds">Seconds from the start of the level to the first.</param>
/// <param name="EverySeconds">Seconds from each to the next.</param>
/// <param name="Seconds">How long each takes to go over.</param>
public sealed record OverheadDef(float FirstSeconds, float EverySeconds, float Seconds)
{
    /// <summary>Whether one is going over at a time.</summary>
    public bool Over(double seconds)
    {
        if (seconds < FirstSeconds || EverySeconds <= 0f)
        {
            return false;
        }

        return (seconds - FirstSeconds) % EverySeconds < Seconds;
    }

    /// <summary>How many have started to go over by a time.</summary>
    public int Count(double seconds) => seconds < FirstSeconds || EverySeconds <= 0f ? 0 : 1 + (int)((seconds - FirstSeconds) / EverySeconds);
}
