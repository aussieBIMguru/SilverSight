using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

/// <summary>What a mission's lift is doing (<see cref="LiftDef"/>).</summary>
public enum LiftStage
{
    /// <summary>Not called: every door is shut.</summary>
    Waiting,
    /// <summary>Called, and on its way to the first stop.</summary>
    Coming,
    /// <summary>Standing open at the first stop, for the player to get in.</summary>
    Boarding,
    /// <summary>Its doors are shutting.</summary>
    Shutting,
    /// <summary>Between stops, every door shut.</summary>
    Moving,
    /// <summary>Standing open at a stop it will leave again.</summary>
    Stopped,
    /// <summary>At the last stop, open for good.</summary>
    Arrived,
}

// A lift made of cars that never move, one to a stop, which the player is carried between while every door
// is shut (LiftDef; RAID).
public sealed partial class GameSim
{
    private int[]? _liftCars, _liftDoors;
    private bool[]? _liftSent;
    private Vector3 _liftRally;
    private float _liftPressIn, _liftUnseen;
    private bool _liftCarried, _liftWarned, _liftToldForgotten, _liftToldAboard, _liftToldDoors;

    /// <summary>What the mission's lift is doing. Always <see cref="LiftStage.Waiting"/> where there is none.</summary>
    public LiftStage Lift { get; private set; }

    /// <summary>The stop the lift is at, or the one it last left while it moves.</summary>
    public int LiftStop { get; private set; }

    /// <summary>Seconds it has been doing it.</summary>
    public float LiftSeconds { get; private set; }

    /// <summary>True once a call has got out from below, so that more men are at the stops.</summary>
    public bool LiftWarned => CallIsOut;

    /// <summary>Everything below this height has been left behind for good by the lift.</summary>
    public float LeftBelowY { get; private set; } = float.NegativeInfinity;

    /// <summary>Seconds more the lift waits, once, when something still wanted would be left behind. A first guess.</summary>
    public const float LiftForgottenSeconds = 6f;

    private void StepLift(float stepSeconds)
    {
        if (Level.Def.Mission?.Lift is not LiftDef lift || !FindLift(lift) || PlayerDead)
        {
            return;
        }

        LiftSeconds += stepSeconds;

        // Anywhere in a car there is nowhere to run from a grenade, the last one included until the player is out of it.
        Guards.HoldGrenades = Lift != LiftStage.Waiting && Player.Room == _liftCars![LiftStop];
        LiftStop stop = lift.Stops[LiftStop];
        switch (Lift)
        {
            case LiftStage.Waiting:
                if (DeviceWorked(lift.Device))
                {
                    SetLift(LiftStage.Coming);
                }

                break;

            case LiftStage.Coming:
                if (LiftSeconds >= lift.ComesAfterSeconds)
                {
                    WorkLiftDoor(LiftStop, open: true);
                    SetLift(LiftStage.Boarding);
                }

                break;

            case LiftStage.Boarding:
                // Open for as long as it waits, whatever shut them; and the clock runs only while the player stands in the car.
                WorkLiftDoor(LiftStop, open: true);
                if (Player.Room != _liftCars![LiftStop] || Doors.Phase(_liftDoors![LiftStop]) != DoorPhase.Open)
                {
                    LiftSeconds = 0f;
                }
                else if (LiftStop == 0 && !_liftToldForgotten && Mission.WantsSomethingBelow(this, lift.Stops[1].Y - Guards.SameFloorMetres))
                {
                    // There is no coming back: said once, with time to step out again.
                    _liftToldForgotten = true;
                    LiftSeconds = lift.BoardSeconds - LiftForgottenSeconds;
                    Messages.Add("SOMETHING YOU WERE SENT FOR IS STILL DOWN HERE");
                }
                else if (LiftSeconds >= lift.BoardSeconds && SomebodyAboard())
                {
                    // Not with one of them in it: he would be gone from beside the player as the doors shut.
                    LiftSeconds = lift.BoardSeconds;
                    TellSomebodyAboard();
                }
                else if (LiftSeconds >= lift.BoardSeconds)
                {
                    WorkLiftDoor(LiftStop, open: false);
                    SetLift(LiftStage.Shutting);
                }

                break;

            case LiftStage.Shutting:
                StepLiftShutting();
                break;

            case LiftStage.Moving:
                StepLiftMoving(lift);
                break;

            case LiftStage.Stopped:
                StepLiftStopped(lift, stop, stepSeconds);
                break;

            case LiftStage.Arrived:
                StepLiftReturn(lift);
                break;
        }
    }

