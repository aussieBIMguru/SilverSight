using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SilverSight.Engine.Rendering;

/// <summary>
/// Builds textured, vertex-coloured triangles in code. Counter-clockwise, seen from the front, is the visible side.
/// Texture coordinates come from world positions, so a texture tiles at the same size on every face.
/// </summary>
/// <remarks>Based on PolyGunner's MeshBuilder, with texture coordinates instead of face normals.</remarks>
public sealed class MeshBuilder
{
    /// <summary>Triangles with a smaller cross-product length than this are skipped as degenerate.</summary>
    private const float DegenerateEpsilon = 1e-8f;

    private readonly List<VertexPositionColorTexture> _vertices = [];

    /// <summary>Triangles added so far.</summary>
    public int TriangleCount => _vertices.Count / 3;

    /// <summary>Degenerate (zero-area) triangles that were ignored.</summary>
    public int SkippedTriangles { get; private set; }

    /// <summary>The vertices so far, three per triangle.</summary>
    public IReadOnlyList<VertexPositionColorTexture> Vertices => _vertices;

    /// <summary>Adds a triangle with its own texture coordinates.</summary>
    public MeshBuilder AddTriangle(
        Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC, Color colour)
    {
        if (Vector3.Cross(b - a, c - a).LengthSquared() < DegenerateEpsilon)
        {
            SkippedTriangles++;
            return this;
        }

        _vertices.Add(new VertexPositionColorTexture(a, colour, uvA));
        _vertices.Add(new VertexPositionColorTexture(b, colour, uvB));
        _vertices.Add(new VertexPositionColorTexture(c, colour, uvC));
        return this;
    }

    /// <summary>Adds a triangle with its own texture coordinates and a colour for each corner.</summary>
    public MeshBuilder AddTriangle(
        Vector3 a, Vector3 b, Vector3 c, Vector2 uvA, Vector2 uvB, Vector2 uvC, Color colourA, Color colourB, Color colourC)
    {
        if (Vector3.Cross(b - a, c - a).LengthSquared() < DegenerateEpsilon)
        {
            SkippedTriangles++;
            return this;
        }

        _vertices.Add(new VertexPositionColorTexture(a, colourA, uvA));
        _vertices.Add(new VertexPositionColorTexture(b, colourB, uvB));
        _vertices.Add(new VertexPositionColorTexture(c, colourC, uvC));
        return this;
    }

