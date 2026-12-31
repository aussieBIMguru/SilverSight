using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The third scene (STORY §5): shadowed figures at a long table, very calm. Varrick's file is stamped
// WRITTEN OFF, someone slides over another, and the view settles on a cufflink: a circle cut by a line.
public static partial class Ending
{
    /// <summary>The room with the long table.</summary>
    public const string Boardroom = "boardroom";

    /// <summary>The grey-haired man at the head of the table (STORY: EMBASSY's guest with the cufflink).</summary>
    public const string GreyMan = "meridian.grey";

    /// <summary>What the ids of the others at the table begin with.</summary>
    public const string MemberPrefix = "meridian.member.";

    /// <summary>
    /// What the camera's script moves, shows and lights: Varrick's file and the stamp's mark on it, the
    /// file slid over next (closed, and open), the cufflink, and the lamp that finds the grey-haired
    /// man's face if every piece of evidence is on file.
    /// </summary>
    public const string VarrickFile = "file.varrick", WrittenOff = "file.stamp", NextFile = "file.next", NextFileOpen = "file.next.open", NextFilePage = "file.next.page",
        Cufflink = "cufflink", FaceLight = "light.face";

    /// <summary>Where the grey-haired man sits, at the table's east end, facing down it.</summary>
    public static readonly Vector3 GreySeat = new(12f, 0f, 3.5f);

    /// <summary>The middle of Varrick's file on the table, and where the next one comes to rest beside it.</summary>
    public static readonly Vector3 FilePlace = new(11.12f, TableY, 3.3f), NextFilePlace = new(11.14f, TableY, 3.78f);

    /// <summary>How far the next file is slid to reach its place, from the hand of whoever slides it: the script draws it this far back at first.</summary>
    public static readonly Vector3 NextFileFrom = new(-1.5f, 0f, 0.35f);

    /// <summary>Where his left wrist lies on the table, with the cufflink on it: what the view settles on.</summary>
    public static readonly Vector3 Wrist = new(11.5f, TableY + 0.075f, 3.82f);

    /// <summary>Where his face is.</summary>
    public static readonly Vector3 GreyFace = new(11.93f, 1.3f, 3.5f);

    /// <summary>The lamp over the head of the table.</summary>
    public static readonly Vector3 TableLamp = new(10.95f, 1.52f, 3.5f);

    /// <summary>The texture of the file slid over: marked SPARROW if every piece of evidence was found, and with its name in shadow if not.</summary>
    public static string NextFileTexture(EndingFacts facts) => facts.AllEvidence ? "file_sparrow" : "file_plain";

    /// <summary>
    /// The room: long, dark and expensive. Three lamps hang low along the table, shaded so that they light
    /// the wood, the files and nobody's face; dim lights on the walls behind are only enough to give the
    /// people at the table an outline.
    /// </summary>
    private static void BuildRoom(LevelBuilder b, string bay, EndingFacts facts)
    {
        string room = BuildLongTable(b, bay, away: []);

        // Varrick's file, the stamp's mark, and the file slid over: closed, and then open at a page.
        Lies(b, room, VarrickFile, FilePlace.X, FilePlace.Z, 0.3f, 0.4f, TableY, "file_varrick", 4f);
        Lies(b, room, WrittenOff, FilePlace.X + 0.01f, FilePlace.Z + 0.06f, 0.26f, 0.26f, TableY + 0.013f, "stamp_written_off", 14f, 0.003f);
        Lies(b, room, NextFile, NextFilePlace.X, NextFilePlace.Z, 0.3f, 0.4f, TableY, NextFileTexture(facts), -5f);
        if (facts.AllEvidence)
        {
            // Only this version ever opens it.
            Lies(b, room, NextFileOpen, NextFilePlace.X - 0.31f, NextFilePlace.Z + 0.02f, 0.3f, 0.4f, TableY, "file_inside", -9f, 0.006f);
            Lies(b, room, NextFilePage, NextFilePlace.X, NextFilePlace.Z, 0.28f, 0.38f, TableY + 0.008f, "file_page", -5f, 0.006f);
        }

        // His hand where the lamp falls on it (a figure is lit all over as his chest is, and his is in the
        // dark), his cuff, and the link in it: a circle cut by a line.
        b.Scenery("hand", room, Wrist + new Vector3(-0.142f, -0.058f, -0.05f), Wrist + new Vector3(-0.03f, 0.056f, 0.05f), "skin", 0.3f, 2f);
        b.Scenery("cuff", room, Wrist + new Vector3(-0.03f, -0.062f, -0.064f), Wrist + new Vector3(0.035f, 0.062f, 0.064f), "cloth_white", 0.2f, 2f);
        b.Scenery(Cufflink, room, Wrist + new Vector3(-0.027f, -0.03f, 0.064f), Wrist + new Vector3(0.027f, 0.03f, 0.074f), "cufflink", 0.06f, 2f);
    }

