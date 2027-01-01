using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>The scenes the acts end with, in the order they are shown: Act One's three (STORY §5), and Act Two's five.</summary>
public enum EndingScene
{
    /// <summary>A boat at dawn, the volcano behind.</summary>
    Escape,
    /// <summary>Hask in Ellery's old chair.</summary>
    Office,
    /// <summary>Shadowed figures at a long table.</summary>
    Room,

    // Act Two's (R59; ACT2_STORY §5).

    /// <summary>The news, and the councillor at the World Council.</summary>
    News,
    /// <summary>Pemberton's new arm.</summary>
    Workshop,
    /// <summary>Hask, and a card with one letter struck out.</summary>
    Promotion,
    /// <summary>Sparrow and Eagle shake hands.</summary>
    Handshake,
    /// <summary>The same long table, and he leans into the light.</summary>
    Table,
}

/// <summary>What the player did that the ending shows (STORY §5, "One ending, with details that change").</summary>
/// <param name="ElleryAlive">Ellery was taken alive on the mountain.</param>
/// <param name="CorvaneSpared">Corvane was let go after the duel.</param>
/// <param name="AllEvidence">All sixteen pieces of hidden evidence are on file.</param>
public readonly record struct EndingFacts(bool ElleryAlive, bool CorvaneSpared, bool AllEvidence);

/// <summary>
/// The ending (R36; STORY §5): three small sets, each a level like any other, looked at by a camera that
/// is moved for it and played by nobody. A boat on the sea at dawn with the volcano astern; the Chief's
/// office with Hask behind her desk, and a plain room down the corridor; and a long table in the dark.
/// What the player did changes what stands in them (<see cref="EndingFacts"/>), and only that.
/// </summary>
/// <remarks>The office is in <c>Ending.Office.cs</c> and the room in <c>Ending.Room.cs</c>; Act Two's are in <c>Ending.News.cs</c>, its film in <c>Ending.Film.cs</c>, and the rest in <c>Ending.ActTwo.cs</c>.</remarks>
public static partial class Ending
{
    /// <summary>The bays the three scenes are built for, before anything the player did is added (<see cref="BayOf"/>).</summary>
    public const string EscapeBay = "ending.escape", OfficeBay = "ending.office", RoomBay = "ending.room";

    private const string ElleryMark = "+ellery", CorvaneMark = "+corvane", EvidenceMark = "+evidence";

    /// <summary>Facings, in degrees: 0 faces −Z, positive turns left.</summary>
    private const float FaceNorth = 0f, FaceWest = 90f, FaceSouth = 180f, FaceEast = 270f;

    /// <summary>An act's scenes, in the order they are shown.</summary>
    /// <param name="act">The act, from 1.</param>
    public static IReadOnlyList<EndingScene> ScenesOf(int act) => act switch { 1 => ActOneScenes, 2 => ActTwoScenes, _ => [] };

    /// <summary>The act a scene ends.</summary>
    public static int ActOf(EndingScene scene) => scene >= EndingScene.News ? 2 : 1;

    private static readonly EndingScene[] ActOneScenes = [EndingScene.Escape, EndingScene.Office, EndingScene.Room],
        ActTwoScenes = [EndingScene.News, EndingScene.Workshop, EndingScene.Promotion, EndingScene.Handshake, EndingScene.Table];

    /// <summary>A scene's name in a bay and on the command line: "ending.escape".</summary>
    public static string NameOf(EndingScene scene) => "ending." + scene.ToString().ToLowerInvariant();

    /// <summary>The bay a scene is built for with what the player did: its name, and a mark for each thing done.</summary>
    public static string BayOf(EndingScene scene, EndingFacts facts) =>
        NameOf(scene) + (facts.ElleryAlive ? ElleryMark : string.Empty) + (facts.CorvaneSpared ? CorvaneMark : string.Empty) + (facts.AllEvidence ? EvidenceMark : string.Empty);

    /// <summary>Reads a bay's name back into its scene and what the player did. False for any other bay.</summary>
    public static bool TryParse(string? bay, out EndingScene scene, out EndingFacts facts)
    {
        scene = default;
        facts = default;
        if (bay is null)
        {
            return false;
        }

        string[] parts = bay.Split('+');
        int found = Array.FindIndex(Enum.GetValues<EndingScene>(), one => NameOf(one) == parts[0]);
        if (found < 0)
        {
            return false;
        }

        scene = (EndingScene)found;
        facts = new EndingFacts(bay.Contains(ElleryMark, StringComparison.Ordinal), bay.Contains(CorvaneMark, StringComparison.Ordinal), bay.Contains(EvidenceMark, StringComparison.Ordinal));
        return true;
    }

