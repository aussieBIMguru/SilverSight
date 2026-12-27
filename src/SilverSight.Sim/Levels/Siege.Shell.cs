using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// ARCHIVE's house made one way through. What is taken out: the main stair below the first floor, the cellar
// stair, the lift above the ground floor, the doors off the back stair on the second and ground floors,
// and a stretch of the two upper corridors. What is put in: a stair to the roof with a head on it, and
// seven windows that can be come in by.
public static partial class Siege
{
    /// <summary>The stair to the roof: treads of 0.3 m, risers of 0.2, over the main stair's first flight.</summary>
    private const int RoofSteps = 18;

    /// <summary>The stair-head on the roof, inside its walls: along X from the top step, along Z the stair's width.</summary>
    private const float HeadX0 = 7.4f, HeadX1 = 9f, HeadZ0 = 14f, HeadZ1 = 15.8f, HeadHeight = 2.4f;

    /// <summary>The stair-head's walls from outside: the hole the roof has in it.</summary>
    private const float ShedX0 = 1.7f, ShedX1 = 9.3f, ShedZ0 = 13.7f, ShedZ1 = 16.1f, ParapetHeight = 1.1f;

    /// <summary>Where each blocked corridor is blocked, along X: past one room's door and short of the next one's.</summary>
    private const float SecondFallFrom = 9f, SecondFallTo = 11f, FirstFallFrom = 10.4f, FirstFallTo = 12.4f;

    /// <summary>Textures of what blocks the way: fallen masonry, and a door with planks and iron across it.</summary>
    private const string Rubble = "rubble", Barred = "door_barred";

    /// <summary>The heights of the breach windows above their floor: sill and head.</summary>
    private const float SillHeight = 0.6f, WindowHeight = 2.9f;

    /// <summary>How far in from the glass a man on a rope ends up, in metres.</summary>
    private const float LandMetres = 3.2f;

    /// <summary>The middles of the breach windows along the street wall: the card index's between its cabinets, the typing pool's in a row.</summary>
    internal static readonly float[] IndexWindows = [13.2f, 16.6f, 18.9f], TypingWindows = [1.6f, 3.8f, 6f, 8.2f];

    private static readonly RoomLook Ledge = new("tenement", "roof_felt", "sky");

    private static readonly DoorDef BrakedHatch = new(DoorKind.Swing, "vent_grille", OpenSeconds: 0.6f) { Locked = true, HoldSeconds = 0f };

    /// <summary>The house with its people, its lamps and its other ways through taken out.</summary>
    private static LevelDef Shell(LevelDef house)
    {
        LevelDef cut = house.Emptied()
            .WithoutRooms(Gone)
            .Parted(SecondCorridor, SecondFallFrom, SecondFallTo, Rubble)
            .Parted(FirstCorridor, FirstFallFrom, FirstFallTo, Rubble)
            .Rehung("bs.1", FirstCorridor, null)
            .Rehung(FloorNorth, Cage, null);
        return cut with { Props = [.. Kept(cut.Props)] };
    }

    /// <summary>Whether a room of ARCHIVE's is not in this level.</summary>
    private static bool Gone(string room) =>
        room == Roof || room == "g.stairfoot" || room == CellarHead || room == "b.cellarfoot"
        || room.StartsWith("main.1.", StringComparison.Ordinal) || room.StartsWith("cellar.", StringComparison.Ordinal)
        || room is "lift.3" or "lift.4" or "lift.5"
        || LevelCuts.IsDoorway(room, GroundCorridor, "g.stairfoot") || LevelCuts.IsDoorway(room, GroundCorridor, CellarHead)
        || LevelCuts.IsDoorway(room, BelowCorridor, "b.cellarfoot")
        || LevelCuts.IsDoorway(room, "bs.g", GroundCorridor) || LevelCuts.IsDoorway(room, "bs.2", SecondCorridor)
        || LevelCuts.IsDoorway(room, LiftFoot, TopEast) || LevelCuts.IsDoorway(room, "lift.1", Duty)
        || LevelCuts.IsDoorway(room, "lift.3", HaskRoom) || LevelCuts.IsDoorway(room, "lift.4", Chief) || LevelCuts.IsDoorway(room, "lift.5", Roof);

