using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using SilverSight.Design;
using SilverSight.Engine.Ui;
using SilverSight.Game.Design;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight;

// The level designer's place in the window (R11): Dear ImGui panels, with the game's own picture of the level
// in one of them, rebuilt whenever the level changes. What a click does is EditorState's; what the panels
// look like is DesignerUi's; this file only joins them to the window, the files and the sim.
public sealed partial class GameHost
{
    /// <summary>How much bigger than Dear ImGui's own size the panels are drawn: its font is small on a 720-line window.</summary>
    private const float UiScale = 1.25f;

    /// <summary>While something is being dragged, the 3D picture is rebuilt no more often than this, in seconds.</summary>
    private const float DragRebuildSeconds = 0.15f;

    /// <summary>A level with a name and unsaved changes is copied to its autosave file this often, in seconds.</summary>
    private const float AutosaveSeconds = 60f;

    /// <summary>The walker a route on the plan is planned for: a guard's build.</summary>
    private static readonly BodyShape RouteWalker = new(0.3f, 1.8f, 0.35f);

    private ImGuiLayer? _ui;
    private EditorState? _editor;
    private DesignerUi? _designer;
    private LevelFiles? _levelFiles;
    private List<CheckProblem> _checkProblems = [];
    private readonly List<N.Vector3> _routeShown = [];
    private readonly RoutePath _routePath = new();
    private RoutePlanner? _routePlanner;
    private Texture2D? _sceneTexture;
    private IntPtr _sceneId;
    private int _shownRevision = -1;
    private bool _shownSomething;
    private float _rebuildWait;
    private float _autosaveWait;
    private bool _playTesting;
    private bool _flying;
    private MouseState _flyMouse;
    private bool _closeAsked;
    private bool _cameraPlaced;

    /// <summary>True while the designer is up: the sim stands still and the mouse is free.</summary>
    private bool Editing => _options.Edit && !_playTesting;

    /// <summary>Creates the designer, once the graphics device exists, and opens the level the command line named.</summary>
    private void StartDesigner()
    {
        if (!_options.Edit || _textures is null)
        {
            return;
        }

        // Opened a second time in one sitting (from the menu), the panels are already there: only the level changes.
        _levelFiles ??= LevelFiles.Default();
        if (_ui is not null && _editor is not null && _designer is not null)
        {
            _editor.Open(FirstDocument(_levelFiles));
            _designer.FitNextFrame();
            _shownSomething = false;
            _cameraPlaced = false;
        }
        else
        {
            _ui = new ImGuiLayer(GraphicsDevice, Window, UiScale);
            _editor = new EditorState(FirstDocument(_levelFiles));
            _designer = new DesignerUi(_editor, _levelFiles, [.. _textures.Names]);
        }
        if (_options.Tool is string tool)
        {
            if (Enum.TryParse(tool, ignoreCase: true, out EditorTool named))
            {
                _editor.Use(named);
            }
            else
            {
                Console.WriteLine($"There is no designer tool '{tool}'.");
            }
        }
        if (!_toggles.FlyCamera)
        {
            _toggles.ToggleFlyCamera();
        }

        // The debug overlay's lines would sit under the panels.
        if (_toggles.OverlayVisible)
        {
            _toggles.ToggleOverlay();
        }

        Window.Title = "SilverSight designer";
    }

    /// <summary>The level to open first: the one named, a new one of that name, or the rig to look at.</summary>
    private LevelDocument FirstDocument(LevelFiles files)
    {
        string? name = _options.EditName;
        if (name is null)
        {
            return new LevelDocument(_level.Def, null);
        }

        // No name at all: a new level, to be named when it is first saved.
        if (name.Length == 0)
        {
            LevelDocument fresh = new(LevelEdit.Empty("untitled"), null);
            fresh.Say("A new level. Draw a room; give it a name with File, Save as.");
            return fresh;
        }

        if (!LevelFiles.IsName(name))
        {
            LevelDocument unnamed = new(LevelEdit.Empty("untitled"), null);
            unnamed.Say($"'{name}' can't be a level's name: letters, digits, - and _ only.", refused: true);
            return unnamed;
        }

        return files.Exists(name) ? OpenNamed(files, name) : new LevelDocument(LevelEdit.Empty(name), name);
    }

    /// <summary>Opens a saved level. If its autosave is newer, that is opened over it, as a change that can be undone.</summary>
    private static LevelDocument OpenNamed(LevelFiles files, string name)
    {
        List<string> problems = [];
        if (files.Load(name, problems) is not LevelDef level)
        {
            LevelDocument empty = new(LevelEdit.Empty(name), null);
            empty.Say($"Couldn't open '{name}': {string.Join(" ", problems)}", refused: true);
            return empty;
        }

        LevelDocument document = new(level, name);
        if (files.HasNewerAutosave(name) && files.LoadAutosave(name, problems) is LevelDef newer)
        {
            document.Preview(newer);
            document.CommitPreview("Recover autosave");
            document.Say("Opened the autosave, which is newer than the save. Undo goes back to the save.");
        }

        return document;
    }

