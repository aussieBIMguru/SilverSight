using System.Numerics;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Levels;

// What makes each place in the camp look like what it is (first hostile review, 24 Dec 2026: "no building
// has a window", "the watchtowers do not read as towers", "there is no road and no gate", "interiors are
// bare", "open ground is empty"). Windows on every building, lit where someone is up; towers on legs with
// a cab, a roof and a ladder; a swept road, gate posts and open leaves, a sentry box and a brazier; the
// motor pool's vehicle doors; furniture indoors; a flag, stones round the parade ground, wood piles.
// Nothing here moves a path, a door, an objective or a pick-up.
public static partial class Barracks
{
    private static void BuildDressing(Site s)
    {
        LevelBuilder b = s.Builder;
        string far = s.Yard.At(10f, 110f);

        // Something only looked at, lit by the ground beside it.
        void Looked(string id, Vector3 min, Vector3 max, string texture, float metres = 1f) => b.Scenery(id, s.Beside(min, max), min, max, texture, metres);

        // Something standing on open ground, in one piece of it. Says so if it does not fit, unless it is only a nicety.
        bool OnGround(string id, float x0, float z0, float x1, float z1, float height, string texture, float metres = 1.2f, float yaw = 0f, bool must = true)
        {
            string room = s.Yard.Holding(x0 - 0.15f, z0 - 0.15f, x1 + 0.15f, z1 + 0.15f);
            if (room.Length == 0)
            {
                if (must)
                {
                    s.Trouble.Add($"'{id}' at ({x0}, {z0}) does not stand on one piece of ground.");
                }

                return false;
            }

            float foot = s.Yard.HeightAt((x0 + x1) / 2f, (z0 + z1) / 2f);
            b.Prop(id, room, new Vector3(x0, foot, z0), new Vector3(x1, foot + height, z1), texture, metres, yaw);
            return true;
        }

        // A window on the outside of a wall that runs east and west (at one Z), or north and south (at one X).
        // Named a room, it shows on that room's side of the wall too, as night through glass: a building
        // with windows outside and none within was a box with pictures on it.
        void WindowAtZ(string id, float x, float faceZ, float outwards, float bottom, bool lit, string? inside = null)
        {
            Looked(id, new Vector3(x, bottom, MathF.Min(faceZ, faceZ + outwards * 0.04f)), new Vector3(x + 1.2f, bottom + 1.2f, MathF.Max(faceZ, faceZ + outwards * 0.04f)), lit ? "window_lit" : "window_dark", 1.2f);
            if (inside is not null)
            {
                float a = faceZ - outwards * (Wall + 0.01f), c = faceZ - outwards * (Wall + 0.04f);
                b.Scenery(id + ".inside", inside, new Vector3(x, bottom, MathF.Min(a, c)), new Vector3(x + 1.2f, bottom + 1.2f, MathF.Max(a, c)), "window_dark", 1.2f);
            }
        }

        void WindowAtX(string id, float z, float faceX, float outwards, float bottom, bool lit, string? inside = null)
        {
            Looked(id, new Vector3(MathF.Min(faceX, faceX + outwards * 0.04f), bottom, z), new Vector3(MathF.Max(faceX, faceX + outwards * 0.04f), bottom + 1.2f, z + 1.2f), lit ? "window_lit" : "window_dark", 1.2f);
            if (inside is not null)
            {
                float a = faceX - outwards * (Wall + 0.01f), c = faceX - outwards * (Wall + 0.04f);
                b.Scenery(id + ".inside", inside, new Vector3(MathF.Min(a, c), bottom, z), new Vector3(MathF.Max(a, c), bottom + 1.2f, z + 1.2f), "window_dark", 1.2f);
            }
        }

        const float Sill = 1.1f, UpperSill = UpperY + 1.1f;

        // The mess: lit along its front, dark at the back.
        foreach (float x in (float[])[79.8f, 82.2f, 90.4f, 92.8f])
        {
            WindowAtZ($"mess.window.s.{x:0}", x, 33f + Wall, 1f, Sill, lit: true, "mess");
        }

        foreach (float x in (float[])[81f, 86.4f, 92f])
        {
            WindowAtZ($"mess.window.n.{x:0}", x, 21f - Wall, -1f, Sill, lit: false, "mess");
        }

        WindowAtX("mess.window.e", 26.4f, 96f + Wall, 1f, Sill, lit: true, "mess");

        // The headquarters: the duty room and the back room lit below; above, the office lit, and the
        // room he sleeps in dark. Nothing lit beside the side door.
        // The office's windows are in its south wall only: its west wall is books, and the safe behind them.
        WindowAtX("hq.window.w.duty", 56.4f, 96f - Wall, -1f, Sill, lit: true, "hq.duty");
        WindowAtX("hq.window.w.bedroom", 56.4f, 96f - Wall, -1f, UpperSill, lit: false, "hq.bedroom");
        WindowAtZ("hq.window.n.duty", 99.4f, 54f - Wall, -1f, Sill, lit: true, "hq.duty");
        WindowAtZ("hq.window.n.stair", 109.2f, 54f - Wall, -1f, Sill, lit: false, "hq.stair.foot");
        WindowAtZ("hq.window.n.bedroom", 100.4f, 54f - Wall, -1f, UpperSill, lit: false, "hq.bedroom");
        WindowAtZ("hq.window.n.upper", 105.5f, 54f - Wall, -1f, UpperSill, lit: false, "hq.upper");
        WindowAtX("hq.window.e.back", 66.5f, 120f + Wall, 1f, Sill, lit: true, "hq.back");
        WindowAtX("hq.window.e.upper.1", 57f, 120f + Wall, 1f, UpperSill, lit: false);
        WindowAtX("hq.window.e.upper.2", 66.4f, 120f + Wall, 1f, UpperSill, lit: false);
        WindowAtZ("hq.window.s.back", 117.9f, 72f + Wall, 1f, Sill, lit: false, "hq.back");
        WindowAtZ("hq.window.s.office.1", 98f, 72f + Wall, 1f, UpperSill, lit: true, "hq.office");
        WindowAtZ("hq.window.s.office.2", 100.6f, 72f + Wall, 1f, UpperSill, lit: true, "hq.office");
        WindowAtZ("hq.window.s.upper", 105.5f, 72f + Wall, 1f, UpperSill, lit: false, "hq.upper");

        // A headquarters has more windows than rooms you go into: dark panes along the rest of each face.
        foreach (float x in (float[])[113.4f, 116.6f])
        {
            WindowAtZ($"hq.window.n.east.{x:0}", x, 54f - Wall, -1f, Sill, lit: false);
            WindowAtZ($"hq.window.n.east.upper.{x:0}", x, 54f - Wall, -1f, UpperSill, lit: false);
        }

        foreach (float x in (float[])[110f, 113.2f, 116.6f])
        {
            WindowAtZ($"hq.window.s.east.upper.{x:0}", x, 72f + Wall, 1f, UpperSill, lit: false);
        }

        WindowAtZ("hq.window.s.corridor", 105.5f, 72f + Wall, 1f, Sill, lit: false, "hq.corridor");
        WindowAtX("hq.window.e.ground", 59.4f, 120f + Wall, 1f, Sill, lit: false);
        WindowAtX("hq.window.e.upper.3", 61.6f, 120f + Wall, 1f, UpperSill, lit: false);

        // The motor pool: one dark pane by the side door, and its vehicle doors run back either side of the way in.
        // Each leaf is half the opening, so the pair would shut it.
        WindowAtX("motor.window.e", 74.6f, 52f + Wall, 1f, Sill, lit: false, "motor");
        float leaf = MotorDoorWidth / 2f, jamb = 44f - leaf;
        Looked("motor.door.west", new Vector3(jamb - leaf, 0f, 72f - Wall - 0.05f), new Vector3(jamb, MotorDoorHeight, 72f - Wall - 0.01f), "door_blast", MotorDoorHeight);
        Looked("motor.door.east", new Vector3(44f + leaf, 0f, 72f - Wall - 0.05f), new Vector3(44f + leaf * 2f, MotorDoorHeight, 72f - Wall - 0.01f), "door_blast", MotorDoorHeight);

        // The cabins. Each hut has two panes a side; only the third, where two men sleep, shows a light.
        // They are in the wall between the bunks and past the last one, not behind an upper tier (Gavin,
        // 24 Dec 2026: "some objects overlap windows internally on walls").
        for (int hut = 1; hut <= 3; hut++)
        {
            Cabin cabin = s.Cabins[$"hut.{hut}"];
            foreach (float along in HutWindowsAlong)
            {
                cabin.OnWall($"hut.{hut}.window.n.{along:0}", along, -1, 1.1f, Sill, Sill + 1.1f, "window_dark", 1.1f);
                cabin.OnWall($"hut.{hut}.window.s.{along:0}", along, 1, 1.1f, Sill, Sill + 1.1f, "window_dark", 1.1f);
                cabin.InWall($"hut.{hut}.window.n.{along:0}.inside", along, -1, 1.1f, Sill, Sill + 1.1f, "window_dark", 1.1f);
                cabin.InWall($"hut.{hut}.window.s.{along:0}.inside", along, 1, 1.1f, Sill, Sill + 1.1f, "window_dark", 1.1f);
            }
        }

        s.Cabins["wash"].OnWall("wash.window.s", -1.5f, 1, 1.1f, Sill + 0.3f, Sill + 1.2f, "window_lit", 1.1f);
        s.Cabins["wash"].OnWall("wash.window.n", 2.7f, -1, 1.1f, Sill + 0.3f, Sill + 1.2f, "window_lit", 1.1f);
        s.Cabins["radio"].OnWall("radio.window.n", 0f, -1, 1.1f, Sill, Sill + 1.1f, "window_lit", 1.1f);
        s.Cabins["radio"].OnWall("radio.window.s", 0f, 1, 1.1f, Sill, Sill + 1.1f, "window_lit", 1.1f);

        // The gatehouse looks at its gate: a lit window in the end towards it, and one beside its door.
        s.Cabins["gatehouse"].OnWall("gatehouse.window.e", 0f, 1, 1.1f, Sill, Sill + 1.1f, "window_lit", 1.1f, alongX: false);
        s.Cabins["gatehouse"].OnWall("gatehouse.window.n", 1.9f, -1, 1.1f, Sill, Sill + 1.1f, "window_lit", 1.1f);
        s.Cabins["wash"].InWall("wash.window.s.inside", -1.5f, 1, 1.1f, Sill + 0.3f, Sill + 1.2f, "window_dark", 1.1f);
        s.Cabins["wash"].InWall("wash.window.n.inside", 2.7f, -1, 1.1f, Sill + 0.3f, Sill + 1.2f, "window_dark", 1.1f);
        s.Cabins["radio"].InWall("radio.window.n.inside", 0f, -1, 1.1f, Sill, Sill + 1.1f, "window_dark", 1.1f);
        s.Cabins["radio"].InWall("radio.window.s.inside", 0f, 1, 1.1f, Sill, Sill + 1.1f, "window_dark", 1.1f);
        s.Cabins["gatehouse"].InWall("gatehouse.window.e.inside", 0f, 1, 1.1f, Sill, Sill + 1.1f, "window_dark", 1.1f, alongX: false);
        s.Cabins["gatehouse"].InWall("gatehouse.window.n.inside", 1.9f, -1, 1.1f, Sill, Sill + 1.1f, "window_dark", 1.1f);

        BuildTowers(s);
        BuildRoadAndGate(s, OnGround);
        BuildInteriors(s);
        BuildLivedIn(s, OnGround);

        // The generator: a stack through the roof, a warning by the door, drums of fuel round the back.
        Looked("generator.stack", new Vector3(123.2f, WallTop, 45.2f), new Vector3(123.7f, 5.8f, 45.7f), "hull_rust", 1f);
        Looked("generator.sign", new Vector3(118f - Wall - 0.04f, 1.3f, 44.6f), new Vector3(118f - Wall - 0.005f, 1.9f, 45.2f), "sign_danger", 0.6f);
        OnGround("generator.drum.1", 119.2f, 47.6f, 119.8f, 48.2f, 0.9f, "drum", 0.9f);
        OnGround("generator.drum.2", 120f, 47.6f, 120.6f, 48.2f, 0.9f, "drum", 0.9f);
        OnGround("generator.drum.3", 119.6f, 48.4f, 120.2f, 49f, 0.9f, "drum", 0.9f);

        // The radio hut's mast.
        Vector3 mast = s.Cabins["radio"].Point(5.4f, 0.6f);
        b.Scenery("radio.mast", s.Yard.At(mast.X, mast.Z) is { Length: > 0 } ground ? ground : far, new Vector3(mast.X - 0.08f, 0f, mast.Z - 0.08f), new Vector3(mast.X + 0.08f, 15f, mast.Z + 0.08f), "hull_rust");
        b.Scenery("radio.mast.arm", far, new Vector3(mast.X - 1f, 13.6f, mast.Z - 0.04f), new Vector3(mast.X + 1f, 13.7f, mast.Z + 0.04f), "hull_rust");

        // The parade ground: the garrison's flag on its pole, and a line of whitewashed stones round the
        // square. The stones are only looked at, so nobody has to walk round them; each is filed under
        // the ground it lies on, so it is as bright as the snow beside it and brighter under a lamp.
        b.Scenery("parade.flag", s.Yard.At(75f, 56f), new Vector3(74.1f, 6.4f, 54.97f), new Vector3(75.8f, 8.1f, 55.03f), "flag_garrison", 1.7f);
        int stone = 0;
        for (float x = 62f; x <= 86f; x += 4f)
        {
            foreach (float z in (float[])[42f, 68f])
            {
                b.Scenery($"parade.stone.{++stone}", s.Yard.At(x, z) is { Length: > 0 } lies ? lies : far, new Vector3(x - 0.18f, 0f, z - 0.18f), new Vector3(x + 0.18f, 0.22f, z + 0.18f), "cloth_white", 0.5f);
            }
        }

        for (float z = 46f; z <= 64f; z += 4f)
        {
            foreach (float x in (float[])[62f, 86f])
            {
                b.Scenery($"parade.stone.{++stone}", s.Yard.At(x, z) is { Length: > 0 } lies ? lies : far, new Vector3(x - 0.18f, 0f, z - 0.18f), new Vector3(x + 0.18f, 0.22f, z + 0.18f), "cloth_white", 0.5f);
            }
        }

        // Cut wood stacked against each hut's back wall, where it will fit.
        for (int hut = 1; hut <= 3; hut++)
        {
            Cabin cabin = s.Cabins[$"hut.{hut}"];
            Vector3 at = cabin.Point(-2.5f, -(cabin.Depth / 2f + Wall + 0.9f));
            OnGround($"hut.{hut}.woodpile", at.X - 0.9f, at.Z - 0.35f, at.X + 0.9f, at.Z + 0.35f, 0.9f, "bark", 0.6f, cabin.Yaw, must: false);
        }
    }