    /// <summary>
    /// ARCHIVE's furniture less what is in the way now: whatever stands under the breach windows where men
    /// land, the painted windows those take the place of, and the signs on doors that are gone.
    /// </summary>
    private static IEnumerable<PropDef> Kept(IEnumerable<PropDef> props) => props.Where(prop =>
        !(prop.Room == Typing && !prop.Scenery && prop.Min.X is > 1f and < 8.5f && prop.Max.Z < 4.2f)
        && !(prop.Room == Archive.Index && !prop.Scenery && prop.Min.X is > 16f and < 17f && prop.Max.Z < 3f)
        && !(prop.Room == Watch && prop.Texture == "monitors")
        && !(prop.Room is Typing or Archive.Index && prop.Texture == "window_dark"));

    /// <summary>
    /// The roof, cut round the stair's head, and the third flight of the main stair up to it. The roof's
    /// own things are ARCHIVE's, moved into whichever piece they stand on.
    /// </summary>
    private static void BuildRoof(LevelBuilder b, LevelDef house)
    {
        IReadOnlyList<string> flight = b.Steps(
            "main.3", new Vector2(2f, HeadZ0), Vector2.UnitX, Vector2.UnitY, HeadZ1 - HeadZ0, RoofSteps, tread: 0.3f, baseY: SecondY, rise: 0.2f, ceilingY: RoofY + HeadHeight, Passage, Unlit);
        string head = b.Box(StairHead, HeadX0, HeadZ0, HeadX1, HeadZ1, RoofY, RoofY + HeadHeight, Passage, Unlit);
        b.Link("f2.landing", flight[0]);
        b.Link(flight[^1], head);

        string Piece(string id, float x0, float z0, float x1, float z1, params int[] rails) =>
            b.Box(id, x0, z0, x1, z1, RoofY, RoofY + ParapetHeight, Leads, room => Open(room) with { RailEdges = rails });
        string north = Piece(RoofNorth, 0f, 0f, 30f, ShedZ0, North, West), south = Piece(RoofSouth, 0f, ShedZ1, 30f, 18f, South, West);
        string west = Piece(RoofWest, 0f, ShedZ0, ShedX0, ShedZ1, West), east = Piece(RoofEast, ShedX1, ShedZ0, 30f, ShedZ1);
        b.Link(north, west);
        b.Link(north, east);
        b.Link(west, south);
        b.Link(east, south);
        const float doorZ = (HeadZ0 + HeadZ1) / 2f, doorWidth = 1.1f, doorHeight = 2.1f;
        b.Doorway(head, east, new Vector2((HeadX1 + ShedX1) / 2f, doorZ), doorWidth, doorHeight, Frame, Steel);

        // The stair-head from outside. The roof's own edge is its walls as high as the parapet; above that
        // they are these, with the lintel over the door and a slab on top.
        const float skin = 0.25f, low = RoofY + ParapetHeight, high = RoofY + 2.7f;
        void Skin(string id, string room, float x0, float y0, float z0, float x1, float z1) =>
            b.Scenery("roof.head." + id, room, new Vector3(x0, y0, z0), new Vector3(x1, high, z1), "wall_stone", 3f);
        Skin("n", north, ShedX0, low, ShedZ0, ShedX1, ShedZ0 + skin);
        Skin("s", south, ShedX0, low, ShedZ1 - skin, ShedX1, ShedZ1);
        Skin("w", west, ShedX0, low, ShedZ0 + skin, ShedX0 + skin, ShedZ1 - skin);
        Skin("e.n", east, ShedX1 - skin, low, ShedZ0 + skin, ShedX1, doorZ - doorWidth / 2f);
        Skin("e.s", east, ShedX1 - skin, low, doorZ + doorWidth / 2f, ShedX1, ShedZ1 - skin);
        Skin("e.lintel", east, ShedX1 - skin, RoofY + doorHeight, doorZ - doorWidth / 2f, ShedX1, doorZ + doorWidth / 2f);
        b.Scenery("roof.head.slab", north, new Vector3(ShedX0 - 0.15f, high, ShedZ0 - 0.15f), new Vector3(ShedX1 + 0.15f, high + 0.15f, ShedZ1 + 0.15f), "roof_felt", 2f);

        foreach (PropDef prop in house.Props.Where(prop => prop.Room == Roof))
        {
            // The cowl stood where the stair-head is, the mast across a join, and the dead drop is long gone.
            if (prop.Id.StartsWith("roof.cowl", StringComparison.Ordinal) || prop.Id.StartsWith("roof.mast", StringComparison.Ordinal) || prop.Id.StartsWith("roof.drop", StringComparison.Ordinal))
            {
                continue;
            }

            // The second chimney stack is moved in clear of the cut.
            Vector3 shift = prop.Id.StartsWith("roof.stack.2", StringComparison.Ordinal) ? new Vector3(0f, 0f, -0.75f) : Vector3.Zero;
            PropDef moved = prop with { Room = north, Min = prop.Min + shift, Max = prop.Max + shift, Texture = prop.Id == "roof.skylight" ? "window_dark" : prop.Texture };
            b.Add(moved);
        }

        b.Pad(StartPad, north, new Vector3(3.4f, RoofY, 1.4f), FaceEast);
        b.Pad(HalcyonRig.StartPad, north, new Vector3(3.4f, RoofY, 1.4f), FaceEast);
    }

