using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace SilverSight.Engine.Rendering;

/// <summary>
/// The HUD's own low-resolution picture (ENGINE §6): the same size as the scene's, redrawn every frame even
/// when the scene is redrawn less often, and scaled up over it. Drawing is in low-res pixels with the top
/// left at (0, 0). Usage each frame: <see cref="Begin"/>, draw, <see cref="End"/>, then <see cref="Present"/>.
/// </summary>
public sealed class HudCanvas : IDisposable
{
    private readonly GraphicsDevice _device;
    private readonly SpriteBatch _sprites;
    private readonly Texture2D _white;
    private readonly PixelFont _font;
    private RenderTarget2D _target;

    /// <summary>Creates the canvas.</summary>
    public HudCanvas(GraphicsDevice device, int width, int height)
    {
        _device = device;
        _sprites = new SpriteBatch(device);
        _white = new Texture2D(device, 1, 1);
        _white.SetData([Color.White]);
        _font = new PixelFont(device);
        _target = new RenderTarget2D(device, width, height, false, SurfaceFormat.Color, DepthFormat.None);
    }

    /// <summary>Width in low-res pixels.</summary>
    public int Width => _target.Width;

    /// <summary>Height in low-res pixels.</summary>
    public int Height => _target.Height;

    /// <summary>The finished picture, for stamping onto a saved screenshot.</summary>
    public Texture2D Picture => _target;

    /// <summary>Changes its size to match the scene's.</summary>
    public void Resize(int width, int height)
    {
        if (width == _target.Width && height == _target.Height)
        {
            return;
        }

        _target.Dispose();
        _target = new RenderTarget2D(_device, width, height, false, SurfaceFormat.Color, DepthFormat.None);
    }

    /// <summary>Starts a new, empty HUD picture.</summary>
    public void Begin()
    {
        _device.SetRenderTarget(_target);
        _device.Clear(Color.Transparent);
        _sprites.Begin(blendState: BlendState.AlphaBlend, samplerState: SamplerState.PointClamp);
    }

    /// <summary>Finishes the picture and goes back to drawing on the window.</summary>
    public void End()
    {
        _sprites.End();
        _device.SetRenderTarget(null);
    }

    /// <summary>A filled rectangle. Colours are premultiplied: multiply a colour by its alpha to fade it.</summary>
    public void Rect(int x, int y, int width, int height, Color colour) =>
        _sprites.Draw(_white, new Rectangle(x, y, width, height), colour);

    /// <summary>A filled rectangle turned about its own middle, for dial segments.</summary>
    public void TurnedRect(Vector2 middle, Vector2 size, float radians, Color colour) =>
        _sprites.Draw(_white, middle, null, colour, radians, new Vector2(0.5f, 0.5f), size, SpriteEffects.None, 0f);

    /// <summary>Text in the 5×7 pixel font, top left at a point.</summary>
    public void Text(StringBuilder text, int x, int y, Color colour, int scale = 1) =>
        _font.Draw(_sprites, text, new Vector2(x, y), scale, colour);

    /// <summary>One line of typed text with real lower case; slanted, it reads as pencil (R14).</summary>
    public void Typed(string text, int x, int y, Color colour, bool slanted = false, int scale = 1) =>
        _font.DrawMixed(_sprites, text, new Vector2(x, y), scale, colour, slanted);

    /// <summary>One line of capitals turned about its middle: a stamp.</summary>
    public void TurnedText(string text, Vector2 middle, float radians, Color colour, int scale = 1) =>
        _font.DrawTurned(_sprites, text, middle, radians, scale, colour);

    /// <summary>A straight line of a given thickness between two points: a crack, a pencil stroke, an edge.</summary>
    public void Line(Vector2 from, Vector2 to, float thickness, Color colour)
    {
        Vector2 along = to - from;
        float length = along.Length();
        if (length > 0.01f)
        {
            TurnedRect((from + to) / 2f, new Vector2(length, thickness), MathF.Atan2(along.Y, along.X), colour);
        }
    }

    /// <summary>A thin circle, drawn as short straight pieces.</summary>
    public void Ring(Vector2 middle, float radius, float thickness, Color colour)
    {
        int pieces = Math.Clamp((int)(radius * 1.2f), 12, 48);
        Vector2 last = middle + new Vector2(radius, 0f);
        for (int i = 1; i <= pieces; i++)
        {
            float angle = i * MathHelper.TwoPi / pieces;
            Vector2 next = middle + new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * radius;
            Line(last, next, thickness, colour);
            last = next;
        }
    }

    /// <summary>
    /// A picture drawn into a rectangle, tinted: the scene as a photograph on a page. The picture is another
    /// render target's, as it stood when it was last drawn.
    /// </summary>
    public void Photo(Texture2D picture, Rectangle into, Color tint) => _sprites.Draw(picture, into, tint);

    /// <summary>Width of a line of text in low-res pixels.</summary>
    public static int TextWidth(int characters, int scale = 1) => Math.Max(0, characters * PixelFont.Advance - 1) * scale;

    /// <summary>Scales the HUD picture up over the scene, into the same part of the window.</summary>
    /// <param name="area">The part of the window the scene fills.</param>
    /// <param name="soft">Blend between pixels as the scene does, or keep them square.</param>
    public void Present(Rectangle area, bool soft)
    {
        _sprites.Begin(blendState: BlendState.AlphaBlend, samplerState: soft ? SamplerState.LinearClamp : SamplerState.PointClamp);
        _sprites.Draw(_target, area, Color.White);
        _sprites.End();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _sprites.Dispose();
        _white.Dispose();
        _font.Dispose();
        _target.Dispose();
    }
}
