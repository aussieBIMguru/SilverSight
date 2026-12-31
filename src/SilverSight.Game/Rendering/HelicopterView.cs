using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the helicopters that bring men (<see cref="HelicopterDef"/>), straight from where the sim says each is and how it
/// leans. Gavin, 28 Dec 2026: "the helicopters are a bit boxy, should be more like harriers": a jet's body, with a pointed
/// nose, big intakes at its shoulders, swept wings that droop and a swept tail, under a rotor. One design for all of them,
/// and our own. In the open door is the man with the gun, and at the window ahead of it the pilot: what you see is what you hit.
/// </summary>
public sealed class HelicopterView : IDisposable
{
    /// <summary>How fast the rotor turns, in radians a second, and how fast once it has been hit.</summary>
    public const float RotorRate = 27f, DyingRotorRate = 9f;

    /// <summary>How far away one can still be drawn, in metres.</summary>
    private const float SeenMetres = 220f;

    private static readonly Vector3 TowardsSun = Vector3.Normalize(new Vector3(-0.8f, 0.55f, 0.25f));
    private static readonly Vector3 Paint = new(1.15f, 1.12f, 1.05f), Burnt = new(0.32f, 0.29f, 0.27f), Hot = new(2.4f, 1.2f, 0.4f);

    private readonly record struct Part(Texture2D Texture, Mesh Mesh);

    private readonly record struct Now(HelicopterStage Stage, Vector3 At, Quaternion Turn, bool Pilot, bool Gunner, Vector3 Crash, bool Tanks, bool Sinks, bool WithTheEye);

    private readonly Now[] _now;
    private readonly Part[] _gunner, _pilot, _rotor, _tanks;
    private readonly Part _glow;

    // One body for each paint there is in the level, and which of them each helicopter has.
    private readonly Dictionary<string, Part[]> _bodies = [];
    private readonly Part[][] _bodyOf;

    /// <summary>Builds the one model. A level with no helicopters draws nothing.</summary>
    public HelicopterView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _now = new Now[level.Def.Helicopters.Count];
        Part[] Made(VehicleModel model, string skin = Skin) => [.. model.Builders.Select(pair => new Part(textures.Get(pair.Key == Skin ? skin : pair.Key), pair.Value.Upload(device)))];
        _bodyOf = new Part[_now.Length][];
        for (int i = 0; i < _now.Length; i++)
        {
            string skin = level.Def.Helicopters[i].Skin;
            if (!_bodies.TryGetValue(skin, out Part[]? body))
            {
                _bodies.Add(skin, body = Made(Body(), skin));
            }

            _bodyOf[i] = body;
        }

