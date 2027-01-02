using SilverSight.Sim.Actors;

namespace SilverSight.Sim.World;

/// <summary>
/// Somebody lecturing a class, round and round, until they are interrupted (COMMAND, R69; Gavin: "the trainer is lecturing the recruits in a
/// 30 second loop or so of phrases"). The loop runs from the start of the mission, whoever is listening, so that the moment to break in is the
/// player's to pick. Every number is a first guess.
/// </summary>
/// <param name="Who">The id of the figure who talks: one with a <see cref="GuardDef"/>.</param>
/// <param name="Room">The id of the room it is given in: it is over when the player is in there.</param>
/// <param name="Said">What is said, in order, and then again from the top.</param>
public sealed record LectureDef(string Who, string Room, LectureLine[] Said)
{
    /// <summary>How near the player must be to hear it, in metres.</summary>
    public float Metres { get; init; } = 24f;

    /// <summary>Seconds the whole of it takes, once round.</summary>
    public float LoopSeconds { get; } = Said.Sum(line => line.Seconds);

    /// <summary>Whether something said is a line of it.</summary>
    public bool Has(in SpokenLine spoken)
    {
        if (spoken.Story)
        {
            foreach (LectureLine line in Said)
            {
                if (line.Text == spoken.Text)
                {
                    return true;
                }
            }
        }

        return false;
    }
}

/// <summary>One line of a <see cref="LectureDef"/>.</summary>
/// <param name="Text">The words.</param>
/// <param name="Seconds">From its first word to the next line's: the breath after it is counted as its own.</param>
public sealed record LectureLine(string Text, float Seconds)
{
    /// <summary>True for the line it is funniest to be interrupted at.</summary>
    public bool Ironic { get; init; }
}

/// <summary>
/// Passages gone along on hands and knees (COMMAND's air vents): there is no hand free for a gun, so whatever is out is put away, and comes
/// back once the player is on their feet.
/// </summary>
/// <param name="Rooms">The ids of the rooms.</param>
public sealed record CrawlDef(string[] Rooms);

/// <summary>
/// Alarms that ring no more once an objective is done (COMMAND: Eagle cuts them in the vents). The guards are not told: whoever would
/// ring one still tries.
/// </summary>
/// <param name="After">The id of the objective.</param>
/// <param name="Until">The id of an objective after which they work again, or null for never: something with a wire of its own.</param>
public sealed record AlarmsCutDef(string After, string? Until = null);
