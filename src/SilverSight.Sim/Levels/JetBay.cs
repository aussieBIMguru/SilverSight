using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The test bay for CARRIER's take-off (R66): a flight deck at sea at night, and the jet standing at one end of it. Nobody else is
/// aboard. The deck is as long and as high over the water as the mission's is meant to be, so that what is right here is right there.
/// </summary>
/// <remarks>X runs east, Z south. The bow is to the north, at −Z, and the jet faces it. The island is to the east.</remarks>
public static class JetBay
{
    /// <summary>The bay name that asks for it, and the pad it starts at.</summary>
    public const string Bay = "jet", StartPad = "bay.jet";

    /// <summary>The deck, and the box the jet is drawn in place of.</summary>
    public const string Deck = "deck", Hull = "jet.hull";

    /// <summary>The deck's stern and bow, half its width, where the jet's middle stands, and the water's height under it, in metres. First guesses.</summary>
    public const float Stern = 24f, Bow = -250f, HalfWide = 17f, StandsAt = 10f, SeaY = -18f;

    private static readonly Vector3 Overhead = new(0.02f, 0.03f, 0.06f), Horizon = new(0.11f, 0.15f, 0.23f);
    private static readonly Vector3 Night = new(0.34f, 0.37f, 0.46f), Flood = new(1.2f, 1.1f, 0.85f), Red = new(1.3f, 0.2f, 0.12f);

    /// <summary>Builds the bay. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new("jet-bay");
        string deck = b.Box(Deck, -HalfWide, Bow, HalfWide, Stern, 0f, 40f, new RoomLook("plane_skin", "tarmac", "plane_skin"), room => room with
        {
            OpenSky = true, SeenFromAbove = true, Ambient = Night, Fog = new FogDef(Horizon, 60f, 380f), LightCell = 4f, TextureMetres = 4f,

            // Nets, not rails: nothing is to be seen standing across the end of a runway. What stops a body is there all the same.
            RailEdges = [LevelBuilder.North, LevelBuilder.East, LevelBuilder.South, LevelBuilder.West], RailHeight = 1.1f, RailTexture = "clear",
        });
        b.Pad(StartPad, deck, new Vector3(-9f, 0f, StandsAt - 15f), -147f);

        // The box is the jet's body, not its wings: they are overhead for anybody on foot.
        b.Prop(Hull, deck, new Vector3(-1.5f, 0f, StandsAt - 7.5f), new Vector3(1.5f, 2.2f, StandsAt + 7.5f), "gun_black");
        Markings(b, deck);
        Lights(b, deck);
        Island(b, deck);
        b.Mission = new MissionDef("JET")
        {
            Loadout = [new LoadoutItem("lullaby")],
            Objectives = [new ObjectiveDef("jet", ObjectiveKind.Board, "Take the jet")],
            Jet = new JetDef(Hull, StandsAt - Bow),
        };

        problems = b.Problems;
        LevelDef built = b.Build();
        return built with { Sky = new SkyDef(Overhead, Horizon, SeaY, "sea_storm", built.Sky.SkyTexture) { SeaFlow = new Vector2(0.3f, 1.6f) } };
    }

    /// <summary>What is painted on the deck: a broken line down the middle, one down each side, and bars that close up towards the edge.</summary>
    private static void Markings(LevelBuilder b, string deck)
    {
        const float high = 0.012f;
        for (float z = StandsAt - 14f; z > Bow + 44f; z -= 12f)
        {
            b.Scenery($"line.{z:0}", deck, new Vector3(-0.22f, 0f, z - 6f), new Vector3(0.22f, high, z), "runway_paint");
        }

        foreach (float x in (float[])[-10.5f, 10.5f])
        {
            b.Scenery($"side.{x:0}", deck, new Vector3(x - 0.14f, 0f, Bow + 1f), new Vector3(x + 0.14f, high, Stern - 4f), "runway_paint");
        }

        for (int i = 0; i < 5; i++)
        {
            float z = Bow + 2f + i * i * 2.2f;
            b.Scenery($"bar.{i}", deck, new Vector3(-9f, 0f, z), new Vector3(9f, high, z + 0.9f), "hazard_stripes");
        }
    }

    /// <summary>Lights let into the deck down both sides, red along the edge; and a few lamps that light it.</summary>
    private static void Lights(LevelBuilder b, string deck)
    {
        int at = 0;
        for (float z = Stern - 6f; z > Bow + 30f; z -= 11f, at++)
        {
            foreach (float x in (float[])[-10.5f, 10.5f])
            {
                b.Scenery($"light.{at}.{x:0}", deck, new Vector3(x - 0.14f, 0f, z - 0.14f), new Vector3(x + 0.14f, 0.1f, z + 0.14f), "lamp_white_glow");
            }
        }

        for (int i = 0; i <= 14; i++)
        {
            float x = -10.5f + i * 1.5f;
            b.Scenery($"edge.{i}", deck, new Vector3(x - 0.16f, 0f, Bow + 0.3f), new Vector3(x + 0.16f, 0.12f, Bow + 0.62f), "lamp_red_glow");
        }

        foreach (float z in (float[])[14f, -30f, -75f, -120f, -165f])
        {
            b.BareLamp($"flood.{z:0}", deck, new Vector3(12f, 9f, z), Flood, 26f);
        }

        b.BareLamp("edge.red", deck, new Vector3(0f, 2f, Bow + 6f), Red, 14f);
    }

    /// <summary>The ship's island, off the side of the deck that can be walked on: a tower with a lit bridge and a mast.</summary>
    private static void Island(LevelBuilder b, string deck)
    {
        const float x0 = HalfWide + 0.6f;
        void Block(string id, float x, float y0, float z0, float wide, float y1, float z1, string texture, float metres = 3f) =>
            b.Scenery("island." + id, deck, new Vector3(x, y0, z0), new Vector3(x + wide, y1, z1), texture, metres);

        Block("base", x0, -6f, -52f, 9f, 9f, -18f, "plane_skin");
        Block("mid", x0 + 0.8f, 9f, -48f, 7f, 14f, -26f, "plane_skin");
        Block("bridge", x0 + 0.4f, 14f, -47f, 7.8f, 17f, -32f, "plane_skin");
        Block("glass", x0 + 0.3f, 15f, -47.1f, 8f, 16.2f, -31.9f, "wheelhouse_glow", 2f);
        Block("mast", x0 + 4f, 17f, -40.5f, 0.6f, 29f, -39.9f, "gun_steel");
        Block("yard", x0 + 1.6f, 23f, -40.4f, 5.4f, 23.4f, -40f, "gun_steel");
        Block("beacon", x0 + 4.05f, 29f, -40.4f, 0.5f, 29.5f, -39.95f, "lamp_red_glow");
        for (int i = 0; i < 6; i++)
        {
            Block($"lamp.{i}", x0 - 0.08f, 5f, -49.4f + i * 5.6f, 0.1f, 5.5f, -48.6f + i * 5.6f, "lamp_glow");
        }
    }
}