    /// <summary>
    /// Adds a flat quad given as top-left a, bottom-left b, bottom-right c, top-right d as seen from the front,
    /// which is counter-clockwise. U runs from a to d (right), V from a to b (down), one repeat every
    /// <paramref name="metresPerRepeat"/>, so the texture stands upright.
    /// </summary>
    public MeshBuilder AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour, float metresPerRepeat = 1f) =>
        AddQuad(a, b, c, d, colour, new Vector2(metresPerRepeat));

    /// <summary>The same, with one repeat covering its own number of metres across (X) and down (Y): for a picture that has to fit its frame.</summary>
    public MeshBuilder AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour, Vector2 metresPerRepeat)
    {
        Vector3 uAxis = d - a;
        Vector3 vAxis = b - a;
        float uLength = uAxis.Length();
        float vLength = vAxis.Length();
        if (uLength < 1e-6f || vLength < 1e-6f)
        {
            SkippedTriangles += 2;
            return this;
        }

        Vector3 uDirection = uAxis / uLength;
        Vector3 vDirection = vAxis / vLength;

        // Texture coordinates come from the whole quad's corner, so split cells tile seamlessly.
        Vector2 Uv(Vector3 p) =>
            new(Vector3.Dot(p - a, uDirection) / metresPerRepeat.X, Vector3.Dot(p - a, vDirection) / metresPerRepeat.Y);

        int uCells = CellsAlong(uLength);
        int vCells = CellsAlong(vLength);
        for (int j = 0; j < vCells; j++)
        {
            for (int i = 0; i < uCells; i++)
            {
                // Corners of this cell; the quad is treated as a parallelogram from a along its two edges.
                Vector3 topLeft = a + uAxis * (i / (float)uCells) + vAxis * (j / (float)vCells);
                Vector3 bottomLeft = a + uAxis * (i / (float)uCells) + vAxis * ((j + 1) / (float)vCells);
                Vector3 bottomRight = a + uAxis * ((i + 1) / (float)uCells) + vAxis * ((j + 1) / (float)vCells);
                Vector3 topRight = a + uAxis * ((i + 1) / (float)uCells) + vAxis * (j / (float)vCells);

                AddTriangle(topLeft, bottomLeft, bottomRight, Uv(topLeft), Uv(bottomLeft), Uv(bottomRight), colour);
                AddTriangle(topLeft, bottomRight, topRight, Uv(topLeft), Uv(bottomRight), Uv(topRight), colour);
            }
        }

        return this;
    }

    /// <summary>
    /// Largest cell, in metres, that quads are split into so vertex lighting has shape. 0 means no splitting.
    /// Applies to quads and boxes added after it is set.
    /// </summary>
    public float MaxCellMetres { get; set; }

    /// <summary>
    /// Multiplies every vertex colour by a light value worked out from its position and its triangle's facing.
    /// This is how light is baked into a mesh.
    /// </summary>
    /// <param name="lightAt">Light at a position with a given unit normal; white leaves a vertex unchanged.</param>
    public MeshBuilder ApplyLighting(Func<Vector3, Vector3, Color> lightAt)
    {
        for (int i = 0; i < _vertices.Count; i += 3)
        {
            Vector3 normal = Vector3.Normalize(Vector3.Cross(
                _vertices[i + 1].Position - _vertices[i].Position,
                _vertices[i + 2].Position - _vertices[i].Position));

            for (int k = i; k < i + 3; k++)
            {
                VertexPositionColorTexture vertex = _vertices[k];
                Color light = lightAt(vertex.Position, normal);
                vertex.Color = new Color(vertex.Color.ToVector4() * light.ToVector4());
                _vertices[k] = vertex;
            }
        }

        return this;
    }

    private int CellsAlong(float length) =>
        MaxCellMetres > 0f ? Math.Max(1, (int)MathF.Ceiling(length / MaxCellMetres - 1e-4f)) : 1;

    /// <summary>
    /// Adds a quad (same corner order as <c>AddQuad</c>) whose visible side faces along
    /// <paramref name="outward"/>. If the corners face the other way, the winding is reversed; V still runs
    /// down, and the texture is mirrored left to right.
    /// </summary>
    public MeshBuilder AddQuadFacing(
        Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour, Vector3 outward, float metresPerRepeat = 1f)
    {
        bool frontFacing = Vector3.Dot(Vector3.Cross(b - a, c - a), outward) >= 0f;
        return frontFacing
            ? AddQuad(a, b, c, d, colour, metresPerRepeat)
            : AddQuad(d, c, b, a, colour, metresPerRepeat);
    }

    /// <summary>Adds an axis-aligned box seen from outside, like a crate.</summary>
    public MeshBuilder AddBox(Vector3 min, Vector3 max, Color colour, float metresPerRepeat = 1f) =>
        AddBoxFaces(min, max, _ => colour, (_, _, _) => new Vector2(metresPerRepeat), inward: false);

    /// <summary>Adds an axis-aligned box seen from outside, whose sides may each repeat the texture at their own size.</summary>
    /// <param name="min">Lowest corner.</param>
    /// <param name="max">Highest corner.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="metresFor">The metres one repeat covers across and down a side, given the way it faces, its width and its height.</param>
    public MeshBuilder AddBox(Vector3 min, Vector3 max, Color colour, Func<Vector3, float, float, Vector2> metresFor) =>
        AddBoxFaces(min, max, _ => colour, metresFor, inward: false);

    /// <summary>Adds an axis-aligned box seen from outside, colouring each face by its outward direction.</summary>
    public MeshBuilder AddBox(Vector3 min, Vector3 max, Func<Vector3, Color> colourForFacing, float metresPerRepeat = 1f) =>
        AddBoxFaces(min, max, colourForFacing, (_, _, _) => new Vector2(metresPerRepeat), inward: false);

    /// <summary>Adds an axis-aligned box seen from inside, like a simple room.</summary>
    public MeshBuilder AddRoomBox(Vector3 min, Vector3 max, Color colour, float metresPerRepeat = 1f) =>
        AddBoxFaces(min, max, _ => colour, (_, _, _) => new Vector2(metresPerRepeat), inward: true);

    /// <summary>
    /// Adds one side of an axis-aligned box, seen from outside, with a chosen patch of the texture stretched
    /// over it: <paramref name="uvTopLeft"/> at the side's top-left corner as you look at it and
    /// <paramref name="uvBottomRight"/> at its bottom-right. For faces and uniforms, which must fit exactly.
    /// </summary>
    public MeshBuilder AddBoxFace(Vector3 min, Vector3 max, BoxSide side, Vector2 uvTopLeft, Vector2 uvBottomRight)
    {
        // Top-left, bottom-left, bottom-right, top-right, as seen from outside.
        (Vector3 a, Vector3 b, Vector3 c, Vector3 d) = side switch
        {
            BoxSide.Front => (new Vector3(max.X, max.Y, min.Z), new Vector3(max.X, min.Y, min.Z), new Vector3(min.X, min.Y, min.Z), new Vector3(min.X, max.Y, min.Z)),
            BoxSide.Back => (new Vector3(min.X, max.Y, max.Z), new Vector3(min.X, min.Y, max.Z), new Vector3(max.X, min.Y, max.Z), new Vector3(max.X, max.Y, max.Z)),
            BoxSide.Right => (new Vector3(max.X, max.Y, max.Z), new Vector3(max.X, min.Y, max.Z), new Vector3(max.X, min.Y, min.Z), new Vector3(max.X, max.Y, min.Z)),
            BoxSide.Left => (new Vector3(min.X, max.Y, min.Z), new Vector3(min.X, min.Y, min.Z), new Vector3(min.X, min.Y, max.Z), new Vector3(min.X, max.Y, max.Z)),
            BoxSide.Top => (new Vector3(min.X, max.Y, min.Z), new Vector3(min.X, max.Y, max.Z), new Vector3(max.X, max.Y, max.Z), new Vector3(max.X, max.Y, min.Z)),
            _ => (new Vector3(min.X, min.Y, max.Z), new Vector3(min.X, min.Y, min.Z), new Vector3(max.X, min.Y, min.Z), new Vector3(max.X, min.Y, max.Z)),
        };

        Vector2 uvA = uvTopLeft, uvB = new(uvTopLeft.X, uvBottomRight.Y), uvC = uvBottomRight, uvD = new(uvBottomRight.X, uvTopLeft.Y);
        AddTriangle(a, b, c, uvA, uvB, uvC, Color.White);
        AddTriangle(a, c, d, uvA, uvC, uvD, Color.White);
        return this;
    }

    /// <summary>
    /// Moves and turns every vertex added since <paramref name="firstVertex"/> (take <see cref="VertexCount"/>
    /// before adding them). Lets a model be put together from boxes set at angles.
    /// </summary>
    public MeshBuilder TransformFrom(int firstVertex, Matrix transform)
    {
        for (int i = Math.Max(0, firstVertex); i < _vertices.Count; i++)
        {
            VertexPositionColorTexture vertex = _vertices[i];
            vertex.Position = Vector3.Transform(vertex.Position, transform);
            _vertices[i] = vertex;
        }

        return this;
    }

    /// <summary>Vertices added so far.</summary>
    public int VertexCount => _vertices.Count;

    /// <summary>Copies the triangles to the GPU.</summary>
    public Mesh Upload(GraphicsDevice device) => new(device, [.. _vertices]);

    private MeshBuilder AddBoxFaces(
        Vector3 min, Vector3 max, Func<Vector3, Color> colourFor, Func<Vector3, float, float, Vector2> metresFor, bool inward)
    {
        float sign = inward ? -1f : 1f;

        void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            // From inside, the corners run the other way round.
            Vector2 metres = metresFor(outward, Vector3.Distance(a, d), Vector3.Distance(a, b));
            _ = inward ? AddQuad(d, c, b, a, colourFor(outward), metres) : AddQuad(a, b, c, d, colourFor(outward), metres);
        }

        // t = top, b = bottom; digits are x and z (0 = min, 1 = max). Each face is listed top-left, bottom-left,
        // bottom-right, top-right as seen from outside. The top's "up" is −Z; the bottom's is +Z.
        Vector3 t00 = new(min.X, max.Y, min.Z), t10 = new(max.X, max.Y, min.Z);
        Vector3 t01 = new(min.X, max.Y, max.Z), t11 = new(max.X, max.Y, max.Z);
        Vector3 b00 = new(min.X, min.Y, min.Z), b10 = new(max.X, min.Y, min.Z);
        Vector3 b01 = new(min.X, min.Y, max.Z), b11 = new(max.X, min.Y, max.Z);

        Face(t01, b01, b11, t11, Vector3.UnitZ * sign);
        Face(t10, b10, b00, t00, -Vector3.UnitZ * sign);
        Face(t11, b11, b10, t10, Vector3.UnitX * sign);
        Face(t00, b00, b01, t01, -Vector3.UnitX * sign);
        Face(t00, t01, t11, t10, Vector3.UnitY * sign);
        Face(b01, b00, b10, b11, -Vector3.UnitY * sign);
        return this;
    }
}

