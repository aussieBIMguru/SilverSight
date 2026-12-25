using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using SilverSight.Engine.Rendering;
using SilverSight.Game.Audio;
using SilverSight.Game.Debug;
using SilverSight.Game.Design;
using SilverSight.Game.Hud;
using SilverSight.Game.Screens;
using SilverSight.Sim.Core;
using SilverSight.Sim.Levels;
using SilverSight.Sim.Missions;
using SilverSight.Sim.Player;

namespace SilverSight;

// The front end in the window (R14 P0): the flow's screens drawn as plain placeholders, its keys, the
// missions it starts and how each ends, and the designer opened from its drawer.
public sealed partial class GameHost
{
    /// <summary>A blast this recently before dying is what the casualty form blames. Seconds.</summary>
    private const double BlastBlameSeconds = 0.6;

    private ScreenFlow? _flow;
    private bool _flowOwnsTheMission;
    private bool _designerFromTheMenu;
    private int _explosionsSeen;
    private double _lastBlastAt = double.MinValue;

    /// <summary>True while a screen of the front end has the picture: the sim stands still and the mouse is free.</summary>
    private bool FlowHasThePicture => _flow is { HasThePicture: true } && !_options.Edit;

    /// <summary>
    /// Whether the game opens on the front end. It does unless it was asked for something that goes
    /// straight in: a bay, a level, the designer, a picture of the game, a measurement.
    /// </summary>
    private static bool OpensOnTheFrontEnd(LaunchOptions options) =>
        options.Screen is not null
        || (!options.Edit && !options.HudDemo && !options.Paused && options.Bay is null && options.LevelName is null
            && options.SmokePath is null && options.BenchPath is null && options.View is null);

    /// <summary>Makes the flow and shows it. In a smoke run the save files are a scratch set in the temp folder.</summary>
    private void OpenTheFrontEnd()
    {
        _flow = new ScreenFlow(ReadsDevices ? FileCabinet.Default() : ScratchCabinet(), LevelFiles.Default())
        {
            // --ending: what the player is pretended to have done, for a picture or to try a version out.
            EndingPretend = _options.Ending,
        };
        if (_options.Screen is string screen && !_flow.JumpTo(screen, _options.Bay))
        {
            Console.WriteLine($"There is no screen '{screen}': credits, spy, title, files, clearance, cases, dossier, story, death, report, ending, ending.escape, ending.office, ending.room or ending.credits.");
        }
        else if (_options.NoIntro)
        {
            _flow.SkipIntro();
        }

        // --time moves a sequence on, so a picture can catch any moment of it.
        _flow.Advance(_options.Screen is not null ? _options.StartSeconds : 0f);
        ShowTheMenus(fromAMission: false);

        // A picture of the report can catch the wipe that brings it in: --screen report --time 0.2.
        if (_flow.Screen == FlowScreen.Report && _options.StartSeconds > 0f)
        {
            StartTheWipe("CASE CLOSED", Paper.StampRed);
            _wipeClock = _options.StartSeconds;
        }
    }

