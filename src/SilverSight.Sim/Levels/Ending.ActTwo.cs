using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The rest of Act Two's ending (R59; ACT2_STORY §5): Quill's bench and Pemberton's new arm, Hask and a card, two people in a hangar door, and
// the long table again with fewer round it.
public static partial class Ending
{
    // ---- The workshop -----------------------------------------------------------------------------

    /// <summary>The corner of the workshop, with who is in it: Pemberton twice, as he was and as he is, of whom one is there at a time.</summary>
    public const string ArmRoom = "arm.room", ArmQuill = "arm.quill", ArmPemberton = "arm.pemberton", ArmMended = "arm.pemberton.mended";

    /// <summary>What the ids of the new arm's pieces on the bench begin with.</summary>
    public const string ArmPrefix = "arm.new.";

    /// <summary>The middle of the bench's top, where the arm lies; and where the two of them stand, Pemberton with his left side to the room.</summary>
    public static readonly Vector3 ArmBench = new(3f, 0.92f, 1.55f), ArmQuillStands = new(2.45f, 0f, 2.75f), ArmPembertonStands = new(3.5f, 0f, 2.75f);

    /// <summary>The arm's pieces, each a prop of its own so that they can be gone together.</summary>
    public static IReadOnlyList<string> ArmPieces { get; } = [ArmPrefix + "cuff", ArmPrefix + "fore", ArmPrefix + "wrist", ArmPrefix + "hand", ArmPrefix + "thumb", ArmPrefix + "finger.1", ArmPrefix + "finger.2", ArmPrefix + "finger.3", ArmPrefix + "elbow"];

    private static void BuildWorkshop(LevelBuilder b, string bay)
    {
        string room = b.Box(ArmRoom, 0f, 0f, 6.4f, 5.6f, 0f, 3f, new RoomLook("arch_brick", "floor_planks", "ceiling_plaster"), def => def with
        {
            Ambient = new Vector3(0.4f, 0.37f, 0.33f), Fog = Indoors, TextureMetres = 2.2f, LightCell = 0.4f,
        });
        b.Pad("bay." + bay, room, new Vector3(3f, 0f, 4.8f), FaceNorth);

        // The bench, what is on it, and what hangs over it.
        b.Prop("bench.top", room, new Vector3(1.3f, 0.86f, 1.15f), new Vector3(4.7f, 0.92f, 1.95f), "wood_dark", 1.4f);
        b.Prop("bench.w", room, new Vector3(1.35f, 0f, 1.2f), new Vector3(1.9f, 0.86f, 1.9f), "wood_dark", 1.2f);
        b.Prop("bench.e", room, new Vector3(4.1f, 0f, 1.2f), new Vector3(4.65f, 0.86f, 1.9f), "wood_dark", 1.2f);
        b.Prop("bench.vice", room, new Vector3(4.3f, 0.92f, 1.62f), new Vector3(4.54f, 1.16f, 1.86f), "gun_steel", 0.5f);
        b.Prop("bench.tin", room, new Vector3(1.5f, 0.92f, 1.3f), new Vector3(1.72f, 1.1f, 1.5f), "metal_panel", 0.5f);
        b.Prop("bench.kettle", room, new Vector3(1.86f, 0.92f, 1.28f), new Vector3(2.06f, 1.14f, 1.48f), "gun_silver", 0.5f);
        Lies(b, room, "bench.cloth", ArmBench.X, ArmBench.Z, 1f, 0.5f, ArmBench.Y, "cloth_green", 2f, 0.006f);
        Fitted(b, room, "wall.tools", new Vector3(2.1f, 1.35f, 0.02f), new Vector3(3.9f, 2.45f, 0.06f), "toolboard");
        Fitted(b, room, "wall.plan", new Vector3(4.4f, 1.3f, 0.02f), new Vector3(5.7f, 2.3f, 0.05f), "blueprint");
        Fitted(b, room, "wall.notice", new Vector3(0.7f, 1.5f, 0.02f), new Vector3(1.3f, 2.1f, 0.05f), "notice_pemberton");
        b.Prop("shelf", room, new Vector3(0.05f, 0f, 2f), new Vector3(0.5f, 2.1f, 4.4f), "shelf_stores", 2.1f);
        b.Prop("lathe", room, new Vector3(5.5f, 0f, 2.4f), new Vector3(6.3f, 1.3f, 4.2f), "lathe_iron", 1.4f);

        // The arm, in the clean steel he will be wearing: a socket for the stump, an elbow, a forearm, a wrist, and a hand with three fingers and a thumb.
        void Piece(int which, float x0, float x1, float y0, float y1, float z0, float z1, string texture) =>
            b.Staged(ArmPieces[which], room, ArmBench + new Vector3(x0, y0, z0), ArmBench + new Vector3(x1, y1, z1), texture, 0.8f);
        Piece(0, -0.34f, -0.23f, 0.006f, 0.132f, -0.063f, 0.063f, "gun_steel");
        Piece(8, -0.23f, -0.18f, 0.024f, 0.112f, -0.042f, 0.042f, "gun_black");
        Piece(1, -0.18f, 0.08f, 0.012f, 0.108f, -0.048f, 0.048f, "gun_steel");
        Piece(2, 0.08f, 0.11f, 0.026f, 0.086f, -0.032f, 0.032f, "gun_black");
        Piece(3, 0.11f, 0.2f, 0.016f, 0.078f, -0.047f, 0.047f, "gun_steel");
        Piece(4, 0.13f, 0.185f, 0.02f, 0.054f, 0.055f, 0.1f, "gun_steel");
        for (int finger = 0; finger < 3; finger++)
        {
            float z = -0.047f + finger * 0.034f;
            Piece(5 + finger, 0.206f, 0.29f + (finger == 1 ? 0.014f : 0f), 0.022f, 0.054f, z, z + 0.026f, "gun_steel");
        }

        b.Figure(ArmQuill, room, ArmQuillStands, FaceEast, "at_panel", "quill");
        b.Figure(ArmPemberton, room, ArmPembertonStands, FaceWest, "idle", "pemberton");
        b.Figure(ArmMended, room, ArmPembertonStands, FaceWest, "try_arm", "pemberton_mended");

        // A shaded lamp over the bench, and what comes in from the rest of the place.
        ShadedLamp(b, room, "bench", new Vector3(ArmBench.X, 1.98f, ArmBench.Z), new Vector3(1.25f, 1.02f, 0.68f));
        b.BareLamp("arm.key", room, new Vector3(2.4f, 2.4f, 4.2f), new Vector3(0.78f, 0.7f, 0.56f), 4.6f);
        b.BareLamp("arm.fill", room, new Vector3(5.2f, 2f, 3.2f), new Vector3(0.24f, 0.3f, 0.42f), 4f);
    }

