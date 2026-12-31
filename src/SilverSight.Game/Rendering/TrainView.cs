using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the trains that run through a level on a clock (<see cref="TrainDef"/>, R46), straight from where the
/// sim says each one is. They come out of the dark at one end of a line and go into it at the other: the walls
/// there hide what is beyond them.
/// </summary>
public sealed class TrainView : IDisposable
{
    /// <summary>How near a passing train shakes the view, in metres, and how hard at its nearest. First guesses.</summary>
    public const float ShakeMetres = 9f, ShakeMost = 0.3f;

    private static readonly Vector3 Lit = new(1.25f, 1.15f, 0.9f), Headlamp = new(3f, 2.8f, 2.3f), TailLamp = new(2.4f, 0.25f, 0.15f);

    private static readonly Fog NoFog = new(Color.Black, 5000f, 10000f);

    /// <summary>The least light on its paint: its own windows throw that much about.</summary>
    private const float OwnLight = 0.2f;

    private readonly TrainDef[] _lines;
    private readonly TrainNow[] _now;
    private readonly int[][] _rooms;
    private readonly float[] _ends;
    private readonly Mesh[] _bodies, _windows, _fronts;
    private readonly Mesh _box;
    private readonly Texture2D _side, _glow, _front, _plain;

    /// <summary>Builds each line's cars. A level with no lines draws nothing.</summary>
    public TrainView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _lines = [.. level.Def.Trains];
        _now = new TrainNow[_lines.Length];
        _rooms = [.. _lines.Select(line => line.Rooms.Select(level.RoomIndex).Where(room => room >= 0).ToArray())];
        // The end each train comes in by.
        _ends = [.. _lines.Select((line, i) => _rooms[i].Length == 0 ? 0f : line.Way > 0 ? _rooms[i].Min(room => level.Rooms[room].BoundsMin.X) : _rooms[i].Max(room => level.Rooms[room].BoundsMax.X))];
        _box = new MeshBuilder().AddBox(new Vector3(-0.5f), new Vector3(0.5f), Color.White, 1f).Upload(device);
        _side = textures.Get("subway_car");
        _glow = textures.Get("subway_windows_glow");
        _front = textures.Get("subway_front");
        _plain = textures.Get("gun_steel");
        _bodies = [.. _lines.Select(line => Car(device, line, 0f, 1f))];
        _windows = [.. _lines.Select(line => Car(device, line, 0.42f, 0.78f))];
        _fronts = [.. _lines.Select(line => Front(device, line))];
    }

    // One car about its own middle, its wheels at 0: its picture once from sill to roof and as many times along as fits.
    // With a slice of its height asked for it is only that band of its two sides, standing a finger proud.
    private static Mesh Car(GraphicsDevice device, TrainDef line, float from, float to)
    {
        bool band = from > 0f;
        float half = line.CarMetres / 2f, wide = (line.Z1 - line.Z0) / 2f + (band ? 0.012f : 0f), along = MathF.Round(line.CarMetres / line.Height);
        Vector3 min = new(-half + (band ? 0.3f : 0f), line.Height * from, -wide), max = new(half - (band ? 0.3f : 0f), line.Height * to, wide);
        MeshBuilder mesh = new();
        mesh.AddBoxFace(min, max, BoxSide.Front, Vector2.Zero, new Vector2(along, 1f)).AddBoxFace(min, max, BoxSide.Back, Vector2.Zero, new Vector2(along, 1f));
        if (!band)
        {
            // Roof and ends in the plain dark of the picture's top edge.
            Vector2 a = new(0f, 0.01f), b = new(1f, 0.05f);
            mesh.AddBoxFace(min, max, BoxSide.Top, a, b).AddBoxFace(min, max, BoxSide.Left, a, b).AddBoxFace(min, max, BoxSide.Right, a, b);
        }

        return mesh.Upload(device);
    }

    private static Mesh Front(GraphicsDevice device, TrainDef line)
    {
        float wide = (line.Z1 - line.Z0) / 2f;
        Vector3 min = new(-0.06f, 0f, -wide), max = new(0.06f, line.Height, wide);
        return new MeshBuilder().AddBoxFace(min, max, BoxSide.Left, Vector2.Zero, Vector2.One).AddBoxFace(min, max, BoxSide.Right, Vector2.Zero, Vector2.One).Upload(device);
    }

    /// <summary>Takes from the sim where each train is. Called before every redraw.</summary>
    public void Read(GameSim sim)
    {
        for (int i = 0; i < _now.Length; i++)
        {
            _now[i] = i < sim.Trains.Count ? sim.Trains[i] : default;
        }
    }

    /// <summary>How hard the trains passing now shake the view at a place, 0 to 1.</summary>
    public static float ShakeAt(GameSim sim, N.Vector3 eye)
    {
        float most = 0f;
        for (int i = 0; i < sim.Trains.Count; i++)
        {
            if (sim.Trains[i].Present)
            {
                (N.Vector3 min, N.Vector3 max) = sim.Level.Def.Trains[i].BoxAt(sim.Trains[i].NoseX);
                most = MathF.Max(most, 1f - N.Vector3.Distance(eye, N.Vector3.Clamp(eye, min, max)) / ShakeMetres);
            }
        }

        return MathF.Max(0f, most) * ShakeMost;
    }

    /// <summary>Draws every train on a line some of which is in view. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, Func<int, Fog> fogOf, N.Vector3 eye)
    {
        int triangles = 0;
        for (int i = 0; i < _lines.Length; i++)
        {
            int seen = -1;
            for (int room = 0; _now[i].Present && seen < 0 && room < _rooms[i].Length; room++)
            {
                seen = inView.IsVisible(_rooms[i][room]) ? room : -1;
            }

            if (seen < 0)
            {
                continue;
            }

            TrainDef line = _lines[i];
            world.SetFacingLight(Vector3.Up, 0f);
            world.SetFog(fogOf(_rooms[i][seen]));
            float z = (line.Z0 + line.Z1) / 2f;
            for (int car = 0; car < line.Cars; car++)
            {
                float x = _now[i].NoseX - line.Way * (car * (line.CarMetres + line.GapMetres) + line.CarMetres / 2f);
                Vector3 light = LightOn(level, state, _rooms[i], new N.Vector3(x, line.FloorY + 2f, z));
                Matrix placed = Matrix.CreateTranslation(x, line.FloorY, z);
                triangles += Draw(device, world, _bodies[i], _side, placed, light) + Draw(device, world, _windows[i], _glow, placed, Lit);
            }

            // Its face and headlamps, and two red lamps behind.
            float nose = _now[i].NoseX, tail = nose - line.Way * line.Length;
            Matrix seenFrom = ThroughTheEnd(_ends[i], line, nose, eye);
            triangles += Draw(device, world, _fronts[i], _front, Matrix.CreateTranslation(nose, line.FloorY, z) * seenFrom, new Vector3(0.34f));
            triangles += Draw(device, world, _fronts[i], _front, Matrix.CreateTranslation(tail, line.FloorY, z), new Vector3(0.4f));

            // Its lamps burn through any murk, so that it is seen coming as soon as it is on the line.
            world.SetFog(NoFog);
            for (int side = -1; side <= 1; side += 2)
            {
                float lampZ = z + side * (line.Z1 - line.Z0) * 0.32f;
                triangles += Draw(device, world, _box, _plain, Matrix.CreateScale(0.1f, 0.34f, 0.34f) * Matrix.CreateTranslation(nose + line.Way * 0.06f, line.FloorY + 0.85f, lampZ) * seenFrom, Headlamp);
                triangles += Draw(device, world, _box, _plain, Matrix.CreateScale(0.1f, 0.18f, 0.18f) * Matrix.CreateTranslation(tail - line.Way * 0.06f, line.FloorY + 0.85f, lampZ), TailLamp);
            }
        }

        world.SetTint(Vector3.One);
        return triangles;
    }

    // A tunnel is drawn only as far as the level goes, but it is not the end of the tunnel: a train still beyond
    // it is seen coming. Its face is brought nearer along the lines of sight until it stands inside the end wall,
    // and made that much smaller, so that it looks just as it would from where it is.
    private static Matrix ThroughTheEnd(float end, TrainDef line, float nose, N.Vector3 eye)
    {
        float inside = end + line.Way * 0.3f;
        bool beyond = (nose - inside) * line.Way < 0f && (eye.X - inside) * line.Way > 0.5f;
        return beyond ? Matrix.CreateTranslation(-eye.ToXna()) * Matrix.CreateScale((inside - eye.X) / (nose - eye.X)) * Matrix.CreateTranslation(eye.ToXna()) : Matrix.Identity;
    }

    // The light where a car is, or a little of its own where it is still beyond the walls.
    private static Vector3 LightOn(Level level, LevelState state, int[] rooms, N.Vector3 at)
    {
        foreach (int room in rooms)
        {
            Room bed = level.Rooms[room];
            if (at.X >= bed.BoundsMin.X && at.X <= bed.BoundsMax.X)
            {
                return LightSampler.At(level, state, at, N.Vector3.Zero, room).ToXna() + new Vector3(OwnLight);
            }
        }

        return new Vector3(OwnLight);
    }

    private static int Draw(GraphicsDevice device, WorldEffect world, Mesh mesh, Texture2D texture, Matrix placed, Vector3 tint)
    {
        world.SetWorld(placed);
        world.SetTexture(texture);
        world.SetTint(tint);
        world.Draw(device, mesh);
        return mesh.TriangleCount;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _box.Dispose();
        foreach (Mesh mesh in _bodies.Concat(_windows).Concat(_fronts))
        {
            mesh.Dispose();
        }
    }
}
