using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Archive;

namespace SilverSight.Sim.Levels;

// Who is in the building. Below, operatives with torches; upstairs, the grey suits. Every number of men is a
// first guess, measured against STREETS and not yet played.
public static partial class Raid
{
    /// <summary>
    /// The waves. At each stop: the men who were there already, two lots who come in by the doors, and the
    /// extra who are there if a call got out. Then: after you once you have the plans, through the
    /// boardroom's windows, and up the stair behind you on the roof. 1 and 2 answer the alarm, which only a beam rings.
    /// </summary>
    public const int StopOneThere = 3, StopOneFirst = 4, StopOneSecond = 5, StopOneWarned = 6, StopTwoThere = 7, StopTwoFirst = 8, StopTwoSecond = 9, StopTwoWarned = 10,
        PlansParty = 11, WindowParty = 12, RoofParty = 13;

    /// <summary>The technicians on the operations floor, who are nobody's enemy.</summary>
    public static readonly string[] Technicians = ["tech.1", "tech.2", "tech.3"];

    private const string Operative = "shadow", Suit = "security", FromSecret = "secret", FromCovert = "covert";

    /// <summary>A man at a place, walking on to others and back if he has any.</summary>
    private static void Man(LevelBuilder b, string id, string room, float y, (float X, float Z) at, float yaw, string outfit, string from = "agent", bool torch = false, params (string Room, float X, float Z, float Yaw)[] round)
    {
        List<string> route = [];
        if (round.Length > 0)
        {
            b.Pad($"{id}.0", room, new Vector3(at.X, y, at.Z), yaw);
            route.Add($"{id}.0");
            for (int i = 0; i < round.Length; i++)
            {
                b.Pad($"{id}.{i + 1}", round[i].Room, new Vector3(round[i].X, y, round[i].Z), round[i].Yaw);
                route.Add($"{id}.{i + 1}");
            }
        }

        b.Guard(id, room, new Vector3(at.X, y, at.Z), yaw, new GuardDef(Route: route.Count > 0 ? [.. route] : null) { From = from, Torch = torch }, outfit);
    }

    /// <summary>A man who is nowhere until his wave is sent.</summary>
    private static void Waits(LevelBuilder b, int wave, int number, string room, float y, float x, float z, float yaw, string outfit, string from = "agent") =>
        b.Guard($"wave.{wave}.{number}", room, new Vector3(x, y, z), yaw, new GuardDef(Wave: wave, Hidden: true) { From = from }, outfit);

    private static void BuildPeople(LevelBuilder b)
    {
        PeopleBelow(b);
        PeopleAtTheStops(b);
        PeopleAbove(b);
        float top = FloorY(Operations);
        b.Person(Technicians[0], Ops, new Vector3(18f, top, 21.6f), FaceNorth, "technician", FigureRole.Civilian);
        b.Person(Technicians[1], Ops, new Vector3(28f, top, 21.6f), FaceNorth, "technician_woman", FigureRole.Civilian);
        b.Person(Technicians[2], Servers, new Vector3(20f, top, 3f), FaceSouth, "technician", FigureRole.Civilian);
    }

    private static void PeopleBelow(LevelBuilder b)
    {
        // The dock: one or two at the lorries, one by the ramp with his back to it, one who walks the far side.
        // The quiet way is behind the lorries, along the wall, and up to the ramp from the south: nobody looks
        // that way for long. A man who could see down the whole of it called in from 34 m, which nobody can stop.
        Man(b, "dock.1", Dock, 0f, (16f, 26f), FaceNorth, Operative);
        Man(b, "dock.2", Dock, 0f, (27f, 15f), FaceNorth, Operative, round: [(Dock, 14.6f, 11f, FaceNorth)]);
        Man(b, "dock.3", Dock, 0f, (33.4f, 11f), FaceNorth, Operative);
        Man(b, "dock.4", Dock, 0f, (28f, 25f), FaceWest, Operative, FromCovert);

        // Each deck: two who walk half the ring each with a torch. Far enough apart to be dealt with, or walked round, one at a time.
        Man(b, "p1.1", Deck(1, "e"), DeckOneY, (32f, 26f), FaceNorth, Operative, torch: true, round: [(Deck(1, "e"), 32f, 12f, FaceEast)]);
        Man(b, "p1.2", Deck(1, "w"), DeckOneY, (8f, 14f), FaceSouth, Operative, torch: true, round: [(Deck(1, "w"), 8f, 27f, FaceEast), (Deck(1, "s"), 20f, 30f, FaceEast)]);
        Man(b, "p2.1", Deck(2, "w"), DeckTwoY, (8f, 26f), FaceNorth, Operative, torch: true, round: [(Deck(2, "w"), 8f, 13f, FaceEast), (Deck(2, "n"), 20f, 14.6f, FaceEast)]);
        Man(b, "p2.2", Deck(2, "e"), DeckTwoY, (32f, 14f), FaceSouth, Operative, torch: true, round: [(Deck(2, "e"), 32f, 28f, FaceWest), (Deck(2, "s"), 20f, 30f, FaceWest)]);
        Man(b, "p2.3", Deck(2, "e"), DeckTwoY, (27f, 10f), FaceEast, Operative, FromSecret);
        Man(b, "control.1", Control, DeckTwoY, (20f, 5.4f), FaceSouth, Operative);
    }

