using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Who is in the castle: two jailers, those they keep, the men who come at you along the walls, and the garrison from the keep down.
// Every number is a first guess.
public static partial class Escape
{
    internal const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = -90f;

    internal const string FromSecret = "secret", FromCovert = "covert", Coat = "alpine_guard", OfficersCoat = "alpine_officer", Kept = "prisoner";

    /// <summary>The two who walk the block, and are pulled down when it opens. The first has the gun you begin with.</summary>
    public static IReadOnlyList<string> Jailers { get; } = ["jailer.1", "jailer.2"];

    /// <summary>Those kept in the other cells: a cell, and who is in it.</summary>
    public static IReadOnlyList<string> Prisoners { get; } = [.. Enumerable.Range(1, 7).SelectMany(cell => (string[])[$"kept.{cell}a", $"kept.{cell}b"])];

    /// <summary>The waves: who comes at you on each of the three walls, who follows you into the hall, who comes to the shed, and who meets you in the guard room.</summary>
    internal const int NorthParty = SiegeDef.FirstWave, EastParty = NorthParty + 1, SouthParty = NorthParty + 2, HallParty = NorthParty + 3, ShedParty = NorthParty + 4, KeepParty = NorthParty + 5;

    /// <summary>The men on the walls, in the order they are looked at: two on the first, three on the second, two on the last.</summary>
    public static IReadOnlyList<string> Marks { get; } = ["wall.1", "wall.2", "wall.3", "wall.4", "wall.5", "wall.6", "wall.7"];

    /// <summary>How far off a noise can be for the garrison to leave where it stands, in metres: the whole castle is not in one room.</summary>
    internal const float Hears = 24f;

    internal static void Man(LevelBuilder b, string id, string room, float x, float z, float yaw, GuardDef? guard = null, params (float X, float Z, float Yaw)[] round)
    {
        float y = b.RoomOf(room)?.FloorY ?? 0f;
        GuardDef def = guard ?? new GuardDef();
        def = def.Wave == 0 && !def.Performs ? def with { AnswersWithin = Hears } : def;
        if (round.Length > 0)
        {
            List<string> route = [$"{id}.0"];
            b.Pad($"{id}.0", room, new Vector3(x, y, z), yaw);
            for (int i = 0; i < round.Length; i++)
            {
                b.Pad($"{id}.{i + 1}", room, new Vector3(round[i].X, y, round[i].Z), round[i].Yaw);
                route.Add($"{id}.{i + 1}");
            }

            def = def with { Route = [.. route] };
        }

        b.Guard(id, room, new Vector3(x, y, z), yaw, def, def.Kind == GuardKind.Officer ? OfficersCoat : Coat);
    }

    /// <summary>
    /// The jailers, up and down past the doors. They mind nothing until the doors go, and then it is too late. The box goes across between
    /// them, so the first has just been past yours, and the second has his back to it, when it does; RESCUE's walk the same round.
    /// </summary>
    internal static void BuildJailers(LevelBuilder b)
    {
        GuardDef jailer = new() { Performs = true, Gun = "wren9" };
        Man(b, Jailers[0], Block, 12f, 11.4f, FaceWest, jailer, (2.4f, 11.4f, FaceEast));
        Man(b, Jailers[1], Block, 27f, 12.8f, FaceWest, jailer, (14f, 12.8f, FaceEast));
    }

    /// <summary>Everybody else's cells: two in each. Those across from you stand at the back, out of the way of the rope.</summary>
    internal static void BuildKept(LevelBuilder b)
    {
        for (int i = 0; i < OtherCells.Count; i++)
        {
            bool across = OtherCells[i] == CellAcross;
            RoomDef cell = b.RoomOf(OtherCells[i])!;
            float x = cell.Outline.Min(point => point.X), z = cell.Outline.Min(point => point.Y);
            string room = across ? CellAcrossBack : OtherCells[i];
            b.Person($"kept.{i + 1}a", room, new Vector3(x + (across ? 1.1f : 1.6f), CellY, z + 2.4f), i < 3 ? FaceSouth : FaceNorth, Kept, FigureRole.Civilian);
            b.Person($"kept.{i + 1}b", room, new Vector3(x + (across ? 3.6f : 3.4f), CellY, z + (across ? 2.6f : 1.8f)), i < 3 ? 150f : 20f, Kept, FigureRole.Civilian);
        }
    }

    internal static void BuildPeople(LevelBuilder b)
    {
        BuildJailers(b);
        BuildKept(b);
        b.Figure(OnRope, CellAcross, new Vector3(CellDoor.X, 5f, 15.05f), FaceNorth, "upside_down", "sparrow_hooded");

        // Where they all run: out through the wash house and across the kitchen yard, while you go up.
        b.Pad(CrowdGoes[0], KitchenYard, new Vector3(33f, CellY, -7f), FaceNorth);
        b.Pad(CrowdGoes[1], KitchenYard, new Vector3(37.4f, CellY, -7f), FaceNorth);

        // On the walls: nowhere until you are on each, and then coming at you out of the turret ahead, or the keep's door.
        BuildMarks(b, wave => new GuardDef(Wave: wave, Hidden: true) { NeverYields = true, Aim = WallAim });
        BuildGarrison(b);
    }

