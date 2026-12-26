using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The end of it (R36): the base's own guns in Varrick's booth, and the way out as the base destroys
// itself. Gavin, 25 Dec 2026: "When the final countdown happens it should be more dramatic, with an alarm
// and self destruct alert, shaking, explosions as you head out as slabs drop, maybe a twice as long escape
// corridor and timers to suit for that sequence". The trench is 96 m (it was 48), with three things in
// the way: a slab across it to jump (or a gap past its end, which is burning); a fall that plugs it, and
// a duct round; and a stretch of burning floor to skirt. Roof comes down behind and ahead, explosions
// follow you out, and the last of the garrison are between you and the boat.
public static partial class Countdown
{
    /// <summary>The two remote guns in the booth, by id: one in each front corner, under the ceiling.</summary>
    public const string GunWest = "booth.gun.w", GunEast = "booth.gun.e";

    /// <summary>
    /// The base's remote guns in Varrick's booth. Until his telephone goes dead they look out through
    /// the glass and follow you about the pit, and never fire: the glass would stop them as it stops
    /// you. Then they turn round. Each round does little, so that he is a second and a half going down and
    /// not gone between two blinks. First guesses.
    /// </summary>
    public static IReadOnlyList<TurretDef> BoothGuns { get; } =
    [
        new TurretDef(GunWest, Booth, new Vector3(-BoothHalf + 0.55f, PitY + BoothCeiling - 0.45f, -20.3f)) { RestYawDegrees = 180f, RestPitchDegrees = -10f, WatchesPlayer = true, BarrelMetres = 0.55f, Damage = 5f },
        new TurretDef(GunEast, Booth, new Vector3(BoothHalf - 0.55f, PitY + BoothCeiling - 0.45f, -20.3f)) { RestYawDegrees = 180f, RestPitchDegrees = -10f, WatchesPlayer = true, BarrelMetres = 0.55f, Damage = 5f },
    ];

    /// <summary>
    /// The booth's last scene, in seconds from his shutters going: the guns begin to turn as his last
    /// line ends, open fire two seconds on, and he is dead by the last of these whatever else. First guesses.
    /// </summary>
    public const float GunsTurnSeconds = 30.5f, GunsFireSeconds = 32.5f, VarrickDeadBySeconds = 35.5f;

    /// <summary>The floor of the trench at a place along it: level, down the ramp, and level again.</summary>
    public static float TrenchFloorAt(float x) =>
        x <= TrenchRampX0 ? PitY : x >= TrenchRampX1 ? SeaSideY : PitY + (SeaSideY - PitY) * (x - TrenchRampX0) / (TrenchRampX1 - TrenchRampX0);

    /// <summary>What a piece of the roof does to whoever it lands on. A first guess: a third of a life.</summary>
    public const float RoofDamage = 35f;

    /// <summary>The slab already down across the trench: where it lies in plan, and how high. It is jumped; the gap past its south end burns.</summary>
    public const float SlabX0 = 18.6f, SlabX1 = 19.6f, SlabZ1 = 2f, SlabHigh = 0.55f;

    /// <summary>The slab across the trench, by id.</summary>
    public const string Slab = "trench.slab";

    /// <summary>The stretch of floor that burns across most of the trench: skirted along its south wall.</summary>
    public const float BurnX0 = 42.5f, BurnX1 = 47.5f, BurnZ1 = 0.8f;