    /// <summary>True once the lift has set off back the way it came (<see cref="LiftDef.ReturnsAfter"/>).</summary>
    public bool LiftReturning { get; private set; }

    /// <summary>The stop it goes to next.</summary>
    private int NextLiftStop => LiftStop + (LiftReturning ? -1 : 1);

    /// <summary>At its last stop, one that goes back does so once it may and the player is in it: they step in, and are not shut in with anybody.</summary>
    private void StepLiftReturn(LiftDef lift)
    {
        bool aboard = Player.Room == _liftCars![LiftStop];
        if (lift.ReturnsAfter is not string after || LiftReturning)
        {
            return;
        }

        if (!aboard)
        {
            _liftLeft = true;
            _liftToldForgotten = _liftToldAboard = false;
            LiftSeconds = 0f;
            return;
        }

        if (Mission.StateOf(after) != Missions.ObjectiveState.Done)
        {
            // Said once each time they come back to it with the job not done; not as they first arrive.
            if (_liftLeft && lift.NotYetMessage.Length > 0)
            {
                Messages.Add(lift.NotYetMessage);
            }

            _liftLeft = false;
            LiftSeconds = 0f;
        }
        else if (Mission.StillToDoBelow(this, HalfWayTo(0)) is string wanted)
        {
            // It does not come down again, so it does not go up: a prisoner left in the cells could be neither freed nor failed.
            if (!_liftToldForgotten)
            {
                _liftToldForgotten = true;
                Messages.Add("NOT YET: " + wanted.ToUpperInvariant());
            }

            LiftSeconds = 0f;
        }
        else if (LiftSeconds >= lift.BoardSeconds && SomebodyAboard())
        {
            LiftSeconds = lift.BoardSeconds;
            TellSomebodyAboard();
        }
        else if (LiftSeconds >= lift.BoardSeconds)
        {
            LiftReturning = true;
            WorkLiftDoor(LiftStop, open: false);
            SetLift(LiftStage.Shutting);
        }
    }

    /// <summary>The height half way between the stop it is at and another: what is on the far side of it is on another floor.</summary>
    private float HalfWayTo(int stop)
    {
        LiftStop[] stops = Level.Def.Mission!.Lift!.Stops;
        return (stops[LiftStop].Y + stops[stop].Y) / 2f;
    }

    private void TellSomebodyAboard()
    {
        if (!_liftToldAboard)
        {
            _liftToldAboard = true;
            Messages.Add("NOT WITH SOMEBODY ELSE ABOARD");
        }
    }

    private bool _liftLeft;

    private void SetLift(LiftStage stage)
    {
        Lift = stage;
        LiftSeconds = 0f;
        _liftWarned = _liftToldDoors = false;
    }

    /// <summary>Use at the lift's doors: what it says, once for each thing the lift does, and then only the sound of nothing happening.</summary>
    private void TryLiftDoor(int door)
    {
        if (!_liftToldDoors)
        {
            _liftToldDoors = true;
            Messages.Add(Lift == LiftStage.Waiting ? "LOCKED" : "THE LIFT WORKS ITS OWN DOORS");
        }

        Events.Add(new SimEvent(SimEventKind.Refused, door, Player.Eye));
    }

    /// <summary>The doors go to; if the player has got out, or is in the way of them, they open again and it waits.</summary>
    private void StepLiftShutting()
    {
        int door = _liftDoors![LiftStop];
        if (Player.Room != _liftCars![LiftStop] || (Doors.Phase(door) == DoorPhase.Closed && Level.Def.Mission!.Lift!.Stops[LiftStop].Waves.Length == 0 && SomebodyAboard()))
        {
            StayAtThisStop();
        }
        else if (Doors.Phase(door) == DoorPhase.Open)
        {
            // Something was in the doorway and they opened again: another try.
            WorkLiftDoor(LiftStop, open: false);
        }
        else if (Doors.Phase(door) == DoorPhase.Closed)
        {
            LeaveTheFloorBelow();
            _liftCarried = false;
            SetLift(LiftStage.Moving);
            Events.Add(new SimEvent(SimEventKind.LiftMoved, LiftStop, Player.Position, 1f));
        }
    }

