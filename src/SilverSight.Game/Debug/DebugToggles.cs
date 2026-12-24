using SilverSight.Engine.Rendering;

namespace SilverSight.Game.Debug;

/// <summary>The low-res picture sizes F1 switches between (D-20).</summary>
public enum PictureSize
{
    /// <summary>426×240, the default.</summary>
    Widescreen,
    /// <summary>320×240.</summary>
    FourByThree,
}

/// <summary>
/// Picture and timing switches behind the debug keys: F1 size, F2 scene redraw rate, F3 filter, F4 fog,
/// F5 dither, F6 wireframe, F7 the overlay itself, F8 free camera, F9 room and portal lines.
/// </summary>
public sealed class DebugToggles
{
    /// <summary>The scene redraw rates F2 cycles through: smooth first, then the choppy console looks (D-20).</summary>
    public static IReadOnlyList<int> SceneRefreshRates { get; } = [60, 30, 20];

    private int _refreshIndex;

    /// <summary>The low-res picture size.</summary>
    public PictureSize Size { get; private set; } = PictureSize.Widescreen;

    /// <summary>Width and height of the low-res picture for <see cref="Size"/>.</summary>
    public (int Width, int Height) Resolution => Size == PictureSize.Widescreen ? (426, 240) : (320, 240);

    /// <summary>How often the 3D scene is redrawn, in Hz. The sim and HUD always run at 60.</summary>
    public int SceneRefreshHz => SceneRefreshRates[_refreshIndex];

    /// <summary>The world shader's picture switches: filter, fog and dither.</summary>
    public WorldLook Look { get; private set; } = WorldLook.Default;

    /// <summary>Triangle edges only.</summary>
    public bool Wireframe { get; private set; }

    /// <summary>Whether the debug overlay is shown.</summary>
    public bool OverlayVisible { get; private set; } = true;

    /// <summary>F1: switches between widescreen and 4:3.</summary>
    public void CycleSize() =>
        Size = Size == PictureSize.Widescreen ? PictureSize.FourByThree : PictureSize.Widescreen;

    /// <summary>F2: moves to the next scene redraw rate, wrapping round.</summary>
    public void CycleSceneRefresh() => _refreshIndex = (_refreshIndex + 1) % SceneRefreshRates.Count;

    /// <summary>F3: three-point filter on or off.</summary>
    public void ToggleFilter() => Look = Look with { ThreePointFilter = !Look.ThreePointFilter };

    /// <summary>F4: fog on or off.</summary>
    public void ToggleFog() => Look = Look with { FogEnabled = !Look.FogEnabled };

    /// <summary>F5: 15-bit dither on or off.</summary>
    public void ToggleDither() => Look = Look with { Dither = !Look.Dither };

    /// <summary>F6: wireframe on or off.</summary>
    public void ToggleWireframe() => Wireframe = !Wireframe;

    /// <summary>F7: overlay on or off.</summary>
    public void ToggleOverlay() => OverlayVisible = !OverlayVisible;

    /// <summary>Whether the free camera is flying instead of the player walking.</summary>
    public bool FlyCamera { get; private set; }

    /// <summary>Whether room outlines, portals and the body are drawn over the scene.</summary>
    public bool MapLines { get; private set; }

    /// <summary>F8: free camera on or off.</summary>
    public void ToggleFlyCamera() => FlyCamera = !FlyCamera;

    /// <summary>F9: room and portal lines on or off.</summary>
    public void ToggleMapLines() => MapLines = !MapLines;
}