    private static FileCabinet ScratchCabinet()
    {
        string scratch = Path.Combine(Path.GetTempPath(), "silversight-smoke-files");
        try
        {
            if (Directory.Exists(scratch))
            {
                Directory.Delete(scratch, recursive: true);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            Console.WriteLine($"Couldn't clear the scratch save files: {error.Message}");
        }

        return new FileCabinet(scratch);
    }

    /// <summary>Puts a still view behind the menus: where the player stood if a mission was just left; else a wide view of the rig.</summary>
    private void ShowTheMenus(bool fromAMission)
    {
        _paused = false;
        _flowOwnsTheMission = false;
        // The place's own sound and its theme stay in the place.
        _sounds?.Hush();
        if (fromAMission)
        {
            _spectator = new Spectator(_sim.Player.Eye, _sim.Player.Yaw, 0f);
        }
        else
        {
            BenchView view = BenchRun.RigViews[0];
            _spectator = new Spectator(view.Eye, MathHelper.ToRadians(view.YawDegrees), MathHelper.ToRadians(view.PitchDegrees));
        }

        _spectatorRoom = -1;
        if (!_toggles.FlyCamera)
        {
            _toggles.ToggleFlyCamera();
        }

        if (_toggles.OverlayVisible)
        {
            _toggles.ToggleOverlay();
        }

        _sceneClock.ForceRefresh();
    }

    /// <summary>The key freshly pressed this frame, as the flow knows keys; null if none.</summary>
    private FlowKey? FlowKeyPressed()
    {
        if (!ReadsDevices)
        {
            return null;
        }

        if (_devices.WasKeyPressed(Keys.Up) || _devices.WasKeyPressed(Keys.W) || PadPressed(Buttons.DPadUp))
        {
            return FlowKey.Up;
        }

        if (_devices.WasKeyPressed(Keys.Down) || _devices.WasKeyPressed(Keys.S) || PadPressed(Buttons.DPadDown))
        {
            return FlowKey.Down;
        }

        if (_devices.WasKeyPressed(Keys.Left) || _devices.WasKeyPressed(Keys.A) || PadPressed(Buttons.DPadLeft))
        {
            return FlowKey.Left;
        }

        if (_devices.WasKeyPressed(Keys.Right) || _devices.WasKeyPressed(Keys.D) || PadPressed(Buttons.DPadRight))
        {
            return FlowKey.Right;
        }

        if (_devices.WasKeyPressed(Keys.Enter) || _devices.WasKeyPressed(Keys.Space) || PadPressed(Buttons.A))
        {
            return FlowKey.Confirm;
        }

        if (_devices.WasKeyPressed(Keys.Escape) || PadPressed(Buttons.B))
        {
            return FlowKey.Back;
        }

        // Start on a keyboard is Tab (R14, Claude's default).
        if (_devices.WasKeyPressed(Keys.Tab) || PadPressed(Buttons.Start))
        {
            return FlowKey.Start;
        }

        bool anyKey = _devices.Keyboard.GetPressedKeyCount() > 0 && _devices.PreviousKeyboard.GetPressedKeyCount() == 0;
        bool click = _devices.Mouse.LeftButton == ButtonState.Pressed && _previousMouse.LeftButton == ButtonState.Released;
        return anyKey || click ? FlowKey.Other : null;
    }

    /// <summary>One frame of a front-end screen: a key, and whatever it asks for.</summary>
    private void StepTheFlow()
    {
        if (_flow is null || FlowKeyPressed() is not FlowKey key)
        {
            return;
        }

        bool wasInAMission = _flow.Screen is FlowScreen.Casualty or FlowScreen.Report;
        FlowScreen before = _flow.Screen;
        int pickBefore = _flow.Picked, spreadBefore = _flow.Spread;
        bool shredding = before == FlowScreen.Shred && _flow.Shredding >= 0 && pickBefore == 1 && key == FlowKey.Confirm;
        FlowRequest request = _flow.Press(key);
        if (FlowSounds.ForPress(before, pickBefore, spreadBefore, key, shredding, _flow) is string sound)
        {
            _sounds?.Ui(sound);
        }

        switch (request.Action)
        {
            case FlowAction.Quit:
                Exit();
                break;

            case FlowAction.StartMission when request.Case is CaseEntry entry:
                StartFlowMission(entry, request.Difficulty);
                break;

            case FlowAction.OpenDesigner:
                OpenTheDesignerFromTheMenu(request.Level);
                break;

            default:
                // Left the casualty form or the report for the desk: the mission's view gives way to the menus'.
                if (wasInAMission && _flow.Screen is not (FlowScreen.Casualty or FlowScreen.Report or FlowScreen.Mission))
                {
                    ShowTheMenus(fromAMission: true);
                }

                break;
        }
    }

    /// <summary>Starts the case chosen: the rig's whole-rig bay, or a designer level by name. Straight in, no loading screen.</summary>
    private void StartFlowMission(CaseEntry entry, string difficulty)
    {
        _options = _options with
        {
            // The last mission is started with whatever help the story's choices earned.
            Bay = (_flow is null ? null : StoryChoices.BayFor(entry, _flow.File)) ?? Cases.BayOf(entry),
            LevelName = entry.Source == CaseSource.Custom ? entry.Level : null,
            Difficulty = difficulty,
        };
        _pauseMenu.Show(Difficulty.Find(difficulty).Name, _time == RigTime.Night);
        if (_toggles.FlyCamera)
        {
            _toggles.ToggleFlyCamera();
        }

        RestartBay();
        _paused = false;
        _flowOwnsTheMission = true;
        _explosionsSeen = _sim.Explosions;
        _lastBlastAt = double.MinValue;
    }

    /// <summary>
    /// While the flow's mission is being played: tells the flow when it is completed or the player dies,
    /// and passes it the key that hurries the casualty form.
    /// </summary>
    private void WatchTheFlowsMission()
    {
        if (_flow is null || !_flowOwnsTheMission)
        {
            return;
        }

        if (_sim.Explosions != _explosionsSeen)
        {
            _explosionsSeen = _sim.Explosions;
            _lastBlastAt = _sim.Seconds;
        }

        Mission mission = _sim.Mission;
        if (_flow.Screen == FlowScreen.Mission && mission.Outcome == MissionOutcome.Complete)
        {
            _flow.Completed(mission.Stats.Seconds, MissionReport.Lines(_sim), Badges.Earned(_sim.Level.Def, mission), [.. _sim.Devices.Quest], StoryChoices.Made(_sim));
            StartTheWipe("CASE CLOSED", Paper.StampRed);
        }
        else if (_flow.Screen == FlowScreen.Mission && _sim.PlayerDead)
        {
            int done = 0;
            for (int i = 0; i < mission.Objectives.Count; i++)
            {
                done += mission.StateOf(i) == ObjectiveState.Done ? 1 : 0;
            }

            string cause = _sim.Seconds - _lastBlastAt < BlastBlameSeconds ? "BLAST" : "GUNFIRE";
            _flow.Died(cause, mission.Stats.Seconds, done, mission.Objectives.Count);
        }
        else if (_flow.Screen == FlowScreen.Casualty && !_flow.FormIsUp && FlowKeyPressed() is FlowKey key)
        {
            // The view is still the mission's, falling. Any key after the first half second brings the form up.
            _flow.Press(key);
        }
    }

    /// <summary>Gives the mission up from the pause menu: asked twice, then back to the cases, stamped withdrawn.</summary>
    private void AbandonTheCase()
    {
        if (!_pauseMenu.AbandonAsked)
        {
            _pauseMenu.AskAbandon(true);
            _wrist.Write(_sim);
            return;
        }

        _pauseMenu.AskAbandon(false);
        if (_flow is null || !_flowOwnsTheMission)
        {
            // Started straight into a bay, with no file open: there are no cases to go back to. The title.
            _flow ??= new ScreenFlow(FileCabinet.Default(), LevelFiles.Default());
            _flow.JumpTo("title");
        }
        else
        {
            _flow.Abandon(_sim.Mission.Stats.Seconds);
            StartTheWipe("WITHDRAWN", Paper.StampBlue);
        }

        ShowTheMenus(fromAMission: true);
    }

    /// <summary>Opens the level designer from the drawer: on a level by name, a new one (empty name), or the rig (null).</summary>
    private void OpenTheDesignerFromTheMenu(string? level)
    {
        // The rig to look at is the whole rig, as built for nobody's bay in particular.
        if (level is null)
        {
            _options = _options with { Bay = null, LevelName = null };
            _level = BuildRig();
        }

        _options = _options with { Edit = true, EditName = level };
        _designerFromTheMenu = true;
        _playTesting = false;
        StartDesigner();
    }

    /// <summary>Closes the designer: back to the drawer if that is where it was opened from; else the game closes, as before.</summary>
    private void LeaveTheDesigner()
    {
        if (!_designerFromTheMenu || _flow is null)
        {
            Exit();
            return;
        }

        _designerFromTheMenu = false;
        _options = _options with { Edit = false, EditName = null };
        _flying = false;
        Window.Title = "SilverSight";
        _flow.DesignerClosed();
        ShowTheMenus(fromAMission: true);
    }

    /// <summary>For <c>--blast</c>: the frame it goes off at, and how far ahead of the camera, in metres.</summary>
    private const int BlastAtFrame = 12;

    /// <inheritdoc cref="BlastAtFrame"/>
    private const float BlastAhead = 2.6f;

    private bool _blastDone;
    private float _wipeClock = -1f;
    private string _wipeStamp = string.Empty;
    private Color _wipeInk;
    private bool _wipeStamped;

    /// <summary>Begins the wipe that ends a mission: a folder shutting over the last view, and a stamp on it.</summary>
    private void StartTheWipe(string stamp, Color ink)
    {
        _wipeClock = 0f;
        _wipeStamp = stamp;
        _wipeInk = ink;
        _wipeStamped = false;
        _sounds?.Ui(Sounds.Drawer);
    }

    /// <summary>Draws the wipe over whatever is up, while one is running.</summary>
    private void DrawTheWipe()
    {
        if (_wipeClock >= 0f && _hudCanvas is HudCanvas canvas)
        {
            PaperScreens.DrawWipe(canvas, _wipeStamp, _wipeInk, _wipeClock, _target?.Picture);
        }
    }
    private readonly List<string> _flowSounds = [];
    private FlowScreen? _heardScreen;
    private float _heardClock;

    /// <summary>
    /// Once a frame: the front end's music and the noises that belong to a moment of it. The theme starts
    /// with the credits and stops at the title, which lands on its chord; the desk has its loop; a slide, a
    /// shutter, the shot, the bars and a stamp each sound when the clock passes them.
    /// </summary>
    private void HearTheFlow(float frameSeconds)
    {
        // What the player has set holds everywhere, from the moment it is switched.
        ApplySettings();
        if (_sounds is null)
        {
            return;
        }

        // A wipe runs on its own clock, with the stamp's thud when it lands.
        if (_wipeClock >= 0f)
        {
            _wipeClock += frameSeconds;
            if (!_wipeStamped && _wipeClock >= PaperScreens.WipeStampAt)
            {
                _wipeStamped = true;
                _sounds.Ui(Sounds.Stamp);
            }

            if (_wipeClock >= PaperScreens.WipeSeconds || _flow is { Screen: FlowScreen.Mission })
            {
                _wipeClock = -1f;
            }
        }

        // The designer is quiet: no theme under it while a level is being drawn.
        if (Editing)
        {
            _sounds.LevelMusic(false);
        }

        if (_flow is null)
        {
            _sounds.Desk(false, frameSeconds);
            return;
        }

        FlowScreen screen = _flow.Screen;
        bool arrived = _heardScreen != screen;
        if (arrived)
        {
            if (screen is FlowScreen.Credits or FlowScreen.EndCredits)
            {
                // The closing credits play the theme the opening has, and land on the same chord (R36).
                _sounds.Intro(playing: true);
            }
            else if (screen == FlowScreen.Title)
            {
                _sounds.Intro(playing: false);
                _sounds.Ui(Music.TitleChord);
            }
            else if (screen != FlowScreen.Spy)
            {
                _sounds.Intro(playing: false);
            }
        }

        _flowSounds.Clear();
        FlowSounds.Passed(screen, arrived ? -1f : _heardClock, _flow.Clock, _flowSounds);
        foreach (string sound in _flowSounds)
        {
            _sounds.Ui(sound);
        }

        // The closing credits land on the title's chord as the name comes up, as the opening does (R36).
        const float nameAt = ScreenFlow.EndCreditsCardSeconds * 2f;
        if (screen == FlowScreen.EndCredits && !arrived && _heardClock < nameAt && _flow.Clock >= nameAt)
        {
            _sounds.Intro(playing: false);
            _sounds.Ui(Music.TitleChord);
        }

        _heardScreen = screen;
        _heardClock = _flow.Clock;
        bool atTheDesk = screen is FlowScreen.Files or FlowScreen.Shred or FlowScreen.Designer or FlowScreen.Clearance or FlowScreen.Cases or FlowScreen.Dossier or FlowScreen.Story or FlowScreen.Report;
        // The dossier's loop is also the ending's office scene (STORY §8: "clean and warm ... the last office scene").
        bool reading = screen is FlowScreen.Dossier or FlowScreen.Story || _flow.EndingNow is { Music: Music.Dossier };
        _sounds.Desk(atTheDesk && !reading && !Editing, frameSeconds);
        _sounds.DossierMusic(reading && !Editing, frameSeconds);
    }

    /// <summary>What the HUD shows for a front-end screen.</summary>
    private HudState FlowState()
    {
        FlowView view = _flow!.View();
        return new HudState
        {
            Screen = HudScreen.Front, ScreenTitle = view.Title, ScreenLines = view.Lines, ScreenSelected = view.Selected,
            ScreenNote = view.Note, ScreenKeys = view.Keys,
        };
    }
}
