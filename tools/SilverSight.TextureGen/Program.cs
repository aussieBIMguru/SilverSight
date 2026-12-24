namespace SilverSight.TextureGen;

/// <summary>
/// Draws the starter texture set and writes it to <c>assets/textures/generated</c>, checks that each texture
/// tiles and keeps to a small palette, and saves a contact sheet. It never writes a picture into
/// <c>assets/textures/custom</c>: that folder is for hand repaints, which the game prefers (D-49).
/// </summary>
/// <remarks>
/// Usage: <c>dotnet run --project tools/SilverSight.TextureGen [-- --out folder] [--sheet file.png]</c>.
/// Exits with 1 if any texture fails a check.
/// </remarks>
public static class Program
{
    private const string CustomReadme =
        """
        Repaints go here.

        Save a PNG with the same file name as one in ..\generated and the game uses yours instead.
        The texture generator never writes to this folder, so nothing here is ever overwritten.
        Keep to 32 or 64 pixels a side and a small palette for the period look.
        Fully transparent pixels are holes (rails, ladders, gratings).
        """;

    /// <summary>Runs the tool.</summary>
    public static int Main(string[] args)
    {
        string? root = FindRepoRoot();
        string outFolder = Argument(args, "--out") ?? Path.Combine(root ?? ".", "assets", "textures", "generated");
        string sheetPath = Argument(args, "--sheet") ?? Path.Combine(root ?? ".", "artifacts", "textures_contact.png");

        List<Canvas> painted = [];
        int failures = 0;
        Console.WriteLine($"Writing {TextureCatalog.All.Count} textures to {Path.GetFullPath(outFolder)}");
        for (int i = 0; i < TextureCatalog.All.Count; i++)
        {
            TextureSpec spec = TextureCatalog.All[i];
            Canvas canvas = spec.Paint();
            painted.Add(canvas);

            List<string> faults = Check(spec, canvas, out string tileReport);
            failures += faults.Count;
            string verdict = faults.Count == 0 ? "ok" : "FAILED: " + string.Join("; ", faults);
            Console.WriteLine($"{i + 1,3}  {spec.Name,-16} {canvas.Width}x{canvas.Height}  {canvas.CountColours(),2} colours  {spec.Tiling,-6}  {tileReport}  {verdict}");
            Png.Save(Path.Combine(outFolder, spec.Name + ".png"), canvas);
        }

        RemoveStale(outFolder);
        EnsureCustomFolder(outFolder);

        Png.Save(sheetPath, ContactSheet.Render(painted, [.. TextureCatalog.All.Select(spec => spec.Tiling != Tiling.None)]));
        File.WriteAllLines(
            Path.ChangeExtension(sheetPath, ".txt"),
            TextureCatalog.All.Select((spec, i) => $"{i + 1,3}  {spec.Name}"));
        Console.WriteLine($"Contact sheet: {Path.GetFullPath(sheetPath)}");

        if (failures > 0)
        {
            Console.WriteLine($"{failures} check(s) failed.");
            return 1;
        }

        return 0;
    }

    /// <summary>Everything wrong with a painted texture, in plain words; empty if it is fine.</summary>
    public static List<string> Check(TextureSpec spec, Canvas canvas, out string tileReport)
    {
        List<string> faults = [];
        // 32 to 64 for surfaces; small marks (a bullet hole, a hit mark) may be 16.
        if (canvas.Width is < 16 or > 64 || canvas.Height is < 16 or > 64)
        {
            faults.Add($"size {canvas.Width}x{canvas.Height} is outside 16 to 64");
        }

        int colours = canvas.CountColours();
        if (colours > TextureCatalog.MaxColours)
        {
            faults.Add($"{colours} colours is more than {TextureCatalog.MaxColours}");
        }

        if (!TileCheck.Tiles(canvas, spec.Tiling, out tileReport))
        {
            faults.Add("shows a seam when tiled");
        }

        return faults;
    }

    /// <summary>Deletes PNGs in the generated folder that the catalogue no longer makes. That folder is the tool's own.</summary>
    private static void RemoveStale(string outFolder)
    {
        HashSet<string> wanted = new(TextureCatalog.All.Select(spec => spec.Name), StringComparer.OrdinalIgnoreCase);
        foreach (string file in Directory.EnumerateFiles(outFolder, "*.png"))
        {
            if (!wanted.Contains(Path.GetFileNameWithoutExtension(file)))
            {
                File.Delete(file);
                Console.WriteLine($"Removed {Path.GetFileName(file)}: no longer in the set");
            }
        }
    }

    /// <summary>Makes the sibling <c>custom</c> folder and its note if they are missing. Never touches a PNG there.</summary>
    private static void EnsureCustomFolder(string outFolder)
    {
        string custom = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(outFolder))!, "custom");
        Directory.CreateDirectory(custom);
        string readme = Path.Combine(custom, "README.txt");
        if (!File.Exists(readme))
        {
            File.WriteAllText(readme, CustomReadme);
        }
    }

    private static string? Argument(string[] args, string name)
    {
        int at = Array.IndexOf(args, name);
        return at >= 0 && at + 1 < args.Length ? args[at + 1] : null;
    }

    /// <summary>Walks up from the working folder to the one holding SilverSight.sln.</summary>
    private static string? FindRepoRoot()
    {
        DirectoryInfo? folder = new(Directory.GetCurrentDirectory());
        while (folder is not null && !File.Exists(Path.Combine(folder.FullName, "SilverSight.sln")))
        {
            folder = folder.Parent;
        }

        return folder?.FullName;
    }
}