    /// <summary>The room itself with its people, for both acts: every chair is there, and some may have nobody in them.</summary>
    /// <param name="away">Which of the eight down the sides are not there, from 0: four along the north, then four along the south.</param>
    /// <param name="faceLight">How much stronger than Act One's the lamp that finds his face is: there he is glimpsed, and in Act Two he is to be seen.</param>
    private static string BuildLongTable(LevelBuilder b, string bay, int[] away, float faceLight = 1f)
    {
        RoomLook look = new("wall_panelled", "carpet_grey", "ceiling_plaster");
        string room = b.Box(Boardroom, 0f, 0f, 14f, 7f, 0f, 3.4f, look, def => def with
        {
            Ambient = new Vector3(0.035f, 0.035f, 0.045f), Fog = new FogDef(new Vector3(0.012f, 0.012f, 0.016f), 9f, 40f), TextureMetres = 3.4f, LightCell = 0.4f,
        });
        b.Pad("bay." + bay, room, new Vector3(1f, 0f, 3.5f), FaceEast);

        // The table, and nine chairs: four down each side and one at its head.
        Table(b, room, "table", 3f, 3f, 11.6f, 4f, "wood_polished");
        Chair(b, room, "chair.head", GreySeat.X, GreySeat.Z, FaceWest, "carpet_red", 1.25f);
        b.Figure(GreyMan, room, GreySeat, FaceWest, "sit_table", "meridian");
        string[] outfits = ["guest_dark", "guest", "evening_dress_red", "guest_dark", "guest", "guest_dark", "guest", "guest_dark"];
        string[] clips = ["sit_table", "sit", "sit", "sit_table", "sit", "sit_table", "sit_table", "sit"];
        for (int i = 0; i < 8; i++)
        {
            bool north = i < 4;
            float x = 4.4f + (i % 4) * 1.9f, z = north ? 2.55f : 4.45f;
            Chair(b, room, $"chair.{i + 1}", x, z, north ? FaceSouth : FaceNorth, "carpet_red", 1.2f);
            if (!away.Contains(i))
            {
                b.Figure(MemberPrefix + (i + 1), room, new Vector3(x, 0f, z), north ? FaceSouth : FaceNorth, clips[i], outfits[i]);
            }
        }

        // Three lamps hang along the table, the one at its head the brightest.
        ShadedLamp(b, room, "head", TableLamp, new Vector3(1f, 0.86f, 0.62f));
        ShadedLamp(b, room, "middle", TableLamp with { X = 7.9f }, new Vector3(1f, 0.86f, 0.62f));
        ShadedLamp(b, room, "foot", TableLamp with { X = 4.9f }, new Vector3(1f, 0.86f, 0.62f));

        // Low lights close to the walls: they reach the panelling and not the people, who are shapes against it.
        Vector3 wash = new(1.7f, 1.8f, 2.4f);
        b.BareLamp("lamp.end.n", room, new Vector3(13.4f, 1.7f, 1.9f), wash * 1.3f, 2.1f);
        b.BareLamp("lamp.end", room, new Vector3(13.5f, 1.6f, 3.5f), wash * 1.3f, 1.5f);
        b.BareLamp("lamp.end.s", room, new Vector3(13.4f, 1.7f, 5.1f), wash * 1.3f, 2.1f);
        for (int i = 0; i < 4; i++)
        {
            float x = 2.4f + 3.2f * i;
            b.BareLamp($"lamp.wall.n.{i + 1}", room, new Vector3(x, 1.9f, 0.55f), wash, 2.4f);
            b.BareLamp($"lamp.wall.s.{i + 1}", room, new Vector3(x, 1.9f, 6.45f), wash, 2.4f);
        }

        // The lamp that finds his face: dark until the script lights it, and only ever lit if all the evidence was found.
        // Where he is to be seen it takes in his chest as well, or he would be a head with nothing under it.
        bool seen = faceLight > 1f;
        Vector3 from = new(TableLamp.X + 0.3f, 1.62f, TableLamp.Z + 0.2f), to = GreyFace + (seen ? new Vector3(0f, -0.2f, 0f) : Vector3.Zero) - from;
        b.MovingLight(new MovingLightDef
        {
            Id = FaceLight, Room = room, Position = from, Kind = MovingLightKind.Sweep, SweepDegrees = 0f, PeriodSeconds = 60f,
            YawDegrees = MathF.Atan2(-to.X, -to.Z) * 180f / MathF.PI, PitchDegrees = MathF.Atan2(to.Y, MathF.Sqrt(to.X * to.X + to.Z * to.Z)) * 180f / MathF.PI,
            ConeDegrees = seen ? 84f : 46f, Range = 3.4f, Colour = new Vector3(1.25f, 1.05f, 0.78f) * faceLight,
        });

        // What else is in the room: a sideboard, a tall clock, and water for nine.
        b.Prop("sideboard", room, new Vector3(4f, 0f, 0.1f), new Vector3(8f, 0.9f, 0.6f), "wood_polished", 1.4f);
        b.Prop("clock", room, new Vector3(13.5f, 0f, 0.4f), new Vector3(13.9f, 2.2f, 0.8f), "wood_dark", 1f);
        for (int i = 0; i < 4; i++)
        {
            float x = 4.9f + i * 1.9f;
            b.Prop($"glass.{i + 1}", room, new Vector3(x, TableY, 3.46f), new Vector3(x + 0.07f, TableY + 0.12f, 3.53f), "glass", 0.3f);
        }

        return room;
    }