    // ---- The promotion ----------------------------------------------------------------------------

    /// <summary>Hask's room at night, the card he passes over, and the stroke of the pen through the last letter on it: EAGLET, less a T.</summary>
    public const string NightOffice = "night.office", EagletCard = "card.eaglet", CardStroke = "card.stroke";

    /// <summary>Where the card comes to rest, on the visitor's side of the blotter; and how far from there it starts.</summary>
    public static readonly Vector3 CardPlace = new(4.02f, TableY + 0.006f, 2.6f), CardFrom = new(-0.12f, 0f, -0.42f);

    private static void BuildPromotion(LevelBuilder b, string bay)
    {
        string office = b.Box(NightOffice, 0f, 0f, 8f, 7f, 0f, 3.2f, new RoomLook("wall_panelled", "parquet", "ceiling_plaster"), room => room with
        {
            Ambient = new Vector3(0.12f, 0.12f, 0.15f), Fog = Indoors, TextureMetres = 3.2f, LightCell = 0.4f,
        });
        b.Pad("bay." + bay, office, new Vector3(4f, 0f, 5.2f), FaceNorth);
        Fitted(b, office, "night.window", new Vector3(2.7f, 0.9f, 0.02f), new Vector3(5.3f, 2.9f, 0.07f), "terminal_night_glow");
        b.Prop("night.sash", office, new Vector3(3.97f, 0.9f, 0.07f), new Vector3(4.03f, 2.9f, 0.11f), "joinery", 1f);
        b.Prop("night.sash.across", office, new Vector3(2.7f, 1.87f, 0.07f), new Vector3(5.3f, 1.93f, 0.11f), "joinery", 1f);

        Table(b, office, "desk", 2.9f, 1.98f, 5.1f, 2.9f, "wood_polished");
        b.Prop("desk.front", office, new Vector3(2.98f, 0.12f, 2.84f), new Vector3(5.02f, TableY - 0.06f, 2.88f), "wood_polished", 1.4f);
        b.Prop("chair.seat", office, new Vector3(3.68f, 0f, 1.36f), new Vector3(4.32f, 0.45f, 1.9f), "carpet_red", 1f);
        b.Prop("chair.back", office, new Vector3(3.64f, 0f, 1.2f), new Vector3(4.36f, 1.42f, 1.36f), "carpet_red", 1f);
        b.Figure(Hask, office, HaskSeat, FaceSouth, "sit_desk", "hask");

        Lies(b, office, "desk.blotter", Blotter.X, Blotter.Z + 0.1f, 0.9f, 0.62f, TableY, "cloth_green", 0f, 0.006f);
        b.Prop("desk.lamp.foot", office, new Vector3(3.12f, TableY, 2.32f), new Vector3(3.28f, TableY + 0.03f, 2.48f), "brass", 0.4f);
        b.Prop("desk.lamp.stem", office, new Vector3(3.185f, TableY, 2.385f), new Vector3(3.215f, TableY + 0.5f, 2.415f), "brass", 0.4f);
        b.Prop("desk.lamp.shade", office, new Vector3(3.06f, TableY + 0.5f, 2.3f), new Vector3(3.34f, TableY + 0.6f, 2.5f), "cloth_green", 0.5f);
        b.Prop("desk.files", office, new Vector3(4.62f, TableY, 2.1f), new Vector3(4.94f, TableY + 0.16f, 2.5f), "box_files", 0.5f);
        Lies(b, office, EagletCard, CardPlace.X, CardPlace.Z, 0.3f, 0.19f, CardPlace.Y, "card_eaglet", 4f);
        Lies(b, office, CardStroke, CardPlace.X, CardPlace.Z, 0.3f, 0.19f, CardPlace.Y + 0.013f, "card_stroke", 4f, 0.002f);

        b.Prop("night.books", office, new Vector3(5.7f, 0f, 0.05f), new Vector3(7.7f, 2.3f, 0.45f), "bookshelf", 1.15f);
        b.Prop("night.books.w", office, new Vector3(0.3f, 0f, 0.05f), new Vector3(2.3f, 2.3f, 0.45f), "bookshelf", 1.15f);
        b.BareLamp("night.desk", office, new Vector3(3.3f, TableY + 0.42f, 2.5f), new Vector3(1.15f, 0.88f, 0.52f), 3.4f);
        b.BareLamp("night.moon", office, new Vector3(4f, 2.2f, 0.7f), new Vector3(0.24f, 0.34f, 0.55f), 4.4f);
        b.BareLamp("night.key", office, new Vector3(4.9f, 2f, 3.6f), new Vector3(0.42f, 0.36f, 0.28f), 3.6f);
    }

