using SilverSight.Sim.Actors;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Missions;

// How each kind of objective is judged, and how the ids in its data are matched to things in the level.
public sealed partial class Mission
{
    /// <summary>What kind of thing an objective's target turned out to be.</summary>
    private enum TargetType
    {
        Room,
        Item,
        Carried,
        Device,
        Lamp,
        MovingLight,
        Laser,
        Button,
        Prop,
        Figure,
        Helicopter,
    }

    /// <summary>One thing an objective is about: what it is, where it is in its list, and its name.</summary>
    private readonly record struct Target(TargetType Type, int Index, string Name);

    // Jobs once done stay done: a copier collected again doesn't un-plant it. One bit per target.
    private readonly ulong[] _latched;

    /// <summary>Whether anybody the rule counts has made the player out.</summary>
    private static bool SeenByAnyBut(GameSim sim, string[] except)
    {
        IReadOnlyList<GuardState> guards = sim.Guards.All;
        for (int i = 0; i < guards.Count; i++)
        {
            if (guards[i].HasSpotted && !guards[i].Senseless && Array.IndexOf(except, sim.Level.Figures[guards[i].Figure].Def.Id) < 0)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Where an open objective stands now.</summary>
    private ObjectiveState Judge(GameSim sim, int index)
    {
        ObjectiveDef objective = _objectives[index];
        Target[] targets = _targets[index];
        switch (objective.Kind)
        {
            case ObjectiveKind.Reach:
                for (int i = 0; i < targets.Length; i++)
                {
                    if (targets[i].Index == sim.Player.Room)
                    {
                        return ObjectiveState.Done;
                    }
                }

                return ObjectiveState.Open;

            case ObjectiveKind.Collect:
                // Something left lying in a room that has been left behind can never be fetched now.
                for (int i = 0; i < targets.Length; i++)
                {
                    if (targets[i].Type == TargetType.Item && !sim.Devices.ItemTaken[targets[i].Index]
                        && (sim.Level.Def.Items[targets[i].Index].Position.Y < sim.LeftBelowY
                            || (sim.Level.RoomIndex(sim.Level.Def.Items[targets[i].Index].Room) is >= 0 and int room && sim.State.RoomGone[room])))
                    {
                        return ObjectiveState.Failed;
                    }
                }

                // An item counts as carried however it came to hand: picked up, or handed over by whoever
                // had it on them (SUMMIT: what Ellery tells you is also the paper in her pocket).
                return All(sim, index, targets, latch: true, static (sim, target) => target.Type == TargetType.Item
                    ? sim.Devices.ItemTaken[target.Index] || Carries(sim, target.Name)
                    : Carries(sim, target.Name));

            case ObjectiveKind.Use:
                if (AnyBrokenBeforeDone(sim, index, targets))
                {
                    return ObjectiveState.Failed;
                }

                return All(sim, index, targets, latch: true, static (sim, target) =>
                    sim.Devices.Status[target.Index].Planted || sim.Devices.Status[target.Index].Opened);

            case ObjectiveKind.Open:
                if (AnyBrokenBeforeDone(sim, index, targets))
                {
                    return ObjectiveState.Failed;
                }

                return All(sim, index, targets, latch: true, static (sim, target) => sim.Devices.Status[target.Index].Opened);

            case ObjectiveKind.Disable:
                // All out at once: a beam that comes back on is not out of action.
                return All(sim, index, targets, latch: false, static (sim, target) => target.Type switch
                {
                    TargetType.Device => sim.Devices.Status[target.Index].State is DeviceState.Off or DeviceState.Broken,
                    TargetType.MovingLight => sim.State.MovingLightOff[target.Index],
                    TargetType.Lamp => !sim.State.LampLit[target.Index],
                    TargetType.Laser => sim.Devices.LaserIsOff(target.Index),
                    TargetType.Button => sim.Guards.IsAlarmButtonBroken(target.Index),
                    _ => false,
                });

            case ObjectiveKind.Destroy when targets.Length > 0 && targets[0].Type == TargetType.Helicopter:
                return JudgeHelicopters(sim, targets);

            case ObjectiveKind.Destroy:
                return All(sim, index, targets, latch: true, static (sim, target) => target.Type == TargetType.Prop
                    ? sim.State.PropGone[target.Index]
                    : sim.Devices.Status[target.Index].State == DeviceState.Broken);

            case ObjectiveKind.Rescue:
                return JudgeRescue(sim, objective, targets);

            case ObjectiveKind.Protect:
                for (int i = 0; i < targets.Length; i++)
                {
                    if (!sim.Figures.States[targets[i].Index].IsAlive)
                    {
                        return ObjectiveState.Failed;
                    }
                }

                return ObjectiveState.Open;

            case ObjectiveKind.Avoid:
                bool broken = objective.Rule switch
                {
                    AvoidRule.Alarm => _ruleAlarm,
                    AvoidRule.Seen => objective.Except.Length == 0 ? _ruleSeen : SeenByAnyBut(sim, objective.Except),
                    AvoidRule.Kill => _ruleKill,
                    AvoidRule.HarmCivilian => _ruleHarm,
                    AvoidRule.Challenged => _ruleChallenged,
                    AvoidRule.CivilianDeaths => Stats.CiviliansKilled > (_rank < objective.Allowed.Length ? objective.Allowed[_rank] : 0),
                    AvoidRule.CiviliansHurt => Stats.CiviliansHarmed > (_rank < objective.Allowed.Length ? objective.Allowed[_rank] : 0),
                    AvoidRule.GuardDeaths => Stats.Kills - Stats.CiviliansKilled - _exceptedKills > (_rank < objective.Allowed.Length ? objective.Allowed[_rank] : 0),

                    // Never broken: while you are followed the way out simply does not count (see Leave).
                    AvoidRule.Followed => false,
                    AvoidRule.LoseGround => sim.FloorsLost > 0,
                    AvoidRule.Made => _ruleMade,
                    AvoidRule.Caught => sim.TimesCaught > (_rank < objective.Allowed.Length ? objective.Allowed[_rank] : 0),
                    AvoidRule.Heard => sim.ShotsHeard > 0,
                    AvoidRule.CalledIn => sim.CallIsOut,
                    AvoidRule.Public => sim.PublicBroken,
                    AvoidRule.WrongFace => sim.WrongFaces > 0,
                    AvoidRule.Tanks => sim.TankBroken,
                    AvoidRule.Sightings => Sightings > (_rank < objective.Allowed.Length ? objective.Allowed[_rank] : 0),

                    // Never broken here: its clock fails it (Mission.Clock.cs).
                    AvoidRule.OutOfTime => false,
                    _ => _ruleTouch,
                };
                if (broken)
                {
                    return ObjectiveState.Failed;
                }

                // Kept to, and over with, the moment somebody else fires: what is done next may wait for it.
                if (objective.Rule is AvoidRule.Public or AvoidRule.WrongFace && sim.PublicIsOver)
                {
                    return ObjectiveState.Done;
                }

                return _until[index] >= 0 && _states[_until[index]] == ObjectiveState.Done ? ObjectiveState.Done : ObjectiveState.Open;

            case ObjectiveKind.Hold:
                return sim.SiegeOver || sim.HeldOut(objective.Id) ? ObjectiveState.Done : ObjectiveState.Open;

            case ObjectiveKind.Finale:
                return sim.FinaleOver ? ObjectiveState.Done : ObjectiveState.Open;

            case ObjectiveKind.Duel:
                return sim.DuelBeaten || sim.Twins == TwinsStage.Over ?ObjectiveState.Done : ObjectiveState.Open;

            case ObjectiveKind.Station:
                return All(sim, index, targets, latch: true, static (sim, target) => sim.StationOf(target.Name) == StationStage.Passed);

            case ObjectiveKind.Screened:
                return sim.Screening == ScreeningStage.Through ? ObjectiveState.Done : ObjectiveState.Open;

            case ObjectiveKind.Tag:
                return All(sim, index, targets, latch: true, static (sim, target) => sim.IsTagged(target.Name));

            case ObjectiveKind.Listen:
                for (int i = 0; i < targets.Length; i++)
                {
                    if (!sim.HasHeard(targets[i].Name) && sim.Figures.States[targets[i].Index].IsDown)
                    {
                        return ObjectiveState.Failed;
                    }
                }

                return All(sim, index, targets, latch: true, static (sim, target) => sim.HasHeard(target.Name));

            case ObjectiveKind.Board:
                return sim.BoardingOver || sim.RideOver || sim.RampOver || sim.JetOver ? ObjectiveState.Done : ObjectiveState.Open;

            case ObjectiveKind.Taken:
                return sim.TakenOver ? ObjectiveState.Done : ObjectiveState.Open;

            case ObjectiveKind.Eliminate:
                return objective.DownWillDo
                    ? All(sim, index, targets, latch: true, static (sim, target) => sim.Figures.States[target.Index].IsDown)
                    : All(sim, index, targets, latch: true, static (sim, target) => !sim.Figures.States[target.Index].IsAlive);

            case ObjectiveKind.Capture:
                for (int i = 0; i < targets.Length; i++)
                {
                    if (!sim.Figures.States[targets[i].Index].IsAlive)
                    {
                        return ObjectiveState.Failed;
                    }
                }

                return All(sim, index, targets, latch: false, static (sim, target) =>
                    sim.Figures.States[target.Index].KnockedOut
                    || (sim.Guards.GuardOf(target.Index) is >= 0 and int guard && sim.Guards.All[guard].Mind == GuardMind.HandsUp));

            default:
                return ObjectiveState.Open;
        }
    }

    /// <summary>
    /// Done when a test holds for every target. With <paramref name="latch"/>, a target that has once passed
    /// stays passed. An objective with no targets is never done by this: it would be done before it began.
    /// </summary>
    private ObjectiveState All(GameSim sim, int index, Target[] targets, bool latch, Func<GameSim, Target, bool> test)
    {
        bool all = targets.Length > 0;
        for (int i = 0; i < targets.Length; i++)
        {
            ulong bit = 1UL << (i & 63);
            bool passed = (latch && (_latched[index] & bit) != 0) || test(sim, targets[i]);
            if (passed && latch)
            {
                _latched[index] |= bit;
            }

            all &= passed;
        }

        return all ? ObjectiveState.Done : ObjectiveState.Open;
    }

    /// <summary>True when a device this objective still needs has been destroyed: the job can never be done.</summary>
    private bool AnyBrokenBeforeDone(GameSim sim, int index, Target[] targets)
    {
        for (int i = 0; i < targets.Length; i++)
        {
            bool done = (_latched[index] & (1UL << (i & 63))) != 0;
            if (!done && sim.Devices.Status[targets[i].Index].State == DeviceState.Broken)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether the player carries something by name: what a safe, a terminal or a copier gave, or a key.</summary>
    private static bool Carries(GameSim sim, string name)
    {
        IReadOnlyList<string> quest = sim.Devices.Quest;
        for (int i = 0; i < quest.Count; i++)
        {
            if (quest[i] == name)
            {
                return true;
            }
        }

        return sim.Devices.Keys.Contains(name);
    }

    /// <summary>Any one of the helicopters named will do. Once the last of them has flown off, none can.</summary>
    private static ObjectiveState JudgeHelicopters(GameSim sim, Target[] targets)
    {
        bool chance = false;
        for (int i = 0; i < targets.Length; i++)
        {
            HelicopterStage stage = sim.HelicopterDoing(targets[i].Index);
            if (stage is HelicopterStage.Falling or HelicopterStage.Sinking or HelicopterStage.Down)
            {
                return ObjectiveState.Done;
            }

            chance |= stage != HelicopterStage.Left;
        }

        return chance ? ObjectiveState.Open : ObjectiveState.Failed;
    }

    /// <summary>True when the player stands in one of an objective's rooms.</summary>
    private static bool InOneOf(GameSim sim, Target[] rooms)
    {
        for (int i = 0; i < rooms.Length; i++)
        {
            if (rooms[i].Index == sim.Player.Room)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Matches each id an objective names to a thing in the level, by what its kind can be about.</summary>
    private static Target[] Resolve(Level level, ObjectiveDef objective, List<string> problems)
    {
        List<Target> found = [];
        LevelDef def = level.Def;
        foreach (string id in objective.Targets)
        {
            Target? target = objective.Kind switch
            {
                ObjectiveKind.Reach or ObjectiveKind.Escape or ObjectiveKind.Taken => level.RoomIndex(id) is >= 0 and int room ? new Target(TargetType.Room, room, id) : (Target?)null,

                // Anything not lying about in the level is something handed over later: always a fair target.
                ObjectiveKind.Collect => In(def.Items, id, item => item.Id, TargetType.Item) ?? new Target(TargetType.Carried, -1, id),
                ObjectiveKind.Use or ObjectiveKind.Open => In(def.Devices, id, device => device.Id, TargetType.Device),
                ObjectiveKind.Disable => In(def.Devices, id, device => device.Id, TargetType.Device)
                    ?? In(level.MovingLights, id, light => light.Def.Id, TargetType.MovingLight)
                    ?? In(level.Lamps, id, lamp => lamp.Def.Id, TargetType.Lamp)
                    ?? In(def.Lasers, id, laser => laser.Id, TargetType.Laser)
                    ?? In(def.Buttons, id, button => button.Id, TargetType.Button),
                ObjectiveKind.Destroy => In(def.Devices, id, device => device.Id, TargetType.Device)
                    ?? In(def.Helicopters, id, helicopter => helicopter.Id, TargetType.Helicopter)
                    ?? In(level.Props, id, prop => prop.Def.Id, TargetType.Prop),
                ObjectiveKind.Avoid => null,
                ObjectiveKind.Tag => In(level.Figures, id, figure => figure.Def.Id, TargetType.Figure) ?? In(level.Props, id, prop => prop.Def.Id, TargetType.Prop),
                ObjectiveKind.Listen => (def.Mission?.Listening ?? []).Any(listen => listen.Who == id) ? In(level.Figures, id, figure => figure.Def.Id, TargetType.Figure) : null,
                ObjectiveKind.Station => (def.Mission?.Course?.Stations ?? []).Any(station => station.Id == id) ? new Target(TargetType.Carried, -1, id) : null,
                _ => In(level.Figures, id, figure => figure.Def.Id, TargetType.Figure),
            };
            if (target is Target known)
            {
                found.Add(known);
            }
            else
            {
                problems.Add($"Objective '{objective.Id}' is about '{id}', and the level has nothing of that name it could mean.");
            }
        }

        if (found.Count > 64)
        {
            problems.Add($"Objective '{objective.Id}' is about {found.Count} things; 64 is the most one objective can follow.");
            found.RemoveRange(64, found.Count - 64);
        }

        return [.. found];
    }

    /// <summary>The thing with an id in one of the level's lists, as a target; null if that list has none of the name.</summary>
    private static Target? In<T>(IReadOnlyList<T> list, string id, Func<T, string> idOf, TargetType type)
    {
        for (int i = 0; i < list.Count; i++)
        {
            if (idOf(list[i]) == id)
            {
                return new Target(type, i, id);
            }
        }

        return null;
    }

    /// <summary>Hostages safe against how many are wanted: done when enough are, failed when too many are dead for that.</summary>
    private ObjectiveState JudgeRescue(GameSim sim, ObjectiveDef objective, Target[] targets)
    {
        Span<int> figures = stackalloc int[targets.Length];
        for (int i = 0; i < targets.Length; i++)
        {
            figures[i] = targets[i].Index;
        }

        int safe = sim.People.CountSafe(figures, out int dead, out int of);
        if (objective.Allowed.Length > 0)
        {
            // Some may be lost, by clearance, but nobody left behind: done when everyone still alive is safe.
            int allowed = objective.Allowed[Math.Min(_rank, objective.Allowed.Length - 1)];
            return dead > allowed ? ObjectiveState.Failed : of > 0 && safe + dead >= of ? ObjectiveState.Done : ObjectiveState.Open;
        }

        int needed = objective.Count > 0 ? Math.Min(objective.Count, of) : of;
        if (of - dead < needed)
        {
            return ObjectiveState.Failed;
        }

        return needed > 0 && safe >= needed ? ObjectiveState.Done : ObjectiveState.Open;
    }
}
