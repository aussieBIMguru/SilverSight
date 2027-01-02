using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>What a partner can be asked for (ACT3.md; D-652). The first five take something away and nobody knows; the rest add something and everybody does.</summary>
public enum Favour
{
    /// <summary>A camera goes blind.</summary>
    Camera,
    /// <summary>A room goes dark, and comes back.</summary>
    Lights,
    /// <summary>A door is locked against everybody for a while.</summary>
    Lock,
    /// <summary>A telephone rings, and the nearest free guard goes to it.</summary>
    Telephone,
    /// <summary>One shot at the man looked at.</summary>
    Shot,
    /// <summary>Three shots: at the man looked at, and the two nearest him in sight.</summary>
    ThreeShots,
    /// <summary>A drone gun is on our side for a while.</summary>
    DroneGun,
    /// <summary>Smoke through a window, into the room looked at.</summary>
    Smoke,
    /// <summary>A fight at the front: whoever is free goes to it.</summary>
    Fight,
    /// <summary>Their radios are jammed: a shout or a shot brings nobody from another room (R66).</summary>
    Comms,
    /// <summary>A ringing alarm stops, and none can be raised for a while (R66).</summary>
    Alarm,
    /// <summary>A bang where the player looks: whoever is near turns to it for a few seconds, and doesn't leave his post (R66).</summary>
    Distraction,
    /// <summary>Every conveyor and machine in the place stops for a while (R67).</summary>
    Line,
    /// <summary>The alarms are dead for a while and nobody knows it: whoever presses one finds out, tries again and gives it up (R67).</summary>
    DeadAlarms,
    /// <summary>The switchboard in the room blows, and puts down whoever stands beside it (R70).</summary>
    Switchboard,
}

/// <summary>
/// The favours a mission's partner will do (R63). The player looks at something and presses one key: what fits it best is
/// done. Held, the key shows what there is to choose from.
/// </summary>
/// <param name="Kinds">What can be asked for, in the order the list shows them.</param>
public sealed record FavoursDef(params Favour[] Kinds)
{
    /// <summary>How many there are by clearance, from the easiest. First guesses.</summary>
    public int[] Counts { get; init; } = [4, 3, 2];

    /// <summary>Seconds between one and the next. A first guess.</summary>
    public float WaitSeconds { get; init; } = 12f;

    /// <summary>Seconds from the call to its being done: the partner's tune plays in them. A first guess.</summary>
    public float LandsSeconds { get; init; } = 1.2f;

    /// <summary>The objective that ends them once it is done, such as meeting the partner; null for never.</summary>
    public string? Until { get; init; }

    /// <summary>Who does them all, "eagle" or "sparrow", for the tune they come in on; null for each by its kind.</summary>
    public string? From { get; init; }

    /// <summary>Where the telephones are that can be rung.</summary>
    public Vector3[] Telephones { get; init; } = [];

    /// <summary>The switchboards that can be blown: one to a room at most, so that there is never a doubt which is meant.</summary>
    public SwitchboardDef[] Switchboards { get; init; } = [];

    /// <summary>Where a fight would be started, or null for nowhere.</summary>
    public Vector3? Front { get; init; }

    /// <summary>Ids of figures, lamps and devices a favour leaves alone: whoever or whatever an objective is about, so that the partner never finishes one.</summary>
    public string[] Never { get; init; } = [];
}
