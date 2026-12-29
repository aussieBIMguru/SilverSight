using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The set pieces along the way: the two falls, their camp in the first glade with the charges in it, the boats in the cove, the
// rope bridge, the mast on the ledge, and the three helicopters that put men down in front of you and go.
public static partial class Retreat
{
    /// <summary>The two landing boats, as the things a blast takes away, and where a charge goes on each.</summary>
    public static IReadOnlyList<string> Boats { get; } = ["cove.boat.1", "cove.boat.2"];

    /// <inheritdoc cref="Boats"/>
    public static IReadOnlyList<string> BoatCharges { get; } = ["cove.charge.1", "cove.charge.2"];

    /// <summary>The mast that is jamming Hask, and where its charge goes.</summary>
    public const string Mast = "ledge.mast", MastCharge = "ledge.charge";

    /// <summary>Four charges, where three will do.</summary>
    public static IReadOnlyList<string> Charges { get; } = ["camp.charge.1", "camp.charge.2", "cove.spare", "ledge.spare"];

    /// <summary>The helicopters: over the beach behind you, over the track in front of you, and over the stream.</summary>
    public const string OverBeach = "heli.beach", OverTrack = "heli.track", OverStream = "heli.stream";

    /// <summary>The men in each: their waves.</summary>
    public const int BeachLot = 3, TrackLot = 4, StreamLot = 5;

    /// <summary>Where each puts its men down, in plan.</summary>
    public static readonly Vector2 BeachDrop = new(22f, 24f), TrackDrop = new(98f, 46f), StreamDrop = new(303f, 32f);

    /// <summary>Seconds on a charge's fuse: the length of the cove, at a run. A first guess.</summary>
    public const float FuseSeconds = 9f;

    /// <summary>The bridge's two sides, and the room that is it.</summary>
    public const float BridgeZ0 = 40f, BridgeZ1 = 41.8f;

    /// <inheritdoc cref="BridgeZ0"/>
    public const string Bridge = "ravine.span";

    /// <summary>How far under the sea's face the box that stands for a speedboat begins, and how high it is.</summary>
    private const float HullSunk = 0.58f, HullHigh = 1.7f;

    /// <summary>How high over the ground a helicopter hangs, in metres.</summary>
    private const float HoverHigh = 13f;

    private static readonly Vector2 BoatOne = new(155f, 85.4f), BoatTwo = new(167f, 86f), MastAt = new(273f, 11f);

    /// <summary>
    /// Seconds from the call to the first of them, in the air and on the water: long enough for Hask to have said that they are coming.
    /// (Gavin, 29 Dec 2026: "we need a slight delay with meridian arriving vs hask announcing theyre incoming, its all a bit sudden".) First guesses.
    /// </summary>
    public const float FlightWaits = 9f, BoatsWait = 7.5f;

    private static void BuildStages(Site s)
    {
        BuildCamp(s);
        BuildCove(s);
        BuildPassingBoats(s);
        BuildRavine(s);
        BuildMast(s);
        BuildFalls(s);
        BuildFlights(s);
        BuildLandmarks(s);
    }

