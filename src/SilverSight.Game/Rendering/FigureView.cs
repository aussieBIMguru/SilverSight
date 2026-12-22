using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the level's characters: each a set of rigid blocks, one per body part, placed by the sim's skeleton
/// and pose. The head's front carries a face and the chest a uniform. Each figure is lit by one colour and
/// one direction sampled from the room (ENGINE §4), eased so it changes smoothly, plus whatever moving
/// lights reach its room.
/// </summary>
public sealed class FigureView : IDisposable
{
    /// <summary>How quickly a figure's light follows the room's, as a share of the gap closed each redraw.</summary>
    public const float LightEase = 0.2f;

    /// <summary>Height above the feet at which a figure's light is sampled: about the chest.</summary>
    public const float ChestHeight = 1.25f;

    /// <summary>Metres per repeat of plain cloth on hands, feet and small boxes.</summary>
    private const float ClothMetres = 0.3f;

    // The nose: a small block on the face, placed to sit under the painted one (head space, metres).
    private const float NoseHalfWidth = 0.017f;
    private const float NoseBottom = 0.1f;
    private const float NoseTop = 0.155f;
    private const float NoseLength = 0.022f;

    /// <summary>How far out from the head's middle the face is at nose height, as a share of the block's depth.</summary>
    private const float NoseAtDepth = 0.84f;

    // A cap's peak: how far it sticks out in front of the crown, and how thick it is.
    private const float PeakLength = 0.075f;
    private const float PeakThickness = 0.018f;

    private readonly Dictionary<string, List<(BodyPart Part, Texture2D Texture, Mesh Mesh)>> _outfits = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>Half the width of a hit mark on a body, in metres. Small: a mark, not a wound (D-24).</summary>
    public const float MarkHalfSize = 0.035f;

    /// <summary>How far a hit mark stands off the part's block.</summary>
    public const float MarkLift = 0.004f;

    private readonly N.Matrix4x4[] _parts = new N.Matrix4x4[Skeleton.PartCount];
    private readonly Mesh _mark;
    private readonly Texture2D _markTexture;
    private readonly N.Vector3[] _light;
    private readonly N.Vector3[] _towardsLight;
    private readonly bool[] _lit;

    /// <summary>Builds the part meshes for every outfit the level's figures wear.</summary>
    public FigureView(GraphicsDevice device, Level level, TextureSet textures)
    {
        _light = new N.Vector3[level.Figures.Count];
        _towardsLight = new N.Vector3[level.Figures.Count];
        _lit = new bool[level.Figures.Count];
        MeshBuilder mark = new();
        mark.AddTriangle(new Vector3(-MarkHalfSize, MarkHalfSize, 0f), new Vector3(-MarkHalfSize, -MarkHalfSize, 0f), new Vector3(MarkHalfSize, -MarkHalfSize, 0f), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), Color.White);
        mark.AddTriangle(new Vector3(-MarkHalfSize, MarkHalfSize, 0f), new Vector3(MarkHalfSize, -MarkHalfSize, 0f), new Vector3(MarkHalfSize, MarkHalfSize, 0f), new Vector2(0, 0), new Vector2(1, 1), new Vector2(1, 0), Color.White);
        _mark = mark.Upload(device);
        _markTexture = textures.Get("hit_mark");