    /// <summary>It is not going after all: the doors open again, and it waits as it did.</summary>
    private void StayAtThisStop()
    {
        WorkLiftDoor(LiftStop, open: true);
        SetLift(LiftReturning ? LiftStage.Arrived : LiftStage.Boarding);
        LiftReturning = false;
    }

    /// <summary>Half way through, the player is moved to the next car; at the end its doors open.</summary>
    private void StepLiftMoving(LiftDef lift)
    {
        if (!_liftCarried && Player.Room != _liftCars![LiftStop])
        {
            // Not in it, however they got out: it goes nowhere without them.
            StayAtThisStop();
            return;
        }

        LiftStop next = lift.Stops[NextLiftStop];
        if (!_liftCarried && LiftSeconds >= lift.TravelSeconds / 2f)
        {
            _liftCarried = true;
            float up = next.Y - lift.Stops[LiftStop].Y;
            if (Player.Carry(Level, Vector3.UnitY * up))
            {
                // Carried down is not a fall: what one is measured from goes with them.
                _fallFromY += up;
            }

            CarryWhatLiesInTheCar(up);
        }

        if (!_liftWarned && LiftSeconds >= lift.TravelSeconds - lift.WarnSeconds)
        {
            _liftWarned = true;
            SayOverRadio(next.WarningRadio);
        }

        if (LiftSeconds < lift.TravelSeconds)
        {
            return;
        }

        LiftStop = NextLiftStop;
        bool last = LiftStop == (LiftReturning ? 0 : lift.Stops.Length - 1);
        Array.Clear(_liftSent!);
        _liftPressIn = lift.PressSeconds;
        _liftUnseen = 0f;
        _liftRally = next.Rally is string pad && Level.FindPad(pad) is PadDef rally ? rally.Position : Player.Position;
        SetLift(last ? LiftStage.Arrived : LiftStage.Stopped);
        Events.Add(new SimEvent(SimEventKind.LiftMoved, LiftStop, Player.Position, 0f));
        if (last)
        {
            State.DoorLocked[_liftDoors![LiftStop]] = false;
        }

        WorkLiftDoor(LiftStop, open: true);
        if (next.OpenMessage.Length > 0)
        {
            Messages.Add(next.OpenMessage);
        }
    }

    /// <summary>A stop: its men come as they are due, and when its time is up the doors shut whoever is left.</summary>
    private void StepLiftStopped(LiftDef lift, LiftStop stop, float stepSeconds)
    {
        int room = Level.FindRoom(_liftRally + Vector3.UnitY * 0.1f), lowest = int.MaxValue;
        for (int i = 0; i < stop.Waves.Length; i++)
        {
            LiftWave wave = stop.Waves[i];
            lowest = Math.Min(lowest, wave.Wave);
            if (!_liftSent![i] && LiftSeconds >= wave.AtSeconds)
            {
                _liftSent[i] = true;
                if (wave.CaughtOut && !LiftWarned)
                {
                    Guards.PostUnwarned(wave.Wave);
                }
                else if (!wave.OnlyIfWarned || LiftWarned)
                {
                    Guards.SendWave(wave.Wave, _liftRally, room, Events);
                }
            }
        }

        _liftPressIn -= stepSeconds;
        if (_liftPressIn <= 0f && stop.Waves.Length > 0)
        {
            _liftPressIn = lift.PressSeconds;
            Guards.PressOn(lowest, _liftRally, room);
        }

        // Nobody has had a sight of the player for a while: two of them come up to the gate and look in over whatever is in the way.
        _liftUnseen = Guards.AnyoneSeesThePlayer ? 0f : _liftUnseen + stepSeconds;
        if (_liftUnseen >= lift.LookInSeconds && stop.Gate is string gate && Level.FindPad(gate) is PadDef before)
        {
            _liftUnseen = 0f;
            Guards.ComeUpTo(lowest, before.Position, Level.FindRoom(before.Position + Vector3.UnitY * 0.1f), LiftLookers);
        }

        if (!_liftWarned && LiftSeconds >= stop.HoldSeconds - lift.WarnSeconds)
        {
            _liftWarned = true;
            SayOverRadio(stop.LeavingRadio);
        }

        if (LiftSeconds >= stop.HoldSeconds)
        {
            WorkLiftDoor(LiftStop, open: false);
            SetLift(LiftStage.Shutting);
        }
    }

