namespace SilverSight.Sim.World;

/// <summary>The parts of a level that change while it runs: how far each door is open and which lamps still work.</summary>
public sealed class LevelState
{
    /// <summary>Creates the starting state for a level.</summary>
    public LevelState(Level level)
    {
        DoorOpen = new float[level.Doors.Count];
        for (int i = 0; i < DoorOpen.Length; i++)
        {
            DoorOpen[i] = level.Portals[level.Doors[i]].Def.Door!.StartsOpen ? 1f : 0f;
        }

        LampLit = new bool[level.Lamps.Count];
        Array.Fill(LampLit, true);
    }

    /// <summary>How far each door is open: 0 shut, 1 fully open.</summary>
    public float[] DoorOpen { get; }

    /// <summary>Whether each lamp still works.</summary>
    public bool[] LampLit { get; }

    /// <summary>True while the alarm is ringing. Lights marked as alarm beacons shine only then.</summary>
    public bool AlarmOn { get; set; }
}
