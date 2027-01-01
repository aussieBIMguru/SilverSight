using SilverSight.Sim.Actors;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Achievements;

/// <summary>
/// Watches one run for the achievements it earns (R68). It looks at each step once everything in it has happened, changes nothing,
/// and draws no chance, so a run plays the same with it or without. What is earned is earned there and then: several are for dying,
/// or for failing. The rules are in the other parts of this class, an act to each.
/// </summary>
public sealed partial class AchievementWatch
{
    private readonly GameSim _sim;
    private readonly Action<SimEvent>?[] _on = new Action<SimEvent>?[Enum.GetValues<SimEventKind>().Length];
    private readonly List<Action<float>> _each = [];
    private readonly List<string> _earned = [], _missing = [];

    // How each guard was when the last step ended: what somebody was doing when he was put down is gone by the time it is asked.
    private readonly bool[] _wasAsleep, _wasOnToThem;
    private readonly GuardMind[] _wasMinded;
    private bool _wasSeen, _wasRung;
    private int _from;

    /// <summary>Sets up the rules for the level a sim is running.</summary>
    internal AchievementWatch(GameSim sim)
    {
        _sim = sim;
        int guards = sim.Guards.All.Count;
        (_wasAsleep, _wasOnToThem, _wasMinded) = (new bool[guards], new bool[guards], new GuardMind[guards]);
        Remember();
        if (sim.Level.Def.Mission is null)
        {
            return;
        }

        WatchAnyMission();
        string level = sim.Level.Def.Id;
        if (!WatchActOne(level) && !WatchActTwo(level))
        {
            WatchActThree(level);
        }
    }

    /// <summary>What this run has earned so far, by id, in the order it was earned.</summary>
    public IReadOnlyList<string> Earned => _earned;

    /// <summary>Names the rules ask the level for that it hasn't got: always empty, or a rule can never be met. For the tests.</summary>
    internal IReadOnlyList<string> Missing => _missing;

    /// <summary>A step is about to begin: what it raises starts here.</summary>
    internal void Begin() => _from = _sim.Events.Count;

    /// <summary>Looks at the step that has just been taken.</summary>
    internal void Step(float stepSeconds)
    {
        for (int i = _from; i < _sim.Events.Count; i++)
        {
            SimEvent happened = _sim.Events[i];
            _on[(int)happened.Kind]?.Invoke(happened);
        }

        foreach (Action<float> look in _each)
        {
            look(stepSeconds);
        }

        Remember();
    }

    private void Remember()
    {
        IReadOnlyList<GuardState> guards = _sim.Guards.All;
        for (int g = 0; g < guards.Count; g++)
        {
            (_wasAsleep[g], _wasOnToThem[g], _wasMinded[g]) = (guards[g].Asleep, guards[g].HasSpotted, guards[g].Mind);
        }

        (_wasSeen, _wasRung) = (_sim.Mission.Stats.Seen, _sim.Mission.Stats.Alarms > 0);
    }

    // ---- What the rules are written with. ----

    private void Award(string id)
    {
        if (!_earned.Contains(id))
        {
            _earned.Add(id);
        }
    }

    private void On(SimEventKind kind, Action<SimEvent> then) => _on[(int)kind] += then;

    private void Each(Action<float> look) => _each.Add(look);

    /// <summary>Earned the first time something is so.</summary>
    private void When(string id, Func<bool> so) => Each(_ =>
    {
        if (so())
        {
            Award(id);
        }
    });

    /// <summary>Earned if something is so as the mission is finished.</summary>
    private void AtTheEnd(string id, Func<bool> so) => On(SimEventKind.MissionComplete, _ =>
    {
        if (so())
        {
            Award(id);
        }
    });

    /// <summary>Earned once something has been so for long enough without a break.</summary>
    private void Lasting(string id, float seconds, Func<bool> so)
    {
        float held = 0f;
        Each(step =>
        {
            held = so() ? held + step : 0f;
            if (held >= seconds)
            {
                Award(id);
            }
        });
    }

    /// <summary>Earned by picking something up.</summary>
    private void Taking(string id, string item)
    {
        int wanted = Item(item);
        On(SimEventKind.ItemPickedUp, e =>
        {
            if (e.Subject == wanted)
            {
                Award(id);
            }
        });
    }

