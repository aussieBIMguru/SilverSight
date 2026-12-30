using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The second half: down to the pumps, across the great cavern, through the rooms with the server in them, to the place
// where Sparrow is waiting, and out.
public static partial class Underworks
{
    /// <summary>Ids of the second half, in the order they are come to.</summary>
    public const string Slope = "slope", Pumps = "pumps", Generators = "generators", PumpHole = "pumps.hole", Tunnel = "tunnel", GreatNear = "great.near", GreatWest = "great.span.w", GreatIsland = "great.island",
        GreatEast = "great.span.e", GreatFar = "great.far", GreatLedge = "great.ledge", Lobby = "lobby", RelayTwoRoom = "relay.two.room", Planning = "planning", Servers = "servers", ServersBack = "servers.back", Ready = "ready";

    /// <summary>Ids of the arena, and of the way out of it.</summary>
    public const string ArenaNear = "arena.near", ArenaPit = "arena.pit", ArenaFar = "arena.far", AlcoveNorth = "arena.alcove.n", AlcoveSouth = "arena.alcove.s", Hidden = "hidden", Shaft = "shaft", Light = "light";

    /// <summary>Doors that matter, as points in plan: into the rooms with the server, out of them, into the arena, and the one nobody admits to opening.</summary>
    public static readonly Vector2 ServerBlockDoor = new(224.15f, 66f), ReadyDoor = new(268.15f, 66f), ArenaDoor = new(278.15f, 66f), SecretDoor = new(288f, 86.15f);

