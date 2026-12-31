namespace SilverSight.Sim.World;

/// <summary>
/// Switches thrown in the order somebody on the radio gives them (QUARRY, R48; Gavin: "pemberton guides
/// the hack/relay etc."). It begins when the player first stands near them. Each step has a line and one
/// right switch (a button of <see cref="ButtonAction.Switch"/>). A wrong one costs a few seconds with the
/// switches dead, and the step's line is said again: never the mission. The last right one gives
/// <see cref="Gives"/>, which whatever comes next asks for.
/// </summary>
/// <param name="Steps">The steps, in order.</param>
/// <param name="Gives">The id of the quest item given at the end.</param>
public sealed record HackDef(HackStep[] Steps, string Gives)
{
    /// <summary>How near the first step's switch the player must come for it to begin, in metres.</summary>
    public float BeginsWithin { get; init; } = 3.5f;

    /// <summary>True for it to begin only in the room the first switch is in: nearness goes through walls and floors, and a joke doesn't (MANSION's bust was remarked on from the bedroom over it).</summary>
    public bool OnlyInItsRoom { get; init; }

    /// <summary>Seconds the switches are dead after a wrong one. A first guess.</summary>
    public float DeadSeconds { get; init; } = 4f;

    /// <summary>Seconds from one tap on the microphone to the next.</summary>
    public const float TapSeconds = 0.14f;

    /// <summary>What is said after a wrong switch, one after another and then the last again.</summary>
    public string[] Wrong { get; init; } = [];

    /// <summary>What is said when the last is thrown.</summary>
    public string Finished { get; init; } = string.Empty;

    /// <summary>The id of an objective that sets the alarm off when it is done, or null.</summary>
    public string? AlarmAfter { get; init; }

    /// <summary>Seconds somebody must be onto the player before the alarm goes off early, in all; 0 for never. Caught on the way in, the fight comes sooner.</summary>
    public float AlarmWhenSpottedFor { get; init; }

    /// <summary>How many of the nearest men still up go to where the alarm was raised. The rest keep their posts, on edge.</summary>
    public int AlarmSends { get; init; }

    /// <summary>Every line of it, for the clips.</summary>
    public IEnumerable<string> Lines => Steps.Select(step => step.Line).Concat(Wrong).Append(Finished).Where(line => line.Length > 0);
}

/// <summary>One step of a <see cref="HackDef"/>.</summary>
/// <param name="Line">What is said.</param>
/// <param name="Switch">The id of the right button.</param>
public sealed record HackStep(string Line, string Switch)
{
    /// <summary>How many times somebody taps on the microphone before the line is said (<see cref="HackDef.TapSeconds"/> apart).</summary>
    public int Taps { get; init; }
}
