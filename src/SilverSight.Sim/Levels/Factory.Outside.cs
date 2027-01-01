using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The apron in front of the works, the jet on it, the helicopter that comes, and a strip of desert long enough to leave by.
public static partial class Factory
{
    /// <summary>The box the jet is drawn in place of, the helicopter, what is left of it, and what bars the doorway until the shutter is up.</summary>
    public const string JetHull = "jet.hull", Heli = "heli.1", HeliWreck = "wreck.heli.", ShutterBar = "shutter.bar", ShutterLeaf = "shutter.leaf";

    /// <summary>What the ids of everything standing on the strip start with; a lorry is a cab and a load with one number.</summary>
    public const string OnTheStrip = "strip.way.";

    /// <summary>Where the jet's middle stands, and how far down the strip the tarmac goes from there.</summary>
    public const float JetZ = 34f, RunMetres = 600f;

    /// <summary>Half the width of the open ground and of the tarmac, and how far either side the jet can be steered: no further than the tarmac.</summary>
    private const float OpenHalf = 44f, TarmacHalf = 14f, JetSteers = 11f;

    /// <summary>How high the front of the works is, and how high over the ground the helicopter hangs.</summary>
    private const float FrontHigh = 14f, HoverHigh = 13f;

    /// <summary>Where the apron ends and each stretch of the strip does.</summary>
    private static readonly float[] StripLines = [50f, 200f, 350f, 500f, 670f];

    /// <summary>Where it hangs, and where it comes down: into the front of the works, under the long window.</summary>
    private static readonly Vector2 Hover = new(-5f, 24f);

    private static readonly Vector3 CrashAt = new(17f, 0.6f, 2.9f);

    /// <summary>What stands in the jet's way: lorries the Meridian came in, and two that are burning. Metres south of the door, and across. First guesses.</summary>
    private static readonly (float Z, float X, bool Burning)[] InTheWay = [(165f, 2.5f, false), (238f, -4f, true), (305f, 5f, false), (372f, -1f, false), (440f, -6.5f, true), (505f, 3.5f, false)];

    /// <summary>The side door in the front that Eagle comes out of: how far along it is.</summary>
    private const float EagleX = 27f;

    /// <summary>Under the desert sky.</summary>
    private static RoomDef Open(RoomDef room) => room with
    {
        OpenSky = true, SeenFromAbove = true, Ambient = Day, Fog = new FogDef(Horizon, 120f, 390f), LightCell = 6f, TextureMetres = 6f, RailHeight = 1.1f, RailTexture = "clear",
    };

    private static void BuildOutside(LevelBuilder b, List<string> trouble)
    {
        b.Box(Apron, -OpenHalf, 0.3f, OpenHalf, StripLines[0], 0f, FrontHigh, DesertLook, room => Open(room) with { RailEdges = [East, South, West], LightCell = 4f });
        for (int i = 0; i < Strips.Count; i++)
        {
            b.Box(Strips[i], -OpenHalf, StripLines[i], OpenHalf, StripLines[i + 1], 0f, FrontHigh, DesertLook, room => Open(room) with { RailEdges = [North, East, South, West], LightCell = 10f });
            b.Link(i == 0 ? Apron : Strips[i - 1], Strips[i]);
        }

        Cut(b, trouble, Dispatch, Apron, ShutterX, 0.15f, ShutterHalf * 2f, ShutterHigh);
        BuildShutter(b);
        BuildFront(b);
        BuildApron(b);
        BuildStrip(b);
        HelicopterAt(b);
    }

