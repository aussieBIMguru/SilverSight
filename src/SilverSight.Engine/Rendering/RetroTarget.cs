using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SilverSight.Engine.Rendering;

/// <summary>
/// The low-resolution picture the 3D scene is drawn into, then scaled up to the window with black bars.
/// Usage per redraw: <see cref="Begin"/>, draw the scene, <see cref="End"/>; then <see cref="Present"/>.
/// </summary>
public sealed class RetroTarget : IDisposable
{
    private static readonly RasterizerState Solid = RasterizerState.CullClockwise;
    private static readonly RasterizerState Wire = new()
    {
        CullMode = CullMode.CullClockwiseFace,
        FillMode = FillMode.WireFrame,
    };

    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _sprites;
    private RenderTarget2D _target;

    /// <summary>Creates the target.</summary>
    /// <param name="device">The graphics device.</param>
    /// <param name="width">Width in low-res pixels.</param>
    /// <param name="height">Height in low-res pixels.</param>
    public RetroTarget(GraphicsDevice device, int width, int height)
    {
        _device = device;
        _target = CreateTarget(device, width, height);
        _sprites = new SpriteBatch(device);
    }

    /// <summary>
    /// The low-res picture itself, as last drawn: for showing it somewhere other than the whole window, such
    /// as the photograph on a casualty form. It is replaced when the size changes; don't keep hold of it.
    /// </summary>
    public Texture2D Picture => _target;

    /// <summary>Width divided by height.</summary>
    public float Aspect => _target.Width / (float)_target.Height;

    /// <summary>Width in low-res pixels.</summary>
    public int Width => _target.Width;

    /// <summary>Height in low-res pixels.</summary>
    public int Height => _target.Height;

    /// <summary>Draw triangle edges only, to check meshes and count overdraw by eye.</summary>
    public bool Wireframe { get; set; }

    /// <summary>The window area the picture fills after <see cref="Present"/>, inside any black bars.</summary>
    public Rectangle PresentedArea => FitInside(_device.PresentationParameters);

    /// <summary>Changes the low-res size, for example between widescreen 426×240 and 4:3 320×240.</summary>
    public void Resize(int width, int height)
    {
        if (width == _target.Width && height == _target.Height)
        {
            return;
        }

        _target.Dispose();
        _target = CreateTarget(_device, width, height);
    }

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
        _device.RasterizerState = Wireframe ? Wire : Solid;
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

    /// <summary>
    /// Draws another picture of the same size over the low-res one, such as the HUD, so a saved screenshot
    /// shows both. Not used in normal drawing, where the two are scaled up separately.
    /// </summary>
    public void Stamp(Texture2D overlay)
    {
        _device.SetRenderTarget(_target);
        _sprites.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.PointClamp);
        _sprites.Draw(overlay, new Rectangle(0, 0, _target.Width, _target.Height), Color.White);
        _sprites.End();
        _device.SetRenderTarget(null);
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

    /// <summary>
    /// Saves what is on the window now (scaled picture, bars and overlay) as a PNG. Call after drawing and
    /// before the frame is presented.
    /// </summary>
    public void SaveWindowPng(string path)
    {
        PresentationParameters window = _device.PresentationParameters;
        Color[] pixels = new Color[window.BackBufferWidth * window.BackBufferHeight];
        _device.GetBackBufferData(pixels);

        using Texture2D copy = new(_device, window.BackBufferWidth, window.BackBufferHeight);
        copy.SetData(pixels);
        string fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
        using FileStream file = File.Create(fullPath);
        copy.SaveAsPng(file, copy.Width, copy.Height);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _sprites.Dispose();
        _target.Dispose();
    }

    private static RenderTarget2D CreateTarget(GraphicsDevice device, int width, int height) =>
        // Contents are kept when it is bound again, so the HUD can be stamped onto a finished picture.
        new(device, width, height, false, SurfaceFormat.Color, DepthFormat.Depth24, 0, RenderTargetUsage.PreserveContents);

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