    // The pieces of roof that come down as you go (R34: "as the roof comes in"; R36: twice as many,
    // and some land behind you): where each lands (west, north, east, south, in plan), how high it
    // stands, how it is turned, and the rectangle you are first in when it lets go. One that lands
    // ahead lets go when you are six metres short of it and on the other side of the trench.
    private static readonly (float X0, float Z0, float X1, float Z1, float High, float Yaw, float[] Box)[] Roof =
    [
        (12f, -2.7f, 13.5f, 0.9f, 1.7f, 8f, [15f, -TrenchHalf, 18f, TrenchHalf]),
        (20.6f, -2.6f, 22f, 0.6f, 1.5f, -14f, [24f, -TrenchHalf, 27.5f, TrenchHalf]),
        (25.6f, 0.6f, 27.2f, 2.7f, 1.6f, 11f, [28.5f, -5.4f, 32.5f, -3.3f]),
        (38.4f, -2.7f, 40f, 0.3f, 1.4f, -9f, [34.2f, -5.4f, 37.5f, -3.1f]),
        (44f, 1f, 45.6f, 2.8f, 1.5f, 16f, [48.6f, -TrenchHalf, 51f, TrenchHalf]),
        (63.5f, -2.6f, 65f, 0.4f, 1.5f, -12f, [57f, -TrenchHalf, 63.2f, TrenchHalf]),
        (70.5f, -0.4f, 72f, 2.6f, 1.4f, 9f, [64f, -TrenchHalf, 70.2f, TrenchHalf]),
        (74.6f, -2.6f, 76.1f, 0.2f, 1.6f, -15f, [78.6f, -TrenchHalf, 81.6f, TrenchHalf]),
        (84.5f, -0.3f, 86f, 2.6f, 1.5f, 13f, [78f, -TrenchHalf, 84.2f, TrenchHalf]),
        (95.4f, -2.6f, 96.8f, 0.3f, 1.4f, -10f, [89f, -TrenchHalf, 95f, TrenchHalf]),
        (98.6f, 0.2f, 100f, 2.6f, 1.6f, 14f, [102f, -TrenchHalf, 105f, TrenchHalf]),
        (103.6f, -1.5f, 105.2f, 1.4f, 1.7f, -7f, [TrenchX1 + 1.5f, -TrenchHalf, TrenchX1 + 6f, TrenchHalf]),
    ];

    /// <summary>The id of a piece of the trench's roof that comes down, counted from the pit.</summary>
    public static string RoofPiece(int piece) => $"trench.roof.{piece}";

    /// <summary>The trench's falls: each lets go when you are first in its rectangle, once Varrick is dead.</summary>
    public static IReadOnlyList<FallDef> TrenchFalls { get; } =
    [
        .. Roof.Select((piece, i) => new FallDef(RoofPiece(i + 1), piece.Box)
        {
            After = "varrick", Damage = RoofDamage, DropMetres = piece.X0 > TrenchRampX1 ? 4.7f : 4.1f,
            Message = i == 0 ? "THE ROOF IS COMING IN" : string.Empty,
        }),
    ];

    /// <summary>
    /// The explosions' numbers: how far one reaches and what it does at its centre; how far past one
    /// you are when it goes off, and how long its rectangle is; and the pace at which they come down
    /// the trench by themselves after the first few seconds, for whoever is not running. First guesses.
    /// </summary>
    public const float BurstRadius = 4.5f, BurstDamage = 40f, BurstPast = 5f, BurstBox = 4f, BurstFirstSeconds = 8f, BurstSecondsAMetre = 0.7f;

    // Where the trench's explosions go off: along it, and which side.
    private static readonly (float X, float Z)[] BurstsAt =
    [
        (14f, -1.8f), (22.5f, 1.6f), (39f, 1.4f), (45f, -1.5f), (52f, 0.8f), (60f, -1.6f), (68f, 1.5f), (75f, -1.2f), (83f, 1.4f), (90f, -1.5f), (97f, 1.2f), (103f, -1f),
    ];