    /// <summary>
    /// The two watchtowers: four legs you can see between, a platform, a cab with waist-high walls and
    /// corner posts, a roof that overhangs, and a ladder up one side. The spotlights hang off their
    /// corners in housings.
    /// </summary>
    private static void BuildTowers(Site s)
    {
        LevelBuilder b = s.Builder;
        foreach ((string id, float x0, float z0) in new[] { ("southwest", 33f, 86f), ("northeast", 124f, 19f) })
        {
            const float size = 2.4f, deck = 4.4f, rail = 5.4f, eaves = 6.7f;
            float x1 = x0 + size, z1 = z0 + size;
            string ground = s.Yard.At(x0 + size / 2f, z0 + size / 2f);
            foreach ((float lx, float lz) in new[] { (x0, z0), (x1 - 0.3f, z0), (x0, z1 - 0.3f), (x1 - 0.3f, z1 - 0.3f) })
            {
                string room = s.Yard.Holding(lx - 0.1f, lz - 0.1f, lx + 0.4f, lz + 0.4f);
                if (room.Length == 0)
                {
                    s.Trouble.Add($"A leg of the {id} tower at ({lx}, {lz}) does not stand on one piece of ground.");
                    continue;
                }

                b.Prop($"tower.{id}.leg.{lx:0.0}.{lz:0.0}", room, new Vector3(lx, 0f, lz), new Vector3(lx + 0.3f, deck, lz + 0.3f), "timber_wall", 1.5f);
            }

            // Everything above head height is filed under the ground it stands over: looked at, lit by the same lamps.
            b.Scenery($"tower.{id}.deck", ground, new Vector3(x0 - 0.5f, deck, z0 - 0.5f), new Vector3(x1 + 0.5f, deck + 0.18f, z1 + 0.5f), "timber_wall", 1.5f);
            b.Scenery($"tower.{id}.wall.n", ground, new Vector3(x0 - 0.5f, deck + 0.18f, z0 - 0.5f), new Vector3(x1 + 0.5f, rail, z0 - 0.4f), "timber_wall", 1.5f);
            b.Scenery($"tower.{id}.wall.s", ground, new Vector3(x0 - 0.5f, deck + 0.18f, z1 + 0.4f), new Vector3(x1 + 0.5f, rail, z1 + 0.5f), "timber_wall", 1.5f);
            b.Scenery($"tower.{id}.wall.w", ground, new Vector3(x0 - 0.5f, deck + 0.18f, z0 - 0.4f), new Vector3(x0 - 0.4f, rail, z1 + 0.4f), "timber_wall", 1.5f);
            b.Scenery($"tower.{id}.wall.e", ground, new Vector3(x1 + 0.4f, deck + 0.18f, z0 - 0.4f), new Vector3(x1 + 0.5f, rail, z1 + 0.4f), "timber_wall", 1.5f);
            foreach ((float px, float pz) in new[] { (x0 - 0.5f, z0 - 0.5f), (x1 + 0.38f, z0 - 0.5f), (x0 - 0.5f, z1 + 0.38f), (x1 + 0.38f, z1 + 0.38f) })
            {
                b.Scenery($"tower.{id}.post.{px:0.0}.{pz:0.0}", ground, new Vector3(px, rail, pz), new Vector3(px + 0.12f, eaves, pz + 0.12f), "timber_wall", 1.5f);
            }

            b.Scenery($"tower.{id}.roof", ground, new Vector3(x0 - 0.9f, eaves, z0 - 0.9f), new Vector3(x1 + 0.9f, eaves + 0.2f, z1 + 0.9f), "snow", 3f);
            b.Scenery($"tower.{id}.ladder", ground, new Vector3(x0 + 0.9f, 0f, z0 - 0.5f), new Vector3(x0 + 1.5f, deck + 0.18f, z0 - 0.44f), "ladder", 0.6f);

            // A lantern in the cab: somebody is up there, or was.
            b.Scenery($"tower.{id}.lantern", ground, new Vector3(x0 + 1.05f, rail + 0.5f, z0 + 1.05f), new Vector3(x0 + 1.35f, rail + 0.85f, z0 + 1.35f), "lamp_glow", 0.3f);
            b.Scenery($"tower.{id}.lantern.hook", ground, new Vector3(x0 + 1.18f, rail + 0.85f, z0 + 1.18f), new Vector3(x0 + 1.22f, eaves, z0 + 1.22f), "gun_black", 0.3f);
            if (ground.Length > 0)
            {
                b.BareLamp($"tower.{id}.lantern.light", ground, new Vector3(x0 + 1.2f, rail + 0.4f, z0 + 1.2f), new Vector3(0.8f, 0.55f, 0.3f), 3.2f);
            }

            // Braces between the legs, low enough to see and high enough to walk under.
            b.Scenery($"tower.{id}.brace.n", ground, new Vector3(x0, 2.9f, z0 + 0.1f), new Vector3(x1, 3.05f, z0 + 0.2f), "timber_wall", 1.5f);
            b.Scenery($"tower.{id}.brace.s", ground, new Vector3(x0, 2.9f, z1 - 0.2f), new Vector3(x1, 3.05f, z1 - 0.1f), "timber_wall", 1.5f);
        }

        // A housing over each spotlight. Over, not round: the beam starts at the lamp and must not start inside a box.
        foreach ((string id, Vector3 at) in new[] { (Spotlights[0], new Vector3(35.8f, 6.2f, 89.4f)), (Spotlights[1], new Vector3(123.6f, 6.2f, 22.4f)), (Spotlights[2], new Vector3(95f, 6.6f, 58f)) })
        {
            string room = s.Yard.At(at.X, at.Z) is { Length: > 0 } found ? found : s.Yard.At(10f, 110f);
            b.Scenery($"{id}.housing", room, at + new Vector3(-0.28f, 0.14f, -0.28f), at + new Vector3(0.28f, 0.5f, 0.28f), "gun_black", 0.5f);
            b.Scenery($"{id}.bracket", room, at + new Vector3(-0.05f, 0.5f, -0.05f), at + new Vector3(0.05f, 0.9f, 0.05f), "gun_black", 0.5f);
        }
    }

