namespace SilverSight.Sim.Core;

/// <summary>
/// One of the three difficulty settings (CAMPAIGN.md): how quick, accurate and tough the guards are, how
/// hard their bullets hit, and what you start with. All first guesses until the fighting bot and Gavin's
/// play-tests have had their say (R6).
/// </summary>
public sealed record Difficulty
{
    /// <summary>The name shown and used on the command line.</summary>
    public required string Name { get; init; }

    /// <summary>Seconds between a guard spotting you and his first shot.</summary>
    public required float ReactionSeconds { get; init; }

    /// <summary>What every guard's chance to hit is multiplied by.</summary>
    public required float Accuracy { get; init; }

    /// <summary>What every bullet's damage to you is multiplied by.</summary>
    public required float DamageToYou { get; init; }

    /// <summary>
    /// What an explosion's damage to you is multiplied by, whoever's it is: grenade, charge or fuel drum.
    /// Set so that a grenade (200) going off at your feet, about a metre from your chest, costs half your
    /// health on Agent, three quarters on Secret Agent, and all of it on Covert Agent (Gavin, play-test of
    /// R9). Guards take the whole of it on every setting.
    /// </summary>
    public required float BlastToYou { get; init; }

    /// <summary>What a guard's health is multiplied by.</summary>
    public required float GuardHealth { get; init; }

    /// <summary>
    /// The chance that a bullet in the head of a guard who knows he is under attack only staggers him, once
    /// (Gavin, 27 Dec 2026): never on Agent, half the time on Secret Agent, always on Covert Agent. A man who
    /// hasn't noticed dies of it on any setting, and a big gun always kills.
    /// </summary>
    public required float HeadStaggerChance { get; init; }

    /// <summary>What the time a guard takes to notice you is multiplied by: over 1 is duller senses.</summary>
    public required float NoticeTime { get; init; }

    /// <summary>What his sight range and the reach of his hearing are multiplied by.</summary>
    public required float SenseRange { get; init; }

    /// <summary>Guards in each alarm wave, and the seconds between the two waves.</summary>
    public required int WaveSize { get; init; }

    /// <inheritdoc cref="WaveSize"/>
    public required float WaveGapSeconds { get; init; }

    /// <summary>Armour you start a test bay with: one vest, or none.</summary>
    public required float StartArmour { get; init; }

    /// <summary>Whether a level's body armour is there to be found. Not on the hardest setting (Gavin, 23 Dec 2026).</summary>
    public bool ArmourToFind { get; init; } = true;

    /// <summary>Whether soldiers ever throw a grenade to move you out of cover (R9). Not on the easiest setting.</summary>
    public bool GuardsThrowGrenades { get; init; } = true;

    /// <summary>Seconds of warning before men on ropes come in through a window (R40): half as long again on the easiest setting.</summary>
    public float BreachWarnSeconds { get; init; } = 0.8f;

    /// <summary>For anyone: most players finish on the first or second try.</summary>
    public static Difficulty Agent { get; } = new()
    {
        Name = "agent",
        GuardsThrowGrenades = false,
        ReactionSeconds = 1.2f,
        Accuracy = 0.6f,
        DamageToYou = 0.6f,
        BlastToYou = 0.3f,
        GuardHealth = 0.8f,
        HeadStaggerChance = 0f,
        NoticeTime = 1.7f,
        SenseRange = 0.8f,
        WaveSize = 2,
        WaveGapSeconds = 20f,
        BreachWarnSeconds = 1.2f,
        StartArmour = 100f,
    };

    /// <summary>A real challenge, but manageable. Every number in the round files is for this one.</summary>
    public static Difficulty SecretAgent { get; } = new()
    {
        Name = "secret",
        ReactionSeconds = 0.7f,
        Accuracy = 1f,
        DamageToYou = 1f,
        BlastToYou = 0.45f,
        GuardHealth = 1f,
        HeadStaggerChance = 0.5f,
        NoticeTime = 1f,
        SenseRange = 1f,
        WaveSize = 3,
        WaveGapSeconds = 15f,
        StartArmour = 100f,
    };

    /// <summary>The best players only.</summary>
    public static Difficulty CovertAgent { get; } = new()
    {
        Name = "covert",
        ArmourToFind = false,
        ReactionSeconds = 0.35f,
        Accuracy = 1.2f,
        DamageToYou = 1.3f,
        BlastToYou = 0.7f,
        GuardHealth = 1.25f,
        HeadStaggerChance = 1f,
        NoticeTime = 0.5f,
        SenseRange = 1.2f,
        WaveSize = 3,
        WaveGapSeconds = 10f,
        StartArmour = 0f,
    };

    /// <summary>All three, easiest first.</summary>
    public static IReadOnlyList<Difficulty> All { get; } = [Agent, SecretAgent, CovertAgent];

    /// <summary>The setting with a name, or the middle one if there is none.</summary>
    public static Difficulty Find(string? name) =>
        All.FirstOrDefault(difficulty => string.Equals(difficulty.Name, name, StringComparison.OrdinalIgnoreCase)) ?? SecretAgent;
}
