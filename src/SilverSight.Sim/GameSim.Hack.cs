using System.Numerics;
using SilverSight.Sim.Core;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Switches thrown as somebody on the radio says (HackDef; QUARRY, R48).
public sealed partial class GameSim
{
    private bool _hackBegun, _hackAlarmed;
    private double _hackDeadUntil;
    private int _hackWrong;
    private float _hackSpotted;
    private int _tapsLeft;
    private double _nextTap;

    /// <summary>How many of the switches have been thrown right so far.</summary>
    public int HackStepsDone { get; private set; }

    /// <summary>Whether the switches are waiting for the player: begun, not finished, and not dead after a wrong one.</summary>
    public bool HackOn => _hackBegun && Level.Def.Mission?.Hack is HackDef hack && HackStepsDone < hack.Steps.Length && Seconds >= _hackDeadUntil;

    private void StepHack(float stepSeconds)
    {
        if (Level.Def.Mission?.Hack is not HackDef hack || PlayerDead)
        {
            return;
        }

        _hackSpotted += !_hackAlarmed && hack.AlarmWhenSpottedFor > 0f && SomebodyIsOntoThem() ? stepSeconds : 0f;

        bool copied = hack.AlarmAfter is string after && Mission.StateOf(after) == ObjectiveState.Done;
        if (!_hackAlarmed && (copied || (hack.AlarmWhenSpottedFor > 0f && _hackSpotted >= hack.AlarmWhenSpottedFor)))
        {
            _hackAlarmed = true;
            Guards.RaiseAlarmAt(Player.Position, Player.Room, Events);
            Guards.SendNearest(hack.AlarmSends, Player.Position, Player.Room);
        }

        StepTaps(hack);

        // The switches are live again after a wrong one: say which it is, for it may never have been heard.
        if (_hackDeadUntil > 0.0 && Seconds >= _hackDeadUntil && HackStepsDone < hack.Steps.Length)
        {
            _hackDeadUntil = 0.0;
            SayOnTheAir(hack.Steps[HackStepsDone].Line);
        }

        if (!_hackBegun && hack.Steps.Length > 0 && ButtonIndex(hack.Steps[0].Switch) is >= 0 and int first
            && Vector3.Distance(Player.Eye, Level.Def.Buttons[first].Position) <= hack.BeginsWithin
            && (!hack.OnlyInItsRoom || (Player.Room >= 0 && Level.Rooms[Player.Room].Def.Id == Level.Def.Buttons[first].Room)))
        {
            _hackBegun = true;
            BeginStep(hack);
        }
    }

    /// <summary>The next step: so many taps on the microphone, and then what they are supposed to mean.</summary>
    private void BeginStep(HackDef hack)
    {
        _tapsLeft = hack.Steps[HackStepsDone].Taps;
        _nextTap = Seconds + HackDef.TapSeconds;
        if (_tapsLeft == 0)
        {
            SayOnTheAir(hack.Steps[HackStepsDone].Line);
        }
    }

    private void StepTaps(HackDef hack)
    {
        if (_tapsLeft == 0 || Seconds < _nextTap)
        {
            return;
        }

        _nextTap = Seconds + HackDef.TapSeconds;
        Events.Add(new SimEvent(SimEventKind.RadioTap, -1, Player.Eye));
        if (--_tapsLeft == 0)
        {
            SayOnTheAir(hack.Steps[HackStepsDone].Line);
        }
    }

    /// <summary>One of the switches has been thrown.</summary>
    private void ThrowSwitch(int button)
    {
        if (!HackOn)
        {
            return;
        }

        HackDef hack = Level.Def.Mission!.Hack!;
        bool right = Level.Def.Buttons[button].Id == hack.Steps[HackStepsDone].Switch;
        for (int i = 0; !right && i < HackStepsDone; i++)
        {
            if (hack.Steps[i].Switch == Level.Def.Buttons[button].Id)
            {
                // Thrown already: a second press of it is nobody's mistake.
                return;
            }
        }

        _tapsLeft = 0;
        if (!right)
        {
            _hackDeadUntil = Seconds + hack.DeadSeconds;
            Messages.Add("WRONG SWITCH");
            Events.Add(new SimEvent(SimEventKind.Refused, button, Level.Def.Buttons[button].Position));
            if (hack.Wrong.Length > 0)
            {
                SayOnTheAir(hack.Wrong[Math.Min(_hackWrong, hack.Wrong.Length - 1)]);
            }

            _hackWrong++;
            return;
        }

        HackStepsDone++;
        bool last = HackStepsDone == hack.Steps.Length;
        if (last)
        {
            Devices.Give(ItemKind.Quest, key: hack.Gives);
            SayOnTheAir(hack.Finished);
            return;
        }

        BeginStep(hack);
    }

    private bool SomebodyIsOntoThem()
    {
        for (int i = 0; i < Guards.All.Count; i++)
        {
            if (Guards.All[i].HasSpotted && Guards.All[i].SeesPlayer && !Figures.States[Guards.All[i].Figure].IsDown)
            {
                return true;
            }
        }

        return false;
    }

    private int ButtonIndex(string id)
    {
        for (int i = 0; i < Level.Def.Buttons.Count; i++)
        {
            if (Level.Def.Buttons[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
