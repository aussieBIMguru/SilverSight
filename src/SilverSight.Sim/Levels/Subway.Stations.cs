using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The three stations, and Quill's tunnels off the last of them.
public static partial class Subway
{
    /// <summary>The first station: under the street grille, its ticket hall, the foot of its stopped escalators, its platform.</summary>
    public const string Street = "street", TicketHall = "first.hall", Landing = "first.landing", First = "first.platform";

    /// <summary>The junction: its two platforms, and between them the staff's mess, the room with the map, the foot of the ladder and the signal cabin up it.</summary>
    public const string JunctionNorth = "junction.n", JunctionSouth = "junction.s", MessRoom = "mess", MapRoom = "maps", LadderWay = "cabin.way", LadderFoot = "cabin.foot", SignalCabin = "cabin";

    /// <summary>The lost station's two platforms.</summary>
    public const string LostNorth = "lost.n", LostSouth = "lost.s";

    /// <summary>Behind the tiles: the way in, the old shelter, the hall with the wall that opens, and what is behind that.</summary>
    public const string WayIn = "way", Bunks = "shelter", DoorHall = "door.hall", Lobby = "quill.lobby", Shop = "quill.shop", Den = "quill.den";

    /// <summary>Where the three doors that are opened for the player stand, in plan: behind the tiles, Quill's, and the one inside it.</summary>
    public static readonly Vector2 TileDoor = new(205f, 33.2f), QuillDoor = new(179.8f, 50f), InnerDoor = new(173.8f, 50f);

    /// <summary>The heights of the stations' ceilings.</summary>
    public const float FirstTop = 5f, JunctionTop = 6.6f, LostTop = 8f, DoorHallTop = 5.5f;

    private const float CabinY = 3.6f, CabinTop = 6.4f, RoomTop = 3.2f, HallTop = 8.3f;
    private const int StairSteps = 24;

    private static void BuildFirst(LevelBuilder b)
    {
        Beds(b);
        b.Box(Street, -4f, 21f, 2f, 28f, HallY, 13f, Works, Lit(0.26f));
        b.Box(TicketHall, 2.4f, 18f, 27f, 32f, HallY, HallTop, Tiled, Lit(0.24f));
        b.Box(Landing, 15f, 8.4f, 23f, 10.8f, PlatformY, FirstTop - 0.6f, Tiled, Lit(0.24f));
        b.Box(First, 2f, 0f, 38f, 8f, PlatformY, FirstTop, Tiled, Lit(0.24f));
        b.Pad(StartPad, Street, new Vector3(-2.6f, HallY, 23f), -122f);
        b.Doorway(Street, TicketHall, new Vector2(2.2f, 26f), 1.6f, 2.4f, Works, Steel);

        // The escalators have stopped, and are a stair.
        IReadOnlyList<string> steps = b.Steps("escalator", new Vector2(17f, 18f), -Vector2.UnitY, Vector2.UnitX, 4f, StairSteps, 0.3f, HallY, -HallY / StairSteps, HallTop, Tiled with { Floor = "grating" }, Lit(0.2f));
        b.Link(TicketHall, steps[0]);
        b.Link(steps[^1], Landing);
        b.Doorway(Landing, First, new Vector2(19f, 8.2f), 3.4f, 3f, Tiled);
        b.Link(First, NorthFirst);
        Ramp(b, "first.ramp", 38f, 0f, true, First, NorthFirst, FirstTop);

        b.Lamp("first.end.lamp", NorthFirst, new Vector3(40.4f, FirstTop - 0.05f, -1.8f), Sodium, 8f);
        b.BareLamp("street.moon", Street, new Vector3(-1f, 12.4f, 24.5f), Moon, 16f);
        Lamps(b, TicketHall, [7.6f, 20f], [23f], HallTop - 0.05f, Strip, 14f);
        Lamps(b, First, [9f, 21f], [5f], FirstTop - 0.05f, Strip, 12f);
        Lamps(b, Landing, [19f], [9.6f], FirstTop - 0.65f, Strip, 9f);
    }

