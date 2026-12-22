using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Art;

/// <summary>Surface patterns, drawn in code. Each returns a colour for texel (x, y) of a 64×64 tile.</summary>
public static class Textures
{
    /// <summary>Side length of every surface texture, in texels.</summary>
    public const int Size = 64;

    /// <summary>A wooden crate side: a dark frame, a diagonal brace and grainy planks.</summary>
    public static Color Crate(int x, int y)
    {
        const int frame = 6;
        bool onFrame = x < frame || y < frame || x >= Size - frame || y >= Size - frame;
        bool onBrace = Math.Abs(x - y) < 5;
        bool plankGap = y % 13 == 0;

        float grain = 0.85f + 0.15f * CodeTexture.Hash(x / 3, y, seed: 1);
        Color wood = new(168, 124, 70);
        if (onFrame || onBrace)
        {
            wood = new Color(120, 84, 44);
        }
        else if (plankGap)
        {
            wood = new Color(70, 48, 26);
        }

        return Scale(wood, grain);
    }

    /// <summary>Worn grey floor tiles, four to a texture, with dark grout.</summary>
    public static Color FloorTiles(int x, int y)
    {
        const int tile = Size / 2;
        bool grout = x % tile < 2 || y % tile < 2;
        if (grout)
        {
            return new Color(46, 48, 52);
        }

        float wear = 0.8f + 0.2f * CodeTexture.Hash(x / 2, y / 2, seed: 2);
        bool darkTile = (x / tile + y / tile) % 2 == 1;
        Color stone = darkTile ? new Color(112, 116, 120) : new Color(150, 152, 150);
        return Scale(stone, wear);
    }

    /// <summary>Painted concrete wall: two panels with a seam, a darker skirting band, and a little staining.</summary>
    public static Color ConcreteWall(int x, int y)
    {
        bool seam = x == 0 || x == Size / 2;
        bool skirting = y >= Size - 8;
        float stain = 0.86f + 0.14f * CodeTexture.Hash(x / 4, y / 4, seed: 3);
        float speck = CodeTexture.Hash(x, y, seed: 4) > 0.93f ? 0.88f : 1f;

        Color paint = skirting ? new Color(96, 104, 92) : new Color(178, 184, 170);
        if (seam)
        {
            paint = new Color(120, 126, 116);
        }

        return Scale(paint, stain * speck);
    }

    /// <summary>Square ceiling panels in a thin metal grid.</summary>
    public static Color CeilingPanels(int x, int y)
    {
        bool grid = x % Size < 3 || y % Size < 3;
        if (grid)
        {
            return new Color(90, 92, 96);
        }

        float pits = CodeTexture.Hash(x / 2, y / 2, seed: 5) > 0.8f ? 0.85f : 1f;
        return Scale(new Color(196, 194, 184), pits);
    }

    /// <summary>A lamp's glowing face: near-white with a faint warm edge.</summary>
    public static Color LampGlow(int x, int y)
    {
        int edge = Math.Min(Math.Min(x, y), Math.Min(Size - 1 - x, Size - 1 - y));
        return edge < 6 ? new Color(220, 210, 180) : new Color(255, 252, 236);
    }

    // The rest are plain stand-ins for R2. R3 replaces every painter here with PNG files (D-49).

    /// <summary>Painted steel plate with a seam and a row of rivets.</summary>
    public static Color HullPlate(int x, int y)
    {
        bool seam = x % 32 == 0 || y == 0;
        bool rivet = x % 8 == 4 && y % 32 == 3;
        float wear = 0.88f + 0.12f * CodeTexture.Hash(x / 3, y / 5, seed: 6);
        Color paint = seam ? new Color(78, 92, 96) : rivet ? new Color(150, 164, 166) : new Color(112, 130, 134);
        return Scale(paint, wear);
    }

    /// <summary>Dark tread plate.</summary>
    public static Color DeckPlate(int x, int y)
    {
        bool tread = (x + y) % 8 == 0 || (x - y + Size) % 8 == 0;
        float wear = 0.85f + 0.15f * CodeTexture.Hash(x / 2, y / 2, seed: 7);
        return Scale(tread ? new Color(120, 124, 124) : new Color(84, 88, 90), wear);
    }

