using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Rendering;
using SilverSight.Sim.World;
using SilverSight.Tests.World;
using N = System.Numerics;

namespace SilverSight.Tests.Rendering;

/// <summary>Room meshes built from level data: facing, coverage, shared vertices and texture anchoring.</summary>
public sealed class RoomMeshBuilderTests
{
    private static IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> Triangles(MeshBuilder builder)
    {
        IReadOnlyList<VertexPositionColorTexture> v = builder.Vertices;
        for (int i = 0; i < v.Count; i += 3)
        {
            yield return (v[i].Position, v[i + 1].Position, v[i + 2].Position);
        }
    }

    private static float Area(MeshBuilder builder) =>
        Triangles(builder).Sum(t => Vector3.Cross(t.B - t.A, t.C - t.A).Length() / 2f);

    private static RoomMeshes Build(Level level, string room) =>
        RoomMeshBuilder.Build(level, null, level.Rooms[level.RoomIndex(room)]);

    [Fact]
    public void PlainRoom_IsCoveredExactly_AndEveryFaceLooksInward()
    {
        Level level = TestLevels.OneRoom();
        RoomMeshes meshes = Build(level, "room");

        Assert.Equal(100f, Area(meshes.Lit["floor"]), 2);
        Assert.Equal(100f, Area(meshes.Lit["ceiling"]), 2);
        Assert.Equal(4 * 10f * 3f, Area(meshes.Lit["wall"]), 2);

        Vector3 middle = new(5f, 1.5f, 5f);
        foreach (MeshBuilder builder in meshes.Lit.Values)
        {
            foreach ((Vector3 a, Vector3 b, Vector3 c) in Triangles(builder))
            {
                Vector3 normal = Vector3.Cross(b - a, c - a);
                Assert.True(Vector3.Dot(normal, middle - a) > 0f, $"A triangle at {a} faces out of the room.");
            }
        }
    }

    [Fact]
    public void Faces_AreSplitOnTheWorldGrid_NoBiggerThanTheCell()
    {
        Level level = TestLevels.OneRoom(change: r => r with { LightCell = 2f });
        RoomMeshes meshes = Build(level, "room");

        foreach ((Vector3 a, Vector3 b, Vector3 c) in Triangles(meshes.Lit["floor"]))
        {
            Vector3 size = Vector3.Max(a, Vector3.Max(b, c)) - Vector3.Min(a, Vector3.Min(b, c));
            Assert.True(size.X <= 2.001f && size.Z <= 2.001f);
            Assert.All(new[] { a, b, c }, p => Assert.Equal(0f, MathF.IEEERemainder(p.X, 2f), 3));
        }

        // 5 × 5 cells of two triangles.
        Assert.Equal(50, meshes.Lit["floor"].TriangleCount);
    }

    [Fact]
    public void WallAndFloor_ShareTheirVerticesAlongTheJoin()
    {
        // An outline off the grid, so cuts fall at awkward places.
        LevelBuilder b = new("skew");
        b.Room(new RoomDef
        {
            Id = "r",
            Outline = [new(0.3f, 0.2f), new(6.7f, 1.1f), new(5.9f, 5.6f), new(0.8f, 4.4f)],
            Look = TestLevels.Look,
        });
        Level level = TestLevels.Built(b);
        RoomMeshes meshes = Build(level, "r");

        HashSet<(int, int, int)> wallPoints = [.. meshes.Lit["wall"].Vertices.Select(v => Key(v.Position))];
        Room room = level.Rooms[0];
        int checkedPoints = 0;
        foreach (VertexPositionColorTexture vertex in meshes.Lit["floor"].Vertices)
        {
            N.Vector2 plan = new(vertex.Position.X, vertex.Position.Z);
            bool onEdge = room.Edges.Any(e => MathF.Abs(N.Vector2.Dot(plan - e.A, e.InwardNormal)) < 1e-4f);
            if (onEdge)
            {
                Assert.Contains(Key(vertex.Position), wallPoints);
                checkedPoints++;
            }
        }

        Assert.True(checkedPoints > 20);

        static (int, int, int) Key(Vector3 p) =>
            ((int)MathF.Round(p.X * 2000f), (int)MathF.Round(p.Y * 2000f), (int)MathF.Round(p.Z * 2000f));
    }

