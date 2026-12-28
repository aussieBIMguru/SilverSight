using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The two lines: their beds, the nooks in their walls with a lamp by each, the live rail, the siding, and the
// trains. Every speed and time is a first guess.
public static partial class Subway
{
    /// <summary>The pieces of each line's bed, west to east.</summary>
    public const string NorthFirst = "north.1", NorthRun = "north.run", NorthJunction = "north.2", SouthJunction = "south.2", SouthRun = "south.run", SouthLost = "south.3";

    /// <summary>Where a stalled works train has been put out of the way.</summary>
    public const string Siding = "siding";

    /// <summary>Where the runs between stations begin and end, as X.</summary>
    public const float NorthRunX0 = 42f, NorthRunX1 = 80f, SouthRunX0 = 126f, SouthRunX1 = 160f;

    private const float NorthWest = -2f, NorthEast = 128f, SouthWest = 78f, SouthEast = 214f;

    // The nooks, by their middles: those in a line's north wall and those in its south.
    private static readonly float[] NorthLineNorth = [8f, 20f, 32f, 48f, 60f, 72f, 90f, 102f, 114f], NorthLineSouth = [54f, 66f];
    private static readonly float[] SouthLineNorth = [131f, 141f, 151f], SouthLineSouth = [90f, 102f, 114f];

    // The two ways between the south run and its siding.
    private static readonly float[] SidingGaps = [136.5f, 151.5f];

    /// <summary>What the lamps by the nooks need before they say anything: the signal cabin's switch.</summary>
    public const string Signals = "cabin.switch";

