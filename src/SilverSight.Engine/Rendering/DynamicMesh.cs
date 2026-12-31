using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SilverSight.Engine.Rendering;

/// <summary>
/// A small mesh of quads that changes while the game runs: bullet marks, and other things kept in a
/// fixed-size pool. Storage is set aside once; adding a quad overwrites the oldest and allocates nothing.
/// </summary>
public sealed class DynamicMesh : IDisposable
{
    private const int VerticesPerQuad = 6;

    private readonly DynamicVertexBuffer _buffer;
    private readonly VertexPositionColorTexture[] _vertices;
    private int _next;
    private bool _changed;

    /// <summary>Creates a pool for a number of quads.</summary>
    public DynamicMesh(GraphicsDevice device, int quads)
    {
        Capacity = quads;
        _vertices = new VertexPositionColorTexture[quads * VerticesPerQuad];
        _buffer = new DynamicVertexBuffer(device, VertexPositionColorTexture.VertexDeclaration, _vertices.Length, BufferUsage.WriteOnly);
    }

    /// <summary>Most quads it holds.</summary>
    public int Capacity { get; }

    /// <summary>Quads in use.</summary>
    public int Count { get; private set; }

    /// <summary>
    /// Adds a quad given as top-left, bottom-left, bottom-right, top-right as seen from the front, with the
    /// whole texture on it. When the pool is full the oldest quad is replaced.
    /// </summary>
    /// <returns>Which quad it is, for <see cref="PlaceQuad"/>, until it is replaced.</returns>
    public int AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour)
    {
        int added = _next, at = _next * VerticesPerQuad;
        _vertices[at] = new VertexPositionColorTexture(a, colour, new Vector2(0f, 0f));
        _vertices[at + 1] = new VertexPositionColorTexture(b, colour, new Vector2(0f, 1f));
        _vertices[at + 2] = new VertexPositionColorTexture(c, colour, new Vector2(1f, 1f));
        _vertices[at + 3] = _vertices[at];
        _vertices[at + 4] = _vertices[at + 2];
        _vertices[at + 5] = new VertexPositionColorTexture(d, colour, new Vector2(1f, 0f));

        _next = (_next + 1) % Capacity;
        Count = Math.Min(Count + 1, Capacity);
        _changed = true;
        return added;
    }

    /// <summary>Puts a quad's corners somewhere else, in the order <see cref="AddQuad"/> takes them. All four in one place, and it is not seen.</summary>
    public void PlaceQuad(int quad, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        int at = quad * VerticesPerQuad;
        _vertices[at].Position = _vertices[at + 3].Position = a;
        _vertices[at + 1].Position = b;
        _vertices[at + 2].Position = _vertices[at + 4].Position = c;
        _vertices[at + 5].Position = d;
        _changed = true;
    }

    /// <summary>Moves every quad whose first corner is inside a box.</summary>
    public void Shift(BoundingBox within, Vector3 by)
    {
        for (int quad = 0; quad < Count; quad++)
        {
            int at = quad * VerticesPerQuad;
            if (within.Contains(_vertices[at].Position) == ContainmentType.Disjoint)
            {
                continue;
            }

            for (int i = at; i < at + VerticesPerQuad; i++)
            {
                _vertices[i].Position += by;
            }

            _changed = true;
        }
    }

    /// <summary>Empties the pool, for a mesh that is made afresh every frame: smoke, which always faces the eye.</summary>
    public void Clear()
    {
        Count = 0;
        _next = 0;
        _changed = true;
    }

    /// <summary>Draws the quads in use with the effect pass already applied. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device)
    {
        if (Count == 0)
        {
            return 0;
        }

        if (_changed)
        {
            _buffer.SetData(_vertices, 0, Count * VerticesPerQuad, SetDataOptions.Discard);
            _changed = false;
        }

        device.SetVertexBuffer(_buffer);
        device.DrawPrimitives(PrimitiveType.TriangleList, 0, Count * 2);
        return Count * 2;
    }

    /// <inheritdoc />
    public void Dispose() => _buffer.Dispose();
}
