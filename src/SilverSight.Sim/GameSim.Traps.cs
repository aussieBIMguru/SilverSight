using System.Numerics;
using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// Traps the player sets (WORKSHOP, R32; TrapDef). Each is set at its marked place by holding Use there
// (Devices.Traps.cs); from then it arms, waits, and is sprung by the first of those set against the
// player to step into its box. It works once. What each kind does is here. All numbers are first
// guesses until played.
public sealed partial class GameSim
{
    private float[]? _trapArmIn;
    private bool[]? _trapSprung;
    private int[]? _trapSpot, _trapProp;

    /// <summary>How many traps have been sprung so far.</summary>
    public int TrapsSprung { get; private set; }

    /// <summary>How many of those set against the player have gone down to a trap: for a report, and for tests.</summary>
    public int DownedByTraps { get; private set; }

    /// <summary>Whether a trap has been set at its place, by its place in the level's list.</summary>
    public bool IsTrapSet(int trap) => _trapSpot is not null && trap >= 0 && trap < _trapSpot.Length && _trapSpot[trap] >= 0 && Devices.Status[_trapSpot[trap]].Opened;

    /// <summary>Whether a trap has been sprung, by its place in the level's list.</summary>
    public bool IsTrapSprung(int trap) => _trapSprung is not null && trap >= 0 && trap < _trapSprung.Length && _trapSprung[trap];

    /// <summary>One step of every trap: one that has been set arms, and an armed one waits for somebody.</summary>
    private void StepTraps(float stepSeconds)
    {
        IReadOnlyList<TrapDef> traps = Level.Def.Traps;
        if (traps.Count == 0)
        {
            return;
        }

        if (_trapSpot is null)
        {
            _trapSpot = new int[traps.Count];
            _trapProp = new int[traps.Count];
            _trapArmIn = new float[traps.Count];
            _trapSprung = new bool[traps.Count];
            for (int i = 0; i < traps.Count; i++)
            {
                _trapSpot[i] = IndexOfDevice(traps[i].Spot);
                _trapProp[i] = traps[i].Prop is string prop ? IndexOfProp(prop) : -1;
                _trapArmIn[i] = traps[i].ArmSeconds;
            }
        }

        for (int i = 0; i < traps.Count; i++)
        {
            if (_trapSprung![i] || _trapSpot[i] < 0 || !Devices.Status[_trapSpot[i]].Opened)
            {
                continue;
            }

            _trapArmIn![i] -= stepSeconds;
            if (_trapArmIn[i] <= 0f && AnyoneIn(traps[i]))
            {
                Spring(i, traps[i]);
            }
        }
    }

    private int IndexOfDevice(string id)
    {
        for (int i = 0; i < Level.Def.Devices.Count; i++)
        {
            if (Level.Def.Devices[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    private int IndexOfProp(string id)
    {
        for (int i = 0; i < Level.Props.Count; i++)
        {
            if (Level.Props[i].Def.Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Whether a figure's feet are in a trap's box.</summary>
    private static bool InBox(TrapDef trap, Vector3 feet) =>
        trap.Box.Length == 4 && feet.X >= trap.Box[0] && feet.Z >= trap.Box[1] && feet.X <= trap.Box[2] && feet.Z <= trap.Box[3]
        && (trap.Heights.Length != 2 || (feet.Y >= trap.Heights[0] && feet.Y <= trap.Heights[1]));

    /// <summary>Whether a guard is one a trap is for: in the level, on his feet, and not a practice dummy.</summary>
    private bool IsUp(int guard)
    {
        GuardState state = Guards.All[guard];
        FigureState body = Figures.States[state.Figure];
        return state.Mind is not (GuardMind.Reserve or GuardMind.Down) && !body.IsDown && !body.Absent && !state.Def.Dummy;
    }

    private bool AnyoneIn(TrapDef trap)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            if (IsUp(g) && InBox(trap, Figures.States[Guards.All[g].Figure].Position))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The trap goes: what its kind does, once.</summary>
    private void Spring(int index, TrapDef trap)
    {
        _trapSprung![index] = true;
        TrapsSprung++;

        // Spent: its place shows it (no lamp, and no beams from one that made them).
        Devices.Status[_trapSpot![index]].State = DeviceState.Broken;
        DeviceDef spot = Level.Def.Devices[_trapSpot![index]];
        Vector3 at = trap.At ?? spot.Position;
        int room = Level.FindRoom(at + Vector3.UnitY * 0.1f, Devices.Status[_trapSpot[index]].Room);
        room = room >= 0 ? room : Devices.Status[_trapSpot[index]].Room;
        int downBefore = GuardsDown();
        Events.Add(new SimEvent(SimEventKind.TrapSprung, index, at, trap.Metres, Detail: (int)trap.Kind));
        if (trap.Sprung.Length > 0)
        {
            Messages.Add(trap.Sprung);
        }

        // Its load is gone; unless something moves it (GameSim.Movers.cs), which then sees it fall first.
        if (_trapProp![index] >= 0 && !MoverOwns(_trapProp[index]))
        {
            State.PropGone[_trapProp[index]] = true;
        }

        switch (trap.Kind)
        {
            case TrapKind.Blast:
                Explode(new Blast(at, room, trap.Metres, trap.Damage));
                break;

            case TrapKind.Steam:
                // Whoever is in the doorway takes it in the face; then nobody sees through it for a while.
                HurtEveryoneIn(trap, at);
                if (room >= 0)
                {
                    LetOffSteam(room, at);
                }

                Guards.OnNoise(at, room, KettleNoiseMetres, gunshot: false, seconds: 0.5f);
                break;

            case TrapKind.Drop:
                HurtEveryoneIn(trap, at + Vector3.UnitY * 2f);
                Guards.OnNoise(at, room, ClankNoiseMetres, gunshot: false, seconds: ClankNoticeSeconds);
                break;

            case TrapKind.Dazzle:
                Flash(at + Vector3.UnitY, trap.Metres * 2f);
                for (int g = 0; g < Guards.All.Count; g++)
                {
                    int figure = Guards.All[g].Figure;
                    Vector3 chest = Figures.States[figure].Position + Vector3.UnitY * 1.2f;
                    if (IsUp(g) && Vector3.Distance(chest, at) <= trap.Metres && Level.HasLineOfSight(State, at + Vector3.UnitY * 0.3f, chest, room))
                    {
                        Guards.OnStruck(figure, at, Seconds, Events, certain: true);
                    }
                }

                break;
        }

        DownedByTraps += GuardsDown() - downBefore;
    }

    /// <summary>Hurts every guard on his feet in a trap's box, as from a point.</summary>
    private void HurtEveryoneIn(TrapDef trap, Vector3 from)
    {
        for (int g = 0; g < Guards.All.Count; g++)
        {
            int figure = Guards.All[g].Figure;
            if (IsUp(g) && InBox(trap, Figures.States[figure].Position))
            {
                bool died = Figures.Hurt(figure, trap.Damage, Seconds, Events);
                Guards.OnBlast(figure, from, died, Events);
            }
        }
    }

    private int GuardsDown()
    {
        int down = 0;
        for (int g = 0; g < Guards.All.Count; g++)
        {
            down += Figures.States[Guards.All[g].Figure].IsDown ? 1 : 0;
        }

        return down;
    }
}
