using SilverSight.TextureGen;

namespace SilverSight.Tests.Art;

/// <summary>The texture generator: every texture passes its checks, and the files on disk match the painters.</summary>
public sealed class TextureGenTests
{
    public static TheoryData<string> Names => [.. TextureCatalog.All.Select(spec => spec.Name)];

    private static TextureSpec Spec(string name) => TextureCatalog.All.Single(spec => spec.Name == name);

    [Fact]
    public void Catalogue_HasItsTextures_WithUniqueFileSafeNames()
    {
        // Raised from 280 when four levels were built at once (R30 to R33): sixteen missions' worth.
        // Raised from 340 for Act Two (R41), which brings about a dozen a mission.
        // Raised from 620 for SURFACE (R56), with the last mission still to come.
        // Raised from 680 for Act Three (R66), which brings as many a mission as Act Two did.
        Assert.InRange(TextureCatalog.All.Count, 28, 880);
        Assert.Equal(TextureCatalog.All.Count, TextureCatalog.All.Select(spec => spec.Name).Distinct().Count());
        Assert.All(TextureCatalog.All, spec => Assert.Matches("^[a-z0-9_]+$", spec.Name));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Texture_IsTheRightSize_KeepsToASmallPalette_AndTiles(string name)
    {
        TextureSpec spec = Spec(name);

        List<string> faults = Program.Check(spec, spec.Paint(), out string report);

        Assert.True(faults.Count == 0, $"{name}: {string.Join("; ", faults)} ({report})");
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void Texture_IsPaintedTheSameEveryTime(string name)
    {
        TextureSpec spec = Spec(name);

        Assert.True(spec.Paint().Pixels.SequenceEqual(spec.Paint().Pixels));
    }

    [Theory]
    [MemberData(nameof(Names))]
    public void GeneratedFile_MatchesItsPainter(string name)
    {
        // If this fails, a painter changed without the files being redrawn: run .\dev.ps1 textures.
        string file = Path.Combine(RepoPaths.Root, "assets", "textures", "generated", name + ".png");
        Assert.True(File.Exists(file), $"{file} is missing; run .\\dev.ps1 textures");

        Canvas? onDisk = Png.Decode(File.ReadAllBytes(file));

        Assert.NotNull(onDisk);
        Canvas painted = Spec(name).Paint();
        Assert.Equal(painted.Width, onDisk.Width);
        Assert.True(painted.Pixels.SequenceEqual(onDisk.Pixels), $"{name}.png is out of date; run .\\dev.ps1 textures");
    }

    [Fact]
    public void GeneratedFolder_HoldsNothingTheCatalogueDoesNotMake()
    {
        string folder = Path.Combine(RepoPaths.Root, "assets", "textures", "generated");
        HashSet<string> wanted = [.. TextureCatalog.All.Select(spec => spec.Name)];

        IEnumerable<string> strays = Directory.EnumerateFiles(folder, "*.png")
            .Select(Path.GetFileNameWithoutExtension)
            .Where(name => !wanted.Contains(name!))!;

        Assert.Empty(strays);
    }

    [Fact]
    public void Png_RoundTrips_IncludingHoles()
    {
        Canvas canvas = new Canvas(5, 3).Paint((x, y) => x == 2 ? Rgba.Clear : new Rgba((byte)(x * 50), (byte)(y * 80), 200));

        Canvas? back = Png.Decode(Png.Encode(canvas));

        Assert.NotNull(back);
        Assert.Equal((5, 3), (back.Width, back.Height));
        Assert.True(canvas.Pixels.SequenceEqual(back.Pixels));
    }

    [Fact]
    public void Png_Decode_ReturnsNullForRubbish()
    {
        Assert.Null(Png.Decode([1, 2, 3, 4]));
        Assert.Null(Png.Decode(Png.Encode(new Canvas(4, 4)).AsSpan(0, 30)));
    }

    [Fact]
    public void TileCheck_RejectsARamp_AndCloudThatDoesNotWrap()
    {
        Canvas ramp = new Canvas(64, 64).Paint((x, _) => new Rgba((byte)(x * 4), (byte)(x * 4), (byte)(x * 4)));
        Assert.False(TileCheck.Tiles(ramp, Tiling.Across, out _));
        Assert.True(TileCheck.Tiles(ramp, Tiling.Down, out _));

        // Smooth noise read past its period: lovely inside, but the two edges have nothing to do with each other.
        Canvas cloud = new Canvas(64, 64).Paint((x, y) =>
        {
            byte grey = (byte)(Noise.Smooth(x, y, 256, 32, 5) * 255f);
            return new Rgba(grey, grey, grey);
        });
        Assert.False(TileCheck.Tiles(cloud, Tiling.Both, out _));
    }

    [Fact]
    public void TileCheck_AcceptsACheckerAndAJointAtTheEdge()
    {
        Canvas checker = new Canvas(64, 64).Paint((x, y) => (x / 32 + y / 32) % 2 == 0 ? new Rgba(200, 200, 200) : new Rgba(60, 60, 60));
        Assert.True(TileCheck.Tiles(checker, Tiling.Both, out _));

        Canvas jointed = new Canvas(64, 64).Paint((x, _) => x < 2 ? new Rgba(20, 20, 20) : new Rgba(150, 150, 150));
        Assert.True(TileCheck.Tiles(jointed, Tiling.Across, out _));
    }

    [Fact]
    public void Quantise_SnapsToThePalette_AndKeepsHoles()
    {
        Rgba dark = new(10, 10, 10), light = new(240, 240, 240);
        Canvas canvas = new Canvas(3, 1).Paint((x, _) => x == 0 ? new Rgba(40, 30, 20) : x == 1 ? new Rgba(200, 210, 220) : new Rgba(9, 9, 9, 0));

        canvas.Quantise([dark, light]);

        Assert.Equal(dark, canvas[0, 0]);
        Assert.Equal(light, canvas[1, 0]);
        Assert.Equal(Rgba.Clear, canvas[2, 0]);
    }
}