    // ---- The handshake ----------------------------------------------------------------------------

    /// <summary>The mouth of a hangar at first light, and the two in it.</summary>
    public const string Hangar = "hangar", HangarSparrow = "hangar.sparrow", HangarEagle = "hangar.eagle";

    /// <summary>Where their hands meet.</summary>
    public static readonly Vector3 HandsMeet = new(7f, 1.12f, 4f);

    private const float HandsReach = 0.52f, HandsAside = 0.19f;

    private static void BuildHandshake(LevelBuilder b, string bay)
    {
        string room = b.Box(Hangar, 0f, 0f, 14f, 10f, 0f, 5.4f, new RoomLook("shed_iron", "concrete_floor", "shed_iron"), def => def with
        {
            Ambient = new Vector3(0.05f, 0.055f, 0.075f), Fog = new FogDef(new Vector3(0.05f, 0.05f, 0.07f), 14f, 60f), TextureMetres = 2.6f, LightCell = 0.5f,
        });
        b.Pad("bay." + bay, room, new Vector3(7f, 0f, 8f), FaceNorth);

        // The open door, with the sky in it: the light is all behind them.
        Fitted(b, room, "hangar.sky", new Vector3(2.4f, 0f, 0.02f), new Vector3(11.6f, 4.6f, 0.06f), "dawn_glow");
        b.Prop("hangar.jamb.w", room, new Vector3(1.9f, 0f, 0.02f), new Vector3(2.5f, 4.8f, 0.4f), "gun_steel", 1.4f);
        b.Prop("hangar.jamb.e", room, new Vector3(11.5f, 0f, 0.02f), new Vector3(12.1f, 4.8f, 0.4f), "gun_steel", 1.4f);
        b.Prop("hangar.lintel", room, new Vector3(1.9f, 4.5f, 0.02f), new Vector3(12.1f, 5f, 0.4f), "hazard_stripes", 1f);
        b.Prop("hangar.crates", room, new Vector3(0.6f, 0f, 2.4f), new Vector3(2.4f, 1.5f, 4.2f), "crate_metal", 1.2f);
        b.Prop("hangar.crate.e", room, new Vector3(12.2f, 0f, 2.8f), new Vector3(13.4f, 1.1f, 4f), "crate_metal", 1.2f);

        // Each has the right hand out, so each stands a little to their own left of the line between them.
        b.Figure(HangarSparrow, room, new Vector3(HandsMeet.X - HandsReach, 0f, HandsMeet.Z - HandsAside), FaceEast, "handshake", "sparrow_shaded");
        b.Figure(HangarEagle, room, new Vector3(HandsMeet.X + HandsReach, 0f, HandsMeet.Z + HandsAside), FaceWest, "handshake", "eaglet");
        b.BareLamp("hangar.dawn", room, new Vector3(7f, 2.2f, 0.9f), new Vector3(1.3f, 0.72f, 0.42f), 5.2f);
        b.BareLamp("hangar.dawn.w", room, new Vector3(4f, 1.6f, 1f), new Vector3(0.7f, 0.42f, 0.34f), 4f);
        b.BareLamp("hangar.dawn.e", room, new Vector3(10f, 1.6f, 1f), new Vector3(0.7f, 0.42f, 0.34f), 4f);
    }

