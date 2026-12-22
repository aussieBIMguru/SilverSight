using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// One door's leaf: a thin slab built once, then placed each redraw from how far the sim says it is open.
/// It is lit by one colour sampled at its middle, since baked vertex light can't follow something that moves.
/// </summary>
public sealed class DoorView : IDisposable
{
    /// <summary>Thickness of a door leaf in metres.</summary>
    public const float Thickness = 0.08f;

    /// <summary>How much of its width or height a sliding or lifting door travels: a sliver stays in view.</summary>
    public const float Travel = 0.94f;

    /// <summary>How far a swing door opens, in degrees.</summary>
    public const float SwingDegrees = 100f;

    private readonly Mesh _mesh;
    private readonly Texture2D _texture;
    private readonly DoorKind _kind;
    private readonly Matrix _placement;
    private readonly float _width;
    private readonly float _height;
    private readonly Vector3 _middle;
    private readonly Vector3 _towardsRoomA;
    private Vector3 _lightA = Vector3.One;
    private Vector3 _lightB = Vector3.One;

    /// <summary>Builds the leaf for a door.</summary>
    public DoorView(GraphicsDevice device, Level level, int doorIndex, TextureSet textures)
    {
        Index = doorIndex;
        Portal portal = level.Portals[level.Doors[doorIndex]];
        DoorDef def = portal.Def.Door!;
        _kind = def.Kind;
        _texture = textures.Get(def.Texture);
        _width = N.Vector2.Distance(portal.A, portal.B);
        _height = portal.Head - portal.Sill;

        // Built in its own space: X along the opening from the hinge side, Y up from the sill.
        MeshBuilder builder = new();
        builder.AddBox(new Vector3(0f, 0f, -Thickness / 2f), new Vector3(_width, _height, Thickness / 2f), Color.White, MathF.Max(_width, _height));
        _mesh = builder.Upload(device);

        N.Vector2 middle = (portal.A + portal.B) / 2f;
        N.Vector2 intoA = level.Rooms[portal.RoomA].Edges[portal.EdgeA].InwardNormal;
        _middle = new Vector3(middle.X, portal.Sill, middle.Y);
        _towardsRoomA = new Vector3(intoA.X, 0f, intoA.Y);

        N.Vector2 along = N.Vector2.Normalize(portal.B - portal.A);
        float turn = MathF.Atan2(-along.Y, along.X);
        _placement = Matrix.CreateRotationY(turn) * Matrix.CreateTranslation(portal.A.X, portal.Sill, portal.A.Y);
    }

    /// <summary>Which door this is.</summary>
    public int Index { get; }

    /// <summary>Samples the light at the door's middle again: at load and when a lamp breaks.</summary>
    public void Relight(Level level, LevelState state)
    {
        Portal portal = level.Portals[level.Doors[Index]];
        N.Vector2 middle = (portal.A + portal.B) / 2f;
        N.Vector3 point = new(middle.X, (portal.Sill + portal.Head) / 2f, middle.Y);

        // A door has a room on each side, often lit quite differently. Keep both, and draw with the light of
        // whichever side the camera is on.
        _lightA = LightSampler.At(level, state, point, N.Vector3.Zero, portal.RoomA).ToXna();
        _lightB = LightSampler.At(level, state, point, N.Vector3.Zero, portal.RoomB).ToXna();
    }

    /// <summary>Draws the leaf where it is now and returns its triangle count.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="world">The world shader, with camera, look and fog set.</param>
    /// <param name="open">How far it is open, 0..1.</param>
    /// <param name="eye">Where the camera is, to pick which room's light falls on the side in view.</param>
    public int Draw(GraphicsDevice device, WorldEffect world, float open, Vector3 eye)
    {
        bool onSideA = Vector3.Dot(eye - _middle, _towardsRoomA) >= 0f;
        Matrix moved = _kind switch
        {
            DoorKind.Slide => Matrix.CreateTranslation(-open * _width * Travel, 0f, 0f),
            DoorKind.Lift => Matrix.CreateTranslation(0f, open * _height * Travel, 0f),
            _ => Matrix.CreateRotationY(MathHelper.ToRadians(open * SwingDegrees)),
        };

        world.SetWorld(moved * _placement);
        world.SetTint(onSideA ? _lightA : _lightB);
        world.SetTexture(_texture);
        world.Draw(device, _mesh);
        return _mesh.TriangleCount;
    }

    /// <inheritdoc />
    public void Dispose() => _mesh.Dispose();
}
