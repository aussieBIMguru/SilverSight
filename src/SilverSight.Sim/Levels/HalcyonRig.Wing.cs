using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

public static partial class HalcyonRig
{
    /// <summary>
    /// The secure wing, south of the drill hall: the <c>devices</c> bay. A lobby watched by a camera, an
    /// office behind a blue-card door with a vision panel, a dark vault behind an amber one with a spotlight
    /// sweeping it, and a locked closet that holds the breaker box. Each watching eye can be got past in more
    /// than one way; the quiet ways leave nothing for a guard to find.
    /// </summary>
    /// <remarks>
    /// The chain, so nothing can lock you out: the jammer and the blue card are in the lobby; blue opens the
    /// office, which holds the decoder, the closet's key and (round a glass screen, or through it) the amber
    /// card; amber opens the vault, which holds the red card. A test walks it (<c>LockCheck</c>).
    /// </remarks>
    private static void BuildWing(LevelBuilder b, RigGuards who)
    {
        const float north = 5.6f, south = 11.9f, top = 3.2f;
        DoorDef secure = SlidingDoor with { Locked = true, Window = true, HoldSeconds = 6f };

        string lobby = b.Box("wing.lobby", -5.6f, north, -0.6f, south, 0f, top, Interior);
        string office = b.Box("wing.office", -10.2f, north, -5.9f, south, 0f, top, Interior with { Wall = "metal_panel" });
        string vault = b.Box("wing.vault", -14f, north, -10.5f, south, 0f, top, Plant,
            r => r with { Ambient = new Vector3(0.03f, 0.03f, 0.04f), Fog = new FogDef(new Vector3(0.02f, 0.02f, 0.03f), 2f, 14f) });
        string closet = b.Box("wing.closet", -0.3f, 8f, 2.2f, south, 0f, 2.8f, Interior with { Floor = "concrete_floor" });

        b.Doorway("move.hall", lobby, new Vector2(-3f, 5.45f), 1.2f, 2.1f, Frame, SlidingDoor);
        b.Doorway(lobby, office, new Vector2(-5.75f, 8.7f), 1.2f, 2.1f, Frame, secure);
        b.Doorway(office, vault, new Vector2(-10.35f, 8.7f), 1.2f, 2.1f, Frame, secure with { Texture = "door_blast" });
        b.Doorway(lobby, closet, new Vector2(-0.45f, 10.4f), 1f, 2.1f, Frame, SwingDoor with { Locked = true, Texture = "door_wood" });

        // A back way out of the office, with no handle on the lobby side.
        b.Doorway(office, lobby, new Vector2(-5.75f, 11.1f), 1f, 2.1f, Frame, SwingDoor with { OneWay = true });

        b.Lamp("wing.lobby.1", lobby, new Vector3(-3.1f, top - 0.15f, 7.2f), CoolLamp, 7f);
        b.Lamp("wing.lobby.2", lobby, new Vector3(-3.1f, top - 0.15f, 10.4f), CoolLamp, 7f);
        b.Lamp("wing.office.1", office, new Vector3(-8f, top - 0.15f, 8.2f), WarmLamp, 7f);
        b.Lamp("wing.closet.1", closet, new Vector3(1f, 2.65f, 10f), WarmLamp, 5f);

        // The lobby: a camera over the south wall sweeps the room and the office door.
        b.Device(new DeviceDef
        {
            Id = "wing.camera", Room = lobby, Position = new Vector3(-3.1f, 2.75f, 11.7f), Kind = DeviceKind.Camera,
            YawDegrees = 0f, SweepDegrees = 70f, PeriodSeconds = 7f, RangeMetres = 9f, ConeDegrees = 54f,
        });
        b.Device(new DeviceDef
        {
            Id = "wing.reader.office", Room = lobby, Position = new Vector3(-5.57f, 1.3f, 7.7f), Kind = DeviceKind.CardReader,
            Card = CardLevel.Blue, Door = new Vector2(-5.75f, 8.7f),
        });
        b.Device(new DeviceDef
        {
            Id = "wing.lock.closet", Room = lobby, Position = new Vector3(-0.63f, 1.2f, 9.6f), Kind = DeviceKind.KeyLock,
            Key = "wing.key.closet", Door = new Vector2(-0.45f, 10.4f),
        });
        b.Button("wing.alarm", lobby, new Vector3(-0.63f, 1.3f, 6.6f), ButtonAction.Alarm, "button_hurt");
        b.Prop("wing.lobby.crate", lobby, new Vector3(-5.3f, 0f, 9.9f), new Vector3(-4.5f, 0.8f, 10.5f), "crate_metal", 0.8f);
        b.Item("wing.jammer", lobby, new Vector3(-1.3f, 0f, 6.2f), ItemKind.Jammer);
        b.Item("wing.card.blue", lobby, new Vector3(-4.1f, 0f, 10.2f), ItemKind.Card, CardLevel.Blue);

        // The closet: the breaker box for the camera and the spotlight.
        b.Device(new DeviceDef
        {
            Id = "wing.breaker", Room = closet, Position = new Vector3(2.17f, 1.3f, 10f), Kind = DeviceKind.BreakerBox,
            Links = ["wing.camera", "wing.spot"],
        });

        // The office: a microphone in the ceiling, a desk, and the amber card behind a glass screen with a
        // gap at its west end. Walk round, or put a bullet through it.
        b.Device(new DeviceDef { Id = "wing.mic", Room = office, Position = new Vector3(-8f, 2.5f, 5.66f), Kind = DeviceKind.Microphone });
        b.Device(new DeviceDef
        {
            Id = "wing.reader.vault", Room = office, Position = new Vector3(-10.17f, 1.3f, 7.7f), Kind = DeviceKind.CardReader,
            Card = CardLevel.Amber, Door = new Vector2(-10.35f, 8.7f),
        });
        b.Prop("wing.office.desk", office, new Vector3(-8.8f, 0f, 6.4f), new Vector3(-6.9f, 0.9f, 7.1f), "console");
        b.Glass("wing.office.screen", office, new Vector3(-9.1f, 0f, 9.98f), new Vector3(-6.9f, 2.4f, 10.02f));
        b.Item("wing.decoder", office, new Vector3(-6.5f, 0f, 6.2f), ItemKind.Decoder);
        b.Item("wing.key.closet", office, new Vector3(-9.7f, 0f, 6.3f), ItemKind.Key);
        b.Item("wing.card.amber", office, new Vector3(-8f, 0f, 10.9f), ItemKind.Card, CardLevel.Amber);

        // The vault: no lamps, one spotlight turning over the floor, and the red card at the far end.
        b.MovingLight(new MovingLightDef
        {
            Id = "wing.spot", Room = vault, Position = new Vector3(-12.2f, top - 0.2f, 8.7f), Kind = MovingLightKind.Spin,
            Colour = new Vector3(1.7f, 1.7f, 1.5f), Range = 7f, ConeDegrees = 46f, PitchDegrees = -58f, PeriodSeconds = 6f, Spotlight = true,
        });
        b.Prop("wing.vault.crate", vault, new Vector3(-13.7f, 0f, 9.4f), new Vector3(-12.8f, 1f, 10.3f), "crate_metal");
        b.Item("wing.card.red", vault, new Vector3(-12.2f, 0f, 11.2f), ItemKind.Card, CardLevel.Red);

        b.Pad("bay.devices", "move.hall", new Vector3(-3f, 0f, 4.1f), 180f);
        if (who != RigGuards.Wing)
        {
            return;
        }

        // One walks between the office and the lobby with a blue card on him; one stands in the dark of the
        // vault with an amber. Knocking either out is another way to a card.
        b.Pad("wing.post.office", office, new Vector3(-7.9f, 0f, 8.3f), -90f);
        b.Pad("wing.post.lobby", lobby, new Vector3(-2.2f, 0f, 8.6f), 90f);
        b.Pad("wing.post.vault", vault, new Vector3(-13.2f, 0f, 6.6f), 180f);
        b.Guard("wing.guard.office", office, new Vector3(-7.9f, 0f, 8.3f), -90f,
            new GuardDef(GuardKind.Soldier, ["wing.post.office", "wing.post.lobby"], Carries: CardLevel.Blue));
        b.Guard("wing.guard.vault", vault, new Vector3(-13.2f, 0f, 6.6f), 180f,
            new GuardDef(GuardKind.Soldier, ["wing.post.vault"], Carries: CardLevel.Amber));
    }
}
