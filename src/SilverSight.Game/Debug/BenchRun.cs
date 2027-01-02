using System.Globalization;
using System.Text;
using N = System.Numerics;

namespace SilverSight.Game.Debug;

/// <summary>A place to measure from: a free camera's position and where it looks.</summary>
/// <param name="Name">What to call it in the report.</param>
/// <param name="Eye">Where the camera is.</param>
/// <param name="YawDegrees">Turn; 0 faces −Z, positive is left.</param>
/// <param name="PitchDegrees">Tilt; positive is up.</param>
public readonly record struct BenchView(string Name, N.Vector3 Eye, float YawDegrees, float PitchDegrees);

/// <summary>What one frame cost.</summary>
/// <param name="FrameMilliseconds">Real time from one frame to the next, with nothing holding it back.</param>
/// <param name="UpdateMilliseconds">Of that, the sim's steps and everything that listens to them.</param>
/// <param name="DrawMilliseconds">Of that, working out and sending the picture.</param>
/// <param name="Triangles">Triangles drawn.</param>
/// <param name="FlatTriangles">Of those, the sky and the rooms' own surfaces and props.</param>
/// <param name="DrawCalls">Draw calls sent.</param>
/// <param name="Bytes">Bytes asked of the heap on the main thread.</param>
public readonly record struct BenchFrame(
    double FrameMilliseconds, double UpdateMilliseconds, double DrawMilliseconds, int Triangles, int FlatTriangles, int DrawCalls, long Bytes);

/// <summary>
/// A measured run (R10 P2): the camera is put at each of a list of views in turn, with the sim running and
/// nothing limiting the frame rate, and every frame's cost is noted. The report says how each view did
/// against the budget in ENGINE §4. It holds no device: the host feeds it frames.
/// </summary>
public sealed class BenchRun
{
    /// <summary>The frame rate the engine is built to hold.</summary>
    public const double TargetFramesPerSecond = 60.0;

    /// <summary>How far over the budget a frame must be to be called late, as a share of it: one that waits for the screen is always a little either side.</summary>
    private const double LateShare = 1.25;

    /// <summary>The budget for things with a silhouette, and for flat world surfaces, in triangles a frame (ENGINE §4).</summary>
    public const int ShapeBudget = 5000;

    /// <inheritdoc cref="ShapeBudget"/>
    public const int FlatBudget = 20000;

    /// <summary>Frames thrown away at the start of each view, while buffers warm and the first bake settles.</summary>
    public const int WarmUpFrames = 20;

    /// <summary>
    /// The views measured on the rig with everyone on it: the widest and busiest there are, indoors and out.
    /// </summary>
    public static IReadOnlyList<BenchView> RigViews { get; } =
    [
        new("deck from the blast door", new N.Vector3(15.2f, 1.7f, -1f), -100f, -3f),
        new("deck from its south-west corner", new N.Vector3(14.8f, 1.7f, 9.4f), -125f, 0f),
        new("deck from the helipad", new N.Vector3(36.5f, 2.9f, -5f), 80f, -8f),
        new("corridor, end to end", new N.Vector3(1f, 1.6f, -1f), -90f, 0f),
        new("drill hall", new N.Vector3(-1.5f, 1.7f, 0.5f), 125f, -5f),
        new("wing lobby", new N.Vector3(-3f, 1.7f, 6.2f), 180f, -6f),
        new("laser corridor", new N.Vector3(-14.8f, 1.6f, 7.1f), 90f, 0f),
        new("landing", new N.Vector3(12.5f, -1.6f, 8.2f), 60f, 0f),
    ];