    /// <summary>
    /// The road from the gate to the headquarters, trodden and swept; the gate's posts, with its two wire
    /// leaves standing open outside them; a sentry box; and a brazier the two men at the gate keep going.
    /// </summary>
    private static void BuildRoadAndGate(Site s, Func<string, float, float, float, float, float, string, float, float, bool, bool> onGround)
    {
        LevelBuilder b = s.Builder;

        // Laid in lengths, each filed under the ground it lies on, so each is lit by its own lamps.
        void Path(string id, float x0, float z0, float x1, float z1)
        {
            float x = (x0 + x1) / 2f, z = (z0 + z1) / 2f, foot = s.Yard.HeightAt(x, z);
            if (s.Yard.At(x, z) is { Length: > 0 } room)
            {
                b.Scenery(id, room, new Vector3(x0, foot + 0.01f, z0), new Vector3(x1, foot + 0.04f, z1), "snow_path", 3f);
            }
        }

        for (float x = 93f; x < 148f; x += 5f)
        {
            Path($"road.{x:0}", x, 75f, MathF.Min(x + 5f, 148f), 79f);
        }

        for (float z = 64f; z < 75f; z += 3.7f)
        {
            Path($"road.hq.{z:0}", 91f, z, 93.4f, MathF.Min(z + 3.7f, 75f));
        }

        Path("road.hq.door", 91f, 62f, 95.6f, 64f);

        b.Scenery("gate.post.north", s.Yard.At(129.5f, 73.6f), new Vector3(129.3f, 0f, 73.45f), new Vector3(129.7f, 3.3f, 73.85f), "timber_wall", 1.2f);
        b.Scenery("gate.post.south", s.Yard.At(129.5f, 80.4f), new Vector3(129.3f, 0f, 80.15f), new Vector3(129.7f, 3.3f, 80.55f), "timber_wall", 1.2f);
        string outside = s.Yard.At(132f, 77f);
        b.Scenery("gate.leaf.north", outside, new Vector3(130.25f, 0.1f, 73.44f), new Vector3(133.1f, 2.7f, 73.5f), "fence_wire", 2.6f);
        b.Scenery("gate.leaf.south", outside, new Vector3(130.25f, 0.1f, 80.5f), new Vector3(133.1f, 2.7f, 80.56f), "fence_wire", 2.6f);

        // The barrier: a striped pole, up.
        b.Scenery("gate.barrier.post", s.Yard.At(129f, 80.3f), new Vector3(129.1f, 0f, 79.86f), new Vector3(129.25f, 1.1f, 80f), "hull_rust", 0.5f);
        b.Scenery("gate.barrier.pole", s.Yard.At(129f, 80.3f), new Vector3(129.12f, 1.1f, 79.88f), new Vector3(129.24f, 4.6f, 79.98f), "hazard_stripes", 0.5f);

        // A beam across the gateway from post to post, high enough for a lorry's tilt.
        b.Scenery("gate.lintel", s.Yard.At(129.5f, 77f), new Vector3(129.36f, 3.3f, 73.45f), new Vector3(129.64f, 3.6f, 80.55f), "timber_wall", 1.2f);
        b.Scenery("gate.board", s.Yard.At(129.5f, 77f), new Vector3(129.3f, 2.8f, 76.7f), new Vector3(129.34f, 3.4f, 77.3f), "sign_danger", 0.6f);

        // The sentry box: a back and two sides, open towards the road, under its own roof.
        bool box = onGround("gate.box.back", 129.2f, 71.6f, 129.3f, 72.8f, 2.3f, "timber_wall", 1.2f, 0f, true);
        box &= onGround("gate.box.north", 128.3f, 71.6f, 129.2f, 71.68f, 2.3f, "timber_wall", 1.2f, 0f, true);
        box &= onGround("gate.box.south", 128.3f, 72.72f, 129.2f, 72.8f, 2.3f, "timber_wall", 1.2f, 0f, true);
        if (box)
        {
            b.Scenery("gate.box.roof", s.Yard.At(128.8f, 72.2f), new Vector3(128.1f, 2.3f, 71.4f), new Vector3(129.5f, 2.42f, 73f), "snow", 2f);
        }

        // The brazier: its light comes up out of the coals, and the coals are orange.
        if (onGround("gate.brazier", 127.2f, 71.7f, 127.7f, 72.2f, 0.75f, "hull_rust", 0.5f, 0f, true))
        {
            string room = s.Yard.At(127.45f, 71.95f);
            b.Scenery("gate.brazier.coals", room, new Vector3(127.25f, 0.75f, 71.75f), new Vector3(127.65f, 0.82f, 72.15f), "cloth_orange", 0.4f);
            b.BareLamp("gate.brazier.glow", room, new Vector3(127.45f, 0.95f, 71.95f), new Vector3(1.3f, 0.6f, 0.25f), 4f);
        }
    }

