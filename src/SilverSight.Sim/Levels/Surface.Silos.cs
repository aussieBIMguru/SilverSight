using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// The round room at the end of each outpost (Gavin, 30 Dec 2026: "a circular room with a hatch that biparts at the top and bottom with a
// gantry around it … the top of a missile pokes its head out from below. They're repurposed shafts that are circularly set as launch silos
// below"). All three stay shut until the second relay goes out, whichever that is, and then all three open at once.
public static partial class Surface
{
    /// <summary>From the middle of a silo's room to its outside walls, and to the rail round the shaft: eight sides outside, and eight inside.</summary>
    public const float SiloOut = 5.8f, SiloIn = SiloOut * 0.41421356f;

    /// <summary>How high the room is over its gantry; how deep the shaft goes below that; and how far up it goes over the upper doors.</summary>
    private const float SiloHigh = 4.4f, SiloDeep = 15f, SiloCollar = 5f;

    /// <summary>Seconds from the second relay to the doors starting to part, how long they take, and how long the missile takes to come up after that. First guesses.</summary>
    public const float SiloOpenAfter = 1f, SiloDoorSeconds = 4f, MissileUpSeconds = 7f;

    /// <summary>How far over the gantry a missile's tip ends, and how far it has come up to get there: before that it is under the shut doors.</summary>
    public const float MissileShows = 2.6f, MissileRise = 3.5f;

    /// <summary>The middle of each outpost's silo, west, east and south, at the height of its gantry.</summary>
    public static IReadOnlyList<Vector3> Silos { get; } = [new(6.8f, 0f, 55f), new(143.9f, 0f, 64.1f), new(83.5f, ChamberY, 119.1f)];

    /// <summary>The room in the middle of one, which nobody can walk into; and one of its lengths of gantry, by the side it is on: "n", "e", "s" or "w".</summary>
    public static string ShaftOf(string relay) => relay + ".shaft";

    /// <inheritdoc cref="ShaftOf"/>
    private static string GantryOf(string relay, string side) => $"{relay}.{side}";

    /// <summary>What the ids of everything that opens, west and east leaf, start with; what comes up; and what stands there once it has, which stops a bullet.</summary>
    private const string LeafWest = "silo.leaf.w.", LeafEast = "silo.leaf.e.", Rising = "silo.rising.", Risen = "silo.risen.";

    /// <summary>The four lengths of gantry round a shaft, and the shaft. The one the relay is on has the outpost's own name for its relay room.</summary>
    /// <param name="b">The level.</param>
    /// <param name="relay">The relay room's id.</param>
    /// <param name="at">The middle, at the gantry's height.</param>
    /// <param name="relaySide">The side the relay is on.</param>
    /// <param name="look">The walls, deck and ceiling.</param>
    /// <param name="air">The light and the sound of it.</param>
    private static void BuildSilo(LevelBuilder b, string relay, Vector3 at, string relaySide, RoomLook look, Func<RoomDef, RoomDef> air)
    {
        const float far = SiloOut, near = SiloIn;
        Vector2 middle = new(at.X, at.Z);
        string Length(string side, params Vector2[] outline)
        {
            string id = side == relaySide ? relay : GantryOf(relay, side);
            return b.Room(air(new RoomDef
            {
                Id = id, Outline = [.. outline.Select(point => middle + point)], FloorY = at.Y, CeilingY = at.Y + SiloHigh, FloorAnchor = middle, Look = look with { Floor = "gantry_grate" },
            }) with { RailTexture = "railing", RailHeight = 1.1f, Echo = 0.7f, Hum = 0.3f });
        }

        string north = Length("n", new(-near, -far), new(near, -far), new(far, -near), new(-far, -near)), south = Length("s", new(-far, near), new(far, near), new(near, far), new(-near, far));
        string west = Length("w", new(-far, -near), new(-near, -near), new(-near, near), new(-far, near)), east = Length("e", new(near, -near), new(far, -near), new(far, near), new(near, near));
        string shaft = b.Box(ShaftOf(relay), at.X - near, at.Z - near, at.X + near, at.Z + near, at.Y, at.Y + SiloHigh, new RoomLook("silo_wall", "clear", "clear"), room => air(room) with { RailTexture = "railing", RailHeight = 1.1f });
        foreach (string side in (string[])[west, east])
        {
            b.Link(north, side);
            b.Link(south, side);
        }

        foreach (string side in (string[])[north, south, west, east])
        {
            b.Link(side, shaft, fence: true);
        }

        BuildShaftWalls(b, shaft, at);
        BuildSiloDoors(b, shaft, at);
        BuildRisingMissile(b, shaft, at);
    }

