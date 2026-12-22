using System.Text;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Debug;

/// <summary>
/// Frame rates, triangle count and the state of each debug key, drawn on the window over the scaled-up
/// picture, every frame. Text is rebuilt only when something changes, so drawing allocates nothing.
/// </summary>
public sealed class DebugOverlay : IDisposable
{
    private static readonly Color TextColour = new(150, 255, 150);
    private static readonly Color Shadow = new(0, 0, 0, 200);

    private readonly SpriteBatch _sprites;
    private readonly PixelFont _font;
    private readonly StringBuilder _text = new(256);
    private Shown _lastShown;

    /// <summary>Creates the overlay's sprite batch and font.</summary>
    public DebugOverlay(GraphicsDevice device)
    {
        _sprites = new SpriteBatch(device);
        _font = new PixelFont(device);
    }

    /// <summary>The overlay text, as drawn. Exposed for tests.</summary>
    public string Text => _text.ToString();

    /// <summary>Rebuilds the text if the stats or toggles changed.</summary>
    public void Update(FrameStats stats, DebugToggles toggles, int triangles, (int Width, int Height) resolution)
    {
        // Rebuild when the rates update or any switch flips. A value-type record compares without allocating.
        Shown shown = new(toggles.SceneRefreshHz, toggles.Look, toggles.Wireframe, resolution, triangles);
        if (!stats.Updated && shown == _lastShown)
        {
            return;
        }

        _lastShown = shown;
        _text.Clear()
            .Append("FPS ").Append(Math.Round(stats.FramesPerSecond))
            .Append("  SCENE ").Append(Math.Round(stats.RedrawsPerSecond)).Append('/').Append(toggles.SceneRefreshHz)
            .Append("  SIM ").Append(Math.Round(stats.StepsPerSecond))
            .Append("  TRIS ").Append(triangles)
            .Append('\n')
            .Append("F1 ").Append(resolution.Width).Append('X').Append(resolution.Height)
            .Append("  F2 ").Append(toggles.SceneRefreshHz).Append("HZ")
            .Append("  F3 FILTER ").Append(OnOff(toggles.Look.ThreePointFilter))
            .Append("  F4 FOG ").Append(OnOff(toggles.Look.FogEnabled))
            .Append('\n')
            .Append("F5 DITHER ").Append(OnOff(toggles.Look.Dither))
            .Append("  F6 WIRE ").Append(OnOff(toggles.Wireframe))
            .Append("  F7 HIDE  F12 SHOT");
    }

    /// <summary>Draws the text in the top-left of the picture area, at a whole-number scale for crisp pixels.</summary>
    public void Draw(Rectangle pictureArea)
    {
        int scale = Math.Max(1, pictureArea.Height / 360);
        Vector2 topLeft = new(pictureArea.X + 4 * scale, pictureArea.Y + 4 * scale);

        _sprites.Begin(samplerState: SamplerState.PointClamp);
        _font.Draw(_sprites, _text, topLeft + new Vector2(scale), scale, Shadow);
        _font.Draw(_sprites, _text, topLeft, scale, TextColour);
        _sprites.End();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _sprites.Dispose();
        _font.Dispose();
    }

    private static string OnOff(bool on) => on ? "ON" : "OFF";

    /// <summary>Everything the text shows apart from the rates.</summary>
    private readonly record struct Shown(
        int SceneHz, WorldLook Look, bool Wireframe, (int Width, int Height) Resolution, int Triangles);
}