    private static void BuildLower(LevelBuilder b)
    {
        const float y = LowerY;

        // Down through raw rock, bending once.
        b.Box($"{Slope}.top", 143f, 31.3f, 149f, 37f, UpperY, UpperY + 4f, Rock, InRock);
        b.Box($"{Slope}.1", 143.5f, 37f, 148.5f, 45f, UpperY, UpperY + 4f, Rock, room => InRock(room) with { FloorGradient = new Vector2(0f, -0.25f) });
        b.Box($"{Slope}.2", 143.5f, 45f, 148.5f, 53f, UpperY - 2f, UpperY + 2f, Rock, room => InRock(room) with { FloorGradient = new Vector2(0f, -0.25f) });
        b.Doorway(Lab, $"{Slope}.top", new Vector2(146f, 31.15f), 1.8f, 2.4f, Frame, Steel);
        b.Link($"{Slope}.top", $"{Slope}.1", sloping: true);
        b.Link($"{Slope}.1", $"{Slope}.2", sloping: true);

        // Where the water is kept out and the lights are kept on: two caves with the machines stood straight on the rock.
        b.Box(Pumps, 130f, 53f, 156f, 74f, y, y + 9f, Rock, room => InRock(room) with { Hum = 0.8f });
        b.Box(PumpHole, 122f, 60f, 130f, 65f, y, y + 3.4f, Rock, InRock);
        b.Box(Generators, 156f, 57f, 174f, 78f, y, y + 7f, Rock, room => InRock(room) with { Hum = 1f });
        b.Box(Tunnel, 174f, 62f, 182f, 67f, y, y + 3.6f, Rock, InRock);
        b.Link($"{Slope}.2", Pumps, sloping: true);
        b.Link(Pumps, PumpHole);
        b.Link(Pumps, Generators);
        b.Link(Generators, Tunnel);

        // The great cavern: a rim either side, an island of rock in the middle, a span to it and another on, out of line
        // with the first, and a ledge along the north wall for whoever wants to look down on all of it.
        const float roof = y + 20f;
        b.Box(GreatNear, 182f, 50f, 192f, 84f, y, y + 14f, Rock, InRock);
        b.Box(GreatWest, 192f, 60f, 200f, 63.6f, y, roof, Span, InRock);
        b.Box(GreatIsland, 200f, 57f, 208f, 75f, y, roof, Rock, InRock);
        b.Box(GreatEast, 208f, 69f, 216f, 72.6f, y, roof, Span, InRock);
        b.Box(GreatFar, 216f, 50f, 224f, 84f, y, y + 14f, Rock, InRock);
        b.Box("great.pit.n", 192f, 44f, 216f, 57f, AbyssY, roof, Rock, Deep);
        b.Box("great.pit.nw", 192f, 57f, 200f, 60f, AbyssY, roof, Rock, Deep);
        b.Box("great.pit.ne", 208f, 57f, 216f, 69f, AbyssY, roof, Rock, Deep);
        b.Box("great.pit.s", 192f, 75f, 216f, 92f, AbyssY, roof, Rock, Deep);
        b.Box("great.pit.sw", 192f, 63.6f, 200f, 75f, AbyssY, roof, Rock, Deep);
        b.Box("great.pit.se", 208f, 72.6f, 216f, 75f, AbyssY, roof, Rock, Deep);
        b.Box(GreatLedge, 196f, 40f, 216f, 44f, y + 3f, y + 12f, Rock, InRock);
        IReadOnlyList<string> up = b.Steps("great.steps", new Vector2(216f, 50f), -Vector2.UnitY, Vector2.UnitX, 3f, 15, 0.4f, y, 0.2f, y + 12f, Rock, InRock);
        b.Box("great.landing", 216f, 40f, 219f, 44f, y + 3f, y + 12f, Rock, InRock);
        foreach ((string from, string to) in ((string, string)[])
        [
            (Tunnel, GreatNear), (GreatNear, GreatWest), (GreatWest, GreatIsland), (GreatIsland, GreatEast), (GreatEast, GreatFar), (GreatFar, up[0]), (up[^1], "great.landing"), ("great.landing", GreatLedge),
            (GreatNear, "great.pit.n"), (GreatNear, "great.pit.nw"), (GreatNear, "great.pit.sw"), (GreatNear, "great.pit.s"), (GreatFar, "great.pit.n"), (GreatFar, "great.pit.ne"), (GreatFar, "great.pit.se"), (GreatFar, "great.pit.s"),
            (GreatWest, "great.pit.nw"), (GreatWest, "great.pit.sw"), (GreatEast, "great.pit.ne"), (GreatEast, "great.pit.se"), (GreatIsland, "great.pit.n"), (GreatIsland, "great.pit.s"), (GreatIsland, "great.pit.nw"),
            (GreatIsland, "great.pit.ne"), (GreatIsland, "great.pit.sw"), (GreatIsland, "great.pit.se"), ("great.pit.n", "great.pit.nw"), ("great.pit.n", "great.pit.ne"), ("great.pit.s", "great.pit.sw"), ("great.pit.s", "great.pit.se"),
            (GreatLedge, "great.pit.n"),
        ])
        {
            b.Link(from, to);
        }

        // The rooms the plans are in: a lobby, the second relay, the planning room, the server, and a cupboard of a room
        // behind it for whoever comes that way.
        const float head = y + 3.4f;
        b.Box(Lobby, 224.3f, 58f, 236f, 74f, y, head, Finished, InShelter);
        b.Box(RelayTwoRoom, 224.3f, 48f, 236f, 57.7f, y, head, Poured, InShelter);
        b.Box(Planning, 236.3f, 56f, 252f, 74f, y, head, Finished, InShelter);
        b.Box(Servers, 252.3f, 56f, 268f, 76f, y, head, Finished with { Floor = "deck_plate" }, room => InShelter(room) with { Hum = 0.9f });
        b.Box(ServersBack, 256f, 76.3f, 264f, 82f, y, head, Poured, InShelter);
        b.Box(Ready, 268.3f, 60f, 278f, 72f, y, head, Poured, InShelter);
        b.Doorway(GreatFar, Lobby, ServerBlockDoor, 1.8f, 2.5f, Frame, new DoorDef(DoorKind.Slide, "door_blast", 1.1f, 0f, Locked: true));
        b.Doorway(Lobby, RelayTwoRoom, new Vector2(230f, 57.85f), 1.4f, 2.3f, Frame, Steel);
        b.Doorway(Lobby, Planning, new Vector2(236.15f, 70f), 1.6f, 2.4f, Frame, Steel);
        b.Doorway(Planning, Servers, new Vector2(252.15f, 60f), 1.6f, 2.4f, Frame, Steel);
        b.Doorway(Servers, ServersBack, new Vector2(260f, 76.15f), 1.6f, 2.4f, Frame, Steel);
        b.Doorway(Servers, Ready, ReadyDoor, 1.8f, 2.5f, Frame, new DoorDef(DoorKind.Slide, "door_blast", 1.1f, 0f, Locked: true));
    }

