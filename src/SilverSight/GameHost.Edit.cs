using ImGuiNET;
using Microsoft.Xna.Framework.Input;
using SilverSight.Engine.Ui;

namespace SilverSight;

// The level designer's place in the window (R11): Dear ImGui panels over the game's own picture.
public sealed partial class GameHost
{
    private ImGuiLayer? _ui;

    /// <summary>True while the designer is up: the sim stands still and the mouse is free.</summary>
    private bool Editing => _options.Edit;

    /// <summary>Creates the panels' layer, once the graphics device exists.</summary>
    private void StartDesigner()
    {
        if (!Editing)
        {
            return;
        }

        _ui = new ImGuiLayer(GraphicsDevice, Window, UiScale);
        if (!_toggles.FlyCamera)
        {
            _toggles.ToggleFlyCamera();
        }

        // The debug overlay's lines would sit under the panels.
        if (_toggles.OverlayVisible)
        {
            _toggles.ToggleOverlay();
        }
    }

    /// <summary>How much bigger than Dear ImGui's own size the panels are drawn: its font is small on a 720-line window.</summary>
    private const float UiScale = 1.25f;

    /// <summary>Draws the designer's panels over the picture already on the back buffer.</summary>
    private void DrawDesigner(float frameSeconds)
    {
        if (_ui is null)
        {
            return;
        }

        // A smoke run reads no devices: the panels are drawn as they stand, with no pointer.
        MouseState mouse = ReadsDevices ? _devices.Mouse : default;
        KeyboardState keys = ReadsDevices ? _devices.Keyboard : default;
        _ui.BeginFrame(frameSeconds, mouse, keys, ReadsDevices && IsActive);
        DrawDesignerPanels();
        _ui.EndFrame();
    }

    private float _probeNumber = 2.6f;
    private string _probeText = "corridor";

    /// <summary>The first panel: only here to prove panels, text, numbers and buttons draw and take input.</summary>
    private void DrawDesignerPanels()
    {
        ImGui.SetNextWindowPos(new System.Numerics.Vector2(20f, 20f), ImGuiCond.FirstUseEver);
        ImGui.SetNextWindowSize(new System.Numerics.Vector2(360f, 220f), ImGuiCond.FirstUseEver);
        if (ImGui.Begin("SilverSight designer"))
        {
            ImGui.TextUnformatted($"Level: {_level.Def.Id}   rooms: {_level.Rooms.Count}   portals: {_level.Portals.Count}");
            ImGui.Separator();
            ImGui.InputText("Name", ref _probeText, 64);
            ImGui.InputFloat("Ceiling (m)", ref _probeNumber, 0.1f, 1f, "%.2f");
            ImGui.Button("A button");
            ImGui.SameLine();
            ImGui.TextDisabled("pointer over a panel: " + (_ui!.WantsMouse ? "yes" : "no"));
        }

        ImGui.End();
    }
}
