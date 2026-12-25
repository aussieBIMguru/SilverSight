using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The second scene (STORY §5): the Chief's office with Hask in her chair, the corridor outside its door,
// and a plain room where what Ellery knows is written down, or is not.
public static partial class Ending
{
    /// <summary>The office, the corridor outside its door, and the plain room.</summary>
    public const string Office = "office", Corridor = "corridor", PlainRoom = "plain";

    /// <summary>Hask, Pemberton in the corridor, and Ellery in the plain room if she was taken alive.</summary>
    public const string Hask = "hask", Pemberton = "pemberton", Ellery = "ellery";

    /// <summary>
    /// What changes on the desk and in the plain room: Corvane's postcard, or the matchbook Hask keeps;
    /// Ellery's birthday card to Sparrow, still in the out-tray; what she has written.
    /// </summary>
    public const string Postcard = "desk.postcard", Matchbook = "desk.matchbook", BirthdayCard = "tray.card", Statement = "plain.statement";

    /// <summary>Where Hask sits, and the middle of the blotter in front of him.</summary>
    public static readonly Vector3 HaskSeat = new(4f, 0f, 1.62f), Blotter = new(4f, TableY, 2.3f);

    /// <summary>The middle of the out-tray, at the desk's east end.</summary>
    public static readonly Vector3 OutTray = new(4.78f, TableY, 2.5f);

    /// <summary>The middle of the office's door, along its west wall; and where Pemberton stands in the corridor outside it: in line with the middle of the door as the camera sees it, so his raised arm shows.</summary>
    public const float OfficeDoorZ = 3.7f;

    /// <inheritdoc cref="OfficeDoorZ"/>
    public static readonly Vector3 PembertonStands = new(-0.95f, 0f, 3.36f);

    /// <summary>The chair in the plain room, and the middle of the table in front of it.</summary>
    public static readonly Vector3 PlainSeat = new(22.3f, 0f, 1.3f), PlainTable = new(22.3f, TableY, 2f);

    private static readonly FogDef Indoors = new(new Vector3(0.05f, 0.05f, 0.055f), 24f, 90f);

