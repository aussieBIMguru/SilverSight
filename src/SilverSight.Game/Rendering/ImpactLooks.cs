using SilverSight.Sim.World;

namespace SilverSight.Game.Rendering;

/// <summary>What flies off something when a round strikes it.</summary>
public enum ImpactLook
{
    /// <summary>Somebody: a faint dark wisp, and no more (Gavin: "very subtle").</summary>
    Body,
    /// <summary>Steel: a spray of sparks.</summary>
    Sparks,
    /// <summary>Stone, plaster, brick, and anything not named: a puff of pale dust and chips.</summary>
    Dust,
    /// <summary>Wood, books and board: splinters.</summary>
    Splinters,
    /// <summary>Windows and screens: bright bits that fall.</summary>
    Shards,
    /// <summary>Snow and ice: a white puff.</summary>
    Snow,
    /// <summary>Earth, gravel and sand: a low brown kick.</summary>
    Earth,
    /// <summary>Leaves and grass: green bits that flutter down.</summary>
    Leaves,
    /// <summary>Carpet, seats and coats: a little lint.</summary>
    Lint,
    /// <summary>Water: a thin column, and drops that fall back.</summary>
    Splash,
    /// <summary>Lava: embers thrown up.</summary>
    Embers,
}

/// <summary>
/// Which of those a texture gives (Gavin, 1 Jan 2027: "small/basic particles for bullet impact ... depending on material type hit").
/// <see cref="Surfaces"/> has fewer kinds, since a mark and a sound need fewer, and takes whatever it doesn't know for steel: snow and
/// grass would have sparked.
/// </summary>
public static class ImpactLooks
{
    // Looked through in this order, and the first with a word in the texture's name is the one: a window looking on the sea is glass,
    // and a sandbag is earth where sandstone is not.
    private static readonly (ImpactLook Look, string[] Words)[] Named =
    [
        (ImpactLook.Shards, ["glass", "window", "screen", "monitors", "crystal", "lamp_", "glow", "phone_box", "mainframe"]),
        (ImpactLook.Dust, ["sandstone", "limestone", "cobbles", "concrete", "plaster", "brick", "asphalt", "tarmac", "rubble", "rockfall", "wall_stone"]),
        (ImpactLook.Snow, ["snow", "ice_"]),
        (ImpactLook.Splinters, ["wood", "plywood", "target_worker", "plank", "board", "timber", "oak", "door_baize", "door_french", "door_ornate", "door_panel", "door_side", "bark", "book", "cabin_", "joinery", "palisade", "painting", "parquet", "wagon", "wheelhouse", "box_files", "beams", "shelf", "toolboard"]),
        (ImpactLook.Leaves, ["hedge", "foliage", "fern", "jungle_canopy", "jungle_leaves", "jungle_wall", "leaves", "ivy", "vine", "liana", "palm_", "treeline", "trees", "undergrowth", "thatch", "seedlings", "plant_", "lawn", "shop_flowers"]),
        (ImpactLook.Earth, ["ground", "gravel", "mud", "sand", "jungle_floor", "trench_", "coal", "rail_bed", "cave_floor"]),
        (ImpactLook.Lint, ["carpet", "rug", "cloth_", "coat_", "seat_", "blanket", "awning", "flag_", "hat_", "luggage", "tarp", "camo_net", "van_seat"]),
        (ImpactLook.Sparks,
        [
            "metal", "steel", "iron", "grating", "grate", "plate", "deck_", "pipes", "hull", "container", "crate_", "drum", "hatch", "engine", "missile", "heli_", "plane_skin", "server", "cabinet", "locker", "railing",
            "vent_", "live_rail", "train", "subway_car", "subway_front", "car_", "gun_", "door_metal", "door_blast", "door_barred", "gate_", "tank", "silo", "console", "hold_", "lift", "machine", "crane", "mast", "boiler",
            "lathe", "lever", "monorail", "shed", "van_", "bus_", "cell_bars", "cargo", "fence_wire", "launch_", "tape_drive", "reactor", "avionics", "shield", "brass", "ship_hull", "ship_deck", "ladder", "range_front", "hazard", "lair_car",
            "haze_grey", "navy_skin", "jet_skin", "flight_deck", "carrier_bulkhead", "carrier_overhead", "helmet_rack",
        ]),
    ];

    private static readonly Dictionary<string, ImpactLook> Known = [];

    /// <summary>What flies off a texture; or, for a strike that names none, off a kind of surface.</summary>
    public static ImpactLook Of(string? texture, SurfaceKind surface)
    {
        if (surface == SurfaceKind.Flesh)
        {
            return ImpactLook.Body;
        }

        if (texture is null)
        {
            return surface switch
            {
                SurfaceKind.Wood => ImpactLook.Splinters,
                SurfaceKind.Glass => ImpactLook.Shards,
                SurfaceKind.Concrete => ImpactLook.Dust,
                SurfaceKind.Water => ImpactLook.Splash,
                _ => ImpactLook.Sparks,
            };
        }

        if (!Known.TryGetValue(texture, out ImpactLook look))
        {
            look = texture == "lava" ? ImpactLook.Embers : Surfaces.IsWater(texture) ? ImpactLook.Splash
                : Named.FirstOrDefault(kind => kind.Words.Any(word => Has(texture, word)), (ImpactLook.Dust, [])).Look;
            Known[texture] = look;
        }

        return look;
    }

    /// <summary>Whether a texture's name has a word in it, from that word's beginning: a notice is not ice.</summary>
    private static bool Has(string texture, string word)
    {
        int at = texture.IndexOf(word, StringComparison.Ordinal);
        while (at > 0 && texture[at - 1] != '_')
        {
            at = texture.IndexOf(word, at + 1, StringComparison.Ordinal);
        }

        return at >= 0;
    }
}
