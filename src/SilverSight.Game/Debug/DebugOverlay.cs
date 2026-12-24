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
    public void Update(
        FrameStats stats, DebugToggles toggles, int triangles, (int Width, int Height) resolution, in PlayerReadout player)
    {
        // Rebuild when the rates update or any switch flips. A value-type record compares without allocating.
        // The player's line changes all the time, so it rides along with the rates, twice a second.
        Shown shown = new(
            toggles.SceneRefreshHz, toggles.Look, toggles.Wireframe, resolution, triangles, toggles.FlyCamera, toggles.MapLines);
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
            .Append("  F7 HIDE  F12 SHOT")
            .Append('\n')
            .Append("F8 FLY ").Append(OnOff(toggles.FlyCamera))
            .Append("  F9 MAP ").Append(OnOff(toggles.MapLines))
            .Append("  ROOMS ").Append(player.RoomsInView).Append('/').Append(player.RoomsInLevel)
            .Append('\n')
            .Append("IN ").Append(player.Room)
            .Append("  AT ").Append(MathF.Round(player.Position.X, 1)).Append(' ')
            .Append(MathF.Round(player.Position.Y, 1)).Append(' ').Append(MathF.Round(player.Position.Z, 1))
            .Append("  SPEED ").Append(MathF.Round(player.Speed, 1))
            .Append("  ").Append(player.Stance);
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
        int SceneHz, WorldLook Look, bool Wireframe, (int Width, int Height) Resolution, int Triangles, bool Fly, bool Map);
}

/// <summary>What the overlay says about the player and the view.</summary>
/// <param name="Room">Id of the room the player is in.</param>
/// <param name="Position">Where the player's feet are.</param>
/// <param name="Speed">Speed across the floor in metres per second.</param>
/// <param name="Stance">One word: GROUND, AIR, LADDER or CROUCH.</param>
/// <param name="RoomsInView">Rooms the portal flood reached.</param>
/// <param name="RoomsInLevel">Rooms in the level.</param>
public readonly record struct PlayerReadout(
    string Room, System.Numerics.Vector3 Position, float Speed, string Stance, int RoomsInView, int RoomsInLevel);