    /// <summary>
    /// A lamp hung low over the table: its light is under a deep square shade, so it falls on the table and
    /// stops short of the chest of anyone sat at it.
    /// </summary>
    private static void ShadedLamp(LevelBuilder b, string room, string name, Vector3 at, Vector3 colour)
    {
        b.BareLamp("lamp." + name, room, at, colour, 2.9f);
        float top = at.Y + 0.16f, skirt = at.Y - 0.14f, inside = 0.2f, outside = 0.23f;
        string shade = $"shade.{name}.";
        b.Prop(shade + "top", room, new Vector3(at.X - outside, top, at.Z - outside), new Vector3(at.X + outside, top + 0.03f, at.Z + outside), "brass", 0.5f);
        b.Prop(shade + "w", room, new Vector3(at.X - outside, skirt, at.Z - outside), new Vector3(at.X - inside, top, at.Z + outside), "brass", 0.5f);
        b.Prop(shade + "e", room, new Vector3(at.X + inside, skirt, at.Z - outside), new Vector3(at.X + outside, top, at.Z + outside), "brass", 0.5f);
        b.Prop(shade + "n", room, new Vector3(at.X - inside, skirt, at.Z - outside), new Vector3(at.X + inside, top, at.Z - inside), "brass", 0.5f);
        b.Prop(shade + "s", room, new Vector3(at.X - inside, skirt, at.Z + inside), new Vector3(at.X + inside, top, at.Z + outside), "brass", 0.5f);
        b.Prop(shade + "cord", room, new Vector3(at.X - 0.012f, top + 0.03f, at.Z - 0.012f), new Vector3(at.X + 0.012f, 3.4f, at.Z + 0.012f), "gun_black", 1f);
    }
}
