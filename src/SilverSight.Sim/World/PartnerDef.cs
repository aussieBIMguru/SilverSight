namespace SilverSight.Sim.World;

/// <summary>
/// Somebody who fights beside the player (HAVEN, R57; Gavin, 30 Dec 2026: "Sparrow goes to each one at a time and says cover me"). They
/// keep a few paces behind on the way the player has walked, shoot straight, are never in the way and never waited for, and have
/// jobs to do at panels (<see cref="Jobs"/>) while the player keeps men off them. The figure's role is
/// <see cref="FigureRole.Ally"/>. Every number is a first guess.
/// </summary>
/// <param name="Who">The figure's id.</param>
/// <param name="After">The id of the objective from which they are at the player's side.</param>
public sealed record PartnerDef(string Who, string After)
{
    /// <summary>What the player's view calls them, in capitals, over how far they have got with a job; empty and it is not shown.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The id of the gun they carry.</summary>
    public string Gun { get; init; } = "kolt_varga_74";

    /// <summary>How far they see and shoot, in metres, seconds between shots, the chance a shot is aimed true, and how wide the rest go, as a share of the distance.</summary>
    public float RangeMetres { get; init; } = 26f;

    /// <inheritdoc cref="RangeMetres"/>
    public float ShotSeconds { get; init; } = 0.55f;

    /// <inheritdoc cref="RangeMetres"/>
    public float HitChance { get; init; } = 0.8f;

    /// <inheritdoc cref="RangeMetres"/>
    public float MissSpread { get; init; } = 0.05f;

    /// <summary>Seconds between a guard's shots at them, and the chance each is aimed true.</summary>
    public float GuardShotSeconds { get; init; } = 1.3f;

    /// <inheritdoc cref="GuardShotSeconds"/>
    public float GuardHitChance { get; init; } = 0.3f;

    /// <summary>The clearance from which they can be hurt; null for never. The player's own rounds never hurt them.</summary>
    public string? HurtFrom { get; init; }

    /// <summary>What they can take, where they can be hurt.</summary>
    public float Health { get; init; } = 420f;

    /// <summary>Whether they get their breath back as each of their jobs is done, so that a bad time at one is not carried into the next.</summary>
    public bool Mends { get; init; }

    /// <summary>What the mission says it failed for when they are lost, in capitals.</summary>
    public string LostWhy { get; init; } = string.Empty;

    /// <summary>How far behind the player they keep along the way the player came, and how far behind they may fall before they are brought up unseen, in metres.</summary>
    public float FollowMetres { get; init; } = 3.5f;

    /// <inheritdoc cref="FollowMetres"/>
    public float CatchUpMetres { get; init; } = 18f;

    /// <summary>What they do at panels, in order.</summary>
    public PartnerJobDef[] Jobs { get; init; } = [];

    /// <summary>Somebody they finish off themselves if the player takes too long about it; null for nobody.</summary>
    public PartnerEndDef? End { get; init; }
}

/// <summary>Something a <see cref="PartnerDef"/> does at a panel while the player covers them. What it earns is never lost, only held up.</summary>
/// <param name="Objective">The id of the objective, of the kind <see cref="ObjectiveKind.Hold"/>, that is done when it is.</param>
/// <param name="Pad">The id of the pad they stand on, facing the panel.</param>
public sealed record PartnerJobDef(string Objective, string Pad)
{
    /// <summary>The id of an objective that must be done before it is begun; null for the first.</summary>
    public string? After { get; init; }

    /// <summary>The ids of the drone guns that must be broken before they go near it.</summary>
    public string[] DroneGuns { get; init; } = [];

    /// <summary>Seconds of work at each clearance, easiest first.</summary>
    public float[] Seconds { get; init; } = [18f];

    /// <summary>What they say as they set to work, once; and what they say, in turn, when they are stopped.</summary>
    public string Call { get; init; } = string.Empty;

    /// <inheritdoc cref="Call"/>
    public string[] Stopped { get; init; } = [];

    /// <summary>The men who come while they work.</summary>
    public PartnerWaveDef[] Waves { get; init; } = [];
}

/// <summary>Men who come during a <see cref="PartnerJobDef"/>.</summary>
/// <param name="Share">How far through the work it is when they come, 0 to 1.</param>
/// <param name="Wave">Their wave number (<see cref="GuardDef.Wave"/>).</param>
public sealed record PartnerWaveDef(float Share, int Wave)
{
    /// <summary>The ropes they come down; empty for men who come in on their feet from where the level put them.</summary>
    public DropLine[] Ropes { get; init; } = [];

    /// <summary>True for men a helicopter brings (<see cref="DropDef.Helicopter"/>): nobody is sent for, but those who come are after the partner as the rest are.</summary>
    public bool Flown { get; init; }
}

/// <summary>Somebody a <see cref="PartnerDef"/> shoots if the player will not.</summary>
/// <param name="Who">The figure's id.</param>
/// <param name="After">The id of the objective from which the seconds are counted.</param>
public sealed record PartnerEndDef(string Who, string After)
{
    /// <summary>Seconds the player has.</summary>
    public float Seconds { get; init; } = 20f;

    /// <summary>The id of the pad they do it from.</summary>
    public string Pad { get; init; } = string.Empty;

    /// <summary>What they say when it is done.</summary>
    public string Line { get; init; } = string.Empty;

    /// <summary>What they say if the player does it instead, while whoever it is (a <see cref="FugitiveDef"/>) is in the middle of talking.</summary>
    public string CutShort { get; init; } = string.Empty;
}
