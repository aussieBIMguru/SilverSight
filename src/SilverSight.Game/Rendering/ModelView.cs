using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Art;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

/// <summary>
/// Draws the props that are more than a box (<see cref="PropDef.Model"/>): the planes on SURFACE's runway and the missiles in its silos,
/// which built of boxes were grey slabs and a stack of cakes. Each kind is made once, and drawn wherever the sim has the prop.
/// </summary>
public sealed class ModelView : IDisposable
{
    /// <summary>How much of a face's light depends on which way it is turned, and where from: low, from the north-west, as the twilight is.</summary>
    private const float Shading = 0.75f;

    private static readonly Vector3 TowardsLight = Vector3.Normalize(new Vector3(-0.75f, 0.6f, 0.3f));

    private readonly record struct Part(Texture2D Texture, Mesh Mesh);

    private readonly List<(int Prop, Part[] Parts)> _placed = [];
    private readonly Dictionary<string, Part[]> _made = [];

    /// <summary>Builds each model the level has a use for. A level with none draws nothing.</summary>
    public ModelView(GraphicsDevice device, Level level, TextureSet textures)
    {
        for (int i = 0; i < level.Props.Count; i++)
        {
            if (level.Props[i].Def.Model is not string name || Build(name) is not VehicleModel model)
            {
                continue;
            }

            if (!_made.TryGetValue(name, out Part[]? parts))
            {
                _made.Add(name, parts = [.. model.Builders.Select(pair => new Part(textures.Get(pair.Key), pair.Value.Upload(device)))]);
            }

            _placed.Add((i, parts));
        }
    }

    /// <summary>A model by its name; null for one that isn't drawn.</summary>
    private static VehicleModel? Build(string name) => name switch
    {
        PropModels.Transport => PropShapes.Transport(),
        PropModels.MissileTop => PropShapes.MissileTop(),
        _ => null,
    };

    /// <summary>How far from the middle of its foot any model reaches, and how high the middle of that is: a plane's nose, tail and wing tips. In metres.</summary>
    private const float Reach = 26f, ReachMiddle = 6f;

    /// <summary>Draws every one that can be seen: inside the picture, and in a room in view or under the open sky. Returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, WorldEffect world, Level level, LevelState state, PortalView inView, BoundingFrustum seen, Func<int, Fog> fogOf)
    {
        int triangles = 0;
        foreach ((int prop, Part[] parts) in _placed)
        {
            int room = level.Props[prop].Room;
            PropDef box = level.Props[prop].Def;
            if (state.PropGone[prop] || !((box.Scenery && inView.SeesSky && level.Rooms[room].Def.OpenSky) || inView.IsVisible(room)))
            {
                continue;
            }

            N.Vector3 shift = state.PropShift[prop], foot = new N.Vector3((box.Min.X + box.Max.X) / 2f, box.Min.Y, (box.Min.Z + box.Max.Z) / 2f) + shift;
            if (!seen.Intersects(new BoundingSphere(foot.ToXna() + Vector3.UnitY * ReachMiddle, Reach)))
            {
                continue;
            }

            world.SetWorld(Matrix.CreateRotationY(box.YawDegrees * MathF.PI / 180f) * Matrix.CreateTranslation(foot.ToXna()));
            world.SetFog(fogOf(room));
            world.SetFacingLight(TowardsLight, Shading);
            world.SetTint(LightSampler.At(level, state, foot with { Y = box.Max.Y + shift.Y + 0.05f }, N.Vector3.UnitY, room).ToXna());
            foreach (Part part in parts)
            {
                world.SetTexture(part.Texture);
                world.Draw(device, part.Mesh);
                triangles += part.Mesh.TriangleCount;
            }
        }

        world.SetFacingLight(Vector3.Up, 0f);
        world.SetTint(Vector3.One);
        world.SetWorld(Matrix.Identity);
        return triangles;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (Part part in _made.Values.SelectMany(parts => parts))
        {
            part.Mesh.Dispose();
        }
    }
}
