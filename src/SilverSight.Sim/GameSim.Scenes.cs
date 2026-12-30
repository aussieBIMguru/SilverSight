using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Scenes from the player's own eyes (SceneDef; RESCUE): the body is taken where the view goes, so that rooms and sound are right all the
// way, and is stood on its feet at the end. And the one thing there is to do in one of them, which is to push a box (PushDef).
public sealed partial class GameSim
{
    /// <summary>How far under a floor the body may be while its head is down at it, in metres.</summary>
    private const float SceneBelowFloor = 2.4f;

    /// <summary>How long a scene tries a door for, in seconds: one still moving is worked as soon as it has stopped.</summary>
    private const float SceneDoorTries = 3f;

    /// <summary>How far over the ground somebody sat on a machine has their feet, in metres. A first guess.</summary>
    private const float SledSeatMetres = 0.2f;

    /// <summary>How long the words that say a scene can be skipped stay up, in seconds. A first guess.</summary>
    private const float SkipOfferSeconds = 3f;

    /// <summary>Seconds from a pushed box being seen to the screen saying so.</summary>
    private const float TellsSeenAfter = 0.1f;

    private double _skipOfferedUntil = double.NegativeInfinity;
    private bool[]? _scenePlayed;
    private ViewKey _sceneFrom;
    private float _pushedFor = -1f, _boxSeenFor = -1f;
    private CommandButtons _sceneButtons;

    /// <summary>The scene that is playing, or null.</summary>
    public SceneDef? Scene { get; private set; }

    /// <summary>True while one is.</summary>
    public bool InScene => Scene is not null;

    /// <summary>Seconds since it began.</summary>
    public float SceneSeconds { get; private set; }

    /// <summary>How far over on its side the player's view is, in radians, and how far it was a step ago.</summary>
    public float ViewRoll { get; private set; }

    /// <inheritdoc cref="ViewRoll"/>
    public float PreviousViewRoll { get; private set; }

    /// <summary>What there is to do in the scene at this moment; empty for nothing.</summary>
    public UsePrompt ScenePrompt { get; private set; } = UsePrompt.None;

    /// <summary>True from the moment somebody sees what is pushed across.</summary>
    public bool PushWasSeen => _boxSeenFor >= 0f;

    /// <summary>The snowmobile a scene has sent off, as a prop, or −1 while there is none.</summary>
    public int SceneSledHull { get; private set; } = -1;

    /// <summary>For a sim begun somewhere other than its level's start (a picture, a test): the scene the level opens with is not played.</summary>
    public void PassOpeningScene()
    {
        SceneDef[] scenes = Level.Def.Mission?.Scenes ?? [];
        _scenePlayed ??= new bool[scenes.Length];
        for (int i = 0; i < scenes.Length; i++)
        {
            _scenePlayed[i] |= scenes[i].Rooms.Length == 0 && scenes[i].After is null;
        }
    }

    /// <summary>For a picture: a scene that would have done an objective is over, and so are those before it; if the cells were let go in it, they are let go.</summary>
    private void PassScenesForPicture(string objective)
    {
        SceneDef[] scenes = Level.Def.Mission?.Scenes ?? [];
        int ended = Array.FindIndex(scenes, scene => scene.DoneAtEnd == objective);
        if (ended < 0)
        {
            return;
        }

        _scenePlayed ??= new bool[scenes.Length];
        Array.Fill(_scenePlayed, true, 0, ended + 1);
        if (Level.Def.Mission?.Jailbreak is JailbreakDef cells && cells.After == scenes[ended].After)
        {
            _brokenForPicture = true;
            Mission.FinishForPicture(cells.After);
        }
    }

    /// <summary>Starts whichever scene is due. Before anything else in a step, so that one that opens a level is there from its first.</summary>
    private void BeginScenes()
    {
        SceneDef[] scenes = Level.Def.Mission?.Scenes ?? [];
        _scenePlayed ??= new bool[scenes.Length];
        for (int i = 0; i < scenes.Length && Scene is null && !PlayerDead; i++)
        {
            SceneDef def = scenes[i];
            if (_scenePlayed[i] || (def.After is string after && Mission.StateOf(after) != ObjectiveState.Done) || (def.Rooms.Length > 0 && !PlayerInOneOf(def.Rooms)))
            {
                continue;
            }

            // Home, but somebody who knows their face is still about: not over yet.
            if (Level.Def.Mission?.Witness?.Behind is string behind && Witnesses > 0 && Array.IndexOf(def.Rooms, behind) >= 0)
            {
                continue;
            }

            _scenePlayed[i] = true;
            Scene = def;
            SceneSeconds = 0f;
            const float degrees = 180f / MathF.PI;
            _sceneFrom = new ViewKey(0f, Player.Eye, Player.Yaw * degrees, Player.Pitch * degrees, ViewRoll * degrees);
            Devices.LeaveScreen();
            Weapons.StartHolstered();
            if (def.DoneAtStart is string begins)
            {
                _heldOutByScene.Add(begins);
            }

            if (def.Sled is SceneSled sled)
            {
                MeasureWay(sled.Way);
            }
        }
    }