    /// <summary>Builds a scene's set as it stands after what the player did.</summary>
    /// <param name="scene">Which scene.</param>
    /// <param name="facts">What the player did.</param>
    /// <param name="problems">What the builder could not do.</param>
    public static LevelDef Build(EndingScene scene, EndingFacts facts, out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new(NameOf(scene).Replace('.', '_'));
        string bay = BayOf(scene, facts);
        LevelDef built;
        switch (scene)
        {
            case EndingScene.Escape:
                BuildEscape(b, bay);
                built = b.Build() with
                {
                    // Dawn over open water: the sea runs astern, since it is the boat that is going.
                    Sky = new SkyDef(DawnZenith, DawnHorizon, SeaY, "sea", "sky") { SeaFlow = new Vector2(-BoatSpeed, 0.2f), SeaTint = new Vector3(0.86f, 0.66f, 0.56f) },
                };
                break;

            case EndingScene.Office:
                BuildOffice(b, bay, facts);
                built = b.Build();
                break;

            case EndingScene.News:
                BuildNews(b, bay, facts);
                built = b.Build() with { Film = NewsFilm(facts) };
                break;

            case EndingScene.Workshop:
                BuildWorkshop(b, bay);
                built = b.Build();
                break;

            case EndingScene.Promotion:
                BuildPromotion(b, bay);
                built = b.Build();
                break;

            case EndingScene.Handshake:
                BuildHandshake(b, bay);
                built = b.Build();
                break;

            case EndingScene.Table:
                BuildTable(b, bay, facts);
                built = b.Build();
                break;

            default:
                BuildRoom(b, bay, facts);
                built = b.Build();
                break;
        }

        problems = b.Problems;
        return built;
    }

    /// <summary>Builds a scene's set, with no word of what the builder could not do.</summary>
    public static LevelDef Build(EndingScene scene, EndingFacts facts) => Build(scene, facts, out _);

    // ---- The escape -------------------------------------------------------------------------------

    /// <summary>The boat's deck: the one room of the first scene.</summary>
    public const string Deck = "boat.deck";

    /// <summary>What the ids of the volcano's pieces begin with: the camera's script draws them further astern as the boat goes.</summary>
    public const string VolcanoPrefix = "volcano.";

    /// <summary>How fast the boat is going, in metres a second: the sea runs astern at this, and the volcano falls behind at it. A first guess.</summary>
    public const float BoatSpeed = 3.2f;

    /// <summary>The height of the sea, with the deck at 0.</summary>
    public const float SeaY = -0.8f;

    /// <summary>Where Sparrow stands, at the wheel: the eye of the first scene. The bow is to the east (+X) and the volcano astern.</summary>
    public static readonly Vector3 Helm = new(4.55f, 1.62f, 0f);

    /// <summary>Where the volcano's top is as the scene starts: what the first look is at.</summary>
    public static readonly Vector3 VolcanoTop = new(-200f, 72f, 6f);

    private static readonly Vector3 DawnZenith = new(0.22f, 0.27f, 0.44f), DawnHorizon = new(0.98f, 0.66f, 0.44f);