    /// <summary>
    /// The views measured in STREETS (R42), the most open level there is with the most people in it: the
    /// longest look there is in each of its places. Ask with <c>--bay streets</c>.
    /// </summary>
    public static IReadOnlyList<BenchView> StreetsViews { get; } =
    [
        new("street, from the start", new N.Vector3(5f, 1.7f, 12f), -90f, 0f),
        new("street, back from its end", new N.Vector3(60f, 1.7f, 14f), 90f, 0f),
        new("arcade, down to the market", new N.Vector3(51f, 1.7f, 20f), 180f, 0f),
        new("market, corner to corner", new N.Vector3(37f, 1.7f, 45.4f), -120f, 0f),
        new("crossroads, west along the north street", new N.Vector3(104f, 1.7f, 83f), 60f, 0f),
        new("crossroads, from its south", new N.Vector3(102f, 1.7f, 108f), 25f, 0f),
        new("park, from the north gate", new N.Vector3(102f, 1.7f, 126f), 130f, 0f),
        new("park, corner to corner", new N.Vector3(58f, 1.7f, 126f), -130f, 0f),
        new("lanes", new N.Vector3(47f, 1.7f, 139.6f), 90f, 0f),
        new("roof", new N.Vector3(21f, 15.3f, 109f), 60f, -4f),
    ];

    /// <summary>The views measured in RAID (R43): the longest look on each floor, a stop from the lift, and the city from the roof and from under the canopy.</summary>
    public static IReadOnlyList<BenchView> RaidViews { get; } =
    [
        new("dock, corner to corner", new N.Vector3(38f, 1.7f, 30f), 55f, 0f),
        new("lower deck", new N.Vector3(12f, -5.5f, 30f), -20f, 0f),
        new("first stop, from the car", new N.Vector3(20f, 16.1f, -1f), 180f, 0f),
        new("tenth floor, end to end", new N.Vector3(35f, 37.7f, 11f), 110f, 0f),
        new("operations", new N.Vector3(13.4f, 41.3f, 10.4f), -120f, 0f),
        new("vault lobby and beams", new N.Vector3(17f, 44.9f, 16.25f), -90f, 0f),
        new("boardroom", new N.Vector3(29f, 48.5f, 13f), 130f, 0f),
        new("roof, across the city", new N.Vector3(5f, 52.1f, 4f), -130f, 0f),
        new("over the avenue", new N.Vector3(60f, 40f, 10f), 0f, -20f),
    ];

    /// <summary>The views measured in the blackout bay (R44): the hall with its two live screens, which draw it a second time, and the passage.</summary>
    public static IReadOnlyList<BenchView> BlackoutViews { get; } =
    [
        new("hall and live screens, from its back", new N.Vector3(1.5f, 1.7f, -39f), 0f, 4f),
        new("hall and live screens, close to", new N.Vector3(1.5f, 1.7f, -46f), 0f, 8f),
        new("passage, end to end", new N.Vector3(1.5f, 1.7f, -1f), 0f, 0f),
    ];

    /// <summary>The views measured in CHAMBERS (R44): the hall from its back, its aisle, a wing and the booth, each with the live picture drawn as well; and the longest look in the rooms round it.</summary>
    public static IReadOnlyList<BenchView> ChambersViews { get; } =
    [
        new("hall, from the great doors", new N.Vector3(2f, 1.7f, 33f), 0f, 6f),
        new("hall, half way down", new N.Vector3(0f, 1.7f, 21f), 0f, 10f),
        new("hall, back from the stage", new N.Vector3(0f, 1.7f, 9f), 180f, 8f),
        new("west wing, over the hall", new N.Vector3(-25f, 6.2f, 29f), -50f, -6f),
        new("booth", new N.Vector3(6f, 6.2f, 36.5f), 10f, -6f),
        new("back gallery, end to end", new N.Vector3(-26f, 6.2f, 40f), -90f, 0f),
        new("foyer", new N.Vector3(-18f, 1.7f, 41f), -100f, 0f),
        new("west passage", new N.Vector3(-23f, 1.7f, 11f), 180f, 0f),
        new("crisis room", new N.Vector3(0f, -2.8f, 25f), 0f, 0f),
    ];

