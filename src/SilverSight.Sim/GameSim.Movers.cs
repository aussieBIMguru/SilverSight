using System.Numerics;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Things that move once (MoverDef; WORKSHOP, R34): a car that drives up when an objective is done, a
// load that falls when a trap is sprung. The sim keeps how far along each is and where each of its
// props is drawn (LevelState.PropShift); whoever came with it is not in the level until it stops.
public sealed partial class GameSim
{
    private float[]? _moverClock, _moverWait;
    private int[][]? _moverProps, _moverBrings;
    private int[]? _moverTrap;

    /// <summary>How many of the level's movers have finished moving.</summary>
    public int MoversArrived { get; private set; }

    /// <summary>Whether a mover has started, by its place in the level's list.</summary>
    public bool MoverStarted(int mover) => _moverClock is not null && mover >= 0 && mover < _moverClock.Length && _moverClock[mover] >= 0f;

    /// <summary>Whether a mover has finished, by its place in the level's list.</summary>
    public bool MoverArrived(int mover) => _moverClock is not null && mover >= 0 && mover < _moverClock.Length && _moverClock[mover] >= Level.Def.Movers[mover].Seconds;

    /// <summary>Whether a prop is one a mover moves: such a prop is not simply taken away when its trap goes.</summary>
    private bool MoverOwns(int prop)
    {
        foreach (MoverDef mover in Level.Def.Movers)
        {
            if (mover.Moves(Level.Props[prop].Def.Id))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Sets every mover at its start: called once, before the first step moves anything.</summary>
    private void StartMovers()
    {
        IReadOnlyList<MoverDef> movers = Level.Def.Movers;
        _moverClock = new float[movers.Count];
        _moverWait = new float[movers.Count];
        _moverProps = new int[movers.Count][];
        _moverBrings = new int[movers.Count][];
        _moverTrap = new int[movers.Count];
        for (int m = 0; m < movers.Count; m++)
        {
            MoverDef mover = movers[m];
            _moverClock[m] = -1f;
            List<int> props = [];
            for (int p = 0; p < Level.Props.Count; p++)
            {
                if (mover.Moves(Level.Props[p].Def.Id))
                {
                    props.Add(p);
                    State.PropShift[p] = mover.From;
                    State.PropGone[p] |= mover.HiddenBefore;
                }
            }

            List<int> brings = [];
            for (int f = 0; f < Level.Figures.Count; f++)
            {
                if (Array.IndexOf(mover.Brings, Level.Figures[f].Def.Id) >= 0)
                {
                    brings.Add(f);
                    Figures.States[f].Absent = true;
                }
            }

            SetDevicesHere(mover, here: false);
            _moverProps[m] = [.. props];
            _moverBrings[m] = [.. brings];
            _moverTrap[m] = -1;
            for (int t = 0; t < Level.Def.Traps.Count; t++)
            {
                _moverTrap[m] = Level.Def.Traps[t].Id == mover.Trap ? t : _moverTrap[m];
            }
        }
    }

    private void SetDevicesHere(MoverDef mover, bool here)
    {
        for (int i = 0; mover.BringsDevices.Length > 0 && i < Level.Def.Devices.Count; i++)
        {
            if (Array.IndexOf(mover.BringsDevices, Level.Def.Devices[i].Id) >= 0)
            {
                Devices.Status[i].NotHereYet = !here;
            }
        }
    }

    /// <summary>One step of everything that moves once.</summary>
    private void StepMovers(float stepSeconds)
    {
        IReadOnlyList<MoverDef> movers = Level.Def.Movers;
        if (movers.Count == 0)
        {
            return;
        }

        if (_moverClock is null)
        {
            StartMovers();
        }

        for (int m = 0; m < movers.Count; m++)
        {
            MoverDef mover = movers[m];
            float clock = _moverClock![m];
            if (clock >= mover.Seconds)
            {
                continue;
            }

            if (clock < 0f)
            {
                bool go = (mover.AtSeconds > 0f && Seconds >= mover.AtSeconds) || (mover.After is string after && Mission.StateOf(after) == ObjectiveState.Done) || (_moverTrap![m] >= 0 && IsTrapSprung(_moverTrap[m]));
                if (!go || (_moverWait![m] += stepSeconds) < mover.AfterSeconds)
                {
                    continue;
                }

                clock = 0f;
                foreach (int prop in _moverProps![m])
                {
                    State.PropGone[prop] = false;
                }
            }

            clock = MathF.Min(mover.Seconds, clock + stepSeconds);
            _moverClock[m] = clock;
            Vector3 shift = Vector3.Lerp(mover.From, mover.To, mover.Along(mover.Seconds > 0f ? clock / mover.Seconds : 1f));
            foreach (int prop in _moverProps![m])
            {
                State.PropShift[prop] = shift;
            }

            if (clock < mover.Seconds)
            {
                continue;
            }

            // There. Whoever came with it steps out; what was to burst, bursts.
            MoversArrived++;
            SetDevicesHere(mover, here: true);
            foreach (int figure in _moverBrings![m])
            {
                Figures.States[figure].Absent = false;
            }

            foreach (int prop in _moverProps[m])
            {
                if (mover.GoneAfter && !State.PropGone[prop])
                {
                    PropDef def = Level.Props[prop].Def;
                    State.PropGone[prop] = true;
                    if (mover.Quietly)
                    {
                        continue;
                    }

                    Explode(new Blast((def.Min + def.Max) / 2f + shift, Level.Props[prop].Room, CrateRadius, CrateDamage), CrateNoiseMetres);
                }
            }

            if (mover.Arrived.Length > 0)
            {
                Messages.Add(mover.Arrived);
            }
        }
    }
}