    /// <summary>
    /// A boat under way at dawn: an open deck with the wheel forward, the sea all round, the sun coming up
    /// ahead and the volcano astern with its top alight.
    /// </summary>
    private static void BuildEscape(LevelBuilder b, string bay)
    {
        RoomLook look = new("ship_hull", "floor_planks", "ship_hull");
        string deck = b.Box(Deck, 0f, -1.6f, 8f, 1.6f, 0f, 1f, look, room => room with
        {
            OpenSky = true, Ambient = new Vector3(0.62f, 0.52f, 0.46f), Fog = new FogDef(DawnHorizon * 0.86f, 70f, 520f), LightCell = 2f, TextureMetres = 2f,
            RailEdges = [LevelBuilder.North, LevelBuilder.East, LevelBuilder.South, LevelBuilder.West], RailHeight = 0.75f, RailTexture = "ship_hull",
        });
        b.Pad("bay." + bay, deck, Helm with { Y = 0f }, FaceWest);

        // Her hull under the rail, the wheel on its stand with a screen over it, and what lies about aft.
        b.Scenery("boat.hull", deck, new Vector3(-0.2f, SeaY - 0.4f, -1.75f), new Vector3(8.6f, -0.02f, 1.75f), "ship_hull", 2f);
        b.Prop("boat.stand", deck, new Vector3(5.25f, 0f, -0.75f), new Vector3(5.7f, 1.02f, 0.75f), "ship_house", 1.1f);
        Fitted(b, deck, "boat.wheel", new Vector3(5.18f, 0.66f, -0.3f), new Vector3(5.24f, 1.26f, 0.3f), "ship_wheel");
        Fitted(b, deck, "boat.dials", new Vector3(5.27f, 1.02f, -0.62f), new Vector3(5.66f, 1.06f, -0.22f), "console");
        b.Prop("boat.post.n", deck, new Vector3(5.62f, 1.02f, -0.75f), new Vector3(5.7f, 1.95f, -0.67f), "gun_black", 1f);
        b.Prop("boat.post.s", deck, new Vector3(5.62f, 1.02f, 0.67f), new Vector3(5.7f, 1.95f, 0.75f), "gun_black", 1f);
        b.Prop("boat.screen.top", deck, new Vector3(5.6f, 1.95f, -0.78f), new Vector3(5.72f, 2.02f, 0.78f), "gun_black", 1f);
        b.Crate("boat.box", deck, new Vector3(0.5f, 0f, -1.3f), new Vector3(1.2f, 0.55f, -0.6f), 12f);
        Fitted(b, deck, "boat.belt", new Vector3(0.03f, 0.1f, 0.5f), new Vector3(0.09f, 0.7f, 1.1f), "lifebelt");
        b.Prop("boat.bitt.n", deck, new Vector3(7.3f, 0f, -0.9f), new Vector3(7.55f, 0.4f, -0.65f), "gun_black", 1f);
        b.Prop("boat.bitt.s", deck, new Vector3(7.3f, 0f, 0.65f), new Vector3(7.55f, 0.4f, 0.9f), "gun_black", 1f);

        // The volcano astern: an island that climbs in steps to a crater, each step set a little askew so
        // it is rock and not a staircase, with the fire in its top and what it throws up.
        Vector3 at = VolcanoTop with { Y = 0f };
        const int steps = 20;
        for (int i = 0; i < steps; i++)
        {
            // Steep at the top and spreading at the foot, as a cone of ash lies.
            float low = i / (float)steps, wide = 26f + 170f * MathF.Pow(1f - low, 2.1f);
            float askew = VolcanoAskew[i % VolcanoAskew.Length];
            float y0 = i == 0 ? SeaY - 2f : low * VolcanoTop.Y, y1 = (i + 1f) / steps * VolcanoTop.Y;
            Volcano(b, deck, $"step.{i + 1}", at + new Vector3(-0.1f * wide, 0f, askew * 0.003f * wide), wide * 0.8f, wide, y0, y1, i < 2 ? "black_sand" : "lava_rock", askew * 0.6f);
        }

        // An older, smaller hill on its shoulder, so the two sides of it are not alike.
        for (int i = 0; i < 6; i++)
        {
            float wide = 24f + 52f * MathF.Pow(1f - i / 6f, 1.7f);
            Volcano(b, deck, $"hill.{i + 1}", at + new Vector3(4f, 0f, -58f), wide, wide, i * 3.6f, (i + 1) * 3.6f, "cave_rock", -VolcanoAskew[i]);
        }

        // The fire in its top, one stream of it down the side that faces the boat, and the smoke.
        Volcano(b, deck, "fire", at, 19f, 21f, VolcanoTop.Y - 1f, VolcanoTop.Y + 1.6f, "flame_glow", 8f);
        for (int i = 0; i < 9; i++)
        {
            float y = VolcanoTop.Y - 3.5f * i, low = 1f - 3.5f * (i + 1) / VolcanoTop.Y, wide = 26f + 170f * MathF.Pow(1f - low, 2.1f);
            Volcano(b, deck, $"stream.{i + 1}", at + new Vector3(0.3f * wide + 0.6f, 0f, 3f + VolcanoAskew[i] * 0.16f), 3f, 3.4f - 0.2f * i, y - 3.6f, y, "flame_glow", VolcanoAskew[i]);
        }

        for (int i = 0; i < 9; i++)
        {
            float size = 13f + 3.4f * i;
            Volcano(b, deck, $"smoke.{i + 1}", at + new Vector3(0.4f * i, 0f, 0.55f * i * i), size, size * 1.15f, VolcanoTop.Y + 2f + 7f * i, VolcanoTop.Y + 12f + 7.6f * i, "cloth_grey", 23f * i);
        }

        // The sun, just clear of the sea, dead ahead.
        b.Scenery("sun", deck, new Vector3(250f, 0.5f, -14f), new Vector3(250.5f, 28.5f, 14f), "sun_glow", 28f);
    }