    /// <summary>The views measured in SUBWAY (R46): the longest look down each platform, along each line, and across the hall at Quill's door.</summary>
    public static IReadOnlyList<BenchView> SubwayViews { get; } =
    [
        new("ticket hall, from the street door", new N.Vector3(3f, 6.2f, 30f), -65f, 0f),
        new("first platform, end to end", new N.Vector3(3f, 1.7f, 4f), -90f, 0f),
        new("north line, end to end", new N.Vector3(3f, 1.2f, -1.8f), -90f, 0f),
        new("junction, north platform", new N.Vector3(85f, 1.7f, 5f), -85f, 0f),
        new("junction, south platform", new N.Vector3(121f, 1.7f, 15f), 85f, 0f),
        new("signal cabin, over the south platform", new N.Vector3(103f, 5.3f, 12f), 180f, -20f),
        new("south line, end to end", new N.Vector3(212f, 1.2f, 21.8f), 90f, 0f),
        new("lost station, corner to corner", new N.Vector3(165f, 1.7f, 9f), -108f, 3f),
        new("lost station, from the camp", new N.Vector3(209f, 1.7f, 32f), 70f, 3f),
        new("door hall", new N.Vector3(196f, 1.7f, 56f), 60f, 0f),
    ];

    /// <summary>The views measured in TRIAL (R47): the range from its counter and from behind the boards, the beams end to end, and Quill's office through the glass.</summary>
    public static IReadOnlyList<BenchView> TrialViews { get; } =
    [
        new("hall, from the start", new N.Vector3(5f, 1.7f, 7.4f), 0f, 0f),
        new("range, from the counter", new N.Vector3(8f, 1.7f, -2.4f), 0f, 0f),
        new("range, from the far end", new N.Vector3(9f, 1.7f, -26.6f), 180f, 0f),
        new("beams, end to end", new N.Vector3(12f, 1.7f, -31.4f), -90f, 0f),
        new("beams, from the button", new N.Vector3(37.4f, 1.7f, -33.4f), 80f, 0f),
        new("parlour, from the way in", new N.Vector3(41.4f, 1.7f, -27.4f), 150f, 0f),
        new("office, through the glass", new N.Vector3(13.6f, 1.7f, 3f), -90f, 0f),
        new("office, from inside", new N.Vector3(16.4f, 1.7f, 6.8f), -110f, 0f),
    ];

    /// <summary>The views measured in QUARRY (R48): the whole pit from the rim's corners and sides, across it from each bench, and up out of it from the floor.</summary>
    public static IReadOnlyList<BenchView> QuarryViews { get; } =
    [
        new("rim, south-west corner", new N.Vector3(4f, 25.7f, 126f), -50f, -14f),
        new("rim, north-east corner", new N.Vector3(156f, 25.7f, 4f), 130f, -14f),
        new("rim, south side", new N.Vector3(80f, 25.7f, 122f), 0f, -18f),
        new("high bench, west side", new N.Vector3(14f, 19.7f, 65f), -90f, -10f),
        new("middle bench, north side", new N.Vector3(80f, 13.7f, 30f), 180f, -4f),
        new("low bench, east side", new N.Vector3(120f, 7.7f, 65f), 90f, 0f),
        new("floor, looking up and out", new N.Vector3(110f, 1.7f, 80f), 55f, 14f),
    ];

    /// <summary>The views measured in MANSION (R49): the whole house from the rise, back over the gardens, and each floor along its longest line.</summary>
    public static IReadOnlyList<BenchView> MansionViews { get; } =
    [
        new("rise, over everything", new N.Vector3(22f, 7.7f, 93f), 0f, -6f),
        new("rise, from the west end", new N.Vector3(6f, 7.7f, 93f), -20f, -6f),
        new("gardens, from the balcony", new N.Vector3(22f, 5.7f, 33.2f), 180f, -6f),
        new("gardens, from the attic window", new N.Vector3(6.5f, 9.3f, 32.6f), 200f, -12f),
        new("foyer, from the landing", new N.Vector3(14f, 5.7f, 23.6f), -45f, -14f),
        new("foyer, from the front", new N.Vector3(22f, 1.7f, 5f), 180f, 6f),
        new("below, along the spine", new N.Vector3(15.5f, -2.3f, 30.6f), 0f, 0f),
        new("below, the long table", new N.Vector3(35.6f, -2.3f, 30.6f), 60f, -6f),
    ];