    /// <summary>What is seen down through the lower doors and up through the upper ones: eight walls each way, a floor a long way down, and the sky.</summary>
    private static void BuildShaftWalls(LevelBuilder b, string shaft, Vector3 at)
    {
        const float near = SiloIn, thick = 0.3f, slot = LeafTop + LeafThick;
        void Show(string id, float x0, float y0, float z0, float x1, float y1, float z1, string texture, float metres = 3.4f, float yaw = 0f) =>
            b.Scenery($"{shaft}.{id}", shaft, at + new Vector3(x0, y0, z0), at + new Vector3(x1, y1, z1), texture, metres, yaw);

        // The leaves part to the west and the east, so the walls there stop short to let them by.
        foreach ((string part, float from, float to, float sideFrom, float sideTo) in ((string, float, float, float, float)[])
            [("down", -SiloDeep, -PlateGap, -SiloDeep, -slot), ("up", SiloHigh + PlateGap, SiloHigh + SiloCollar, SiloHigh + slot, SiloHigh + SiloCollar)])
        {
            Show(part + ".n", -near, from, -near - thick, near, to, -near, "silo_wall");
            Show(part + ".s", -near, from, near, near, to, near + thick, "silo_wall");
            Show(part + ".w", -near - thick, sideFrom, -near, -near, sideTo, near, "silo_wall");
            Show(part + ".e", near, sideFrom, -near, near + thick, sideTo, near, "silo_wall");
            Corners(part + ".corner", sideFrom, sideTo, "silo_wall", 3.4f);
        }

        // The rim of each opening, which is what makes a round hole of a square one.
        Corners("rim.down", -LeafTop, -PlateGap, "hazard_stripes", 1f);
        Corners("rim.up", SiloHigh + PlateGap, SiloHigh + LeafTop, "hazard_stripes", 1f);
        Show("bottom", -near, -SiloDeep - 0.3f, -near, near, -SiloDeep, near, "trench_floor");
        Show("sky", -near, SiloHigh + SiloCollar, -near, near, SiloHigh + SiloCollar + 0.1f, near, "shaft_sky_glow", near * 2f);

        // Lit from under the missile and from over the doors. Nobody sees either until they open.
        b.BareLamp(shaft + ".glow.down", shaft, at + new Vector3(0f, 0.4f, 0f), new Vector3(1.1f, 0.62f, 0.34f), 9f);
        b.BareLamp(shaft + ".glow.up", shaft, at + new Vector3(0f, SiloHigh - 0.4f, 0f), ColdLight * 0.7f, 8f);

        void Corners(string id, float y0, float y1, string texture, float metres)
        {
            const float deep = 0.45f, wide = near * 0.41421356f + 0.02f;
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? 1f : -1f) * (near + deep) * 0.70710678f, z = (i < 2 ? 1f : -1f) * (near + deep) * 0.70710678f;
                Show($"{id}.{i + 1}", x - wide, y0, z - deep, x + wide, y1, z + deep, texture, metres, x * z > 0f ? 45f : -45f);
            }
        }
    }

    /// <summary>Between a deck and its rim; between a deck and the doors; and how thick they are.</summary>
    private const float PlateGap = 0.02f, LeafTop = 0.14f, LeafThick = 0.28f;

    /// <summary>Two leaves under the gantry and two over the ceiling. Each is a plate, and the striped edge where it meets the other.</summary>
    private static void BuildSiloDoors(LevelBuilder b, string shaft, Vector3 at)
    {
        const float near = SiloIn, edge = 0.34f;
        foreach ((string part, float y0) in ((string, float)[])[("down", -LeafTop - LeafThick), ("up", SiloHigh + LeafTop)])
        {
            // Turned right round, which changes nothing to look at: a turned thing is drawn by itself, so that it can move, and no blast takes it.
            foreach ((string leaf, float side) in ((string, float)[])[(LeafWest, -1f), (LeafEast, 1f)])
            {
                Leaf($"{leaf}{shaft}.{part}", side, 0f, near, y0, "silo_leaf", near);
                Leaf($"{leaf}{shaft}.{part}.edge", side, 0f, edge, y0 - 0.01f, "hazard_stripes", 1f);
            }
        }

        void Leaf(string id, float side, float from, float to, float y0, string texture, float metres)
        {
            float a = side * from, c = side * to, more = texture == "hazard_stripes" ? 0.02f : 0f;
            b.Scenery(id, shaft, at + new Vector3(MathF.Min(a, c), y0, -near), at + new Vector3(MathF.Max(a, c), y0 + LeafThick + more, near), texture, metres, 180f);
        }
    }

    /// <summary>
    /// The top of a missile, twice: as it comes up, which is only looked at, and as it stands there after, which stops a bullet. Two boxes at
    /// each height, one turned, are what a bullet meets; what is seen is the model at the foot of the lowest of them.
    /// </summary>
    private static void BuildRisingMissile(LevelBuilder b, string shaft, Vector3 at)
    {
        (float Down, float To, float Half, string Skin)[] parts = [(0.7f, 0f, 0.2f, "missile_nose"), (1.5f, 0.7f, 0.48f, "missile_nose"), (2.5f, 1.5f, 0.8f, "missile_nose"), (3.7f, 2.5f, 1.02f, "missile_nose"), (PropModels.MissileHigh, 3.7f, 1.1f, "missile_skin")];
        for (int i = 0; i < parts.Length; i++)
        {
            (float down, float to, float half, string skin) = parts[i];
            foreach (float yaw in (float[])[90f, 45f])
            {
                Vector3 min = at + new Vector3(-half, MissileShows - down, -half), max = at + new Vector3(half, MissileShows - to, half), under = new(0f, MissileRise, 0f);
                string model = i == parts.Length - 1 && yaw == 90f ? PropModels.MissileTop : PropModels.Unseen;
                b.Add(new PropDef($"{Rising}{shaft}.{i + 1}.{yaw:0}", shaft, min - under, max - under, skin, 3.2f, Scenery: true, YawDegrees: yaw) { Model = model });
                b.Add(new PropDef($"{Risen}{shaft}.{i + 1}.{yaw:0}", shaft, min, max, skin, 3.2f, YawDegrees: yaw) { Model = model });
            }
        }
    }

    /// <summary>What happens to all three when the second relay goes out: the doors part, over the player and under them, and then the missiles come up.</summary>
    private static SceneChangeDef[] SilosOpen(Field land)
    {
        PropDef[] all = [.. ((string[])[ShaftOf(OneRelay), ShaftOf(TwoRelay), ShaftOf(ThreeRelay), land.Far]).SelectMany(land.Builder.PropsOf)];
        string[] Named(string start) => [.. all.Select(prop => prop.Id).Where(id => id.StartsWith(start, StringComparison.Ordinal))];
        SceneChangeDef opens = new(Relays) { AfterCount = AfterTwo, AfterSeconds = SiloOpenAfter, TravelSeconds = SiloDoorSeconds };
        return
        [
            opens with { Moves = Named(LeafWest), Travel = new Vector3(-SiloIn, 0f, 0f), Rumble = 0.6f },
            opens with { Moves = Named(LeafEast), Travel = new Vector3(SiloIn, 0f, 0f) },
            opens with
            {
                Moves = Named(Rising), Hides = Named(Rising), Shows = Named(Risen), Travel = new Vector3(0f, MissileRise, 0f), AfterSeconds = SiloOpenAfter + SiloDoorSeconds, TravelSeconds = MissileUpSeconds, Rumble = 0.4f,
            },
        ];
    }

    /// <summary>
    /// What stands on a silo's gantry, put there by side: the relay with a rack either side of it, a console on each of the two sides next to
    /// it, and the way in left clear.
    /// </summary>
    private static void FurnishSilo(LevelBuilder b, string relay, Vector3 at, string relaySide)
    {
        // Along a side, and out from the middle, turned to whichever side it is.
        void Put(string side, float a0, float a1, float out0, float out1, float y0, float y1, string texture, float metres, bool solid)
        {
            (float x0, float z0, float x1, float z1) = side switch
            {
                "n" => (a0, -out1, a1, -out0), "s" => (a0, out0, a1, out1), "w" => (-out1, a0, -out0, a1), _ => (out0, a0, out1, a1),
            };
            string room = side == relaySide ? relay : GantryOf(relay, side), id = $"{relay}.silo.{side}.{texture}.{a0:0.0}";
            Vector3 min = at + new Vector3(x0, y0, z0), max = at + new Vector3(x1, y1, z1);
            if (solid)
            {
                b.Prop(id, room, min, max, texture, metres);
            }
            else
            {
                b.Scenery(id, room, min, max, texture, metres);
            }
        }

        const float wall = SiloOut - 0.02f;
        Put(relaySide, -1.15f, 1.15f, wall - 0.78f, wall, 0f, 2.3f, "relay_front", 2.3f, solid: true);
        Put(relaySide, -0.8f, 0.8f, wall - 0.82f, wall - 0.78f, 2.4f, 3.02f, "sign_relay_glow", 1.6f, solid: false);
        Put(relaySide, -2.3f, -1.25f, wall - 0.7f, wall, 0f, 2f, "server_rack", 2f, solid: true);
        Put(relaySide, 1.25f, 2.3f, wall - 0.7f, wall, 0f, 2f, "server_rack", 2f, solid: true);
        foreach (string side in relaySide is "n" or "s" ? (string[])["w", "e"] : ["n", "s"])
        {
            Put(side, -1.2f, 1.2f, wall - 0.75f, wall, 0f, 0.95f, "console", 1.2f, solid: true);
            Put(side, -1.1f, 1.1f, wall - 0.12f, wall, 1.2f, 1.9f, "monitors_dark", 1.1f, solid: false);
        }

        foreach ((string side, float x, float z) in ((string, float, float)[])[("n", 0f, -4f), ("e", 4f, 0f), ("s", 0f, 4f), ("w", -4f, 0f)])
        {
            string room = side == relaySide ? relay : GantryOf(relay, side);
            b.Lamp($"{relay}.silo.lamp.{side}", room, at + new Vector3(x, SiloHigh - 0.15f, z), ColdLight, 9f);
        }
    }

    /// <summary>The top of each shaft, standing out of its outpost's roof with its doors shut: from the snow, they are seen to part.</summary>
    private static void BuildSiloHeads(Field land)
    {
        for (int i = 0; i < Silos.Count; i++)
        {
            Vector3 at = Silos[i] with { Y = WallTop + (i == 0 ? WestSwell : i == 1 ? EastSwell : 0f) };
            const float half = 3f, high = 1.9f;
            foreach (float yaw in (float[])[0f, 45f])
            {
                land.Builder.Scenery($"silo.head.{i + 1}.{yaw:0}", land.Far, at + new Vector3(-half, -1f, -half), at + new Vector3(half, high, half), "concrete_wall", 3f, yaw);
                land.Builder.Scenery($"silo.head.band.{i + 1}.{yaw:0}", land.Far, at + new Vector3(-half - 0.04f, high - 0.5f, -half - 0.04f), at + new Vector3(half + 0.04f, high - 0.1f, half + 0.04f), "hazard_stripes", 1f, yaw);
            }

            foreach ((string leaf, float x0, float x1) in ((string, float, float)[])[(LeafWest, -half + 0.2f, 0f), (LeafEast, 0f, half - 0.2f)])
            {
                land.Builder.Scenery($"{leaf}head.{i + 1}", land.Far, at + new Vector3(x0, high, -half + 0.2f), at + new Vector3(x1, high + 0.35f, half - 0.2f), "silo_leaf", 2.4f, 180f);
            }
        }
    }
}