    /// <summary>The roller shutter between dispatch and the apron, shut until the player is back at it.</summary>
    private static void BuildShutter(LevelBuilder b)
    {
        float west = ShutterX - ShutterHalf, east = ShutterX + ShutterHalf;
        b.Barrier(ShutterBar, Dispatch, new Vector3(west, 0f, -0.16f), new Vector3(east, ShutterHigh, -0.1f), "clear");
        b.Staged(ShutterLeaf, Dispatch, new Vector3(west, 0f, -0.1f), new Vector3(east, ShutterHigh, -0.03f), "hatch_steel", 1.8f);
        b.Scenery("shutter.roll", Dispatch, new Vector3(west - 0.3f, ShutterHigh, -0.7f), new Vector3(east + 0.3f, ShutterHigh + 0.7f, -0.02f), "gun_steel", 1f);
        b.Scenery("shutter.post.w", Dispatch, new Vector3(west - 0.24f, 0f, -0.2f), new Vector3(west, ShutterHigh, -0.02f), "hazard_stripes", 0.6f);
        b.Scenery("shutter.post.e", Dispatch, new Vector3(east, 0f, -0.2f), new Vector3(east + 0.24f, ShutterHigh, -0.02f), "hazard_stripes", 0.6f);
    }

    /// <summary>The front of the works: white and plain, a long window high up, and a canopy over the loading door.</summary>
    private static void BuildFront(LevelBuilder b)
    {
        void Put(string id, float x0, float y0, float x1, float y1, float deep, string texture, float metres = 2f) =>
            b.Scenery("front." + id, Apron, new Vector3(x0, y0, 0.3f), new Vector3(x1, y1, 0.3f + deep), texture, metres);

        // The long window, pane by pane, with the dark of the hall behind it.
        Put("window.dark", -32f, 5.5f, 32f, 9f, 0.02f, "glass_dark", 3f);
        for (int i = 0; i < 16; i++)
        {
            float x = -32f + i * 4f;
            b.Glass($"front.pane.{i + 1}", Apron, new Vector3(x + 0.08f, 5.6f, 0.36f), new Vector3(x + 3.92f, 8.9f, 0.4f));
            Put($"mullion.{i}", x - 0.08f, 5.4f, x + 0.08f, 9.1f, 0.14f, "gun_steel", 1f);
        }

        Put("sill", -32.2f, 5.2f, 32.2f, 5.5f, 0.24f, "machine_white");
        Put("head", -32.2f, 9f, 32.2f, 9.3f, 0.24f, "machine_white");
        Put("foot", -OpenHalf, 0f, ShutterX - ShutterHalf - 0.3f, 0.9f, 0.06f, "cloth_slate");
        Put("foot.east", ShutterX + ShutterHalf + 0.3f, 0f, OpenHalf, 0.9f, 0.06f, "cloth_slate");
        Put("door.side", EagleX - 0.55f, 0f, EagleX + 0.55f, 2.2f, 0.09f, "door_side", 2.2f);
        Put("canopy",ShutterX - 4f, 4.2f, ShutterX + 4f, 4.5f, 2.4f, "cloth_teal");
        Put("sign", ShutterX - 1.9f, 9.7f, ShutterX + 1.9f, 13.5f, 0.08f, "sign_works_name", 3.8f);
        foreach (float x in (float[])[-38f, 37f])
        {
            Put($"vent.{x:0}", x - 1.6f, 6f, x + 1.6f, 8.6f, 0.5f, "vent_grille", 1.6f);
        }
    }