    /// <summary>The views measured in UNDERWORKS (R50): the caverns end to end, with their chasms in view, and the longest look through the rooms.</summary>
    public static IReadOnlyList<BenchView> UnderworksViews { get; } =
    [
        new("first cavern, from the entry", new N.Vector3(27f, -2.3f, 3f), -90f, 2f),
        new("first cavern, from the shelf", new N.Vector3(42f, 0f, -8f), -150f, -8f),
        new("growing room", new N.Vector3(61.4f, -2.4f, 28.6f), -75f, -5f),
        new("ravine, across", new N.Vector3(79f, -2.3f, 27f), -90f, 0f),
        new("pumps, from the slope", new N.Vector3(146f, -6.3f, 54f), 165f, 3f),
        new("great cavern, across", new N.Vector3(183f, -6.3f, 64f), -90f, 3f),
        new("great cavern, from the ledge", new N.Vector3(215f, -3.4f, 43f), 110f, -15f),
        new("arena, across", new N.Vector3(279f, -6.3f, 66f), -90f, 3f),
    ];

    /// <summary>The views measured in AIRPORT (R51): the halls end to end with everybody in them, the floor of belts, and the field.</summary>
    public static IReadOnlyList<BenchView> AirportViews { get; } =
    [
        new("check-in, from the doors", new N.Vector3(15f, 1.7f, 38.6f), 0f, 0f),
        new("customs, along the belt", new N.Vector3(31f, 1.7f, 26f), -90f, 0f),
        new("departures, west to east", new N.Vector3(51f, 1.7f, 26f), -90f, 2f),
        new("departures, east to west", new N.Vector3(99f, 1.7f, 25f), 90f, 2f),
        new("lounge, back to the hall", new N.Vector3(115f, 1.7f, 17f), 90f, 0f),
        new("baggage, from the stair", new N.Vector3(137f, -3.3f, 48f), -90f, 0f),
        new("apron, to the plane", new N.Vector3(206f, -3.3f, 50f), -130f, 2f),
        new("runway, down it", new N.Vector3(227f, -3.3f, 74f), 180f, 2f),
    ];

    /// <summary>The views measured in RETREAT (R53): the most trees at once, both ways over the ravine, the caves' water, the great fall and the long room.</summary>
    public static IReadOnlyList<BenchView> RetreatViews { get; } =
    [
        new("beach, back to the palms", new N.Vector3(6f, 2.3f, 42f), -90f, 0f),
        new("palms, up to the cabin", new N.Vector3(34f, 3.8f, 44f), -90f, 2f),
        new("glade, to the first fall", new N.Vector3(112f, 5.7f, 38f), -20f, 0f),
        new("cove, out to sea", new N.Vector3(160f, 5f, 34f), 180f, -4f),
        new("ravine, over the bridge", new N.Vector3(188f, 6.3f, 43f), -90f, 0f),
        new("cave, across the water", new N.Vector3(246f, 4.6f, 44f), -140f, 0f),
        new("great fall, from the path", new N.Vector3(334f, 3.7f, 44f), -90f, 6f),
        new("mess, from its door", new N.Vector3(377.8f, 3.7f, 44f), -90f, 0f),
        new("plant, from its door", new N.Vector3(400f, 3.7f, 45f), 30f, 0f),
        new("long room, from its door", new N.Vector3(412f, 3.7f, 44f), -90f, 0f),
    ];

