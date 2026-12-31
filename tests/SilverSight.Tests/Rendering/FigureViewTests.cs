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

        // Every part but the skirt, which a man in trousers hasn't got.
        Assert.Equal(Skeleton.PartCount - 1, parts.Select(p => p.Part).Distinct().Count());
        Assert.DoesNotContain(parts, p => p.Part == BodyPart.Skirt);

        // The face and the uniform each wrap the front and its two cut corners: three faces of two triangles.
        Assert.Contains(parts, p => p.Part == BodyPart.Head && p.Texture == Outfit.Guard.Face && p.Builder.TriangleCount == 6);
        Assert.Contains(parts, p => p.Part == BodyPart.Torso && p.Texture == Outfit.Guard.Chest && p.Builder.TriangleCount == 6);
        Assert.Contains(parts, p => p.Part == BodyPart.Head && p.Texture == Outfit.Guard.Skin);
        Assert.Contains(parts, p => p.Part == BodyPart.Hat && p.Texture == Outfit.Guard.Hat);
        Assert.Contains(parts, p => p.Part == BodyPart.HandLeft && p.Texture == Outfit.Guard.Skin);
        Assert.Contains(parts, p => p.Part == BodyPart.FootRight && p.Texture == Outfit.Guard.Boot);

        // A whole figure stays inside the brief's 300 to 500 triangles.
        Assert.InRange(parts.Sum(p => p.Builder.TriangleCount), 300, 500);
    }

    [Fact]
    public void BareHeadedOutfit_HasNoHatPart_SoACapCanBeTakenOff()
    {
        List<(BodyPart Part, string Texture, MeshBuilder Builder)> parts = FigureView.BuildParts(Skeleton.Human, Outfit.BareHeaded);

        Assert.DoesNotContain(parts, p => p.Part == BodyPart.Hat);
        Assert.Contains(parts, p => p.Part == BodyPart.Head && p.Texture == Outfit.BareHeaded.Head);
    }

    [Fact]
    public void EveryPartsShape_FacesOutward_AndStaysInsideItsBlock()
    {
        // A man's parts, and a woman's in a long dress, which has the one part he lacks.
        foreach (Bone bone in Skeleton.Human.Bones.Concat(Skeleton.For(BodyBuild.Woman, SkirtLength.Long).Bones))
        {
            if (bone.BoxMin == bone.BoxMax)
            {
                continue;
            }

            MeshBuilder shape = new();
            PartShapes.Add(bone, shape, shape);
            Vector3 min = bone.BoxMin.ToXna(), max = bone.BoxMax.ToXna(), centre = (min + max) / 2f;

            // Two triangles a side, and one per side on each end.
            Assert.Equal(bone.Rounded ? 32 : 16, shape.TriangleCount);
            IReadOnlyList<VertexPositionColorTexture> v = shape.Vertices;
            for (int i = 0; i < v.Count; i += 3)
            {
                Vector3 normal = Vector3.Cross(v[i + 1].Position - v[i].Position, v[i + 2].Position - v[i].Position);
                Vector3 middle = (v[i].Position + v[i + 1].Position + v[i + 2].Position) / 3f;
                Assert.True(Vector3.Dot(normal, middle - centre) > 0f, $"{bone.Part}: a triangle faces inward");
            }

            Assert.All(v, vertex =>
            {
                Vector3 p = vertex.Position;
                Assert.True(
                    p.X >= min.X - 1e-4f && p.X <= max.X + 1e-4f && p.Y >= min.Y - 1e-4f && p.Y <= max.Y + 1e-4f &&
                    p.Z >= min.Z - 1e-4f && p.Z <= max.Z + 1e-4f, $"{bone.Part}: {p} is outside its block");
            });
        }
    }

    [Fact]
    public void TaperedPart_IsNarrowerAtTheEndItTapersTo()
    {
        Bone thigh = Skeleton.Human[BodyPart.UpperLegLeft];
        MeshBuilder shape = new();
        PartShapes.Add(thigh, shape, shape);

        float widthAtHip = shape.Vertices.Where(v => v.Position.Y > -0.01f).Max(v => v.Position.X);
        float widthAtKnee = shape.Vertices.Where(v => v.Position.Y < thigh.BoxMin.Y + 0.01f).Max(v => v.Position.X);

        Assert.True(widthAtKnee < widthAtHip * 0.85f);
    }

    [Fact]
    public void EveryOutfit_UsesTexturesThatExist()
    {
        HashSet<string> painted = [.. TextureCatalog.All.Select(spec => spec.Name)];

        Assert.All(Outfit.All, outfit =>
            Assert.All(new[] { outfit.Face, outfit.Head, outfit.Hat ?? outfit.Cloth, outfit.Chest, outfit.Cloth, outfit.Skin, outfit.Boot },
                name => Assert.Contains(name, painted)));
    }

    [Fact]
    public void SomebodyBehindTheCamera_IsLeftOut_AndAnybodyWhoCouldBeSeenIsNot()
    {
        Matrix projection = Matrix.CreatePerspectiveFieldOfView(MathHelper.ToRadians(60f), 16f / 9f, 0.05f, 200f);
        System.Numerics.Vector3 eye = new(0f, 1.7f, 0f);
        int leftOut = 0;
        for (int turn = 0; turn < 360; turn += 15)
        {
            Vector3 ahead = new(MathF.Sin(MathHelper.ToRadians(turn)), 0f, -MathF.Cos(MathHelper.ToRadians(turn)));
            Matrix camera = Matrix.CreateLookAt(eye.ToXna(), eye.ToXna() + ahead, Vector3.Up) * projection;
            BoundingFrustum seen = new(camera);
            for (int x = -30; x <= 30; x += 3)
            {
                for (int z = -30; z <= 30; z += 3)
                {
                    System.Numerics.Vector3 feet = new(x, 0f, z);
                    bool drawn = FigureView.InSight(seen, feet);
                    leftOut += drawn ? 0 : 1;

                    // Anything of them, standing or lying any way round, that lands on the screen.
                    foreach (Vector3 part in new Vector3[] { new(0f, 0f, 0f), new(0f, 1.8f, 0f), new(1.8f, 0.2f, 0f), new(-1.8f, 0.2f, 0f), new(0f, 0.2f, 1.8f), new(0f, 0.2f, -1.8f), new(0.9f, 1.4f, 0f), new(0f, 1.4f, -0.9f) })
                    {
                        Vector4 at = Vector4.Transform(new Vector4(feet.ToXna() + part, 1f), camera);
                        bool onScreen = at.W > 0.05f && MathF.Abs(at.X) <= at.W && MathF.Abs(at.Y) <= at.W;
                        Assert.True(drawn || !onScreen, $"facing {turn}: somebody at {feet} would vanish");
                    }
                }
            }

            Assert.False(FigureView.InSight(seen, new System.Numerics.Vector3(-ahead.X * 6f, 0f, -ahead.Z * 6f)), $"facing {turn}: drawn from behind");
        }

        Assert.True(leftOut > 24 * 21 * 21 / 2, $"only {leftOut} left out");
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
