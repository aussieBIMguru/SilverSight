using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

/// <summary>
/// Everything you can pick up, use, jam, switch or break (ENGINE §8): the items you carry, and the devices
/// in the level with their states and links. Using something takes real time and the world never pauses.
/// </summary>
/// <remarks>
/// This file is using a device: finding the one Use would work, the prompt, the hold, and what the job does.
/// The rest is by concern: <c>Devices.Inventory.cs</c> (what you carry), <c>Devices.Power.cs</c> (breaking
/// and switching), <c>Devices.Watch.cs</c> (cameras, microphones, spotlights), <c>Devices.Screens.cs</c>
/// (terminals and safes), <c>Devices.Plant.cs</c> (gadgets and charges), <c>Devices.Lasers.cs</c>.
/// </remarks>
public sealed partial class Devices
{
    /// <summary>How far you can reach to use a device, and how far the jammer reaches to a camera.</summary>
    public const float ReachMetres = 1.9f;

    /// <inheritdoc cref="ReachMetres"/>
    public const float JammerReachMetres = 6f;

    /// <summary>Seconds the decoder takes on a reader, and seconds between its beeps.</summary>
    public const float DecoderSeconds = 6f;

    /// <inheritdoc cref="DecoderSeconds"/>
    public const float BeepEverySeconds = 0.8f;

    /// <summary>How far the decoder's beep carries to a guard's ears, in metres.</summary>
    public const float BeepMetres = 6f;

    /// <summary>Seconds a card takes at a reader, a key in a lock, a breaker to throw, a wire to cut, a camera to jam.</summary>
    public const float CardSeconds = 0.35f;

    /// <inheritdoc cref="CardSeconds"/>
    public const float KeySeconds = 1f;

    /// <inheritdoc cref="CardSeconds"/>
    public const float BreakerSeconds = 0.6f;

    /// <inheritdoc cref="CardSeconds"/>
    public const float CutWireSeconds = 1.5f;

    /// <inheritdoc cref="CardSeconds"/>
    public const float JamUseSeconds = 0.8f;

    /// <summary>Seconds a jammed camera stays blind.</summary>
    public const float JamSeconds = 30f;

    /// <summary>How far off the view's centre a device may be and still be the one Use works, as a cosine (about 35°).</summary>
    public const float UseConeCosine = 0.82f;

    /// <summary>How far short of a device the line of sight to it stops, in metres: it is on a wall, not in it.</summary>
    private const float SightStopsShort = 0.12f;

    private readonly Level _level;
    private readonly LevelState _state;
    private readonly Doors _doors;
    private readonly Guards _guards;
    private readonly DeviceStatus[] _status;
    private int _target = -1;

    // True from a job being done until Use is let go, so one hold does one job: a breaker held doesn't flip
    // back, and a copier collected isn't planted again.
    private bool _doneUntilReleased;