    /// <summary>One frame of the designer in place of the game: the camera may fly; nothing else moves.</summary>
    private void UpdateDesigner(float frameSeconds, double elapsedSeconds)
    {
        if (_editor is null || _designer is null)
        {
            return;
        }

        // Flying starts with the right button held over the picture and lasts until it is let go.
        bool rightDown = _devices.Mouse.RightButton == ButtonState.Pressed;
        if (!_flying && _designer.FlyHeld && rightDown && ReadsDevices)
        {
            _flying = true;
            _flyMouse = _devices.Mouse;
        }
        else if (_flying && !rightDown)
        {
            _flying = false;
        }

        _stepsThisFrame = _clock.Advance(elapsedSeconds);
        if (_flying)
        {
            _reader.AddFrame(_devices.MouseDelta, _devices.Pad.ThumbSticks.Right, 0, frameSeconds);
            for (int i = 0; i < _stepsThisFrame; i++)
            {
                _spectator.Step(_reader.TakeCommand(_devices.Keyboard, _devices.Mouse, _devices.Pad), (float)_clock.StepSeconds);
            }

            _sceneClock.ForceRefresh();
        }

        RefreshDesignedLevel(frameSeconds);
        Autosave(frameSeconds);

        // A smoke run asked to play: what F5 does, with no key pressed.
        if (!ReadsDevices && _options.EditPlay is not null && _framesDrawn == SmokePlayAtFrame && !_smokePlayed)
        {
            _smokePlayed = true;
            StartPlayTest();
        }
    }

    private const int SmokePlayAtFrame = 8, SmokeBackAtFrame = 18;
    private bool _smokePlayed;

    /// <summary>Rebuilds the game's picture of the level when the level has changed.</summary>
    private void RefreshDesignedLevel(float frameSeconds)
    {
        LevelDocument document = _editor!.Document;
        _rebuildWait -= frameSeconds;
        if (document.Revision == _shownRevision && _shownSomething || (document.Previewing && _rebuildWait > 0f))
        {
            return;
        }

        _shownRevision = document.Revision;
        _shownSomething = true;
        _rebuildWait = DragRebuildSeconds;
        LevelDef def = document.Level;
        _checkProblems = LevelCheck.Problems(def);
        _routePlanner = null;
        if (def.Rooms.Count == 0)
        {
            return;
        }

        // Half-made levels are the usual case here, so nothing a level can do may bring the designer down.
        try
        {
            Level level = Level.Build(def);
            GameSim sim = new(level, StandingPlace(def, out float yaw), yaw, difficulty: Difficulty.Find(_options.Difficulty));
            sim.Guards.Frozen = true;
            _level = level;
            UseSim(sim);
            if (!_cameraPlaced)
            {
                // The first time a level has something to show, the camera goes to it.
                // It stands at the start and looks at the middle of the level.
                _cameraPlaced = true;
                N.Vector2 low = new(float.MaxValue), high = new(float.MinValue);
                foreach (RoomDef room in def.Rooms)
                {
                    foreach (N.Vector2 corner in room.Outline)
                    {
                        low = N.Vector2.Min(low, corner);
                        high = N.Vector2.Max(high, corner);
                    }
                }

                N.Vector3 eye = sim.Player.Position + N.Vector3.UnitY * 1.6f;
                N.Vector2 toward = (low + high) / 2f - new N.Vector2(eye.X, eye.Z);
                _spectator = new Spectator(eye, toward.LengthSquared() > 0.01f ? MathF.Atan2(-toward.X, -toward.Y) : sim.Player.Yaw, -0.08f);
                _spectatorRoom = -1;
                _sceneClock.ForceRefresh();
            }
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException or NullReferenceException)
        {
            document.Say($"The 3D view couldn't be built: {error.Message}", refused: true);
        }
    }

    /// <summary>Where a level's start is: its start pad, or failing that the middle of its first room.</summary>
    private static N.Vector3 StandingPlace(LevelDef def, out float yaw)
    {
        if (def.Pads.FirstOrDefault(pad => pad.Id == LevelCheck.StartPad) is PadDef start)
        {
            yaw = MathHelper.ToRadians(start.YawDegrees);
            return start.Position;
        }

        yaw = 0f;
        RoomDef room = def.Rooms[0];
        N.Vector2 middle = N.Vector2.Zero;
        foreach (N.Vector2 corner in room.Outline)
        {
            middle += corner / room.Outline.Length;
        }

        return new N.Vector3(middle.X, room.FloorY + N.Vector2.Dot(room.FloorGradient, middle - room.FloorAnchor), middle.Y);
    }

