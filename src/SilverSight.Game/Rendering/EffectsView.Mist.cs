using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Game.Rendering;

// Standing mist (MistDef): spray where water breaks. The same cloud picture as smoke, drawn thinner, in
// three thicknesses: thin as a puff is born, thickest soon after, and thinning away as it rises. Where
// each puff is comes from the sim's clock alone, so nothing is kept between frames and nothing is made.
public sealed partial class EffectsView
{
    /// <summary>Most puffs of mist drawn at once; the furthest places go without.</summary>
    public const int MaxMist = 160;

    /// <summary>How far off a place's mist is still drawn, in metres. Beyond the fog of most levels.</summary>
    public const float MistSeenMetres = 75f;

    /// <summary>How solid mist is at its thickest, 0 to 1. A first guess.</summary>
    public const float MistThickest = 0.3f;

    private const int MistLevels = 3;

    private DynamicMesh[]? _mistMeshes;
    private BlendState[]? _mistBlends;

    /// <summary>Puffs of mist drawn the last time.</summary>
    public int MistDrawn { get; private set; }

    /// <summary>
    /// Draws the level's standing mist, facing the eye. It covers what is behind it and writes no depth.
    /// Returns the triangles drawn.
    /// </summary>
    /// <param name="device">The device.</param>
    /// <param name="world">The world effect, with its camera, look and fog set.</param>
    /// <param name="mists">The level's places of mist.</param>
    /// <param name="seconds">The sim's clock.</param>
    /// <param name="eye">Where the camera is.</param>
    /// <param name="right">The eye's right, a unit vector.</param>
    /// <param name="up">The eye's up, a unit vector.</param>
    public int DrawMist(GraphicsDevice device, WorldEffect world, IReadOnlyList<MistDef> mists, double seconds, N.Vector3 eye, Vector3 right, Vector3 up)
    {
        MistDrawn = 0;
        if (mists.Count == 0)
        {
            return 0;
        }

        if (_mistMeshes is null || _mistBlends is null)
        {
            _mistMeshes = new DynamicMesh[MistLevels];
            _mistBlends = new BlendState[MistLevels];
            for (int level = 0; level < MistLevels; level++)
            {
                _mistMeshes[level] = new DynamicMesh(device, MaxMist);
                byte solid = (byte)(255f * MistThickest * (level + 1) / MistLevels);
                _mistBlends[level] = new BlendState
                {
                    ColorSourceBlend = Blend.BlendFactor, AlphaSourceBlend = Blend.BlendFactor, ColorDestinationBlend = Blend.InverseBlendFactor,
                    AlphaDestinationBlend = Blend.InverseBlendFactor, BlendFactor = new Color(solid, solid, solid, solid),
                };
            }
        }

        foreach (DynamicMesh mesh in _mistMeshes)
        {
            mesh.Clear();
        }

        // By index: the list is seen through an interface, and a foreach over it would allocate every redraw.
        for (int m = 0; m < mists.Count && MistDrawn < MaxMist; m++)
        {
            MistDef mist = mists[m];
            if (N.Vector3.DistanceSquared(mist.Position, eye) > MistSeenMetres * MistSeenMetres)
            {
                continue;
            }

            Color colour = new(mist.Colour.X, mist.Colour.Y, mist.Colour.Z);
            for (int i = 0; i < mist.Puffs && MistDrawn < MaxMist; i++)
            {
                float gone = mist.PuffAt(i, seconds, out N.Vector3 at, out float size);

                // Thin as it is born, thickest a moment later, then thinning: no puff ever pops in or out.
                int level = gone < 0.12f || gone > 0.72f ? 0 : gone < 0.24f || gone > 0.5f ? 1 : 2;
                Vector3 centre = at.ToXna(), across = right * (size / 2f), upward = up * (size / 2f);
                _mistMeshes[level].AddQuad(centre - across + upward, centre - across - upward, centre + across - upward, centre + across + upward, colour);
                MistDrawn++;
            }
        }

        if (MistDrawn == 0)
        {
            return 0;
        }

        BlendState blend = device.BlendState;
        DepthStencilState depth = device.DepthStencilState;
        device.DepthStencilState = DepthStencilState.DepthRead;
        world.SetWorld(Matrix.Identity);
        world.SetTint(Vector3.One);
        world.SetTexture(_puff);
        int triangles = 0;
        for (int level = 0; level < MistLevels; level++)
        {
            if (_mistMeshes[level].Count > 0)
            {
                device.BlendState = _mistBlends[level];
                triangles += world.Draw(device, _mistMeshes[level]);
            }
        }

        device.BlendState = blend;
        device.DepthStencilState = depth;
        return triangles;
    }

    private void DisposeMist()
    {
        for (int level = 0; _mistMeshes is not null && _mistBlends is not null && level < MistLevels; level++)
        {
            _mistMeshes[level].Dispose();
            _mistBlends[level].Dispose();
        }
    }
}
