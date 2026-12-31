using System.Numerics;
using SilverSight.Sim.World;
using static SilverSight.Sim.Levels.Escape;

namespace SilverSight.Sim.Levels;

// Who is here: those at the table, the men in the court, ESCAPE's own jailers, prisoners and seven on the walls, Eaglet in three places, and
// whoever is between the parapet and Sparrow's door. Every number is a first guess.
public static partial class Rescue
{
    /// <summary>Those at the table, as ids: the man who asks the questions, the grey-haired one, and four more.</summary>
    public static IReadOnlyList<string> AtTable { get; } = ["table.stroud", "table.grey", "table.1", "table.2", "table.3", "table.4"];

    /// <summary>Eaglet, as three figures, never two at once: in the cell, along the walls, and on the snowmobile.</summary>
    public const string InCell = "eaglet.cell", OnWalls = "eaglet.walls", OnSled = "eaglet.sled";

    /// <summary>The outfit all three have on.</summary>
    public const string EagletsClothes = "eaglet_prisoner";

    /// <summary>The men in the court, on whichever clearance.</summary>
    public static IReadOnlyList<string> CourtMen { get; } = ["court.1", "court.2", "court.3", "court.4", "court.5"];

    /// <summary>Those who come up the stair behind the player, in the upper rooms.</summary>
    private const int BehindParty = KeepParty + 1;

    private static void BuildCast(LevelBuilder b)
    {
        BuildTable(b);
        BuildCourtMen(b);

        // What both missions have, from ESCAPE's own lists. The seven on the walls think nothing here: they are walked, and Eaglet is what they want.
        BuildJailers(b);
        BuildKept(b);
        BuildMarks(b, _ => new GuardDef { NeverYields = true });
        b.Pad(CrowdGoes[0], KitchenYard, new Vector3(33f, CellY, -7f), FaceNorth);
        b.Pad(CrowdGoes[1], KitchenYard, new Vector3(37.4f, CellY, -7f), FaceNorth);

        b.Person(InCell, Cell, new Vector3(4.6f, CellY, 7.6f), 28f, EagletsClothes, FigureRole.Civilian);
        b.Figure(OnWalls, WallNorth, new Vector3(54.3f, WallY, 7.2f), FaceEast, "idle", EagletsClothes);
        b.Figure(OnSled, Forecourt, new Vector3(-22f, ShedY, 86f), FaceWest, "sit", EagletsClothes);

        BuildUpperMen(b);
    }

    private static void BuildTable(LevelBuilder b)
    {
        (float X, float Z, float Yaw, string Clip, string Outfit)[] seats =
        [
            (-29.75f, 30f, FaceEast, "sit_table", "stroud_shaded"), (-22.6f, 28.45f, FaceSouth, "sit", "meridian_shaded"), (-26.4f, 28.45f, FaceSouth, "sit_table", "guest_red_shaded"),
            (-23.6f, 31.55f, FaceNorth, "sit_table", "guest_dark_shaded"), (-26f, 31.55f, FaceNorth, "sit", "guest_shaded"), (-28.3f, 31.55f, FaceNorth, "sit_table", "guest_dark_shaded"),
        ];
        for (int i = 0; i < seats.Length; i++)
        {
            (float x, float z, float yaw, string clip, string outfit) = seats[i];
            b.Figure(AtTable[i], Chamber, new Vector3(x, CouncilY, z), yaw, clip, outfit);
        }
    }

    /// <summary>One along the front of the stables, one who stays by the fire, one past the tower's door and round the end of the crates; and on the harder clearances one down the west side, and one across the middle.</summary>
    private static void BuildCourtMen(LevelBuilder b)
    {
        GuardDef runs = new() { RunsForAlarmAfter = ShoutsFor };
        Man(b, CourtMen[0], Court, -21f, -8.6f, FaceEast, runs, (-11.8f, -8.6f, FaceSouth));
        Man(b, CourtMen[1], Court, -18.2f, 0.2f, FaceEast, runs);
        Man(b, CourtMen[2], Court, -14.6f, 6.4f, FaceWest, runs, (-8.5f, 6.4f, FaceNorth), (-8.5f, -2.4f, FaceEast), (-8.5f, 6.4f, FaceWest));
        Man(b, CourtMen[3], Court, -32.4f, 1.6f, FaceWest, runs with { From = FromSecret }, (-32.4f, -4.4f, FaceWest));
        Man(b, CourtMen[4], Court, -13f, 4.6f, FaceNorth, runs with { From = FromCovert }, (-21.6f, 4.6f, FaceNorth));
    }

    /// <summary>Seconds a man in the court has known them before he runs for a bell: with the run itself, the time there is to silence him. A first guess.</summary>
    public const float ShoutsFor = 2.5f;

    private static void BuildUpperMen(LevelBuilder b)
    {
        GuardDef secret = new() { From = FromSecret }, covert = new() { From = FromCovert };
        Man(b, "landing.1", Landing, 45f, 47.6f, FaceNorth);
        Man(b, "trophies.1", Trophies, 37f, 40.4f, FaceEast);
        Man(b, "trophies.2", Trophies, 29f, 47.4f, FaceEast);
        Man(b, "trophies.3", Trophies, 26f, 40f, FaceEast, secret);
        Man(b, "library.1", Library, 20.6f, 51.4f, FaceNorth);
        Man(b, "library.2", Library, 12f, 43f, FaceEast);
        Man(b, "library.3", Library, 10f, 52.4f, FaceEast, covert);
        Man(b, "gallery.1", WestGallery, 4f, 57f, FaceNorth);
        Man(b, "gallery.2", WestGallery, 6f, 66.4f, FaceNorth, secret);
        Man(b, "passage.officer", LastPassage, -7f, 63.5f, FaceEast, new GuardDef(GuardKind.Officer));
        Man(b, "behind.1", Landing, 46f, 42f, FaceWest, new GuardDef(Wave: BehindParty, Hidden: true) { From = FromSecret });
        Man(b, "behind.2", Landing, 46f, 44f, FaceWest, new GuardDef(Wave: BehindParty, Hidden: true) { From = FromCovert });
    }
}
