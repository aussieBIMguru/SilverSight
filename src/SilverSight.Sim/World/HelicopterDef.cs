using System.Numerics;

namespace SilverSight.Sim.World;

/// <summary>
/// A helicopter that brings men (QUARRY, R48; Gavin: "helicopter drops later on e.g. in quarry"). Every prop
/// whose id starts with <see cref="Props"/> is part of it, put by the level where it hovers. It isn't there
/// until it is called; then it flies in from <see cref="From"/>, hangs in the air while the men of its drop
/// (<see cref="DropDef.Helicopter"/>) go down their ropes, and flies off by <see cref="Away"/>. Rounds do
/// nothing to it. A rocket brings it down, at <see cref="CrashAt"/>. Every number is a first guess until played.
/// </summary>
/// <param name="Id">Its name, for drops and objectives.</param>
/// <param name="Props">The start of the ids of the props it is made of.</param>
/// <param name="Body">The id of the prop that a rocket has to strike.</param>
public sealed record HelicopterDef(string Id, string Props, string Body)
{
    /// <summary>The texture its body is painted in.</summary>
    public string Skin { get; init; } = "heli_skin";

    /// <summary>The id of the objective that calls it when done.</summary>
    public required string After { get; init; }

    /// <summary>Seconds after <see cref="After"/> is done.</summary>
    public float AfterSeconds { get; init; }

    /// <summary>True for one that comes for the alarm too, if that goes off before <see cref="After"/> is done.</summary>
    public bool OnAlarm { get; init; }

    /// <summary>The id of another that must have left or fallen first; null for none.</summary>
    public string? Follows { get; init; }

    /// <summary>Rectangles in plan, each as west, north, east, south: the player must have entered one of them as well. Empty for none.</summary>
    public float[][] Boxes { get; init; } = [];

    /// <summary>How far from its hover it starts, in metres: out of sight.</summary>
    public Vector3 From { get; init; }

    /// <summary>How far from its hover it goes when it leaves.</summary>
    public Vector3 Away { get; init; }

    /// <summary>Seconds it takes to come in, and to leave.</summary>
    public float FlySeconds { get; init; } = 6f;

    /// <summary>The least time it hangs there, in seconds. It never leaves with a man still on a rope.</summary>
    public float HoverSeconds { get; init; } = 9f;

    /// <summary>Which way its nose points as it hangs there, in degrees: 0 north, −90 east. Its door is on its left.</summary>
    public float HoverYaw { get; init; }

    /// <summary>
    /// How many men there are for the gun in its door: with any, it stays once its men are down and fights, until it is brought
    /// down or nobody is left to fire. 0 for one that only brings men and goes.
    /// </summary>
    public int Gunners { get; init; }

    /// <summary>What a round from its door gun does, against the usual: less for a level with one after another of them.</summary>
    public float GunScale { get; init; } = 1f;

    /// <summary>The middle of the open ground it fights over, in the level: it hangs between there and the player.</summary>
    public Vector3 Round { get; init; }

    /// <summary>Something tall it keeps away from as it fights, such as a mast: X and Z where it stands, Y how many metres to keep. Null for nothing.</summary>
    public Vector3? Clear { get; init; }

    /// <summary>Where its body comes down if it is hit, in the level: ground nobody has to cross.</summary>
    public Vector3 CrashAt { get; init; }

    /// <summary>
    /// How near to where it comes down a pane of glass is shattered by it, in metres, whatever its blast reaches: a long window over the place is out of
    /// the blast's reach, and a blast big enough for it would kill whoever stood on the ground. 0 for the blast's alone.
    /// </summary>
    public float ShattersMetres { get; init; }

    /// <summary>Seconds it takes to fall.</summary>
    public float FallSeconds { get; init; } = 2.2f;

    /// <summary>The start of the ids of the props that are its wreck: not there until it has fallen. Empty for none.</summary>
    public string Wreck { get; init; } = string.Empty;

    /// <summary>With <see cref="After"/>, for an objective about several devices: it is called once this many are dealt with (SURFACE's outposts, in any order). 0 waits for the objective to be done.</summary>
    public int AfterCount { get; init; }

    /// <summary>The easiest clearance it stays to fight at, by id (SURFACE: one on Agent, all three on Covert). Below that it only brings its men, whatever <see cref="Gunners"/> says.</summary>
    public string FightsFrom { get; init; } = "agent";

    /// <summary>What the two fuel tanks under its wings take between them before one goes up and brings it down; 0 for one with none. Only one that fights has them.</summary>
    public float TankHealth { get; init; }

    /// <summary>
    /// Seconds into its flying off at which the player's partner (<see cref="PartnerDef"/>) hits a fuel tank of one that did not stay to fight, and
    /// brings it down (FACTORY on Agent, R67); null for never. Nobody has to do anything about it.
    /// </summary>
    public float? PartnerHits { get; init; }

    /// <summary>How big a mark its pilot makes, in metres; 0 for the usual.</summary>
    public float PilotMark { get; init; }

    /// <summary>Ice it may come down through, instead of at <see cref="CrashAt"/>: the nearest that isn't on top of the player and hasn't been broken. Empty for none.</summary>
    public IceSiteDef[] Ice { get; init; } = [];

    /// <summary>What the screen says as it comes in; empty for nothing.</summary>
    public string Message { get; init; } = string.Empty;

    /// <summary>Whether a prop is part of it, or of its wreck.</summary>
    public bool Has(string propId) =>
        propId.StartsWith(Props, StringComparison.Ordinal) || (Wreck.Length > 0 && propId.StartsWith(Wreck, StringComparison.Ordinal));

    /// <summary>Whether any of a level's helicopters has a prop: such a prop is drawn each frame, not built into its room.</summary>
    public static bool Any(LevelDef level, string propId)
    {
        foreach (HelicopterDef helicopter in level.Helicopters)
        {
            if (helicopter.Has(propId))
            {
                return true;
            }
        }

        return false;
    }
}