    /// <summary>
    /// The explosions on the way out. Three high in the pit as it begins, which are seen and felt and
    /// reach nobody on the floor; one at the fall as you take the duct, and one in the duct behind you
    /// as you leave it; and one after another down the trench, each going off when you are a few metres
    /// past it, or by the clock if you are not.
    /// </summary>
    public static IReadOnlyList<BurstDef> Bursts { get; } =
    [
        new BurstDef(new Vector3(-6.5f, PitY + 5.2f, 6.5f)) { AtSeconds = 1.5f, Radius = 3.6f, Damage = 25f },
        new BurstDef(new Vector3(2f, PitY + 5.4f, -14f)) { AtSeconds = 4f, Radius = 3.6f, Damage = 25f },
        new BurstDef(new Vector3(6.8f, PitY + 5.2f, -6.8f)) { AtSeconds = 6.5f, Radius = 3.6f, Damage = 25f },
        new BurstDef(new Vector3(27.6f, PitY + 1f, 1.2f)) { Box = [31f, -5.4f, 34f, -3.3f], AtSeconds = BurstFirstSeconds + (27.6f - TrenchX0) * BurstSecondsAMetre, Radius = BurstRadius, Damage = BurstDamage },
        new BurstDef(new Vector3(31.5f, PitY + 1f, -4.3f)) { Box = [38.5f, -TrenchHalf, 42f, TrenchHalf], AtSeconds = BurstFirstSeconds + (31.5f - TrenchX0) * BurstSecondsAMetre, Radius = 3.5f, Damage = BurstDamage },
        .. BurstsAt.Select(at => new BurstDef(new Vector3(at.X, TrenchFloorAt(at.X) + 1f, at.Z))
        {
            // North far enough to take in the duct: you may be in it when you are past one.
            Box = [at.X + BurstPast, -TrenchHalf - 2.4f, at.X + BurstPast + BurstBox, TrenchHalf],
            AtSeconds = BurstFirstSeconds + (at.X - TrenchX0) * BurstSecondsAMetre, Radius = BurstRadius, Damage = BurstDamage,
        }),
    ];

    /// <summary>The floor that burns: the gap past the slab's end, and the stretch beyond the duct.</summary>
    public static IReadOnlyList<FireDef> Fires { get; } =
    [
        new FireDef([SlabX0 - 0.3f, SlabZ1, SlabX1 + 0.3f, TrenchHalf], PitY),
        new FireDef([BurnX0, -TrenchHalf, BurnX1, BurnZ1], PitY),
    ];

    /// <summary>The red beacons that turn while the base is going, by id.</summary>
    public static IReadOnlyList<string> Beacons { get; } = ["beacon.pit.w", "beacon.pit.e", "beacon.trench.1", "beacon.duct", "beacon.trench.2", "beacon.trench.3", "beacon.trench.4"];

    private static readonly Vector3 BeaconRed = new(1.25f, 0.12f, 0.08f);

