using ImGuiNET;
using SilverSight.Game.Design;
using SilverSight.Sim.Design;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight.Design;

/// <summary>What the panels ask the window to do this frame: things only the window can.</summary>
internal enum DesignerRequest
{
    /// <summary>Nothing.</summary>
    None,
    /// <summary>Start a new, empty level.</summary>
    New,
    /// <summary>Open the level named in <see cref="DesignerUi.RequestName"/>.</summary>
    Open,
    /// <summary>Open the rig, to look at.</summary>
    OpenRig,
    /// <summary>Save under the document's own name.</summary>
    Save,
    /// <summary>Save under the name in <see cref="DesignerUi.RequestName"/>.</summary>
    SaveAs,
    /// <summary>Go back to the save before the last.</summary>
    OpenBackup,
    /// <summary>Play from <see cref="DesignerUi.PlayFrom"/>.</summary>
    Play,
    /// <summary>Close the designer.</summary>
    Quit,
}

/// <summary>
/// The level designer's panels (R11): a menu, a list of tools, the plan, the game's own picture of the
/// level, the properties of whatever is picked, and the list of problems. It draws what
/// <see cref="EditorState"/> says and passes the pointer to it; it decides nothing about the level itself.
/// </summary>
/// <remarks>
/// The menu bar is in <c>DesignerUi.Menu.cs</c>; the plan's drawing in <c>DesignerUi.Plan.cs</c>; the properties
/// panel in <c>DesignerUi.Properties.cs</c> (rooms, joins, crates, pads, lamps) and
/// <c>DesignerUi.Properties.Things.cs</c> (everything else).
/// </remarks>
internal sealed partial class DesignerUi(EditorState editor, LevelFiles files, IReadOnlyList<string> textureNames)
{
    private const float ToolsWidth = 226f;
    private const float SideWidth = 340f;
    private const float StatusHeight = 26f;

    /// <summary>How near the pointer must be to something in the plan to be on it, in pixels.</summary>
    private const float PickPixels = 9f;

    private static readonly (EditorTool Tool, string Label, ImGuiKey Key)[] Tools =
    [
        (EditorTool.Select, "Select and move  [V]", ImGuiKey.V),
        (EditorTool.Room, "Room  [R]", ImGuiKey.R),
        (EditorTool.Outline, "Outline  [O]", ImGuiKey.O),
        (EditorTool.Doorway, "Doorway  [D]", ImGuiKey.D),
        (EditorTool.Steps, "Steps  [T]", ImGuiKey.T),
        (EditorTool.Prop, "Crate  [C]", ImGuiKey.C),
        (EditorTool.Pad, "Pad  [P]", ImGuiKey.P),
        (EditorTool.Lamp, "Lamp  [L]", ImGuiKey.L),
        (EditorTool.Guard, "Guard  [G]", ImGuiKey.G),
        (EditorTool.Device, "Device  [E]", ImGuiKey.E),
        (EditorTool.Item, "Item  [I]", ImGuiKey.I),
        (EditorTool.Button, "Alarm button  [B]", ImGuiKey.B),
        (EditorTool.Beam, "Laser beam  [Z]", ImGuiKey.Z),
        (EditorTool.Spotlight, "Searchlight  [S]", ImGuiKey.S),
        (EditorTool.Ladder, "Ladder  [A]", ImGuiKey.A),
        (EditorTool.Patrol, "Patrol  [W]", ImGuiKey.W),
        (EditorTool.Link, "Link  [K]", ImGuiKey.K),
    ];

    private readonly string[] _textures = [.. textureNames.Order(StringComparer.Ordinal)];
    private string _saveAsName = string.Empty;
    private bool _fitted;
    private bool _pointerDown;

    /// <summary>Where the plan is looking.</summary>
    public PlanCamera Plan { get; } = new();

    /// <summary>True when the game's picture has the big panel and the plan the small one (Tab swaps them).</summary>
    public bool SceneIsBig { get; set; }