    /// <summary>
    /// The office: a panelled room in the morning with one tall window behind the desk, the Chief's red
    /// chair with Hask in it, her out-tray, and the door standing open on the corridor.
    /// </summary>
    private static void BuildOffice(LevelBuilder b, string bay, EndingFacts facts)
    {
        RoomLook panelled = new("wall_panelled", "parquet", "ceiling_plaster"), passage = new("wall_office", "carpet_grey", "ceiling_panels");
        string office = b.Box(Office, 0f, 0f, 8f, 7f, 0f, 3.2f, panelled, room => room with
        {
            Ambient = new Vector3(0.27f, 0.26f, 0.25f), Fog = Indoors, TextureMetres = 3.2f, LightCell = 0.5f,
        });
        string corridor = b.Box(Corridor, -2.4f, 1f, -0.2f, 6.4f, 0f, 2.8f, passage, room => room with
        {
            Ambient = new Vector3(0.24f, 0.24f, 0.25f), Fog = Indoors, TextureMetres = 2.8f,
        });
        b.Doorway(office, corridor, new Vector2(-0.1f, OfficeDoorZ), 1.2f, 2.15f, new RoomLook("joinery", "parquet", "joinery"));
        b.Pad("bay." + bay, office, new Vector3(7.2f, 0f, 6.2f), FaceNorth);

        // Morning through the window behind the desk, the desk's own lamp, and the corridor's.
        b.Scenery("office.window", office, new Vector3(2.95f, 0.8f, 0.02f), new Vector3(5.05f, 2.9f, 0.07f), "window_day_glow", 2.1f);
        b.BareLamp("office.day", office, new Vector3(4f, 2.3f, 0.7f), new Vector3(1f, 0.98f, 0.95f), 9.5f);
        b.BareLamp("office.day.floor", office, new Vector3(4.6f, 2.6f, 4.6f), new Vector3(0.5f, 0.48f, 0.44f), 6.5f);
        b.BareLamp("office.desk", office, new Vector3(3.2f, TableY + 0.5f, 2.4f), new Vector3(0.9f, 0.72f, 0.45f), 3.2f);
        b.Lamp("corridor.lamp", corridor, new Vector3(-1.3f, 2.75f, 3.7f), new Vector3(0.8f, 0.8f, 0.74f), 5f, breakable: false);

        // Her desk and her chair, and Hask in it.
        Table(b, office, "desk", 2.9f, 1.98f, 5.1f, 2.9f, "wood_polished");
        b.Prop("desk.front", office, new Vector3(2.98f, 0.12f, 2.84f), new Vector3(5.02f, TableY - 0.06f, 2.88f), "wood_polished", 1.4f);
        b.Prop("chair.seat", office, new Vector3(3.68f, 0f, 1.36f), new Vector3(4.32f, 0.45f, 1.9f), "carpet_red", 1f);
        b.Prop("chair.back", office, new Vector3(3.64f, 0f, 1.2f), new Vector3(4.36f, 1.42f, 1.36f), "carpet_red", 1f);
        b.Prop("chair.arm.w", office, new Vector3(3.58f, 0f, 1.3f), new Vector3(3.68f, 0.68f, 1.9f), "carpet_red", 1f);
        b.Prop("chair.arm.e", office, new Vector3(4.32f, 0f, 1.3f), new Vector3(4.42f, 0.68f, 1.9f), "carpet_red", 1f);
        b.Figure(Hask, office, HaskSeat, FaceSouth, facts.CorvaneSpared ? "sit_read" : "sit_desk", "hask");

        // What is on the desk: a blotter, the lamp, a telephone, and the out-tray with its papers.
        Lies(b, office, "desk.blotter", Blotter.X, Blotter.Z + 0.02f, 0.9f, 0.56f, TableY, "cloth_green", 0f, 0.006f);
        b.Prop("desk.lamp.foot", office, new Vector3(3.12f, TableY, 2.32f), new Vector3(3.28f, TableY + 0.03f, 2.48f), "brass", 0.4f);
        b.Prop("desk.lamp.stem", office, new Vector3(3.185f, TableY, 2.385f), new Vector3(3.215f, TableY + 0.34f, 2.415f), "brass", 0.4f);
        b.Prop("desk.lamp.shade", office, new Vector3(3.06f, TableY + 0.56f, 2.3f), new Vector3(3.34f, TableY + 0.64f, 2.5f), "cloth_green", 0.5f);
        b.Prop("desk.phone", office, new Vector3(3.05f, TableY, 2.62f), new Vector3(3.33f, TableY + 0.1f, 2.82f), "gun_black", 0.4f);
        b.Prop("tray", office, new Vector3(OutTray.X - 0.21f, TableY, OutTray.Z - 0.16f), new Vector3(OutTray.X + 0.21f, TableY + 0.035f, OutTray.Z + 0.16f), "wood_dark", 0.5f);
        Lies(b, office, "tray.papers", OutTray.X, OutTray.Z, 0.36f, 0.26f, TableY + 0.035f, "paper", -3f, 0.02f);

        // If she is dead: her birthday card to Sparrow, never sent, stood against the papers in the tray.
        if (!facts.ElleryAlive)
        {
            b.Scenery(BirthdayCard, office, new Vector3(OutTray.X - 0.13f, TableY + 0.055f, OutTray.Z - 0.012f), new Vector3(OutTray.X + 0.13f, TableY + 0.315f, OutTray.Z + 0.012f), "birthday_card", 0.26f, -14f);
        }

        // If Corvane was let go: a postcard from Vienna, which Hask is reading. If not: the matchbook, which he keeps.
        if (facts.CorvaneSpared)
        {
            Lies(b, office, Postcard, Blotter.X + 0.02f, Blotter.Z - 0.02f, 0.34f, 0.23f, TableY + 0.006f, "postcard_vienna", 9f);
        }
        else
        {
            Lies(b, office, Matchbook, Blotter.X - 0.05f, Blotter.Z - 0.04f, 0.15f, 0.11f, TableY + 0.006f, "matchbook", -16f, 0.02f);
        }

        // The rest of the room: books, a cabinet, a picture, a rug, the visitor's chair pushed back.
        b.Prop("office.books", office, new Vector3(0.05f, 0f, 0.3f), new Vector3(0.45f, 2.3f, 2.4f), "bookshelf", 1.15f);
        b.Prop("office.books.n", office, new Vector3(5.6f, 0f, 0.05f), new Vector3(7.6f, 2.3f, 0.45f), "bookshelf", 1.15f);
        b.Prop("office.cabinet", office, new Vector3(7.5f, 0f, 2.6f), new Vector3(7.95f, 1.4f, 4.4f), "filing_cabinet", 1.4f);
        Fitted(b, office, "office.picture",new Vector3(1.1f, 1.35f, 0.02f), new Vector3(2.3f, 2.25f, 0.06f), "painting_landscape");
        Lies(b, office, "office.rug", 4f, 4.3f, 3.6f, 2.4f, 0.004f, "rug", 0f, 0.012f);
        Chair(b, office, "visitor", 3.1f, 4.1f, FaceNorth, "wood_dark");
        b.Prop("office.stand", office, new Vector3(0.25f, 0f, 5.9f), new Vector3(0.33f, 1.8f, 5.98f), "wood_dark", 1f);

        // Pemberton, in the corridor, who has one arm and waves it (STORY §6).
        b.Figure(Pemberton, corridor, PembertonStands, FaceEast, "wave", "pemberton");

        BuildPlainRoom(b, facts);
    }

