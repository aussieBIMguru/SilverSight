using SilverSight.Design;
using SilverSight.Game.Design;
using SilverSight.Sim;
using SilverSight.Sim.Core;
using SilverSight.Sim.Design;
using SilverSight.Sim.Player;
using SilverSight.Sim.Weapons;
using SilverSight.Sim.World;
using N = System.Numerics;

namespace SilverSight;

// What the designer's panels ask the window for: new, open, save, the backup, playing the level and coming back.
public sealed partial class GameHost
{
    /// <summary>Does what the panels asked for this frame.</summary>
    private void Answer(DesignerRequest request)
    {
        if (request == DesignerRequest.None || _editor is null || _designer is null || _levelFiles is null)
        {
            return;
        }

        LevelDocument document = _editor.Document;
        if (request != DesignerRequest.Quit)
        {
            _closeAsked = false;
        }

        switch (request)
        {
            case DesignerRequest.New:
                OpenDocument(new LevelDocument(LevelEdit.Empty("untitled"), null), "A new level. Give it a name with File, Save as.");
                break;

            case DesignerRequest.Open:
                OpenDocument(OpenNamed(_levelFiles, _designer.RequestName), null);
                break;

            case DesignerRequest.OpenRig:
                List<string> rigProblems = [];
                OpenDocument(new LevelDocument(Game.Bays.BuildRig("all", _time, -1, rigProblems).Def, null), "The rig. Save as gives you a copy of your own.");
                break;

            case DesignerRequest.Save when document.Name is string name:
                SaveAs(name);
                break;

            case DesignerRequest.SaveAs:
                SaveAs(_designer.RequestName);
                break;

            case DesignerRequest.OpenBackup when document.Name is string name:
                List<string> problems = [];
                if (_levelFiles.LoadBackup(name, problems) is LevelDef backup)
                {
                    // As a change, so undo comes back from it.
                    document.Preview(backup);
                    document.CommitPreview("Go back to the save before last");
                }
                else
                {
                    document.Say($"Couldn't open the backup: {string.Join(" ", problems)}", refused: true);
                }

                break;

            case DesignerRequest.Play:
                StartPlayTest();
                break;

            case DesignerRequest.Quit:
                if (document.Dirty && document.Name is string named)
                {
                    _levelFiles.Autosave(named, document.Level, out _);
                    LeaveTheDesigner();
                }
                else if (document.Dirty && !_closeAsked)
                {
                    _closeAsked = true;
                    document.Say("This level has never been saved. Close again to lose it, or use File, Save as.", refused: true);
                }
                else
                {
                    LeaveTheDesigner();
                }

                break;
        }
    }

    private void OpenDocument(LevelDocument document, string? say)
    {
        _editor!.Open(document);
        _designer!.FitNextFrame();
        _shownSomething = false;
        _cameraPlaced = false;
        _autosaveWait = 0f;
        if (say is not null)
        {
            document.Say(say);
        }
    }

    private void SaveAs(string name)
    {
        LevelDocument document = _editor!.Document;
        LevelDef level = document.Level.Id == name ? document.Level : document.Level with { Id = name };
        if (!ReferenceEquals(level, document.Level))
        {
            // The level carries its own name; a copy under a new name is a change like any other.
            document.Preview(level);
            document.CommitPreview("Rename level");
        }

        if (_levelFiles!.Save(name, document.Level, out string problem))
        {
            document.MarkSaved(name);
            document.Say($"Saved '{name}'.");
        }
        else
        {
            document.Say($"Not saved: {problem}", refused: true);
        }
    }

    /// <summary>Plays the level as it stands: from the pointer if it is over the plan, else from the start pad.</summary>
    private void StartPlayTest()
    {
        LevelDocument document = _editor!.Document;
        LevelDef def = document.Level;
        if (!LevelCheck.Playable(def))
        {
            document.Say("It can't be played until the errors in the Problems list are fixed.", refused: true);
            return;
        }

        try
        {
            Level level = Level.Build(def);
            N.Vector3 from = StandingPlace(def, out float yaw);
            if (_designer!.PlayFrom is N.Vector2 point && PlanPick.FloorAt(def, point, _editor.Storey) is (_, float floor, _))
            {
                from = new N.Vector3(point.X, floor, point.Y);
            }

            _level = level;
            UseSim(new GameSim(level, from, yaw, loadout: Arsenal.Everything, difficulty: Difficulty.Find(_options.Difficulty)));
            _playTesting = true;
            _flying = false;
            _paused = false;
            if (_toggles.FlyCamera)
            {
                _toggles.ToggleFlyCamera();
            }
        }
        catch (Exception error) when (error is InvalidOperationException or ArgumentException or IndexOutOfRangeException or KeyNotFoundException or NullReferenceException)
        {
            document.Say($"It couldn't be played: {error.Message}", refused: true);
        }
    }

    /// <summary>Escape while playing a level from the designer: back to the designer, with the level as it was left.</summary>
    private void StopPlayTest()
    {
        _playTesting = false;
        _paused = false;
        _shownSomething = false;
        if (!_toggles.FlyCamera)
        {
            _toggles.ToggleFlyCamera();
        }

        _spectator = new Spectator(_sim.Player.Eye, _sim.Player.Yaw, _sim.Player.Pitch);
        _spectatorRoom = -1;
        _editor?.Document.Say("Back from playing. Nothing that happened there changed the level.");
    }
}