    /// <summary>The views measured in PLANE (R52): the hold end to end, and the three bays from behind, with every seat and everybody in them.</summary>
    public static IReadOnlyList<BenchView> PlaneViews { get; } =
    [
        new("hold, from the ramp", new N.Vector3(9.6f, 1.7f, 0f), -90f, 0f),
        new("forward hold, from the waist", new N.Vector3(29.8f, 1.7f, -0.2f), -90f, 0f),
        new("cabin, from its door", new N.Vector3(42.4f, 5.7f, -2.2f), 135f, 0f),
        new("bay one, up the aisle", new N.Vector3(62.8f, 5.7f, -2.1f), -90f, 0f),
        new("bay two, up the aisle", new N.Vector3(85.8f, 5.7f, -2.1f), -90f, 0f),
        new("bay three, up the aisle", new N.Vector3(107.3f, 5.7f, 2.1f), -90f, 0f),
        new("bay three, back down it", new N.Vector3(125.4f, 5.7f, 0f), 90f, 0f),
        new("flight deck, out of the glass", new N.Vector3(130.8f, 5.7f, 0f), -90f, 0f),
    ];

    /// <summary>The views measured in ESCAPE (R54): the block with every cell open, each of the walls, the great hall, the chapel's machines, the shed and the road.</summary>
    public static IReadOnlyList<BenchView> EscapeViews { get; } =
    [
        new("block, end to end", new N.Vector3(1f, 1.7f, 12f), -90f, 0f),
        new("north wall, out of the door", new N.Vector3(54.6f, 5.7f, 7.2f), -90f, 0f),
        new("north wall, across the yard", new N.Vector3(75f, 5.7f, 7.2f), -150f, -6f),
        new("east wall, to the keep", new N.Vector3(97.6f, 5.7f, 34f), 80f, 2f),
        new("gallery, end to end", new N.Vector3(39.8f, 5.7f, 58f), 0f, 0f),
        new("great hall, from the stair", new N.Vector3(30f, 1.7f, 28f), 70f, 2f),
        new("chapel, from its door", new N.Vector3(0.6f, -2.3f, 50.5f), 90f, 0f),
        new("shed, from the stair", new N.Vector3(7.5f, -6.3f, 77.4f), 130f, -4f),
        new("road, from the forecourt", new N.Vector3(-22f, -6.4f, 86f), 90f, 0f),
    ];

    /// <summary>The views measured in FORTRESS (R55): each terrace both ways, the hall, the length of the house, and the laboratories.</summary>
    public static IReadOnlyList<BenchView> FortressViews { get; } =
    [
        new("landing, up the steps", new N.Vector3(20f, 1.7f, 119f), 0f, 4f),
        new("garden, to the wall", new N.Vector3(20f, 4.5f, 104f), 0f, 4f),
        new("gun courts, from the gate", new N.Vector3(36f, 7.3f, 79f), 60f, 0f),
        new("middle terrace, to the villa", new N.Vector3(6f, 10.1f, 57f), -50f, 6f),
        new("forecourt, down over all of it", new N.Vector3(20f, 12.9f, 30f), 180f, -14f),
        new("hall, from the doors", new N.Vector3(20f, 12.9f, 16f), 0f, 4f),
        new("library, end to end", new N.Vector3(30f, 12.9f, -10f), 90f, 0f),
        new("laboratory one", new N.Vector3(23f, -13.1f, -6f), 90f, 0f),
        new("main laboratory", new N.Vector3(-9.4f, -13.1f, -6f), 90f, 0f),
    ];

    /// <summary>The views measured in SURFACE (R56): the field from each side of it, the runway through the window, and the ice chamber.</summary>
    public static IReadOnlyList<BenchView> SurfaceViews { get; } =
    [
        new("the start, to the bunker", new N.Vector3(75f, 3.1f, 81f), 0f, 2f),
        new("the lake, to the south", new N.Vector3(75f, 1.7f, 44f), 180f, 0f),
        new("west outpost's door, over all of it", new N.Vector3(31.4f, 1.7f, 55f), -90f, 0f),
        new("east outpost's door, over all of it", new N.Vector3(118.6f, 1.7f, 55f), 90f, 0f),
        new("the great doors, back down", new N.Vector3(75f, 1.7f, -40f), 180f, 2f),
        new("from the air, coming in", new N.Vector3(60f, 14f, 100f), -20f, -12f),
        new("the runway, through the window", new N.Vector3(148f, 1.7f, 51f), -90f, -6f),
        new("the ice chamber", new N.Vector3(77f, -1.1f, 114.6f), -100f, 0f),
    ];