    /// <summary>The trench: its ribs and embers, what is down in it already, what comes down, its beacons, the jetty and the boat.</summary>
    private static void DressTrench(LevelBuilder b)
    {
        for (int i = 0; i < Roof.Length; i++)
        {
            (float x0, float z0, float x1, float z1, float high, float yaw, _) = Roof[i];
            float floor = MathF.Min(TrenchFloorAt(x0), TrenchFloorAt(x1));
            b.Prop(RoofPiece(i + 1), TrenchRoomAt(x0), new Vector3(x0, floor - 0.05f, z0), new Vector3(x1, floor + high, z1), "trench_rubble", 1.6f, yaw);
        }

        // Ribs: a concrete frame every six metres, which is what makes it a duct and not a corridor;
        // and embers along the foot of the walls, where the last test firing left them.
        int rib = 0;
        for (float x = 13f; x < TrenchX1 - 1f; x += 6f)
        {
            rib++;
            if (x + 0.5f > TrenchPlugX0 - 1.8f && x < TrenchPlugX1 + 1.6f)
            {
                // Under the fall.
                continue;
            }

            string room = TrenchRoomAt(x);
            float floor = TrenchFloorAt(x + 0.5f), top = (x >= TrenchRampX1 ? SeaSideY + 4.2f : PitY + 3.6f) - 0.02f;
            b.Scenery($"trench.rib.{rib}.n", room, new Vector3(x, floor - 0.4f, -TrenchHalf), new Vector3(x + 0.5f, top, -TrenchHalf + 0.3f), "concrete_wall", 1.8f);
            b.Scenery($"trench.rib.{rib}.s", room, new Vector3(x, floor - 0.4f, TrenchHalf - 0.3f), new Vector3(x + 0.5f, top, TrenchHalf), "concrete_wall", 1.8f);
            b.Scenery($"trench.rib.{rib}.top", room, new Vector3(x, top - 0.35f, -TrenchHalf + 0.3f), new Vector3(x + 0.5f, top, TrenchHalf - 0.3f), "concrete_wall", 1.8f);
            if (rib % 2 == 0)
            {
                b.BareLamp($"trench.ember.{rib}", room, new Vector3(x + 0.25f, TrenchFloorAt(x + 0.25f) + 0.3f, rib % 4 == 0 ? -TrenchHalf + 0.5f : TrenchHalf - 0.5f), FireGlow, 5f);
            }
        }

        // A slab already down across the first length: too high to step over, low enough to jump. It
        // stops a metre short of the south wall, and the floor in that gap is burning.
        b.Prop(Slab, Trench[0], new Vector3(SlabX0, PitY, -TrenchHalf), new Vector3(SlabX1, PitY + SlabHigh, SlabZ1), "trench_rubble", 1.6f);
        b.BareLamp("trench.fire.1", Trench[0], new Vector3((SlabX0 + SlabX1) / 2f, PitY + 0.5f, (SlabZ1 + TrenchHalf) / 2f), FireGlow, 6f);

        // The fall that plugs the trench, seen from either side: a heap to the roof.
        b.Prop("trench.plug.w1", Trench[0], new Vector3(TrenchPlugX0 - 1.6f, PitY, -TrenchHalf), new Vector3(TrenchPlugX0, PitY + 1.5f, TrenchHalf), "trench_rubble", 1.6f);
        b.Prop("trench.plug.w2", Trench[0], new Vector3(TrenchPlugX0 - 0.8f, PitY + 1.5f, -TrenchHalf), new Vector3(TrenchPlugX0, PitY + 3.58f, TrenchHalf), "trench_rubble", 1.6f);
        b.Prop("trench.plug.e1", Trench[1], new Vector3(TrenchPlugX1, PitY, -TrenchHalf), new Vector3(TrenchPlugX1 + 1.4f, PitY + 1.5f, TrenchHalf), "trench_rubble", 1.6f);
        b.Prop("trench.plug.e2", Trench[1], new Vector3(TrenchPlugX1, PitY + 1.5f, -TrenchHalf), new Vector3(TrenchPlugX1 + 0.7f, PitY + 3.58f, TrenchHalf), "trench_rubble", 1.6f);

        // The duct round it: pipes along its outer wall, and one lamp.
        float ductZ0 = -TrenchHalf - 0.5f - DuctWide;
        b.Scenery("duct.pipe.1", Duct, new Vector3(DuctX0, PitY + 1.5f, ductZ0), new Vector3(DuctX1, PitY + 1.72f, ductZ0 + 0.22f), "pipes", 1f);
        b.Scenery("duct.pipe.2", Duct, new Vector3(DuctX0, PitY + 0.4f, ductZ0), new Vector3(DuctX1, PitY + 0.58f, ductZ0 + 0.18f), "pipes", 1f);
        b.Lamp("duct.lamp", Duct, new Vector3((DuctX0 + DuctX1) / 2f, PitY + DuctHigh - 0.15f, ductZ0 + DuctWide / 2f), WarnLamp, 7f);

        // The floor that burns beyond the duct, lit by itself.
        b.BareLamp("trench.fire.2", Trench[1], new Vector3((BurnX0 + BurnX1) / 2f, PitY + 0.6f, -1.2f), FireGlow, 9f);

        // Blocks for the last of the garrison to stand behind, and for you.
        (float X, bool North)[] blocks = [(50f, true), (53f, false), (88.6f, true), (91.8f, false), (101.6f, true)];
        for (int i = 0; i < blocks.Length; i++)
        {
            float x = blocks[i].X, floor = TrenchFloorAt(x);
            float z0 = blocks[i].North ? -TrenchHalf : 0.8f, z1 = blocks[i].North ? -0.8f : TrenchHalf;
            b.Prop($"trench.block.{i + 1}", TrenchRoomAt(x), new Vector3(x, floor, z0), new Vector3(x + 1.2f, floor + 1.2f, z1), "concrete_wall", 1.2f);
        }

        b.Lamp("trench.lamp.1", Trench[0], new Vector3(16f, PitY + 3.45f, 0f), WarnLamp, 12f);

        // By the way into the duct, so that the way on is the one lit thing beyond the slab.
        b.Lamp("trench.lamp.duct", Trench[0], new Vector3(26.8f, PitY + 3.45f, -1.2f), WorkLamp, 11f);
        b.Lamp("trench.lamp.2", Trench[1], new Vector3(40f, PitY + 3.45f, 0f), FireGlow, 12f);
        b.Lamp("trench.lamp.3", Trench[1], new Vector3(52f, PitY + 3.45f, 0f), WarnLamp, 12f);
        b.Lamp("trench.lamp.4", Trench[2], new Vector3(64f, PitY + 3.45f, 0f), FireGlow, 12f);
        b.Lamp("trench.lamp.5", Trench[2], new Vector3(76f, PitY + 3.45f, 0f), WarnLamp, 12f);
        b.Lamp("trench.lamp.6", Trench[3], new Vector3(88f, SeaSideY + 4.05f, 0f), FireGlow, 12f);
        b.Lamp("trench.lamp.7", Trench[3], new Vector3(100f, SeaSideY + 4.05f, 0f), WarnLamp, 12f);

        // Red beacons that turn only while the base is going (an alarm beacon is lit by the alarm, and
        // by a place coming apart): two in the pit, and one to each length of the way out.
        (string Room, float X, float Y, float Z)[] beacons =
        [
            (PitSide("w"), -7.2f, PitY + 5.6f, 0f), (PitSide("e"), 7.2f, PitY + 5.6f, -2.5f), (Trench[0], 15f, PitY + 3.3f, 0f), (Duct, 31.5f, PitY + DuctHigh - 0.2f, -4.3f),
            (Trench[1], 46f, PitY + 3.3f, 0f), (Trench[2], 68f, PitY + 3.3f, 0f), (Trench[3], 94f, SeaSideY + 3.9f, 0f),
        ];
        for (int i = 0; i < beacons.Length; i++)
        {
            b.MovingLight(new MovingLightDef
            {
                Id = Beacons[i], Room = beacons[i].Room, Position = new Vector3(beacons[i].X, beacons[i].Y, beacons[i].Z), Kind = MovingLightKind.Spin, Colour = BeaconRed,
                Range = 16f, ConeDegrees = 80f, PitchDegrees = -24f, PeriodSeconds = 1.5f + 0.13f * i, OnAlarm = true,
            });
        }

        b.Prop("jetty.bollard.1", Jetty, new Vector3(JettyX1 - 1.4f, SeaSideY, -2.7f), new Vector3(JettyX1 - 1f, SeaSideY + 0.6f, -2.3f), "gun_black", 1f);
        b.Prop("jetty.bollard.2", Jetty, new Vector3(JettyX1 - 1.4f, SeaSideY, 2.3f), new Vector3(JettyX1 - 1f, SeaSideY + 0.6f, 2.7f), "gun_black", 1f);

        // The boat: the room is her deck; her wheelhouse is forward and her hull is below the rail.
        b.Prop("boat.house", Boat, new Vector3(JettyX1 + 4.2f, SeaSideY, -1.3f), new Vector3(JettyX1 + 6.4f, SeaSideY + 1.9f, 1.3f), "ship_house", 1.9f);
        b.Scenery("boat.hull", Boat, new Vector3(JettyX1, SeaSideY - 0.9f, -TrenchHalf - 0.15f), new Vector3(BoatX1 + 0.2f, SeaSideY - 0.02f, TrenchHalf + 0.15f), "ship_hull", 2f);
    }
}