    private static void BuildApron(LevelBuilder b)
    {
        // The box is the jet's body, not its wings: they are overhead for anybody on foot.
        b.Prop(JetHull, Apron, new Vector3(-1.5f, 0f, JetZ - 7.5f), new Vector3(1.5f, 2.2f, JetZ + 7.5f), "gun_black");
        b.Scenery("apron.tarmac", Apron, new Vector3(-26f, 0f, 0.3f), new Vector3(26f, 0.012f, 50f), "tarmac", 6f);

        // From the door to the jet, always something a few steps on: blocks, pallets, a bowser, and the lorries the Meridian came in.
        RoomFitter apron = new(b, Apron);
        apron.Solid(-1.4f, 7.4f, 1.6f, 8.2f, 1.1f, "concrete_wall", 1.2f).Solid(6.6f, 7.4f, 9.6f, 8.2f, 1.1f, "concrete_wall", 1.2f).Solid(-9f, 12.4f, -6f, 13.6f, 1.15f, "crate_stencil", 1.2f).Solid(3f, 14.4f, 6f, 15.6f, 1.15f, "cargo_case", 1.2f)
            .Solid(11.4f, 17f, 14.4f, 18.2f, 1.15f, "crate_stencil", 1.2f).Solid(-14.6f, 19.6f, -11.6f, 20.4f, 1.1f, "concrete_wall", 1.2f).Solid(5.4f, 24.4f, 8.4f, 25.2f, 1.1f, "concrete_wall", 1.2f).Solid(-7.4f, 31.4f, -4.4f, 32.6f, 1.15f, "cargo_case", 1.2f).Solid(6f, 35.4f, 9f, 36.6f, 1.15f, "crate_stencil", 1.2f)
            // Beside the strip and not on it: nothing stands where the jet goes.
            .Solid(-8.4f, 44.6f, -5.4f, 45.4f, 1.1f, "concrete_wall", 1.2f);
        Lorry(b, "apron.lorry.1", Apron, -19f, 10f);
        Lorry(b, "apron.lorry.2", Apron, 20f, 27f);
        Lorry(b, "apron.lorry.3", Apron, -18f, 38f);

        // Two long stores at the sides, behind which people come from who come on foot.
        foreach ((string id, float x, float z) in ((string, float, float)[])[("w", -33f, 26f), ("e", 29f, 12f)])
        {
            b.Prop($"apron.store.{id}", Apron, new Vector3(x, 0f, z), new Vector3(x + 4f, 2.9f, z + 10f), id == "w" ? "container_blue" : "container_green", 2.9f);
        }

        // Nobody walks off down the strip: a knee-high line of blocks would be jumped, so it is only the way that is shut.
        b.Barrier("apron.end", Apron, new Vector3(-OpenHalf, 0f, 49.6f), new Vector3(OpenHalf, 1.2f, 49.7f), "clear");
    }

    /// <summary>An army lorry with a cover over its back, nose to the north. What stops a body is two boxes.</summary>
    private static void Lorry(LevelBuilder b, string id, string room, float x, float z, bool burning = false)
    {
        string skin = burning ? "scorch" : "paint_olive";
        b.Prop($"{id}.cab", room, new Vector3(x - 1.2f, 0.45f, z - 3.6f), new Vector3(x + 1.2f, 2.5f, z - 1.6f), skin, 2f);
        b.Prop($"{id}.load", room, new Vector3(x - 1.25f, 0.7f, z - 1.4f), new Vector3(x + 1.25f, 2.9f, z + 3.6f), burning ? "scorch" : "camo_net", 2f);
        b.Scenery($"{id}.bed", room, new Vector3(x - 1.1f, 0.5f, z - 1.6f), new Vector3(x + 1.1f, 0.7f, z + 3.6f), "gun_black", 1f);
        b.Scenery($"{id}.glass", room, new Vector3(x - 1f, 1.6f, z - 3.63f), new Vector3(x + 1f, 2.3f, z - 3.6f), "glass_dark", 1f);
        foreach (float along in (float[])[-2.6f, 0.4f, 2.4f])
        {
            b.Scenery($"{id}.wheels.{along:0.0}", room, new Vector3(x - 1.27f, 0f, z + along - 0.45f), new Vector3(x + 1.27f, 0.9f, z + along + 0.45f), "rubber_tyre", 0.9f);
        }

        if (burning)
        {
            b.Scenery($"{id}.fire.1", room, new Vector3(x - 0.9f, 2.9f, z - 0.4f), new Vector3(x + 0.7f, 3.9f, z + 1.4f), "flame_glow", 1.2f);
            b.Scenery($"{id}.fire.2", room, new Vector3(x - 0.5f, 2.5f, z - 3f), new Vector3(x + 0.6f, 3.2f, z - 2.1f), "flame_glow", 1f);
            b.BareLamp($"{id}.glow", room, new Vector3(x, 4f, z), new Vector3(1.6f, 0.7f, 0.25f), 14f);
        }
    }

