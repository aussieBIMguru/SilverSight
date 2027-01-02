using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Doors that let go when an objective is done (MissionDef.Unlocks; SUMMIT's dome and its dish).
public sealed partial class GameSim
{
    private bool[]? _unlocked;
    private float[]? _unlockDue;
    private int[]? _waveDoor;
    private bool _atHeldDoor;
    private double[]? _shutAt;

    /// <summary>How far inside the player must be before a door is shut behind them, in metres; and, once it is, how often it is beaten on, in seconds, and how many times. First guesses.</summary>
    public const float ShutClearMetres = 1.3f, PoundEverySeconds = 1.3f;

    /// <inheritdoc cref="ShutClearMetres"/>
    public const int PoundTimes = 6;

    /// <summary>How near a door that waits for everything else the player must come to be told what is left, in metres. A first guess.</summary>
    public const float TriedMetres = 2f;

    /// <summary>How many of the mission's held doors have let go so far.</summary>
    public int DoorsLetGo { get; private set; }

    /// <summary>The shortest wait for a door that has been set going and is counted on screen (<see cref="UnlockDef.Label"/>), or null.</summary>
    private Countdown? UnlockShown
    {
        get
        {
            UnlockDef[] unlocks = Level.Def.Mission?.Unlocks ?? [];
            Countdown? least = null;
            for (int i = 0; _unlockDue is not null && _unlocked is not null && i < unlocks.Length; i++)
            {
                float left = _unlockDue[i] - (float)Seconds;
                if (unlocks[i].Label.Length > 0 && !_unlocked[i] && _unlockDue[i] > 0f && left > 0f && (least is not Countdown sooner || left < sooner.Seconds))
                {
                    least = new Countdown(unlocks[i].Label, left);
                }
            }

            return least;
        }
    }

    private bool PlayerIn(string room) => Player.Room >= 0 && Level.Rooms[Player.Room].Def.Id == room;

    /// <summary>Shuts a door that has let go behind the player, locks it, and lets whoever was after them beat on it.</summary>
    private void ShutBehind(int index, UnlockDef unlock, string room, int count)
    {
        int door = Devices.DoorNear(Level, unlock.Door, unlock.Y);
        if (door < 0)
        {
            return;
        }

        _shutAt ??= new double[count];
        if (_shutAt[index] > 0.0)
        {
            double since = Seconds - _shutAt[index], before = since - 1.0 / 60.0;
            if (since < PoundEverySeconds * (PoundTimes + 1) && (int)(since / PoundEverySeconds) != (int)(before / PoundEverySeconds) && Guards.All.Any(guard => guard.HasSpotted && guard.Mind != GuardMind.Down))
            {
                Events.Add(new SimEvent(SimEventKind.DoorPounded, door, new Vector3(unlock.Door.X, unlock.Y + 1.3f, unlock.Door.Y)));
            }

            return;
        }

        bool well = PlayerIn(room) && Vector2.Distance(new Vector2(Player.Position.X, Player.Position.Z), unlock.Door) > ShutClearMetres;
        if (!well || Mission.RemainingBeforeLeaving > 0)
        {
            return;
        }

        // Barred as it starts to shut and not when it has: a lock is nothing to guards, who open locked doors, and the men
        // after the player kept opening it again as it shut. Now only somebody stood in the doorway itself holds it up.
        State.DoorLocked[door] = true;
        State.DoorBarred[door] = true;
        if (Doors.Phase(door) == DoorPhase.Open)
        {
            Doors.Use(door, Events);
        }
        else if (Doors.Phase(door) == DoorPhase.Closed)
        {
            _shutAt[index] = Seconds;
        }
    }

    /// <summary>For each door, whether it is the mission that holds it, and not a bar somebody dropped: that kind can't be forced.</summary>
    private bool[]? _heldShut;

    /// <summary>
    /// Bars a door to everybody and takes it out of every way a guard plans, or gives it back. Until R55's review men who had followed the
    /// player to a lift broke its doors in while it was away, and nobody could plan a way through them again.
    /// </summary>
    private void HoldAgainstGuards(int door, bool held)
    {
        (_heldShut ??= new bool[State.DoorBarred.Length])[door] = held;
        State.DoorBarred[door] = held;
        Guards.Planner.Shut(Level.Portals[Level.Doors[door]], held);
    }

    private bool ForThisClearance(UnlockDef unlock) =>
        Mission.RankOf(unlock.From) <= Mission.RankOf(Difficulty.Name) && Mission.RankOf(Difficulty.Name) <= Mission.RankOf(unlock.Upto);

    /// <summary>Whether the door an objective was to be held for has let go (<see cref="UnlockDef.Ends"/>), or what else it waited for has happened: a scene, or a partner's work.</summary>
    public bool HeldOut(string objective)
    {
        if (_heldOutByScene.Contains(objective))
        {
            return true;
        }

        UnlockDef[] unlocks = Level.Def.Mission?.Unlocks ?? [];
        for (int i = 0; _unlocked is not null && i < unlocks.Length; i++)
        {
            if (_unlocked[i] && unlocks[i].Ends == objective)
            {
                return true;
            }
        }

        return false;
    }

    private void StepUnlocks()
    {
        UnlockDef[] unlocks = Level.Def.Mission?.Unlocks ?? [];
        if (unlocks.Length == 0)
        {
            return;
        }

        if (_unlocked is null)
        {
            _unlocked = new bool[unlocks.Length];
            foreach (UnlockDef held in unlocks)
            {
                if (held.HoldsGuards && Devices.DoorNear(Level, held.Door, held.Y) is >= 0 and int shut)
                {
                    HoldAgainstGuards(shut, held: true);
                }
            }
        }

        for (int i = 0; i < unlocks.Length; i++)
        {
            UnlockDef unlock = unlocks[i];
            if (_unlocked[i])
            {
                // Let go already; the men behind it may still be waiting for it to come up (WaveWhenUp).
                if (_waveDoor is not null && _waveDoor[i] > 0 && State.DoorOpen[_waveDoor[i] - 1] >= DoorRules.BlocksBodiesBelow)
                {
                    _waveDoor[i] = 0;
                    Guards.CallOut(unlock.Wave);
                }

                if (unlock.ShutsBehind is string behind)
                {
                    ShutBehind(i, unlock, behind, unlocks.Length);
                }

                continue;
            }

            if (!ForThisClearance(unlock))
            {
                continue;
            }

            if (unlock.WhenOnlyLeavingIsLeft && !(Mission.CanBeCompleted && Mission.RemainingBeforeLeaving == 0))
            {
                // The line is made only when it is said: this is asked every step.
                bool atIt = MathF.Abs(Player.Position.Y - unlock.Y) < Actors.Guards.SameFloorMetres
                    && Vector2.Distance(new Vector2(Player.Position.X, Player.Position.Z), unlock.Door) < TriedMetres;
                if (atIt && !_atHeldDoor && Mission.NotYet() is string left)
                {
                    Messages.Add(left);
                }

                _atHeldDoor = atIt;
                continue;
            }

            if (Mission.StateOf(unlock.After) != ObjectiveState.Done || (unlock.AfterAsk is string favour && !AskSettled(favour)))
            {
                continue;
            }

            if (unlock.WhenIn is string inside && _unlockDue?[i] is null or 0f && !PlayerIn(inside))
            {
                continue;
            }

            if (unlock.AfterSeconds > 0f)
            {
                // It waits a while first: counted from the step the objective was first seen done.
                _unlockDue ??= new float[unlocks.Length];
                _unlockDue[i] = _unlockDue[i] > 0f ? _unlockDue[i] : (float)Seconds + unlock.AfterSeconds;
                if (Seconds < _unlockDue[i])
                {
                    continue;
                }
            }

            _unlocked[i] = true;
            int door = Devices.DoorNear(Level, unlock.Door, unlock.Y);
            if (door < 0)
            {
                continue;
            }

            State.DoorLocked[door] = false;
            if (unlock.HoldsGuards)
            {
                HoldAgainstGuards(door, held: false);
            }

            DoorsLetGo++;
            if (unlock.Opens && Doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing)
            {
                Doors.Use(door, Events);
            }

            if (unlock.Wave > 0 && unlock.WaveWhenUp)
            {
                // Not yet: when it is up (above). The door's index plus one is kept until then.
                _waveDoor ??= new int[unlocks.Length];
                _waveDoor[i] = door + 1;
            }
            else if (unlock.Wave > 0)
            {
                Guards.CallOut(unlock.Wave);
            }

            if (unlock.Message.Length > 0)
            {
                Messages.Add(unlock.Message);
            }
        }
    }
}