    /// <summary>What stands where a way through used to be: barred doors, welded hatches and falls of masonry.</summary>
    private static void BuildBlocks(LevelBuilder b)
    {
        const float thick = 0.05f;

        // A door in a wall that runs east and west: on its south side for a corridor's own doors.
        void BarredDoor(string id, string room, float x, float z, float y, bool northWall)
        {
            float z0 = northWall ? z : z - thick;
            b.Prop("barred." + id, room, new Vector3(x - 0.55f, y, z0), new Vector3(x + 0.55f, y + 2.15f, z0 + thick), Barred, 2.15f);
        }

        BarredDoor("second", SecondEast, 28.5f, 13.7f, SecondY, northWall: false);
        BarredDoor("second.stair", "bs.2", 28.5f, 14f, SecondY, northWall: true);
        BarredDoor("ground", GroundCorridor, 28.5f, 13.7f, 0f, northWall: false);
        BarredDoor("ground.stair", "bs.g", 28.5f, 14f, 0f, northWall: true);
        BarredDoor("cellar", GroundCorridor, 11.6f, 13.7f, 0f, northWall: false);

        // The hatches of the book lift, welded: at the roof, the Chief's office, Hask's old one and the duty room.
        void Welded(string id, string room, float z, float y, float height) =>
            b.Prop("welded." + id, room, new Vector3(30f - thick, y, z - 0.45f), new Vector3(30f, y + height, z + 0.45f), "door_metal", height);
        Welded("roof", RoofNorth, 8f, RoofY, ParapetHeight);
        Welded("chief", Chief, 6.8f, SecondY, 1.2f);
        Welded("hask", HaskRoom, 5.6f, FirstY, 1.2f);
        Welded("duty", Duty, 3.2f, BelowY, 1.2f);

        // The main stair has come down between the first floor and the ground, and the cellar stair with it.
        b.Prop("fall.main.top", "f1.landing", new Vector3(7.4f, FirstY, 14f), new Vector3(7.75f, FirstY + 2.6f, 15.8f), Rubble, 1.5f);
        b.Prop("fall.main.foot", GroundCorridor, new Vector3(0.2f, 0f, 13.3f), new Vector3(1.9f, 2.5f, 13.7f), Rubble, 1.5f);
        b.Prop("fall.cellar", BelowCorridor, new Vector3(18.4f, BelowY, 13.35f), new Vector3(19.7f, BelowY + 2.2f, 13.7f), Rubble, 1.5f);

        // In the card index a rank of cabinets has gone over against the back wall, so that the only way
        // on from the door is up the first aisle and round under the windows.
        b.Prop("fall.index", Archive.Index, new Vector3(11.5f, SecondY, 8.8f), new Vector3(12.1f, SecondY + 1.9f, 11f), "card_index", 1.5f);
    }

    /// <summary>The lift's hatch in the stacks: braked shut until it is let go in the cage. The post room's stands open, as it always has.</summary>
    private static void BuildLift(LevelBuilder b) => b.Doorway(LiftFoot, TopEast, LiftHatch, 0.8f, 1.15f, Shaft, BrakedHatch);

    /// <summary>The windows men come in by: three in the card index, four in the typing pool, each with its place to land.</summary>
    private static void BuildWindows(LevelBuilder b)
    {
        static RoomDef Night(RoomDef room) => Open(room) with { LightCell = 1f };
        void Row(string id, string room, float y, float[] middles, float half)
        {
            for (int i = 0; i < middles.Length; i++)
            {
                float x = middles[i];
                b.BreachWindow($"pane.{id}.{i + 1}", room, North, x - half, x + half, y + SillHeight, y + WindowHeight, Ledge, Night);
                b.Pad($"land.{id}.{i + 1}", room, new Vector3(x, y, LandMetres), FaceSouth);
            }
        }

        Row("index", Archive.Index, SecondY, IndexWindows, 0.7f);
        Row("typing", Typing, FirstY, TypingWindows, 0.8f);
    }
}