    private static void BuildArena(LevelBuilder b)
    {
        const float y = LowerY, roof = y + 15f;

        // Two floors of rock with a chasm between them, and either end of the far one a way in that can't be seen into.
        b.Box(ArenaNear, 278.3f, 52f, 294f, 86f, y, roof, Rock, InRock);
        b.Box(ArenaPit, 294f, 46f, 304f, 92f, AbyssY, roof, Rock, Deep);
        b.Box(ArenaFar, 304f, 52f, 324f, 86f, y, roof, Rock, InRock);
        b.Box(AlcoveNorth, 314f, 46f, 324f, 52f, y, y + 4f, Rock, InRock);
        b.Box(AlcoveSouth, 314f, 86f, 324f, 92f, y, y + 4f, Rock, InRock);
        b.Doorway(Ready, ArenaNear, ArenaDoor, 2f, 2.6f, Frame, Steel with { Locked = true });
        b.Link(ArenaNear, ArenaPit);
        b.Link(ArenaPit, ArenaFar);
        b.Link(ArenaFar, AlcoveNorth);
        b.Link(ArenaFar, AlcoveSouth);

        // Behind the south wall: a passage up to a shaft, a ladder, and the moon at the top of it.
        const float tall = 3.2f;
        b.Box(Hidden, 286.4f, 86.3f, 289.6f, 94f, y, y + tall, Poured, InRock);
        string last = Hidden;
        for (int i = 0; i < 4; i++)
        {
            float z = 94f + i * 6f, floor = y + i;
            string piece = b.Box($"{Hidden}.up.{i + 1}", 286.4f, z, 289.6f, z + 6f, floor, floor + tall + 1f, Poured, room => InRock(room) with { FloorGradient = new Vector2(0f, 1f / 6f) });
            b.Link(last, piece, sloping: true);
            last = piece;
        }

        b.Box(Shaft, 285.6f, 118f, 290.4f, 122f, ShaftY, LightY + 3f, Poured, room => InRock(room) with { Ambient = new Vector3(0.16f, 0.19f, 0.27f) });
        b.Box(Light, 283f, 122f, 293f, 131f, LightY, LightY + 3f, new RoomLook("hedge", "lawn", "hedge"), AtNight);
        b.Link(last, Shaft, sloping: true);
        b.Link(Shaft, Light);
        b.Ladder("out", Shaft, new Vector2(287.4f, 122f), new Vector2(288.6f, 122f), ShaftY, LightY, "ladder");
        b.Doorway(ArenaNear, Hidden, SecretDoor, 2f, 2.6f, Rock, new DoorDef(DoorKind.Slide, Stone, SecretSlideSeconds, 0f, Locked: true) { Secret = true });
    }

    /// <summary>Up in the wood beyond the mansion's wall, on the same night as the dinner (Gavin, 29 Dec 2026): the mansion's own dark.</summary>
    private static RoomDef AtNight(RoomDef room) => room with
    {
        OpenSky = true, Ambient = NightTuning.Default.OutdoorAmbient * 4.6f, Fog = new FogDef(NightTuning.Default.Horizon, 20f, 90f), TextureMetres = 3f, LightCell = 3f,
    };
}
