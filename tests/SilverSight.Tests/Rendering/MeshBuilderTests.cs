using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;

namespace SilverSight.Tests.Rendering;

/// <summary>Code-built meshes: winding, texture direction and tiling.</summary>
public sealed class MeshBuilderTests
{
    [Fact]
    public void Box_HasTwelveTriangles_AllFacingOutward()
    {
        MeshBuilder builder = new MeshBuilder().AddBox(new Vector3(-1f), new Vector3(1f), Color.White);

        Assert.Equal(12, builder.TriangleCount);
        foreach ((Vector3 normal, Vector3 centre) in Triangles(builder))
        {
            Assert.True(Vector3.Dot(normal, centre) > 0f, $"Triangle at {centre} faces inward.");
        }
    }

    [Fact]
    public void RoomBox_AllFacesPointInward()
    {
        MeshBuilder builder = new MeshBuilder().AddRoomBox(new Vector3(-2f), new Vector3(2f), Color.White);

        foreach ((Vector3 normal, Vector3 centre) in Triangles(builder))
        {
            Assert.True(Vector3.Dot(normal, centre) < 0f, $"Triangle at {centre} faces outward.");
        }
    }

    [Fact]
    public void Quad_IsCounterClockwiseFromTheFront()
    {
        // Top-left, bottom-left, bottom-right, top-right as seen from +Z.
        MeshBuilder builder = new MeshBuilder().AddQuad(
            new Vector3(0, 1, 0), new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0), Color.White);

        Assert.All(Triangles(builder), triangle => Assert.True(triangle.Normal.Z > 0f));
    }

    [Fact]
    public void WallTexture_RunsRightAndDown_SoItStandsUpright()
    {
        MeshBuilder builder = new MeshBuilder().AddQuad(
            new Vector3(0, 1, 0), new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0), Color.White);

        VertexPositionColorTexture topLeft = builder.Vertices.First(v => v.Position == new Vector3(0, 1, 0));
        VertexPositionColorTexture bottomRight = builder.Vertices.First(v => v.Position == new Vector3(1, 0, 0));

        Assert.Equal(Vector2.Zero, topLeft.TextureCoordinate);
        Assert.Equal(new Vector2(1f, 1f), bottomRight.TextureCoordinate);
    }

    [Fact]
    public void Texture_TilesByWorldSize()
    {
        MeshBuilder builder = new MeshBuilder().AddQuad(
            new Vector3(0, 2, 0), new Vector3(0, 0, 0), new Vector3(4, 0, 0), new Vector3(4, 2, 0), Color.White,
            metresPerRepeat: 2f);

        float maxU = builder.Vertices.Max(v => v.TextureCoordinate.X);
        float maxV = builder.Vertices.Max(v => v.TextureCoordinate.Y);

        Assert.Equal(2f, maxU, 5);
        Assert.Equal(1f, maxV, 5);
    }

    [Fact]
    public void FlippedQuad_StillHasTextureRunningDown()
    {
        // The same corners, but asked to face −Z, so the winding is reversed.
        MeshBuilder builder = new MeshBuilder().AddQuadFacing(
            new Vector3(0, 1, 0), new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0), Color.White,
            -Vector3.UnitZ);

        Assert.All(Triangles(builder), triangle => Assert.True(triangle.Normal.Z < 0f));
        VertexPositionColorTexture top = builder.Vertices.First(v => v.Position.Y == 1f);
        VertexPositionColorTexture bottom = builder.Vertices.First(v => v.Position.Y == 0f);
        Assert.True(bottom.TextureCoordinate.Y > top.TextureCoordinate.Y);
    }

    [Fact]
    public void DegenerateTriangle_IsSkippedAndCounted()
    {
        MeshBuilder builder = new MeshBuilder().AddTriangle(
            Vector3.Zero, Vector3.UnitX, Vector3.UnitX * 2f, Vector2.Zero, Vector2.Zero, Vector2.Zero, Color.White);

        Assert.Equal(0, builder.TriangleCount);
        Assert.Equal(1, builder.SkippedTriangles);
    }

    [Fact]
    public void BoxFaceColour_FollowsItsFacing()
    {
        MeshBuilder builder = new MeshBuilder().AddBox(
            new Vector3(-1f), new Vector3(1f), facing => facing.Y > 0f ? Color.White : Color.Black);

        Assert.All(Triangles(builder).Zip(TriangleColours(builder)), pair =>
            Assert.Equal(pair.First.Normal.Y > 0.5f ? Color.White : Color.Black, pair.Second));
    }

    [Fact]
    public void MaxCellMetres_SplitsAQuadIntoCells_WithSeamlessTexture()
    {
        MeshBuilder builder = new() { MaxCellMetres = 1f };
        builder.AddQuad(
            new Vector3(0, 2, 0), new Vector3(0, 0, 0), new Vector3(3, 0, 0), new Vector3(3, 2, 0), Color.White,
            metresPerRepeat: 1f);

        Assert.Equal(3 * 2 * 2, builder.TriangleCount);
        Assert.All(builder.Vertices, v =>
        {
            // U is metres from the left edge and V metres down from the top, as for one big quad.
            Assert.Equal(v.Position.X, v.TextureCoordinate.X, 4);
            Assert.Equal(2f - v.Position.Y, v.TextureCoordinate.Y, 4);
        });
        Assert.All(Triangles(builder), triangle => Assert.True(triangle.Normal.Z > 0f));
    }

    [Fact]
    public void ApplyLighting_MultipliesColourByTheLightForEachVertex()
    {
        MeshBuilder builder = new MeshBuilder().AddQuad(
            new Vector3(0, 1, 0), new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(1, 1, 0),
            new Color(200, 100, 50));

        builder.ApplyLighting((position, normal) =>
        {
            Assert.Equal(1f, normal.Z, 4);
            return new Color(128, 128, 128);
        });

        Assert.All(builder.Vertices, v => Assert.Equal(new Color(100, 50, 25), v.Color));
    }

    private static IEnumerable<(Vector3 Normal, Vector3 Centre)> Triangles(MeshBuilder builder)
    {
        for (int i = 0; i < builder.Vertices.Count; i += 3)
        {
            Vector3 a = builder.Vertices[i].Position;
            Vector3 b = builder.Vertices[i + 1].Position;
            Vector3 c = builder.Vertices[i + 2].Position;
            yield return (Vector3.Normalize(Vector3.Cross(b - a, c - a)), (a + b + c) / 3f);
        }
    }

    private static IEnumerable<Color> TriangleColours(MeshBuilder builder)
    {
        for (int i = 0; i < builder.Vertices.Count; i += 3)
        {
            yield return builder.Vertices[i].Color;
        }
    }
}