    /// <summary>Somebody goes down, dead or asleep.</summary>
    private void OnDown(Action<int, Harm> then)
    {
        On(SimEventKind.FigureDown, e => then(e.Subject, _sim.Figures.DownBy(e.Subject)));
        On(SimEventKind.FigureKnockedOut, e => then(e.Subject, _sim.Figures.DownBy(e.Subject)));
    }

    private void OnDone(string objective, Action then)
    {
        int wanted = Objective(objective);
        On(SimEventKind.ObjectiveDone, e =>
        {
            if (e.Subject == wanted)
            {
                then();
            }
        });
    }

    private bool IsDone(string objective) => _sim.Mission.StateOf(objective) == ObjectiveState.Done;

    /// <summary>Whether something happened in the step being looked at.</summary>
    private bool Happened(SimEventKind kind)
    {
        for (int i = _from; i < _sim.Events.Count; i++)
        {
            if (_sim.Events[i].Kind == kind)
            {
                return true;
            }
        }

        return false;
    }

    private bool IsGuard(int figure) => _sim.Guards.GuardOf(figure) is >= 0 and int guard && !_sim.Guards.All[guard].Def.Dummy;

    private bool IsDown(int figure) => figure >= 0 && _sim.Figures.States[figure].IsDown;

    private bool IsUp(int figure) => figure >= 0 && !_sim.Figures.States[figure].IsDown && !_sim.Figures.States[figure].Absent;

    private bool IsAlive(int figure) => figure >= 0 && _sim.Figures.States[figure].IsAlive;

    private bool AllDown(int[] figures)
    {
        foreach (int figure in figures)
        {
            if (!IsDown(figure))
            {
                return false;
            }
        }

        return figures.Length > 0;
    }

    /// <summary>Whether this difficulty has somebody in it.</summary>
    private bool Serves(int figure) =>
        figure >= 0 && (_sim.Level.Def.Figures[figure].Guard is not GuardDef guard || Mission.RankOf(guard.From) <= _sim.Mission.Rank);

    private bool In(int room) => room >= 0 && _sim.Player.Room == room;

    private bool In(int[] rooms) => _sim.Player.Room >= 0 && Array.IndexOf(rooms, _sim.Player.Room) >= 0;

    private bool DiedOf(string cause) => _sim.PlayerDead && _sim.CauseOfDeath == cause;

    private bool IsOpen(int device) => device >= 0 && _sim.Devices.Status[device].Opened;

    private DeviceKind KindOf(int device) => _sim.Level.Def.Devices[device].Kind;

    private int Figure(string id) => Known(ThingIndex(_sim.Level.Def.Figures, id, one => one.Id), id);

    private int Item(string id) => Known(ThingIndex(_sim.Level.Def.Items, id, one => one.Id), id);

    private int Device(string id) => Known(ThingIndex(_sim.Level.Def.Devices, id, one => one.Id), id);

    private int Prop(string id) => Known(ThingIndex(_sim.Level.Def.Props, id, one => one.Id), id);

    private int Laser(string id) => Known(ThingIndex(_sim.Level.Def.Lasers, id, one => one.Id), id);

    private int Seat(string id) => Known(ThingIndex(_sim.Level.Def.Seats, id, one => one.Id), id);

    private int Objective(string id) => Known(ThingIndex(_sim.Level.Def.Mission!.Objectives, id, one => one.Id), id);

    private int Room(string id) => Known(_sim.Level.RoomIndex(id), id);

    private int[] Figures(IEnumerable<string> ids) => [.. ids.Select(Figure)];

    private int[] Rooms(params string[] ids) => [.. ids.Select(Room)];

    private static int ThingIndex<T>(IReadOnlyList<T> things, string id, Func<T, string> idOf)
    {
        for (int i = 0; i < things.Count; i++)
        {
            if (idOf(things[i]) == id)
            {
                return i;
            }
        }

        return -1;
    }

    private int Known(int index, string id)
    {
        if (index < 0)
        {
            _missing.Add(id);
        }

        return index;
    }
}