    /// <summary>Everybody up to and on the floor just left is out of the mission: nothing they do could reach the player.</summary>
    private void LeaveTheFloorBelow()
    {
        // Going down, nothing is left below; what is above waits, for a lift that comes back. Going back up, what is left is the floor it
        // was on and no more: the grounds of the house may lie well below the house, and there are men in them yet.
        float above = LiftReturning ? HalfWayTo(NextLiftStop) : Level.Def.Mission!.Lift!.Stops[NextLiftStop].Y - Guards.SameFloorMetres;
        LeftBelowY = above;
        for (int g = 0; g < Guards.All.Count; g++)
        {
            FigureState body = Figures.States[Guards.All[g].Figure];
            if (!body.IsDown && !body.Absent && body.Position.Y < above)
            {
                Guards.CarryAway(g);
                body.Absent = true;
            }
        }
    }

    /// <summary>How many come up to the gate at once to look in. A first guess.</summary>
    public const int LiftLookers = 2;

    /// <summary>Whether one of them is in the car with the player, and not lying in it.</summary>
    private bool SomebodyAboard()
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            FigureState body = Figures.States[Guards.All[g].Figure];
            if (!body.IsDown && !body.Absent && body.Room == _liftCars![LiftStop])
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>What was in the car the player has just been moved out of is in the one they are in now: who lies there, the smoke, and (by the event) the marks on its walls.</summary>
    private void CarryWhatLiesInTheCar(float up)
    {
        int from = _liftCars![LiftStop], to = _liftCars[NextLiftStop];
        State.Smoke[to] = MathF.Max(State.Smoke[to], State.Smoke[from]);
        State.Smoke[from] = 0f;

        // The cars are furnished alike, in the same order: what has been shot at in one has been in the next.
        IReadOnlyList<int> had = Level.Rooms[from].Props, has = Level.Rooms[to].Props;
        for (int i = 0; i < had.Count && i < has.Count; i++)
        {
            State.PropGone[has[i]] = State.PropGone[had[i]];
            State.PropHits[has[i]] = State.PropHits[had[i]];
        }

        foreach (FigureState body in Figures.States)
        {
            if (body.IsDown && !body.Absent && body.Room == from)
            {
                body.Position += Vector3.UnitY * up;
                body.Room = to;
            }
        }

        Events.Add(new SimEvent(SimEventKind.LiftCarried, from, Player.Position, up));
    }

    /// <summary>Opens or shuts a stop's doors, if they are not doing it already.</summary>
    private void WorkLiftDoor(int stop, bool open)
    {
        // Barred the moment it begins to shut, and out of every guard's way until it opens: a man after the player opened the doors of a
        // lift that had gone, and the player with them (the review of R55).
        int door = _liftDoors![stop];
        if (State.DoorBarred[door] == open)
        {
            HoldAgainstGuards(door, held: !open);
        }

        bool shut = Doors.Phase(door) is DoorPhase.Closed or DoorPhase.Closing;
        if (shut == open)
        {
            Doors.Use(door, Events);
        }
    }

    private void SayOverRadio(string line)
    {
        if (line.Length > 0 && Mission.RadioUp)
        {
            Messages.Add(Missions.Mission.RadioPrefix + line.ToUpperInvariant());
        }
    }

    /// <summary>Looks up the cars and doors once. False if the level has not got them all, so that a slip in the data leaves the lift shut and not half working.</summary>
    private bool FindLift(LiftDef lift)
    {
        if (_liftCars is null)
        {
            _liftCars = [.. lift.Stops.Select(stop => Level.RoomIndex(stop.Car))];
            _liftDoors = [.. lift.Stops.Select(stop => Devices.DoorNear(Level, stop.Door, stop.Y + Devices.WallThingHeight))];
            _liftSent = new bool[lift.Stops.Max(stop => stop.Waves.Length)];
            foreach (int door in _liftDoors.Where(door => door >= 0))
            {
                HoldAgainstGuards(door, held: true);
            }
        }

        return lift.Stops.Length > 1 && Array.TrueForAll(_liftCars, car => car >= 0) && Array.TrueForAll(_liftDoors!, door => door >= 0);
    }
}