    // ---- The table --------------------------------------------------------------------------------

    /// <summary>What lies in front of him: two files with their marks, the new one, and what is clipped to it if all of Act Two's evidence was found.</summary>
    public const string HavenFile = "file.haven", HavenClosed = "file.haven.stamp", OldFile = "file.sparrow", OldFileStamp = "file.sparrow.stamp", HeliosFile = "file.helios", HeliosPhoto = "file.helios.photo";

    /// <summary>Where each lies; and how far back towards him the new one starts.</summary>
    public static readonly Vector3 HavenPlace = new(10.24f, TableY, 3.27f), OldFilePlace = new(10.96f, TableY, 3.29f), HeliosPlace = new(10.6f, TableY, 3.79f), HeliosFrom = new(0.72f, 0f, -0.06f);

    /// <summary>Which of the eight are not there any more: Stroud's is the nearest to the head on the north side, and nobody is across from it either.</summary>
    private static readonly int[] EmptyChairs = [1, 3, 7];

    /// <summary>How much stronger the light he leans into is than the one he was glimpsed by. A first guess.</summary>
    private const float HeadLight = 1.5f;

    private static void BuildTable(LevelBuilder b, string bay, EndingFacts facts)
    {
        string room = BuildLongTable(b, bay, EmptyChairs, HeadLight);
        Lies(b, room, HavenFile, HavenPlace.X, HavenPlace.Z, 0.3f, 0.4f, TableY, "file_haven", 5f);
        Lies(b, room, HavenClosed, HavenPlace.X, HavenPlace.Z + 0.06f, 0.26f, 0.26f, TableY + 0.013f, "stamp_closed", -12f, 0.003f);
        Lies(b, room, OldFile, OldFilePlace.X, OldFilePlace.Z, 0.3f, 0.4f, TableY, "file_sparrow", -3f);
        Lies(b, room, OldFileStamp, OldFilePlace.X, OldFilePlace.Z + 0.06f, 0.28f, 0.28f, TableY + 0.013f, "stamp_decommissioned", 11f, 0.003f);
        Lies(b, room, HeliosFile, HeliosPlace.X, HeliosPlace.Z, 0.3f, 0.4f, TableY, "file_helios", -6f);
        if (facts.AllEvidence)
        {
            Lies(b, room, HeliosPhoto, HeliosPlace.X + 0.03f, HeliosPlace.Z + 0.06f, 0.2f, 0.2f, TableY + 0.013f, "photo_rescue", 8f, 0.004f);
        }
    }
}
