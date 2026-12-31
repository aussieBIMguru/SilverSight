using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

/// <summary>
/// The test bay for SUBWAY's rules (R46): a station with a platform and two tunnels, a train through each on
/// a clock, nooks in the walls, a live rail on the south line, a man who works beside the north one, a vent
/// men come down out of, and a tall shaft where they come down from something that moves.
/// </summary>
/// <remarks>X runs along the lines, east; Z south. North line, then the platform between, then the south line.</remarks>
public static class TracksBay
{
    /// <summary>The bay name that asks for it, and the pad it starts at.</summary>
    public const string Bay = "tracks", StartPad = "bay.tracks";

    /// <summary>The two lines, the platform, the shaft, the signals' switch, and what the rope hangs from in the shaft.</summary>
    public const string North = "north", South = "south", Platform = "platform", Shaft = "shaft", Switch = "signals", Hoist = "hoist";

    /// <summary>The waves that come down the vent and the shaft.</summary>
    public const int VentWave = 3, ShaftWave = 4;

    /// <summary>How long the lines are, and how far apart the nooks along each.</summary>
    public const float Length = 72f, NookEvery = 12f;

    private const float Bed = -0.5f, Top = 4.4f, Wide = 3.4f, Nook = 1.3f, PlatformDeep = 8f;
    private static readonly RoomLook Tunnel = new("tunnel_brick", "rail_bed", "tunnel_brick");
    private static readonly RoomLook Tiled = new("wall_tiles", "floor_tiles", "concrete_wall");
    private static readonly RoomLook Bare = new("concrete_wall", "concrete_floor", "concrete_wall");
    private static readonly Vector3 Warm = new(0.95f, 0.88f, 0.7f), Dim = new(0.16f, 0.16f, 0.19f), Grey = new(0.4f, 0.4f, 0.42f);

    /// <summary>Builds the bay. Any trouble the builder had is in <paramref name="problems"/>.</summary>
    public static LevelDef Build(out IReadOnlyList<string> problems)
    {
        LevelBuilder b = new("tracks-bay");
        string platform = b.Box(Platform, 20f, 0f, 52f, PlatformDeep, 0f, Top, Tiled, r => r with { Ambient = Grey });
        TrainDef north = Line(b, North, -Wide, 0f, nooksAt: -Wide - Nook, eastward: true, first: 12f, signals: Switch);
        TrainDef south = Line(b, South, PlatformDeep, PlatformDeep + Wide, nooksAt: PlatformDeep + Wide, eastward: false, first: 27f, signals: null);
        b.Pad(StartPad, platform, new Vector3(36f, 0f, 4f), 90f);
        for (int i = 0; i < 4; i++)
        {
            b.Lamp($"lamp.platform.{i}", platform, new Vector3(24f + i * 8f, Top - 0.05f, 4f), Warm, 8f);
        }

        // A ramp off each end of the platform's edge: people who can't jump half a metre still get up.
        Ramp(b, platform, North, 19f, -1.6f);
        Ramp(b, platform, South, 19f, PlatformDeep + 1.6f);
        b.Device(new DeviceDef { Id = Switch, Room = platform, Position = new Vector3(51.9f, 1.3f, 6f), Kind = DeviceKind.BreakerBox });

        // A live rail along the far side of the south line, with a gap in it opposite the platform's middle.
        LiveRailDef rail = new([South], 2f, 34f, PlatformDeep + 2.6f, PlatformDeep + 2.85f, Bed + 0.22f);
        LiveRailDef[] rails = [rail, rail with { X0 = 38f, X1 = Length - 2f }];
        for (int i = 0; i < rails.Length; i++)
        {
            b.Scenery($"live.{i}", South, new Vector3(rails[i].X0, Bed, rails[i].Z0), new Vector3(rails[i].X1, rails[i].TopY, rails[i].Z1), "live_rail");
        }

        // A man whose round is the north line, from end to end.
        b.Pad("walk.w", North, new Vector3(4f, Bed, -1.2f), -90f);
        b.Pad("walk.e", North, new Vector3(68f, Bed, -1.2f), 90f);
        b.Guard("guard.walk", North, new Vector3(4f, Bed, -1.2f), -90f, new GuardDef(GuardKind.Soldier, Route: ["walk.w", "walk.e"]));

        // The vent over the platform's west end.
        b.Scenery("vent", platform, new Vector3(22.9f, Top - 0.03f, 3.4f), new Vector3(24.1f, Top - 0.01f, 4.6f), "vent_open", 1.2f);
        b.Pad("land.vent", platform, new Vector3(23.5f, 0f, 4f), -90f);
        b.Guard("rope.vent.0", platform, new Vector3(21f, 0f, 1f), -90f, new GuardDef(GuardKind.Soldier, Wave: VentWave, Hidden: true));
        b.Guard("rope.vent.1", platform, new Vector3(21f, 0f, 7f), -90f, new GuardDef(GuardKind.Soldier, Wave: VentWave, Hidden: true));

        // The shaft, off the platform's east end: fifteen metres to something that crosses it overhead.
        string shaft = b.Box(Shaft, 52.3f, -2f + 2.2f, 66f, PlatformDeep - 0.2f, 0f, 18f, Bare, r => r with { Ambient = Grey });
        b.Doorway(platform, shaft, new Vector2(52.15f, 2.4f), 1.6f, 2.4f, Bare);
        b.Lamp("lamp.shaft", shaft, new Vector3(59f, 9f, 7.4f), Warm, 14f);
        b.Passing(Hoist, shaft, new Vector3(56f, 15f, 3f), new Vector3(59f, 16f, 5f), "hazard_stripes");
        b.Pad("land.shaft", shaft, new Vector3(57.5f, 0f, 4f), 90f);
        b.Guard("rope.shaft.0", shaft, new Vector3(65f, 0f, 1.4f), 90f, new GuardDef(GuardKind.Soldier, Wave: ShaftWave, Hidden: true));
        b.Guard("rope.shaft.1", shaft, new Vector3(65f, 0f, 6.6f), 90f, new GuardDef(GuardKind.Soldier, Wave: ShaftWave, Hidden: true));

        b.Mission = new MissionDef("TRACKS")
        {
            Goggles = new GogglesDef(),
            Drops =
            [
                new DropDef(VentWave, [new DropLine("land.vent", Top)]) { Box = [40f, 0f, 51f, PlatformDeep] },
                new DropDef(ShaftWave, [new DropLine("land.shaft", 15f) { From = Hoist }]) { Box = [52.4f, 0f, 66f, PlatformDeep] },
            ],
            Loadout = [new LoadoutItem("crimson8"), new LoadoutItem("longacre_s"), new LoadoutItem("flashbang", 4)],
        };
        problems = b.Problems;
        return b.Build() with { Trains = [north, south], LiveRails = rails };
    }

