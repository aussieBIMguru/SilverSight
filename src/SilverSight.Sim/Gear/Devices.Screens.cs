using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

/// <summary>What has the player's whole attention: nothing, a terminal's screen, or a safe's dial.</summary>
public enum ScreenMode
{
    /// <summary>Walking about as usual.</summary>
    None,
    /// <summary>At a terminal: the menu takes the controls, and the screen fills the view.</summary>
    Terminal,
    /// <summary>At a safe: the mouse turns the dial.</summary>
    Safe,
}

// Terminals and safes (R8): the two devices that take over the controls. The world never pauses while you
// are at one; you can hear what goes on behind you but not see it, and any hit throws you out.
public sealed partial class Devices
{
    /// <summary>Marks round a safe's dial.</summary>
    public const int DialMarks = 40;

    /// <summary>Marks the dial turns for each radian of look: about nine mouse counts a mark.</summary>
    public const float DialMarksPerRadian = 50f;

    /// <summary>How near a number the dial must rest, in marks, how slow, in marks a second, and for how long, to set it.</summary>
    public const float DialRestMarks = 0.6f;

    /// <inheritdoc cref="DialRestMarks"/>
    public const float DialRestSpeed = 2.5f;

    /// <inheritdoc cref="DialRestMarks"/>
    public const float DialRestSeconds = 0.4f;

    /// <summary>Seconds to sit down at a terminal or a safe.</summary>
    public const float SitSeconds = 0.3f;

    private readonly List<string> _quest = [];
    private float _menuHeld;
    private float _dialSpeed;
    private float _rested;
    private int _lastMark = -1;
    private CommandButtons _screenButtons;

    /// <summary>What has the controls.</summary>
    public ScreenMode Mode { get; private set; }

    /// <summary>The terminal or safe in use, as a device index; −1 for none.</summary>
    public int Active { get; private set; } = -1;

    /// <summary>The menu line picked out on the terminal in use.</summary>
    public int Selected { get; private set; }

    /// <summary>What the terminal's bottom line says: the result of the last thing chosen.</summary>
    public string ScreenNote { get; private set; } = string.Empty;

    /// <summary>Where a safe's dial stands, in marks, 0 to 40.</summary>
    public float Dial { get; private set; }

    /// <summary>How many of the safe's three numbers have been set.</summary>
    public int DialStage => Active >= 0 ? _status[Active].Stage : 0;

    /// <summary>Quest items held: ids of things a mission is about. Never lost.</summary>
    public IReadOnlyList<string> Quest => _quest;

    /// <summary>Throws the player out of whatever screen they are at: called when they are hit, or by the screen's own way out.</summary>
    public void LeaveScreen()
    {
        Mode = ScreenMode.None;
        Active = -1;
        ScreenNote = string.Empty;
    }

    /// <summary>
    /// One step at a terminal or a safe. The body stands still; the controls go here instead. Jump, Aim or
    /// Crouch gets up.
    /// </summary>
    public void StepScreen(in PlayerCommand input, float stepSeconds, List<SimEvent> events, List<string> messages)
    {
        CommandButtons pressed = input.Buttons & ~_screenButtons;
        _screenButtons = input.Buttons;
        if (Active < 0 || (pressed & (CommandButtons.Jump | CommandButtons.Aim | CommandButtons.Crouch)) != 0 || _status[Active].State == DeviceState.Broken)
        {
            LeaveScreen();
            return;
        }

        if (Mode == ScreenMode.Terminal)
        {
            StepTerminal(input, pressed, stepSeconds, events, messages);
        }
        else
        {
            StepSafe(input, stepSeconds, events, messages);
        }
    }

    private void SitDown(int index, ScreenMode mode)
    {
        Mode = mode;
        Active = index;
        Selected = 0;
        ScreenNote = string.Empty;
        _screenButtons = CommandButtons.Use;
        _menuHeld = 0f;
        _rested = 0f;
        _lastMark = -1;
    }

