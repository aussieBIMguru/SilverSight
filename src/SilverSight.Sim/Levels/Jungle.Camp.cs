using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The camp: three huts you can go into (the command hut, the generator shed, the bunkhouse), the cages,
// the gate and its two towers, the two gun pits, and the radio mast on the hill.
public static partial class Jungle
{
    /// <summary>The ids of the rooms you can go into.</summary>
    public const string Command = "camp.command", GeneratorShed = "camp.generator", Bunkhouse = "camp.bunkhouse";

    /// <summary>The two leaves of the gate: a charge that takes them away has blown it.</summary>
    public static IReadOnlyList<string> GateLeaves { get; } = ["gate.leaf.north", "gate.leaf.south"];

    /// <summary>The two anti-air guns, as the things a blast takes away.</summary>
    public static IReadOnlyList<string> Guns { get; } = ["aa.gun.west", "aa.gun.east"];

    /// <summary>The two tower lights, which the generator and the breaker beside it power.</summary>
    public static IReadOnlyList<string> TowerLights { get; } = ["tower.north.light", "tower.south.light"];

    /// <summary>The platforms on the gate towers, as rooms: north, south.</summary>
    public static IReadOnlyList<string> TowerRooms { get; } = ["tower.north.top", "tower.south.top"];

    /// <summary>
    /// Where the gate towers stand: astride the palisade either side of the gateway, so the man on each
    /// looks straight down on the ground outside. Their middle in X, half their width, and each one's
    /// north and south sides.
    /// </summary>
    public const float TowerX = CampWest + Stake / 2f, TowerHalf = 1.2f;

    /// <inheritdoc cref="TowerX"/>
    public static readonly float[] TowerZ0 = [GateNorth - 1.7f, GateSouth], TowerZ1 = [GateNorth, 36f - Wall];

    /// <summary>Where a charge goes: on the gate, on each gun, on the mast.</summary>
    public const string GateCharge = "gate.charge", MastCharge = "mast.charge", GunChargeWest = "aa.charge.west", GunChargeEast = "aa.charge.east";

    /// <summary>A place for the spare charge: on the generator, inside its shed. Nothing asks for it.</summary>
    public const string GeneratorCharge = "generator.charge";

    /// <summary>What you came for, and what the story's page for this mission is found by.</summary>
    public const string Plans = "jungle.plans", Manifest = "jungle.manifest";

    /// <summary>The middle of each gun in plan, and of the mast.</summary>
    public static readonly Vector2 GunWest = new(138f, 16f), GunEast = new(154.6f, 16f), Mast = new(190f, 26f);

    // Insides, as west, north, east, south.
    private static readonly (float X0, float Z0, float X1, float Z1) CommandBox = (118f, 12f, 128f, 20f), ShedBox = (116f, 44f, 122f, 50f), BunkBox = (147f, 36f, 157f, 44f);

    /// <summary>What must stand on the ground before it is laid: the huts' outsides, and the cages' wire.</summary>
    private static void BuildCampBlocks(Site s)
    {
        foreach ((string id, (float x0, float z0, float x1, float z1), string outside) in ((string, (float, float, float, float), string)[])
            [(Command, CommandBox, "timber_wall"), (GeneratorShed, ShedBox, "metal_panel"), (Bunkhouse, BunkBox, "timber_wall")])
        {
            s.Yard.Solid(id, x0 - Wall, z0 - Wall, x1 + Wall, z1 + Wall, outside);
        }

        // The gate towers: each a stockade of logs with its marksman standing on top (BuildGate).
        for (int i = 0; i < TowerZ0.Length; i++)
        {
            s.Yard.Solid($"tower.{i + 1}", TowerX - TowerHalf, TowerZ0[i], TowerX + TowerHalf, TowerZ1[i], "palisade");
        }

        // The cages, in the south-east corner: wire on two sides, the palisade and the rock on the others,
        // and a gap in the wire for a gate.
        s.Yard.Fence("cage.north.west", BunkBox.X0 - Wall, 46f, 149.4f, 46f);
        s.Yard.Fence("cage.north.east", 152.6f, 46f, CampEast, 46f);
        s.Yard.Fence("cage.west", BunkBox.X0 - Wall, 46f, BunkBox.X0 - Wall, CampSouth);
    }

