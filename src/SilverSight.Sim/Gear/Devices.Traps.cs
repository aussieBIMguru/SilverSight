using SilverSight.Sim.World;

namespace SilverSight.Sim.Gear;

// Setting a trap at its marked place (WORKSHOP, R32; TrapDef). The place is a device: hold Use at it
// with the thing it names in your pockets, and the trap is set. What the trap then does is the sim's
// (GameSim.Traps.cs). All numbers are first guesses until played.
public sealed partial class Devices
{
    /// <summary>Seconds of holding Use to set a trap, where its place does not say. A first guess: long enough to have to buy.</summary>
    public const float TrapSetSeconds = 2.5f;

    /// <summary>How many traps have been set so far: for a report, and for tests.</summary>
    public int TrapsSet { get; private set; }

    /// <summary>What Use does at a trap's place: set it, say it is set, or say what has to be fetched first.</summary>
    private (string Text, float Seconds, UseAnswer Answer) WhatSettingATrapDoes(DeviceDef def, DeviceStatus status)
    {
        if (status.Opened)
        {
            return (def.Says?.Done ?? "SET", 0f, UseAnswer.Nothing);
        }

        return def.Key is null || _quest.Contains(def.Key)
            ? (def.Says?.Prompt ?? "SET THE TRAP", def.UseSeconds > 0f ? def.UseSeconds : TrapSetSeconds, UseAnswer.Possible)
            : ("NEEDS THE " + QuestName(def.Key), 0f, UseAnswer.Lacking);
    }

    /// <summary>The trap is set. What was carried for it stays here: it is no longer in the pockets.</summary>
    private void SetTrap(DeviceDef def, DeviceStatus status, List<string> messages)
    {
        status.Opened = true;
        TrapsSet++;
        if (def.Key is not null)
        {
            _quest.Remove(def.Key);
        }

        messages.Add(def.Says?.Message ?? "TRAP SET");
    }
}
