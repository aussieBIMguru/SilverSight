using Microsoft.Xna.Framework;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;

namespace SilverSight.Game.Rendering;

/// <summary>
/// How a box set at an angle wears its texture. Such a box is not baked into its room; it used to be drawn
/// as one unit box stretched to size, so its texture was fitted once to each whole face. On a picture or a
/// crate that is right. On a block of houses 44 metres long it made one storey's two windows 20 metres wide
/// (Gavin, 25 Dec 2026, of VIENNA: "some have massive stretched windows"). A big turned box now repeats
/// its texture at its own metres, as the same box standing square always did.
/// </summary>
public static class TurnedBoxes
{
    /// <summary>
    /// A turned box whose longest edge is more than this many repeats of its texture is tiled; a smaller
    /// one keeps one repeat to a face, which is what windows, doors and crates set at an angle were
    /// placed by eye to look like.
    /// </summary>
    public const float FitUpToRepeats = 2f;

    /// <summary>Whether a prop drawn loose is tiled at its own metres: turned, standing still, not breakable, and big; or a big sheet of light.</summary>
    public static bool Tiled(PropDef prop)
    {
        // A sheet of light laid over a floor (MANSION's wired one) is staged so that it can go, and is tiled all the same.
        bool sheet = prop.Scenery && prop.Breaks > 0 && prop.Texture.EndsWith(RoomMeshBuilder.GlowSuffix, StringComparison.OrdinalIgnoreCase);
        if ((!sheet && (!PropShape.Turned(prop) || prop.Breaks > 0)) || prop.Passing || prop.Glass || prop.Explosive || prop.TextureMetres <= 0f)
        {
            return false;
        }

        System.Numerics.Vector3 size = prop.Max - prop.Min;
        return MathF.Max(size.X, MathF.Max(size.Y, size.Z)) > prop.TextureMetres * FitUpToRepeats;
    }

    /// <summary>
    /// The metres one repeat of a prop's texture covers on a face of the given width and height, as it is
    /// drawn: its own metres both ways, unless it is a turned box small enough to have the texture fitted
    /// to the face.
    /// </summary>
    public static Vector2 RepeatMetres(PropDef prop, float faceWidth, float faceHeight) =>
        PropShape.Turned(prop) && !Tiled(prop) ? new Vector2(faceWidth, faceHeight) : new Vector2(prop.TextureMetres);

    /// <summary>A turned box thinner than this, in metres, and thinner than a share of its other sides, is a sheet: a palm's fronds, a fern.</summary>
    public const float SheetMetres = 0.06f, SheetShare = 0.125f;

    private const float SheetInset = 1f / 256f;

    /// <summary>
    /// Whether a prop drawn loose is a sheet, and so has two faces and no edges. Fitted to every face, a palm's whole crown was squeezed
    /// on to the 4 cm at each end of it too: a tall thin strand standing on nothing (Gavin, 29 Dec 2026: "a weird seam line at the edge
    /// of the frond face").
    /// </summary>
    public static bool Sheet(PropDef prop)
    {
        if (!PropShape.Turned(prop) || Tiled(prop) || prop.Breaks > 0 || prop.Passing || prop.Glass || prop.Explosive)
        {
            return false;
        }

        System.Numerics.Vector3 size = prop.Max - prop.Min;
        float thin = MathF.Min(size.X, MathF.Min(size.Y, size.Z)), most = MathF.Max(size.X, MathF.Max(size.Y, size.Z)), middle = size.X + size.Y + size.Z - thin - most;
        return thin <= SheetMetres && thin <= middle * SheetShare;
    }

    /// <summary>The box about its own middle, unturned: tiled at its metres, or the two broad faces of a sheet. Turned and placed when it is drawn.</summary>
    public static MeshBuilder Build(PropDef prop)
    {
        Vector3 half = (prop.Max - prop.Min).ToXna() / 2f;
        if (Sheet(prop))
        {
            (BoxSide one, BoxSide other) = half.X <= half.Y && half.X <= half.Z ? (BoxSide.Left, BoxSide.Right) : half.Z <= half.Y ? (BoxSide.Front, BoxSide.Back) : (BoxSide.Top, BoxSide.Bottom);


            // A hair inside the picture, so that neither edge shows a line of the other.
            Vector2 first = new(SheetInset), last = new(1f - SheetInset);
            return new MeshBuilder().AddBoxFace(-half, half, one, first, last).AddBoxFace(-half, half, other, first, last);
        }

        return new MeshBuilder().AddBox(-half, half, Color.White, prop.TextureMetres);
    }
}
