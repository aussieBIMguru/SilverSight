using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The count on the walls (R36). Gavin, 25 Dec 2026: "the countdown timers seemed generally wrong and out
// of alignment with the actual timer": until now each was a picture that read 03:59. Each is a board
// that shows the launch's clock while it runs, what it was stopped at once it is stopped, and then the
// base's own destruction on the way out: the same number as the top of the screen, to the second.
public static partial class Countdown
{
    /// <summary>How high the middle of a gantry's board is above its deck.</summary>
    private const float BoardY = 2.35f;

    /// <summary>How far a board stands off the wall it is on.</summary>
    private const float BoardProud = 0.08f;

    private static ClockBoardDef Board(string id, string room, float x, float y, float z, float faceX, float faceZ, float width = 3f) =>
        new(id, room, new Vector3(x, y, z), new Vector2(faceX, faceZ)) { Clocks = [LaunchClock, LairClock], Width = width, Height = width / 2f };

    /// <summary>
    /// Every board in the silo: two in the control room either side of the lift, one on each gantry on
    /// the wall you face as you come onto it, two in the pit (one over the trench's door), and four on
    /// the way out.
    /// </summary>
    public static IReadOnlyList<ClockBoardDef> Boards => _boards ??= MakeBoards();

    // Made when first asked for, and not as the class is: the rooms' names are in another file of it.
    private static IReadOnlyList<ClockBoardDef>? _boards;

    private static IReadOnlyList<ClockBoardDef> MakeBoards() =>
    [
        Board("control.clock.e", Control, 5f, ControlY + BoardY, -17f + BoardProud, 0f, 1f),
        Board("control.clock.w", Control, -5f, ControlY + BoardY, -17f + BoardProud, 0f, 1f),
        Board("g3.clock", Side(3, "s"), -6.5f, GantryThreeY + BoardY, Ring - BoardProud, 0f, -1f),
        Board("g2.clock", Side(2, "n"), -6.5f, GantryTwoY + BoardY, -Ring + BoardProud, 0f, 1f),
        Board("g1.clock", Side(1, "e"), Ring - BoardProud, GantryOneY + BoardY, 2.7f, -1f, 0f),
        Board("pit.clock", Apron, -7.1f, PitY + 4.35f, -19.5f + BoardProud, 0f, 1f),
        Board("pit.clock.e", PitSide("e"), Ring - BoardProud, PitY + 4.6f, 0f, -1f, 0f),
        Board("trench.clock.1", Trench[0], 16.2f, PitY + 2.5f, TrenchHalf - BoardProud, 0f, -1f, 2.2f),
        Board("trench.clock.2", Trench[1], DuctDoorOut - 0.4f, PitY + 2.5f, TrenchHalf - BoardProud, 0f, -1f, 2.2f),
        Board("trench.clock.3", Trench[2], 70f, TrenchFloorAt(70f) + 2.5f, -TrenchHalf + BoardProud, 0f, 1f, 2.2f),
        Board("trench.clock.4", Trench[3], 88.5f, SeaSideY + 2.7f, -TrenchHalf + BoardProud, 0f, 1f, 2.2f),
    ];
}
