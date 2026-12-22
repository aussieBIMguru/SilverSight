using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

/// <summary>What a device is doing.</summary>
public enum DeviceState
{
    /// <summary>Working as it should.</summary>
    Working,
    /// <summary>No power, or its wire cut. A breaker box can bring it back if power was all it lacked.</summary>
    Off,
    /// <summary>A camera blinded by the jammer for a while.</summary>
    Jammed,
    /// <summary>Shot. It never works again.</summary>
    Broken,
}

/// <summary>What changes about one device while the level runs.</summary>
public sealed class DeviceStatus
{
    /// <summary>What it is doing.</summary>
    public DeviceState State { get; internal set; }

    /// <summary>How far through being used it is, 0..1. Long jobs keep their progress if you let go.</summary>
    public float Progress { get; internal set; }

    /// <summary>For a reader or lock: true once it has opened its door.</summary>
    public bool Opened { get; internal set; }

    /// <summary>For a camera: which way it points now, in radians.</summary>
    public float Yaw { get; internal set; }

    /// <summary>For a camera: how sure it is that it sees someone, 0..1. At 1 it raises the alarm.</summary>
    public float Seen { get; internal set; }

    /// <summary>For a camera: seconds of jamming left.</summary>
    public float JamLeft { get; internal set; }

    /// <summary>True when its wire was cut by hand, which a breaker can't undo.</summary>
    public bool Cut { get; internal set; }

    /// <summary>For a safe: how many of its numbers have been set. Kept if you get up and come back.</summary>
    public int Stage { get; internal set; }

    /// <summary>For a plant spot: true once its gadget is on it.</summary>
    public bool Planted { get; internal set; }

    /// <summary>For a planted charge: seconds to the bang. For a planted copier: seconds until it has finished.</summary>
    public float Timer { get; internal set; }

    /// <summary>For a planted copier: true when it has finished and waits to be collected.</summary>
    public bool Ready { get; internal set; }

    internal float BeepIn;
    internal float QuietFor;
    internal int Door = -1;
    internal int Room = -1;
}

/// <summary>What pressing Use would do right now: the one prompt on screen.</summary>
/// <param name="Text">What it says, or empty for nothing in reach.</param>
/// <param name="Progress">How far through a job that takes time, 0..1.</param>
/// <param name="Possible">False when it names something you lack ("Needs amber card").</param>
public readonly record struct UsePrompt(string Text, float Progress, bool Possible)
{
    /// <summary>Nothing in reach.</summary>
    public static UsePrompt None => new(string.Empty, 0f, false);
}

/// <summary>
/// Everything you can pick up, use, jam, switch or break (ENGINE §8): the items you carry, and the devices
/// in the level with their states and links. Using something takes real time and the world never pauses.
/// </summary>
/// <remarks>What devices do each step (cameras, microphones, spotlights) is in <c>Devices.Watch.cs</c>.</remarks>
public sealed partial class Devices
{
    /// <summary>How near an item you must walk to pick it up, in metres.</summary>
    public const float PickUpMetres = 0.8f;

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

    /// <summary>A bullet landing this close to a device, or a spotlight's lamp, breaks it, in metres.</summary>
    public const float HitRadius = 0.3f;

    /// <summary>How far off the view's centre a device may be and still be the one Use works, as a cosine (about 35°).</summary>
    public const float UseConeCosine = 0.82f;

    private readonly Level _level;
    private readonly LevelState _state;
    private readonly Doors _doors;
    private readonly Guards _guards;
    private readonly DeviceStatus[] _status;
    private readonly bool[] _itemTaken;
    private readonly bool[] _cardDropped;
    private readonly HashSet<string> _keys = new(StringComparer.Ordinal);
    private readonly List<(CardLevel Card, Vector3 Position)> _looseCards = [];
    private int _target = -1;

