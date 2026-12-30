namespace SilverSight.Sim.World;

/// <summary>
/// Something in the level that changes when an objective is done (FREIGHTER: a boat that hangs in its
/// davits until it is lowered, and is then on the water; a mast that stands until it is brought down).
/// The things are props, by id. Those in <see cref="Shows"/> are not there until the objective is done;
/// those in <see cref="Hides"/> are there until then and gone after. A prop that is gone is not drawn,
/// stops nobody and stops no bullet.
/// </summary>
/// <remarks>
/// Each prop named should be one the level draws by itself and not as part of its room: one made with
/// <see cref="LevelBuilder.Barrier"/>, which is also what stands in the way until a blast takes it.
/// </remarks>
/// <param name="After">The id of the objective that brings the change.</param>
public sealed record SceneChangeDef(string After)
{
    /// <summary>Ids of the props that are there from the start and gone once the objective is done.</summary>
    public string[] Hides { get; init; } = [];

    /// <summary>Ids of the props that are not there until the objective is done.</summary>
    public string[] Shows { get; init; } = [];

    /// <summary>
    /// The id of a prop whose going brings the change as well, or null: for something that can be done
    /// on a clearance that has no objective for it (FREIGHTER's mast, which anyone may blow down).
    /// </summary>
    public string? WhenGone { get; init; }

    /// <summary>The id of a device whose being worked brings the change as well, or null: for the same reason (SIEGE's surveillance, which anyone may restart).</summary>
    public string? WhenWorked { get; init; }

    /// <summary>The id of a clock whose running out brings the change as well, after the same <see cref="AfterSeconds"/>, or null: missiles that go whether anybody saw to them or not (HAVEN).</summary>
    public string? WhenClockOut { get; init; }

    /// <summary>Ids of items that are lost with it if they have not been taken: a logbook on the seat of a van.</summary>
    public string[] Loses { get; init; } = [];

    /// <summary>Ids of devices that are no more use after it: the place for a charge on a van that has gone.</summary>
    public string[] Ruins { get; init; } = [];

    /// <summary>What the screen says if anything was lost so; empty says nothing.</summary>
    public string LosesMessage { get; init; } = string.Empty;

    /// <summary>What the screen says as it happens; empty says nothing.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>
    /// Ids of props that travel as the change comes (R34; FREIGHTER's boat going down its falls, its
    /// gangway coming down): each goes from its own place by <see cref="Travel"/> over
    /// <see cref="TravelSeconds"/>, and stays there. What is in <see cref="Hides"/> goes, and what is in
    /// <see cref="Shows"/> comes, when the travel is over and not before; the message is said then too.
    /// They should be props made with <see cref="LevelBuilder.Staged"/>: only looked at, stopping nobody.
    /// </summary>
    public string[] Moves { get; init; } = [];

    /// <inheritdoc cref="Moves"/>
    public System.Numerics.Vector3 Travel { get; init; }

    /// <inheritdoc cref="Moves"/>
    public float TravelSeconds { get; init; }

    /// <summary>Seconds after the objective is done before it begins (FORTRESS: shields that go up when somebody says so). What <see cref="WhenGone"/> and <see cref="WhenWorked"/> bring about never waits.</summary>
    public float AfterSeconds { get; init; }

    /// <summary>How many of the objective's devices are enough, or 0 for the whole of it done (SURFACE: every silo opens at the second relay of three, whichever that is).</summary>
    public int AfterCount { get; init; }

    /// <summary>How hard the whole place shudders as it begins, 0 to 1: felt and heard everywhere. 0 for not at all.</summary>
    public float Rumble { get; init; }

    /// <summary>True for what goes faster and faster and never slows: a missile leaving its shaft (HAVEN).</summary>
    public bool Quickens { get; init; }

    /// <summary>How far along its travel something is, 0 to 1, a time after it set out: eased at both ends, as a winch starts and stops, unless it <see cref="Quickens"/>.</summary>
    public float TravelShare(float seconds)
    {
        float share = TravelSeconds <= 0f ? 1f : Math.Clamp(seconds / TravelSeconds, 0f, 1f);
        return Quickens ? share * share : share * share * (3f - 2f * share);
    }
}