    private static void BuildJunction(LevelBuilder b)
    {
        b.Box(JunctionNorth, 84f, 0f, 122f, 6f, PlatformY, JunctionTop, Tiled, Lit(0.24f));
        b.Box(JunctionSouth, 84f, 14f, 122f, 20f, PlatformY, JunctionTop, Tiled, Lit(0.22f));
        b.Box(MessRoom, 88f, 6.4f, 97.6f, 13.6f, PlatformY, RoomTop, Staff, Lit(0.32f));
        b.Box(MapRoom, 98f, 6.4f, 108f, 13.6f, PlatformY, RoomTop, Staff, Lit(0.32f));
        b.Box(LadderWay, 108f, 8.4f, 110.8f, 10f, PlatformY, RoomTop, Works, Lit(0.24f));
        b.Box(LadderFoot, 108.4f, 10f, 110.8f, 11.6f, PlatformY, CabinTop, Works, Lit(0.24f));
        b.Box(SignalCabin, 98f, 6.4f, 108.4f, 13.6f, CabinY, CabinTop, Cabin, Lit(0.24f));
        b.Link(JunctionNorth, NorthJunction);
        b.Link(JunctionSouth, SouthJunction);
        Ramp(b, "junction.ramp.n", 80f, 0f, false, JunctionNorth, NorthJunction, JunctionTop);
        Ramp(b, "junction.ramp.s", 122f, SouthZ0 - RampWide, true, JunctionSouth, SouthJunction, JunctionTop);

        b.Doorway(JunctionNorth, MessRoom, new Vector2(92f, 6.2f), 1.4f, 2.3f, Staff, Plain with { Window = true });
        b.Doorway(MessRoom, MapRoom, new Vector2(97.8f, 10f), 1.3f, 2.3f, Staff, Plain);
        b.Doorway(MapRoom, JunctionSouth, new Vector2(99.4f, 13.8f), 1.4f, 2.3f, Staff, Steel);
        b.Link(MapRoom, LadderWay);
        b.Link(LadderWay, LadderFoot);
        b.Link(LadderFoot, SignalCabin);
        b.Ladder("cabin.ladder", LadderFoot, new Vector2(LadderX, 10.4f), new Vector2(LadderX, 11.2f), PlatformY, CabinY, "ladder");

        // The cabin's long windows, one over each platform: glass, and the sill at the waist.
        // (Two openings of one wall can't stand one over the other, so the south window begins past the door below it.)
        Window("cabin.window.n", 6f, 6.4f, JunctionNorth, 99.2f);
        Window("cabin.window.s", 13.6f, 14f, JunctionSouth, 100.6f);

        Lamps(b, JunctionNorth, [92f, 111f], [3.4f], JunctionTop - 0.05f, Strip, 14f);
        Lamps(b, JunctionSouth, [96f, 116f], [16.6f], JunctionTop - 0.05f, Strip, 14f);
        b.Lamp("junction.end.lamp", SouthJunction, new Vector3(124.4f, JunctionTop - 0.05f, 21.8f), Sodium, 9f);
        Lamps(b, MessRoom, [92.8f], [10f], RoomTop - 0.05f, Warm, 10f);
        Lamps(b, MapRoom, [103f], [10f], RoomTop - 0.05f, Warm, 10f);
        Lamps(b, SignalCabin, [104f], [10f], CabinTop - 0.05f, Warm, 9f);

        void Window(string id, float z0, float z1, string onto, float x0)
        {
            b.Box(id, x0, z0, 107f, z1, CabinY + SillHigh, CabinTop - 0.4f, Cabin with { Floor = "wood_dark" }, Lit(0.12f));
            b.Link(SignalCabin, id);
            b.Link(id, onto);
            float middle = (z0 + z1) / 2f;
            b.Glass(id + ".glass", id, new Vector3(x0, CabinY + SillHigh, middle - 0.03f), new Vector3(107f, CabinTop - 0.4f, middle + 0.03f));
        }
    }