    /// <summary>Sets up every device and item in a level.</summary>
    public Devices(Level level, LevelState state, Doors doors, Guards guards)
    {
        _level = level;
        _state = state;
        _doors = doors;
        _guards = guards;
        _itemTaken = new bool[level.Def.Items.Count];
        _cardDropped = new bool[guards.All.Count];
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
                Door = def.Door is Vector2 at ? DoorNear(level, at) : -1,
            };
        }
    }

    /// <summary>The best keycard carried.</summary>
    public CardLevel Card { get; private set; }

    /// <summary>Whether the decoder is carried.</summary>
    public bool HasDecoder { get; private set; }

    /// <summary>Whether the jammer is carried.</summary>
    public bool HasJammer { get; private set; }

    /// <summary>The metal keys carried, by id.</summary>
    public IReadOnlyCollection<string> Keys => _keys;

    /// <summary>The state of each device, in the level's order.</summary>
    public IReadOnlyList<DeviceStatus> Status => _status;

    /// <summary>Whether each of the level's items has been picked up.</summary>
    public IReadOnlyList<bool> ItemTaken => _itemTaken;

    /// <summary>Keycards dropped by guards who went down, not yet picked up.</summary>
    public IReadOnlyList<(CardLevel Card, Vector3 Position)> LooseCards => _looseCards;

    /// <summary>What Use would do now.</summary>
    public UsePrompt Prompt { get; private set; } = UsePrompt.None;

    /// <summary>The door nearest a plan point, within a metre; −1 if none.</summary>
    public static int DoorNear(Level level, Vector2 at)
    {
        int nearest = -1;
        float best = 1f;
        for (int door = 0; door < level.Doors.Count; door++)
        {
            Portal portal = level.Portals[level.Doors[door]];
            float distance = Vector2.Distance((portal.A + portal.B) / 2f, at);
            if (distance < best)
            {
                best = distance;
                nearest = door;
            }
        }

        return nearest;
    }

    /// <summary>Gives the player an item directly: for tests, and for bays that start you equipped.</summary>
    public void Give(ItemKind kind, CardLevel card = CardLevel.None, string? key = null)
    {
        switch (kind)
        {
            case ItemKind.Card:
                Card = (CardLevel)Math.Max((int)Card, (int)card);
                break;
            case ItemKind.Key when key is not null:
                _keys.Add(key);
                break;
            case ItemKind.Decoder:
                HasDecoder = true;
                break;
            case ItemKind.Jammer:
                HasJammer = true;
                break;
            case ItemKind.Bug:
                Bugs++;
                break;
            case ItemKind.Tracker:
                Trackers++;
                break;
            case ItemKind.Charge:
                Charges++;
                break;
            case ItemKind.Copier:
                HasCopier = true;
                break;
            case ItemKind.Code when key is not null:
                // A safe's combination on a slip of paper: kept with the keys, by its id.
                _keys.Add(key);
                break;
            case ItemKind.Quest when key is not null && !_quest.Contains(key):
                _quest.Add(key);
                break;
        }
    }

    /// <summary>Bugs, trackers and charges carried.</summary>
    public int Bugs { get; private set; }

    /// <inheritdoc cref="Bugs"/>
    public int Trackers { get; private set; }

    /// <inheritdoc cref="Bugs"/>
    public int Charges { get; private set; }

    /// <summary>Whether the data copier is carried (not planted somewhere).</summary>
    public bool HasCopier { get; private set; }

    /// <summary>
    /// One step: pick up what the player walks over, find what Use would work, work it while Use is held,
    /// and run the cameras, microphones and spotlights. Returns true if Use was taken by a device, so the
    /// caller doesn't also open a door with the same press.
    /// </summary>
    public bool Step(
        in PlayerSeen player, bool useHeld, bool usePressed, float stepSeconds, double seconds, List<SimEvent> events, List<string> messages)
    {
        PickUp(player.Feet, events, messages);
        DropCardsOfFallenGuards();
        Watch(player, stepSeconds, seconds, events);
        WatchLasers(player, stepSeconds, seconds, events);
        if (Mode != ScreenMode.None)
        {
            // At a terminal or a safe: that has the controls, and anyone who sees you at it knows what you are.
            _guards.CaughtInSpotlight();
            Prompt = UsePrompt.None;
            return true;
        }

        int target = player.Alive ? FindTarget(player) : -1;
        if (target != _target && _target >= 0 && _level.Def.Devices[_target].Kind != DeviceKind.CardReader)
        {
            // Walked away from a short job: it starts again. A reader being decoded keeps its progress.
            _status[_target].Progress = 0f;
        }

        _target = target;
        if (target < 0)
        {
            Prompt = UsePrompt.None;
            return false;
        }

        (string text, float needed, bool possible) = WhatUseDoes(target);
        DeviceStatus status = _status[target];
        if (!possible || !useHeld)
        {
            if (usePressed && !possible)
            {
                events.Add(new SimEvent(SimEventKind.Refused, target, _level.Def.Devices[target].Position));
            }

            Prompt = new UsePrompt(text, needed > 0f ? status.Progress : 0f, possible);
            return useHeld || usePressed;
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
            Work(target, events, messages);
        }

        Prompt = new UsePrompt(text, status.Progress, true);
        return true;
    }

    /// <summary>
    /// A bullet has struck the world here. A device or a spotlight's lamp this close is broken, and leaves a
    /// trace for a guard to find. Returns true if something broke.
    /// </summary>
    public bool OnBulletHit(Vector3 point, List<SimEvent> events)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            if (_status[i].State == DeviceState.Broken || Vector3.DistanceSquared(def.Position, point) > HitRadius * HitRadius)
            {
                continue;
            }

            _status[i].State = DeviceState.Broken;
            _status[i].Seen = 0f;

            // A reader or lock that has been shot jams its door shut, for good.
            if (def.Kind is DeviceKind.CardReader or DeviceKind.KeyLock && _status[i].Door >= 0)
            {
                _state.DoorLocked[_status[i].Door] = true;
            }

            events.Add(new SimEvent(SimEventKind.DeviceBroken, i, def.Position, Detail: (int)def.Kind));
            _guards.AddTrace(def.Position, _status[i].Room, loud: true);
            return true;
        }

        for (int i = 0; i < _level.MovingLights.Count; i++)
        {
            MovingLight light = _level.MovingLights[i];
            if (light.Def.Spotlight && !_state.MovingLightOff[i] && Vector3.DistanceSquared(light.Def.Position, point) < HitRadius * HitRadius * 2f)
            {
                _state.MovingLightOff[i] = true;
                _lampShot |= 1UL << i;
                events.Add(new SimEvent(SimEventKind.SpotlightBroken, i, light.Def.Position));
                _guards.AddTrace(light.Def.Position, light.Room, loud: true);
                return true;
            }
        }

        return false;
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

        if (_state.DoorLocked[door])
        {
            why = "LOCKED";
            return false;
        }

        // One way: only from the side its room A is on.
        if (def.OneWay)
        {
            Vector2 intoA = _level.Rooms[portal.RoomA].Edges[portal.EdgeA].InwardNormal;
            if (Vector2.Dot(playerPlan - (portal.A + portal.B) / 2f, intoA) < 0f)
            {
                why = "NO HANDLE THIS SIDE";
                return false;
            }
        }

        return true;
    }

    /// <summary>Walking over an item takes it.</summary>
    private void PickUp(Vector3 feet, List<SimEvent> events, List<string> messages)
    {
        for (int i = 0; i < _itemTaken.Length; i++)
        {
            ItemDef item = _level.Def.Items[i];
            Vector3 to = item.Position - feet;
            if (_itemTaken[i] || MathF.Abs(to.Y) > 1.6f || to.X * to.X + to.Z * to.Z > PickUpMetres * PickUpMetres)
            {
                continue;
            }

            _itemTaken[i] = true;
            Give(item.Kind, item.Card, item.Id);
            events.Add(new SimEvent(SimEventKind.ItemPickedUp, i, item.Position, Detail: (int)item.Kind));
            messages.Add(NameOf(item.Kind, item.Card));
        }

        for (int i = _looseCards.Count - 1; i >= 0; i--)
        {
            Vector3 to = _looseCards[i].Position - feet;
            if (MathF.Abs(to.Y) < 1.6f && to.X * to.X + to.Z * to.Z <= PickUpMetres * PickUpMetres)
            {
                Give(ItemKind.Card, _looseCards[i].Card);
                events.Add(new SimEvent(SimEventKind.ItemPickedUp, -1, _looseCards[i].Position, Detail: (int)ItemKind.Card));
                messages.Add(NameOf(ItemKind.Card, _looseCards[i].Card));
                _looseCards.RemoveAt(i);
            }
        }
    }

    /// <summary>A guard who carried a card and has gone down leaves it lying by him.</summary>
    private void DropCardsOfFallenGuards()
    {
        for (int i = 0; i < _cardDropped.Length; i++)
        {
            GuardState guard = _guards.All[i];
            if (!_cardDropped[i] && guard.Def.Carries != CardLevel.None && guard.Mind == GuardMind.Down)
            {
                _cardDropped[i] = true;
                _looseCards.Add((guard.Def.Carries, _guards.BodyOf(i).Position + new Vector3(0.35f, 0f, 0.2f)));
            }
        }
    }

    /// <summary>What an item is called on screen.</summary>
    public static string NameOf(ItemKind kind, CardLevel card) => kind switch
    {
        ItemKind.Card => $"{card.ToString().ToUpperInvariant()} KEYCARD",
        ItemKind.Key => "KEY",
        ItemKind.Decoder => "DECODER",
        ItemKind.Jammer => "JAMMER",
        ItemKind.Bug => "BUG",
        ItemKind.Tracker => "TRACKER",
        ItemKind.Copier => "DATA COPIER",
        ItemKind.Charge => "CHARGE",
        ItemKind.Code => "COMBINATION",
        _ => "ITEM",
    };

    /// <summary>The device Use would work: the nearest in reach and roughly ahead, in plain sight.</summary>
    private int FindTarget(in PlayerSeen player)
    {
        Vector3 forward = new(-MathF.Sin(player.Yaw), 0f, -MathF.Cos(player.Yaw));
        int best = -1;
        float nearest = float.MaxValue;
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            float reach = def.Kind == DeviceKind.Camera ? JammerReachMetres : ReachMetres;
            Vector3 to = def.Position - player.Eye;
            float distance = to.Length();
            Vector3 flat = new(to.X, 0f, to.Z);
            bool ahead = flat.LengthSquared() < 0.01f || Vector3.Dot(Vector3.Normalize(flat), forward) >= UseConeCosine;
            if (_status[i].State == DeviceState.Broken || distance > reach || distance >= nearest || !ahead)
            {
                continue;
            }

            if (_level.HasLineOfSight(_state, player.Eye, def.Position - Vector3.Normalize(to) * 0.12f, player.Room))
            {
                nearest = distance;
                best = i;
            }
        }

        return best;
    }

    /// <summary>What Use does to a device now: the words for the prompt, how long it takes, and whether you can.</summary>
    private (string Text, float Seconds, bool Possible) WhatUseDoes(int index)
    {
        DeviceDef def = _level.Def.Devices[index];
        DeviceStatus status = _status[index];
        switch (def.Kind)
        {
            case DeviceKind.CardReader:
                if (status.Opened)
                {
                    return ("UNLOCKED", 0f, false);
                }

                if ((int)Card >= (int)def.Card)
                {
                    return ("USE CARD", CardSeconds, true);
                }

                return HasDecoder ? ("DECODE LOCK", DecoderSeconds, true) : ($"NEEDS {def.Card.ToString().ToUpperInvariant()} CARD", 0f, false);

            case DeviceKind.KeyLock:
                return status.Opened ? ("UNLOCKED", 0f, false)
                    : def.Key is not null && _keys.Contains(def.Key) ? ("USE KEY", KeySeconds, true)
                    : ("NEEDS KEY", 0f, false);

            case DeviceKind.Camera:
                return status.State != DeviceState.Working ? (string.Empty, 0f, false)
                    : HasJammer ? ("JAM CAMERA", JamUseSeconds, true)
                    : (string.Empty, 0f, false);

            case DeviceKind.Microphone:
                return status.Cut ? (string.Empty, 0f, false) : ("CUT WIRE", CutWireSeconds, true);

            case DeviceKind.BreakerBox:
                return (status.State == DeviceState.Working ? "CUT POWER" : "RESTORE POWER", BreakerSeconds, true);

            case DeviceKind.Terminal:
                return status.State == DeviceState.Working ? ("USE TERMINAL", SitSeconds, true) : ("NO POWER", 0f, false);

            case DeviceKind.Safe:
                return status.Opened ? ("EMPTY", 0f, false)
                    : def.Key is not null && _keys.Contains(def.Key) ? ("OPEN SAFE", KeySeconds, true)
                    : ("CRACK SAFE", SitSeconds, true);

            case DeviceKind.PlantSpot:
                return WhatPlantingDoes(def, status);

            default:
                return (string.Empty, 0f, false);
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
                messages.Add(status.State == DeviceState.Working ? "POWER ON" : "POWER OFF");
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
        }
    }

    /// <summary>
    /// A breaker box switches what it is linked to. Cutting the power leaves a dark camera or spotlight for a
    /// guard to wonder at; things that are broken, or whose wire was cut by hand, stay as they are.
    /// </summary>
    /// <param name="breaker">The device doing the switching: a breaker box, a terminal or a dead generator.</param>
    /// <param name="powered">On or off.</param>
    /// <param name="forGood">True when the source of power is gone: nothing brings these back.</param>
    private void SwitchLinks(DeviceDef breaker, bool powered, bool forGood = false)
    {
        foreach (string id in breaker.Links)
        {
            for (int i = 0; i < _level.Def.Lasers.Count; i++)
            {
                if (_level.Def.Lasers[i].Id == id && !_laserDead[i])
                {
                    _laserOff[i] = !powered;
                    _laserDead[i] = forGood;
                }
            }

            for (int i = 0; i < _status.Length; i++)
            {
                DeviceStatus linked = _status[i];
                if (_level.Def.Devices[i].Id != id || linked.State == DeviceState.Broken || linked.Cut)
                {
                    continue;
                }

                linked.State = powered ? DeviceState.Working : DeviceState.Off;
                linked.Cut = forGood;
                linked.Seen = 0f;
                if (Active == i && !powered)
                {
                    LeaveScreen();
                }
                if (!powered)
                {
                    _guards.AddTrace(_level.Def.Devices[i].Position, linked.Room, loud: false);
                }
            }

            for (int i = 0; i < _level.MovingLights.Count; i++)
            {
                MovingLight light = _level.MovingLights[i];
                if (light.Def.Id != id || (_lampShot & (1UL << i)) != 0)
                {
                    continue;
                }

                _state.MovingLightOff[i] = !powered;
                _lampShot |= forGood ? 1UL << i : 0UL;
                if (!powered)
                {
                    _guards.AddTrace(light.Def.Position, light.Room, loud: false);
                }
            }
        }
    }
}