    /// <summary>The views measured in HAVEN (R57): across the well from every side and height, a missile from its hatch, and the airfield. Measure it wrecked as well (<c>--worked</c>).</summary>
    public static IReadOnlyList<BenchView> HavenViews { get; } =
    [
        new("the top, over the well", new N.Vector3(11f, 1.7f, -11f), 135f, -35f),
        new("across the well, from the east", new N.Vector3(11.4f, -5.3f, 9f), 60f, -15f),
        new("across the well, from the south", new N.Vector3(-9f, -12.3f, 11.4f), -30f, 0f),
        new("across the well, from the west", new N.Vector3(-11.4f, -19.3f, -9f), -130f, 10f),
        new("the lowest chamber, up", new N.Vector3(10.5f, -26.3f, -9.75f), 130f, 30f),
        new("the lowest chamber, level", new N.Vector3(10.5f, -26.3f, -9.75f), 130f, 0f),
        new("the third missile, up", new N.Vector3(0f, -26.3f, -40.6f), 0f, 36f),
        new("the airfield", new N.Vector3(31f, 1.7f, -12f), -90f, 0f),
    ];

    /// <summary>RESCUE: the court end to end, the castle from the nest, the cells from the gantry, and the snow from the last window.</summary>
    public static IReadOnlyList<BenchView> RescueViews { get; } =
    [
        new("the court, from the lobby", new N.Vector3(-22f, 1.65f, 9f), 0f, -4f),
        new("the court, from the tower", new N.Vector3(-7f, 1.65f, 3f), 80f, -4f),
        new("the cells, from the gantry", new N.Vector3(14f, 5.55f, 15.6f), 0f, -40f),
        new("the walls, from the nest", new N.Vector3(57.5f, 14.65f, 32f), -90f, -10f),
        new("the trophies", new N.Vector3(48f, 14.65f, 42f), 90f, 0f),
        new("the snow, from the last window", new N.Vector3(-25.2f, 14.65f, 63f), 90f, -12f),
    ];

    /// <summary>CARRIER (R66): the computers, whose lights are the likeliest to be put out, the quarters, the engine hall, and the deck both ways. Measure the lights with <c>--bench-lights --bench-seconds 25</c>.</summary>
    public static IReadOnlyList<BenchView> CarrierViews { get; } =
    [
        new("computers, between the racks", new N.Vector3(-9.6f, -2.3f, -149f), 180f, 0f),
        new("mess, from its door", new N.Vector3(2.6f, -2.3f, -188f), -90f, 0f),
        new("engine hall, from the landing", new N.Vector3(0f, -2.3f, -229f), 180f, -15f),
        new("deck, from the tower aft", new N.Vector3(9f, 1.7f, -112f), 170f, 0f),
        new("deck, from the doors forward", new N.Vector3(0f, 1.7f, -6f), 0f, 0f),
    ];

    /// <summary>FACTORY (R67): the two big halls with their people and machines, the tunnel between them, and the apron with the jet and the mountains.</summary>
    public static IReadOnlyList<BenchView> FactoryViews { get; } =
    [
        new("machining, from the loading end", new N.Vector3(10f, 1.65f, -18f), 20f, 0f),
        new("machining, from the far corner", new N.Vector3(-15.6f, 1.65f, -50f), -150f, 0f),
        new("the tunnel", new N.Vector3(-12f, 1.4f, -60.5f), 0f, 0f),
        new("assembly, over the ring", new N.Vector3(18.4f, 1.65f, -83.4f), 40f, 4f),
        new("the apron, from the doors", new N.Vector3(4f, 1.65f, 1f), 180f, 0f),
    ];