    /// <summary>One thing to know each stretch of the forest by, which was otherwise the same hedge five times over; the first two are cover inside the gate as well.</summary>
    private static void BuildLandmarks(Site s)
    {
        // A trunk down across half the track, and the stump it came off.
        s.Must("track.trunk", 90.2f, 41f, 91.2f, 44.6f, 1.15f, "bark", 1f);
        s.Must("track.stump", 89.6f, 48.2f, 91f, 49.6f, 1.2f, "bark", 1f, 20f);
        s.Keep(90.6f, 45f, 4.6f);

        // In the ferns: what is left of somebody's wall, half down and grown over. (A carved stone stood here with a shop's window of flowers on it.)
        s.Must("ferns.wall.high", 292.6f, 27.6f, 294.4f, 28.3f, 1.5f, "wall_stone", 1.4f);
        s.Must("ferns.wall.low", 294.4f, 27.6f, 296f, 28.3f, 0.8f, "wall_stone", 1.4f);
        s.Must("ferns.wall.fallen", 296f, 28.9f, 297f, 29.6f, 0.45f, "wall_stone", 1f, 24f);
        s.Show("ferns.wall.leaf", 292.5f, 27.5f, 293.8f, 28.4f, 1.25f, 1.75f, "undergrowth", 1.2f);
        s.Show("ferns.wall.creeper", 294.9f, 28.31f, 296.05f, 28.36f, 0f, 0.85f, "ivy", 1.2f);
        s.Keep(295f, 28.4f, 3f);

        // On the slope: what a helicopter let go of too high up.
        s.Must("slope.load", 286f, 45.4f, 287.6f, 46.8f, 1.2f, "crate_stencil", 1.2f, 18f);
        s.Show("slope.canopy", 284.6f, 44.6f, 288.8f, 47.4f, 1.2f, 1.3f, "camo_net", 2.4f, 18f);
        s.Keep(286.8f, 46f, 3f);

        // By the last path: a canoe, a long way from the sea.
        s.Must("lastpath.canoe", 319.4f, 54.8f, 322.6f, 55.7f, 0.55f, "wood_polished", 1.4f);
        s.Show("lastpath.canoe.well", 319.8f, 55f, 322.2f, 55.5f, 0.55f, 0.57f, "wood_dark", 1f);
        s.Keep(321f, 55f, 2.4f);

        // The neck between the stream and the last path: a rock grew against the side of it, and made a pocket to be caught in.
        s.Keep(323.6f, 46.6f, 2.8f);
    }

    /// <summary>Their camp in the first glade: an awning, a table with the charges on it, boxes, a fire nobody has lit.</summary>
    private static void BuildCamp(Site s)
    {
        LevelBuilder b = s.Builder;
        s.Keep(107f, 21f, 5f);
        s.Must("camp.table", 105.4f, 18.4f, 108f, 19.6f, 0.8f, "crate_metal", 1.2f);
        foreach ((string id, float x) in ((string, float)[])[(Charges[0], 106.2f), (Charges[1], 107.2f)])
        {
            b.Item(id, s.At(x, 20f, id), s.On(x, 19.4f, 0.82f), ItemKind.Charge);
        }

        s.Show("camp.awning", 104f, 16.6f, 110f, 21.6f, 2.6f, 2.68f, "camo_net", 3f);
        foreach ((float x, float z) in ((float, float)[])[(104.1f, 16.8f), (109.8f, 16.8f), (104.1f, 21.4f), (109.8f, 21.4f)])
        {
            s.Show($"camp.pole.{x}.{z}", x - 0.05f, z - 0.05f, x + 0.05f, z + 0.05f, 0f, 2.6f, "wood_dark");
        }

        s.Must("camp.box.1", 103.4f, 24f, 104.6f, 25.2f, 1.1f, "crate_stencil", 1.2f);
        s.Must("camp.box.2", 110.4f, 22.4f, 111.6f, 23.4f, 0.9f, "crate_stencil", 1.2f, 12f);
        s.Show("camp.map", 105.6f, 18.5f, 105.95f, 19.4f, 0.8f, 0.815f, "plans_map", 0.9f);
        b.Item(LandingOrder, s.At(105.7f, 20f, LandingOrder), s.On(105.7f, 19.2f, 0.84f), ItemKind.Quest);
    }

