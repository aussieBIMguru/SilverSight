namespace SilverSight.Sim.World;

/// <summary>What a surface is made of, for the mark a bullet leaves and the sound it makes (BRIEF §12).</summary>
public enum SurfaceKind
{
    /// <summary>Concrete, tile, plaster.</summary>
    Concrete,
    /// <summary>Steel plate, pipes, machinery.</summary>
    Metal,
    /// <summary>Crates, wooden doors.</summary>
    Wood,
    /// <summary>Windows.</summary>
    Glass,
    /// <summary>A body.</summary>
    Flesh,
    /// <summary>Water, for a round that goes into it: a splash, and nothing left behind. Footsteps and thrown things don't ask for it.</summary>
    Water,
}

/// <summary>Works out what a surface is made of from its texture's name.</summary>
public static class Surfaces
{
    /// <summary>The texture of a tide (<see cref="TideDef"/>).</summary>
    public const string TideTexture = "cave_water";

    /// <summary>Whether a texture is a picture of water.</summary>
    public static bool IsWater(string texture) =>
        texture is "sea" or "sea_storm" or "wave_crest" or "puddle" or "waterfall" or TideTexture || texture.StartsWith("river_", StringComparison.Ordinal);

    /// <summary>The kind of surface a texture stands for. Anything unrecognised counts as metal: this is a rig.</summary>
    public static SurfaceKind FromTexture(string texture)
    {
        if (texture.Contains("wood", StringComparison.OrdinalIgnoreCase) || texture is "target_worker")
        {
            return SurfaceKind.Wood;
        }

        if (texture.Contains("glass", StringComparison.OrdinalIgnoreCase))
        {
            return SurfaceKind.Glass;
        }

        if (texture.Contains("concrete", StringComparison.OrdinalIgnoreCase) ||
            texture.Contains("tiles", StringComparison.OrdinalIgnoreCase) ||
            texture.Contains("ceiling", StringComparison.OrdinalIgnoreCase) ||
            texture is "command_floor" or "clean_floor")
        {
            return SurfaceKind.Concrete;
        }

        return SurfaceKind.Metal;
    }
}

public sealed partial class Level
{
    /// <summary>The name of the texture on whatever a ray hit.</summary>
    public string TextureAt(in RayHit hit)
    {
        Room room = _rooms[hit.Room];
        return hit.Kind switch
        {
            RayHitKind.Floor => room.Def.Look.Floor,
            RayHitKind.Ceiling => room.Def.Look.Ceiling,
            RayHitKind.Train => "train_side",
            RayHitKind.Prop => _props[hit.Index].Def.Texture,
            RayHitKind.Door => _portals[_doors[hit.Index]].Def.Door!.Texture,
            _ => hit.Index >= 0 && hit.Index < room.Edges.Length ? room.Edges[hit.Index].Texture : room.Def.Look.Wall,
        };
    }
}