    /// <summary>
    /// Indoors: benches and a counter in the mess; pipes and stalls in the wash house; stoves and
    /// footlockers in the huts; the radio hut's and the gatehouse's furniture; and the headquarters room
    /// by room. Everything keeps clear of the doorways and of where its people stand and walk.
    /// </summary>
    private static void BuildInteriors(Site s)
    {
        LevelBuilder b = s.Builder;
        void Put(string id, string room, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1.2f) =>
            b.Prop(id, room, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture, metres);
        void Flat(string id, string room, float x0, float z0, float x1, float z1, float bottom, float top, string texture, float metres = 1.2f) =>
            b.Scenery(id, room, new Vector3(x0, bottom, z0), new Vector3(x1, top, z1), texture, metres);

        // The mess: a bench either side of each table (not where the two men stand), a serving counter, an urn.
        Put("mess.bench.1.n", "mess", 80.5f, 22.3f, 85.5f, 22.65f, 0f, 0.45f, "joinery", 1.6f);
        Put("mess.bench.2.n", "mess", 80.5f, 28.9f, 85.5f, 29.25f, 0f, 0.45f, "joinery", 1.6f);
        Put("mess.bench.2.s", "mess", 80.5f, 31.1f, 85.5f, 31.45f, 0f, 0.45f, "joinery", 1.6f);
        Put("mess.bench.3.n", "mess", 88.6f, 22.3f, 93.6f, 22.65f, 0f, 0.45f, "joinery", 1.6f);
        Put("mess.bench.3.s", "mess", 88.6f, 24.5f, 93.6f, 24.85f, 0f, 0.45f, "joinery", 1.6f);
        Put("mess.counter", "mess", 88.6f, 30.4f, 92.4f, 31f, 0f, 1f, "crate_metal", 1.2f);
        Put("mess.urn", "mess", 89f, 30.5f, 89.4f, 30.9f, 1f, 1.5f, "gun_steel", 0.4f);
        Flat("mess.board", "mess", 78.02f, 23f, 78.05f, 24.6f, 1.2f, 2f, "picture", 1.6f);

        // The wash house: pipes over the trough, three stalls at the far end.
        Cabin wash = s.Cabins["wash"];
        wash.Shelf("wash.pipes", -3.7f, 3.32f, 1f, 3.46f, 1.15f, 1.4f, "pipes", 1f);
        foreach (float x in (float[])[1.5f, 2.3f, 3.1f])
        {
            wash.Prop($"wash.stall.{x:0.0}", x, 2.35f, x + 0.06f, 3.46f, 0f, 1.9f, "joinery", 1f);
        }

        // The huts: a stove at the west end with its flue, and a footlocker by each bunk it will fit beside.
        for (int hut = 1; hut <= 3; hut++)
        {
            Cabin cabin = s.Cabins[$"hut.{hut}"];
            cabin.Prop($"hut.{hut}.stove", -5.75f, -0.3f, -5.15f, 0.3f, 0f, 1f, "hull_rust", 0.8f);
            cabin.Shelf($"hut.{hut}.flue", -5.55f, -0.1f, -5.35f, 0.1f, 1f, Ceiling, "pipes", 0.6f);
            foreach (float along in (float[])[-3.4f, 0f])
            {
                cabin.Prop($"hut.{hut}.locker.n.{along:0}", along, -3.6f, along + 0.7f, -3f, 0f, 0.4f, "crate_metal", 0.7f);
            }

            // South side: the gap by the west bunk only. The other is where two of the huts have their door.
            cabin.Prop($"hut.{hut}.locker.s", -3.4f, 3f, -2.7f, 3.6f, 0f, 0.4f, "crate_metal", 0.7f);
        }

        // The radio hut: the operator's chair, a cabinet of spares.
        Cabin radio = s.Cabins["radio"];
        radio.Prop("radio.chair", 0.6f, -2.7f, 1.05f, -2.25f, 0f, 0.45f, "joinery", 0.6f);
        radio.Prop("radio.cabinet", 3.2f, 1f, 3.8f, 3f, 0f, 1.8f, "crate_metal", 1.2f);

        // The gatehouse: a stove, a bench for the relief, a cabinet.
        Cabin gate = s.Cabins["gatehouse"];
        gate.Prop("gatehouse.stove", -2.8f, -2.8f, -2.2f, -2.2f, 0f, 1f, "hull_rust", 0.8f);
        gate.Prop("gatehouse.bench", 0.9f, -2.9f, 2.7f, -2.5f, 0f, 0.45f, "joinery", 1.2f);
        gate.Prop("gatehouse.cabinet", 2.25f, 1.4f, 2.8f, 2.8f, 0f, 1.8f, "crate_metal", 1.2f);

        // The headquarters, below. The hall: benches for those sent for, a board of orders, a runner on the floor.
        Put("hq.hall.bench.1", "hq.hall", 96.3f, 60.15f, 98.6f, 60.55f, 0f, 0.45f, "joinery");
        Put("hq.hall.bench.2", "hq.hall", 101.4f, 65.45f, 103.7f, 65.85f, 0f, 0.45f, "joinery");
        Flat("hq.hall.board", "hq.hall", 101.3f, 60.02f, 103.3f, 60.05f, 1.2f, 2.1f, "picture", 2f);
        Flat("hq.hall.runner", "hq.hall", 96.6f, 62.2f, 103.6f, 63.8f, 0.005f, 0.02f, "rug", 1.6f);

        // The corridor: cabinets against the walls, clear of the three doorways.
        Put("hq.corridor.cabinet.1", "hq.corridor", 104.4f, 56.6f, 104.85f, 58.2f, 0f, 1.2f, "crate_metal");
        Put("hq.corridor.cabinet.2", "hq.corridor", 107.5f, 59.8f, 107.9f, 61.4f, 0f, 1.2f, "crate_metal");
        b.Lamp("hq.stair.lamp", "hq.stair.foot", new Vector3(109.8f, Ceiling - 0.15f, 55.5f), CoolLamp, 5.5f);

        // The back room: the clerks' desks and their cabinets.
        Put("hq.back.desk.1", "hq.back", 110f, 66.3f, 112.4f, 67.2f, 0f, 0.8f, "joinery");
        Put("hq.back.chair.1", "hq.back", 111f, 67.5f, 111.45f, 67.95f, 0f, 0.45f, "joinery", 0.6f);
        Put("hq.back.desk.2", "hq.back", 115.4f, 70.8f, 117.6f, 71.6f, 0f, 0.8f, "joinery");
        Put("hq.back.chair.2", "hq.back", 116.2f, 70.1f, 116.65f, 70.55f, 0f, 0.45f, "joinery", 0.6f);
        Put("hq.back.cabinets", "hq.back", 119.3f, 69f, 119.8f, 71.6f, 0f, 1.8f, "crate_metal");

        // The duty room: his chair, and the board the keys hang on.
        Put("hq.duty.chair", "hq.duty", 96.6f, 55.6f, 97.05f, 56.05f, 0f, 0.45f, "joinery", 0.6f);
        // On the wall over the desk's end, clear of the west window (z 56.4 to 57.6), which it used to hang across.
        Flat("hq.duty.keys", "hq.duty", 96.02f, 55.05f, 96.05f, 56.25f, 1.2f, 1.9f, "mailboxes", 1.2f);

        // The strong room: boxes that are not worth opening.
        Put("hq.strong.box.1", "hq.strong", 102f, 67f, 103.2f, 68.2f, 0f, 1f, "crate_metal");
        Put("hq.strong.box.2", "hq.strong", 102.2f, 67.2f, 103f, 68f, 1f, 1.6f, "crate_metal");

        // Above. The corridor: one cabinet. The office: his chair, a carpet, a picture, a side table with a lamp.
        Put("hq.upper.cabinet", "hq.upper", 104.4f, 56.6f, 104.85f, 58.2f, UpperY, UpperY + 1.2f, "crate_metal");
        Put("hq.office.chair", "hq.office", 99.6f, 70f, 100.05f, 70.45f, UpperY, UpperY + 0.45f, "joinery", 0.6f);
        Put("hq.office.chair.guest", "hq.office", 99.6f, 67.4f, 100.05f, 67.85f, UpperY, UpperY + 0.45f, "joinery", 0.6f);
        Put("hq.office.table", "hq.office", 102.6f, 70.6f, 103.6f, 71.6f, UpperY, UpperY + 0.7f, "joinery");
        Put("hq.office.table.lamp", "hq.office", 102.95f, 70.95f, 103.25f, 71.25f, UpperY + 0.7f, UpperY + 1.05f, "lamp_glow", 0.3f);
        Flat("hq.office.carpet", "hq.office", 97.6f, 62.6f, 102.4f, 66.8f, UpperY + 0.005f, UpperY + 0.02f, "rug", 2.2f);
        Flat("hq.office.picture", "hq.office", 103.95f, 61.2f, 103.98f, 62.6f, UpperY + 1.3f, UpperY + 2.2f, "picture", 1.4f);

        // The room he sleeps in: a wardrobe, a chair with his tunic's worth of space on it, a mat by the cot.
        Put("hq.bedroom.wardrobe", "hq.bedroom", 103.2f, 54.4f, 103.8f, 56.2f, UpperY, UpperY + 1.9f, "joinery");
        Put("hq.bedroom.chair", "hq.bedroom", 100.2f, 54.5f, 100.65f, 54.95f, UpperY, UpperY + 0.45f, "joinery", 0.6f);
        Flat("hq.bedroom.mat", "hq.bedroom", 96.6f, 55.7f, 98.6f, 56.9f, UpperY + 0.005f, UpperY + 0.02f, "rug", 1.2f);
    }
}
