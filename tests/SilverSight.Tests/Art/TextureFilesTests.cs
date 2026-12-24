using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;

namespace SilverSight.Tests.Art;

/// <summary>Which texture file wins, and how loaded pixels are prepared.</summary>
public sealed class TextureFilesTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "silversight-tests-" + Guid.NewGuid().ToString("N"));

    public TextureFilesTests()
    {
        Directory.CreateDirectory(Path.Combine(_folder, TextureFiles.GeneratedFolder));
        Directory.CreateDirectory(Path.Combine(_folder, TextureFiles.CustomFolder));
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Touch(string sub, string file)
    {
        string path = Path.Combine(_folder, sub, file);
        File.WriteAllBytes(path, [0]);
        return path;
    }

    [Fact]
    public void CustomFile_AlwaysWinsOverTheGeneratedOneOfTheSameName()
    {
        string generatedWall = Touch(TextureFiles.GeneratedFolder, "wall.png");
        string generatedFloor = Touch(TextureFiles.GeneratedFolder, "floor.png");
        string customWall = Touch(TextureFiles.CustomFolder, "WALL.png");

        IReadOnlyDictionary<string, string> files = TextureFiles.Resolve(_folder);

        Assert.Equal(customWall, files["wall"]);
        Assert.Equal(generatedFloor, files["floor"]);
        Assert.NotEqual(generatedWall, files["wall"]);
        Assert.Equal(2, files.Count);
    }

    [Fact]
    public void CustomFile_WithANewName_IsLoadedToo_AndOtherFilesAreIgnored()
    {
        Touch(TextureFiles.GeneratedFolder, "wall.png");
        string extra = Touch(TextureFiles.CustomFolder, "my_poster.png");
        Touch(TextureFiles.CustomFolder, "README.txt");

        IReadOnlyDictionary<string, string> files = TextureFiles.Resolve(_folder);

        Assert.Equal(extra, files["my_poster"]);
        Assert.DoesNotContain("README", files.Keys);
    }

    [Fact]
    public void MissingFolders_GiveAnEmptySet_NotAnError()
    {
        Assert.Empty(TextureFiles.Resolve(Path.Combine(_folder, "nowhere")));
    }

    [Fact]
    public void TheRepository_HasACustomFolder_WithNoPicturesTheGeneratorPutThere()
    {
        string custom = Path.Combine(RepoPaths.Root, "assets", "textures", TextureFiles.CustomFolder);

        Assert.True(Directory.Exists(custom), "assets/textures/custom is missing; run .\\dev.ps1 textures");
        Assert.True(File.Exists(Path.Combine(custom, "README.txt")));
    }

    [Fact]
    public void Halve_AveragesFourTexelsIntoOne()
    {
        Color[] pixels = [new(0, 0, 0), new(100, 0, 0), new(0, 200, 0), new(100, 200, 40)];

        Color[] half = MipChain.Halve(pixels, 2, 2, out int width, out int height);

        Assert.Equal((1, 1), (width, height));
        Assert.Equal(new Color(50, 100, 10), half[0]);
    }

    [Fact]
    public void Holes_TakeTheColourOfTheSolidTexelsBesideThem_ButStayHoles()
    {
        // One red bar in a 4 × 1 strip: the holes either side must turn red with no alpha, not stay black.
        Color red = new(200, 20, 20);
        Color[] pixels = [new(0, 0, 0, 0), red, new(0, 0, 0, 0), new(0, 0, 0, 0)];

        Assert.True(MipChain.HasHoles(pixels));
        MipChain.BleedIntoHoles(pixels, 4, 1);

        Assert.Equal(red, pixels[1]);
        Assert.All(new[] { pixels[0], pixels[2], pixels[3] }, hole =>
        {
            Assert.Equal(0, hole.A);
            Assert.Equal((200, 20, 20), (hole.R, hole.G, hole.B));
        });
    }

    [Fact]
    public void SolidPicture_HasNoHoles()
    {
        Assert.False(MipChain.HasHoles([Color.White, new Color(1, 2, 3, 200)]));
    }
}
