using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Input;
using SilverSight.Sim.Player;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// The Use button on plain things: wall buttons and doors. Devices get first refusal (GameSim.Step), so a
// press on a reader never also opens the door beside it.
public sealed partial class GameSim
{
    /// <summary>How far short of a button the line of sight to it stops, in metres: it is on a wall, not in it.</summary>
    private const float ButtonSightStopsShort = 0.1f;

    // Buttons that were down when the player left a terminal or a safe, until each is let go. A screen
    // takes the controls, so the body and the guns never saw those buttons go down: without this, the
    // trigger held to copy files would fire the gun the moment a hit threw you out.
    private CommandButtons _heldFromScreen;

    private bool _reloadNextStep;

    /// <summary>The doors that have been tried and were shut to the player, or null before the first of them.</summary>
    private bool[]? _doorsRefused;

    /// <summary>Whether the player has been turned away by any of the doors at these places, on the ground floor (<see cref="RadioCueDef.WhenRefusedAt"/>).</summary>
    private bool RefusedAt(Vector2[] doorways)
    {
        if (_doorsRefused is null)
        {
            return false;
        }

        foreach (Vector2 doorway in doorways)
        {
            if (Gear.Devices.DoorNear(Level, doorway, 0f) is >= 0 and int door && _doorsRefused[door])
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    /// When true, a press of Use with nothing in reach to use is a press of Reload instead: the gamepad's
    /// one button for both (BRIEF §5). The host sets it from the device in use.
    /// </summary>
    public bool UseAlsoReloads { get; set; }

    /// <summary>
    /// Takes out of a command the buttons that are still down from a terminal or a safe. Each comes back
    /// once it has been let go.
    /// </summary>
    private PlayerCommand WithoutButtonsHeldFromScreen(in PlayerCommand input, bool atScreen)
    {
        if (atScreen)
        {
            _heldFromScreen = input.Buttons;
            return input;
        }

        _heldFromScreen &= input.Buttons;
        return _heldFromScreen == CommandButtons.None ? input : input with { Buttons = input.Buttons & ~_heldFromScreen };
    }

    /// <summary>
    /// Use: the nearest button within reach and ahead, or failing that the nearest door. Returns false if
    /// there was nothing there to use.
    /// </summary>
    private bool UseWhatIsAhead()
    {
        PlayerTuning tuning = Player.Tuning;
        Vector3 eye = Player.Eye;
        int button = ButtonAhead();
        if (button >= 0)
        {
            PressButton(button);
            return true;
        }

        int door = Doors.FindUsable(eye, Player.Yaw, Player.Room, tuning.UseReach, tuning.UseConeCosine);
        if (door < 0 || (State.DoorLocked[door] && Level.Portals[Level.Doors[door]].Def.Door!.Secret))
        {
            return false;
        }

        // The lift's doors are not worked by hand, open or shut: shut on oneself they never opened again (the hostile review of RAID).
        if (_liftDoors is not null && Array.IndexOf(_liftDoors, door) >= 0)
        {
            TryLiftDoor(door);
            return true;
        }

        // A shutter on its motor is not stopped by a hand: once it is going up it goes up (PRISON).
        if (Doors.Phase(door) is DoorPhase.Opening or DoorPhase.Open && Level.Portals[Level.Doors[door]].Def.Door is { OpenSeconds: > SlowDoorSeconds } slow)
        {
            Messages.Add((Doors.Phase(door) == DoorPhase.Open, slow.Kind == DoorKind.Lift) switch
            {
                (true, true) => "IT IS UP",
                (false, true) => "IT IS RISING",
                (true, false) => "IT IS OPEN",
                _ => "IT IS OPENING",
            });
            return true;
        }

        // A locked door, or one with no handle on this side, says so and stays shut.
        if (Devices.MayOpen(door, Player.Room, new Vector2(Player.Position.X, Player.Position.Z), out string why))
        {
            // Opened by hand from a side it opens from: a guard's door, caught before it shut, stays as it was.
            if (Level.Portals[Level.Doors[door]].Def.Door!.OffTheLatch is string left && !State.DoorOffTheLatch[door] && Doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
            {
                State.DoorOffTheLatch[door] = true;
                Messages.Add(left);
            }

            Doors.Use(door, Events);
            Guards.NoteDoorUsed(door, Doors.Phase(door));
        }
        else
        {
            Messages.Add(why);
            (_doorsRefused ??= new bool[Level.Doors.Count])[door] = true;
            Events.Add(new SimEvent(SimEventKind.Refused, door, eye));
        }

        return true;
    }

    /// <summary>What Use would do at the button ahead, where it says so (<see cref="ButtonDef.Prompt"/>) and would do it now.</summary>
    public Gear.UsePrompt ButtonPrompt => (CourseRescueOn || HackOn) && ButtonAhead() is >= 0 and int button && Level.Def.Buttons[button] is { Prompt.Length: > 0 } def
        && (def.Action == ButtonAction.Beams ? _beamsFor <= 0f && _beamsRest <= 0f : def.Action != ButtonAction.Guns || !_gunsOn)
            ? new Gear.UsePrompt(def.Prompt, 0f, true) : Gear.UsePrompt.None;

    /// <summary>The nearest button within reach and ahead of the player, or -1.</summary>
    private int ButtonAhead()
    {
        PlayerTuning tuning = Player.Tuning;
        Vector3 eye = Player.Eye;
        Vector3 forward = Spectator.Forward(Player.Yaw, 0f);
        int button = -1;
        float nearest = tuning.UseReach;
        for (int i = 0; i < Level.Def.Buttons.Count; i++)
        {
            Vector3 to = Level.Def.Buttons[i].Position - eye;
            float distance = to.Length();
            Vector3 flat = new(to.X, 0f, to.Z);
            bool ahead = flat.LengthSquared() < 0.01f || Vector3.Dot(Vector3.Normalize(flat), forward) >= tuning.UseConeCosine;

            // An alarm button with no alarm ringing has nothing for the player to do: it must not take
            // the press from the door beside it. (TRAIN's first door forward had one in its doorway
            // and would not open: second review, 24 Dec 2026.)
            if (Level.Def.Buttons[i].Action == ButtonAction.Alarm && !Guards.AlarmOn && !Guards.IsAlarmButtonDead(i))
            {
                continue;
            }

            if (distance < nearest && ahead
                && Level.HasLineOfSight(State, eye, Level.Def.Buttons[i].Position - Vector3.Normalize(to) * ButtonSightStopsShort, Player.Room))
            {
                nearest = distance;
                button = i;
            }
        }

        return button;
    }

    /// <summary>A door that takes longer than this to open is a motor's, not a hand's: Use does not turn it back, in seconds.</summary>
    public const float SlowDoorSeconds = 10f;

    private void PressButton(int index)
    {
        ButtonDef button = Level.Def.Buttons[index];
        Events.Add(new SimEvent(SimEventKind.ButtonPressed, index, button.Position));
        switch (button.Action)
        {
            case ButtonAction.Hurt:
                // Through the one way the player is hurt, so dying at a button is dying like any other.
                Vector3 towards = button.Position - Player.Eye;
                bool wasUp = !PlayerDead;
                HurtPlayer(ButtonAmount, towards.LengthSquared() > 0f ? Vector3.Normalize(towards) : Vector3.UnitX, Player.Eye, wound: false);
                if (wasUp && !PlayerDead)
                {
                    Messages.Add("HIT");
                }

                break;

            case ButtonAction.Heal:
                Vitals.Heal(ButtonAmount);
                Messages.Add("HEALTH");
                break;

            case ButtonAction.Armour:
                Vitals.AddArmour(PlayerVitals.MaxArmour);
                Messages.Add("BODY ARMOUR");
                break;

            case ButtonAction.Ammo:
                for (int i = 0; i < Weapons.Slots.Count; i++)
                {
                    Weapons.AddAmmo(i, Weapons.Slots[i].Definition.MagazineSize);
                }

                Messages.Add("AMMUNITION");
                break;

            case ButtonAction.Beams:
                PressBeams();
                break;

            case ButtonAction.Switch:
                ThrowSwitch(index);
                break;

            case ButtonAction.Guns:
                PressGuns();
                break;

            case ButtonAction.Breach:
                SpringNextBreach();
                break;

            case ButtonAction.Alarm:
                // The player can shut the alarm off at a button, but has no reason to raise it. A button that
                // has been shot out does nothing for anyone.
                if (Guards.IsAlarmButtonDead(index))
                {
                    Messages.Add(Guards.IsAlarmButtonBroken(index) ? "BROKEN" : "DEAD");
                }
                else if (Guards.AlarmOn)
                {
                    Guards.StopAlarm(Events);
                    Messages.Add("ALARM OFF");
                }

                break;
        }
    }
}
