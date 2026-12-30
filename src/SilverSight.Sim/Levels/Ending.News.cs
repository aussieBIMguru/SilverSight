using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// Act Two's ending begins on the news (R59; ACT2_STORY §5): somebody at a desk, and then the hall of the United Nations, where a man who was
// among CHAMBERS' hostages speaks for the world. The pictures beside him are a film of real sets (Ending.Film.cs).
public static partial class Ending
{
    /// <summary>The studio the news is read in, and the hall it goes over to.</summary>
    public const string Studio = "news.studio", NewsHall = "news.hall";

    /// <summary>Who reads it, and who speaks: the grey-haired head of the Meridian, whom the world knows by his office.</summary>
    public const string Reader = "news.reader", Councillor = "news.councillor";

    /// <summary>Where the reader sits; and where he stands, behind the rostrum.</summary>
    public static readonly Vector3 ReaderSeat = new(34f, 0f, 1.5f), RostrumStands = new(-1.6f, 0.3f, 2.5f);

    /// <summary>The middle of the big screen in the hall, and how wide it is.</summary>
    public static readonly Vector3 HallScreen = new(3.5f, 3.05f, 1.32f);

    /// <inheritdoc cref="HallScreen"/>
    public const float HallScreenWide = 4.4f;

    private static void BuildNews(LevelBuilder b, string bay, EndingFacts facts)
    {
        BuildStudio(b);
        BuildNewsHall(b, bay);
        BuildFilmSets(b, facts);
    }

    /// <summary>A plain, dark studio: a desk, a map of the world behind it, and a picture of the ice at the reader's shoulder.</summary>
    private static void BuildStudio(LevelBuilder b)
    {
        string studio = b.Box(Studio, 30f, 0f, 38f, 7f, 0f, 3.6f, new RoomLook("cloth_slate", "terrazzo", "gun_black"), room => room with
        {
            Ambient = new Vector3(0.46f, 0.48f, 0.55f), Fog = Indoors, TextureMetres = 1.6f, LightCell = 0.5f,
        });
        Fitted(b, studio, "studio.backdrop", new Vector3(30.6f, 0.02f, 0.03f), new Vector3(37.4f, 2.92f, 0.08f), "news_backdrop");
        Fitted(b, studio, "studio.picture", new Vector3(34.75f, 1.3f, 0.5f), new Vector3(36.35f, 2.2f, 0.56f), "news_ice");
        b.Prop("studio.picture.frame", studio, new Vector3(34.7f, 1.25f, 0.42f), new Vector3(36.4f, 2.25f, 0.49f), "gun_steel", 1f);
        b.Figure(Reader, studio, ReaderSeat, FaceSouth, "sit_desk", "newsreader");
        Chair(b, studio, "studio.chair", ReaderSeat.X, ReaderSeat.Z, FaceSouth, "gun_black", 1f);

        // The desk is closed at the front, with a strip along its edge.
        b.Prop("studio.desk", studio, new Vector3(32.4f, TableY - 0.07f, 1.86f), new Vector3(35.6f, TableY, 2.7f), "wood_polished", 1.4f);
        b.Prop("studio.desk.front", studio, new Vector3(32.5f, 0f, 2.5f), new Vector3(35.5f, TableY - 0.07f, 2.62f), "cloth_slate", 1f);
        b.Prop("studio.desk.strip", studio, new Vector3(32.4f, TableY - 0.13f, 2.7f), new Vector3(35.6f, TableY - 0.02f, 2.72f), "cloth_red", 1f);
        Lies(b, studio, "studio.papers", 34f, 2.26f, 0.22f, 0.31f, TableY, "paper", 3f, 0.02f);
        b.Prop("studio.glass", studio, new Vector3(34.55f, TableY, 2.2f), new Vector3(34.62f, TableY + 0.12f, 2.27f), "glass", 0.3f);

        b.BareLamp("studio.key", studio, new Vector3(33.4f, 2.2f, 3.6f), new Vector3(1.6f, 1.5f, 1.36f), 5.6f);
        b.BareLamp("studio.fill", studio, new Vector3(35.6f, 2.3f, 3.7f), new Vector3(0.55f, 0.6f, 0.72f), 5f);
        b.BareLamp("studio.back", studio, new Vector3(34f, 2.2f, 0.75f), new Vector3(0.35f, 0.5f, 0.85f), 4.4f);
    }

