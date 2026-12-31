using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>Something the player is waiting out, for the screen to count down.</summary>
/// <param name="Label">What it is, in capitals.</param>
/// <param name="Seconds">How long is left.</param>
public readonly record struct Countdown(string Label, float Seconds)
{
    /// <summary>True for a chance that is open now, false for one being waited for, and null for time running out, which is what most counts are.</summary>
    public bool? Chance { get; init; }

    /// <summary>The whole seconds every display shows for it: the screen's count, a board on a wall, a voice.</summary>
    public int Whole => WholeOf(Seconds);

    /// <summary>
    /// The whole seconds shown for a time left: rounded up, so that a count reads 0:01 through its last
    /// second and 0:00 only when it is over. Everything that shows or says a count uses this one rule
    /// (R36: the boards on COUNTDOWN's walls read 03:59 whatever the clock said).
    /// </summary>
    public static int WholeOf(float seconds) => (int)MathF.Ceiling(MathF.Max(0f, seconds));
}

// A clock for whatever the player is holding out for (R29's general review: PRISON's shutter, CAVES'
// fuse on the back door and any charge on a fuse all ran with nothing on screen to say how long was
// left). It is read off what is already there: a door on a motor that is on its way up, or a charge
// whose fuse is burning. Levels ask for nothing; a level with neither shows nothing.
public sealed partial class GameSim
{
    /// <summary>What a door on a motor is called while it rises, a charge while its fuse burns, and a copier while it runs.</summary>
    public const string ShutterLabel = "SHUTTER", FuseLabel = "CHARGE", CopyLabel = "COPYING";

    /// <summary>
    /// The shortest wait running just now: a slow door opening (one that takes over
    /// <see cref="SlowDoorSeconds"/>), a planted charge on a fuse, or a copy that is timed (<see cref="DeviceDef.CopySeconds"/>). Null when there is none.
    /// </summary>
    public Countdown? Waiting
    {
        get
        {
            // A clock the mission is played against comes first (GameSim.LaunchClock.cs).
            if (ClockShown is Countdown clock)
            {
                return clock;
            }

            // Then a hall held on television: who has seen the player, or who has been seized (GameSim.Standoff.cs).
            if (StandoffShown is Countdown standoff)
            {
                return standoff;
            }

            // Then someone being stood over by the men who came for them (GameSim.Snatch.cs).
            if (SnatchShown is Countdown taken)
            {
                return taken;
            }

            // Then a scanner that is blind for a moment (GameSim.Screening.cs), and a plane about to go (GameSim.Boarding.cs).
            if ((ScreeningShown ?? BoardingShown) is Countdown airport)
            {
                return airport;
            }

            float least = float.MaxValue;
            string label = string.Empty;

            // A door somebody is opening from the far side, lock by lock (GameSim.Unlocks.cs).
            if (UnlockShown is Countdown locks)
            {
                (least, label) = (locks.Seconds, locks.Label);
            }

            // A car on a line that is about to reach the player (GameSim.Hazards.cs).
            if (RailCarDue is Countdown car)
            {
                (least, label) = (car.Seconds, car.Label);
            }

            // A train, to somebody stood on its line (GameSim.Trains.cs).
            if (TrainDue is Countdown train && train.Seconds < least)
            {
                (least, label) = (train.Seconds, train.Label);
            }

            for (int door = 0; door < Level.Doors.Count; door++)
            {
                if (Doors.Phase(door) == DoorPhase.Opening && Level.Portals[Level.Doors[door]].Def.Door is { OpenSeconds: > SlowDoorSeconds } slow)
                {
                    // Counted to the moment there is room to get under it, not to the top of its travel:
                    // PRISON's shutter read 1:15 for a wait the level calls a minute.
                    float left = (DoorRules.BlocksBodiesBelow - State.DoorOpen[door]) * slow.OpenSeconds;
                    if (left > 0f && left < least)
                    {
                        (least, label) = (left, ShutterLabel);
                    }
                }
            }

            IReadOnlyList<DeviceStatus> status = Devices.Status;
            for (int i = 0; i < status.Count; i++)
            {
                DeviceDef def = Level.Def.Devices[i];
                if (def.Kind == DeviceKind.PlantSpot && def.Plant == ItemKind.Charge && def.FuseSeconds is > 0f and < DeviceDef.NotThisMission && !def.Trip
                    && status[i].Planted && status[i].State != DeviceState.Broken && status[i].Timer > 0f && status[i].Timer < least)
                {
                    (least, label) = (status[i].Timer, FuseLabel);
                }
                else if (def.CopySeconds > 0f && status[i].Planted && !status[i].Ready && status[i].Timer < least)
                {
                    (least, label) = (status[i].Timer, CopyLabel);
                }
            }

            if (label.Length > 0)
            {
                return new Countdown(label, least);
            }

            // Last, a siege that counts its waves (SiegeDef.Counts): which is next and how soon, and
            // once the last has come, how long until they give up.
            if (Level.Def.Siege is { Counts.Length: > 0 } siege && !SiegeOver && !PlayerDead)
            {
                return SiegeWavesOut < siege.WaveSeconds.Length
                    ? new Countdown(siege.Counts[Math.Min(SiegeWavesOut, siege.Counts.Length - 1)], NextWaveIn)
                    : new Countdown(siege.LastCount, SiegeOverIn);
            }

            return null;
        }
    }
}