    private void StepScenes(in PlayerCommand command, float stepSeconds)
    {
        PreviousViewRoll = ViewRoll;
        ScenePrompt = UsePrompt.None;
        bool pressed = command.IsHeld(CommandButtons.Use) && (_sceneButtons & CommandButtons.Use) == 0, any = (command.Buttons & ~_sceneButtons) != CommandButtons.None;
        _sceneButtons = command.Buttons;
        if (Scene is not SceneDef def)
        {
            return;
        }

        SceneSeconds += stepSeconds;
        StepSkip(def, pressed, any);
        ViewKey now = ViewAt(_sceneFrom, def.Keys, SceneSeconds);
        Player.Fly(Level, now.Eye - Player.Eye, belowFloor: SceneBelowFloor, straighten: StraightensSpeed * stepSeconds);
        Player.TurnTowards(now.YawDegrees * MathF.PI / 180f, now.PitchDegrees * MathF.PI / 180f, MathF.Tau);
        ViewRoll = now.RollDegrees * MathF.PI / 180f;
        foreach (SceneDoor one in def.Doors)
        {
            if (SceneSeconds >= one.At && SceneSeconds < one.At + SceneDoorTries)
            {
                WorkSceneDoor(one);
            }
        }

        DriveSceneSled(def, stepSeconds);
        if (SceneSeconds >= def.Seconds && (def.Push is not PushDef push || StepPush(push, pressed, stepSeconds)))
        {
            EndScene(def);
        }
    }

    /// <summary>Going straight on to later in a scene: the first press of anything says that it can be done, and Use does it while the words are up.</summary>
    private void StepSkip(SceneDef def, bool pressed, bool any)
    {
        if (SceneSeconds >= def.SkipsTo)
        {
            return;
        }

        if (pressed && Seconds < _skipOfferedUntil)
        {
            // What was still to be said on the way there is not said late, over what comes next.
            SceneSeconds = def.SkipsTo;
            RadioCueDef[] cues = Level.Def.Mission?.Cues ?? [];
            _cueSaid ??= new bool[cues.Length];
            for (int i = 0; i < cues.Length; i++)
            {
                _cueSaid[i] |= cues[i].InScene == def.Id && cues[i].AfterSeconds < def.SkipsTo;
            }

            return;
        }

        _skipOfferedUntil = any ? Seconds + SkipOfferSeconds : _skipOfferedUntil;
        if (Seconds < _skipOfferedUntil)
        {
            ScenePrompt = new UsePrompt("SKIP THIS", 0f, true);
        }
    }

    private void EndScene(SceneDef def)
    {
        Scene = null;
        if (def.DoneAtEnd is string ends)
        {
            _heldOutByScene.Add(ends);
        }

        if (def.LeavesAt is Vector3 at)
        {
            ViewRoll = PreviousViewRoll = 0f;
            Player.Place(Level, at, def.LeavesYaw * MathF.PI / 180f);
            Weapons.DrawAgain();
            if (def.LeavesSaying is string says)
            {
                Messages.Add(says);
            }
        }
        else
        {
            // Straight into the next, with no step between in which they could be seen, or could fall.
            BeginScenes();
        }
    }