    /// <summary>How far each step of the volcano is turned, in degrees, and so how far it is out of line with the one under it.</summary>
    private static readonly float[] VolcanoAskew = [7f, -11f, 4f, 13f, -6f, -14f, 9f, 2f, -9f, 12f, -3f];

    /// <summary>One step of the volcano: a block of rock about a middle, turned so it is tiled and drawn by itself.</summary>
    private static void Volcano(LevelBuilder b, string room, string name, Vector3 middle, float deep, float wide, float y0, float y1, string texture, float yawDegrees) =>
        b.Scenery(VolcanoPrefix + name, room, new Vector3(middle.X - deep / 2f, y0, middle.Z - wide / 2f), new Vector3(middle.X + deep / 2f, y1, middle.Z + wide / 2f), texture, 24f, yawDegrees == 0f ? 1f : yawDegrees);

    // ---- Shared furniture -------------------------------------------------------------------------

    /// <summary>The height of a desk's or a table's top in the ending's sets: where a seated figure's forearms lie level.</summary>
    public const float TableY = 0.79f;

    /// <summary>A chair: a seat, and a back on the side away from the way its sitter faces.</summary>
    private static void Chair(LevelBuilder b, string room, string id, float x, float z, float facing, string texture, float back = 1.05f)
    {
        b.Prop(id + ".seat", room, new Vector3(x - 0.25f, 0f, z - 0.25f), new Vector3(x + 0.25f, 0.45f, z + 0.25f), texture, 1f);
        (float dx, float dz) = facing switch { FaceNorth => (0f, 1f), FaceSouth => (0f, -1f), FaceWest => (1f, 0f), _ => (-1f, 0f) };
        Vector3 middle = new(x + dx * 0.3f, 0f, z + dz * 0.3f);
        Vector3 half = dx != 0f ? new Vector3(0.05f, 0f, 0.27f) : new Vector3(0.27f, 0f, 0.05f);
        b.Prop(id + ".back", room, middle - half, middle + half + new Vector3(0f, back, 0f), texture, 1f);
    }

    /// <summary>A desk or a table: a top on four legs, so knees go under it.</summary>
    private static void Table(LevelBuilder b, string room, string id, float x0, float z0, float x1, float z1, string texture)
    {
        b.Prop(id + ".top", room, new Vector3(x0, TableY - 0.06f, z0), new Vector3(x1, TableY, z1), texture, 1.4f);
        int leg = 0;
        foreach ((float x, float z) in ((float, float)[])[(x0 + 0.06f, z0 + 0.06f), (x1 - 0.14f, z0 + 0.06f), (x0 + 0.06f, z1 - 0.14f), (x1 - 0.14f, z1 - 0.14f)])
        {
            b.Prop($"{id}.leg.{++leg}", room, new Vector3(x, 0f, z), new Vector3(x + 0.08f, TableY - 0.06f, z + 0.08f), texture, 1f);
        }
    }

    /// <summary>
    /// Something flat that wears one whole picture on its face: a door, a painting, the wheel. Turned by
    /// a hair, which is what has a texture fitted to a face.
    /// </summary>
    private static void Fitted(LevelBuilder b, string room, string id, Vector3 min, Vector3 max, string texture) =>
        b.Scenery(id, room, min, max, texture, MathF.Max(max.X - min.X, MathF.Max(max.Y - min.Y, max.Z - min.Z)), 0.3f);

    /// <summary>
    /// Something small that lies on a table and shows its whole picture on its top: a card, a file, a
    /// stamp's mark. It is turned a little, as paper put down by hand is, which also has it drawn by
    /// itself with its texture fitted once to each face.
    /// </summary>
    private static void Lies(LevelBuilder b, string room, string id, float x, float z, float width, float depth, float y, string texture, float yawDegrees, float thick = 0.012f) =>
        b.Scenery(id, room, new Vector3(x - width / 2f, y, z - depth / 2f), new Vector3(x + width / 2f, y + thick, z + depth / 2f), texture, MathF.Max(width, depth), yawDegrees == 0f ? 0.5f : yawDegrees);
}