    /// <summary>Up and down the menu with forward and back; Use or Fire chooses. Copying files runs while you stay.</summary>
    private void StepTerminal(in PlayerCommand input, CommandButtons pressed, float stepSeconds, List<SimEvent> events, List<string> messages)
    {
        DeviceDef def = _level.Def.Devices[Active];
        DeviceStatus status = _status[Active];
        if (def.Menu.Length == 0)
        {
            return;
        }

        // One line for each push of the stick; held, it repeats a few times a second.
        float push = MathF.Abs(input.Move.Y) > 0.5f ? MathF.Sign(input.Move.Y) : 0f;
        _menuHeld = push == 0f ? 0f : _menuHeld + stepSeconds;
        if (push != 0f && (_menuHeld <= stepSeconds * 1.5f || _menuHeld > 0.3f))
        {
            _menuHeld = _menuHeld > 0.3f ? stepSeconds * 2f : _menuHeld;
            Selected = (Selected - (int)push + def.Menu.Length) % def.Menu.Length;
            status.Progress = 0f;
        }

        TerminalEntry entry = def.Menu[Selected];
        bool holding = input.IsHeld(CommandButtons.Use) || input.IsHeld(CommandButtons.Fire);
        if (entry.Action == TerminalAction.CopyFiles && entry.Target is not null)
        {
            // Hold to copy; let go and it waits where it got to.
            if (_quest.Contains(entry.Target))
            {
                ScreenNote = "FILES COPIED";
            }
            else if (holding)
            {
                status.Progress = MathF.Min(1f, status.Progress + stepSeconds / MathF.Max(entry.Seconds, 0.1f));
                ScreenNote = "COPYING";
                if (status.Progress >= 1f)
                {
                    TakeQuest(entry.Target, def.Position, events, messages);
                    ScreenNote = "FILES COPIED";
                }
            }

            return;
        }

        if ((pressed & (CommandButtons.Use | CommandButtons.Fire)) == 0)
        {
            return;
        }

        events.Add(new SimEvent(SimEventKind.DeviceUsed, Active, def.Position, Detail: (int)def.Kind));
        switch (entry.Action)
        {
            case TerminalAction.WatchCamera:
                ScreenNote = CameraReport(entry.Target);
                break;

            case TerminalAction.UnlockDoor:
            {
                int door = entry.Door is Vector2 at ? DoorNear(_level, at) : -1;
                if (door >= 0)
                {
                    _state.DoorLocked[door] = false;
                    if (_doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
                    {
                        _doors.Use(door, events);
                    }
                }

                ScreenNote = door >= 0 ? "DOOR UNLOCKED" : "NO SUCH DOOR";
                break;
            }

            case TerminalAction.SwitchPower:
                status.Opened = !status.Opened;
                SwitchLinks(def, powered: !status.Opened);
                ScreenNote = status.Opened ? "POWER OFF" : "POWER ON";
                break;

            case TerminalAction.StopAlarm:
                ScreenNote = _guards.AlarmOn ? "ALARM STOPPED" : "NO ALARM";
                _guards.StopAlarm(events);
                break;
        }
    }

    /// <summary>What a camera can see at this moment, in a word or two: a guard in its view, or nothing.</summary>
    private string CameraReport(string? cameraId)
    {
        int camera = -1;
        for (int i = 0; i < _status.Length; i++)
        {
            if (_level.Def.Devices[i].Id == cameraId && _level.Def.Devices[i].Kind == DeviceKind.Camera)
            {
                camera = i;
            }
        }

        if (camera < 0)
        {
            return "NO SIGNAL";
        }

        DeviceDef def = _level.Def.Devices[camera];
        DeviceStatus status = _status[camera];
        if (status.State != DeviceState.Working)
        {
            return "NO SIGNAL";
        }

        float pitch = CameraPitchDegrees * MathF.PI / 180f;
        Vector3 looks = new(-MathF.Sin(status.Yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(status.Yaw) * MathF.Cos(pitch));
        float cone = MathF.Cos(def.ConeDegrees / 2f * MathF.PI / 180f);
        int seen = 0;
        for (int i = 0; i < _guards.All.Count; i++)
        {
            FigureState body = _guards.BodyOf(i);
            Vector3 to = body.Position + Vector3.UnitY - def.Position;
            float distance = to.Length();
            if (!body.IsDown && distance < def.RangeMetres && Vector3.Dot(to / distance, looks) >= cone
                && _level.HasLineOfSight(_state, def.Position + looks * 0.15f, body.Position + Vector3.UnitY, status.Room))
            {
                seen++;
            }
        }

        return seen == 0 ? "CAMERA: CLEAR" : seen == 1 ? "CAMERA: ONE MAN" : $"CAMERA: {seen} MEN";
    }

    /// <summary>
    /// The safe. Look left and right turns the dial. Each of the three numbers gives a click as the dial
    /// comes onto it; stop on it for a moment and it is set. What has been set is kept if you get up.
    /// </summary>
    private void StepSafe(in PlayerCommand input, float stepSeconds, List<SimEvent> events, List<string> messages)
    {
        DeviceDef def = _level.Def.Devices[Active];
        DeviceStatus status = _status[Active];
        if (status.Opened || status.Stage >= def.Combination.Length)
        {
            OpenSafe(Active, events, messages);
            return;
        }

        float turned = -input.LookYaw * DialMarksPerRadian;
        Dial = ((Dial + turned) % DialMarks + DialMarks) % DialMarks;
        _dialSpeed = MathF.Abs(turned) / stepSeconds;

        // A tick for every mark passed; a heavier click on the number being sought.
        int mark = (int)MathF.Round(Dial) % DialMarks;
        int wanted = def.Combination[status.Stage] % DialMarks;
        if (mark != _lastMark)
        {
            _lastMark = mark;
            events.Add(new SimEvent(SimEventKind.SafeTick, Active, def.Position, Detail: mark == wanted ? 1 : 0));
        }

        float off = MathF.Abs(MathF.IEEERemainder(Dial - wanted, DialMarks));
        _rested = off <= DialRestMarks && _dialSpeed <= DialRestSpeed ? _rested + stepSeconds : 0f;
        if (_rested < DialRestSeconds)
        {
            return;
        }

        _rested = 0f;
        status.Stage++;
        events.Add(new SimEvent(SimEventKind.SafeNumberSet, Active, def.Position, Detail: status.Stage));
        if (status.Stage >= def.Combination.Length)
        {
            OpenSafe(Active, events, messages);
        }
    }

    private void OpenSafe(int index, List<SimEvent> events, List<string> messages)
    {
        DeviceDef def = _level.Def.Devices[index];
        DeviceStatus status = _status[index];
        if (!status.Opened)
        {
            status.Opened = true;
            events.Add(new SimEvent(SimEventKind.DeviceUsed, index, def.Position, Detail: (int)def.Kind));
            messages.Add("SAFE OPEN");
            if (def.Holds is not null)
            {
                TakeQuest(def.Holds, def.Position, events, messages);
            }
        }

        LeaveScreen();
    }

    /// <summary>A quest item comes into the player's hands: listed, and never lost.</summary>
    private void TakeQuest(string id, Vector3 at, List<SimEvent> events, List<string> messages)
    {
        if (_quest.Contains(id))
        {
            return;
        }

        _quest.Add(id);
        events.Add(new SimEvent(SimEventKind.ItemPickedUp, -1, at, Detail: (int)ItemKind.Quest));
        messages.Add("TAKEN: " + QuestName(id));
    }

    /// <summary>
    /// A number that changes whenever what is carried changes, so a list of it need only be rebuilt then.
    /// </summary>
    public int InventoryStamp =>
        (int)Card + (HasDecoder ? 8 : 0) + (HasJammer ? 16 : 0) + (HasCopier ? 32 : 0)
        + Bugs * 64 + Trackers * 512 + Charges * 4096 + _keys.Count * 32768 + _quest.Count * 1048576;

    /// <summary>What the player carries, one line each, in the order it is shown: gadgets, card, keys, quest items.</summary>
    /// <param name="into">The list to fill; emptied first.</param>
    public void ListInventory(List<string> into)
    {
        into.Clear();
        if (HasDecoder)
        {
            into.Add("DECODER");
        }

        if (HasJammer)
        {
            into.Add("JAMMER");
        }

        if (HasCopier)
        {
            into.Add("DATA COPIER");
        }

        AddCounted(into, "BUG", Bugs);
        AddCounted(into, "TRACKER", Trackers);
        AddCounted(into, "CHARGE", Charges);
        if (Card != CardLevel.None)
        {
            into.Add(Card.ToString().ToUpperInvariant() + " CARD");
        }

        foreach (string key in _keys)
        {
            into.Add("KEY: " + QuestName(key));
        }

        foreach (string quest in _quest)
        {
            into.Add(QuestName(quest));
        }
    }

    private static void AddCounted(List<string> into, string name, int count)
    {
        if (count > 0)
        {
            into.Add(count == 1 ? name : $"{name} X{count}");
        }
    }

    /// <summary>A quest item's name for the screen: the last part of its id, in capitals.</summary>
    public static string QuestName(string id) => id[(id.LastIndexOf('.') + 1)..].Replace('_', ' ').ToUpperInvariant();
}