        foreach (Figure figure in level.Figures)
        {
            Outfit outfit = Outfit.Find(figure.Def.Outfit);
            if (!_outfits.ContainsKey(outfit.Name))
            {
                _outfits[outfit.Name] = BuildOutfit(device, Skeleton.Human, outfit, textures);
            }
        }
    }

    /// <summary>Draws every figure standing in a room that is in view, and returns the triangles drawn.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="world">The world shader, with camera and look set.</param>
    /// <param name="level">The level.</param>
    /// <param name="state">Which lamps work.</param>
    /// <param name="inView">The rooms in view.</param>
    /// <param name="lights">Moving lights and flashes.</param>
    /// <param name="simSeconds">Sim time: it sets each figure's pose and where moving lights point.</param>
    /// <param name="figures">The figures' state in the sim: pose, hat, hit marks.</param>
    public int Draw(
        GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView,
        DynamicLights lights, double simSeconds, Figures figures)
    {
        Span<ShaderLight> reaching = stackalloc ShaderLight[WorldEffect.MaxLights];
        int triangles = 0;
        for (int i = 0; i < level.Figures.Count; i++)
        {
            Figure figure = level.Figures[i];
            if (!inView.IsVisible(figure.Room))
            {
                continue;
            }

            N.Vector3 chest = figure.Def.Position + N.Vector3.UnitY * ChestHeight;
            N.Vector3 light = LightSampler.ForCharacter(level, state, chest, figure.Room, out N.Vector3 towards);
            if (_lit[i])
            {
                _light[i] = N.Vector3.Lerp(_light[i], light, LightEase);
                _towardsLight[i] = N.Vector3.Normalize(N.Vector3.Lerp(_towardsLight[i], towards, LightEase));
            }
            else
            {
                _light[i] = light;
                _towardsLight[i] = towards;
                _lit[i] = true;
            }

            FigureState figureState = figures.States[i];
            figures.PlaceParts(i, simSeconds, _parts);

            world.SetFog(level.Rooms[figure.Room].Def.Fog.ToFog());
            world.SetLights(reaching[..lights.Gather(level, simSeconds, figure.Room, reaching)]);
            world.SetTint(_light[i].ToXna());
            world.SetFacingLight(_towardsLight[i].ToXna(), 1f);

            foreach ((BodyPart part, Texture2D texture, Mesh mesh) in _outfits[Outfit.Find(figure.Def.Outfit).Name])
            {
                Matrix placed = _parts[(int)part].ToXna();
                if (part == BodyPart.Hat && !figureState.HatOn)
                {
                    if (!figureState.HatLoose)
                    {
                        continue;
                    }

                    // Shot off: it tumbles through the air and lies where it lands.
                    placed = Matrix.CreateRotationX(figureState.HatTumble) * Matrix.CreateTranslation(figureState.HatPosition.ToXna());
                }

                world.SetWorld(placed);
                world.SetTexture(texture);
                world.Draw(device, mesh);
                triangles += mesh.TriangleCount;
            }

            // Red marks where shots landed, each fixed to its part so it moves with the body.
            if (figureState.Marks.Count > 0)
            {
                world.SetTexture(_markTexture);
                foreach (BodyMark mark in figureState.Marks)
                {
                    world.SetWorld(MarkPlacement(mark) * _parts[(int)mark.Part].ToXna());
                    world.Draw(device, _mark);
                    triangles += _mark.TriangleCount;
                }
            }
        }

        world.SetFacingLight(Vector3.Up, 0f);
        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return triangles;
    }

    /// <summary>
    /// Where a hit mark sits in its part's own space: flat on the face that was struck, a little proud of it.
    /// </summary>
    public static Matrix MarkPlacement(in BodyMark mark)
    {
        Vector3 normal = mark.LocalNormal.ToXna();

        // The mark's mesh faces +Z; turn that to the face's direction.
        Matrix turn = MathF.Abs(normal.Y) > 0.5f
            ? Matrix.CreateRotationX(normal.Y > 0f ? -MathHelper.PiOver2 : MathHelper.PiOver2)
            : Matrix.CreateRotationY(MathF.Atan2(normal.X, normal.Z));
        return turn * Matrix.CreateTranslation(mark.LocalPoint.ToXna() + normal * MarkLift);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _mark.Dispose();
        foreach (List<(BodyPart Part, Texture2D Texture, Mesh Mesh)> parts in _outfits.Values)
        {
            foreach ((_, _, Mesh mesh) in parts)
            {
                mesh.Dispose();
            }
        }
    }

    /// <summary>
    /// Builds an outfit's blocks as plain triangles, grouped by part and texture. Separate from the upload so
    /// it can be tested without a graphics device.
    /// </summary>
    public static List<(BodyPart Part, string Texture, MeshBuilder Builder)> BuildParts(Skeleton skeleton, Outfit outfit)
    {
        List<(BodyPart, string, MeshBuilder)> parts = [];
        foreach (Bone bone in skeleton.Bones)
        {
            Vector3 min = bone.BoxMin.ToXna(), max = bone.BoxMax.ToXna();
            switch (bone.Part)
            {
                case BodyPart.Head:
                {
                    // The face wraps the front and its cut corners; hair covers the rest. A small nose
                    // stands out from the face, so the head has a profile.
                    MeshBuilder face = new(), hair = new();
                    PartShapes.Add(bone, face, hair);
                    parts.Add((bone.Part, outfit.Face, face));
                    parts.Add((bone.Part, outfit.Head, hair));
                    parts.Add((bone.Part, outfit.Skin, new MeshBuilder().AddBox(
                        new Vector3(-NoseHalfWidth, NoseBottom, min.Z * NoseAtDepth - NoseLength),
                        new Vector3(NoseHalfWidth, NoseTop, min.Z * NoseAtDepth), Color.White, ClothMetres)));
                    break;
                }

                case BodyPart.Torso:
                {
                    MeshBuilder chest = new(), back = new();
                    PartShapes.Add(bone, chest, back);
                    parts.Add((bone.Part, outfit.Chest, chest));
                    parts.Add((bone.Part, outfit.Cloth, back));
                    break;
                }

                case BodyPart.Hat:
                {
                    if (outfit.Hat is null)
                    {
                        break;
                    }

                    // The crown, with the badge on its front, and a peak sticking forward from its brim.
                    MeshBuilder badge = new(), crown = new();
                    PartShapes.Add(bone, badge, crown);
                    crown.AddBox(
                        new Vector3(min.X * 0.8f, 0f, min.Z - PeakLength), new Vector3(max.X * 0.8f, PeakThickness, min.Z + 0.02f),
                        Color.White, ClothMetres);
                    parts.Add((bone.Part, outfit.Hat, badge));
                    parts.Add((bone.Part, outfit.Cloth, crown));
                    break;
                }

                case BodyPart.HandLeft or BodyPart.HandRight:
                    parts.Add((bone.Part, outfit.Skin, new MeshBuilder().AddBox(min, max, Color.White, ClothMetres)));
                    break;

                case BodyPart.FootLeft or BodyPart.FootRight:
                    parts.Add((bone.Part, outfit.Boot, new MeshBuilder().AddBox(min, max, Color.White, ClothMetres)));
                    break;

                default:
                {
                    MeshBuilder cloth = new();
                    PartShapes.Add(bone, cloth, cloth);
                    parts.Add((bone.Part, outfit.Cloth, cloth));
                    break;
                }
            }
        }

        return parts;
    }

    private static List<(BodyPart, Texture2D, Mesh)> BuildOutfit(GraphicsDevice device, Skeleton skeleton, Outfit outfit, TextureSet textures)
    {
        List<(BodyPart, Texture2D, Mesh)> built = [];
        foreach ((BodyPart part, string texture, MeshBuilder builder) in BuildParts(skeleton, outfit))
        {
            built.Add((part, textures.Get(texture), builder.Upload(device)));
        }

        return built;
    }
}
