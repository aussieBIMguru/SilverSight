using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Escape;

namespace SilverSight.Sim.Levels;

// What is seen from Sparrow's own eyes with the controls gone: the table, and the door shut on it; down the rope head first, where the one
// thing to do is push a box; up again to the board; and the window at the end. Every time and place is a first guess, judged from stills.
public static partial class Rescue
{
    /// <summary>The scenes, in the order they are come to.</summary>
    public const string TableScene = "table", DropScene = "drop", BoardScene = "board", QuartersScene = "quarters.window";

    /// <summary>When the council's door is opened, when it is shut again, and when the last words of the scene are said, in seconds.</summary>
    internal const float DoorOpensAt = 35.9f, DoorShutsAt = 43f, UnderBreathAt = 45.4f;

    /// <summary>
    /// ESCAPE's clock from the box on, in seconds from the push: the box is over, Eaglet's hand goes to it, and the earpiece is in, as soon as anybody
    /// playing that mission can have it there. From then on both missions run by ESCAPE's own times.
    /// </summary>
    internal const float EarpieceIn = 2.5f, DoorsGo = EarpieceIn + DoorsSeconds;

    /// <summary>Seconds from the push to the start of the scene at the board: the box has to be over, and nobody to have seen it.</summary>
    private const float Across = 1.4f;

    /// <summary>Sparrow's eye: at the table, standing, and at the slot under the door.</summary>
    private const float SatEye = 1.2f, StoodEye = 1.65f, SlotEye = 0.16f;

    /// <summary>How far down the view is on the rope between one opening and the next, in degrees: at the cell, and not at a hand's breadth of wall.</summary>
    private const float LooksDown = -48f;

    private static readonly Vector2 HangsAt = new(CellDoor.X, 15.05f);

    private static ViewKey Table(float at, float yaw, float pitch = -4f) => new(at, new Vector3(-20.35f, CouncilY + SatEye, 30f), yaw, pitch);

    private static ViewKey Stood(float at, float x, float z, float floor, float yaw, float pitch = 0f) => new(at, new Vector3(x, floor + StoodEye, z), yaw, pitch);

    private static ViewKey Hung(float at, float y, float pitch = 0f) => new(at, new Vector3(HangsAt.X, y, HangsAt.Y), FaceNorth, pitch, 180f);