    /// <summary>
    /// The plain room: a table, two chairs and a lamp. Taken alive, Ellery sits in it writing everything
    /// down; if she was not, the chair is empty and the pad is blank.
    /// </summary>
    private static void BuildPlainRoom(LevelBuilder b, EndingFacts facts)
    {
        RoomLook bare = new("concrete_wall", "prison_lino", "ceiling_panels");
        string plain = b.Box(PlainRoom, 20f, 0f, 24.6f, 4.4f, 0f, 2.7f, bare, room => room with
        {
            Ambient = new Vector3(0.2f, 0.2f, 0.21f), Fog = Indoors, TextureMetres = 2.7f, LightCell = 0.5f,
        });
        b.Lamp("plain.lamp", plain, new Vector3(PlainTable.X, 2.65f, PlainTable.Z), new Vector3(0.95f, 0.92f, 0.8f), 5.2f, breakable: false);
        Table(b, plain, "plain.table", PlainTable.X - 0.75f, PlainTable.Z - 0.38f, PlainTable.X + 0.75f, PlainTable.Z + 0.38f, "wood_dark");
        Chair(b, plain, "plain.chair", PlainSeat.X, PlainSeat.Z, FaceSouth, "wood_dark");
        Chair(b, plain, "plain.other", PlainSeat.X, PlainTable.Z + 0.75f, FaceNorth, "wood_dark");
        Fitted(b, plain, "plain.door",new Vector3(20.02f, 0f, 2.6f), new Vector3(20.07f, 2.05f, 3.5f), "door_metal");

        // The pad in front of the chair; and, if she is here to fill it, the pages she has done.
        Lies(b, plain, "plain.pad", PlainTable.X + 0.06f, PlainTable.Z - 0.08f, 0.24f, 0.32f, TableY, "paper", 4f);
        if (facts.ElleryAlive)
        {
            b.Figure(Ellery, plain, PlainSeat, FaceSouth, "sit_write", "chief");
            Lies(b, plain, Statement, PlainTable.X - 0.42f, PlainTable.Z + 0.02f, 0.26f, 0.34f, TableY, "manifest", -11f, 0.05f);
        }
    }
}