    // One tunnel, a nook in its outer wall every so often with a lamp by it, and its train.
    private static TrainDef Line(LevelBuilder b, string id, float z0, float z1, float nooksAt, bool eastward, float first, string? signals)
    {
        b.Box(id, 0f, z0, Length, z1, Bed, Top, Tunnel, r => r with { Ambient = Dim });
        b.Link(id, Platform);
        bool northSide = nooksAt < z0;
        List<string> refuges = [];
        List<TrainSignalDef> lamps = [];
        for (int i = 0; i * NookEvery + 6f < Length; i++)
        {
            float x = 6f + i * NookEvery;
            string nook = b.Box($"{id}.nook.{i}", x - 0.8f, nooksAt, x + 0.8f, nooksAt + Nook, Bed, Bed + 2.3f, Tunnel, r => r with { Ambient = Dim });
            b.Link(id, nook);
            b.Pad($"{id}.refuge.{i}", nook, new Vector3(x, Bed, nooksAt + Nook / 2f), northSide ? 180f : 0f);
            refuges.Add($"{id}.refuge.{i}");

            float wall = northSide ? z0 : z1 - 0.06f;
            Vector3 min = new(x + 1f, Bed + 1.9f, wall), max = new(x + 1.2f, Bed + 2.1f, wall + 0.06f);
            b.Staged($"{id}.red.{i}", id, min, max, "lamp_red_glow", 0.2f);
            b.Staged($"{id}.green.{i}", id, min, max, "lamp_green_glow", 0.2f);
            lamps.Add(new TrainSignalDef(x, $"{id}.red.{i}", $"{id}.green.{i}"));
        }

        for (int end = 0; end < 2; end++)
        {
            // Where the tunnel goes on out of sight.
            float x = end == 0 ? 0f : Length - 0.02f;
            b.Scenery($"{id}.dark.{end}", id, new Vector3(x, Bed, z0), new Vector3(x + 0.02f, Top, z1), "tunnel_dark");
        }

        const float away = 160f;
        return new TrainDef(id, [id])
        {
            FromX = eastward ? -away : Length + away,
            ToX = eastward ? Length + 50f : -50f,
            Z0 = z0 + 0.35f,
            Z1 = z1 - 0.35f,
            FloorY = Bed,
            FirstSeconds = first,
            Refuges = [.. refuges],
            Signals = [.. lamps],
            SignalsFrom = signals,
            DueLabel = "TRAIN",
            WarnMessage = "TRAIN COMING. GET INTO A NOOK",
            StruckMessage = "STRUCK BY A TRAIN",
        };
    }

    // From the bed up to the platform's level, along the platform's west end wall.
    private static void Ramp(LevelBuilder b, string platform, string line, float x, float z)
    {
        bool north = z < 0f;
        float side = north ? 0f : PlatformDeep;
        string foot = $"{line}.ramp";
        b.Room(new RoomDef
        {
            Id = foot,
            Outline = [new Vector2(x - 3f, north ? side : side - 1.4f), new Vector2(x + 1f, north ? side : side - 1.4f), new Vector2(x + 1f, north ? side + 1.4f : side), new Vector2(x - 3f, north ? side + 1.4f : side)],
            FloorY = Bed,
            CeilingY = Top,
            FloorGradient = new Vector2(-Bed / 4f, 0f),
            FloorAnchor = new Vector2(x - 3f, side),
            Look = Tunnel,
            Ambient = Dim,
        });
        b.Link(foot, platform);
        b.Link(foot, line, sloping: true);
    }
}