    /// <summary>What the window is asked to do this frame.</summary>
    public DesignerRequest Request { get; private set; }

    /// <summary>The name that goes with an open or a save-as request.</summary>
    public string RequestName { get; private set; } = string.Empty;

    /// <summary>Where to play from, in plan, when playing is asked for; null for where the 3D camera is.</summary>
    public N.Vector2? PlayFrom { get; private set; }

    /// <summary>True while the right button is held over the game's picture: the window flies the camera.</summary>
    public bool FlyHeld { get; private set; }

    /// <summary>A place the 3D camera should go and look at, asked for this frame; null for none.</summary>
    public N.Vector3? LookAt { get; private set; }

    /// <summary>Whether to draw guards' patrols and sight, devices' links, and the way from the start to the pointer.</summary>
    public bool ShowPatrols { get; set; } = true;

    /// <inheritdoc cref="ShowPatrols"/>
    public bool ShowSight { get; set; }

    /// <inheritdoc cref="ShowPatrols"/>
    public bool ShowLinks { get; set; } = true;

    /// <inheritdoc cref="ShowPatrols"/>
    public bool ShowRoute { get; set; }

    /// <summary>The way from the start pad to the pointer, when the window has worked one out to draw.</summary>
    public IReadOnlyList<N.Vector3> Route { get; set; } = [];

    /// <summary>The plan point the pointer is over, snapped; for the window to plan a route to.</summary>
    public N.Vector2 PointerWorld => editor.Pointer.Point;

    /// <summary>Draws every panel for one frame, and takes the pointer and keys.</summary>
    /// <param name="scene">The game's picture of the level, as a texture a panel can show.</param>
    /// <param name="sceneAspect">Its width over its height.</param>
    /// <param name="problems">What the checker has to say about the level as it stands.</param>
    public void Draw(IntPtr scene, float sceneAspect, IReadOnlyList<CheckProblem> problems)
    {
        Request = DesignerRequest.None;
        LookAt = null;
        FlyHeld = false;
        N.Vector2 display = ImGui.GetIO().DisplaySize;
        float top = DrawMenu();
        float height = display.Y - top - StatusHeight;
        float middle = MathF.Max(200f, display.X - ToolsWidth - SideWidth);

        // Tools down the left; the big view in the middle; on the right the small view, then what is picked,
        // then what is wrong.
        Panel("Tools", 0f, top, ToolsWidth, height, DrawTools);
        float smallHeight = MathF.Round(SideWidth / sceneAspect) + 34f;
        float right = ToolsWidth + middle;
        float below = height - smallHeight;
        if (SceneIsBig)
        {
            Panel("3D view", ToolsWidth, top, middle, height, () => DrawScene(scene, sceneAspect));
            Panel("Plan", right, top, SideWidth, smallHeight, () => DrawPlan(interactive: false, problems));
        }
        else
        {
            Panel("Plan", ToolsWidth, top, middle, height, () => DrawPlan(interactive: true, problems));
            Panel("3D view", right, top, SideWidth, smallHeight, () => DrawScene(scene, sceneAspect));
        }

        float propertiesHeight = MathF.Round(below * 0.74f);
        Panel("Properties", right, top + smallHeight, SideWidth, propertiesHeight, DrawProperties);
        Panel("Problems", right, top + smallHeight + propertiesHeight, SideWidth, below - propertiesHeight, () => DrawProblems(problems));
        DrawStatus(display, problems);
        Shortcuts();
    }

    /// <summary>Fits the plan to the level the next time it is drawn: after opening one.</summary>
    public void FitNextFrame() => _fitted = false;

    private static void Panel(string title, float x, float y, float width, float height, Action body)
    {
        ImGui.SetNextWindowPos(new N.Vector2(x, y), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new N.Vector2(width, MathF.Max(40f, height)), ImGuiCond.Always);
        if (ImGui.Begin(title, ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoResize | ImGuiWindowFlags.NoCollapse | ImGuiWindowFlags.NoBringToFrontOnFocus))
        {
            body();
        }

        ImGui.End();
    }