    /// <summary>Puts the 3D camera a little back from a place and above it, looking at it.</summary>
    private void LookAt(N.Vector3 place)
    {
        // From whichever side leaves the camera inside the level; failing all four, from straight above.
        N.Vector3 eye = place + new N.Vector3(0f, 2.4f, 0.4f);
        foreach (N.Vector3 back in (ReadOnlySpan<N.Vector3>)[new(0f, 1.6f, 3.5f), new(3.5f, 1.6f, 0f), new(0f, 1.6f, -3.5f), new(-3.5f, 1.6f, 0f), new(0f, 1.4f, 1.8f), new(0f, 1.4f, -1.8f)])
        {
            if (_level.FindRoom(place + back) >= 0)
            {
                eye = place + back;
                break;
            }
        }

        N.Vector3 toward = place + N.Vector3.UnitY * 0.9f - eye;
        float yaw = MathF.Atan2(-toward.X, -toward.Z);
        float pitch = MathF.Atan2(toward.Y, MathF.Sqrt(toward.X * toward.X + toward.Z * toward.Z));
        _spectator = new Spectator(eye, yaw, pitch);
        _spectatorRoom = -1;
        _sceneClock.ForceRefresh();
    }

    private void Autosave(float frameSeconds)
    {
        LevelDocument document = _editor!.Document;
        _autosaveWait += frameSeconds;
        if (_autosaveWait < AutosaveSeconds || document.Previewing || !ReadsDevices)
        {
            return;
        }

        _autosaveWait = 0f;
        if (document.Dirty && document.Name is string name && !_levelFiles!.Autosave(name, document.Level, out string problem))
        {
            document.Say($"Autosave failed: {problem}", refused: true);
        }
    }

    /// <summary>Draws the designer in place of the game's picture: the panels, with that picture in one of them.</summary>
    private void DrawDesigner(float frameSeconds)
    {
        if (_ui is null || _designer is null || _editor is null || _target is null)
        {
            return;
        }

        GraphicsDevice.Clear(new Color(16, 18, 22));

        // The picture is a new texture whenever its size changes; the panels are told when it does.
        if (!ReferenceEquals(_sceneTexture, _target.Picture))
        {
            if (_sceneTexture is not null)
            {
                _ui.Unbind(_sceneId);
            }

            _sceneTexture = _target.Picture;
            _sceneId = _ui.Bind(_sceneTexture);
        }

        // A smoke run reads no devices: the panels are drawn as they stand, with no pointer. While the camera
        // flies the pointer is held for the camera, and the panels see it where it was when flying began.
        MouseState mouse = !ReadsDevices ? PretendPointer() : _flying ? _flyMouse : _devices.Mouse;
        KeyboardState keys = ReadsDevices ? _devices.Keyboard : default;
        _ui.BeginFrame(frameSeconds, mouse, keys, (ReadsDevices && IsActive) || _options.Pointer is not null);
        if (_designer.ShowRoute)
        {
            PlanRouteToPointer();
        }

        _designer.Draw(_sceneId, _target.Aspect, _checkProblems);
        _ui.EndFrame();
        if (_designer.LookAt is N.Vector3 place)
        {
            LookAt(place);
        }

        Answer(_designer.Request);
    }

    /// <summary>
    /// A smoke run's pointer, if the command line asked for one: at rest for a few frames, then pressed, then
    /// dragged, and still held when the picture is taken.
    /// </summary>
    private MouseState PretendPointer()
    {
        if (_options.Pointer is not (int fromX, int fromY, int toX, int toY))
        {
            return default;
        }

        const int PressAt = 6, ArriveAt = 20;
        float along = Math.Clamp((_framesDrawn - PressAt - 2) / (float)(ArriveAt - PressAt - 2), 0f, 1f);
        int x = (int)MathF.Round(fromX + (toX - fromX) * along), y = (int)MathF.Round(fromY + (toY - fromY) * along);
        ButtonState left = _framesDrawn >= PressAt ? ButtonState.Pressed : ButtonState.Released;
        return new MouseState(x, y, 0, left, ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
    }

    /// <summary>The way a guard would walk from the start pad to the pointer, for the plan to draw.</summary>
    private void PlanRouteToPointer()
    {
        _routeShown.Clear();
        _designer!.Route = _routeShown;
        if (_level.Def.Pads.FirstOrDefault(pad => pad.Id == LevelCheck.StartPad) is not PadDef start || !ReferenceEquals(_level.Def, _editor!.Document.Level))
        {
            return;
        }

        N.Vector2 pointer = _designer.PointerWorld;
        if (PlanPick.FloorAt(_level.Def, pointer, _editor.Storey) is not (string roomId, float floor, _))
        {
            return;
        }

        _routePlanner ??= new RoutePlanner(_level, RouteWalker);
        N.Vector3 to = new(pointer.X, floor, pointer.Y);
        if (_routePlanner.Plan(start.Position, _level.FindRoom(start.Position), to, LevelEdit.RoomIndex(_level.Def, roomId), _routePath))
        {
            _routeShown.Add(start.Position);
            for (int i = 0; i < _routePath.Count; i++)
            {
                _routeShown.Add(_routePath.Point(i));
            }
        }
    }
}
