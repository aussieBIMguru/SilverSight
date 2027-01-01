using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>Draws the points a line can be fired to (<see cref="GrappleDef"/>, R63): a steel plate with a lit cross on it, the same in every level, and the line while it pulls.</summary>
public sealed class GrappleView : IDisposable
{
    /// <summary>The mark's colour, and how thick the line is, in metres. First guesses.</summary>
    public static readonly Vector3 Mark = new(0.7f, 3f, 3.3f);

    /// <inheritdoc cref="Mark"/>
    public const float LineMetres = 0.02f;

    private readonly Mesh _box;
    private readonly Texture2D _steel, _dark;
    private readonly GrappleDef[] _points;
    private readonly int[] _rooms;
    private (Vector3 From, Vector3 To)? _line;

    /// <summary>Builds it for a level. A level with none draws nothing.</summary>
    public GrappleView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _box = new MeshBuilder().AddBox(new Vector3(-0.5f), new Vector3(0.5f), Color.White, 1f).Upload(device);
        _steel = textures.Get("gun_steel");
        _dark = textures.Get("gun_black");
        _points = level.Def.Mission?.Grapples ?? [];
        _rooms = [.. _points.Select(point => level.FindRoom(point.Hook))];
    }

    /// <summary>Takes from the sim where the line runs, if there is one. Called before every redraw.</summary>
    public void Read(GameSim sim) =>
        _line = sim.GrappleHook is N.Vector3 hook ? ((sim.Player.Position + N.Vector3.UnitY * 1.1f).ToXna(), hook.ToXna()) : null;

    /// <summary>Draws the points in the rooms in view, and the line. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, PortalView inView, Func<int, Fog> fogOf)
    {
        int triangles = 0;
        for (int i = 0; i < _points.Length; i++)
        {
            if (_rooms[i] < 0 || !inView.IsVisible(_rooms[i]))
            {
                continue;
            }

            // It faces the side it is landed on, so it reads from wherever it can be used.
            N.Vector3 hook = _points[i].Hook, land = _points[i].Land;
            Matrix placed = Matrix.CreateRotationY(MathF.Atan2(land.X - hook.X, land.Z - hook.Z)) * Matrix.CreateTranslation(hook.ToXna());
            world.SetFacingLight(Vector3.Up, 0f);
            world.SetFog(fogOf(_rooms[i]));
            triangles += Draw(device, world, _dark, Matrix.CreateScale(0.44f, 0.44f, 0.06f) * placed, new Vector3(0.45f));
            triangles += Draw(device, world, _steel, Matrix.CreateScale(0.3f, 0.06f, 0.05f) * Matrix.CreateTranslation(0f, 0f, 0.03f) * placed, Mark);
            triangles += Draw(device, world, _steel, Matrix.CreateScale(0.06f, 0.3f, 0.05f) * Matrix.CreateTranslation(0f, 0f, 0.03f) * placed, Mark);
        }

        if (_line is (Vector3 from, Vector3 to))
        {
            Vector3 along = to - from;
            float length = along.Length();
            Matrix turned = Matrix.CreateRotationX(MathF.Asin(along.Y / length)) * Matrix.CreateRotationY(MathF.Atan2(-along.X, -along.Z));
            triangles += Draw(device, world, _dark, Matrix.CreateScale(LineMetres, LineMetres, length) * turned * Matrix.CreateTranslation((from + to) / 2f), new Vector3(0.35f));
        }

        return triangles;
    }

    private int Draw(GraphicsDevice device, WorldEffect world, Texture2D texture, Matrix placed, Vector3 tint)
    {
        world.SetWorld(placed);
        world.SetTexture(texture);
        world.SetTint(tint);
        world.Draw(device, _box);
        return _box.TriangleCount;
    }

    /// <inheritdoc />
    public void Dispose() => _box.Dispose();
}