    private void DrawTools()
    {
        foreach ((EditorTool tool, string label, _) in Tools)
        {
            if (ImGui.Selectable(label, editor.Tool == tool))
            {
                editor.Use(tool);
            }
        }

        ImGui.Spacing();
        ImGui.SeparatorText("This tool");
        ImGui.PushItemWidth(118f);
        switch (editor.Tool)
        {
            case EditorTool.Room or EditorTool.Outline:
                ImGui.TextWrapped(editor.Tool == EditorTool.Room
                    ? "Drag from one corner to the opposite one."
                    : "Click round the outline. Click the first corner again, or press Enter, to close it.");
                float floor = editor.NewFloorY, high = editor.NewHeight;
                if (ImGui.InputFloat("floor (m)", ref floor, 0.1f, 1f, "%.2f"))
                {
                    editor.NewFloorY = floor;
                }

                if (ImGui.InputFloat("height (m)", ref high, 0.1f, 1f, "%.2f"))
                {
                    editor.NewHeight = MathF.Max(0.5f, high);
                }

                break;

            case EditorTool.Doorway:
                ImGui.TextWrapped("Click a wall with another room a wall's thickness behind it. Click a join between touching rooms to pick it.");
                float width = editor.DoorWidth, tall = editor.DoorHeight, sill = editor.DoorSill;
                bool door = editor.NewDoor is not null;
                if (ImGui.InputFloat("width (m)", ref width, 0.1f, 1f, "%.2f"))
                {
                    editor.DoorWidth = MathF.Max(0.3f, width);
                }

                if (ImGui.InputFloat("height (m)", ref tall, 0.1f, 1f, "%.2f"))
                {
                    editor.DoorHeight = MathF.Max(0.3f, tall);
                }

                if (ImGui.InputFloat("sill (m)", ref sill, 0.1f, 1f, "%.2f"))
                {
                    editor.DoorSill = MathF.Max(0f, sill);
                }

                if (ImGui.Checkbox("with a door", ref door))
                {
                    editor.NewDoor = door ? new DoorDef(DoorKind.Slide, "door_metal") : null;
                }

                if (editor.NewDoor is DoorDef fitted)
                {
                    bool locked = fitted.Locked;
                    if (ImGui.Checkbox("locked", ref locked))
                    {
                        editor.NewDoor = fitted with { Locked = locked };
                    }
                }

                break;

            case EditorTool.Steps:
                ImGui.TextWrapped("Drag from the foot to the top. They start at the floor height set for new rooms.");
                float tread = editor.StepTread, rise = editor.StepRise, wide = editor.StepWidth;
                if (ImGui.InputFloat("tread (m)", ref tread, 0.05f, 0.1f, "%.2f"))
                {
                    editor.StepTread = Math.Clamp(tread, 0.1f, 2f);
                }

                if (ImGui.InputFloat("rise (m)", ref rise, 0.05f, 0.1f, "%.2f"))
                {
                    editor.StepRise = Math.Clamp(rise, -0.4f, 0.4f);
                }

                if (ImGui.InputFloat("width (m)", ref wide, 0.1f, 1f, "%.2f"))
                {
                    editor.StepWidth = MathF.Max(0.6f, wide);
                }

                break;

            case EditorTool.Device:
                editor.NewDevice = Choose("kind", editor.NewDevice);
                if (editor.NewDevice == DeviceKind.CardReader)
                {
                    editor.NewCard = Choose("card", editor.NewCard);
                }

                break;

            case EditorTool.Item:
                editor.NewItem = Choose("kind", editor.NewItem);
                if (editor.NewItem == ItemKind.Card)
                {
                    editor.NewCard = Choose("card", editor.NewCard);
                }

                break;

            case EditorTool.Guard:
                editor.NewGuard = Choose("kind", editor.NewGuard);
                break;

            case EditorTool.Beam:
                ImGui.TextWrapped("Drag from one end to the other. Its height, and whether it sweeps or blinks, are set in Properties.");
                break;

            case EditorTool.Spotlight:
                ImGui.TextWrapped("Click where it hangs. Its aim and sweep are set in Properties.");
                break;

            case EditorTool.Ladder:
                ImGui.TextWrapped("Drag its width along the wall it climbs. It rises by the height below.");
                float climbs = editor.NewHeight;
                if (ImGui.InputFloat("climbs (m)", ref climbs, 0.1f, 1f, "%.2f"))
                {
                    editor.NewHeight = MathF.Max(0.5f, climbs);
                }

                break;

            case EditorTool.Patrol:
                ImGui.TextWrapped("Pick a guard first. Then click pads: each click adds one to his patrol, or takes it out.");
                break;

            case EditorTool.Link:
                ImGui.TextWrapped("Pick a breaker box, a generator or a terminal first. Then click what it switches.");
                break;

            case EditorTool.Pad:
                ImGui.TextWrapped("The first pad in a level is called 'start': that is where it begins.");
                break;

            case EditorTool.Select:
                ImGui.TextWrapped("Click to pick. Drag a corner, a wall, a room by its floor, or a thing. Escape puts a drag back.");
                break;
        }

        ImGui.PopItemWidth();
    }

