using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Input;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Something carried that opens a card's door without the card (BypassDef; LAIR's Tie Clip). Facing a
// reader the player has no card for, the Gadget button sets it on the reader; a short fuse later it
// goes off, hurting whoever stood too near, and the door is open.
public sealed partial class GameSim
{
    private CommandButtons _previousBypass;
    private int _bypassUsed, _bypassOn = -1;
    private double _bypassAt;
    private bool _bypassHinted;

    /// <summary>How many times the mission's bypass can still be used; 0 where there is none.</summary>
    public int BypassLeft => Level.Def.Mission?.Bypass is BypassDef bypass ? Math.Max(0, bypass.Uses - _bypassUsed) : 0;

    /// <summary>True while one is set on a reader and its fuse is burning.</summary>
    public bool BypassBurning => _bypassOn >= 0;

    private void StepBypass(in PlayerCommand input)
    {
        if (Level.Def.Mission?.Bypass is not BypassDef bypass)
        {
            return;
        }

        bool pressed = input.IsHeld(CommandButtons.Gadget) && (_previousBypass & CommandButtons.Gadget) == 0;
        _previousBypass = input.Buttons;
        if (_bypassOn >= 0 && Seconds >= _bypassAt)
        {
            // It goes: the lock with it, and the door opens.
            int device = _bypassOn;
            _bypassOn = -1;
            DeviceDef reader = Level.Def.Devices[device];
            Explode(reader.Position, bypass.BlastMetres, bypass.BlastDamage);
            Devices.Status[device].Opened = true;
            if (ReaderDoor(reader) is >= 0 and int door)
            {
                State.DoorLocked[door] = false;
                if (Doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
                {
                    Doors.Use(door, Events);
                }
            }

            if (bypass.DoneMessage.Length > 0)
            {
                Messages.Add(bypass.DoneMessage);
            }
        }

        if (PlayerDead || _bypassOn >= 0 || BypassLeft <= 0)
        {
            return;
        }

        int ahead = ReaderAhead(bypass.ReachMetres);
        if (ahead < 0)
        {
            return;
        }

        bool opens = (int)Level.Def.Devices[ahead].Card <= (int)bypass.Upto;
        if (!pressed)
        {
            if (opens && !_bypassHinted && bypass.Hint.Length > 0)
            {
                _bypassHinted = true;
                Messages.Add(bypass.Hint);
            }

            return;
        }

        if (!opens)
        {
            if (bypass.RefusedMessage.Length > 0)
            {
                Messages.Add(bypass.RefusedMessage);
            }

            return;
        }

        _bypassUsed++;
        _bypassOn = ahead;
        _bypassAt = Seconds + bypass.FuseSeconds;
        if (bypass.SetMessage.Length > 0)
        {
            Messages.Add(bypass.SetMessage);
        }
    }

    /// <summary>The door a reader opens, or −1.</summary>
    private int ReaderDoor(DeviceDef reader) => reader.Door is Vector2 at ? Devices.DoorNear(Level, at, reader.Position.Y) : -1;

    /// <summary>
    /// The card reader the player is facing, within reach and in plain sight, that has not opened its
    /// door and wants a card they do not carry; or −1.
    /// </summary>
    private int ReaderAhead(float reach)
    {
        Vector3 eye = ViewEye, forward = new(-MathF.Sin(Player.Yaw), 0f, -MathF.Cos(Player.Yaw));
        int best = -1;
        float nearest = reach;
        for (int i = 0; i < Level.Def.Devices.Count; i++)
        {
            DeviceDef def = Level.Def.Devices[i];
            DeviceStatus status = Devices.Status[i];
            if (def.Kind != DeviceKind.CardReader || status.Opened || status.State == DeviceState.Broken || (int)Devices.Card >= (int)def.Card)
            {
                continue;
            }

            Vector3 to = def.Position - eye;
            float flat = MathF.Sqrt(to.X * to.X + to.Z * to.Z);
            if (flat < nearest && MathF.Abs(to.Y) < 1.5f && (flat < 0.3f || (to.X * forward.X + to.Z * forward.Z) / flat > 0.4f)
                && Level.HasLineOfSight(State, eye, def.Position - Vector3.Normalize(to) * 0.08f, Player.Room))
            {
                nearest = flat;
                best = i;
            }
        }

        return best;
    }
}
