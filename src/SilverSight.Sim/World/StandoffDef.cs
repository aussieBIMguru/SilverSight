using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// Men holding a hall full of hostages in front of a television camera, and the one way to break it
/// (CHAMBERS, R44; Gavin: "you need to hit the left on a countdown from 3..2..1..now!"). The hall is watched
/// from above; go in before the watchers are down, be seen for too long, fire a shot that is heard, or go for
/// the men on the stage, and the hostages are shot and the mission is over. Come up to the line with the
/// rows clear and the leader stops you; the radio counts; the player takes one screen while a marksman takes
/// the other, and in the dark the hostages run. Every number is a first guess until played.
/// </summary>
/// <param name="Hall">Ids of the rooms the hostages and the rows of seats are in: the hall and its stage.</param>
/// <param name="Around">Ids of the rooms that look into it, where a loud shot is heard by the men in it.</param>
/// <param name="Leader">The id of the figure who does the talking.</param>
public sealed record StandoffDef(string[] Hall, string[] Around, string Leader)
{
    /// <summary>Ids of the men who watch the hall from above: until they are down nobody can go in.</summary>
    public string[] Watchers { get; init; } = [];

    /// <summary>Ids of the men down in the rows, who must be dealt with before the leader will be faced.</summary>
    public string[] Rows { get; init; } = [];

    /// <summary>Ids of others near the hall who would shout into it if they saw somebody.</summary>
    public string[] Others { get; init; } = [];

    /// <summary>Ids of the men on the stage, who would do the shooting. They are <see cref="GuardDef.Performs"/>: they see nothing but the show until it is broken.</summary>
    public string[] Captors { get; init; } = [];

    /// <summary>Ids of the hostages.</summary>
    public string[] Hostages { get; init; } = [];

    /// <summary>Ids of bystanders on the stage who run with them: a camera crew.</summary>
    public string[] Bystanders { get; init; } = [];

    /// <summary>The id of the hostage one of the captors seizes when the lights go, who does not get away until he is stopped; null for none.</summary>
    public string? Seized { get; init; }

    /// <summary>A rectangle in plan (west, north, east, south): with the rows clear, stepping into it brings the leader's warning.</summary>
    public float[] Line { get; init; } = [];

    /// <summary>A rectangle in plan too near the stage: set foot in it before the shot and it is all over.</summary>
    public float[] TooNear { get; init; } = [];

    /// <summary>Seconds the player may be in it: a step over the line while he is saying so is not an answer to him.</summary>
    public float TooNearSeconds { get; init; } = 1.5f;

    /// <summary>The id of the prop that is the player's screen, and of the marksman's.</summary>
    public string PlayersScreen { get; init; } = string.Empty;

    /// <inheritdoc cref="PlayersScreen"/>
    public string MarksmansScreen { get; init; } = string.Empty;

    /// <summary>The id of the lamp that goes out with each screen.</summary>
    public string PlayersLamp { get; init; } = string.Empty;

    /// <inheritdoc cref="PlayersLamp"/>
    public string MarksmansLamp { get; init; } = string.Empty;

    /// <summary>Where the marksman's shot comes from, for its streak.</summary>
    public Vector3 MarksmanAt { get; init; }

    /// <summary>The thing the player is given when their screen goes out in time, for an objective to be about.</summary>
    public string Token { get; init; } = "standoff.broken";

    /// <summary>Seconds from the word to the last moment the player's shot still counts, by clearance. On Covert Agent a miss leaves just time for a second round from the Longacre.</summary>
    public float[] ShotSeconds { get; init; } = [3f, 2f, 1.6f];

    /// <summary>Seconds a man who has seen the player takes before the stage hears of it, by clearance: long enough to stop him, if only just on Covert Agent.</summary>
    public float[] SeenSeconds { get; init; } = [7f, 4f, 2f];

    /// <summary>Seconds the seized hostage has, by clearance.</summary>
    public float[] SeizedSeconds { get; init; } = [14f, 10f, 9f];

    /// <summary>Seconds the player may be in the hall with a watcher still up before he has them.</summary>
    public float WatchedSeconds { get; init; } = 1.5f;

    /// <summary>How much before the word a shot is let count: nobody's finger is that good. Seconds.</summary>
    public float EarlySeconds { get; init; } = 0.25f;

    /// <summary>Seconds given to the leader's warning, and then to the radio's instructions, before the count begins.</summary>
    public float WarningSeconds { get; init; } = 11f;

    /// <inheritdoc cref="WarningSeconds"/>
    public float OrdersSeconds { get; init; } = 8.4f;

    /// <summary>Seconds from the shot until the men on the stage have their own night vision down and are fighting.</summary>
    public float ScrambleSeconds { get; init; } = 3.2f;

    /// <summary>Where along the plan the doors stand that the hostages run for: let go and thrown open by the shot.</summary>
    public Vector2[] Doors { get; init; } = [];

    /// <summary>The height of those doors.</summary>
    public float DoorsY { get; init; }

    /// <summary>What the leader says as he stops the player, as he gives up on talking, and as the lights go.</summary>
    public string WarningLine { get; init; } = string.Empty;

    /// <inheritdoc cref="WarningLine"/>
    public string EndedLine { get; init; } = string.Empty;

    /// <inheritdoc cref="WarningLine"/>
    public string DarkLine { get; init; } = string.Empty;

    /// <summary>What the radio says while the leader waits for an answer, and the four words of the count.</summary>
    public string OrdersLine { get; init; } = string.Empty;

    /// <inheritdoc cref="OrdersLine"/>
    public string[] CountLines { get; init; } = ["Three.", "Two.", "One.", "Now!"];

    /// <summary>What the radio says to a player who comes up to the line with men still in the rows; empty for nothing.</summary>
    public string RowsLine { get; init; } = string.Empty;

    /// <summary>What the screen says to a player who comes up to one of the hall's doors while it is still watched, and how near that is, in metres.</summary>
    public string DoorMessage { get; init; } = string.Empty;

    /// <inheritdoc cref="DoorMessage"/>
    public float DoorMetres { get; init; } = 2.4f;

    /// <summary>Why the mission is over, in capitals.</summary>
    public string LostReason { get; init; } = "THE HOSTAGES ARE DEAD";
}