using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A building's lights cut in one moment (PowerCutDef), and the goggles for seeing in what is left
// (GogglesDef). CHAMBERS, R44. Every number is a first guess until played.
public sealed partial class GameSim
{
    /// <summary>Seconds the goggles take to come down over the eyes, or go up.</summary>
    public const float GogglesSeconds = 0.5f;

    /// <summary>How many times longer a flash whites out somebody who has them on.</summary>
    public const float GogglesFlashScale = 1.6f;

    private bool[]? _powerOff;
    private bool[][]? _wentOut;
    private bool[]? _afterCut;
    private CommandButtons _previousGoggles;
    private bool _gogglesHinted;

    /// <summary>True while the goggles are down, or on their way down.</summary>
    public bool GogglesOn { get; private set; }

    /// <summary>How far down they are: 0 up, 1 over the eyes.</summary>
    public float GogglesDown { get; private set; }

    /// <summary>Whether the mission has goggles and the player has them to hand.</summary>
    public bool HasGoggles => Level.Def.Mission?.Goggles is GogglesDef goggles && (goggles.Item is null || Devices.Quest.Contains(goggles.Item));

    /// <summary>Whether a power cut is in force, by its id.</summary>
    public bool PowerIsOff(string id) => CutIndex(id) is >= 0 and int cut && _powerOff is not null && _powerOff[cut];

    /// <summary>
    /// Cuts a building's power or puts it back, by the cut's id: whatever asks, a breaker, an objective or a
    /// script. A lamp that was broken before or during it stays dark. Returns true if that changed anything.
    /// </summary>
    public bool SetPower(string id, bool on)
    {
        int cut = CutIndex(id);
        if (cut < 0)
        {
            return false;
        }

        PowerCutDef[] cuts = Level.Def.Mission!.PowerCuts;
        _powerOff ??= new bool[cuts.Length];
        _wentOut ??= new bool[cuts.Length][];
        if (_powerOff[cut] == !on)
        {
            return false;
        }

        _powerOff[cut] = !on;
        PowerCutDef def = cuts[cut];
        bool[] went = _wentOut[cut] ??= new bool[Level.Lamps.Count];
        for (int room = 0; room < Level.Rooms.Count; room++)
        {
            if (Darkens(def, room))
            {
                State.AmbientShare[room] = on ? 1f : def.AmbientShare;
            }
        }

        for (int lamp = 0; lamp < went.Length; lamp++)
        {
            if (on)
            {
                State.LampLit[lamp] |= went[lamp];
                went[lamp] = false;
            }
            else if (State.LampLit[lamp] && Darkens(def, Level.Lamps[lamp].Room) && Array.IndexOf(def.Keeps, Level.Lamps[lamp].Def.Id) < 0)
            {
                went[lamp] = true;
                State.LampLit[lamp] = false;
            }
        }

        Events.Add(new SimEvent(SimEventKind.PowerSwitched, cut, Player.Position, on ? 1f : 0f));
        if (!on && def.Message.Length > 0)
        {
            Messages.Add(def.Message);
            if (HasGoggles && !GogglesOn)
            {
                // Told when they were picked up, with the lights on; it is now that it is wanted.
                Messages.Add(Level.Def.Mission!.Goggles!.Hint);
            }
        }

        return true;
    }

    private bool Darkens(PowerCutDef cut, int room) => room >= 0
        && (cut.Rooms.Length == 0 ? !Level.Rooms[room].Def.OpenSky : Array.IndexOf(cut.Rooms, Level.Rooms[room].Def.Id) >= 0);