    [Fact]
    public void Doorway_LeavesAHole_WithTheLintelAbove()
    {
        Level level = TestLevels.TwoRooms();
        RoomMeshes meshes = Build(level, "west");

        // Four walls of 6 × 3, less a 1.2 × 2.1 opening.
        Assert.Equal(4 * 18f - 1.2f * 2.1f, Area(meshes.Lit["wall"]), 2);
    }

    [Fact]
    public void Ledge_DrawsTheRiserBelowTheSill_OnTheLowSideOnly()
    {
        LevelBuilder b = new("ledge");
        b.Box("low", 0f, 0f, 4f, 4f, 0f, 3f, TestLevels.Look);
        b.Box("high", 4f, 0f, 8f, 4f, 1f, 3f, TestLevels.Look);
        b.Link("low", "high");
        Level level = TestLevels.Built(b);

        // Low side: three full walls plus a 4 × 1 riser. High side: three walls 2 m tall and nothing on the join.
        Assert.Equal(3 * 12f + 4f, Area(Build(level, "low").Lit["wall"]), 2);
        Assert.Equal(3 * 8f, Area(Build(level, "high").Lit["wall"]), 2);
    }

    [Fact]
    public void OpenSkyRoom_HasNoCeiling_AndItsRailShowsFromBothSides()
    {
        Level level = TestLevels.OneRoom(change: r => r with { OpenSky = true, RailEdges = [LevelBuilder.East] });
        RoomMeshes meshes = Build(level, "room");

        Assert.False(meshes.Lit.ContainsKey("ceiling"));
        Assert.Equal(2 * 10f * RoomMeshBuilder.RailHeight, Area(meshes.Lit[RoomMeshBuilder.RailTexture]), 2);
        Assert.Equal(3 * 30f, Area(meshes.Lit["wall"]), 2);
    }

    [Fact]
    public void Textures_AreAnchoredToTheWorld_AndWallsToTheFloor()
    {
        Level level = TestLevels.OneRoom();
        RoomMeshes meshes = Build(level, "room");

        // Floor: one repeat every TextureMetres (2 m) of world position.
        Assert.All(meshes.Lit["floor"].Vertices, v =>
        {
            Assert.Equal(v.Position.X / 2f, v.TextureCoordinate.X, 4);
            Assert.Equal(v.Position.Z / 2f, v.TextureCoordinate.Y, 4);
        });

        // Walls: V is 0 at the floor and falls as the wall rises, so the texture's bottom row meets the floor.
        Assert.All(meshes.Lit["wall"].Vertices, v => Assert.Equal(-v.Position.Y / 2f, v.TextureCoordinate.Y, 4));
    }

    [Fact]
    public void SlopedRoom_FloorFollowsTheSlope()
    {
        Level level = TestLevels.OneRoom(change: r => r with { FloorGradient = new N.Vector2(0.25f, 0f), CeilingY = 6f });
        RoomMeshes meshes = Build(level, "room");

        Assert.All(meshes.Lit["floor"].Vertices, v => Assert.Equal(v.Position.X * 0.25f, v.Position.Y, 4));

        // The side walls are cut to the slope: 10 × 6 less the wedge under the floor.
        float sides = 2 * (60f - 0.5f * 10f * 2.5f), ends = 10f * 6f + 10f * 3.5f;
        Assert.Equal(sides + ends, Area(meshes.Lit["wall"]), 1);
    }

    [Fact]
    public void Lamp_GetsAGlowingFitting_ThatGoesDarkWhenBroken()
    {
        Level level = TestLevels.OneRoom(b => b.Lamp("lamp", "room", new N.Vector3(5f, 2.85f, 5f), new N.Vector3(1f, 0.5f, 0.25f), 6f));
        LevelState state = new(level);

        Color lit = RoomMeshBuilder.Build(level, state, level.Rooms[0]).Unlit[RoomMeshBuilder.LampTexture].Vertices[0].Color;
        state.LampLit[0] = false;
        Color dead = RoomMeshBuilder.Build(level, state, level.Rooms[0]).Unlit[RoomMeshBuilder.LampTexture].Vertices[0].Color;

        Assert.Equal(255, lit.R);
        Assert.InRange(lit.G, 126, 129);
        Assert.InRange(lit.B, 62, 65);
        Assert.True(dead.R < 60);
    }
}
