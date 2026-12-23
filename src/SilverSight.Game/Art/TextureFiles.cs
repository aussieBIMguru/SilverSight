using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Art;

/// <summary>
/// Finds and loads the surface textures: PNG files in <c>assets/textures/generated</c>, each replaced by a
/// file of the same name in <c>assets/textures/custom</c> if there is one (D-49). The generator only ever
/// writes to <c>generated</c>, so a repaint in <c>custom</c> is never lost.
/// </summary>
public static class TextureFiles
{
    /// <summary>Folder under the assets folder that the generator writes.</summary>
    public const string GeneratedFolder = "generated";

    /// <summary>Folder under the assets folder for hand repaints, which win.</summary>
    public const string CustomFolder = "custom";

    /// <summary>
    /// The <c>assets/textures</c> folder: the repository's while developing (so a repaint shows without a
    /// rebuild), otherwise the copy beside the exe. Null if neither exists.
    /// </summary>
    public static string? FindTexturesFolder()
    {
        DirectoryInfo? folder = new(AppContext.BaseDirectory);
        while (folder is not null)
        {
            if (File.Exists(Path.Combine(folder.FullName, "SilverSight.sln")))
            {
                string inRepo = Path.Combine(folder.FullName, "assets", "textures");
                if (Directory.Exists(inRepo))
                {
                    return inRepo;
                }
            }

            folder = folder.Parent;
        }

        string besideExe = Path.Combine(AppContext.BaseDirectory, "assets", "textures");
        return Directory.Exists(besideExe) ? besideExe : null;
    }

    /// <summary>
    /// Which file to load for each texture name: every PNG in the generated folder, with any PNG of the same
    /// name in the custom folder taking its place. A custom PNG with a new name is included too.
    /// </summary>
    /// <param name="texturesFolder">The folder holding <c>generated</c> and <c>custom</c>.</param>
    public static IReadOnlyDictionary<string, string> Resolve(string texturesFolder)
    {
        Dictionary<string, string> files = new(StringComparer.OrdinalIgnoreCase);
        foreach (string sub in new[] { GeneratedFolder, CustomFolder })
        {
            string folder = Path.Combine(texturesFolder, sub);
            if (!Directory.Exists(folder))
            {
                continue;
            }

            foreach (string file in Directory.EnumerateFiles(folder, "*.png"))
            {
                // Custom is read second, so it replaces a generated file of the same name.
                files[Path.GetFileNameWithoutExtension(file)] = file;
            }
        }

        return files;
    }

    /// <summary>The folder beside the textures that holds each level's site photograph, by level name.</summary>
    public const string PhotosFolder = "photos";

    /// <summary>
    /// Loads the site photographs the dossier shows: one picture of each level, taken from the game and
    /// kept in <c>assets/photos</c> as <c>&lt;level&gt;.png</c>. A level with no file has no photograph yet.
    /// </summary>
    public static IReadOnlyDictionary<string, Texture2D> LoadPhotos(GraphicsDevice device)
    {
        Dictionary<string, Texture2D> photos = new(StringComparer.OrdinalIgnoreCase);
        string? folder = FindTexturesFolder() is string textures ? Path.Combine(Path.GetDirectoryName(textures) ?? string.Empty, PhotosFolder) : null;
        if (folder is null || !Directory.Exists(folder))
        {
            return photos;
        }

        foreach (string file in Directory.EnumerateFiles(folder, "*.png"))
        {
            try
            {
                using FileStream stream = File.OpenRead(file);
                photos[Path.GetFileNameWithoutExtension(file)] = Texture2D.FromStream(device, stream);
            }
            catch (Exception error) when (error is IOException or InvalidOperationException or UnauthorizedAccessException or ArgumentException)
            {
                Console.WriteLine($"Site photo '{file}' couldn't be loaded: {error.Message}");
            }
        }

        return photos;
    }

    /// <summary>
    /// Loads every texture. A file that can't be read is reported and skipped, and the level draws a checker
    /// in its place; nothing here stops the game.
    /// </summary>
    public static TextureSet LoadSet(GraphicsDevice device)
    {
        TextureSet set = new(device);
        string? folder = FindTexturesFolder();
        if (folder is null)
        {
            Console.WriteLine("No assets/textures folder was found; every surface will be a checker. Run .\\dev.ps1 textures.");
            return set;
        }

        int custom = 0;
        foreach ((string name, string file) in Resolve(folder))
        {
            try
            {
                using FileStream stream = File.OpenRead(file);
                using Texture2D loaded = Texture2D.FromStream(device, stream);
                Color[] pixels = new Color[loaded.Width * loaded.Height];
                loaded.GetData(pixels);
                set.Set(name, MipChain.CreateTexture(device, pixels, loaded.Width, loaded.Height));
                custom += file.Contains(Path.DirectorySeparatorChar + CustomFolder + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            }
            catch (Exception error) when (error is IOException or InvalidOperationException or UnauthorizedAccessException or ArgumentException)
            {
                Console.WriteLine($"Texture '{file}' couldn't be loaded: {error.Message}");
            }
        }

        Console.WriteLine($"Loaded {set.Names.Count} textures from {folder} ({custom} custom).");
        return set;
    }
}