    /// <summary>Sets up every device and item in a level.</summary>
    public Devices(Level level, LevelState state, Doors doors, Guards guards)
    {
        _level = level;
        _state = state;
        _doors = doors;
        _guards = guards;
        _itemTaken = new bool[level.Def.Items.Count];
        _cardDropped = new bool[guards.All.Count];
        SetUpCarriedItems();
        _spotDead = new bool[level.MovingLights.Count];
        _laserOff = new bool[level.Def.Lasers.Count];
        _laserDead = new bool[level.Def.Lasers.Count];
        _laserRooms = [.. level.Def.Lasers.Select(laser => level.RoomIndex(laser.Room))];
        _status = new DeviceStatus[level.Def.Devices.Count];
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = level.Def.Devices[i];
            _status[i] = new DeviceStatus
            {
                Yaw = def.YawDegrees * MathF.PI / 180f,
                Room = level.RoomIndex(def.Room),
                Door = def.Door is Vector2 at ? DoorNear(level, at, def.Position.Y) : -1,
            };
        }
    }

    /// <summary>The state of each device, in the level's order.</summary>
    public IReadOnlyList<DeviceStatus> Status => _status;

    /// <summary>What Use would do now.</summary>
    public UsePrompt Prompt { get; private set; } = UsePrompt.None;

    /// <summary>The door nearest a plan point, within a metre; −1 if none.</summary>
    public static int DoorNear(Level level, Vector2 at) => DoorNear(level, at, float.NaN);

    /// <summary>How far above its own floor a thing on a wall is taken to be, in metres, when its height picks between doors.</summary>
    public const float WallThingHeight = 1.2f;

    /// <summary>How nearly two doors must share a place in plan for height to choose between them, in metres.</summary>
    public const float SamePlanMetres = 0.05f;

    /// <summary>
    /// The door nearest a plan point, within a metre, for something at a height: where doors stand one
    /// above another on the floors of a house, the one on the thing's own floor. Plan alone took the
    /// first it came to, so every bar upstairs in SAFEHOUSE barred a door on the ground floor or in the
    /// cellar (first hostile review, 24 Dec 2026). −1 if there is none.
    /// </summary>
    /// <param name="height">How high the thing asking is, in the world; not-a-number to go by plan alone.</param>
    public static int DoorNear(Level level, Vector2 at, float height)
    {
        int nearest = -1;
        float best = 1f, bestApart = float.MaxValue;
        for (int door = 0; door < level.Doors.Count; door++)
        {
            Portal portal = level.Portals[level.Doors[door]];
            float distance = Vector2.Distance((portal.A + portal.B) / 2f, at);
            float apart = float.IsNaN(height) ? 0f : MathF.Abs(portal.Def.SillY + WallThingHeight - height);
            bool nearer = distance < best - SamePlanMetres;
            bool sameAndCloserInHeight = distance < 1f && MathF.Abs(distance - best) <= SamePlanMetres && apart < bestApart;
            if (nearer || sameAndCloserInHeight)
            {
                best = MathF.Min(best, distance);
                bestApart = apart;
                nearest = door;
            }
        }

        return nearest;
    }

    /// <summary>
    /// One step: pick up what the player walks over, find what Use would work, work it while Use is held,
    /// and run the cameras, microphones and spotlights. Returns true if Use was taken by a device, so the
    /// caller doesn't also open a door with the same press.
    /// </summary>
    public bool Step(
        in PlayerSeen player, bool useHeld, bool usePressed, float stepSeconds, double seconds, List<SimEvent> events, List<string> messages)
    {
        _playerRoom = player.Room;
        PutBackItems(player.Feet, seconds);
        PickUp(player.Feet, seconds, events, messages);
        DropCardsOfFallenGuards();
        Watch(player, stepSeconds, seconds, events);
        RestoreBreakers(stepSeconds, messages);
        WatchLasers(player, stepSeconds, seconds, events);
        _doneUntilReleased &= useHeld;
        if (Mode != ScreenMode.None)
        {
            // At a terminal or a safe: that has the controls, and anyone who sees you at it knows what you are.
            _guards.CaughtInSpotlight();
            Prompt = UsePrompt.None;
            return true;
        }

        _playerRoom = player.Room;
        int target = player.Alive ? FindTarget(player) : -1;
        if (target != _target && _target >= 0 && _level.Def.Devices[_target].Kind != DeviceKind.CardReader && _status[_target].Call != PanelCall.Wanted)
        {
            // Walked away from a short job: it starts again. A reader being decoded keeps its progress, and so does a panel somebody
            // is waiting for: whoever has to turn round and shoot has turned away from it, and has only so long as it is.
            _status[_target].Progress = 0f;
        }

        _target = target;
        if (target < 0)
        {
            Prompt = UsePrompt.None;
            return false;
        }

        (string text, float needed, UseAnswer answer) = WhatUseDoes(target);
        DeviceStatus status = _status[target];
        if (answer != UseAnswer.Possible || !useHeld)
        {
            // It says what it would do. Only a device that wants something you lack takes the press, to
            // refuse it; one with nothing to do leaves the press for the door or button beside it.
            if (usePressed && answer == UseAnswer.Lacking)
            {
                events.Add(new SimEvent(SimEventKind.Refused, target, _level.Def.Devices[target].Position));
            }

            Prompt = new UsePrompt(text, needed > 0f ? status.Progress : 0f, answer == UseAnswer.Possible);
            return answer == UseAnswer.Lacking && useHeld;
        }

        if (_doneUntilReleased)
        {
            // The job this hold was for is done. Let go before starting another.
            Prompt = new UsePrompt(text, 0f, true);
            return true;
        }

        // Held: the job goes on in real time.
        DeviceDef def = _level.Def.Devices[target];
        status.Progress = needed <= 0f ? 1f : MathF.Min(1f, status.Progress + stepSeconds / needed);
        if (def.Kind is DeviceKind.PlantSpot or DeviceKind.Safe or DeviceKind.Terminal)
        {
            // Caught in the act: any guard who can see you at this has no doubt what you are.
            _guards.CaughtInSpotlight();
        }

        if (def.Kind == DeviceKind.CardReader && (int)Card < (int)def.Card)
        {
            // The decoder at work: it beeps, and a guard near enough hears it.
            status.BeepIn -= stepSeconds;
            if (status.BeepIn <= 0f)
            {
                status.BeepIn = BeepEverySeconds;
                events.Add(new SimEvent(SimEventKind.DecoderBeep, target, def.Position));
                _guards.OnNoise(def.Position, status.Room, BeepMetres, gunshot: false, BeepEverySeconds);
            }
        }

        if (status.Progress >= 1f)
        {
            status.Progress = 0f;
            _doneUntilReleased = true;
            Work(target, events, messages);
        }

        Prompt = new UsePrompt(text, status.Progress, true);
        return true;
    }

    /// <summary>Whether the player may open a door with Use: not if it is locked, or one-way and they are on its blind side.</summary>
    /// <param name="door">The door.</param>
    /// <param name="playerRoom">The room the player is in.</param>
    /// <param name="playerPlan">Where the player stands, in plan.</param>
    /// <param name="why">What to tell them when they may not.</param>
    public bool MayOpen(int door, int playerRoom, Vector2 playerPlan, out string why)
    {
        Portal portal = _level.Portals[_level.Doors[door]];
        DoorDef def = portal.Def.Door!;
        why = string.Empty;

        // Shutting an open door is always allowed. Opening one is not, and a door on its way shut counts as
        // shut: Use would send it back open.
        if (_doors.Phase(door) is DoorPhase.Open or DoorPhase.Opening)
        {
            return true;
        }

        if (_state.DoorLocked[door] && !LatchOnThisSide(door, portal, playerPlan) && !UnlockWithKeyHeld(door))
        {
            why = "LOCKED";
            return false;
        }

        if (_state.DoorBarred[door])
        {
            why = "BARRED";
            return false;
        }

        // One way: only from the side its room A is on.
        if (def.OneWay && !_state.DoorOffTheLatch[door])
        {
            Vector2 intoA = _level.Rooms[portal.RoomA].Edges[portal.EdgeA].InwardNormal;
            if (Vector2.Dot(playerPlan - (portal.A + portal.B) / 2f, intoA) < 0f)
            {
                why = def.WrongSide;
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Trying a locked door with its key in your pocket turns the key: the lock beside it need not be
    /// found first (VIENNA's second review: the key opened the plate, and the door still said LOCKED).
    /// </summary>
    private bool UnlockWithKeyHeld(int door)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            if (_status[i].Door == door && def.Kind == DeviceKind.KeyLock && def.Key is string key && Keys.Contains(key))
            {
                _status[i].Opened = true;
                _state.DoorLocked[door] = false;
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// A door is locked from the side its reader or key lock is on. From the other side it has a latch
    /// and opens by hand, though it stays locked to anyone outside. Without this, following a guard through
    /// a locked door and dropping him left you shut in (Gavin, 24 Dec 2026). A door locked with nothing
    /// to unlock it at the door itself (a terminal's, a brake's) is locked from both sides.
    /// </summary>
    private bool LatchOnThisSide(int door, Portal portal, Vector2 playerPlan)
    {
        Vector2 middle = (portal.A + portal.B) / 2f, across = _level.Rooms[portal.RoomA].Edges[portal.EdgeA].InwardNormal;
        bool playerOnA = Vector2.Dot(playerPlan - middle, across) >= 0f, anyLock = false;
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            if (_status[i].Door != door || def.Kind is not (DeviceKind.CardReader or DeviceKind.KeyLock))
            {
                continue;
            }

            anyLock = true;
            bool lockOnA = Vector2.Dot(new Vector2(def.Position.X, def.Position.Z) - middle, across) >= 0f;
            if (lockOnA == playerOnA)
            {
                return false;
            }
        }

        return anyLock;
    }

    /// <summary>
    /// The device Use would work: the nearest in reach, roughly ahead and in plain sight that has something
    /// to do or to ask for. Failing any such, the nearest that only has a word to say ("UNLOCKED"), so a
    /// spent reader never hides the terminal beside it.
    /// </summary>
    private int FindTarget(in PlayerSeen player)
    {
        Vector3 forward = new(-MathF.Sin(player.Yaw), 0f, -MathF.Cos(player.Yaw));
        int best = -1, bestIdle = -1;
        float nearest = float.MaxValue, nearestIdle = float.MaxValue;
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            float reach = def.Kind == DeviceKind.Camera ? JammerReachMetres : ReachMetres;
            Vector3 to = def.Position - player.Eye;
            float distance = to.Length();
            if (_status[i].State == DeviceState.Broken || _status[i].NotHereYet || distance > reach || distance >= MathF.Max(nearest, nearestIdle))
            {
                continue;
            }

            Vector3 flat = new(to.X, 0f, to.Z);
            bool ahead = flat.LengthSquared() < 0.01f || Vector3.Dot(Vector3.Normalize(flat), forward) >= UseConeCosine;
            if (!ahead)
            {
                continue;
            }

            // Worked from its own room, or one open to it: never through a wall, and not through the
            // glass of a shut door (the release in TRAIN's day coach could be pulled from the gangway
            // behind it, which is one of the things it drops).
            if (!OpenWayBetween(player.Room, _status[i].Room))
            {
                continue;
            }

            (string text, _, UseAnswer answer) = WhatUseDoes(i);
            bool idle = answer == UseAnswer.Nothing;
            if ((idle && (text.Length == 0 || distance >= nearestIdle)) || (!idle && distance >= nearest))
            {
                continue;
            }

            if (!_level.HasLineOfSight(_state, player.Eye, def.Position - Vector3.Normalize(to) * SightStopsShort, player.Room))
            {
                continue;
            }

            if (idle)
            {
                nearestIdle = distance;
                bestIdle = i;
            }
            else
            {
                nearest = distance;
                best = i;
            }
        }

        return best >= 0 ? best : bestIdle;
    }

    /// <summary>How many openings away a device may be worked from: the room next door but two.</summary>
    private const int ReachRooms = 3;

    /// <summary>
    /// Whether one room is another, or joined to it within a few rooms by openings a hand could go
    /// through: no fence, and no shut door.
    /// </summary>
    private bool OpenWayBetween(int from, int to)
    {
        if (from == to || from < 0 || to < 0)
        {
            return from == to;
        }

        Span<int> rooms = stackalloc int[24];
        Span<int> depth = stackalloc int[24];
        int head = 0, tail = 0;
        rooms[tail] = from;
        depth[tail++] = 0;
        while (head < tail)
        {
            int here = rooms[head], hops = depth[head++];
            foreach (int index in _level.Rooms[here].Portals)
            {
                Portal portal = _level.Portals[index];
                int next = portal.Other(here);
                if (portal.Def.Fence || (portal.Door >= 0 && _state.DoorOpen[portal.Door] < 0.5f) || _state.RoomGone[next])
                {
                    continue;
                }

                if (next == to)
                {
                    return true;
                }

                bool seen = false;
                for (int i = 0; i < tail && !seen; i++)
                {
                    seen = rooms[i] == next;
                }

                if (!seen && hops + 1 < ReachRooms && tail < rooms.Length)
                {
                    rooms[tail] = next;
                    depth[tail++] = hops + 1;
                }
            }
        }

        return false;
    }

    /// <summary>Whether an objective, by id, is one of this clearance's and not done yet. Set by the sim once there is a mission to ask.</summary>
    internal Func<string, bool>? StillToDo { get; set; }

    private bool AnyStillToDo(string[] objectives)
    {
        bool any = false;
        foreach (string objective in objectives)
        {
            any |= StillToDo?.Invoke(objective) == true;
        }

        return any;
    }

    /// <summary>What Use does to a device now: the words for the prompt, how long it takes, and whether you can.</summary>
    private (string Text, float Seconds, UseAnswer Answer) WhatUseDoes(int index)
    {
        DeviceDef def = _level.Def.Devices[index];
        DeviceStatus status = _status[index];
        if (status.Call == PanelCall.Asleep)
        {
            return (string.Empty, 0f, UseAnswer.Nothing);
        }

        switch (def.Kind)
        {
            case DeviceKind.CardReader:
                if (status.Opened)
                {
                    return ("UNLOCKED", 0f, UseAnswer.Nothing);
                }

                if ((int)Card >= (int)def.Card)
                {
                    return ("USE CARD", CardSeconds, UseAnswer.Possible);
                }

                return HasDecoder ? ("DECODE LOCK", DecoderSeconds, UseAnswer.Possible) : (NeedsCard[(int)def.Card], 0f, UseAnswer.Lacking);

            case DeviceKind.KeyLock:
                return status.Opened ? ("UNLOCKED", 0f, UseAnswer.Nothing)
                    : def.Key is not null && _keys.Contains(def.Key) ? ("USE KEY", KeySeconds, UseAnswer.Possible)
                    : ("NEEDS KEY", 0f, UseAnswer.Lacking);

            case DeviceKind.Camera:
                return status.State == DeviceState.Working && HasJammer
                    ? ("JAM CAMERA", JamUseSeconds, UseAnswer.Possible)
                    : (string.Empty, 0f, UseAnswer.Nothing);

            case DeviceKind.Microphone:
                return status.Cut ? (string.Empty, 0f, UseAnswer.Nothing) : ("CUT WIRE", CutWireSeconds, UseAnswer.Possible);

            case DeviceKind.BreakerBox:
                return (status.State == DeviceState.Working ? "CUT POWER" : "RESTORE POWER", BreakerSeconds, UseAnswer.Possible);

            case DeviceKind.Terminal:
                return status.State == DeviceState.Working ? ("USE TERMINAL", SitSeconds, UseAnswer.Possible) : ("NO POWER", 0f, UseAnswer.Lacking);

            case DeviceKind.Safe:
                return status.Opened ? ("EMPTY", 0f, UseAnswer.Nothing)
                    : def.Key is not null && _keys.Contains(def.Key) ? ("OPEN SAFE", def.UseSeconds > 0f ? def.UseSeconds : KeySeconds, UseAnswer.Possible)
                    : ("CRACK SAFE", SitSeconds, UseAnswer.Possible);

            case DeviceKind.PlantSpot:
                return WhatPlantingDoes(def, status);

            case DeviceKind.Coupling:
                // Not while standing in anything it would drop: that way lies being left behind with it.
                return status.Opened ? (string.Empty, 0f, UseAnswer.Nothing)
                    : _playerRoom >= 0 && Array.IndexOf(def.Links, _level.Rooms[_playerRoom].Def.Id) >= 0 ? ("COME ABOARD FIRST", 0f, UseAnswer.Lacking)
                    : ("UNCOUPLE", CouplingSeconds, UseAnswer.Possible);

            case DeviceKind.Brake:
                return status.Opened ? (string.Empty, 0f, UseAnswer.Nothing) : (def.Says?.Prompt ?? "PULL THE BRAKE", def.UseSeconds > 0f ? def.UseSeconds : BrakeUseSeconds, UseAnswer.Possible);

            case DeviceKind.DoorBar:
                return WhatTheBarDoes(status);

            case DeviceKind.Stove:
                return status.Opened ? (string.Empty, 0f, UseAnswer.Nothing) : ("BURN THE PAPERS", def.UseSeconds > 0f ? def.UseSeconds : BurnSeconds, UseAnswer.Possible);

            case DeviceKind.Recorder:
                return status.Opened ? (def.Says?.Done ?? "TAPES WIPED", 0f, UseAnswer.Nothing)
                    : (def.Wants is string wanted && !Quest.Contains(wanted)) || AnyStillToDo(def.WantsDone) ? (def.WantsPrompt, 0f, UseAnswer.Lacking)
                    : LastOfItsSet(index) && def.LastSays is DeviceWords last ? (last.Prompt, def.LastUseSeconds > 0f ? def.LastUseSeconds : def.UseSeconds, UseAnswer.Possible)
                    : (def.Says?.Prompt ?? "WIPE THE TAPES", def.UseSeconds > 0f ? def.UseSeconds : WipeSeconds, UseAnswer.Possible);

            case DeviceKind.Tap:
                return !HasKettle ? (string.Empty, 0f, UseAnswer.Nothing)
                    : KettleFull ? ("KETTLE IS FULL", 0f, UseAnswer.Nothing)
                    : ("FILL THE KETTLE", TapSeconds, UseAnswer.Possible);

            case DeviceKind.TrapSpot:
                return WhatSettingATrapDoes(def, status);

            default:
                return (string.Empty, 0f, UseAnswer.Nothing);
        }
    }

    /// <summary>The job is done: the device does what it does, and whatever it is linked to follows.</summary>
    private void Work(int index, List<SimEvent> events, List<string> messages)
    {
        DeviceDef def = _level.Def.Devices[index];
        DeviceStatus status = _status[index];
        events.Add(new SimEvent(SimEventKind.DeviceUsed, index, def.Position, Detail: (int)def.Kind));
        switch (def.Kind)
        {
            case DeviceKind.CardReader:
            case DeviceKind.KeyLock:
                status.Opened = true;
                if (status.Door >= 0)
                {
                    _state.DoorLocked[status.Door] = false;
                    if (_doors.Phase(status.Door) is DoorPhase.Closed or DoorPhase.Closing)
                    {
                        _doors.Use(status.Door, events);
                    }
                }

                messages.Add("UNLOCKED");
                break;

            case DeviceKind.Camera:
                status.State = DeviceState.Jammed;
                status.JamLeft = JamSeconds;
                status.Seen = 0f;
                events.Add(new SimEvent(SimEventKind.CameraJammed, index, def.Position));
                messages.Add("CAMERA JAMMED");
                break;

            case DeviceKind.Microphone:
                status.State = DeviceState.Off;
                status.Cut = true;
                messages.Add("WIRE CUT");
                break;

            case DeviceKind.BreakerBox:
                status.State = status.State == DeviceState.Working ? DeviceState.Off : DeviceState.Working;
                SwitchLinks(def, powered: status.State == DeviceState.Working);
                status.RestoreLeft = status.State == DeviceState.Off ? def.RestoreSeconds : 0f;
                messages.Add(status.State == DeviceState.Working ? "POWER ON" : def.RestoreSeconds > 0f ? $"POWER OFF FOR {def.RestoreSeconds:0} SECONDS" : "POWER OFF");
                break;

            case DeviceKind.Terminal:
                SitDown(index, ScreenMode.Terminal);
                break;

            case DeviceKind.Safe:
                if (def.Key is not null && _keys.Contains(def.Key))
                {
                    // The combination in hand: no listening needed.
                    OpenSafe(index, events, messages);
                }
                else
                {
                    SitDown(index, ScreenMode.Safe);
                }

                break;

            case DeviceKind.PlantSpot:
                Plant(index, events, messages);
                break;

            case DeviceKind.Coupling:
                // Once, before it goes, if something still wanted is in what it would drop.
                if (CouplingCaution.Length > 0 && !_couplingCautioned)
                {
                    _couplingCautioned = true;
                    messages.Add(CouplingCaution);
                    break;
                }

                // Everything it names is left behind. The sim takes away whoever was aboard.
                status.Opened = true;
                foreach (string id in def.Links)
                {
                    int room = _level.RoomIndex(id);
                    if (room >= 0)
                    {
                        _state.RoomGone[room] = true;
                    }
                }

                Uncouplings++;
                messages.Add("UNCOUPLED: THE REAR IS GONE");
                break;

            case DeviceKind.Tap:
                KettleFull = true;
                messages.Add("KETTLE FILLED");
                break;

            case DeviceKind.DoorBar:
                WorkTheBar(status, events, messages);
                break;

            case DeviceKind.Stove:
                status.Opened = true;
                messages.Add("THE PAPERS ARE BURNT");
                break;

            case DeviceKind.Recorder:
                DeviceWords? words = LastOfItsSet(index) && def.LastSays is not null ? def.LastSays : def.Says;
                status.Opened = true;
                if (words is not { Message.Length: 0 })
                {
                    messages.Add(words?.Message ?? "THE TAPES ARE WIPED: TONIGHT WAS NEVER RECORDED");
                }

                break;

            case DeviceKind.Brake:
                // The door it names is not unlocked here: the sim opens it once there is nothing left
                // to do aboard, so nobody steps off into the snow with the job half done and no way back.
                status.Opened = true;
                BrakePulled = true;
                BrakeDoor = status.Door;
                messages.Add(def.Says?.Message ?? "BRAKE ON");
                break;

            case DeviceKind.TrapSpot:
                SetTrap(def, status, messages);
                break;
        }
    }

    /// <summary>Whether every other device of the same set has been worked (<see cref="DeviceDef.Set"/>), so that this one is the last.</summary>
    public bool LastOfItsSet(int index)
    {
        if (_level.Def.Devices[index].Set is not string set)
        {
            return false;
        }

        for (int i = 0; i < _status.Length; i++)
        {
            if (i != index && _level.Def.Devices[i].Set == set && !_status[i].Opened)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Seconds of holding Use to wipe a recorder's tapes, where the device does not say. A first guess.</summary>
    public const float WipeSeconds = 6f;

    /// <summary>
    /// The hand-held jammer is pointed and worked: the working camera nearest the line of aim, within a
    /// cone and a range and in plain sight, is blinded for a while. Returns false if there was none.
    /// </summary>
    /// <param name="eye">Where it is pointed from.</param>
    /// <param name="aim">Which way, as a unit vector.</param>
    /// <param name="room">The room that is in.</param>
    /// <param name="metres">How far it reaches.</param>
    /// <param name="coneCosine">How far off the line a camera may be, as a cosine.</param>
    /// <param name="seconds">How long the camera stays blind.</param>
    /// <param name="events">Where to report it.</param>
    /// <param name="messages">Where to say so.</param>
    public bool JamCameraAhead(Vector3 eye, Vector3 aim, int room, float metres, float coneCosine, float seconds, List<SimEvent> events, List<string> messages)
    {
        int best = -1;
        float bestCosine = coneCosine;
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            if (def.Kind != DeviceKind.Camera || _status[i].State != DeviceState.Working)
            {
                continue;
            }

            Vector3 to = def.Position - eye;
            float distance = to.Length();
            if (distance > metres || distance < 0.05f)
            {
                continue;
            }

            float cosine = Vector3.Dot(to / distance, aim);
            if (cosine > bestCosine && _level.HasLineOfSight(_state, eye, def.Position - to / distance * SightStopsShort, room))
            {
                bestCosine = cosine;
                best = i;
            }
        }

        if (best < 0)
        {
            return false;
        }

        _status[best].State = DeviceState.Jammed;
        _status[best].JamLeft = seconds;
        _status[best].Seen = 0f;
        events.Add(new SimEvent(SimEventKind.CameraJammed, best, _level.Def.Devices[best].Position));
        messages.Add($"CAMERA BLIND FOR {seconds:0} SECONDS");
        return true;
    }

    /// <summary>A pulse disc has gone off: every working camera and microphone within its reach stops for a while (R62).</summary>
    public void PulseNear(Vector3 at, float metres, float seconds, List<SimEvent> events)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            DeviceStatus status = _status[i];

            // One that is jammed already stays so for the longer of the two.
            if (def.Kind is DeviceKind.Camera or DeviceKind.Microphone && status.State is DeviceState.Working or DeviceState.Jammed
                && Vector3.Distance(def.Position, at) <= metres)
            {
                status.State = DeviceState.Jammed;
                status.JamLeft = MathF.Max(status.JamLeft, seconds);
                status.Seen = 0f;
                events.Add(new SimEvent(SimEventKind.CameraJammed, i, def.Position));
            }
        }
    }

    /// <summary>Seconds of holding Use to pull an emergency brake.</summary>
    public const float BrakeUseSeconds = 1.2f;

    /// <summary>True once an emergency brake has been pulled: the sim slows the level to a stop.</summary>
    public bool BrakePulled { get; private set; }

    /// <summary>The door the brake that was pulled lets out by, or −1.</summary>
    public int BrakeDoor { get; private set; } = -1;

    /// <summary>Seconds of holding Use to work a coupling release, and to fill the kettle at a tap. First guesses.</summary>
    public const float CouplingSeconds = 2f;

    /// <inheritdoc cref="CouplingSeconds"/>
    public const float TapSeconds = 1.2f;

    /// <summary>
    /// Set by the sim while a coupling would carry off something the mission still wants: said once at
    /// the lever in place of dropping it, so a second pull is a decision. Empty when there is nothing to say.
    /// </summary>
    public string CouplingCaution { get; set; } = string.Empty;

    private bool _couplingCautioned;
    private int _playerRoom = -1;

    /// <summary>How many times a coupling has been released: the sim watches it to clear the rooms that went.</summary>
    public int Uncouplings { get; private set; }

    /// <summary>Counts an uncoupling done some other way than at the lever: for tests that mark the rooms gone themselves.</summary>
    internal void NoteUncoupled() => Uncouplings++;

    /// <summary>Whether the Travelling Kettle is carried, and whether it has water in it.</summary>
    public bool HasKettle { get; private set; }

    /// <inheritdoc cref="HasKettle"/>
    public bool KettleFull { get; private set; }

    /// <summary>Empties the kettle. Returns false if there was none, or nothing in it.</summary>
    public bool EmptyKettle()
    {
        bool had = HasKettle && KettleFull;
        KettleFull = false;
        return had;
    }
}