    /// <summary>One step of having something to push, and of its crossing. True once it is over there and nobody has seen it.</summary>
    private bool StepPush(PushDef push, bool pressed, float stepSeconds)
    {
        if (_pushedFor < 0f)
        {
            ScenePrompt = new UsePrompt(push.Prompt, 0f, true);
            if (!pressed)
            {
                return false;
            }

            ScenePrompt = UsePrompt.None;
            _pushedFor = 0f;
            _heldOutByScene.Add(push.Objective);
        }

        _pushedFor += stepSeconds;
        if (_boxSeenFor >= 0f)
        {
            // Said a moment after, or the next objective, which the push itself has opened, is what is left on the screen.
            bool told = _boxSeenFor >= TellsSeenAfter;
            _boxSeenFor += stepSeconds;
            if (!told && _boxSeenFor >= TellsSeenAfter)
            {
                Messages.Add(push.SeenMessage);
            }

            if (_boxSeenFor >= push.LostSeconds)
            {
                Mission.EndFailed(push.Why);
            }

            return false;
        }

        if (WouldBeSeen(push))
        {
            _boxSeenFor = 0f;
            Guards.RaiseAlarmAt(Player.Position, Player.Room, Events);
            return false;
        }

        return _pushedFor >= push.Seconds;
    }

    /// <summary>Whether something on its way over a passage at this moment is seen by any of those who must not.</summary>
    public bool WouldBeSeen(PushDef push)
    {
        foreach (string id in push.Guards)
        {
            if (FigureIndex(id) is not (>= 0 and int figure) || Figures.States[figure] is not { IsDown: false, Absent: false } body)
            {
                continue;
            }

            Vector2 at = Flat(body.Position), along = push.To - push.From;
            Vector2 nearest = push.From + along * Math.Clamp(Vector2.Dot(at - push.From, along) / along.LengthSquared(), 0f, 1f), way = nearest - at;
            float metres = way.Length();
            Vector2 facing = new(-MathF.Sin(body.Yaw), -MathF.Cos(body.Yaw));
            if (metres < push.NearMetres || (metres < push.SeesMetres && Vector2.Dot(facing, way) > push.SeesCosine * metres))
            {
                return true;
            }
        }

        return false;
    }

    private void WorkSceneDoor(SceneDoor one)
    {
        if (Devices.DoorNear(Level, one.Door, one.Y) is not (>= 0 and int door))
        {
            return;
        }

        State.DoorLocked[door] = !one.Opens;
        if (Doors.Phase(door) == (one.Opens ? DoorPhase.Closed : DoorPhase.Open))
        {
            Doors.Use(door, Events);
        }
    }

    /// <summary>Where a scene's view is at a moment, coming from wherever it was. Pure.</summary>
    public static ViewKey ViewAt(ViewKey start, ViewKey[] keys, float seconds)
    {
        int next = 0;
        while (next < keys.Length - 1 && seconds > keys[next].At)
        {
            next++;
        }

        ViewKey a = next > 0 ? keys[next - 1] : start, b = keys[next];
        float share = b.At - a.At > 1e-4f ? Smooth(Math.Clamp((seconds - a.At) / (b.At - a.At), 0f, 1f)) : 1f;
        float turn = MathF.IEEERemainder(b.YawDegrees - a.YawDegrees, 360f);
        return new ViewKey(
            seconds, Vector3.Lerp(a.Eye, b.Eye, share), a.YawDegrees + turn * share,
            a.PitchDegrees + (b.PitchDegrees - a.PitchDegrees) * share, a.RollDegrees + (b.RollDegrees - a.RollDegrees) * share);
    }

    private void DriveSceneSled(SceneDef def, float stepSeconds)
    {
        if (def.Sled is not SceneSled sled || PropNamed(sled.Hull) is not (>= 0 and int hull))
        {
            return;
        }

        SceneSledHull = hull;
        if (SceneSeconds >= sled.At)
        {
            _rideSpeed = MathF.Min(sled.Speed, _rideSpeed + sled.Quickens * stepSeconds);
            _rideAlong = MathF.Min(_wayMetres[^1] - LooksAheadMetres, _rideAlong + _rideSpeed * stepSeconds);
        }

        Vector3 at = MoveSled(hull);
        int room = Level.FindRoom(at + Vector3.UnitY);
        if (FigureIndex(sled.Rider) is >= 0 and int rider)
        {
            Figures.RememberPlace(rider);
            Figures.States[rider].Absent = false;
            Figures.Play(rider, Poses.Find("sit"), 0f, restart: false);
            Figures.Place(rider, at + new Vector3(MathF.Sin(_rideYaw), 0f, MathF.Cos(_rideYaw)) * SatBackMetres + Vector3.UnitY * SledSeatMetres, _rideYaw, room);
        }

        if (room >= 0)
        {
            LightTheWay(room);
        }
    }
}
