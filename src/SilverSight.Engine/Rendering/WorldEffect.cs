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

/// <summary>A light that moves or flashes, drawn per pixel on top of baked light.</summary>
/// <param name="Position">Where it is, in world space.</param>
/// <param name="Direction">Unit direction of its beam; ignored by a point light.</param>
/// <param name="Colour">Colour and strength; above 1 is allowed.</param>
/// <param name="Range">Metres at which it has faded to nothing.</param>
/// <param name="ConeCosine">Cosine of half the cone's width, or <see cref="PointCone"/> for a light that shines every way.</param>
public readonly record struct ShaderLight(Vector3 Position, Vector3 Direction, Vector3 Colour, float Range, float ConeCosine)
{
    /// <summary>The cone value that means "every direction".</summary>
    public const float PointCone = -4f;

    /// <summary>A light that shines every way, such as a muzzle flash.</summary>
    public static ShaderLight Point(Vector3 position, Vector3 colour, float range) =>
        new(position, Vector3.Down, colour, range, PointCone);
}

/// <summary>
/// The world shader (<c>Shaders/World.fx</c>) with typed setters, so callers never touch parameter names.
/// Draw with: <see cref="SetCamera"/>, <see cref="SetFog"/>, <see cref="SetLook"/>, then per mesh
/// <see cref="SetTexture"/>, <see cref="SetWorld"/> and <see cref="Draw(GraphicsDevice, Mesh)"/>.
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
    private readonly EffectParameter _scroll;
    private readonly EffectParameter _mipLevels;
    private readonly EffectParameter _lightPositionsParameter;
    private readonly EffectParameter _lightDirectionsParameter;
    private readonly EffectParameter _lightColoursParameter;
    private readonly EffectParameter _facingLight;
    private readonly EffectParameter _facingAmount;
    private readonly EffectParameter _nightVision;
    private readonly EffectParameter _nightGrain;
    private readonly Vector4[] _lightPositions = new Vector4[MaxLights];
    private readonly Vector4[] _lightDirections = new Vector4[MaxLights];
    private readonly Vector4[] _lightColours = new Vector4[MaxLights];
    private Matrix _viewMatrix = Matrix.Identity;
    private bool _lightsOn;

    /// <summary>Most moving or flashing lights the shader takes for one mesh.</summary>
    public const int MaxLights = 4;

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
        _scroll = Parameter("TexScroll");
        _mipLevels = Parameter("MipLevels");
        _lightPositionsParameter = Parameter("LightPositions");
        _lightDirectionsParameter = Parameter("LightDirections");
        _lightColoursParameter = Parameter("LightColours");
        _facingLight = Parameter("FacingLight");
        _facingAmount = Parameter("FacingAmount");
        _nightVision = Parameter("NightVision");
        _nightGrain = Parameter("NightGrain");
        _lightsOn = true;
        SetLights([]);
        SetWorld(Matrix.Identity);
        SetTint(Vector3.One);
    }

    /// <summary>Sets the view and projection for this redraw.</summary>
    public void SetCamera(Matrix view, Matrix projection)
    {
        _viewMatrix = view;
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

    /// <summary>Night vision goggles over everything drawn from now on.</summary>
    /// <param name="amount">0 for none, 1 for right down over the eyes.</param>
    /// <param name="grain">A number from 0 to 1 that changes with every redraw, for the grain.</param>
    public void SetNightVision(float amount, float grain)
    {
        _nightVision.SetValue(amount);
        _nightGrain.SetValue(grain);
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

    /// <summary>
    /// Slides the texture across the next meshes by a part of a repeat each way: water that runs. Set it
    /// back to zero afterwards; everything else stays put.
    /// </summary>
    public void SetScroll(Vector2 repeats) => _scroll.SetValue(repeats);

    /// <summary>
    /// Sets the moving and flashing lights for the meshes drawn next: at most <see cref="MaxLights"/>; any
    /// more are ignored. Call after <see cref="SetCamera"/>, since they are handed over in view space.
    /// An empty span switches them all off.
    /// </summary>
    public void SetLights(ReadOnlySpan<ShaderLight> lights)
    {
        if (lights.Length == 0 && !_lightsOn)
        {
            return;
        }

        for (int i = 0; i < MaxLights; i++)
        {
            if (i < lights.Length)
            {
                ShaderLight light = lights[i];
                Vector3 position = Vector3.Transform(light.Position, _viewMatrix);
                Vector3 direction = Vector3.TransformNormal(light.Direction, _viewMatrix);
                _lightPositions[i] = new Vector4(position, light.Range);
                _lightDirections[i] = new Vector4(direction, light.ConeCosine);
                _lightColours[i] = new Vector4(light.Colour, 1f);
            }
            else
            {
                _lightPositions[i] = new Vector4(0f, 0f, 0f, 1f);
                _lightDirections[i] = new Vector4(0f, -1f, 0f, ShaderLight.PointCone);
                _lightColours[i] = Vector4.Zero;
            }
        }

        _lightsOn = lights.Length > 0;
        _lightPositionsParameter.SetValue(_lightPositions);
        _lightDirectionsParameter.SetValue(_lightDirections);
        _lightColoursParameter.SetValue(_lightColours);
    }

    /// <summary>
    /// For body parts: shades faces by how squarely they meet the room's main light, so a figure has a lit
    /// side and a dark side. <paramref name="amount"/> 0 turns it off, which baked rooms need.
    /// </summary>
    /// <param name="towardsLight">Unit direction towards the light, in world space.</param>
    /// <param name="amount">0 for even light, 1 for full shading.</param>
    public void SetFacingLight(Vector3 towardsLight, float amount)
    {
        _facingLight.SetValue(Vector3.TransformNormal(towardsLight, _viewMatrix));
        _facingAmount.SetValue(amount);
    }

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

    /// <summary>Draws a pool of quads with the current settings and returns the triangles drawn.</summary>
    public int Draw(GraphicsDevice device, DynamicMesh mesh)
    {
        device.SamplerStates[0] = SamplerState.PointWrap;
        int triangles = 0;
        foreach (EffectPass pass in _effect.CurrentTechnique.Passes)
        {
            pass.Apply();
            triangles = mesh.Draw(device);
        }

        return triangles;
    }

    private EffectParameter Parameter(string name) =>
        _effect.Parameters[name] ?? throw new InvalidOperationException($"World.fx has no parameter '{name}'.");
}