    private static void PeopleAtTheStops(LevelBuilder b)
    {
        float one = FloorY(StopOne), two = FloorY(StopTwo);
        Waits(b, StopOneThere, 1, Bunks, one, 16.6f, 8.6f, FaceSouth, Operative);
        Waits(b, StopOneThere, 2, Bunks, one, 22.4f, 7.4f, FaceEast, Operative);
        Waits(b, StopOneThere, 3, Bunks, one, 25.6f, 8.8f, FaceWest, Operative, FromSecret);
        Waits(b, StopOneFirst, 1, "s1.west", one, 7f, 4f, FaceEast, Operative);
        Waits(b, StopOneFirst, 2, "s1.east", one, 33f, 4f, FaceWest, Operative, FromSecret);
        Waits(b, StopOneSecond, 1, "s1.wash", one, 23f, 15f, FaceNorth, Operative);
        Waits(b, StopOneWarned, 1, "s1.east", one, 33f, 9.6f, FaceWest, Operative);
        Waits(b, StopOneWarned, 2, "s1.west", one, 7f, 9.6f, FaceEast, Operative, FromSecret);

        Waits(b, StopTwoThere, 1, Shelves, two, 13.6f, 7.4f, FaceEast, Operative);
        Waits(b, StopTwoThere, 2, Shelves, two, 23.6f, 11.4f, FaceSouth, Operative);
        Waits(b, StopTwoFirst, 1, "s2.nw", two, 6f, 2f, FaceEast, Operative);
        Waits(b, StopTwoFirst, 2, "s2.se", two, 34f, 9f, FaceWest, Operative);
        Waits(b, StopTwoSecond, 1, "s2.sw", two, 6f, 9f, FaceEast, Operative);
        Waits(b, StopTwoSecond, 2, "s2.ne", two, 33f, 3.4f, FaceWest, Operative, FromSecret);
        Waits(b, StopTwoWarned, 1, "s2.sw", two, 5.4f, 11.6f, FaceEast, Operative);
        Waits(b, StopTwoWarned, 2, "s2.ne", two, 35f, 5f, FaceWest, Operative, FromSecret);
    }

    private static void PeopleAbove(LevelBuilder b)
    {
        float ten = FloorY(Offices), eleven = FloorY(Operations), twelve = FloorY(VaultFloor), thirteen = FloorY(Directors), roof = FloorY(Roof);
        Man(b, "ten.1", OpenPlan, ten, (14f, 16.4f), FaceNorth, Suit, round: [(OpenPlan, 27f, 16.4f, FaceEast)]);
        Man(b, "ten.2", OpenPlan, ten, (34f, 17f), FaceWest, Suit);
        Man(b, "ten.3", Passage, ten, (10f, 3f), FaceSouth, Suit, FromSecret);
        Man(b, "ten.4", TenEast, ten, (33f, 6f), FaceWest, Suit, FromSecret);

        Man(b, "eleven.1", Room(Operations, "ante"), eleven, (28f, 7.2f), FaceEast, Suit);
        Man(b, "eleven.2", Ops, eleven, (22f, 12f), FaceEast, Suit, FromSecret, round:[(Ops, 33f, 18.6f, FaceWest)]);
        Man(b, "eleven.3", Ops, eleven, (17.4f, 18.2f), FaceEast, Suit);
        Man(b, "eleven.4", Ops, eleven, (28.4f, 18.4f), FaceNorth, Suit, FromSecret);
        Man(b, "eleven.5", Room(Operations, "hall"), eleven, (10f, 16.4f), FaceSouth, Suit);
        Man(b, "eleven.6", Room(Operations, "back"), eleven, (8f, 5.6f), FaceSouth, Suit, FromSecret);

        Man(b, "twelve.1", Room(VaultFloor, "entry"), twelve, (12f, 6.4f), FaceWest, Suit);
        Man(b, "twelve.2", Armoury, twelve, (9.4f, 19f), FaceNorth, Suit);
        Man(b, "twelve.3", Armoury, twelve, (15f, 22.4f), FaceWest, Suit, FromSecret);
        Man(b, "twelve.4", VaultLobby, twelve, (18.6f, 12.4f), FaceSouth, Suit);
        Man(b, "twelve.5", TwelveEast, twelve, (28f, 5.6f), FaceWest, Suit, FromSecret);
        for (int i = 0; i < 3; i++)
        {
            Waits(b, 1, i + 1, TwelveEast, twelve, 31f + i * 1.5f, 6f, FaceWest, Suit, i == 2 ? FromSecret : "agent");
            Waits(b, 2, i + 1, Room(VaultFloor, "entry"), twelve, 5f + i * 1.4f, 7.4f, FaceSouth, Suit, i == 2 ? FromSecret : "agent");
            Waits(b, RoofParty, i + 1, Landing(Roof, west: true), roof, 0.7f + i * 1.1f, 2f, FaceSouth, Suit, i == 2 ? FromSecret : "agent");
        }

        for (int i = 0; i < 4; i++)
        {
            Waits(b, PlansParty, i + 1, Room(VaultFloor, "entry"), twelve, 5f + i * 1.4f, 2f, FaceSouth, Suit, i > 1 ? FromSecret : "agent");
            Waits(b, WindowParty, i + 1, Board, thirteen, BoardWindows[i] + BoardWindowWide / 2f, Depth - 1.4f, FaceNorth, Operative, i == 3 ? FromSecret : "agent");
        }

        Man(b, "thirteen.1", Ante, thirteen, (26f, 8f), FaceEast, Suit);
        Man(b, "thirteen.2", ThirteenWest, thirteen, (15f, 6.6f), FaceSouth, Suit);
        Man(b, "thirteen.3", ThirteenWest, thirteen, (7f, 9f), FaceEast, Suit, FromSecret);
        Man(b, "roof.1", RoofMain, roof, (24f, 12f), FaceWest, Suit, round: [(RoofMain, 24f, 20f, FaceWest)]);
        Man(b, "roof.2", RoofMain, roof, (34f, 6f), FaceWest, Suit);
    }
}