    /// <summary>A tarmac strip with paint on it, drifted over at the edges; the lorries on it; and what there is beside it to go by.</summary>
    private static void BuildStrip(LevelBuilder b)
    {
        string At(float z) => z < StripLines[0] ? Apron : Strips[Math.Min(Strips.Count - 1, Array.FindLastIndex(StripLines, line => z >= line))];
        for (int i = 0; i < Strips.Count; i++)
        {
            b.Scenery($"strip.tarmac.{i}", Strips[i], new Vector3(-TarmacHalf, 0f, StripLines[i]), new Vector3(TarmacHalf, 0.012f, MathF.Min(StripLines[i + 1], JetZ + RunMetres)), "tarmac", 6f);
        }

        int mark = 0;
        for (float z = 56f; z < JetZ + RunMetres - 12f; z += 16f)
        {
            mark++;
            b.Scenery($"strip.line.{mark}", At(z), new Vector3(-0.25f, 0f, z), new Vector3(0.25f, 0.02f, z + 7f), "runway_paint");
            foreach (float side in (float[])[-1f, 1f])
            {
                b.Scenery($"strip.light.{mark}.{side:0}", At(z), new Vector3(side * 14.6f - 0.15f, 0f, z), new Vector3(side * 14.6f + 0.15f, 0.25f, z + 0.3f), "plant_yellow", 0.4f);
            }
        }

        for (int i = 0; i < 7; i++)
        {
            b.Scenery($"strip.end.{i}", Strips[^1], new Vector3(-12.2f + i * 3.6f, 0f, JetZ + RunMetres - 11f), new Vector3(-10.2f + i * 3.6f, 0.02f, JetZ + RunMetres - 2f), "runway_paint");
        }

        for (int i = 0; i < InTheWay.Length; i++)
        {
            Lorry(b, $"{OnTheStrip}{i + 1}", At(InTheWay[i].Z), InTheWay[i].X, InTheWay[i].Z, InTheWay[i].Burning);
        }

        // Rocks beside it, by a rule and not by chance: without them nothing would say how fast it is going.
        for (int i = 0; i < 64; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f, z = 58f + i * 9.4f, x = side * (18f + i * 37 % 21), size = 0.5f + 0.22f * (i * 7 % 6);
            b.Scenery($"strip.rock.{i}", At(z), new Vector3(x - size, 0f, z - size * 0.8f), new Vector3(x + size, size * 1.1f, z + size * 0.8f), "desert_rock", 2f, i * 53f % 90f);
        }

        foreach ((float x, float z) in ((float, float)[])[(-19f, 120f), (19f, 260f), (-19f, 410f), (19f, 560f)])
        {
            b.Scenery($"strip.mast.{z:0}", At(z), new Vector3(x - 0.06f, 0f, z - 0.06f), new Vector3(x + 0.06f, 5f, z + 0.06f), "gun_steel", 1f);
            b.Scenery($"strip.sock.{z:0}", At(z), new Vector3(x, 4.4f, z - 0.25f), new Vector3(x + 1.8f, 4.9f, z + 0.25f), "cloth_orange", 0.8f);
        }
    }

