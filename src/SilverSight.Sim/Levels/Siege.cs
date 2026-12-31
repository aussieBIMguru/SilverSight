using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// SIEGE (Act Two, mission 1; R41): the Registry, held by the Meridian's shadow operatives, at night in a
/// storm. It is ARCHIVE's house some years on. You are put down on the roof, and there is one way through:
/// down every floor to the stacks, up the book lift, and out of the front door.
/// </summary>
/// <remarks>
/// The house is ARCHIVE's finished level, cut (<see cref="LevelCuts"/>) and added to, so the two are always
/// the same building and ARCHIVE is never touched: X runs east, Z south, the street is north. What was cut
/// and built is in <c>Siege.Shell.cs</c>, the damage in <c>Siege.Dressing.cs</c>, who is there in
/// <c>Siege.People.cs</c> and what there is to do in <c>Siege.Mission.cs</c>. Every number is a first
/// guess: nobody has played it.
/// </remarks>
public static partial class Siege
{
    /// <summary>The bay name that asks for this level, and its id.</summary>
    public const string Bay = "siege";

    /// <summary>The pad the mission starts at: the roof's north-west corner, where the helicopter puts you down.</summary>
    public const string StartPad = "bay.siege";

    /// <summary>Rooms SIEGE has and ARCHIVE has not: the roof in its four pieces, the stair's head on it, and the two halves of each blocked corridor.</summary>
    public const string RoofNorth = "roof.n", RoofSouth = "roof.s", RoofWest = "roof.w", RoofEast = "roof.e", StairHead = "roof.head",
        SecondWest = Archive.SecondCorridor + ".w", SecondEast = Archive.SecondCorridor + ".e",
        FirstWest = Archive.FirstCorridor + ".w", FirstEast = Archive.FirstCorridor + ".e";

    /// <summary>The bottom of the book lift's shaft and the cell the post room opens off.</summary>
    public const string LiftFoot = "lift.0", LiftTop = "lift.2";

    /// <summary>The rooms of the roof: where someone freed is safe.</summary>
    public static readonly string[] RoofRooms = [RoofNorth, RoofSouth, RoofWest, RoofEast];

    /// <summary>Where the book lift's hatch is in the stacks, in plan: shut until the brake is let off in the cage.</summary>
    public static readonly Vector2 LiftHatch = new(30.15f, 2f);

    /// <summary>Builds the level. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelDef house = Archive.Build();
        LevelBuilder b = new(Bay, Shell(house));
        BuildRoof(b, house);
        BuildBlocks(b);
        BuildLift(b);
        BuildWindows(b);
        BuildDressing(b);
        BuildLight(b, house);
        BuildDevices(b);
        BuildPeople(b);
        b.Mission = Mission();

        problems = b.Problems;
        return b.Build().Armed(soldiers: Weapons.Arsenal.Krieg.Id) with { Sky = house.Sky, NoFallDamage = house.NoFallDamage, Storm = Storm };
    }

    /// <summary>Builds the level.</summary>
    public static LevelDef Build() => Build(out _);
}