        _gunner = Made(Gunner());
        _pilot = Made(Pilot());
        _rotor = Made(Rotor());
        _tanks = Made(Tanks());
        _glow = new Part(textures.Get("gun_steel"), new MeshBuilder().AddBox(new Vector3(-1.02f, -0.62f, 2.32f), new Vector3(-0.72f, -0.3f, 2.4f), Color.White)
            .AddBox(new Vector3(0.72f, -0.62f, 2.32f), new Vector3(1.02f, -0.3f, 2.4f), Color.White).Upload(device));
    }

    /// <summary>Whether a prop of the level is only the box that stands for a helicopter in the sim: this draws what it looks like.</summary>
    public static bool Hides(LevelDef level, string propId)
    {
        foreach (HelicopterDef helicopter in level.Helicopters)
        {
            if (propId == helicopter.Body)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>How far the eye is drawn from where the last step left it, for the one the player is in; see <see cref="GearView.WithTheEye"/>.</summary>
    public N.Vector3 WithTheEye { get; set; }

    /// <summary>Takes from the sim where each is. Called before every redraw.</summary>
    public void Read(GameSim sim)
    {
        for (int i = 0; i < _now.Length; i++)
        {
            HelicopterCrew? crew = sim.CrewOf(i);
            _now[i] = crew is null ? default : new Now(sim.HelicopterDoing(i), sim.HelicopterAt(i).ToXna(), Quaternion.CreateFromYawPitchRoll(crew.Yaw, crew.Pitch, crew.Roll),
                crew.PilotUp, crew.GunnerUp && sim.GunnersOf(i) > 0, sim.HelicopterCrash(i).ToXna(), sim.HasTanks(i), sim.HelicopterSinks(i), sim.CarriesThePlayer(i));
        }
    }

    /// <summary>Draws every one in the air, and what is left of those that are not. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, Level level, PortalView inView, Fog fog, N.Vector3 eye, double simSeconds)
    {
        int triangles = 0;
        for (int i = 0; inView.SeesSky && i < _now.Length; i++)
        {
            Now now = _now[i];
            bool down = now.Stage == HelicopterStage.Down;
            if (now.Stage is HelicopterStage.Waiting or HelicopterStage.Left || (down && now.Sinks) ||Vector3.Distance(now.At, eye.ToXna()) > SeenMetres)
            {
                continue;
            }

            Matrix placed = down
                ? Matrix.CreateFromYawPitchRoll(0.7f + i * 1.9f, -0.14f, 0.38f) * Matrix.CreateTranslation(now.Crash + Vector3.Up * 0.75f)
                : Matrix.CreateFromQuaternion(now.Turn) * Matrix.CreateTranslation(now.WithTheEye ? now.At + WithTheEye.ToXna() : now.At);
            world.SetFog(fog);
            world.SetFacingLight(TowardsSun, 0.85f);
            Vector3 tint = down ? Burnt : Paint;
            triangles += Draw(device, world, _bodyOf[i], placed, tint);
            if (!down && now.Pilot)
            {
                triangles += Draw(device, world, _pilot, placed, tint);
            }

            if (!down && now.Gunner)
            {
                triangles += Draw(device, world, _gunner, placed, tint);
            }

            if (!down && now.Tanks)
            {
                triangles += Draw(device, world, _tanks, placed, tint);
            }

            // The rotor: fast, or labouring, or bent and still.
            bool dying = now.Stage is HelicopterStage.Falling or HelicopterStage.Sinking;
            float spin = down ? 0.6f : (float)(simSeconds * (dying ? DyingRotorRate : RotorRate) % MathHelper.TwoPi);
            triangles += Draw(device, world, _rotor, Matrix.CreateRotationY(spin) * (down || dying ? Matrix.CreateRotationZ(0.12f) : Matrix.Identity) * Matrix.CreateTranslation(0f, 1.62f, 0.2f) * placed, tint * 0.8f);
            triangles += Draw(device, world, _rotor, Matrix.CreateScale(0.17f, 1f, 0.17f) * Matrix.CreateRotationY(spin * 1.7f) * Matrix.CreateRotationZ(MathHelper.PiOver2) * Matrix.CreateTranslation(0.24f, 0.95f, 7.5f) * placed, tint * 0.8f);
            if (!down)
            {
                world.SetFacingLight(Vector3.Up, 0f);
                triangles += Draw(device, world, _glow, placed, Hot);
            }
        }

        world.SetFacingLight(Vector3.Up, 0f);
        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return triangles;
    }

    private static int Draw(GraphicsDevice device, WorldEffect world, Part[] parts, Matrix placed, Vector3 tint)
    {
        int triangles = 0;
        foreach (Part part in parts)
        {
            triangles += Draw(device, world, part, placed, tint);
        }

        return triangles;
    }

    private static int Draw(GraphicsDevice device, WorldEffect world, Part part, Matrix placed, Vector3 tint)
    {
        world.SetWorld(placed);
        world.SetTexture(part.Texture);
        world.SetTint(tint);
        world.Draw(device, part.Mesh);
        return part.Mesh.TriangleCount;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Part part in (Part[])[.. _bodies.Values.SelectMany(body => body), .. _gunner, .. _pilot, .. _rotor, .. _tanks, _glow])
        {
            part.Mesh.Dispose();
        }
    }

    // ---- The model, about the middle of its body: nose to -Z, its door on its left (-X), metres.

    private const string Skin = "heli_skin", Glass = "glass_dark", Dark = "gun_black", Steel = "gun_steel";

    /// <summary>A slice across the body: how far along, half its width, its underside and its top.</summary>
    private readonly record struct Slice(float Z, float Wide, float Low, float High)
    {
        // Eight corners, from the left of the flat underside round by the left side.
        public Vector3 Corner(int index)
        {
            float tall = High - Low;
            (float x, float y) = index switch
            {
                0 => (-0.55f, 0f), 1 => (-1f, 0.14f), 2 => (-1f, 0.72f), 3 => (-0.5f, 1f), 4 => (0.5f, 1f), 5 => (1f, 0.72f), 6 => (1f, 0.14f), _ => (0.55f, 0f),
            };
            return new Vector3(x * Wide, Low + y * tall, Z);
        }
    }

    private static readonly Slice[] Hull =
    [
        new(-4.9f, 0.07f, -0.5f, -0.34f), new(-4.1f, 0.44f, -0.82f, 0.06f), new(-3.2f, 0.78f, -1f, 0.62f), new(-2f, 1f, -1.05f, 1.02f), new(-0.72f, 1.1f, -1.05f, 1.12f),
        new(0.92f, 1.1f, -1.02f, 1.12f), new(2.4f, 0.9f, -0.72f, 1.05f), new(4f, 0.46f, -0.08f, 0.9f), new(7.9f, 0.16f, 0.42f, 0.8f),
    ];

    /// <summary>The pieces of the hull that are glass, and that are open: which slice they begin at and which of its eight sides.</summary>
    private static bool Glazed(int slice, int side) => slice is 1 or 2 && side is 2 or 3 or 4 || slice == 2 && side == 5;

    private static bool OpenSide(int slice, int side) => side == 1 && slice is 2 or 4 && side == 1;

    private static VehicleModel Body()
    {
        VehicleModel model = new();
        for (int slice = 0; slice + 1 < Hull.Length; slice++)
        {
            Slice front = Hull[slice], back = Hull[slice + 1];
            Vector3 middle = new(0f, (front.Low + front.High + back.Low + back.High) / 4f, (front.Z + back.Z) / 2f);
            for (int side = 0; side < 8; side++)
            {
                if (OpenSide(slice, side))
                {
                    continue;
                }

                Vector3 a = front.Corner((side + 1) % 8), b = front.Corner(side), c = back.Corner(side), d = back.Corner((side + 1) % 8);
                model.In(Glazed(slice, side) ? Glass : Skin).AddQuadFacing(a, b, c, d, Color.White, (a + b + c + d) / 4f - middle, 1.6f);
            }
        }

        // What is behind the open window and the open door: dark, with a floor, so the two men stand out against it.
        model.In(Dark).AddQuadFacing(new(0.1f, 0.75f, -3.2f), new(0.1f, -0.9f, -3.2f), new(0.1f, -0.9f, -0.75f), new(0.1f, 0.75f, -0.75f), Color.White, -Vector3.UnitX, 1f)
            .AddQuadFacing(new(0.35f, 0.85f, -0.74f), new(0.35f, -0.9f, -0.74f), new(0.35f, -0.9f, 0.94f), new(0.35f, 0.85f, 0.94f), Color.White, -Vector3.UnitX, 1f)
            .AddQuadFacing(new(-1.08f, 0.6f, 0.9f), new(-1.08f, -0.8f, 0.9f), new(0.35f, -0.8f, 0.9f), new(0.35f, 0.6f, 0.9f), Color.White, -Vector3.UnitZ, 1f)
            .AddQuadFacing(new(-1.08f, 0.6f, -0.7f), new(-1.08f, -0.8f, -0.7f), new(0.35f, -0.8f, -0.7f), new(0.35f, 0.6f, -0.7f), Color.White, Vector3.UnitZ, 1f);

        // And a roof, which the player rides in under (RopeInDef): the hull has no inside, and without it the door had no top.
        model.In(Dark).AddQuadFacing(new(-1.1f, 0.6f, -0.7f), new(-1.1f, 0.6f, 0.9f), new(0.35f, 0.6f, 0.9f), new(0.35f, 0.6f, -0.7f), Color.White, -Vector3.UnitY, 1f);
        model.In(Steel).AddQuadFacing(new(-1.1f, -0.76f, -0.7f), new(-1.1f, -0.76f, 0.9f), new(0.35f, -0.76f, 0.9f), new(0.35f, -0.76f, -0.7f), Color.White, Vector3.UnitY, 1f);
        model.Box(Dark, -1f, -0.82f, -3.1f, 0.1f, -0.42f, -2.05f);

        foreach (float side in (float[])[-1f, 1f])
        {
            // The intakes at its shoulders: a scoop open to the front, tapering back into the hull above the door.
            Vector3 X(float x, float y, float z) => new(side * x, y, z);
            Vector3 topIn = X(0.72f, 1.12f, -1.75f), topOut = X(1.42f, 0.98f, -1.62f), lowOut = X(1.5f, 0.5f, -1.55f), lowIn = X(1f, 0.42f, -1.65f);
            Vector3 topInB = X(0.66f, 1.14f, 1.1f), topOutB = X(1.12f, 0.86f, 1.3f), lowOutB = X(1.13f, 0.6f, 1.3f), lowInB = X(1.06f, 0.55f, 1.1f);
            model.In(Skin).AddQuadFacing(topIn, topOut, topOutB, topInB, Color.White, Vector3.UnitY, 1.6f).AddQuadFacing(topOut, lowOut, lowOutB, topOutB, Color.White, X(1f, 0f, 0f), 1.6f)
                .AddQuadFacing(lowOut, lowIn, lowInB, lowOutB, Color.White, -Vector3.UnitY, 1.6f);
            model.In(Dark).AddQuadFacing(topIn, lowIn, lowOut, topOut, Color.White, -Vector3.UnitZ, 1f);

            // Wings that droop, with a pod under each; a tailplane that droops more; and the two pipes it stands on.
            model.Wing(Skin, X(0.95f, 0.82f, 1f), X(0.72f, 0.82f, 2.9f), X(3.7f, 0.34f, 2.5f), X(3.6f, 0.34f, 3.2f), Vector3.UnitY, 0.22f);
            model.Wing(Skin, X(0.24f, 0.72f, 6.2f), X(0.16f, 0.72f, 7.5f), X(1.6f, 0.36f, 7.3f), X(1.55f, 0.36f, 7.9f), Vector3.UnitY, 0.1f);
            model.Box(Dark, MathF.Min(side * 2.2f, side * 2.55f), 0.06f, 1.7f, MathF.Max(side * 2.2f, side * 2.55f), 0.4f, 3f);
            model.Box(Steel, MathF.Min(side * 0.68f, side * 1.06f), -0.66f, 1.85f, MathF.Max(side * 0.68f, side * 1.06f), -0.26f, 2.34f);
        }

        // The fin, swept back, and the fairing the rotor stands on.
        model.Wing(Skin, new(0f, 0.72f, 5.7f), new(0f, 0.72f, 7.8f), new(0f, 2.5f, 7.5f), new(0f, 2.4f, 8.3f), Vector3.UnitX, 0.14f);
        model.Wing(Skin, new(0f, 0.45f, 6.4f), new(0f, 0.45f, 7.6f), new(0f, -0.25f, 7.3f), new(0f, -0.25f, 7.8f), Vector3.UnitX, 0.1f);
        model.Box(Skin, -0.34f, 1.05f, -0.7f, 0.34f, 1.36f, 1.5f);
        model.Box(Steel, -0.1f, 1.36f, 0.1f, 0.1f, 1.62f, 0.3f);
        model.Box(Steel, -0.03f, -0.46f, -5.7f, 0.03f, -0.4f, -4.85f);

        // The post the door's gun stands on.
        model.Box(Steel, -1.24f, -0.8f, 0.06f, -1.16f, 0f, 0.14f);
        return model;
    }

    /// <summary>The man at the door: helmet, vest, arms out to a gun with its barrel well clear of the hull.</summary>
    private static VehicleModel Gunner()
    {
        VehicleModel model = new();
        float y = GameSim.GunnerPlace.Y, z = GameSim.GunnerPlace.Z;
        model.Box("cloth_khaki", -0.94f, -0.76f, z - 0.2f, -0.6f, y - 0.2f, z + 0.2f);
        model.Box("cloth_khaki", -1.06f, y - 0.24f, z - 0.27f, -0.66f, y + 0.34f, z + 0.27f);
        model.Box("skin", -1.06f, y + 0.36f, z - 0.12f, -0.82f, y + 0.6f, z + 0.12f);
        model.Box("gun_silver", -1.08f, y + 0.5f, z - 0.16f, -0.76f, y + 0.72f, z + 0.16f);
        model.Box("cloth_khaki", -1.36f, y + 0.06f, z - 0.27f, -0.98f, y + 0.18f, z - 0.13f);
        model.Box("cloth_khaki", -1.36f, y + 0.06f, z + 0.13f, -0.98f, y + 0.18f, z + 0.27f);
        model.Box(Dark, -1.5f, y - 0.08f, z - 0.1f, -1.1f, y + 0.1f, z + 0.1f);
        model.Box(Steel, GameSim.DoorMuzzle.X, y - 0.03f, z - 0.035f, -1.5f, y + 0.04f, z + 0.035f);
        return model;
    }

    /// <summary>The pilot, at the window ahead of the door.</summary>
    private static VehicleModel Pilot()
    {
        VehicleModel model = new();
        (float x, float y, float z) = (GameSim.PilotSeat.X, GameSim.PilotSeat.Y, GameSim.PilotSeat.Z);
        model.Box("cloth_khaki", x - 0.22f, y - 0.62f, z - 0.24f, x + 0.22f, y + 0.02f, z + 0.24f);
        model.Box("skin", x - 0.14f, y + 0.02f, z - 0.17f, x + 0.14f, y + 0.24f, z + 0.12f);
        model.Box("gun_silver", x - 0.18f, y + 0.14f, z - 0.15f, x + 0.18f, y + 0.4f, z + 0.2f);
        return model;
    }

    /// <summary>
    /// The two tanks under the wings of one that has come to fight (<see cref="GameSim.TankPlace"/>): eight-sided, pointed at the front and
    /// red with a yellow band, because they are there to be shot at. What is drawn is what is struck.
    /// </summary>
    private static VehicleModel Tanks()
    {
        const int sides = 8;
        VehicleModel model = new();
        N.Vector3 half = GameSim.TankHalf;
        foreach (float side in (float[])[-1f, 1f])
        {
            Vector3 middle = new(GameSim.TankPlace.X * side, GameSim.TankPlace.Y, GameSim.TankPlace.Z);
            Vector3 Rim(int k, float along, float wide)
            {
                float turn = (k + 0.5f) * MathHelper.TwoPi / sides;
                return middle + new Vector3(MathF.Cos(turn) * half.X * wide, MathF.Sin(turn) * half.Y * wide, along);
            }

            (float From, float Wide, float To, float Then, string Of)[] rings =
            [
                (-half.Z, 0.12f, -half.Z * 0.72f, 0.75f, TankPaint), (-half.Z * 0.72f, 0.75f, -half.Z * 0.45f, 1f, TankPaint), (-half.Z * 0.45f, 1f, -half.Z * 0.2f, 1f, TankBand),
                (-half.Z * 0.2f, 1f, half.Z * 0.6f, 1f, TankPaint), (half.Z * 0.6f, 1f, half.Z, 0.35f, TankPaint),
            ];
            foreach ((float from, float wide, float to, float then, string of) in rings)
            {
                for (int k = 0; k < sides; k++)
                {
                    Vector3 a = Rim(k + 1, from, wide), b = Rim(k, from, wide), c = Rim(k, to, then), d = Rim(k + 1, to, then);
                    model.In(of).AddQuadFacing(a, b, c, d, Color.White, (a + b + c + d) / 4f - middle with { Z = middle.Z + (from + to) / 2f }, 1f);
                }
            }

            // Shut at both ends, and hung from the wing.
            model.Box(TankPaint, middle.X - 0.09f, middle.Y - 0.09f, middle.Z + half.Z - 0.04f, middle.X + 0.09f, middle.Y + 0.09f, middle.Z + half.Z);
            model.Box(Steel, middle.X - 0.05f, middle.Y + half.Y - 0.06f, middle.Z - 0.1f, middle.X + 0.05f, 0.62f, middle.Z + 0.9f);
        }

        return model;
    }

    private const string TankPaint = "cloth_red", TankBand = "cloth_yellow";

    /// <summary>Four blades and a hub, flat, about its own middle.</summary>
    private static VehicleModel Rotor()
    {
        const float reach = 5.6f, half = 0.16f;
        VehicleModel model = new();
        model.Box(Steel, -0.24f, -0.06f, -0.24f, 0.24f, 0.08f, 0.24f);
        model.Sheet(Dark, new(-reach, 0.03f, -half), new(-reach, 0f, half), new(reach, 0f, half), new(reach, 0.03f, -half));
        model.Sheet(Dark, new(-half, 0.05f, reach), new(half, 0.02f, reach), new(half, 0.02f, -reach), new(-half, 0.05f, -reach));
        return model;
    }
}