    private static TrainDef[] BuildLines(LevelBuilder b)
    {
        List<string> northRefuges = [], southRefuges = [];
        List<TrainSignalDef> northLamps = [], southLamps = [];
        foreach (float x in NorthLineNorth)
        {
            Nook(NorthLine, NorthBedAt(x), x, true, northRefuges, northLamps);
        }

        foreach (float x in NorthLineSouth)
        {
            Nook(NorthLine, NorthBedAt(x), x, false, northRefuges, northLamps);
        }

        foreach (float x in SouthLineNorth)
        {
            Nook(SouthLine, SouthBedAt(x), x, true, southRefuges, southLamps);
        }

        foreach (float x in SouthLineSouth)
        {
            Nook(SouthLine, SouthBedAt(x), x, false, southRefuges, southLamps);
        }

        // And off the rails altogether, for whoever is nearer to that than to a nook.
        // Every few metres along a platform: up on to it is two strides, and along the rails to a nook may be twenty.
        Along(northRefuges, "first.edge", First, 1.2f, 5f, 10.6f, 18f, 28f);
        Along(northRefuges, "junction.edge.n", JunctionNorth, 1.2f, 93f, 102.6f, 112f, 119f);
        Along(southRefuges, "junction.edge.s", JunctionSouth, 18.8f, 86f, 93f, 102.6f, 112f);
        Along(southRefuges, "lost.edge.n", LostNorth, 18.8f, 172.6f, 179f, 187f, 192f, 199f);
        Along(southRefuges, "lost.edge.s", LostSouth, 24.8f, 172.6f, 179f, 187f, 191f, 199f);
        Aside(northRefuges, "first.aside", First, 36.8f, 1.2f);
        Aside(northRefuges, "junction.aside.n", JunctionNorth, 85.2f, 1.2f);
        Aside(southRefuges, "junction.aside.s", JunctionSouth, 120.8f, 18.8f);
        Aside(southRefuges, "lost.aside.nw", LostNorth, 165.4f, 18.8f);
        Aside(southRefuges, "lost.aside.sw", LostSouth, 165.4f, 24.8f);
        Aside(southRefuges, "lost.aside.ne", LostNorth, 208.6f, 18.8f);
        Aside(southRefuges, "lost.aside.se", LostSouth, 208.6f, 24.8f);
        foreach (float x in SidingGaps)
        {
            string id = FormattableString.Invariant($"siding.aside.{x:0}");
            b.Pad(id, Siding, new Vector3(x, BedY, 24.7f), 0f);
            southRefuges.Add(id);
        }

        End("north.w", NorthFirst, NorthWest, NorthZ0, NorthZ1, FirstTop);
        End("north.e", NorthJunction, NorthEast - 0.02f, NorthZ0, NorthZ1, JunctionTop);
        End("south.w", SouthJunction, SouthWest, SouthZ0, SouthZ1, JunctionTop);
        End("south.e", SouthLost, SouthEast - 0.02f, SouthZ0, SouthZ1, LostTop);

        TrainDef any = new(string.Empty, [])
        {
            FromX = 0f, ToX = 0f, Z0 = 0f, Z1 = 0f, FloorY = BedY, SignalsFrom = Signals, DueLabel = "TRAIN",
            WarnMessage = "A TRAIN IS COMING. GET OFF THE LINE", StruckMessage = "STRUCK BY A TRAIN",
        };
        return
        [
            any with
            {
                Id = NorthLine, Rooms = [NorthFirst, NorthRun, NorthJunction], FromX = NorthWest - 170f, ToX = NorthEast + 46f, Z0 = NorthZ0 + TrainInset, Z1 = NorthZ1 - TrainInset,
                Speed = 20f, EverySeconds = 25f, FirstSeconds = 9f, DueSeconds = 6f, Refuges = [.. northRefuges], Signals = [.. northLamps],
            },
            any with
            {
                Id = SouthLine, Rooms = [SouthJunction, SouthRun, SouthLost], FromX = SouthEast + 200f, ToX = SouthWest - 46f, Z0 = SouthZ0 + TrainInset, Z1 = SouthZ1 - TrainInset,
                Speed = 26f, EverySeconds = 21f, FirstSeconds = 15f, DueSeconds = 6f, Refuges = [.. southRefuges], Signals = [.. southLamps],
            },
        ];

        void Nook(string line, string bed, float x, bool north, List<string> refuges, List<TrainSignalDef> lamps)
        {
            float z0 = line == NorthLine ? NorthZ0 : SouthZ0, z1 = line == NorthLine ? NorthZ1 : SouthZ1;
            float near = north ? z0 - NookDeep : z1, wall = north ? z0 : z1 - 0.07f;
            string id = FormattableString.Invariant($"{line}.nook.{x:0}.{(north ? "n" : "s")}");
            b.Box(id, x - NookWide / 2f, near, x + NookWide / 2f, near + NookDeep, BedY, BedY + NookHigh, Tunnel with { Floor = "concrete_floor" }, Lit(0.05f));
            b.Link(bed, id);
            b.Pad(id + ".in", id, new Vector3(x, BedY, near + NookDeep / 2f), north ? 180f : 0f);
            refuges.Add(id + ".in");

            // Painted white round its mouth, as such places are, so that it is found in the dark; and its lamp.
            const float paint = 0.14f;
            for (int side = -1; side <= 1; side += 2)
            {
                float edge = x + side * NookWide / 2f;
                b.Scenery($"{id}.paint.{side + 1}", bed, new Vector3(MathF.Min(edge, edge + side * paint), BedY, wall + (north ? 0f : 0.05f)), new Vector3(MathF.Max(edge, edge + side * paint), BedY + NookHigh, wall + (north ? 0.02f : 0.07f)), "cloth_white");
            }

            b.Scenery($"{id}.paint.top", bed, new Vector3(x - NookWide / 2f - paint, BedY + NookHigh, wall + (north ? 0f : 0.05f)), new Vector3(x + NookWide / 2f + paint, BedY + NookHigh + paint, wall + (north ? 0.02f : 0.07f)), "cloth_white");
            // A bar of light across the top of it, as wide as a man's reach, so that it says its colour from a long way off.
            Vector3 min = new(x - 0.6f, BedY + NookHigh + paint + 0.06f, north ? wall : wall - 0.22f), max = new(x + 0.6f, BedY + NookHigh + paint + 0.24f, north ? wall + 0.29f : wall + 0.07f);
            b.Staged(id + ".red", bed, min, max, "lamp_red_glow", 0.24f);
            b.Staged(id + ".green", bed, min, max, "lamp_green_glow", 0.24f);
            b.Scenery(id + ".case", bed, new Vector3(min.X - 0.03f, max.Y, min.Z), new Vector3(max.X + 0.03f, max.Y + 0.05f, max.Z), "gun_black");
            lamps.Add(new TrainSignalDef(x, id + ".red", id + ".green"));
        }

        void Along(List<string> refuges, string id, string room, float z, params float[] xs)
        {
            foreach (float x in xs)
            {
                Aside(refuges, FormattableString.Invariant($"{id}.{x:0}"), room, x, z);
            }
        }

        void Aside(List<string> refuges, string id, string room, float x, float z)
        {
            b.Pad(id, room, new Vector3(x, PlatformY, z), 0f);
            refuges.Add(id);
        }

        void End(string id, string bed, float x, float z0, float z1, float top) =>
            b.Scenery($"{id}.dark", bed, new Vector3(x, BedY, z0), new Vector3(x + 0.02f, top, z1), "tunnel_dark");
    }