    private int CutIndex(string id)
    {
        PowerCutDef[] cuts = Level.Def.Mission?.PowerCuts ?? [];
        for (int i = 0; i < cuts.Length; i++)
        {
            if (cuts[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private void StepPower()
    {
        PowerCutDef[] cuts = Level.Def.Mission?.PowerCuts ?? [];
        for (int i = 0; i < cuts.Length; i++)
        {
            PowerCutDef cut = cuts[i];
            if (cut.Breaker is string breaker)
            {
                for (int d = 0; d < Devices.Status.Count; d++)
                {
                    if (Level.Def.Devices[d].Id == breaker)
                    {
                        // A box shot to pieces takes the power with it, and it stays gone.
                        SetPower(cut.Id, Devices.Status[d].State == DeviceState.Working);
                    }
                }
            }

            _afterCut ??= new bool[cuts.Length];
            if (!_afterCut[i] && ((cut.After is string after && (cut.AfterSeconds > 0f ? ObjectiveDoneFor(after, cut.AfterSeconds) : Mission.StateOf(after) == ObjectiveState.Done))
                || (cut.WhenClockOut is string clock && ClockOutFor(clock, cut.AfterSeconds))))
            {
                _afterCut[i] = true;
                SetPower(cut.Id, on: false);
            }

            if (cut.Emergency is EmergencyDef emergency && !(_emergencyLit ??= new bool[cuts.Length])[i] && PowerIsOff(cut.Id) && ObjectiveDoneFor(emergency.After, emergency.AfterSeconds))
            {
                LightEmergency(i, emergency);
            }
        }

        BellDef[] bells = Level.Def.Mission?.Bells ?? [];
        _bellRang ??= new bool[bells.Length];
        for (int i = 0; i < bells.Length; i++)
        {
            if (!_bellRang[i] && ObjectiveDoneFor(bells[i].After, bells[i].AfterSeconds))
            {
                _bellRang[i] = true;
                Guards.RaiseAlarmAt(Player.Position, Player.Room, Events);
            }
        }
    }

    private bool[]? _bellRang;

    private bool[]? _emergencyLit;

    /// <summary>True once any emergency lighting is up (<see cref="EmergencyDef"/>).</summary>
    public bool EmergencyLit => _emergencyLit is not null && Array.IndexOf(_emergencyLit, true) >= 0;

    /// <summary>
    /// Whether the player is somewhere too bright for night vision: under emergency lamps, or in a room the goggles' own record names
    /// (<see cref="GogglesDef.TooBrightIn"/>). Gavin, 30 Dec 2026: "em lighting should overload your nigt vision".
    /// </summary>
    public bool TooBrightForGoggles
    {
        get
        {
            if (Player.Room < 0 || Level.Def.Mission is not { Goggles: GogglesDef goggles } mission)
            {
                return false;
            }

            string room = Level.Rooms[Player.Room].Def.Id;
            bool bright = Array.IndexOf(goggles.TooBrightIn, room) >= 0;
            for (int i = 0; _emergencyLit is not null && !bright && i < _emergencyLit.Length; i++)
            {
                bright = _emergencyLit[i] && Array.IndexOf(mission.PowerCuts[i].Emergency!.Rooms, room) >= 0;
            }

            return bright;
        }
    }

    private void LightEmergency(int cut, EmergencyDef emergency)
    {
        _emergencyLit![cut] = true;
        for (int lamp = 0; lamp < Level.Lamps.Count; lamp++)
        {
            State.LampLit[lamp] |= Array.IndexOf(emergency.Lamps, Level.Lamps[lamp].Def.Id) >= 0;
        }

        for (int room = 0; room < Level.Rooms.Count; room++)
        {
            if (Array.IndexOf(emergency.Rooms, Level.Rooms[room].Def.Id) >= 0)
            {
                State.AmbientShare[room] = emergency.AmbientShare;
            }
        }

        Events.Add(new SimEvent(SimEventKind.PowerSwitched, cut, Player.Position, 1f));
        if (emergency.Message.Length > 0)
        {
            Messages.Add(emergency.Message);
        }
    }

    private void StepGoggles(in PlayerCommand input, float stepSeconds)
    {
        bool pressed = input.IsHeld(CommandButtons.Gadget) && (_previousGoggles & CommandButtons.Gadget) == 0;
        _previousGoggles = input.Buttons;
        if (!HasGoggles)
        {
            return;
        }

        if (!_gogglesHinted)
        {
            _gogglesHinted = true;
            Messages.Add(Level.Def.Mission!.Goggles!.Hint);
        }

        if (pressed && !PlayerDead)
        {
            GogglesOn = !GogglesOn;
            Events.Add(new SimEvent(SimEventKind.GogglesSwitched, -1, Player.Eye, GogglesOn ? 1f : 0f));
        }

        float by = stepSeconds / GogglesSeconds;
        GogglesDown = Math.Clamp(GogglesDown + (GogglesOn ? by : -by), 0f, 1f);
    }
}