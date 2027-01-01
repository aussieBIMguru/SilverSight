using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The test bay for Act Three (R62; ai/ACT3.md): a lobby, a gallery where the new people stand to be looked
/// at, a hall of guards with swords and helmets, two decks with a gap between them to shoot across, and a
/// room of electronics for the pulse disc. R63 and R64 add to it.
/// </summary>
/// <remarks>
/// X runs east, Z south. The gallery is west of the lobby and the swords east of it; the decks run north, and
/// the electronics room lies along the east of them, so that it is the way round to the far deck.
/// </remarks>
public static class ProvingBay
{
    /// <summary>The bay name that asks for it, and the pad it starts at.</summary>
    public const string Bay = "proving", StartPad = "bay.proving";

    /// <summary>Who stands in the gallery, from the south end, by what they wear.</summary>
    public static IReadOnlyList<string> Gallery { get; } = ["yin", "yang", "haoran", "blitzkrieg", "ice_queen", "kurayami"];

    private const float Top = 3.2f, PitY = -5f;
    private static readonly RoomLook Plain = new("wall_office", "floor_tiles", "ceiling_panels");
    private static readonly RoomLook Panelled = new("wall_panelled", "carpet_grey", "ceiling_plaster");
    private static readonly RoomLook Deck = new("concrete_wall", "gantry_grate", "concrete_wall");
    private static readonly Vector3 Lamp = new(0.95f, 0.9f, 0.8f), Grey = new(0.5f, 0.5f, 0.52f);
    private static readonly DoorDef Swing = new(DoorKind.Swing, "door_wood", OpenSeconds: 0.6f);

    /// <summary>Builds the bay. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new("proving-bay");
        string lobby = b.Box("lobby", 0f, 0f, 10f, 8f, 0f, Top, Plain, Lit);
        string gallery = b.Box("gallery", -12.2f, 0f, -0.2f, 8f, 0f, Top, Panelled, Lit);
        string swords = b.Box("swords", 10.2f, 0f, 26.2f, 12f, 0f, Top, Panelled, Lit);
        string near = b.Box("deck.near", 0f, -8.2f, 10f, -0.2f, 0f, Top, Deck, Railed);
        string gap = b.Box("gap", 0f, -18.2f, 10f, -8.2f, PitY, Top, Deck, Railed);
        string far = b.Box("deck.far", 0f, -26.2f, 10f, -18.2f, 0f, Top, Deck, Railed);
        string electronics = b.Box("electronics", 10.2f, -26.2f, 20.2f, -0.2f, 0f, Top, Plain, Lit);
        b.Doorway(lobby, gallery, new Vector2(-0.1f, 4f), 1.6f, 2.2f, Plain, null);
        b.Doorway(lobby, swords, new Vector2(10.1f, 4f), 1.6f, 2.2f, Plain, Swing);
        b.Doorway(lobby, near, new Vector2(5f, -0.1f), 1.4f, 2.2f, Plain, Swing);
        b.Doorway(near, electronics, new Vector2(10.1f, -4f), 1.4f, 2.2f, Plain, Swing);
        b.Doorway(far, electronics, new Vector2(10.1f, -22.5f), 1.4f, 2.2f, Plain, Swing);
        b.Link(near, gap, fence: true);
        b.Link(far, gap, fence: true);
        b.Pad(StartPad, lobby, new Vector3(5f, 0f, 6.4f), 0f);

        foreach ((string room, float x, float z) in new[]
        {
            (lobby, 5f, 4f), (gallery, -9f, 4f), (gallery, -3.4f, 4f), (swords, 14f, 6f), (swords, 22f, 6f),
            (near, 5f, -4.2f), (far, 5f, -22.2f), (electronics, 15.2f, -5f), (electronics, 15.2f, -13f), (electronics, 15.2f, -21f),
        })
        {
            b.Lamp($"lamp.{room}.{x:0}.{z:0}", room, new Vector3(x, Top - 0.05f, z), Lamp, 9f);
        }

        // Along the north wall, facing whoever walks past. They are only to be looked at.
        for (int i = 0; i < Gallery.Count; i++)
        {
            b.Figure($"look.{Gallery[i]}", gallery, new Vector3(-1.9f - i * 1.8f, 0f, 1.6f), 180f, "idle", Gallery[i]);
        }

        // Swords: one alone by the door, then two more behind cover with a man in a helmet.
        b.Prop("swords.table", swords, new Vector3(16.6f, 0f, 5f), new Vector3(18.6f, 0.9f, 6.2f), "wood_polished");
        b.Prop("swords.crate", swords, new Vector3(21f, 0f, 2f), new Vector3(22.2f, 1.1f, 3.2f), "crate_wood");
        Guard(b, "sword.1", swords, new Vector3(16f, 0f, 9.6f), 90f, sword: true);
        Guard(b, "sword.2", swords, new Vector3(24.4f, 0f, 4.6f), 90f, sword: true);
        Guard(b, "sword.3", swords, new Vector3(24.4f, 0f, 8f), 90f, sword: true);
        Guard(b, "helmet.1", swords, new Vector3(25f, 0f, 10.4f), 90f, sword: false);

        // Across the gap: two in helmets, looking this way. One with his back to the door for the quiet things.
        b.Prop("far.crate", far, new Vector3(6.4f, 0f, -20f), new Vector3(7.6f, 1f, -19f), "crate_metal");
        Guard(b, "helmet.2", far, new Vector3(3f, 0f, -20.4f), 180f, sword: false);
        Guard(b, "helmet.3", far, new Vector3(7f, 0f, -21.4f), 180f, sword: false);
        Guard(b, "back.turned", electronics, new Vector3(13f, 0f, -7.4f), 0f, sword: false);

        // Electronics: a camera and a microphone by the near door, and a gun on the wall further in.
        b.Device(new DeviceDef { Id = "proving.camera", Room = electronics, Position = new Vector3(20f, 2.7f, -6f), Kind = DeviceKind.Camera, YawDegrees = 90f, SweepDegrees = 50f, RangeMetres = 9f });
        b.Device(new DeviceDef { Id = "proving.mic", Room = electronics, Position = new Vector3(10.4f, 2.6f, -9f), Kind = DeviceKind.Microphone });
        b.Mission = new MissionDef("PROVING")
        {
            Loadout =
            [
                new LoadoutItem("lullaby"), new LoadoutItem("narwhal"), new LoadoutItem("thresher"), new LoadoutItem("katana"),
                new LoadoutItem("star", 8), new LoadoutItem("pulse_disc", 4), new LoadoutItem("wren9"), new LoadoutItem("longacre"),
            ],
            DroneGuns = [new DroneGunDef("proving.gun", electronics, new Vector3(19.6f, 1.5f, -17f)) { RestYawDegrees = 90f, HiddenBy = new Vector3(0.8f, 0f, 0f), Damage = 3f, RangeMetres = 9f }],
        };

        problems = b.Problems;
        return b.Build();
    }

    private static void Guard(LevelBuilder b, string id, string room, Vector3 at, float yaw, bool sword) =>
        b.Guard(id, room, at, yaw, new GuardDef(GuardKind.Soldier) { Sword = sword }, sword ? "sword_guard" : "helmet_guard");

    private static RoomDef Lit(RoomDef room) => room with { Ambient = Grey };

    private static RoomDef Railed(RoomDef room) => room with { Ambient = Grey, RailTexture = "railing", RailHeight = 1.1f };
}
