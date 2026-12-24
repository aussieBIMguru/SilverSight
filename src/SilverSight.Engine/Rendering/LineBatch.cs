using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SilverSight.Engine.Rendering;

/// <summary>
/// Coloured 3D lines for debug overlays: room outlines, portals, sight cones. Lines are added each redraw and
/// drawn over the scene with no depth test, so they show through walls like a plan.
/// </summary>
public sealed class LineBatch : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly BasicEffect _effect;
    private VertexPositionColor[] _vertices = new VertexPositionColor[512];
    private int _count;

    /// <summary>Creates the batch.</summary>
    public LineBatch(GraphicsDevice device)
    {
        _device = device;
        _effect = new BasicEffect(device) { VertexColorEnabled = true, TextureEnabled = false, LightingEnabled = false };
    }

    /// <summary>Lines waiting to be drawn.</summary>
    public int LineCount => _count / 2;

    /// <summary>Adds a line.</summary>
    public void Add(Vector3 from, Vector3 to, Color colour)
    {
        if (_count + 2 > _vertices.Length)
        {
            Array.Resize(ref _vertices, _vertices.Length * 2);
        }

        _vertices[_count++] = new VertexPositionColor(from, colour);
        _vertices[_count++] = new VertexPositionColor(to, colour);
    }

    /// <summary>Draws the lines added since the last call, then forgets them.</summary>
    /// <param name="view">The camera's view.</param>
    /// <param name="projection">The camera's projection.</param>
    /// <param name="depthTested">
    /// True for lines that are things in the scene (a tracer): whatever is in front hides them. False for
    /// an overlay, which shows through walls like a plan.
    /// </param>
    public void Draw(Matrix view, Matrix projection, bool depthTested = false)
    {
        if (_count == 0)
        {
            return;
        }

        DepthStencilState before = _device.DepthStencilState;
        _device.DepthStencilState = depthTested ? DepthStencilState.DepthRead : DepthStencilState.None;
        _effect.View = view;
        _effect.Projection = projection;
        _effect.World = Matrix.Identity;
        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            _device.DrawUserPrimitives(PrimitiveType.LineList, _vertices, 0, _count / 2);
        }

        _device.DepthStencilState = before;
        _count = 0;
    }

    /// <inheritdoc />
    public void Dispose() => _effect.Dispose();
}
