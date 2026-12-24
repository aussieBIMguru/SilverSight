using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

// What a place under siege has (SAFEHOUSE, R18): bars on doors, a stove to burn papers in, and charges
// that wait for someone to walk into them. All numbers are first guesses until played.
public sealed partial class Devices
{
    /// <summary>Seconds of holding Use to drop a bar across a door, and to lift it again.</summary>
    public const float BarSeconds = 0.8f;

    /// <summary>Seconds of holding Use at a stove to burn the papers, unless the stove gives its own.</summary>
    public const float BurnSeconds = 8f;

    /// <summary>How near a trip charge someone hostile must come to set it off, in metres.</summary>
    public const float TripMetres = 2.2f;

    /// <summary>Seconds after a trip charge is set before it is armed.</summary>
    public const float TripArmSeconds = 2f;

    /// <summary>
    /// Which side of a barred door its bar is on: a point in plan a little way from the door on the
    /// bar's side, or null if the door has no bar. The other side is the one it is forced from.
    /// </summary>
    public Vector2? BarSideOf(int door)
    {
        for (int i = 0; i < _status.Length; i++)
        {
            DeviceDef def = _level.Def.Devices[i];
            if (def.Kind == DeviceKind.DoorBar && _status[i].Door == door)
            {
                return new Vector2(def.Position.X, def.Position.Z);
            }
        }

        return null;
    }

    private int _playerRoom = -1;

    /// <summary>How many doors have been barred so far, and how many bars have been broken: for a report, and for tests.</summary>
    public int BarsDropped { get; private set; }

    /// <inheritdoc cref="BarsDropped"/>
    public int BarsBroken { get; private set; }

    /// <summary>Whether a door bar is down across its door just now. The index is the device's in the level.</summary>
    public bool IsBarDown(int device) => _status[device].Door >= 0 && _state.DoorBarred[_status[device].Door];

    /// <summary>How near to breaking a door bar is, 0 to 1: the share of its limit it has been forced for.</summary>
    public float BarStrain(int device, float holdSeconds) =>
        _status[device].Door >= 0 && holdSeconds > 0f ? MathF.Min(1f, _state.BarForced[_status[device].Door] / holdSeconds) : 0f;

    /// <summary>
    /// A bar is worked from its own room, and dropped only across a door that is shut. It used to shut
    /// an open door and bar it in one go, from anywhere in reach: drop it and step through as the door
    /// swung to, and you were on the far side of a barred door with nobody able to force or lift it
    /// (second hostile review, 25 Dec 2026).
    /// </summary>
    private (string Text, float Seconds, UseAnswer Answer) WhatTheBarDoes(DeviceStatus status) =>
        status.Door < 0 || _playerRoom != status.Room ? (string.Empty, 0f, UseAnswer.Nothing)
        : _state.DoorBarred[status.Door] ? ("LIFT THE BAR", BarSeconds, UseAnswer.Possible)
        : _doors.Phase(status.Door) != DoorPhase.Closed ? ("SHUT THE DOOR FIRST", 0f, UseAnswer.Lacking)
        : ("BAR THE DOOR", BarSeconds, UseAnswer.Possible);

    /// <summary>
    /// Someone on the bar's own side lifts it: an attacker who has come round, or been shut in. The
    /// sim calls this; the bar is not broken and can be dropped again.
    /// </summary>
    public void LiftBar(int door, List<string> messages)
    {
        if (door >= 0 && _state.DoorBarred[door])
        {
            _state.DoorBarred[door] = false;
            _state.BarForced[door] = 0f;
            messages.Add("THEY HAVE LIFTED A BAR");
        }
    }

    /// <summary>Drops the bar across its shut door, or lifts it.</summary>
    private void WorkTheBar(DeviceStatus status, List<SimEvent> events, List<string> messages)
    {
        int door = status.Door;
        if (door < 0)
        {
            return;
        }

        if (_state.DoorBarred[door])
        {
            _state.DoorBarred[door] = false;
            messages.Add("BAR LIFTED");
            return;
        }

        if (_doors.Phase(door) != DoorPhase.Closed || _playerRoom != status.Room)
        {
            return;
        }

        _state.DoorBarred[door] = true;
        _state.BarForced[door] = 0f;
        BarsDropped++;
        messages.Add("DOOR BARRED");
    }

    /// <summary>
    /// A bar gives way: the door is no longer barred, it is thrown open, and the bar is broken for good.
    /// The sim calls this when a door has been forced for long enough.
    /// </summary>
    public void BreakBar(int door, List<SimEvent> events, List<string> messages)
    {
        if (door < 0 || !_state.DoorBarred[door])
        {
            return;
        }

        _state.DoorBarred[door] = false;
        _state.BarForced[door] = 0f;
        BarsBroken++;
        for (int i = 0; i < _status.Length; i++)
        {
            if (_level.Def.Devices[i].Kind == DeviceKind.DoorBar && _status[i].Door == door)
            {
                _status[i].State = DeviceState.Broken;
            }
        }

        if (_doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
        {
            _doors.Use(door, events);
        }

        messages.Add("A BAR HAS GIVEN WAY");
    }
}
