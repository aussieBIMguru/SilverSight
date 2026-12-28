namespace SilverSight.Sim.World;

/// <summary>
/// Men on ropes who crash in through the windows of a room, one a window, when the player reaches it (R40;
/// ACT2 §3). They are the guards whose <see cref="GuardDef.Wave"/> is <see cref="Wave"/>, hidden until
/// then. It is a party the other way about: a party waits until nobody is looking, and this waits until
/// the player is. If the windows stay behind the player too long it is called off, and the men wait for
/// the next breach that names their wave.
/// </summary>
/// <param name="Wave">The wave number: <see cref="SiegeDef.FirstWave"/> and up.</param>
/// <param name="Ways">The windows they come through, in the order they go. A man for whom there is none stays out.</param>
public sealed record BreachDef(int Wave, BreachWay[] Ways)
{
    /// <summary>A rectangle in plan, as west, north, east, south: it is sprung when the player first stands in it. Empty for none.</summary>
    public float[] Box { get; init; } = [];

    /// <summary>The lowest and highest the player's feet may be for <see cref="Box"/> to count, in metres. Empty for any height.</summary>
    public float[] Heights { get; init; } = [];

    /// <summary>The id of an objective: it is sprung once that is done. Null for none.</summary>
    public string? After { get; init; }

    /// <summary>True for men who come only if the alarm has rung, at any time (MANSION): a quiet player never meets them.</summary>
    public bool OnceAlarmed { get; init; }

    /// <summary>Seconds of boots on the brick and rope on the glass before the first of them swings; 0 for the clearance's own.</summary>
    public float WarnSeconds { get; init; }

    /// <summary>
    /// True for one that is never called off (SIEGE): it waits for as long as it takes for the player to
    /// have the windows in view from the box, and for nobody the player is there to save to be in the room.
    /// False gives up after <see cref="GameSim.BreachWaitSeconds"/>.
    /// </summary>
    public bool Patient { get; init; }

    /// <summary>The height of the edge of the roof their ropes are fixed to, in the level's own heights: a rope stops there. The
    /// top of a solid parapet, but the roof itself where there is only a railing. Null where the roof can't be seen, and they go up out of sight.</summary>
    public float? RopesFrom { get; init; }

    /// <summary>Ids of more pads to land on, for when somebody is standing on a man's own.</summary>
    public string[] Spare { get; init; } = [];
}

/// <summary>One window to come in by.</summary>
/// <param name="Pane">The id of its pane of glass (<see cref="LevelBuilder.BreachWindow"/> makes one).</param>
/// <param name="Landing">The id of the pad he ends up on, a somersault in from the glass.</param>
public sealed record BreachWay(string Pane, string Landing);