    /// <summary>The game's own picture of the level. Holding the right button over it flies the camera.</summary>
    private void DrawScene(IntPtr scene, float aspect)
    {
        N.Vector2 room = ImGui.GetContentRegionAvail();
        float width = MathF.Min(room.X, room.Y * aspect);
        N.Vector2 size = new(MathF.Max(16f, width), MathF.Max(9f, width / aspect));
        if (editor.Document.Level.Rooms.Count == 0)
        {
            ImGui.TextDisabled("Nothing to show yet. Draw a room in the plan.");
            return;
        }

        ImGui.Image(scene, size);
        if (ImGui.IsItemHovered())
        {
            FlyHeld = ImGui.IsMouseDown(ImGuiMouseButton.Right);
            ImGui.SetTooltip("Hold the right button and use the mouse and W A S D to fly.");
        }
    }

    private void DrawProblems(IReadOnlyList<CheckProblem> problems)
    {
        if (problems.Count == 0)
        {
            ImGui.TextColored(new N.Vector4(0.5f, 0.9f, 0.5f, 1f), "Nothing wrong.");
            return;
        }

        for (int i = 0; i < problems.Count; i++)
        {
            CheckProblem problem = problems[i];
            N.Vector4 colour = problem.Severity == CheckSeverity.Error ? new N.Vector4(1f, 0.45f, 0.4f, 1f) : new N.Vector4(1f, 0.85f, 0.4f, 1f);
            ImGui.PushStyleColor(ImGuiCol.Text, colour);
            ImGui.PushTextWrapPos(0f);
            if (ImGui.Selectable($"{problem.Text}##problem{i}"))
            {
                // A click goes to it: picked, in the middle of the plan, and looked at in the picture.
                if (problem.Where is ThingRef thing)
                {
                    editor.Use(EditorTool.Select);
                    editor.Select(thing);
                }

                if (problem.At is N.Vector3 at)
                {
                    Plan.Centre = new N.Vector2(at.X, at.Z);
                    LookAt = at;
                }
            }

            ImGui.PopTextWrapPos();
            ImGui.PopStyleColor();
        }
    }