/// <summary>A side of an axis-aligned box. Front is −Z, the way a character faces.</summary>
public enum BoxSide
{
    /// <summary>The −Z side.</summary>
    Front,
    /// <summary>The +Z side.</summary>
    Back,
    /// <summary>The −X side.</summary>
    Left,
    /// <summary>The +X side.</summary>
    Right,
    /// <summary>The +Y side.</summary>
    Top,
    /// <summary>The −Y side.</summary>
    Bottom,
}

/// <summary>Triangles on the GPU, ready to draw with any effect whose vertex input is position, colour, texture.</summary>
public sealed class Mesh : IDisposable
{
    private readonly VertexBuffer _buffer;

    /// <summary>Uploads the vertices.</summary>
    public Mesh(GraphicsDevice device, VertexPositionColorTexture[] vertices)
    {
        TriangleCount = vertices.Length / 3;
        _buffer = new VertexBuffer(device, VertexPositionColorTexture.VertexDeclaration, Math.Max(vertices.Length, 3), BufferUsage.WriteOnly);
        if (vertices.Length > 0)
        {
            _buffer.SetData(vertices);
        }
    }

    /// <summary>Triangles in the mesh.</summary>
    public int TriangleCount { get; }

    /// <summary>Draws every triangle with the effect pass already applied.</summary>
    public void Draw(GraphicsDevice device)
    {
        if (TriangleCount == 0)
        {
            return;
        }

        device.SetVertexBuffer(_buffer);
        device.DrawPrimitives(PrimitiveType.TriangleList, 0, TriangleCount);
    }

    /// <inheritdoc />
    public void Dispose() => _buffer.Dispose();
}