    /// <summary>The men who come out onto the walls, each where he waits. The same seven, from the same places, are the player's to shoot in RESCUE.</summary>
    /// <param name="b">The builder.</param>
    /// <param name="comes">What sort of guard he is, by the party he is in.</param>
    internal static void BuildMarks(LevelBuilder b, Func<int, GuardDef> comes)
    {
        Man(b, Marks[0], TurretNorth, 95f, 4.8f, FaceWest, comes(NorthParty));
        Man(b, Marks[1], TurretNorth, 95f, 10.2f, FaceWest, comes(NorthParty));
        Man(b, Marks[2], TurretSouth, 95.2f, 53.6f, FaceNorth, comes(EastParty));
        Man(b, Marks[3], TurretSouth, 100f, 53.6f, FaceNorth, comes(EastParty));
        Man(b, Marks[4], TurretSouth, 100f, 58.4f, FaceNorth, comes(EastParty));
        Man(b, Marks[5], GuardRoom, 51.6f, 52f, FaceEast, comes(SouthParty));
        Man(b, Marks[6], GuardRoom, 50f, 51.4f, FaceEast, comes(SouthParty));
    }

    /// <summary>The pads the prisoners run for.</summary>
    public static IReadOnlyList<string> CrowdGoes { get; } = ["crowd.1", "crowd.2"];

    internal static void BuildGarrison(LevelBuilder b)
    {
        GuardDef officer = new(GuardKind.Officer), secret = new() { From = FromSecret }, covert = new() { From = FromCovert };

        // The keep's upper floor. The first of them comes in at the far door once you are in: stood in the guard room, he went out onto the
        // last wall at the noise, where nobody else shoots straight, and killed there (30 Dec 2026).
        Man(b, "guardroom.1", Gallery, 40.6f, 53.6f, FaceSouth, new GuardDef(Wave: KeepParty, Hidden: true));
        Man(b, "gallery.1", Gallery, 39f, 48f, FaceSouth);
        Man(b, "gallery.2", Gallery, 41f, 37f, FaceSouth);
        Man(b, "gallery.3", Gallery, 38.4f, 30f, FaceSouth, secret);

        // The great hall.
        Man(b, "hall.1", Hall, 24f, 33f, FaceEast);
        Man(b, "hall.2", Hall, 21f, 25f, FaceEast);
        Man(b, "hall.3", Hall, 13f, 37f, FaceEast);
        Man(b, "hall.4", Hall, 11f, 28f, FaceEast, secret);
        Man(b, "hall.5", Hall, 24f, 43f, FaceNorth, covert);
        Man(b, "hall.officer", Hall, 12f, 42f, FaceEast, officer);
        Man(b, "hall.late.1", Gallery, 39f, 58f, FaceNorth, new GuardDef(Wave: HallParty, Hidden: true));
        Man(b, "hall.late.2", Gallery, 41f, 58.6f, FaceNorth, new GuardDef(Wave: HallParty, Hidden: true) { From = FromSecret });

        Man(b, "maps.1", MapRoom, 10f, 54.6f, FaceNorth);

        // The chapel.
        Man(b, "chapel.1", Chapel, -4f, 45f, FaceEast);
        Man(b, "chapel.2", Chapel, -10.4f, 55.4f, FaceEast);
        Man(b, "chapel.3", Chapel, -16f, 47f, FaceEast);
        Man(b, "chapel.4", Chapel, -17.6f, 55f, FaceEast, covert);

        // The quarters, and the store beyond them.
        Man(b, "passage.1", Passage, -12.2f, 68f, FaceNorth, secret);
        Man(b, "bunks.1", Bunks, -2f, 62f, FaceWest);
        Man(b, "bunks.2", Bunks, 2.4f, 68.6f, FaceWest);
        Man(b, "drying.1", Drying, 11.6f, 67f, FaceWest);
        Man(b, "store.1", StoreWay, 18.4f, 64.2f, FaceWest, covert);
        Man(b, "store.2", Store, 25.6f, 62f, FaceWest, covert);

        // The shed, and those who come in behind you.
        Man(b, "shed.1", Shed, 2f, 80f, FaceEast);
        Man(b, "shed.2", Shed, -3f, 90f, FaceEast);
        Man(b, "shed.3", Shed, -13f, 83f, FaceEast);
        Man(b, "shed.4", Shed, 11f, 94.6f, FaceNorth, secret);
        Man(b, "shed.officer", Shed, -12.6f, 90f, FaceEast, officer);
        Man(b, "shed.late.1", Drying, 6f, 61.4f, FaceSouth, new GuardDef(Wave: ShedParty, Hidden: true));
        Man(b, "shed.late.2", Drying, 8f, 61.4f, FaceSouth, new GuardDef(Wave: ShedParty, Hidden: true) { From = FromCovert });
    }
}