    private void DrawStatus(N.Vector2 display, IReadOnlyList<CheckProblem> problems)
    {
        ImGui.SetNextWindowPos(new N.Vector2(0f, display.Y - StatusHeight), ImGuiCond.Always);
        ImGui.SetNextWindowSize(new N.Vector2(display.X, StatusHeight), ImGuiCond.Always);
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new N.Vector2(8f, 4f));
        if (ImGui.Begin("##status", ImGuiWindowFlags.NoDecoration | ImGuiWindowFlags.NoMove | ImGuiWindowFlags.NoSavedSettings | ImGuiWindowFlags.NoBringToFrontOnFocus))
        {
            LevelDocument document = editor.Document;
            ImGui.TextUnformatted($"{document.Name ?? "the rig (read only)"}{(document.Dirty ? " *" : string.Empty)}");
            ImGui.SameLine(0f, 18f);
            ImGui.TextDisabled($"{editor.Pointer.Point.X,7:0.00}, {editor.Pointer.Point.Y,7:0.00}  {SnapWord(editor.Pointer.Kind)}");
            ImGui.SameLine(0f, 18f);
            int errors = problems.Count(problem => problem.Severity == CheckSeverity.Error);
            ImGui.TextDisabled(errors == 0 ? "no errors" : $"{errors} to fix");
            ImGui.SameLine(0f, 18f);
            if (document.LastRefused)
            {
                ImGui.TextColored(new N.Vector4(1f, 0.5f, 0.4f, 1f), document.LastMessage);
            }
            else
            {
                ImGui.TextUnformatted(document.LastMessage);
            }
        }

        ImGui.End();
        ImGui.PopStyleVar();
    }

    private static string SnapWord(SnapKind kind) => kind switch
    {
        SnapKind.Corner => "on a corner",
        SnapKind.Wall => "on a wall",
        SnapKind.WallGap => "a wall's thickness off",
        SnapKind.Grid => "on the grid",
        _ => string.Empty,
    };

    /// <summary>Keys that work wherever the pointer is, unless a box is being typed in.</summary>
    private void Shortcuts()
    {
        // Nor while flying: W A S D and Ctrl are the camera's then, and Ctrl+S must not save by accident.
        ImGuiIOPtr io = ImGui.GetIO();
        if (io.WantTextInput || FlyHeld)
        {
            return;
        }

        if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.Z, false))
        {
            editor.Undo();
        }
        else if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.Y, false))
        {
            editor.Redo();
        }
        else if (io.KeyCtrl && ImGui.IsKeyPressed(ImGuiKey.S, false))
        {
            Request = editor.Document.Name is null ? Request : DesignerRequest.Save;
        }
        else if (ImGui.IsKeyPressed(ImGuiKey.Delete, false))
        {
            editor.DeleteSelected();
        }
        else if (ImGui.IsKeyPressed(ImGuiKey.Escape, false))
        {
            editor.Cancel();
        }
        else if (ImGui.IsKeyPressed(ImGuiKey.Enter, false))
        {
            editor.Confirm();
        }
        else if (ImGui.IsKeyPressed(ImGuiKey.Tab, false))
        {
            SceneIsBig = !SceneIsBig;
        }
        else if (ImGui.IsKeyPressed(ImGuiKey.F5, false))
        {
            AskToPlay();
        }
        else if (ImGui.IsKeyPressed(ImGuiKey.F, false) && !FlyHeld)
        {
            _fitted = false;
        }
        else if (!io.KeyCtrl && !FlyHeld)
        {
            // Tool keys, but not while flying: W, A, S and D are the camera's then.
            foreach ((EditorTool tool, _, ImGuiKey key) in Tools)
            {
                if (ImGui.IsKeyPressed(key, false))
                {
                    editor.Use(tool);
                }
            }
        }
    }

    private void Ask(DesignerRequest request, string name)
    {
        Request = request;
        RequestName = name;
    }

    private void AskToPlay()
    {
        Request = DesignerRequest.Play;
        PlayFrom = _pointerOverPlan ? editor.Pointer.Point : null;
    }

    /// <summary>A drop-down of every value of an enum. Returns the one chosen.</summary>
    private static T Choose<T>(string label, T current)
        where T : struct, Enum
    {
        T chosen = current;
        if (ImGui.BeginCombo(label, current.ToString()))
        {
            foreach (T value in Enum.GetValues<T>())
            {
                if (ImGui.Selectable(value.ToString(), EqualityComparer<T>.Default.Equals(value, current)))
                {
                    chosen = value;
                }
            }

            ImGui.EndCombo();
        }

        return chosen;
    }
}
