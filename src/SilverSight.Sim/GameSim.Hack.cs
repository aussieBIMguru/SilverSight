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

    /// <summary>How many of the switches have been thrown right so far.</summary>
    public int HackStepsDone { get; private set; }

    /// <summary>Whether the switches are waiting for the player: begun, not finished, and not dead after a wrong one.</summary>
    public bool HackOn => _hackBegun && Level.Def.Mission?.Hack is HackDef hack && HackStepsDone < hack.Steps.Length && Seconds >= _hackDeadUntil;

    private void StepHack()
    {
        if (Level.Def.Mission?.Hack is not HackDef hack || PlayerDead)
        {
            return;
        }

        if (!_hackAlarmed && hack.AlarmAfter is string after && Mission.StateOf(after) == ObjectiveState.Done)
        {
            _hackAlarmed = true;
            Guards.RaiseAlarmAt(Player.Position, Player.Room, Events);
        }

        if (!_hackBegun && hack.Steps.Length > 0 && ButtonIndex(hack.Steps[0].Switch) is >= 0 and int first
            && Vector3.Distance(Player.Eye, Level.Def.Buttons[first].Position) <= hack.BeginsWithin)
        {
            _hackBegun = true;
            SayOnTheAir(hack.Steps[0].Line);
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
        if (Level.Def.Buttons[button].Id != hack.Steps[HackStepsDone].Switch)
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
        }

        SayOnTheAir(last ? hack.Finished : hack.Steps[HackStepsDone].Line);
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
