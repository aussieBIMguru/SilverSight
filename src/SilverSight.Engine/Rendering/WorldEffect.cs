using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SilverSight.Engine.Rendering;

/// <summary>Fog for a room or scene: a colour and the distances where it starts and is complete.</summary>
/// <param name="Colour">The fog colour, usually also the clear colour.</param>
/// <param name="Start">Metres from the eye where fog begins.</param>
/// <param name="End">Metres from the eye where everything is fog.</param>
public readonly record struct Fog(Color Colour, float Start, float End);

/// <summary>Picture switches for the world shader, driven by the debug keys.</summary>
/// <param name="ThreePointFilter">Three-point texture filter; off gives hard pixels.</param>
/// <param name="FogEnabled">Distance fog.</param>
/// <param name="Dither">15-bit colour with ordered dither.</param>
public readonly record struct WorldLook(bool ThreePointFilter, bool FogEnabled, bool Dither)
{
    /// <summary>Everything on: the intended look.</summary>
    public static WorldLook Default => new(ThreePointFilter: true, FogEnabled: true, Dither: true);
}

/// <summary>
/// The world shader (<c>Shaders/World.fx</c>) with typed setters, so callers never touch parameter names.
/// Draw with: <see cref="SetCamera"/>, <see cref="SetFog"/>, <see cref="SetLook"/>, then per mesh
/// <see cref="SetTexture"/>, <see cref="SetWorld"/> and <see cref="Draw"/>.
/// </summary>
public sealed class WorldEffect
{
    private readonly Effect _effect;
    private readonly EffectParameter _world;
    private readonly EffectParameter _view;
    private readonly EffectParameter _projection;
    private readonly EffectParameter _fogColour;
    private readonly EffectParameter _fogStart;
    private readonly EffectParameter _fogEnd;
    private readonly EffectParameter _fogEnabled;
    private readonly EffectParameter _texture;
    private readonly EffectParameter _textureSize;
    private readonly EffectParameter _threePoint;
    private readonly EffectParameter _dither;
    private readonly EffectParameter _tint;
    private readonly EffectParameter _mipLevels;

    /// <summary>Wraps the loaded effect. The content manager that loaded it owns and disposes it.</summary>
    public WorldEffect(Effect effect)
    {
        _effect = effect;
        _world = Parameter("World");
        _view = Parameter("View");
        _projection = Parameter("Projection");
        _fogColour = Parameter("FogColour");
        _fogStart = Parameter("FogStart");
        _fogEnd = Parameter("FogEnd");
        _fogEnabled = Parameter("FogEnabled");
        _texture = Parameter("SurfaceTexture");
        _textureSize = Parameter("TextureSize");
        _threePoint = Parameter("ThreePointFilter");
        _dither = Parameter("DitherEnabled");
        _tint = Parameter("Tint");
        _mipLevels = Parameter("MipLevels");
        SetWorld(Matrix.Identity);
        SetTint(Vector3.One);
    }

    /// <summary>Sets the view and projection for this redraw.</summary>
    public void SetCamera(Matrix view, Matrix projection)
    {
        _view.SetValue(view);
        _projection.SetValue(projection);
    }

    /// <summary>Sets the fog.</summary>
    public void SetFog(Fog fog)
    {
        _fogColour.SetValue(fog.Colour.ToVector3());
        _fogStart.SetValue(fog.Start);
        _fogEnd.SetValue(fog.End);
    }

    /// <summary>Applies the picture switches.</summary>
    public void SetLook(WorldLook look)
    {
        _threePoint.SetValue(look.ThreePointFilter ? 1f : 0f);
        _fogEnabled.SetValue(look.FogEnabled ? 1f : 0f);
        _dither.SetValue(look.Dither ? 1f : 0f);
    }

    /// <summary>Sets the surface texture; its size feeds the three-point filter.</summary>
    public void SetTexture(Texture2D texture)
    {
        _texture.SetValue(texture);
        _textureSize.SetValue(new Vector2(texture.Width, texture.Height));
        _mipLevels.SetValue((float)texture.LevelCount);
    }

    /// <summary>Places the next mesh.</summary>
    public void SetWorld(Matrix world) => _world.SetValue(world);

    /// <summary>
    /// Multiplies the next meshes by a colour: the light on something that moves. White for baked meshes.
    /// </summary>
    public void SetTint(Vector3 tint) => _tint.SetValue(tint);

    /// <summary>Draws a mesh with the current settings.</summary>
    public void Draw(GraphicsDevice device, Mesh mesh)
    {
        // Point sampling: the shader does its own filtering. Set here as well as in the effect, to be sure.
        device.SamplerStates[0] = SamplerState.PointWrap;
        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            mesh.Draw(device);
        }
    }

    private EffectParameter Parameter(string name) =>
        _effect.Parameters[name] ?? throw new InvalidOperationException($"World.fx has no parameter '{name}'.");
}
