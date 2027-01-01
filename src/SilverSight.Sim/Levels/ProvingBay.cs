using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The test bay for Act Three (R62; ai/ACT3.md): a lobby, a gallery where the new people stand to be looked
/// at, a hall of guards with swords and helmets, two decks with a gap between them to shoot across, and a
/// room of electronics for the pulse disc. R63 adds the yard, and R64 the water.
/// </summary>
/// <remarks>
/// X runs east, Z south. The gallery is west of the lobby and the swords east of it; the decks run north, and
/// the electronics room lies along the east of them, so that it is the way round to the far deck.
/// The water is south of the lobby, and runs west from its pool.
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
        string swords = b.Box("swords", 10.2f, 0f, 26.2f, 12f, 0f, Top, Panelled, Dim);
        string near = b.Box("deck.near", 0f, -8.2f, 10f, -0.2f, 0f, Top, Deck, Railed);
        string gap = b.Box("gap", 0f, -18.2f, 10f, -8.2f, PitY, Top, Deck, Railed);
        string far = b.Box("deck.far", 0f, -26.2f, 10f, -18.2f, 0f, Top, Deck, Railed);
        string electronics = b.Box("electronics", 10.2f, -26.2f, 20.2f, -0.2f, 0f, Top, Plain, Dim);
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
            b.Lamp($"lamp.{room}.{x:0}.{z:0}", room, new Vector3(x, Top - 0.05f, z), room == lobby || room == gallery ? Lamp : Lamp * 1.35f, 10f);
        }

        // Along the north wall, facing whoever walks past. They are only to be looked at.
        for (int i = 0; i < Gallery.Count; i++)
        {
            b.Figure($"look.{Gallery[i]}", gallery, new Vector3(-1.9f - i * 1.8f, 0f, 1.6f), 180f, "idle", Gallery[i]);
        }

        // A wall across the near deck, so that the way to the yard and the electronics is out of sight of the men on the far one:
        // the shooting starts when the player steps round its east end.
        b.Prop("deck.screen", near, new Vector3(0f, 0f, -5.4f), new Vector3(8f, 2.4f, -5.2f), "concrete_wall");

        // Swords: one alone by the door, then two more behind cover with a man in a helmet. None of them faces the door.
        b.Prop("swords.table", swords, new Vector3(16.6f, 0f, 5f), new Vector3(18.6f, 0.9f, 6.2f), "wood_polished");
        b.Prop("swords.crate", swords, new Vector3(21f, 0f, 2f), new Vector3(22.2f, 1.1f, 3.2f), "crate_wood");
        Guard(b, "sword.1", swords, new Vector3(16f, 0f, 9.6f), -90f, sword: true);
        Guard(b, "sword.2", swords, new Vector3(24.4f, 0f, 4.6f), -135f, sword: true);
        Guard(b, "sword.3", swords, new Vector3(24.4f, 0f, 8f), -45f, sword: true);
        Guard(b, "helmet.1", swords, new Vector3(25f, 0f, 10.4f), -45f, sword: false);

        // Across the gap: two in helmets, looking this way. One with his back to the door for the quiet things.
        b.Prop("far.crate", far, new Vector3(6.4f, 0f, -20f), new Vector3(7.6f, 1f, -19f), "crate_metal");
        Guard(b, "helmet.2", far, new Vector3(3f, 0f, -20.4f), 180f, sword: false);
        Guard(b, "helmet.3", far, new Vector3(7f, 0f, -21.4f), 180f, sword: false);
        Guard(b, "back.turned", electronics, new Vector3(13f, 0f, -7.4f), 0f, sword: false);

        // Electronics: a camera and a microphone by the near door, and a gun on the wall further in.
        b.Device(new DeviceDef { Id = "proving.camera", Room = electronics, Position = new Vector3(20f, 2.7f, -6f), Kind = DeviceKind.Camera, YawDegrees = 90f, SweepDegrees = 50f, RangeMetres = 9f });
        b.Device(new DeviceDef { Id = "proving.mic", Room = electronics, Position = new Vector3(10.4f, 2.6f, -9f), Kind = DeviceKind.Microphone });
        Yard(b, near);
        Talk(b, gallery);
        Water(b, lobby);
        b.Pad("pad.electronics", electronics, new Vector3(13f, 0f, -12f), 0f);
        b.Pad("pad.far", far, new Vector3(5f, 0f, -24f), 180f);
        b.Mission = new MissionDef("PROVING")
        {
            Senses = new SensesDef { Vigilant = true },

            // One of each, to be tried as often as anybody likes: a mission has four, three or two.
            Favours = new FavoursDef(Favour.Shot, Favour.ThreeShots, Favour.Camera, Favour.Lights, Favour.Lock, Favour.Telephone, Favour.DroneGun, Favour.Smoke, Favour.Fight, Favour.Comms, Favour.Alarm, Favour.Distraction)
            {
                Counts = [12, 12, 12], Telephones = [new Vector3(-9f, 1f, -0.7f)], Front = new Vector3(5f, 1f, 7f),
            },
            Listening =
            [
                new ListenDef("talk.talker", 12f) { Lines = ["SHE WANTS IT MOVED BY FRIDAY.", "NO, NOT BY ROAD.", "THEN TELL HER YOURSELF."] },
            ],
            Grapples =
            [
                new GrappleDef("yard.up", new Vector3(-20.1f, 5.4f, -15f), new Vector3(-18.8f, LedgeY, -15f)),
                new GrappleDef("yard.down", new Vector3(-0.3f, 2.3f, -16.6f), new Vector3(-1.6f, 0f, -16.6f)),
            ],
            Loadout =
            [
                new LoadoutItem("lullaby"), new LoadoutItem("narwhal"), new LoadoutItem("thresher"), new LoadoutItem("katana"),
                new LoadoutItem("star", 8), new LoadoutItem("pulse_disc", 4), new LoadoutItem("mockingbird"), new LoadoutItem("long_ear"), new LoadoutItem("wren9_s"), new LoadoutItem("wren9"), new LoadoutItem("longacre"),
            ],
            DroneGuns = [new DroneGunDef("proving.gun", electronics, new Vector3(19.6f, 1.5f, -17f)) { RestYawDegrees = 90f, HiddenBy = new Vector3(0.8f, 0f, 0f), Damage = 3f, RangeMetres = 9f }, Tank],
        };

        problems = b.Problems;
        return b.Build();
    }

    /// <summary>The bottom of the bay's water, the height of its surface, and of the surface in the pocket of air half way.</summary>
    public const float PoolY = -4f, WaterY = -0.3f, PocketWaterY = -2f;

    private static readonly Vector3 UnderLamp = new(0.45f, 0.75f, 0.85f);

    /// <summary>
    /// The water (R64), south of the lobby: a dock, a pool with a ladder and a shelf to wade out on, a flooded passage west with a pocket
    /// of air half way, and a landing at the end that there is no other way to, with a man on it who doesn't expect anybody.
    /// </summary>
    private static void Water(LevelBuilder b, string lobby)
    {
        RoomLook tiled = new("concrete_wall", "floor_tiles", "concrete_wall");
        RoomDef Wet(RoomDef room) => room with { Ambient = Grey * 0.7f, WaterY = WaterY };
        RoomDef Flooded(RoomDef room) => room with { Ambient = Grey * 0.55f, WaterY = WaterY };
        string dock = b.Box("dock", 0f, 8.2f, 10f, 12.2f, 0f, Top, tiled, Lit);
        string pool = b.Box("pool", 0f, 12.2f, 10f, 22.2f, PoolY, Top, tiled, Wet);
        string shelf = b.Box("shelf", 0f, 22.2f, 10f, 25.2f, -1.1f, Top, tiled, Wet);
        string passage = b.Box("passage.1", -18.2f, 15.7f, -0.2f, 18.7f, PoolY, -1.6f, tiled, Flooded);
        string pocket = b.Box("pocket", -23.4f, 15.2f, -18.4f, 19.2f, PoolY, -0.5f, tiled, room => room with { Ambient = Grey * 0.7f, WaterY = PocketWaterY });
        string further = b.Box("passage.2", -45.6f, 15.7f, -23.6f, 18.7f, PoolY, -1.6f, tiled, Flooded);
        string basin = b.Box("basin", -51.8f, 14.2f, -45.8f, 20.2f, PoolY, Top, tiled, Wet);
        string landing = b.Box("landing", -61.8f, 14.2f, -51.8f, 20.2f, 0f, Top, tiled, Lit);
        b.Doorway(lobby, dock, new Vector2(2f, 8.1f), 1.4f, 2.2f, Plain, Swing);
        b.Link(dock, pool);
        b.Link(pool, shelf);
        b.Doorway(pool, passage, new Vector2(-0.1f, 17.2f), 1.8f, 2f, tiled);
        b.Doorway(passage, pocket, new Vector2(-18.3f, 17.2f), 1.8f, 2f, tiled);
        b.Doorway(pocket, further, new Vector2(-23.5f, 17.2f), 1.8f, 2f, tiled);
        b.Doorway(further, basin, new Vector2(-45.7f, 17.2f), 1.8f, 2f, tiled);
        b.Link(basin, landing);
        b.Ladder("pool.ladder", pool, new Vector2(6.6f, 12.2f), new Vector2(7.4f, 12.2f), PoolY, 0f, "ladder");

        foreach ((string room, float x, float z) in new[] { (dock, 5f, 10.2f), (pool, 5f, 17.2f), (shelf, 5f, 23.7f), (basin, -48.8f, 17.2f), (landing, -56.8f, 17.2f) })
        {
            b.Lamp($"lamp.{room}", room, new Vector3(x, Top - 0.05f, z), Lamp, 10f);
        }

        foreach ((string room, float x, float y) in new[] { (passage, -5f, -1.65f), (passage, -13f, -1.65f), (pocket, -20.9f, -0.55f), (further, -29f, -1.65f), (further, -39f, -1.65f) })
        {
            b.Lamp($"lamp.{room}.{-x:0}", room, new Vector3(x, y, 17.2f), UnderLamp, 7f, breakable: false);
        }

        Guard(b, "landing.guard", landing, new Vector3(-58f, 0f, 17.2f), 90f, sword: false);
    }

    /// <summary>
    /// The room for the distance microphone, west of the gallery with nobody on the way to it: dark where the player comes in, with a crate
    /// to crouch behind, and lit at the far end where one man walks about talking to another. Neither looks this way until he has cause to.
    /// </summary>
    private static void Talk(LevelBuilder b, string gallery)
    {
        string talk = b.Box("talk", -32.4f, 0f, -12.4f, 8f, 0f, Top, Plain, Dim);
        b.Doorway(gallery, talk, new Vector2(-12.3f, 4f), 1.6f, 2.2f, Plain, null);
        b.Lamp("lamp.talk", talk, new Vector3(-28.5f, Top - 0.05f, 4f), Lamp * 1.25f, 9f);
        b.Prop("talk.crate", talk, new Vector3(-18f, 0f, 2.8f), new Vector3(-17f, 0.7f, 5.2f), "crate_wood");
        b.Pad("talk.a", talk, new Vector3(-28f, 0f, 2f), 90f);
        b.Pad("talk.b", talk, new Vector3(-28f, 0f, 6f), 90f);
        b.Guard("talk.talker", talk, new Vector3(-28f, 0f, 2f), 90f, new GuardDef(GuardKind.Soldier, ["talk.a", "talk.b"]), "helmet_guard");
        b.Guard("talk.friend", talk, new Vector3(-26f, 0f, 0.9f), 135f, new GuardDef(GuardKind.Soldier), "helmet_guard");
    }

    private const float LedgeY = 3.2f, TankPivotY = 0.85f;

    /// <summary>The drone tank: round the crates in the middle of the yard, for ever.</summary>
    private static DroneGunDef Tank => new("proving.tank", "yard", new Vector3(-5f, TankPivotY, -6.5f))
    {
        RestYawDegrees = 90f, ArcDegrees = 55f, RangeMetres = 18f, Damage = 4f, SpinSeconds = 0.9f, Health = 320f, PlateDamage = 90f, RadiusMetres = 0.5f,
        Round = [new(-15f, TankPivotY, -6.5f), new(-15f, TankPivotY, -15f), new(-5f, TankPivotY, -15f), new(-5f, TankPivotY, -6.5f)],
    };

    /// <summary>
    /// The yard (R63), west of the near deck: a tank going round some crates, a man at a post with his back to the door,
    /// a locker by the door, a telephone, a ledge with no way up but a line, and a store with no light in it.
    /// </summary>
    private static void Yard(LevelBuilder b, string near)
    {
        string yard = b.Box("yard", -20.2f, -20.2f, -0.2f, -0.2f, 0f, 8f, Plain with { Ceiling = "concrete_wall", Wall = "concrete_wall" }, Dim);
        string store = b.Box("store", -20.2f, -26.4f, -13.2f, -20.4f, 0f, Top, Plain, room => room with { Ambient = new Vector3(0.05f) });
        b.Doorway(near, yard, new Vector2(-0.1f, -4f), 1.4f, 2.2f, Plain, Swing);
        b.Doorway(yard, store, new Vector2(-14.6f, -20.3f), 1.4f, 2.2f, Plain, null);
        foreach ((float x, float z) in new[] { (-5f, -5f), (-15f, -5f), (-5f, -15f), (-15f, -15f) })
        {
            b.Lamp($"lamp.yard.{-x:0}.{-z:0}", yard, new Vector3(x, 7.95f, z), Lamp * 1.3f, 15f);
        }

        b.Prop("yard.crates", yard, new Vector3(-12f, 0f, -12f), new Vector3(-8f, 1.7f, -9.5f), "crate_wood");
        b.Prop("yard.cover", yard, new Vector3(-3.4f, 0f, -5.4f), new Vector3(-2.2f, 1.2f, -3f), "crate_metal");
        b.Prop("yard.ledge", yard, new Vector3(-20.2f, 0f, -19f), new Vector3(-17.4f, LedgeY, -11f), "concrete_wall");
        b.Prop("yard.locker", yard, new Vector3(-6f, 0f, -0.8f), new Vector3(-4.8f, 1.95f, -0.2f), "lockers");
        b.Prop("yard.desk", yard, new Vector3(-9.8f, 0f, -1.1f), new Vector3(-8.2f, 0.8f, -0.2f), "wood_polished");
        b.Prop("yard.telephone", yard, new Vector3(-9.15f, 0.8f, -0.8f), new Vector3(-8.85f, 0.94f, -0.55f), "gun_black");
        b.Prop("store.locker", store, new Vector3(-20.2f, 0f, -25f), new Vector3(-19.6f, 1.95f, -23.8f), "lockers");

        // An alarm to be silenced (R66).
        b.Button("yard.alarm", yard, new Vector3(-20.17f, 1.3f, -7f), ButtonAction.Alarm, "button_hurt");
        b.Guard("yard.post", yard, new Vector3(-18.6f, 0f, -3f), 45f, new GuardDef(GuardKind.Soldier), "helmet_guard");
    }

    private static void Guard(LevelBuilder b, string id, string room, Vector3 at, float yaw, bool sword) =>
        b.Guard(id, room, at, yaw, new GuardDef(GuardKind.Soldier) { Sword = sword }, sword ? "sword_guard" : "helmet_guard");

    private static RoomDef Lit(RoomDef room) => room with { Ambient = Grey };

    /// <summary>As dim between its lamps as a mission's rooms are, so that the dark hides the player and a broken lamp matters.</summary>
    private static RoomDef Dim(RoomDef room) => room with { Ambient = new Vector3(0.18f, 0.18f, 0.2f) };

    private static RoomDef Railed(RoomDef room) => Dim(room) with { RailTexture = "railing", RailHeight = 1.1f };
}