    // The cabin's sills are low, so that whoever stands in the middle of it sees the rails and who is beside them.
    private const float LadderX = 108.4f, SillHigh = 0.62f;

    private static void BuildLost(LevelBuilder b)
    {
        b.Box(LostNorth, 164f, 8f, 210f, SouthZ0, PlatformY, LostTop, Old, Lit(0.13f, 2f));
        b.Box(LostSouth, 164f, SouthZ1, 210f, 33f, PlatformY, LostTop, Old, Lit(0.13f, 2f));
        b.Link(LostNorth, SouthLost);
        b.Link(LostSouth, SouthLost);
        Ramp(b, "lost.ramp.nw", 160f, SouthZ0 - RampWide, false, LostNorth, SouthLost, LostTop);
        Ramp(b, "lost.ramp.sw", 160f, SouthZ1, false, LostSouth, SouthLost, LostTop);
        Ramp(b, "lost.ramp.ne", 210f, SouthZ0 - RampWide, true, LostNorth, SouthLost, LostTop);
        Ramp(b, "lost.ramp.se", 210f, SouthZ1, true, LostSouth, SouthLost, LostTop);

        // Their own lamps, on stands and strung up: pools of light with dark between.
        foreach ((string id, string room, float x, float z) in (ReadOnlySpan<(string, string, float, float)>)[("camp.lamp.1", LostSouth, 181f, 28.4f), ("camp.lamp.2", LostSouth, 199f, 29f), ("camp.lamp.3", LostNorth, 177f, 13f), ("camp.lamp.4", LostNorth, 197f, 15f)])
        {
            b.BareLamp(id, room, new Vector3(x, 2.8f, z), Warm, 13f, breakable: true);
        }
    }

    // Where the workshop's front half ends and Quill's bench begins.
    private const float DenX = 166f;

    private static void BuildQuills(LevelBuilder b)
    {
        b.Box(WayIn, 203f, 33.4f, 207f, 43f, PlatformY, 2.8f, Shelter, Lit(0.13f));
        b.Box(Bunks, 197f, 43.4f, 211f, 57f, PlatformY, 3.2f, Shelter, Lit(0.24f));
        b.Box(DoorHall, 180f, 43f, 196.6f, 57f, PlatformY, DoorHallTop, Tiled, Lit(0.25f));
        b.Box(Lobby, 174f, 47f, 179.6f, 53f, PlatformY, 3f, Shelter, Lit(0.34f));
        // One room to look at. The half with the bench in it is where the mission ends, an arm's length or two from him.
        b.Box(Shop, DenX, 44f, 173.6f, 56f, PlatformY, 3.2f, Home, Lit(0.3f));
        b.Box(Den, 160f, 44f, DenX, 56f, PlatformY, 3.2f, Home, Lit(0.3f));
        b.Link(Shop, Den);
        b.Doorway(LostSouth, WayIn, TileDoor, 1.4f, 2.3f, Tiled, HiddenDoor);
        b.Doorway(WayIn, Bunks, new Vector2(205f, 43.2f), 1.6f, 2.3f, Shelter);
        b.Doorway(Bunks, DoorHall, new Vector2(196.8f, 50f), 2f, 2.4f, Shelter);
        b.Doorway(DoorHall, Lobby, QuillDoor, 1.5f, 2.4f, Tiled, HiddenDoor);
        b.Doorway(Lobby, Shop, InnerDoor, 1.4f, 2.3f, Shelter, HiddenDoor with { Texture = "door_blast" });

        Lamps(b, Bunks, [204f], [51f], 3.15f, Warm, 12f);
        Lamps(b, DoorHall, [184f, 192f], [50f], DoorHallTop - 0.05f, Strip, 13f);
        Lamps(b, Lobby, [176.8f], [50f], 2.95f, Warm, 9f);
        Lamps(b, Shop, [170f], [50f], 3.15f, Warm, 10f);
        Lamps(b, Den, [161.4f], [47f, 53f], 2.2f, Warm, 7f);
        Lamps(b, WayIn, [204f], [35f], 2.75f, Warm, 6f);
    }
}