    private static void BuildCamp(Site s)
    {
        LevelBuilder b = s.Builder;
        string Inside(string id, (float X0, float Z0, float X1, float Z1) box, RoomLook look, Vector2 door, string roof)
        {
            string room = b.Box(id, box.X0, box.Z0, box.X1, box.Z1, CampY, CampY + Ceiling, look, def => def with { Ambient = new Vector3(0.17f, 0.16f, 0.14f), TextureMetres = 2f });
            string ground = string.Empty;
            foreach ((float dx, float dz) in ((float, float)[])[(0.3f, 0f), (-0.3f, 0f), (0f, 0.3f), (0f, -0.3f)])
            {
                ground = ground.Length > 0 ? ground : s.Yard.At(door.X + dx, door.Y + dz);
            }

            if (ground.Length == 0 || b.Doorway(ground, room, door, 1.2f, 2.1f, Frame, Wooden).Count == 0)
            {
                s.Trouble.Add($"The door of '{id}' at ({door.X}, {door.Y}) has no ground to open onto.");
            }

            // A roof with eaves, only looked at.
            b.Scenery(id + ".roof", s.Far, new Vector3(box.X0 - 0.9f, CampY + WallTop, box.Z0 - 0.9f), new Vector3(box.X1 + 0.9f, CampY + WallTop + 0.35f, box.Z1 + 0.9f), roof, 2f);
            return room;
        }

        string command = Inside(Command, CommandBox, Hut, new Vector2(123f, CommandBox.Z1 + Wall / 2f), "thatch");
        string shed = Inside(GeneratorShed, ShedBox, Shed, new Vector2(ShedBox.X1 + Wall / 2f, 47f), "hull_rust");
        string bunk = Inside(Bunkhouse, BunkBox, Hut, new Vector2(BunkBox.X0 - Wall / 2f, 40f), "thatch");

        // The command hut: a map table with the plans on it, a radio, a cot, a lamp.
        b.Prop("command.table", command, new Vector3(124.6f, CampY, 12.6f), new Vector3(127.4f, CampY + 0.8f, 14.2f), "wood_dark", 1f);
        b.Scenery("command.map", command, new Vector3(124.8f, CampY + 0.8f, 12.75f), new Vector3(127.2f, CampY + 0.82f, 14.05f), "plans_map", 2.4f);
        b.Item(Plans, command, new Vector3(126f, CampY + 0.86f, 14f), ItemKind.Quest);
        b.Prop("command.radio", command, new Vector3(118.2f, CampY, 12.2f), new Vector3(119.6f, CampY + 1.1f, 13f), "console", 1f);
        b.Prop("command.cot", command, new Vector3(118.2f, CampY, 17.2f), new Vector3(120.2f, CampY + 0.45f, 19.8f), "blanket", 1f);
        b.Prop("command.files", command, new Vector3(127.2f, CampY, 17f), new Vector3(127.9f, CampY + 1.5f, 19f), "filing_cabinet", 1f);
        b.Lamp("command.lamp", command, new Vector3(123f, CampY + Ceiling - 0.15f, 15.4f), WarmLamp * 1.3f, 9f);
        b.Button("alarm.command", command, new Vector3(CommandBox.X1 - 0.03f, CampY + 1.3f, 15.5f), ButtonAction.Alarm, "button_hurt");

        // The generator shed: the set itself, a breaker for the quiet way, fuel.
        b.Prop("generator.set", shed, new Vector3(117.4f, CampY, 44.3f), new Vector3(120.6f, CampY + 1.4f, 45.9f), "engine", 1.6f);
        b.Device(new DeviceDef { Id = "camp.generator.set", Room = shed, Position = new Vector3(119f, CampY + 0.9f, 46f), Kind = DeviceKind.Generator, Links = [.. TowerLights] });
        b.Device(new DeviceDef { Id = "camp.breaker", Room = shed, Position = new Vector3(ShedBox.X0 + 0.03f, CampY + 1.4f, 48f), Kind = DeviceKind.BreakerBox, Links = [.. TowerLights] });
        b.Device(new DeviceDef
        {
            Id = GeneratorCharge, Room = shed, Position = new Vector3(120.64f, CampY + 0.8f, 45.1f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f,
        });
        b.Drum("generator.drum.1", shed, new Vector3(117f, CampY, 49.3f));
        b.Drum("generator.drum.2", shed, new Vector3(118.2f, CampY, 49.3f));
        b.Lamp("generator.lamp", shed, new Vector3(119f, CampY + Ceiling - 0.15f, 47.5f), new Vector3(0.9f, 0.95f, 0.8f), 6f);
        b.Change(shed, def => def with { Hum = 0.8f });

        // The bunkhouse: cots down both sides. The men an alarm brings are in here (Jungle.People.cs).
        for (int i = 0; i < 4; i++)
        {
            float x = 147.4f + i * 2.5f;
            b.Prop($"bunk.cot.north.{i + 1}", bunk, new Vector3(x, CampY, 36.2f), new Vector3(x + 1.9f, CampY + 0.45f, 37.1f), "blanket", 1f);
            b.Prop($"bunk.cot.south.{i + 1}", bunk, new Vector3(x, CampY, 42.9f), new Vector3(x + 1.9f, CampY + 0.45f, 43.8f), "blanket", 1f);
        }

        b.Lamp("bunk.lamp", bunk, new Vector3(152f, CampY + Ceiling - 0.15f, 40f), WarmLamp * 0.6f, 6f);

        BuildGate(s);
        BuildGuns(s);
        BuildMast(s);
    }

    /// <summary>The gate: two leaves that only a blast shifts, the charge's place on their outside, and a tower either side.</summary>
    private static void BuildGate(Site s)
    {
        LevelBuilder b = s.Builder;
        float middle = (GateNorth + GateSouth) / 2f;
        string gap = s.Yard.Holding(CampWest + 0.04f, GateNorth + 0.04f, CampWest + Stake - 0.04f, GateSouth - 0.04f);
        if (gap.Length == 0)
        {
            s.Trouble.Add("The gateway is not one piece of ground.");
            gap = s.At(CampWest + Stake / 2f, middle, "gateway");
        }

        b.Barrier(GateLeaves[0], gap, new Vector3(CampWest + 0.05f, CampY, GateNorth), new Vector3(CampWest + Stake - 0.05f, CampY + WallTop - 0.4f, middle), "gate_timber", 3f);
        b.Barrier(GateLeaves[1], gap, new Vector3(CampWest + 0.05f, CampY, middle), new Vector3(CampWest + Stake - 0.05f, CampY + WallTop - 0.4f, GateSouth), "gate_timber", 3f);

        // The charge goes on the outside (R29; Gavin: "its a bit weird being able to get to the other side of
        // the door pre letting in the commandos"): nobody is inside the camp until the gate is down.
        b.Device(new DeviceDef
        {
            Id = GateCharge, Room = s.At(CampWest - 1.2f, middle, GateCharge), Position = new Vector3(CampWest - 0.04f, CampY + 1.2f, middle), Kind = DeviceKind.PlantSpot,
            Plant = ItemKind.Charge, FuseSeconds = 0f, Needed = true,
        });

        // The towers: a stockade of logs as high as the palisade, a platform on it that is a place of its
        // own (a marksman stands there and sees from there: R29), a thatch roof on posts, and a lamp that
        // sweeps the track.
        (string Id, float Yaw)[] towers = [("tower.north", 70f), ("tower.south", 110f)];
        for (int i = 0; i < towers.Length; i++)
        {
            (string id, float yaw) = towers[i];
            float x = TowerX, z = (TowerZ0[i] + TowerZ1[i]) / 2f, deep = (TowerZ1[i] - TowerZ0[i]) / 2f, top = CampY + WallTop;
            string room = b.Box(TowerRooms[i], x - TowerHalf, TowerZ0[i], x + TowerHalf, TowerZ1[i], top, top + 0.3f, new RoomLook("palisade", "floor_planks", "thatch"), def => def with
            {
                OpenSky = true, SeenFromAbove = true, Ambient = Sunset, Fog = new FogDef(Haze, 6f, 54f), LightCell = 2f,
            });
            foreach ((float dx, float dz) in ((float, float)[])[(-TowerHalf - 0.2f, 0f), (TowerHalf + 0.2f, 0f), (-0.8f, -deep - 0.2f), (0.8f, -deep - 0.2f), (-0.8f, deep + 0.2f), (0.8f, deep + 0.2f)])
            {
                if (s.Yard.At(x + dx, z + dz) is { Length: > 0 } ground)
                {
                    b.Link(ground, room);
                }
            }

            foreach ((float dx, float dz) in ((float, float)[])[(-1.05f, -deep + 0.1f), (1.05f, -deep + 0.1f), (-1.05f, deep - 0.1f), (1.05f, deep - 0.1f)])
            {
                b.Scenery($"{id}.post.{dx}.{dz}", s.Far, new Vector3(x + dx - 0.07f, top, z + dz - 0.07f), new Vector3(x + dx + 0.07f, top + 2.3f, z + dz + 0.07f), "wood_dark", 1f);
            }

            b.Scenery(id + ".roof", s.Far, new Vector3(x - 1.6f, top + 2.3f, z - deep - 0.4f), new Vector3(x + 1.6f, top + 2.55f, z + deep + 0.4f), "thatch", 1.5f);
            b.Scenery(id + ".breast", s.Far, new Vector3(x - TowerHalf - 0.04f, top, z - deep), new Vector3(x - TowerHalf + 0.06f, top + 0.9f, z + deep), "palisade", 1.2f);
            b.MovingLight(new MovingLightDef
            {
                Id = TowerLights[i], Room = room, Position = new Vector3(x - 1.1f, top + 1.9f, z), Kind = MovingLightKind.Sweep, Colour = new Vector3(1.5f, 1.45f, 1.2f), Range = 36f,
                ConeDegrees = 24f, YawDegrees = yaw, PitchDegrees = -22f, SweepDegrees = 70f, PeriodSeconds = 9f + i, Spotlight = true,
            });
        }
    }

    /// <summary>The gun pits: each a gun a charge takes away, a ring of sandbags open to the south, and the charge's place.</summary>
    private static void BuildGuns(Site s)
    {
        LevelBuilder b = s.Builder;
        (string Id, Vector2 At, string Charge)[] guns = [(Guns[0], GunWest, GunChargeWest), (Guns[1], GunEast, GunChargeEast)];
        foreach ((string id, Vector2 at, string charge) in guns)
        {
            string room = s.Yard.Holding(at.X - 2.4f, at.Y - 2.4f, at.X + 2.4f, at.Y + 2.4f);
            if (room.Length == 0)
            {
                s.Trouble.Add($"The gun pit '{id}' is not on one piece of ground.");
                continue;
            }

            b.Barrier(id, room, new Vector3(at.X - 0.8f, CampY, at.Y - 0.8f), new Vector3(at.X + 0.8f, CampY + 1.5f, at.Y + 0.8f), "gun_mount", 1.6f);

            // Twin barrels, pointing up and north: looked at, and gone with the mount (filed with it).
            b.Scenery(id + ".barrels", s.Far, new Vector3(at.X - 0.3f, CampY + 1.5f, at.Y - 1.9f), new Vector3(at.X + 0.3f, CampY + 3.4f, at.Y - 0.2f), "gun_steel", 1f);
            b.Prop(id + ".bags.north", room, new Vector3(at.X - 2.2f, CampY, at.Y - 2.3f), new Vector3(at.X + 2.2f, CampY + 0.95f, at.Y - 1.8f), "sandbags", 1f);
            b.Prop(id + ".bags.west", room, new Vector3(at.X - 2.3f, CampY, at.Y - 1.8f), new Vector3(at.X - 1.8f, CampY + 0.95f, at.Y + 1.6f), "sandbags", 1f);
            b.Prop(id + ".bags.east", room, new Vector3(at.X + 1.8f, CampY, at.Y - 1.8f), new Vector3(at.X + 2.3f, CampY + 0.95f, at.Y + 1.6f), "sandbags", 1f);
            b.Crate(id + ".shells", room, new Vector3(at.X - 1.6f, CampY, at.Y + 0.9f), new Vector3(at.X - 0.9f, CampY + 0.6f, at.Y + 1.6f));
            b.Device(new DeviceDef
            {
                Id = charge, Room = room, Position = new Vector3(at.X, CampY + 0.9f, at.Y + 0.84f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f,
            });
        }
    }

    /// <summary>The radio mast on the hill: a block at its foot for the charge, the lattice above only looked at, and its red lamp.</summary>
    private static void BuildMast(Site s)
    {
        LevelBuilder b = s.Builder;
        string room = s.Yard.Holding(Mast.X - 1.2f, Mast.Y - 1.2f, Mast.X + 1.2f, Mast.Y + 1.2f);
        if (room.Length == 0)
        {
            s.Trouble.Add("The mast's foot is not on one piece of ground.");
            return;
        }

        b.Prop("mast.foot", room, new Vector3(Mast.X - 0.9f, HillY - 0.2f, Mast.Y - 0.9f), new Vector3(Mast.X + 0.9f, HillY + 1.1f, Mast.Y + 0.9f), "concrete_wall", 1.8f);
        for (int tier = 0; tier < 6; tier++)
        {
            float half = 0.75f - tier * 0.1f, low = HillY + 1.1f + tier * 2.6f;
            b.Scenery($"mast.lattice.{tier + 1}", s.Far, new Vector3(Mast.X - half, low, Mast.Y - half), new Vector3(Mast.X + half, low + 2.6f, Mast.Y + half), "mast_lattice", 2.6f);
        }

        b.BareLamp("mast.light", room, new Vector3(Mast.X, HillY + 3.2f, Mast.Y + 1.3f), new Vector3(1.2f, 0.25f, 0.2f), 9f);
        b.Device(new DeviceDef
        {
            Id = MastCharge, Room = room, Position = new Vector3(Mast.X, HillY + 0.8f, Mast.Y + 0.94f), Kind = DeviceKind.PlantSpot, Plant = ItemKind.Charge, FuseSeconds = 0f,
        });

        // The mast guard's shelter: a lean-to with a bench, beside the path.
        s.Stand("mast.shelter.back", 186f, 22f, 188f, 22.3f, 2.2f, "palisade", 2f);
        s.Show("mast.shelter.roof", 185.8f, 21.8f, 188.2f, 24f, 2.2f, 2.35f, "thatch", 2f);
        s.Stand("mast.bench", 186.2f, 22.5f, 187.8f, 22.95f, 0.45f, "wood_dark");
    }
}