    /// <summary>The helicopter where it hovers: one box, which is what its ropes hang from. What it looks like is the game's own model.</summary>
    private static void HelicopterAt(LevelBuilder b)
    {
        Vector3 at = new(Hover.X, HoverHigh, Hover.Y);
        b.Scenery($"{Heli}.body", Apron, at + new Vector3(-1.1f, 0f, -2.4f), at + new Vector3(1.1f, 2.1f, 2.4f), "gun_black", 1.6f);
        b.Pad($"{Heli}.land", Apron, new Vector3(Hover.X, 0f, Hover.Y), FaceNorth);

        // What is left of it, in the front of the works.
        (float X, float Y, float Z, float Wide, float High, float Deep, float Yaw, string Skin)[] parts =
        [
            (0f, 0f, -1.4f, 2.2f, 1.6f, 4.4f, 24f, "scorch"), (2.6f, 0f, 1.2f, 1.2f, 0.7f, 2.2f, -38f, "gun_black"), (-2.4f, 0f, 0.9f, 1.4f, 0.5f, 1.6f, 61f, "gun_black"), (1.2f, 1.2f, -2.4f, 0.5f, 3.4f, 0.5f, 12f, "gun_black"),
        ];
        for (int i = 0; i < parts.Length; i++)
        {
            (float x, float y, float z, float wide, float high, float deep, float yaw, string skin) = parts[i];
            Vector3 middle = new(CrashAt.X + x, y, CrashAt.Z + z);
            b.Scenery($"{HeliWreck}{i + 1}", Apron, middle - new Vector3(wide / 2f, 0f, deep / 2f), middle + new Vector3(wide / 2f, high, deep / 2f), skin, 2f, yaw);
        }

        b.Scenery($"{HeliWreck}fire.1", Apron, CrashAt + new Vector3(-0.8f, 0.8f, -2f), CrashAt + new Vector3(0.9f, 2.4f, 0f), "flame_glow", 1.4f);
        b.Scenery($"{HeliWreck}fire.2", Apron, CrashAt + new Vector3(2.1f, 0f, 0.8f), CrashAt + new Vector3(3f, 0.9f, 1.7f), "flame_glow", 1f);
        b.Scenery($"{HeliWreck}fire.3", Apron, new Vector3(CrashAt.X - 1.6f, 5.4f, 0.5f), new Vector3(CrashAt.X + 0.6f, 7.6f, 0.9f), "flame_glow", 1.6f);

        // What it did to the front: burnt wall, and inside that a ragged hole up through the long window, in steps because every box here is square.
        (float X0, float Y0, float X1, float Y1, string Skin)[] torn =
        [
            (-5.2f, 2f, 4.6f, 7f, "scorch"), (-4f, 7f, 3.2f, 10.4f, "scorch"),
            (-3.6f, 3.1f, 2.9f, 6.2f, "cloth_black"), (-4.4f, 4.2f, -3.6f, 5.6f, "cloth_black"), (-2.7f, 6.2f, 3.7f, 7.9f, "cloth_black"), (-1.8f, 7.9f, 1.6f, 9.2f, "cloth_black"), (2.9f, 4.9f, 3.8f, 6.2f, "cloth_black"),
        ];
        for (int i = 0; i < torn.Length; i++)
        {
            (float x0, float y0, float x1, float y1, string skin) = torn[i];
            b.Scenery($"{HeliWreck}torn.{i + 1}", Apron, new Vector3(CrashAt.X + x0, y0, 0.31f), new Vector3(CrashAt.X + x1, y1, skin == "scorch" ? 0.56f : 0.58f), skin, 3f);
        }
    }

    private static DropLine[] RopesOf(string id) =>
    [
        new DropLine(id + ".land", HoverHigh) { From = id + ".body", Offset = new Vector3(-1.5f, 0f, 0f) },
        new DropLine(id + ".land", HoverHigh) { From = id + ".body", Offset = new Vector3(1.5f, 0f, 0f) },
    ];

    /// <summary>What its two tanks take, how small a mark its pilot is, and what its gun does against the usual. SURFACE's, for the one alone. First guesses.</summary>
    public const float TankHealth = 300f, PilotMark = 0.2f, GunScale = 0.5f;

    private static HelicopterDef[] Helicopters =>
    [
        new(Heli, Heli + ".", Heli + ".body")
        {
            After = Back, AfterSeconds = 16f, From = new Vector3(-100f, 26f, 90f), Away = new Vector3(70f, 22f, -20f), FlySeconds = 7f, HoverYaw = 180f, Message = "A HELICOPTER, OVER THE STRIP",
            Gunners = 3, GunScale = GunScale, FightsFrom = FromSecret, TankHealth = TankHealth, PilotMark = PilotMark, PartnerHits = 1.1f, Round = new Vector3(0f, 0f, 30f), CrashAt = CrashAt, ShattersMetres = 13f, Wreck = HeliWreck,
        },
    ];
}