    /// <summary>COMMAND (R69): the class from the far side of its hall, the offices, the squads through the glass, the racks and the mainframe.</summary>
    public static IReadOnlyList<BenchView> CommandViews { get; } =
    [
        new("the hall, from the far side", new N.Vector3(24f, 1.65f, -40f), 60f, 0f),
        new("the offices, from the school", new N.Vector3(24f, 1.65f, -64f), -50f, 0f),
        new("the squads, from the gallery", new N.Vector3(58f, 1.65f, -79f), -145f, -3f),
        new("the racks", new N.Vector3(58.3f, 1.65f, -41f), 190f, 0f),
        new("the mainframe", new N.Vector3(54f, 1.65f, -8f), -40f, 0f),
    ];

    /// <summary>The views to measure in a bay.</summary>
    public static IReadOnlyList<BenchView> ViewsOf(string? bay) =>
        bay == SilverSight.Sim.Levels.Command.Bay ? CommandViews : bay == SilverSight.Sim.Levels.Factory.Bay ? FactoryViews : bay == SilverSight.Sim.Levels.Carrier.Bay ? CarrierViews : bay == SilverSight.Sim.Levels.Streets.Bay ? StreetsViews : bay == SilverSight.Sim.Levels.Raid.Bay ? RaidViews : bay == SilverSight.Sim.Levels.BlackoutBay.Bay ? BlackoutViews : bay == SilverSight.Sim.Levels.Chambers.Bay ? ChambersViews : bay == SilverSight.Sim.Levels.Subway.Bay ? SubwayViews : bay == SilverSight.Sim.Levels.Trial.Bay ? TrialViews : bay == SilverSight.Sim.Levels.Quarry.Bay ? QuarryViews : bay == SilverSight.Sim.Levels.Mansion.Bay ? MansionViews : bay == SilverSight.Sim.Levels.Underworks.Bay ? UnderworksViews : bay == SilverSight.Sim.Levels.Airport.Bay ? AirportViews : bay == SilverSight.Sim.Levels.Plane.Bay ? PlaneViews : bay == SilverSight.Sim.Levels.Retreat.Bay ? RetreatViews : bay == SilverSight.Sim.Levels.Escape.Bay ? EscapeViews : bay == SilverSight.Sim.Levels.Fortress.Bay ? FortressViews : bay == SilverSight.Sim.Levels.Surface.Bay ? SurfaceViews : bay == SilverSight.Sim.Levels.Haven.Bay ? HavenViews : bay == SilverSight.Sim.Levels.Rescue.Bay ? RescueViews : RigViews;

    private readonly IReadOnlyList<BenchView> _views;
    private readonly List<BenchFrame>[] _frames;
    private readonly double _secondsEach;
    private double _inView;
    private int _framesInView;

    /// <summary>Starts a run over some views.</summary>
    /// <param name="views">Where to measure from.</param>
    /// <param name="secondsEach">Seconds to spend at each.</param>
    public BenchRun(IReadOnlyList<BenchView> views, double secondsEach)
    {
        _views = views;
        _secondsEach = Math.Max(0.1, secondsEach);
        _frames = new List<BenchFrame>[views.Count];
        for (int i = 0; i < _frames.Length; i++)
        {
            _frames[i] = new List<BenchFrame>(4096);
        }
    }

    /// <summary>Which view the camera should be at now.</summary>
    public int ViewIndex { get; private set; }

    /// <summary>The view the camera should be at now.</summary>
    public BenchView View => _views[Math.Min(ViewIndex, _views.Count - 1)];

    /// <summary>Frames measured so far at the view the camera is at.</summary>
    public int FramesMeasured => Finished ? 0 : _frames[ViewIndex].Count;

    /// <summary>True once every view has had its time.</summary>
    public bool Finished => ViewIndex >= _views.Count;

    /// <summary>Notes a frame. The first few at each view are thrown away. Moves on when the view's time is up.</summary>
    public void Add(in BenchFrame frame)
    {
        if (Finished)
        {
            return;
        }

        if (++_framesInView > WarmUpFrames)
        {
            _frames[ViewIndex].Add(frame);
            _inView += frame.FrameMilliseconds / 1000.0;
        }

        if (_inView >= _secondsEach)
        {
            ViewIndex++;
            _inView = 0;
            _framesInView = 0;
        }
    }

