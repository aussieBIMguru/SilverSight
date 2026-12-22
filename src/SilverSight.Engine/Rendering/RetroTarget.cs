using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SilverSight.Engine.Rendering;

/// <summary>
/// The low-resolution picture the 3D scene is drawn into, then scaled up to the window with black bars.
/// Usage per redraw: <see cref="Begin"/>, draw the scene, <see cref="End"/>; then <see cref="Present"/>.
/// </summary>
public sealed class RetroTarget : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly RenderTarget2D _target;
    private readonly SpriteBatch _sprites;

    /// <summary>Creates the target.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="width">Width in low-res pixels.</param>
    /// <param name="height">Height in low-res pixels.</param>
    public RetroTarget(GraphicsDevice device, int width, int height)
    {
        _device = device;
        _target = new RenderTarget2D(device, width, height, false, SurfaceFormat.Color, DepthFormat.Depth24);
        _sprites = new SpriteBatch(device);
    }

    /// <summary>Width divided by height.</summary>
    public float Aspect => _target.Width / (float)_target.Height;

    /// <summary>Starts drawing into the low-res target and sets the 3D render states.</summary>
    /// <param name="clearColour">Colour behind everything, usually the fog colour.</param>
    public void Begin(Color clearColour)
    {
        _device.SetRenderTarget(_target);
        _device.Clear(clearColour);

        // SpriteBatch changes these, so set them again for every redraw. Our meshes have counter-clockwise
        // front faces, which MonoGame culls by default.
        _device.BlendState = BlendState.Opaque;
        _device.DepthStencilState = DepthStencilState.Default;
        _device.RasterizerState = RasterizerState.CullClockwise;
    }

    /// <summary>Finishes the low-res picture and goes back to drawing on the window.</summary>
    public void End() => _device.SetRenderTarget(null);

    /// <summary>
    /// Blend between low-res pixels when scaling up, for the slight softness of a TV picture. Off gives hard
    /// square pixels. On by default (ENGINE §3); a first guess until seen on Gavin's screen.
    /// </summary>
    public bool SoftScale { get; set; } = true;

    /// <summary>Scales the low-res picture up to fill the window, keeping its shape, with black bars.</summary>
    public void Present()
    {
        _device.Clear(Color.Black);
        _sprites.Begin(
            blendState: BlendState.Opaque,
            samplerState: SoftScale ? SamplerState.LinearClamp : SamplerState.PointClamp);
        _sprites.Draw(_target, FitInside(_device.PresentationParameters), Color.White);
        _sprites.End();
    }

    /// <summary>Saves the low-res picture as a PNG, so a build can be checked without looking at the window.</summary>
    /// <param name="path">File to write. Its folder is created if needed.</param>
    public void SavePng(string path)
    {
        string fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        using FileStream file = File.Create(fullPath);
        _target.SaveAsPng(file, _target.Width, _target.Height);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _sprites.Dispose();
        _target.Dispose();
    }

    /// <summary>The largest centred rectangle of the target's shape that fits the window.</summary>
    private Rectangle FitInside(PresentationParameters window)
    {
        float scale = MathF.Min(
            window.BackBufferWidth / (float)_target.Width,
            window.BackBufferHeight / (float)_target.Height);
        int width = (int)(_target.Width * scale);
        int height = (int)(_target.Height * scale);
        return new Rectangle((window.BackBufferWidth - width) / 2, (window.BackBufferHeight - height) / 2, width, height);
    }
}