    private static string NorthBedAt(float x) => x < NorthRunX0 ? NorthFirst : x < NorthRunX1 ? NorthRun : NorthJunction;

    private static string SouthBedAt(float x) => x < SouthRunX0 ? SouthJunction : x < SouthRunX1 ? SouthRun : SouthLost;

    /// <summary>Lays a line's bed in its pieces. Called by whoever builds the stations beside them.</summary>
    private static void Beds(LevelBuilder b)
    {
        b.Box(NorthFirst, NorthWest, NorthZ0, NorthRunX0, NorthZ1, BedY, FirstTop, Tunnel, Lit(0.2f));
        b.Box(NorthRun, NorthRunX0, NorthZ0, NorthRunX1, NorthZ1, BedY, TunnelTop, Tunnel, Lit(0.09f));
        b.Box(NorthJunction, NorthRunX1, NorthZ0, NorthEast, NorthZ1, BedY, JunctionTop, Tunnel, Lit(0.2f));
        b.Box(SouthJunction, SouthWest, SouthZ0, SouthRunX0, SouthZ1, BedY, JunctionTop, Tunnel, Lit(0.2f));
        b.Box(SouthRun, SouthRunX0, SouthZ0, SouthRunX1, SouthZ1, BedY, TunnelTop, Tunnel, Lit(0.09f));
        b.Box(SouthLost, SouthRunX1, SouthZ0, SouthEast, SouthZ1, BedY, LostTop, Tunnel, Lit(0.13f));
        b.Link(NorthFirst, NorthRun);
        b.Link(NorthRun, NorthJunction);
        b.Link(SouthJunction, SouthRun);
        b.Link(SouthRun, SouthLost);

        b.Box(Siding, 134f, 24f, 156f, 28.6f, BedY, TunnelTop, Tunnel, Lit(0.13f));
        foreach (float x in SidingGaps)
        {
            string way = FormattableString.Invariant($"siding.way.{x:0}");
            b.Box(way, x - 1.1f, SouthZ1, x + 1.1f, 24f, BedY, BedY + 2.6f, Tunnel, Lit(0.06f));
            b.Link(SouthRun, way);
            b.Link(way, Siding);
        }

        b.Lamp("siding.lamp", Siding, new Vector3(145f, TunnelTop - 0.05f, 24.7f), Sodium, 11f);
        b.Lamp("run.lamp.1", NorthRun, new Vector3(61f, TunnelTop - 0.05f, -1.8f), Sodium, 9f);
    }

    /// <summary>The live rail, in lengths, with a gap wherever there is somewhere to go across it: but for the siding's first way, which has to be jumped.</summary>
    private static LiveRailDef[] BuildLiveRail(LevelBuilder b)
    {
        (float X0, float X1)[] lengths = [(79f, 88.7f), (91.3f, 100.7f), (103.3f, 112.7f), (115.3f, 150f), (153f, 159.6f), (164.6f, 185.6f), (188.4f, 209.4f)];
        List<LiveRailDef> rails = [];
        foreach ((float x0, float x1) in lengths)
        {
            // Told of in the room each piece is drawn in; one that crosses from one bed to the next is told of in both.
            string bed = SouthBedAt((x0 + x1) / 2f);
            rails.Add(new LiveRailDef([.. new[] { SouthBedAt(x0), SouthBedAt(x1) }.Distinct()], x0, x1, RailZ0, RailZ1, RailTop) { Message = "THE LIVE RAIL! JUMP IT, OR FIND A GAP" });
            b.Scenery(FormattableString.Invariant($"live.{x0:0}"), bed, new Vector3(x0, BedY, RailZ0), new Vector3(x1, RailTop, RailZ1), "live_rail");
        }

        return [.. rails];
    }
}