    /// <summary>Rusted plate.</summary>
    public static Color HullRust(int x, int y)
    {
        float rust = CodeTexture.Hash(x / 5, y / 7, seed: 8);
        float grain = 0.85f + 0.15f * CodeTexture.Hash(x, y, seed: 9);
        Color paint = rust > 0.55f ? new Color(138, 78, 44) : new Color(150, 110, 64);
        return Scale(y % 16 == 0 ? new Color(90, 58, 38) : paint, grain);
    }

    /// <summary>Heavy dark steel for door frames.</summary>
    public static Color DoorFrame(int x, int y) =>
        Scale(new Color(64, 66, 72), 0.9f + 0.1f * CodeTexture.Hash(x / 2, y, seed: 10));

    /// <summary>A grey metal door with a panel and a warning stripe.</summary>
    public static Color DoorMetal(int x, int y)
    {
        bool border = x < 3 || y < 3 || x >= Size - 3 || y >= Size - 3;
        bool stripe = y is >= 28 and < 36 && (x + y) / 6 % 2 == 0;
        if (stripe)
        {
            return new Color(206, 170, 40);
        }

        return Scale(border ? new Color(70, 76, 84) : new Color(128, 138, 148), 0.9f + 0.1f * CodeTexture.Hash(x / 4, y / 2, seed: 11));
    }

    /// <summary>A rail: two bars and posts on a dark ground, until textures can have holes.</summary>
    public static Color Railing(int x, int y)
    {
        bool bar = y is < 4 or (>= 30 and < 34);
        bool post = x % 32 < 3;
        return bar || post ? new Color(196, 170, 60) : new Color(40, 46, 52);
    }

    /// <summary>Ladder rungs between two rails.</summary>
    public static Color Ladder(int x, int y)
    {
        bool rail = x is < 6 or >= Size - 6;
        bool rung = y % 16 < 4;
        return rail || rung ? new Color(150, 152, 150) : new Color(36, 38, 42);
    }

    /// <summary>Grey-green sea with broken wave crests.</summary>
    public static Color Sea(int x, int y)
    {
        float wave = CodeTexture.Hash(x / 6, (y + x / 3) / 3, seed: 12);
        return wave > 0.8f ? new Color(120, 140, 146) : Scale(new Color(52, 78, 92), 0.85f + 0.15f * wave);
    }

    /// <summary>A console desk: dark casing with rows of small lights.</summary>
    public static Color Console(int x, int y)
    {
        bool light = x % 8 is 2 or 3 && y % 8 is 2 or 3 && y < 28;
        if (light)
        {
            return CodeTexture.Hash(x / 8, y / 8, seed: 13) > 0.5f ? new Color(90, 220, 110) : new Color(220, 150, 60);
        }

        return Scale(new Color(58, 62, 70), 0.9f + 0.1f * CodeTexture.Hash(x / 2, y / 2, seed: 14));
    }

    /// <summary>Every painter by the name levels use.</summary>
    public static IReadOnlyDictionary<string, Func<int, int, Color>> All { get; } = new Dictionary<string, Func<int, int, Color>>
    {
        ["concrete_wall"] = ConcreteWall,
        ["floor_tiles"] = FloorTiles,
        ["ceiling_panels"] = CeilingPanels,
        ["crate_wood"] = Crate,
        ["lamp_glow"] = LampGlow,
        ["hull_plate"] = HullPlate,
        ["deck_plate"] = DeckPlate,
        ["hull_rust"] = HullRust,
        ["door_frame"] = DoorFrame,
        ["door_metal"] = DoorMetal,
        ["railing"] = Railing,
        ["ladder"] = Ladder,
        ["sea"] = Sea,
        ["console"] = Console,
    };

    /// <summary>Fills a set with every painter's texture.</summary>
    public static TextureSet CreateSet(Microsoft.Xna.Framework.Graphics.GraphicsDevice device)
    {
        TextureSet set = new(device);
        foreach ((string name, Func<int, int, Color> paint) in All)
        {
            set.Set(name, CodeTexture.Create(device, Size, Size, paint));
        }

        return set;
    }

    private static Color Scale(Color colour, float factor) =>
        new((int)(colour.R * factor), (int)(colour.G * factor), (int)(colour.B * factor));
}