    internal static SceneDef[] Scenes =>
    [
        // From one speaker to the next, and then up, round the end of the table, and out.
        new SceneDef(TableScene,
        [
            Table(0f, FaceWest), Table(7.4f, FaceWest, -2f), Table(8.6f, 54f), Table(10.4f, 54f), Table(11.6f, FaceWest), Table(17.4f, 88f), Table(18.9f, 54f), Table(23.6f, 54f), Table(24.9f, FaceWest), Table(32.8f, FaceWest),
            Stood(34.4f, -19.6f, 29.6f, CouncilY, 60f), Stood(36.4f, -19.9f, 27.6f, CouncilY, 6f), Stood(39.4f, ChamberDoor.X, 22.7f, CouncilY, 0f),
            Stood(40.8f, ChamberDoor.X, 22.5f, CouncilY, FaceSouth), Stood(45f, ChamberDoor.X, 22.4f, CouncilY, FaceSouth, -3f), Stood(46.4f, ChamberDoor.X, 22.4f, CouncilY, 140f, -8f), Stood(49.4f, ChamberDoor.X, 22.4f, CouncilY, FaceWest),
        ])
        {
            Doors = [new SceneDoor(DoorOpensAt, ChamberDoor, CouncilY, Opens: true), new SceneDoor(DoorShutsAt, ChamberDoor, CouncilY, Opens: false)],
            LeavesAt = new Vector3(ChamberDoor.X, CouncilY, 22.4f), LeavesYaw = FaceWest, SkipsTo = UnderBreathAt - 0.2f,
            LeavesSaying = "THE BUNDLE IS IN THE STABLES, ACROSS THE COURT",
        },

        // Over the rail and down head first, past the window in the cell's door, to the slot under it.
        new SceneDef(DropScene,
        [
            Stood(1.4f, HangsAt.X, 16.6f, GantryY, FaceNorth, -40f), new(2.8f, new Vector3(HangsAt.X, GantryY + 1.2f, 15.5f), FaceNorth, -70f), new(4.4f, new Vector3(HangsAt.X, GantryY - 0.6f, HangsAt.Y), FaceNorth, LooksDown, 180f),
            Hung(6.2f, HeadAtWindow), Hung(8.4f, HeadAtWindow), Hung(9.8f, SlotEye), Hung(10.2f, SlotEye),
        ])
        {
            Rooms = [GantryWest],
            Push = new PushDef(Slid, new Vector2(HangsAt.X, 14.3f), new Vector2(HangsAt.X, 9.9f), [.. Jailers]) { Seconds = Across },
        },

        // Up, and along to the board while the words are said; and what comes of it, looked down on.
        new SceneDef(BoardScene,
        [
            Hung(1f, SlotEye), Hung(2f, HeadAtWindow, LooksDown), Hung(3.2f, GantryY + 0.4f, LooksDown), Stood(4.6f, HangsAt.X, 16.7f, GantryY, FaceNorth, -20f), Stood(5.6f, HangsAt.X + 0.6f, 16.7f, GantryY, FaceEast), Stood(9f, BoardAt.X - 0.8f, 15.8f, GantryY, FaceEast, -6f),
            Stood(10.4f, BoardAt.X, 15.2f, GantryY, FaceNorth, -44f), Stood(14f, BoardAt.X, 15.2f, GantryY, 40f, -26f), Stood(17f, BoardAt.X, 15.2f, GantryY, 40f, -26f), Stood(18.6f, BoardAt.X, 15.2f, GantryY, FaceNorth, -50f),
            Stood(DoorsGo - Across, BoardAt.X, 15.2f, GantryY, FaceNorth, -46f), Stood(DoorsGo - Across + 1.4f, BoardAt.X, 15.1f, GantryY, 24f, -34f), Stood(DoorsGo - Across + 3.6f, BoardAt.X, 15.2f, GantryY, -10f, -30f),
        ])
        {
            After = Slid, DoneAtEnd = "cells", LeavesAt = new Vector3(BoardAt.X, GantryY, 15.4f), LeavesYaw = FaceEast,
        },

        // Your own room, the door shut, and somebody going away below it.
        new SceneDef(QuartersScene,
        [
            Stood(1.2f, -15.4f, 63.4f, UpperY, FaceWest), Stood(3.6f, -25.2f, 63f, UpperY, 110f, -12f), AtWindow(4.8f, -30f, 87f), AtWindow(7.4f, -42f, 88f), AtWindow(10.6f, -58f, 87f), AtWindow(14.4f, -77f, 85f), AtWindow(16.8f, -89f, 85.5f),
        ])
        {
            Rooms = [Quarters], DoneAtStart = "witnesses", DoneAtEnd = "quarters", LeavesAt = new Vector3(-24.6f, UpperY, 63f), LeavesYaw = FaceWest,
            Doors = [new SceneDoor(1f, QuartersDoor, UpperY, Opens: false)],

            // Slower than ESCAPE rides it: its lamp is to be in sight for as long as anybody is talking.
            Sled = new SceneSled(OwnSled, WayOut[1..], 2.6f, OnSled) { Speed = 5f },
        },
    ];

    /// <summary>From the window, looking at a place on the snow below.</summary>
    private static ViewKey AtWindow(float at, float x, float z)
    {
        Vector3 eye = new(-26.2f, UpperY + 1.75f, 63f), to = new Vector3(x, ShedY + 1f, z) - eye;
        const float degrees = 180f / MathF.PI;
        return new ViewKey(at, eye, MathF.Atan2(-to.X, -to.Z) * degrees, MathF.Atan2(to.Y, new Vector2(to.X, to.Z).Length()) * degrees);
    }
}