    /// <summary>
    /// The hall: gold behind, the council's emblem on it as in CHAMBERS, a rostrum of dark marble, a row of flags that are nobody's, and a big
    /// screen at his left hand. The rows in front are full, and seen from behind.
    /// </summary>
    private static void BuildNewsHall(LevelBuilder b, string bay)
    {
        const float middle = -1.6f;
        string hall = b.Box(NewsHall, -8f, 0f, 9f, 15f, 0f, 7f, new RoomLook("slat_timber", "carpet_sea", "maple_pale"), room => room with
        {
            Ambient = new Vector3(0.42f, 0.42f, 0.44f), Fog = new FogDef(new Vector3(0.05f, 0.06f, 0.08f), 26f, 90f), TextureMetres = 3.2f, LightCell = 0.8f,
        });
        b.Pad("bay." + bay, hall, new Vector3(1f, 0f, 9f), FaceNorth);

        // The gold and the emblem, and the stage under them.
        b.Panel(new PanelDef("hall.gold", hall, [new(middle - 2.3f, 6.9f, 0.05f), new(middle - 2.9f, 0.3f, 0.05f), new(middle + 2.9f, 0.3f, 0.05f), new(middle + 2.3f, 6.9f, 0.05f)], Vector3.UnitZ, "gold_leaf", 3f));
        Vector3 centre = new(middle, 4.5f, 0.1f);
        b.Panel(new PanelDef("hall.emblem", hall, [.. Enumerable.Range(0, 24).Select(i => centre + new Vector3(MathF.Cos(i * MathF.Tau / 24f), MathF.Sin(i * MathF.Tau / 24f), 0f) * 1.25f)], Vector3.UnitZ, "emblem_council", 2.52f) { Centred = true });
        b.Prop("hall.stage", hall, new Vector3(-7.9f, 0f, 0.02f), new Vector3(8.9f, 0.3f, 4.6f), "marble_dark", 2f);

        // The rostrum, its microphones, and him.
        b.Prop("rostrum.body", hall, new Vector3(middle - 0.62f, 0.3f, 2.86f), new Vector3(middle + 0.62f, 1.34f, 3.4f), "marble_dark", 1.3f);
        b.Prop("rostrum.top", hall, new Vector3(middle - 0.7f, 1.34f, 2.8f), new Vector3(middle + 0.7f, 1.39f, 3.46f), "maple_pale", 1f);
        Fitted(b, hall, "rostrum.emblem", new Vector3(middle - 0.3f, 0.55f, 3.41f), new Vector3(middle + 0.3f, 1.15f, 3.44f), "emblem_council");
        foreach (float side in (float[])[-0.13f, 0.13f])
        {
            b.Prop($"rostrum.mic.{(side < 0f ? "w" : "e")}", hall, new Vector3(middle + side - 0.008f, 1.39f, 3.02f), new Vector3(middle + side + 0.008f, 1.56f, 3.035f), "gun_black", 1f);
            b.Prop($"rostrum.mic.{(side < 0f ? "w" : "e")}.head", hall, new Vector3(middle + side - 0.018f, 1.55f, 2.98f), new Vector3(middle + side + 0.018f, 1.59f, 3.05f), "gun_black", 1f);
        }

        b.Figure(Councillor, hall, RostrumStands, FaceSouth, "rostrum", "meridian_day");

        // The screen, in a black frame on a stand of its own.
        float half = HallScreenWide / 2f, high = HallScreenWide * 9f / 32f;
        b.Prop("screen.frame", hall, HallScreen + new Vector3(-half - 0.09f, -high - 0.09f, -0.16f), HallScreen + new Vector3(half + 0.09f, high + 0.09f, -0.03f), "gun_black", 1f);
        b.Prop("screen.leg.w", hall, new Vector3(HallScreen.X - 1.4f, 0.3f, 1.16f), new Vector3(HallScreen.X - 1.26f, HallScreen.Y - high, 1.3f), "gun_steel", 1f);
        b.Prop("screen.leg.e", hall, new Vector3(HallScreen.X + 1.26f, 0.3f, 1.16f), new Vector3(HallScreen.X + 1.4f, HallScreen.Y - high, 1.3f), "gun_steel", 1f);

        // Flags of no country, in plain colours.
        string[] flags = ["cloth_sky", "cloth_green", "cloth_white", "cloth_red", "cloth_yellow", "cloth_teal"];
        for (int i = 0; i < flags.Length; i++)
        {
            float x = -7.4f + 0.55f * i;
            b.Prop($"flag.{i + 1}.pole", hall, new Vector3(x - 0.015f, 0.3f, 0.6f), new Vector3(x + 0.015f, 3.3f, 0.63f), "brass", 1f);
            b.Scenery($"flag.{i + 1}", hall, new Vector3(x + 0.015f, 1.5f, 0.55f), new Vector3(x + 0.33f, 3.2f, 0.68f), flags[i], 1f, 6f);
        }

        // Two rows of people listening, from behind.
        string[] outfits = ["guest_dark", "guest", "traveller_woman", "traveller", "guest_dark", "guest", "traveller"];
        for (int i = 0; i < outfits.Length; i++)
        {
            float x = -5.4f + 1.9f * i, z = i % 2 == 0 ? 7.6f : 8.1f;
            Chair(b, hall, $"seat.{i + 1}", x, z, FaceNorth, "desk_green", 0.95f);
            b.Figure($"listener.{i + 1}", hall, new Vector3(x, 0f, z), FaceNorth, "sit", outfits[i]);
        }

        b.BareLamp("hall.key", hall, new Vector3(-3.4f, 4.4f, 5.6f), new Vector3(1.5f, 1.4f, 1.22f), 7.4f);
        b.BareLamp("hall.fill", hall, new Vector3(0.6f, 3f, 5.2f), new Vector3(0.45f, 0.48f, 0.58f), 5.4f);
        b.BareLamp("hall.gold", hall, new Vector3(middle, 5.2f, 1.7f), new Vector3(0.9f, 0.74f, 0.46f), 5.4f);
        b.BareLamp("hall.screen", hall, new Vector3(HallScreen.X, 3f, 3f), new Vector3(0.24f, 0.32f, 0.42f), 5f);
        b.BareLamp("hall.rows", hall, new Vector3(1f, 5.6f, 9.6f), new Vector3(0.24f, 0.24f, 0.3f), 9f);
    }
}