    /// <summary>The value below which a share of the samples fall: 0.5 is the median, 0.99 all but the worst in a hundred.</summary>
    public static double Percentile(IReadOnlyList<double> sorted, double share)
    {
        if (sorted.Count == 0)
        {
            return 0;
        }

        double at = Math.Clamp(share, 0, 1) * (sorted.Count - 1);
        int below = (int)Math.Floor(at);
        int above = Math.Min(sorted.Count - 1, below + 1);
        return sorted[below] + (sorted[above] - sorted[below]) * (at - below);
    }

    /// <summary>How many frames were late, and how long after the view was come to the first few were: what they were late for can be told from that.</summary>
    private static string LateIn(List<BenchFrame> frames)
    {
        const int shown = 12;
        List<string> when = [];
        double at = 0;
        foreach (BenchFrame frame in frames)
        {
            at += frame.FrameMilliseconds / 1000.0;
            if (frame.FrameMilliseconds > LateShare * 1000.0 / TargetFramesPerSecond)
            {
                when.Add(at.ToString("0.0", CultureInfo.InvariantCulture));
            }
        }

        return when.Count == 0 ? "   0" : $"{when.Count,4}, at {string.Join(" ", when.Take(shown))} s";
    }

    /// <summary>
    /// The report: a line of numbers for each view, and whether the whole run held its frame rate and kept
    /// to the triangle budgets.
    /// </summary>
    /// <param name="machine">A line saying what it was measured on.</param>
    public string Report(string machine)
    {
        CultureInfo plain = CultureInfo.InvariantCulture;
        StringBuilder text = new();
        text.AppendLine("SilverSight bench");
        text.AppendLine(machine);
        text.AppendLine(plain, $"Budget: {1000.0 / TargetFramesPerSecond:0.0} ms a frame ({TargetFramesPerSecond:0} a second); {ShapeBudget} shape and {FlatBudget} flat triangles.");
        text.AppendLine("Frame times are with nothing limiting the rate. p99 is the frame that all but one in a hundred beat; late is how many were over the budget by a quarter or more.");
        text.AppendLine();
        text.AppendLine("view                              frames   mean    p50    p95    p99  worst    fps | update   draw | shapes   flat  draws | bytes/frame | late");

        bool held = true, inBudget = true;
        for (int i = 0; i < _views.Count; i++)
        {
            List<BenchFrame> frames = _frames[i];
            if (frames.Count == 0)
            {
                text.AppendLine(plain, $"{_views[i].Name,-32} not measured");
                held = false;
                continue;
            }

            List<double> times = [.. frames.Select(frame => frame.FrameMilliseconds).Order()];
            double mean = times.Average();
            double p99 = Percentile(times, 0.99);
            int shapes = frames.Max(frame => frame.Triangles - frame.FlatTriangles);
            int flat = frames.Max(frame => frame.FlatTriangles);
            held &= p99 <= 1000.0 / TargetFramesPerSecond;
            inBudget &= shapes <= ShapeBudget && flat <= FlatBudget;
            text.AppendLine(
                plain,
                $"{_views[i].Name,-32} {frames.Count,7} {mean,6:0.00} {Percentile(times, 0.5),6:0.00} {Percentile(times, 0.95),6:0.00} {p99,6:0.00} {times[^1],6:0.00} {1000.0 / mean,6:0} | "
                + $"{frames.Average(frame => frame.UpdateMilliseconds),6:0.00} {frames.Average(frame => frame.DrawMilliseconds),6:0.00} | "
                + $"{shapes,6} {flat,6} {frames.Max(frame => frame.DrawCalls),6} | {frames.Average(frame => (double)frame.Bytes),8:0}    | {LateIn(frames)}");
        }

        text.AppendLine();
        text.AppendLine(held ? "HELD: every view's p99 frame is inside a sixtieth of a second." : "NOT HELD: some view's p99 frame is over a sixtieth of a second.");
        text.AppendLine(inBudget ? "IN BUDGET: every view is inside both triangle budgets." : "OVER BUDGET: some view is over a triangle budget.");
        return text.ToString();
    }
}
