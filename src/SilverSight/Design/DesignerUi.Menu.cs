using ImGuiNET;
using SilverSight.Game.Design;
using SilverSight.Sim.Design;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Design;

// The menu bar: files, undo, what the plan shows, how the pointer snaps.
internal sealed partial class DesignerUi
{
    /// <summary>The menu bar. Returns its height.</summary>
    private float DrawMenu()
    {
        float height = 0f;
        LevelDocument document = editor.Document;
        if (!ImGui.BeginMainMenuBar())
        {
            return height;
        }

        height = ImGui.GetWindowSize().Y;
        if (ImGui.BeginMenu("File"))
        {
            if (ImGui.MenuItem("New level"))
            {
                Request = DesignerRequest.New;
            }

            if (ImGui.BeginMenu("Open"))
            {
                foreach (string name in files.Names())
                {
                    if (ImGui.MenuItem(name))
                    {
                        Ask(DesignerRequest.Open, name);
                    }
                }

                ImGui.Separator();
                if (ImGui.MenuItem("The rig (to look at; it can't be saved over)"))
                {
                    Request = DesignerRequest.OpenRig;
                }

                ImGui.EndMenu();
            }

            if (ImGui.MenuItem("Save", "Ctrl+S", false, document.Name is not null))
            {
                Request = DesignerRequest.Save;
            }

            if (ImGui.BeginMenu("Save as"))
            {
                ImGui.InputText("name", ref _saveAsName, LevelFiles.LongestName);
                bool usable = LevelFiles.IsName(_saveAsName);
                ImGui.TextDisabled(usable ? (files.Exists(_saveAsName) ? "replaces the level of that name" : "a new level") : "letters, digits, - and _ only");
                if (ImGui.MenuItem("Save under this name", null, false, usable))
                {
                    Ask(DesignerRequest.SaveAs, _saveAsName);
                }

                ImGui.EndMenu();
            }

            if (ImGui.MenuItem("Go back to the save before last", null, false, document.Name is not null && File.Exists(files.BackupOf(document.Name))))
            {
                Request = DesignerRequest.OpenBackup;
            }

            ImGui.Separator();
            if (ImGui.MenuItem("Close the designer"))
            {
                Request = DesignerRequest.Quit;
            }

            ImGui.EndMenu();
        }

        if (ImGui.BeginMenu("Edit"))
        {
            if (ImGui.MenuItem(document.CanUndo ? "Undo: " + document.UndoWhat : "Undo", "Ctrl+Z", false, document.CanUndo))
            {
                editor.Undo();
            }

            if (ImGui.MenuItem(document.CanRedo ? "Redo: " + document.RedoWhat : "Redo", "Ctrl+Y", false, document.CanRedo))
            {
                editor.Redo();
            }

            if (ImGui.MenuItem("Delete what is picked", "Del", false, editor.Selected is not null))
            {
                editor.DeleteSelected();
            }

            ImGui.EndMenu();
        }

        if (ImGui.BeginMenu("View"))
        {
            if (ImGui.MenuItem("Fit the plan to the level", "F"))
            {
                _fitted = false;
            }

            if (ImGui.MenuItem(SceneIsBig ? "Make the plan the big view" : "Make the 3D view the big view", "Tab"))
            {
                SceneIsBig = !SceneIsBig;
            }

            ImGui.Separator();
            DrawStoreyMenu();
            ImGui.Separator();
            bool patrols = ShowPatrols, sight = ShowSight, links = ShowLinks, route = ShowRoute;
            if (ImGui.MenuItem("Patrols", null, ref patrols))
            {
                ShowPatrols = patrols;
            }

            if (ImGui.MenuItem("What guards can see", null, ref sight))
            {
                ShowSight = sight;
            }

            if (ImGui.MenuItem("Links between devices", null, ref links))
            {
                ShowLinks = links;
            }

            if (ImGui.MenuItem("The way from the start to the pointer", null, ref route))
            {
                ShowRoute = route;
            }

            ImGui.EndMenu();
        }

        if (ImGui.BeginMenu("Snap"))
        {
            SnapSettings snap = editor.Snapping;
            bool toRooms = snap.ToRooms;
            if (ImGui.MenuItem("To corners and walls", null, ref toRooms))
            {
                editor.Snapping = snap with { ToRooms = toRooms };
            }

            foreach (float step in (ReadOnlySpan<float>)[0f, 0.05f, 0.1f, 0.25f, 0.5f, 1f])
            {
                if (ImGui.MenuItem(step == 0f ? "No grid" : $"Grid {step:0.##} m", null, snap.Grid == step))
                {
                    editor.Snapping = editor.Snapping with { Grid = step };
                }
            }

            ImGui.Separator();
            foreach (float wall in (ReadOnlySpan<float>)[0.1f, 0.2f, 0.3f, 0.5f])
            {
                if (ImGui.MenuItem($"Walls {wall:0.##} m thick", null, snap.WallThickness == wall))
                {
                    editor.Snapping = editor.Snapping with { WallThickness = wall };
                }
            }

            ImGui.EndMenu();
        }

        if (ImGui.MenuItem("Play from here  [F5]"))
        {
            AskToPlay();
        }

        ImGui.EndMainMenuBar();
        return height;
    }

    /// <summary>The floors of the level, to show one at a time: every distinct floor height, lowest first.</summary>
    private void DrawStoreyMenu()
    {
        if (ImGui.MenuItem("Every floor at once", null, editor.Storey == Storey.All))
        {
            editor.Storey = Storey.All;
        }

        float[] floors = [.. editor.Document.Level.Rooms.Select(room => MathF.Round(room.FloorY)).Distinct().Order()];
        for (int i = 0; i < floors.Length && i < 12; i++)
        {
            Storey storey = new(floors[i] - 0.5f, i + 1 < floors.Length ? floors[i + 1] - 0.5f : float.PositiveInfinity);
            if (ImGui.MenuItem($"Floors from {floors[i]:0.#} m", null, editor.Storey == storey))
            {
                editor.Storey = storey;
                editor.NewFloorY = floors[i];
            }
        }
    }
}
