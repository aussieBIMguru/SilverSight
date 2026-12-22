using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Art;

/// <summary>
/// Every surface texture, by name. A level names its textures; a name with no texture draws as an obvious
/// checker and is reported once, so a typo never stops the game.
/// </summary>
public sealed class TextureSet : IDisposable
{
    private readonly Dictionary<string, Texture2D> _textures = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _reported = new(StringComparer.OrdinalIgnoreCase);
    private readonly Texture2D _missing;

    /// <summary>Creates an empty set with its stand-in texture.</summary>
    public TextureSet(GraphicsDevice device)
    {
        _missing = CodeTexture.Create(device, 16, 16, static (x, y) =>
            (x / 4 + y / 4) % 2 == 0 ? new Color(230, 60, 200) : new Color(30, 30, 30));
        White = CodeTexture.Create(device, 1, 1, static (_, _) => Color.White);
    }

    /// <summary>A plain white texel, for things coloured only by their vertices.</summary>
    public Texture2D White { get; }

    /// <summary>Names of the textures held.</summary>
    public IReadOnlyCollection<string> Names => _textures.Keys;

    /// <summary>Names asked for that had no texture.</summary>
    public IReadOnlyCollection<string> Missing => _reported;

    /// <summary>Adds or replaces a texture. The set owns it from here on.</summary>
    public void Set(string name, Texture2D texture)
    {
        if (_textures.Remove(name, out Texture2D? old))
        {
            old.Dispose();
        }

        _textures[name] = texture;
    }

    /// <summary>The texture with this name, or the checker stand-in.</summary>
    public Texture2D Get(string name)
    {
        if (_textures.TryGetValue(name, out Texture2D? texture))
        {
            return texture;
        }

        if (_reported.Add(name))
        {
            Console.WriteLine($"Texture '{name}' is missing; drawing a checker instead.");
        }

        return _missing;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Texture2D texture in _textures.Values)
        {
            texture.Dispose();
        }

        _missing.Dispose();
        White.Dispose();
    }
}
