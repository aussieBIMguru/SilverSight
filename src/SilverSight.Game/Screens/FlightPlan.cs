using SilverSight.Sim.Missions;

namespace SilverSight.Game.Screens;

/// <summary>A place on the jet's map.</summary>
/// <param name="East">Degrees east of Greenwich; negative for west.</param>
/// <param name="North">Degrees north of the equator; negative for south.</param>
public readonly record struct MapFix(float East, float North);

/// <summary>
/// What the cockpit's map and fuel gauge say on Act Three's desk (R65). For show: nothing here stops anybody
/// flying anywhere.
/// </summary>
public static class FlightPlan
{
    /// <summary>The share of a full tank the longest flight there is, half way round the world, would use. A first guess.</summary>
    public const float LongestFlightUses = 0.85f;

    /// <summary>The map's size in dots, the degrees from one dot to the next, and the middle of its top left dot.</summary>
    public const int Columns = 60, Rows = 22;

    /// <inheritdoc cref="Columns"/>
    public const float DegreesPerDot = 6f, WestEdge = -177f, NorthEdge = 75f;

    /// <summary>
    /// The land, a row of dots to an entry from north to south, as stretches from one longitude to another.
    /// Drawn by hand from no map in particular, and coarse: a dot is six degrees.
    /// </summary>
    private static readonly (int From, int To)[][] Land =
    [
        [(-120, -80), (-60, -20), (95, 115)],
        [(-165, -75), (-54, -24), (14, 30), (66, 180)],
        [(-165, -95), (-78, -66), (-51, -42), (-24, -15), (6, 18), (24, 180)],
        [(-160, -152), (-132, -95), (-78, -60), (-6, 0), (9, 15), (24, 140), (155, 162)],
        [(-126, -56), (-6, 0), (3, 142), (156, 159)],
        [(-123, -63), (0, 138), (140, 145)],
        [(-123, -76), (-9, -3), (12, 16), (21, 24), (27, 118), (126, 129), (138, 142)],
        [(-117, -80), (-9, 11), (35, 120), (130, 136)],
        [(-112, -99), (-82, -80), (-12, 56), (66, 120)],
        [(-106, -97), (-90, -87), (-80, -76), (-16, 58), (72, 88), (94, 110)],
        [(-98, -84), (-17, 50), (74, 80), (98, 108), (120, 122)],
        [(-84, -62), (-14, 50), (76, 82), (99, 106), (122, 126)],
        [(-78, -51), (9, 46), (97, 103), (109, 118)],
        [(-80, -38), (9, 40), (102, 106), (111, 116), (120, 122), (132, 142)],
        [(-79, -35), (13, 39), (142, 148)],
        [(-76, -39), (12, 40), (46, 50), (126, 136), (142, 145)],
        [(-70, -41), (14, 35), (44, 48), (115, 149)],
        [(-70, -48), (15, 33), (114, 153)],
        [(-72, -53), (18, 28), (116, 122), (134, 151)],
        [(-73, -62), (143, 147), (174, 177)],
        [(-75, -66), (168, 171)],
        [(-74, -69)],
    ];

    /// <summary>Whether a dot of the map is land.</summary>
    /// <param name="column">From the west, from 0.</param>
    /// <param name="row">From the north, from 0.</param>
    public static bool IsLand(int column, int row)
    {
        if (row < 0 || row >= Rows || column < 0 || column >= Columns)
        {
            return false;
        }

        // A stretch narrower than a dot still shows where it falls nearest.
        float middle = WestEdge + column * DegreesPerDot;
        foreach ((int from, int to) in Land[row])
        {
            if (middle + DegreesPerDot / 2f > from && middle - DegreesPerDot / 2f < to && (middle >= from && middle <= to || to - from <= DegreesPerDot))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Where a place falls on the map, in dots from its top left one; not rounded.</summary>
    public static (float Column, float Row) DotOf(MapFix at) => ((at.East - WestEdge) / DegreesPerDot, (NorthEdge - at.North) / DegreesPerDot);

    /// <summary>Where the jet is standing: the place of the last case closed that has one, or the carrier it was taken from.</summary>
    /// <param name="stateOf">Where a case stands.</param>
    public static MapFix JetAt(Func<CaseEntry, CaseState> stateOf)
    {
        MapFix at = Cases.ActThree[0].Fix!.Value;
        foreach (CaseEntry entry in Cases.ActThree)
        {
            if (entry.Fix is MapFix place && stateOf(entry) == CaseState.Closed)
            {
                at = place;
            }
        }

        return at;
    }

    /// <summary>What is left in the tank, from 0 to 1, after a flight by the shortest way over the globe; full for somewhere with no fix.</summary>
    public static float FuelAfter(MapFix from, MapFix? to)
    {
        if (to is not MapFix place)
        {
            return 1f;
        }

        float north1 = float.DegreesToRadians(from.North), north2 = float.DegreesToRadians(place.North), east = float.DegreesToRadians(place.East - from.East);
        float cos = MathF.Sin(north1) * MathF.Sin(north2) + MathF.Cos(north1) * MathF.Cos(north2) * MathF.Cos(east);
        return 1f - LongestFlightUses * MathF.Acos(Math.Clamp(cos, -1f, 1f)) / MathF.PI;
    }
}
