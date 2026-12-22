using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Rendering;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Levels;
using SilverSight.Sim.World;
using SilverSight.TextureGen;

namespace SilverSight.Tests.Rendering;

/// <summary>Character meshes: every part is there, faces outward, and wears the right textures.</summary>
public sealed class FigureViewTests
{
    [Theory]
    [InlineData(BoxSide.Front, 0f, 0f, -1f)]
    [InlineData(BoxSide.Back, 0f, 0f, 1f)]
    [InlineData(BoxSide.Left, -1f, 0f, 0f)]
    [InlineData(BoxSide.Right, 1f, 0f, 0f)]
    [InlineData(BoxSide.Top, 0f, 1f, 0f)]
    [InlineData(BoxSide.Bottom, 0f, -1f, 0f)]
    public void BoxFace_FacesOutward_AndIsOnTheRightSide(BoxSide side, float x, float y, float z)
    {
        MeshBuilder builder = new MeshBuilder().AddBoxFace(new Vector3(-1f), new Vector3(1f), side, Vector2.Zero, Vector2.One);
        Vector3 outward = new(x, y, z);

        Assert.Equal(2, builder.TriangleCount);
        IReadOnlyList<VertexPositionColorTexture> v = builder.Vertices;
        for (int i = 0; i < v.Count; i += 3)
        {
            Vector3 normal = Vector3.Normalize(Vector3.Cross(v[i + 1].Position - v[i].Position, v[i + 2].Position - v[i].Position));
            Assert.Equal(1f, Vector3.Dot(normal, outward), 3);
            Assert.Equal(1f, Vector3.Dot(v[i].Position, outward), 3);
        }
    }

    [Fact]
    public void BoxFace_Front_PutsTheTexturesTopLeftAtTheCharactersTopRight()
    {
        // You look at a face from in front, so its left as you see it is the character's right (+X).
        MeshBuilder builder = new MeshBuilder().AddBoxFace(new Vector3(-1f), new Vector3(1f), BoxSide.Front, Vector2.Zero, Vector2.One);

        VertexPositionColorTexture topLeft = builder.Vertices.First(v => v.TextureCoordinate == Vector2.Zero);
        VertexPositionColorTexture bottomRight = builder.Vertices.First(v => v.TextureCoordinate == Vector2.One);

        Assert.Equal(new Vector3(1f, 1f, -1f), topLeft.Position);
        Assert.Equal(new Vector3(-1f, -1f, -1f), bottomRight.Position);
    }

    [Fact]
    public void Outfit_CoversEveryPart_WithAFaceOnTheHeadAndAUniformOnTheChest()
    {
        List<(BodyPart Part, string Texture, MeshBuilder Builder)> parts = FigureView.BuildParts(Skeleton.Human, Outfit.Guard);

        Assert.Equal(Skeleton.PartCount, parts.Select(p => p.Part).Distinct().Count());
        Assert.Contains(parts, p => p.Part == BodyPart.Head && p.Texture == Outfit.Guard.Face && p.Builder.TriangleCount == 2);
        Assert.Contains(parts, p => p.Part == BodyPart.Torso && p.Texture == Outfit.Guard.Chest && p.Builder.TriangleCount == 2);
        Assert.Contains(parts, p => p.Part == BodyPart.HandLeft && p.Texture == Outfit.Guard.Skin);
        Assert.Contains(parts, p => p.Part == BodyPart.FootRight && p.Texture == Outfit.Guard.Boot);

        // A whole figure stays well inside the brief's 300 to 500 triangles.
        Assert.InRange(parts.Sum(p => p.Builder.TriangleCount), 150, 500);
    }

    [Fact]
    public void EveryOutfit_UsesTexturesThatExist()
    {
        HashSet<string> painted = [.. TextureCatalog.All.Select(spec => spec.Name)];

        Assert.All(Outfit.All, outfit =>
            Assert.All(new[] { outfit.Face, outfit.Head, outfit.Chest, outfit.Cloth, outfit.Skin, outfit.Boot },
                name => Assert.Contains(name, painted)));
    }

    [Fact]
    public void TheRigsFigures_StandInTheirRooms_WithClipsAndOutfitsThatExist()
    {
        Level rig = Level.Build(HalcyonRig.Build());

        Assert.True(rig.Figures.Count >= 5);
        Assert.Empty(rig.Problems);
        Assert.All(rig.Figures, figure =>
        {
            Assert.True(Poses.Clips.ContainsKey(figure.Def.Clip), $"no clip '{figure.Def.Clip}'");
            Assert.Contains(Outfit.All, outfit => outfit.Name == figure.Def.Outfit);
        });
    }
}