    /// <summary>The cove: two speedboats run up on the sand, what came off them, and rocks to fight from.</summary>
    private static void BuildCove(Site s)
    {
        LevelBuilder b = s.Builder;
        for (int i = 0; i < Boats.Count; i++)
        {
            Vector2 at = i == 0 ? BoatOne : BoatTwo;
            string room = s.Yard.Holding(at.X - 1.5f, at.Y - 3f, at.X + 1.5f, at.Y + 3f);
            if (room.Length == 0)
            {
                s.Trouble.Add($"The boat '{Boats[i]}' is not on one piece of ground.");
                continue;
            }

            // The one box: what is seen is SpeedboatView's model of it, bow to the sand. The charge goes on the bow.
            b.Barrier(Boats[i], room, new Vector3(at.X - 1.2f, SeaY - HullSunk, at.Y - 2.9f), new Vector3(at.X + 1.2f, SeaY - HullSunk + HullHigh, at.Y + 2.9f), "hull_plate", 2.4f);
            b.Device(new DeviceDef
            {
                Id = BoatCharges[i], Room = room, Position = new Vector3(at.X, SeaBedY + 1.2f, at.Y - 3.17f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = FuseSeconds, Armoured = true,
            });
            s.Keep(at.X, at.Y - 2f, 5f);
        }

        (float X, float Z, float Wide, float Deep, float High, string Texture)[] cover =
        [
            (151f, 44f, 2.2f, 1.6f, 1.3f, "rock_wet"), (160.4f, 49f, 2.4f, 1.8f, 1.5f, "rock_wet"), (169f, 45f, 1.8f, 1.6f, 1.2f, "rock_wet"), (154f, 57f, 1.3f, 1.3f, 1.2f, "crate_stencil"),
            (155.6f, 57.2f, 1.1f, 1.1f, 0.9f, "crate_stencil"), (166f, 59f, 2.2f, 1.7f, 1.4f, "rock_wet"), (159f, 65f, 1.3f, 1.3f, 1.2f, "crate_stencil"), (149.4f, 66f, 2f, 1.8f, 1.6f, "rock_wet"), (171f, 68f, 2f, 2f, 1.5f, "rock_wet"),
        ];
        for (int i = 0; i < cover.Length; i++)
        {
            (float x, float z, float wide, float deep, float high, string texture) = cover[i];
            s.Stand($"cove.cover.{i + 1}", x, z, x + wide, z + deep, high, texture, 1.5f);
            s.Keep(x + wide / 2f, z + deep / 2f, 2.4f);
        }

        b.Item(Charges[2], s.At(156.9f, 58f, Charges[2]), s.On(156.9f, 58.8f, 0.05f), ItemKind.Charge);
    }

    /// <summary>The ravine, and the bridge of planks and rope over it. Its floor is a long way down: nobody who steps off comes back.</summary>
    private static void BuildRavine(Site s)
    {
        LevelBuilder b = s.Builder;
        const float top = RimY + WallHigh;
        static RoomDef Deep(RoomDef room) => room with
        {
            OpenSky = true, Ambient = Afternoon * 0.8f, Fog = new FogDef(Haze, 30f, 200f), LightCell = 3f, TextureMetres = 4f, RailHeight = 0.04f, RailTexture = "rope_rail", FloorFlow = new Vector2(0f, 2.2f), Echo = 0.4f,
        };
        RoomLook gorge = new("rock_wet", "river_shallows", "rock_wet");
        string north = b.Box("ravine.north", RavineX0, RavineNorth, RavineX1, BridgeZ0, RavineY, top, gorge, Deep);
        string span = b.Box(Bridge, RavineX0, BridgeZ0, RavineX1, BridgeZ1, RimY, top, new RoomLook("rock_wet", "bridge_planks", "rock_wet"),
            room => Deep(room) with { RailHeight = 1f, TextureMetres = 1.6f, FloorFlow = Vector2.Zero });
        string south = b.Box("ravine.south", RavineX0, BridgeZ1, RavineX1, RavineSouth, RavineY, top, gorge, Deep);
        b.Link(north, span, fence: true);
        b.Link(span, south, fence: true);
        foreach (string ground in b.RoomIds.Where(id => id.StartsWith("ground", StringComparison.Ordinal)).ToArray())
        {
            if (b.RoomOf(ground) is not RoomDef def)
            {
                continue;
            }

            float west = def.Outline.Min(point => point.X), east = def.Outline.Max(point => point.X), first = def.Outline.Min(point => point.Y), last = def.Outline.Max(point => point.Y);
            if (MathF.Abs(east - RavineX0) > 0.02f && MathF.Abs(west - RavineX1) > 0.02f)
            {
                continue;
            }

            bool Beside(float from, float to) => MathF.Min(last, to) - MathF.Max(first, from) > 0.1f;
            if (Beside(RavineNorth, BridgeZ0))
            {
                b.Link(ground, north, fence: true);
            }

            if (Beside(BridgeZ0, BridgeZ1))
            {
                b.Link(ground, span);
            }

            if (Beside(BridgeZ1, RavineSouth))
            {
                b.Link(ground, south, fence: true);
            }
        }

        foreach (float x in (float[])[RavineX0 + 0.12f, RavineX1 - 0.12f])
        {
            b.Scenery($"ravine.post.north.{x:0}", span, new Vector3(x - 0.08f, RimY, BridgeZ0 + 0.02f), new Vector3(x + 0.08f, RimY + 1.3f, BridgeZ0 + 0.18f), "wood_dark");
            b.Scenery($"ravine.post.south.{x:0}", span, new Vector3(x - 0.08f, RimY, BridgeZ1 - 0.18f), new Vector3(x + 0.08f, RimY + 1.3f, BridgeZ1 - 0.02f), "wood_dark");
        }

        // Water down its north end, and a trunk that has gone down the side.
        b.Scenery("ravine.fall", north, new Vector3(RavineX0 + 2f, RavineY, RavineNorth + 0.02f), new Vector3(RavineX1 - 2f, top, RavineNorth + 0.08f), "waterfall", 3f);
        b.Scenery("ravine.foam", north, new Vector3(RavineX0 + 0.6f, RavineY + 0.03f, RavineNorth + 0.1f), new Vector3(RavineX1 - 0.6f, RavineY + 0.05f, RavineNorth + 5f), "river_foam", 3f);
        b.Scenery("ravine.trunk", south, new Vector3(RavineX0 + 0.2f, RavineY + 6f, 50f), new Vector3(RavineX1 - 0.2f, RavineY + 6.8f, 50.8f), "bark");
        s.Keep(192f, 41f, 4f);
        s.Keep(205f, 41f, 4f);
    }

    /// <summary>The mast, on a hill of its own up a path to the left of the way (Gavin: "a bit off the beaten track in a branch to the main route"): a foot for the charge, the lattice over it, and a red lamp.</summary>
    private static void BuildMast(Site s)
    {
        LevelBuilder b = s.Builder;
        string room = s.Yard.Holding(MastAt.X - 1f, MastAt.Y - 1f, MastAt.X + 1f, MastAt.Y + 1f);
        if (room.Length == 0)
        {
            s.Trouble.Add("The mast is not on one piece of ground.");
            return;
        }

        b.Barrier(Mast, room, new Vector3(MastAt.X - 0.8f, LedgeY - 0.2f, MastAt.Y - 0.8f), new Vector3(MastAt.X + 0.8f, LedgeY + 1.2f, MastAt.Y + 0.8f), "crate_metal", 1.6f);
        for (int tier = 0; tier < 4; tier++)
        {
            float half = 0.6f - tier * 0.1f, low = LedgeY + 1.2f + tier * 2.4f;
            b.Scenery($"{Mast}.lattice.{tier + 1}", s.Away(MastAt.X, MastAt.Y), new Vector3(MastAt.X - half, low, MastAt.Y - half), new Vector3(MastAt.X + half, low + 2.4f, MastAt.Y + half), "mast_lattice", 2.4f);
        }

        b.Device(new DeviceDef { Id = MastCharge, Room = room, Position = new Vector3(MastAt.X, LedgeY + 0.8f, MastAt.Y + 0.84f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = FuseSeconds, Armoured = true });
        s.Keep(MastAt.X, MastAt.Y, 5f);
        s.Must("ledge.generator", 266.4f, 8.4f, 268.4f, 9.8f, 1.2f, "engine", 1.6f);
        s.Show("ledge.cable", 268.4f, 9.4f, 272.2f, 9.5f, 0f, 0.03f, "rubber_tyre");

        // The way up shows from the ledge: their boxes at the foot of it, and a cable somebody has run up the side of the path.
        s.Must("ledge.foot.box", 273.4f, 41f, 274.6f, 42.2f, 1.1f, "crate_stencil", 1.1f, 10f);
        s.Show("ledge.foot.drum", 274.9f, 41.4f, 275.6f, 42.1f, 0f, 0.8f, "rubber_tyre", 0.8f);
        s.Show("ledge.foot.cable.1", 276.4f, 27.4f, 276.5f, 41.8f, 0f, 0.03f, "rubber_tyre");
        s.Show("ledge.foot.cable.2", 272.4f, 27.4f, 276.5f, 27.5f, 0f, 0.03f, "rubber_tyre");
        s.Show("ledge.foot.cable.3", 272.4f, 12f, 272.5f, 27.5f, 0f, 0.03f, "rubber_tyre");
        s.Must("ledge.box", 277.6f, 9f, 278.7f, 10.1f, 1f, "crate_stencil", 1.1f);
        s.Must("ledge.box.2", 275.4f, 15.4f, 276.7f, 16.5f, 1.1f, "crate_stencil", 1.1f, 14f);
        s.Stand("ledge.rock", 268.4f, 15.6f, 270.4f, 17f, 1.2f, "rock_wet", 1.5f);
        b.Item(Charges[3], s.At(277f, 11.4f, Charges[3]), s.On(277f, 11.4f, 0.05f), ItemKind.Charge);
    }

    /// <summary>The first fall, into its pool; and the great one, in three curtains, with the way in behind the middle of it.</summary>
    private static void BuildFalls(Site s)
    {
        LevelBuilder b = s.Builder;
        float glade = s.Y(117f, 15f);
        string far = s.Away(117f, 15f);
        b.Scenery("fall.first", far, new Vector3(113f, glade - 0.1f, 14.04f), new Vector3(120f, glade + WallHigh + 0.1f, 14.12f), "waterfall", 3f);
        b.Scenery("fall.first.lip", far, new Vector3(113f, glade + WallHigh, 9f), new Vector3(120f, glade + WallHigh + 0.12f, 14.12f), "waterfall", 3f);

        // The rock it comes down: it used to pour out of the leaves.
        b.Scenery("fall.first.face", far, new Vector3(109.8f, glade - 0.1f, 13.8f), new Vector3(123.4f, glade + WallHigh, 14.02f), "rock_wet", 3.4f);
        b.Scenery("fall.first.side.west", far, new Vector3(109.4f, glade - 0.1f, 13.6f), new Vector3(113.1f, glade + WallHigh + 0.9f, 14.45f), "rock_wet", 3f);
        b.Scenery("fall.first.side.east", far, new Vector3(119.9f, glade - 0.1f, 13.6f), new Vector3(123.8f, glade + WallHigh + 1.4f, 14.4f), "rock_wet", 3f);
        b.Scenery("fall.first.top.west", far, new Vector3(109f, glade + WallHigh - 0.2f, 9f), new Vector3(113.1f, glade + WallHigh + 0.9f, 13.7f), "rock_wet", 3f);
        b.Scenery("fall.first.top.east", far, new Vector3(119.9f, glade + WallHigh - 0.2f, 9f), new Vector3(124.2f, glade + WallHigh + 1.4f, 13.7f), "rock_wet", 3f);
        s.Show("fall.first.foam", 111.5f, 14.2f, 121.5f, 17f, 0.03f, 0.05f, "river_foam", 3f);
        s.Stand("fall.first.rock.1", 111f, 15f, 112.8f, 16.8f, 1.5f, "rock_wet", 1.6f);
        s.Stand("fall.first.rock.2", 120.6f, 15.4f, 122.6f, 17f, 1.1f, "rock_wet", 1.6f);

        // The great fall: over the lip of a cliff twice as high as anything else on the island.
        string back = s.Away(BehindX, 44f);
        const float lip = ValleyY + 15f, face = BehindX - 0.5f;
        b.Scenery("fall.great.cliff.north", back, new Vector3(BehindX + 0.4f, ValleyY + WallHigh - 0.5f, 12f), new Vector3(BehindX + 14f, lip + 1f, 36f), "rock_wet", 5f);
        b.Scenery("fall.great.cliff.south", back, new Vector3(BehindX + 0.4f, ValleyY + WallHigh - 0.5f, 52f), new Vector3(BehindX + 14f, lip + 2f, 76f), "rock_wet", 5f);
        b.Scenery("fall.great.cliff.middle", back, new Vector3(BehindX + 0.2f, ValleyY + WallHigh - 0.5f, 36f), new Vector3(BehindX + 14f, lip, 52f), "rock_wet", 5f);
        foreach ((string id, float z0, float z1, float out1) in ((string, float, float, float)[])[("north", 36.6f, 41.6f, 0f), ("middle", 40.6f, 47.4f, 0.25f), ("south", 46.6f, 51.4f, 0f)])
        {
            b.Scenery($"fall.great.{id}", back, new Vector3(face - out1, ValleyY - 0.1f, z0), new Vector3(face - out1 + 0.07f, lip + 0.1f, z1), "waterfall", 3.4f);
            b.Scenery($"fall.great.{id}.lip", back, new Vector3(face - out1, lip, z0), new Vector3(BehindX + 9f, lip + 0.12f, z1), "waterfall", 3.4f);
        }

        s.Show("fall.great.foam", 350f, 35f, 355.4f, 53f, 0.03f, 0.05f, "river_foam", 3.4f);
        s.Stand("fall.great.rock.1", 349f, 34f, 351.4f, 36f, 1.4f, "rock_wet", 1.6f);
        s.Stand("fall.great.rock.2", 350f, 53f, 352.6f, 55f, 1.7f, "rock_wet", 1.6f);

        // Down the wall of the cave's chamber, and daylight through the roofs.
        b.BareLamp("cave.shaft.hall", s.At(226f, 40f, "cave.shaft"), new Vector3(226f, RimY + 5.6f, 40f), DayShaft * 1.5f, 15f);
        b.BareLamp("cave.shaft.mouth", s.At(214f, 42f, "cave.shaft"), new Vector3(213.6f, RimY + 2.4f, 42f), DayShaft, 10f);
        b.BareLamp("cave.shaft.bend", s.At(238f, 33f, "cave.shaft"), new Vector3(238f, 6f, 33f), new Vector3(0.6f, 1.05f, 1f), 8f);
        b.BareLamp("cave.shaft.low", s.At(241f, 49f, "cave.shaft"), new Vector3(241f, DeepY + 2.2f, 49f), new Vector3(0.7f, 1.25f, 1.15f), 10f);

        // Behind the man in the north of the hall: in black against black he was a smudge that fired.
        b.BareLamp("cave.shaft.north", s.At(226f, 23f, "cave.shaft"), new Vector3(226f, RimY + 2.8f, 22.8f), DayShaft * 1.1f, 9f);
        b.BareLamp("cave.shaft.pool", s.At(252f, 52f, "cave.shaft"), new Vector3(252f, DeepY + 5f, 53f), DayShaft * 1.4f, 14f);
        b.BareLamp("cave.shaft.out", s.At(262f, 52f, "cave.shaft"), new Vector3(262.6f, LedgeY + 1.6f, 52f), DayShaft, 9f);
        b.BareLamp("behind.light", s.At(358f, 44f, "behind.light"), new Vector3(357.4f, ValleyY + 2f, 44f), new Vector3(0.9f, 1.05f, 1.1f), 8f);
        b.Lamp("behind.lamp", s.At(364.4f, 44f, "behind.lamp"), new Vector3(364.4f, ValleyY + 3.3f, 44f), WarmLamp, 7f);
    }

    /// <summary>How far off the first two falls are heard, and the great one, in metres. First guesses.</summary>
    private const float FallHeard = 34f, GreatFallHeard = 50f;

    /// <summary>The spray under the falls. The great one is heard from one of its two.</summary>
    private static MistDef[] Spray { get; } =
    [
        new MistDef(new Vector3(116.5f, ShelfY + 0.1f, 15.4f)) { HeardMetres = FallHeard, Wide = 7f, Rise = 3f, Puffs = 9, Seconds = 3.4f, Drift = new Vector2(0f, 1.1f), Colour = new Vector3(1f, 0.95f, 0.85f) },
        new MistDef(new Vector3(198.5f, RavineY + 0.3f, 23f)) { HeardMetres = FallHeard, Wide = 7f, Rise = 5f, Puffs = 8, Seconds = 4f, Drift = new Vector2(0f, 1.6f), Colour = new Vector3(1f, 0.95f, 0.85f) },
        new MistDef(new Vector3(353.6f, ValleyY + 0.1f, 40f)) { HeardMetres = GreatFallHeard, Wide = 8f, Rise = 5f, Puffs = 11, Seconds = 3.6f, Drift = new Vector2(-1.6f, -0.4f), Colour = new Vector3(1f, 0.9f, 0.76f) },
        new MistDef(new Vector3(353.6f, ValleyY + 0.1f, 48f)) { Wide = 8f, Rise = 5f, Puffs = 11, Seconds = 3.6f, Drift = new Vector2(-1.6f, 0.4f), Colour = new Vector3(1f, 0.9f, 0.76f) },
    ];

    /// <summary>The helicopters, each where it hangs, and the ground under its ropes.</summary>
    private static void BuildFlights(Site s)
    {
        foreach ((string id, Vector2 at) in ((string, Vector2)[])[(OverBeach, BeachDrop), (OverTrack, TrackDrop), (OverStream, StreamDrop)])
        {
            string room = s.At(at.X, at.Y, id);
            Vector3 hangs = s.On(at.X, at.Y, HoverHigh);
            s.Builder.Scenery($"{id}.body", room, hangs + new Vector3(-1.1f, 0f, -2.4f), hangs + new Vector3(1.1f, 2.1f, 2.4f), "gun_black", 1.6f);
            s.Builder.Pad($"{id}.land", room, s.On(at.X, at.Y), 0f);
            s.Keep(at.X, at.Y, 6f);
        }
    }

    /// <summary>
    /// They bring men and go (Gavin: "having some helicopters drop off people then fly off"). None has a gun: that was QUARRY.
    /// The times are first guesses.
    /// </summary>
    private static HelicopterDef[] Helicopters { get; } =
    [
        // It comes fast once it does come: at its first seven seconds and six more, whoever ran when called was home before a man was down.
        Flight(OverBeach) with { After = "sit", AfterSeconds = FlightWaits, FlySeconds = 3.2f, From = new Vector3(-90f, 14f, -50f), Away = new Vector3(-150f, 30f, -20f), CrashAt = new Vector3(4f, SeaBedY, 24f) },
        Flight(OverTrack) with { After = "armed", AfterSeconds = 5f, From = new Vector3(40f, 22f, -130f), Away = new Vector3(150f, 34f, -40f), CrashAt = new Vector3(98f, ShelfY, 30f) },
        Flight(OverStream) with { After = "armed", Boxes = [[284f, 0f, 304f, LandZ]], From = new Vector3(60f, 24f, 130f), Away = new Vector3(-60f, 34f, 150f), CrashAt = new Vector3(322f, ValleyY, 26f) },
    ];

    private static HelicopterDef Flight(string id) => new(id, id + ".", id + ".body") { After = string.Empty, HoverSeconds = 6f };

    private static DropDef[] Drops { get; } = [Ropes(BeachLot, OverBeach), Ropes(TrackLot, OverTrack), Ropes(StreamLot, OverStream)];

    private static DropDef Ropes(int wave, string helicopter) =>
        new(wave, [Rope(helicopter, -1.5f), Rope(helicopter, 1.5f)]) { Helicopter = helicopter, WarnSeconds = 1.2f, Hunts = true };

    private static DropLine Rope(string helicopter, float side) => new($"{helicopter}.land", ShelfY + HoverHigh) { From = helicopter + ".body", Offset = new Vector3(side, 0f, 0f) };

    /// <summary>The boats, coming in from the horizon as the call is made: seen from the chair, and on the sand by the time you are. Only the picture moves.</summary>
    private static MoverDef[] Landing =>
    [
        new MoverDef(Boats[0], 18f) { From = new Vector3(-190f, 0f, 130f), After = "sit", AfterSeconds = BoatsWait },
        new MoverDef(Boats[1], 20f) { From = new Vector3(-210f, 0f, 150f), After = "sit", AfterSeconds = BoatsWait },

        // The same two as you see them from the chair: out from behind the rocks on your right, across in front of you flat out, one in the other's wake, and away round the point.
        .. Enumerable.Range(0, Passing.Length).Select(i => new MoverDef(PassingBoat(i), 11f) { From = new Vector3(-79f, 0f, -210f), After = "sit", AfterSeconds = BoatsWait, Steady = true, HiddenBefore = true, GoneAfter = true, Quietly = true }),
    ];

    /// <summary>What is a speedboat: the two in the cove, and the same two going by.</summary>
    private static SpeedboatDef[] Speedboats => [.. Boats.Select(boat => new SpeedboatDef(boat, 0f)), .. Enumerable.Range(0, Passing.Length).Select(i => new SpeedboatDef(PassingBoat(i), 0f))];

    private static string PassingBoat(int index) => $"sea.boat.{index + 1}";

    /// <summary>Where the two boats seen from the chair go out of sight, round the south point.</summary>
    private static readonly Vector2[] Passing = [new(4f, 115f), new(-0.4f, 99f)];

    private static void BuildPassingBoats(Site s)
    {
        for (int i = 0; i < Passing.Length; i++)
        {
            (float x, float z) = (Passing[i].X, Passing[i].Y);
            s.Builder.Scenery(PassingBoat(i), s.Away(170f, 88f), new Vector3(x - 1.2f, SeaY - HullSunk, z - 2.9f), new Vector3(x + 1.2f, SeaY - HullSunk + HullHigh, z + 2.9f), "hull_plate", 2.4f);
        }
    }
}
