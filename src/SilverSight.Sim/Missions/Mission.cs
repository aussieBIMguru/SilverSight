using SilverSight.Sim.Actors;
using SilverSight.Sim.Bodies;
using SilverSight.Sim.Core;
using SilverSight.Sim.Gear;
using SilverSight.Sim.World;

namespace SilverSight.Sim.Missions;

/// <summary>Where one objective stands.</summary>
public enum ObjectiveState
{
    /// <summary>Not given yet: it waits for another to be done, and isn't shown.</summary>
    Waiting,
    /// <summary>To do; or, for a rule or someone to protect, kept so far.</summary>
    Open,
    /// <summary>Done, or kept to the end.</summary>
    Done,
    /// <summary>Can no longer be done. The mission goes on, but can't be completed (BRIEF §10).</summary>
    Failed,
}

/// <summary>How the mission stands as a whole.</summary>
public enum MissionOutcome
{
    /// <summary>Still being played.</summary>
    Playing,
    /// <summary>Every objective done and the exit reached.</summary>
    Complete,
    /// <summary>The player is dead.</summary>
    Dead,
    /// <summary>Lost for good with the player alive: what it was all about has happened (<see cref="ClockDef.EndsAfterSeconds"/>).</summary>
    Failed,
}

/// <summary>
/// A level's objectives as the sim plays them (BRIEF §10): each is a condition over the sim's own state,
/// looked at once a step. Nothing is scripted and nothing here changes the world; it only watches, counts,
/// and says what it saw. A level with no mission still has one of these, with no objectives, so the
/// counting is always there.
/// </summary>
public sealed partial class Mission
{
    private readonly ObjectiveDef[] _objectives;
    private readonly ObjectiveState[] _states;
    private readonly Target[][] _targets;
    private readonly int[] _after;
    private readonly int[] _until;
    private readonly int[][] _needsAlive;
    private readonly List<string> _problems = [];

    // What each figure was a step ago, to see who went down this step, and at whose hand.
    private readonly float[] _health;
    private readonly bool[] _knockedOut;
    private readonly long[] _guardHitTick, _stunnedTick;
    private readonly bool[] _harmed;
    private readonly bool[] _counts;
    private readonly bool[] _innocent;
    private readonly bool[] _excepted;
    private readonly bool[] _unruled;
    private int _exceptedKills;
    private bool _alarmWasOn;
    // True from the start, so a mission that begins at its own way out (a boat you come back to) says
    // nothing about it until you have been away and come back.
    private bool _wasAtExit = true;
    private bool? _beganAtExit;
    private bool _ruleKill, _ruleTouch, _ruleHarm, _ruleAlarm, _ruleSeen, _ruleChallenged;
    private readonly int _rank;

    /// <summary>Sets up a level's mission for a difficulty.</summary>
    /// <param name="level">The level.</param>
    /// <param name="difficulty">The difficulty: objectives for harder ones are left out.</param>
    public Mission(Level level, Difficulty difficulty)
    {
        Def = level.Def.Mission;
        int rank = _rank = RankOf(difficulty.Name);
        _objectives = [.. (Def?.Objectives ?? []).Where(objective => RankOf(objective.From) <= rank)];
        _states = new ObjectiveState[_objectives.Length];
        _targets = new Target[_objectives.Length][];
        _after = new int[_objectives.Length];
        _until = new int[_objectives.Length];
        _latched = new ulong[_objectives.Length];
        _needsAlive = new int[_objectives.Length][];
        for (int i = 0; i < _objectives.Length; i++)
        {
            ObjectiveDef objective = _objectives[i];
            _after[i] = IndexOf(OfferedBefore(objective.After));
            _until[i] = IndexOf(objective.Until);
            if (objective.After is not null && _after[i] < 0 && !(Def?.Objectives ?? []).Any(other => other.Id == objective.After))
            {
                _problems.Add($"Objective '{objective.Id}' waits for '{objective.After}', which isn't an objective.");
            }

            _states[i] = _after[i] >= 0 ? ObjectiveState.Waiting : ObjectiveState.Open;
            _targets[i] = Resolve(level, objective, _problems);
            if (objective.Kind == ObjectiveKind.Eliminate)
            {
                // A man who is only there on a harder clearance is nobody's to deal with on this one.
                _targets[i] = [.. _targets[i].Where(target => level.Figures[target.Index].Def.Guard is not GuardDef guard || RankOf(guard.From) <= rank)];
            }
            _needsAlive[i] = NeededAlive(level, objective, _problems);
        }

        int figures = level.Figures.Count;
        _health = new float[figures];
        _knockedOut = new bool[figures];
        _guardHitTick = new long[figures];
        _stunnedTick = new long[figures];
        _harmed = new bool[figures];
        _counts = new bool[figures];
        _innocent = new bool[figures];
        _excepted = new bool[figures];
        _unruled = new bool[figures];
        for (int i = 0; i < figures; i++)
        {
            FigureDef figure = level.Figures[i].Def;
            foreach (ObjectiveDef objective in level.Def.Mission?.Objectives ?? [])
            {
                _excepted[i] |= objective.Rule == AvoidRule.GuardDeaths && Array.IndexOf(objective.Except, figure.Id) >= 0;
                _unruled[i] |= objective.Rule == AvoidRule.HarmCivilian && Array.IndexOf(objective.Except, figure.Id) >= 0;
            }

            _health[i] = Figures.FullHealth;
            _guardHitTick[i] = _stunnedTick[i] = -1;
            // A fighter on the player's side is nobody's to protect: he took his chance.
            _innocent[i] = figure.Role is not (FigureRole.None or FigureRole.Ally);

            // Practice targets and the drill hall's dummies are not people: shooting them is what they are for.
            _counts[i] = _innocent[i] || figure.Guard is { Dummy: false };
        }

        SetUpMade(level);
    }

    /// <summary>
    /// What an objective really waits for at this clearance: one that is only given on a harder one is passed over for whatever that itself
    /// waits for. SURFACE's way in waits for the last stand, and on Agent, where there is none, for the helicopter before it.
    /// </summary>
    private string? OfferedBefore(string? id)
    {
        ObjectiveDef[] all = Def?.Objectives ?? [];
        for (int hops = 0; id is not null && hops < all.Length; hops++)
        {
            ObjectiveDef? named = Array.Find(all, one => one.Id == id);
            if (named is null || RankOf(named.From) <= _rank)
            {
                return id;
            }

            id = named.After;
        }

        return id;
    }

    /// <summary>The rooms that are the way out at this difficulty: where a hostage is safe. Empty if there is none.</summary>
    public IReadOnlyList<int> ExitRooms
    {
        get
        {
            List<int> rooms = [];
            for (int i = 0; i < _objectives.Length; i++)
            {
                if (_objectives[i].Kind == ObjectiveKind.Escape)
                {
                    rooms.AddRange(_targets[i].Select(target => target.Index));
                }
            }

            return rooms;
        }
    }

    /// <summary>Where a hostage is safe: the mission's safe rooms if it names any, or else the way out.</summary>
    public IReadOnlyList<int> SafeRooms(Level level)
    {
        List<int> rooms = [];
        foreach (string id in Def?.SafeRooms ?? [])
        {
            int room = level.RoomIndex(id);
            if (room >= 0)
            {
                rooms.Add(room);
            }
        }

        return rooms.Count > 0 ? rooms : ExitRooms;
    }

    /// <summary>What goes in front of a radio line's words in the messages, so whoever plays its voice can tell it apart.</summary>
    public const string RadioPrefix = "RADIO: ";

    /// <summary>What goes in front instead where the words come over a loudspeaker (<see cref="MissionDef.Loudspeaker"/>).</summary>
    public const string SpeakerPrefix = "LOUDSPEAKER: ";

    /// <summary>The level's mission, or null if it has none.</summary>
    public MissionDef? Def { get; }

    /// <summary>The objectives in play at this difficulty, in the order they are listed.</summary>
    public IReadOnlyList<ObjectiveDef> Objectives => _objectives;

    /// <summary>What the player has done so far.</summary>
    public MissionStats Stats { get; } = new();

    /// <summary>How the mission stands.</summary>
    public MissionOutcome Outcome { get; private set; }

    /// <summary>Anything in the mission's data that points at something the level hasn't got.</summary>
    public IReadOnlyList<string> Problems => _problems;

    /// <summary>
    /// Why the mission can no longer be completed, in capitals: the first objective to fail and what
    /// failed it. Null while nothing has.
    /// </summary>
    public string? FailedBecause { get; private set; }

    // True while a destroyed reader's cut-off objectives are being failed, so the reason says so.
    private bool _sealing;

    /// <summary>True when no objective has failed, so the mission can still be completed.</summary>
    public bool CanBeCompleted
    {
        get
        {
            for (int i = 0; i < _states.Length; i++)
            {
                if (_states[i] == ObjectiveState.Failed)
                {
                    return false;
                }
            }

            return true;
        }
    }

    /// <summary>
    /// How many objectives are still to do: given, not done, and not a rule that is only being kept. One
    /// that waits for another isn't counted until it is given, so the number matches the list the player sees.
    /// </summary>
    public int Remaining
    {
        get
        {
            int left = 0;
            for (int i = 0; i < _states.Length; i++)
            {
                left += _states[i] == ObjectiveState.Open && !IsKept(_objectives[i].Kind) ? 1 : 0;
            }

            return left;
        }
    }

    /// <summary>
    /// Whether an open objective still wants something that lies in a room a coupling in this level would
    /// drop: asked before the lever is pulled, so the player is told once.
    /// </summary>
    public bool WantsSomethingAboard(GameSim sim)
    {
        // Asked every step until a coupling goes: plain loops, nothing for the heap.
        IReadOnlyList<DeviceDef> devices = sim.Level.Def.Devices;
        IReadOnlyList<ItemDef> items = sim.Level.Def.Items;
        for (int d = 0; d < devices.Count; d++)
        {
            if (devices[d].Kind != DeviceKind.Coupling)
            {
                continue;
            }

            for (int i = 0; i < _objectives.Length; i++)
            {
                if (_objectives[i].Kind != ObjectiveKind.Collect || _states[i] != ObjectiveState.Open)
                {
                    continue;
                }

                string[] wanted = _objectives[i].Targets;
                for (int item = 0; item < items.Count; item++)
                {
                    if (!sim.Devices.ItemTaken[item] && Array.IndexOf(wanted, items[item].Id) >= 0 && Array.IndexOf(devices[d].Links, items[item].Room) >= 0)
                    {
                        return true;
                    }
                }
            }
        }

        return false;
    }

    /// <summary>Whether an open objective still wants something that lies below a height: asked before a lift leaves it behind for good.</summary>
    public bool WantsSomethingBelow(GameSim sim, float y)
    {
        IReadOnlyList<ItemDef> items = sim.Level.Def.Items;
        for (int i = 0; i < _objectives.Length; i++)
        {
            if (_objectives[i].Kind != ObjectiveKind.Collect || _states[i] != ObjectiveState.Open)
            {
                continue;
            }

            for (int item = 0; item < items.Count; item++)
            {
                if (items[item].Position.Y < y && !sim.Devices.ItemTaken[item] && Array.IndexOf(_objectives[i].Targets, items[item].Id) >= 0)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    /// The words of the first open objective that still has something to do below a height, or somebody to free: a lift that does not come
    /// back stays where it is for it. Null if there is none.
    /// </summary>
    public string? StillToDoBelow(GameSim sim, float y)
    {
        for (int i = 0; i < _objectives.Length; i++)
        {
            if (_states[i] != ObjectiveState.Open)
            {
                continue;
            }

            foreach (Target target in _targets[i])
            {
                bool below = _objectives[i].Kind switch
                {
                    ObjectiveKind.Collect => target.Type == TargetType.Item && !sim.Devices.ItemTaken[target.Index] && sim.Level.Def.Items[target.Index].Position.Y < y,
                    ObjectiveKind.Rescue => sim.Figures.States[target.Index] is { IsAlive: true } body && body.Position.Y < y && sim.People.CountSafe([target.Index], out _, out _) == 0,
                    _ => false,
                };
                if (below)
                {
                    return _objectives[i].Text;
                }
            }
        }

        return null;
    }

    /// <summary>What stands between the player and the way out, for the screen: "NOT YET: CRACK THE SAFE". Null if only leaving is left.</summary>
    public string? NotYet() => !CanBeCompleted
        ? "THE MISSION HAS FAILED"
        : RemainingBeforeLeaving switch
        {
            0 => null,
            1 when FirstStillToDo() is string what => "NOT YET: " + what.ToUpperInvariant(),
            int left => $"NOT YET: {left} STILL TO DO",
        };

    /// <summary>
    /// How many things are still to do before the way out counts: <see cref="Remaining"/> without the
    /// way out itself. Zero means only leaving is left.
    /// </summary>
    public int RemainingBeforeLeaving
    {
        get
        {
            int left = 0;
            for (int i = 0; i < _states.Length; i++)
            {
                left += _states[i] == ObjectiveState.Open && !IsKept(_objectives[i].Kind) && !IsLeaving(_objectives[i].Kind) ? 1 : 0;
            }

            return left;
        }
    }

    /// <summary>The words of the first thing still to do before the way out counts, or null if there is none: said at the door when it is the only one.</summary>
    private string? FirstStillToDo()
    {
        for (int i = 0; i < _states.Length; i++)
        {
            if (_states[i] == ObjectiveState.Open && !IsKept(_objectives[i].Kind) && !IsLeaving(_objectives[i].Kind))
            {
                return _objectives[i].Text;
            }
        }

        return null;
    }

    /// <summary>Where an objective stands.</summary>
    public ObjectiveState StateOf(int objective) => _states[objective];

    /// <summary>Where the objective with an id stands; <see cref="ObjectiveState.Waiting"/> if it isn't in play.</summary>
    public ObjectiveState StateOf(string id) => IndexOf(id) is >= 0 and int index ? _states[index] : ObjectiveState.Waiting;

    /// <summary>Whether an objective, by id, is one this clearance has and isn't done yet.</summary>
    internal bool StillToDo(string id) => IndexOf(id) is >= 0 and int index && _states[index] != ObjectiveState.Done;

    /// <summary>The easiest difficulty is 0. A name that isn't one counts as the easiest, so nothing is hidden by a slip.</summary>
    public static int RankOf(string? difficulty)
    {
        for (int i = 0; i < Difficulty.All.Count; i++)
        {
            if (string.Equals(Difficulty.All[i].Name, difficulty, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return 0;
    }

    /// <summary>Rules and people to protect are kept, not done: they stay open until something settles them.</summary>
    public static bool IsKept(ObjectiveKind kind) => kind is ObjectiveKind.Avoid or ObjectiveKind.Protect;

    /// <summary>Whether doing this is what ends the mission: it is never among what is still to do before leaving.</summary>
    private static bool IsLeaving(ObjectiveKind kind) => kind is ObjectiveKind.Escape or ObjectiveKind.Taken or ObjectiveKind.Board;

    /// <summary>A guard's round struck this figure this step: if it dies of it, that isn't the player's doing.</summary>
    internal void NoteGuardHit(int figure, long tick) => _guardHitTick[figure] = tick;

    /// <summary>Whether a guard's round struck this figure at a step.</summary>
    internal bool GuardHitNow(int figure, long tick) => _guardHitTick[figure] == tick;

    /// <summary>A stun grenade put this bystander to sleep this step: that harms nobody (ACT2 §3).</summary>
    internal void NoteStunned(int figure, long tick) => _stunnedTick[figure] = tick;

    /// <summary>One step: count what happened, then look at each objective.</summary>
    internal void Step(GameSim sim, float stepSeconds)
    {
        if (Outcome != MissionOutcome.Playing)
        {
            return;
        }

        // The time is the time it took, not the time it took to be thanked.
        Stats.Seconds += sim.CourseClosing ? 0f : stepSeconds;
        Count(sim);
        if (sim.PlayerDead)
        {
            Outcome = MissionOutcome.Dead;
            return;
        }

        JudgeSealed(sim);

        // Things to do first, then rules and people to protect: a rule that lasts until something is done
        // lifts in the step it is done, before anything can end the mission over its head.
        for (int pass = 0; pass < 2; pass++)
        {
            for (int i = 0; i < _objectives.Length; i++)
            {
                if (IsKept(_objectives[i].Kind) != (pass == 1))
                {
                    continue;
                }

                if (_states[i] == ObjectiveState.Waiting && (_states[_after[i]] == ObjectiveState.Done || (_objectives[i].AfterCount > 0 && DevicesDealtWith(sim, _objectives[i].After!) >= _objectives[i].AfterCount)))
                {
                    _states[i] = ObjectiveState.Open;
                    sim.Messages.Add("NEW OBJECTIVE: " + _objectives[i].Text.ToUpperInvariant());
                }

                if (_states[i] is ObjectiveState.Open or ObjectiveState.Waiting && AnyNeededIsDead(sim, i))
                {
                    // Someone it needed is dead before it was done: it never can be now.
                    Settle(sim, i, ObjectiveState.Failed);
                }
                else if (_states[i] == ObjectiveState.Open && TooLate(sim, i))
                {
                    _tooLate = true;
                    Settle(sim, i, ObjectiveState.Failed);
                    _tooLate = false;
                }
                else if (_states[i] == ObjectiveState.Open && _objectives[i].Kind != ObjectiveKind.Escape)
                {
                    Settle(sim, i, Judge(sim, i));
                }
            }
        }

        _ruleKill = _ruleTouch = _ruleHarm = _ruleAlarm = _ruleSeen = _ruleChallenged = false;
        _ruleMade = false;
        Leave(sim);
    }

    /// <summary>The figures an objective needs alive, by index.</summary>
    private static int[] NeededAlive(Level level, ObjectiveDef objective, List<string> problems)
    {
        List<int> found = [];
        foreach (string id in objective.NeedsAlive)
        {
            int figure = -1;
            for (int i = 0; i < level.Figures.Count; i++)
            {
                figure = level.Figures[i].Def.Id == id ? i : figure;
            }

            if (figure >= 0)
            {
                found.Add(figure);
            }
            else
            {
                problems.Add($"Objective '{objective.Id}' needs '{id}' alive, and the level has nobody of that name.");
            }
        }

        return [.. found];
    }

    private bool AnyNeededIsDead(GameSim sim, int index)
    {
        int[] needed = _needsAlive[index];
        for (int i = 0; i < needed.Length; i++)
        {
            if (sim.Figures.States[needed[i]].IsDown)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether there is a friend on the radio yet (<see cref="MissionDef.RadioAfter"/>).</summary>
    public bool RadioUp => !_radioGone && (Def?.RadioAfter is not string after || StateOf(after) == ObjectiveState.Done);

    private bool _radioGone;

    /// <summary>Whoever was on the radio has gone from it for good: nothing more is said in their voice.</summary>
    internal void LoseTheRadio() => _radioGone = true;

    /// <summary>For a picture of a mission part-way through: an objective is done. False if there is none of that name.</summary>
    internal bool FinishForPicture(string id)
    {
        int index = IndexOf(id);
        if (index >= 0)
        {
            _states[index] = ObjectiveState.Done;
        }

        return index >= 0;
    }

    /// <summary>Why a rescue has failed: by name, where one of those it was about has died and has a name.</summary>
    private string WhoIsDead(GameSim sim, int index)
    {
        Target[] targets = _targets[index];
        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i].Type == TargetType.Figure && !sim.Figures.States[targets[i].Index].IsAlive && sim.People.NameOf(targets[i].Index) is string name)
            {
                return $": {name} IS DEAD";
            }
        }

        // A rescue that names nobody is about everyone who is held.
        for (int i = 0; targets.Length == 0 && i < sim.People.All.Count; i++)
        {
            int figure = sim.People.All[i].Figure;
            if (!sim.Figures.States[figure].IsAlive && sim.People.NameOf(figure) is string name)
            {
                return $": {name} IS DEAD";
            }
        }

        return ": THEY ARE DEAD";
    }

    /// <summary>Records a verdict on an objective, and tells the player.</summary>
    private void Settle(GameSim sim, int index, ObjectiveState verdict)
    {
        if (verdict == _states[index])
        {
            return;
        }

        _states[index] = verdict;
        ObjectiveDef objective = _objectives[index];
        bool done = verdict == ObjectiveState.Done;
        sim.Events.Add(new SimEvent(done ? SimEventKind.ObjectiveDone : SimEventKind.ObjectiveFailed, index, sim.Player.Position));

        // A rule that lifts is not something done, so it is only spoken of if the handler has a line for it.
        if (!done)
        {
            // The screen keeps the last thing said to it, so where there is a better reason than the rule's own words it is in the same line.
            bool calledIn = objective.Rule == AvoidRule.CalledIn && objective.Kind == ObjectiveKind.Avoid;
            sim.Messages.Add(calledIn ? "FAILED: THE CALL GOT OUT" : "FAILED: " + objective.Text.ToUpperInvariant());

            // The first failure is the reason the mission cannot be completed: kept, so it can be shown
            // for as long as the player goes on.
            FailedBecause ??= objective.Text.ToUpperInvariant() + (_sealing ? ": SEALED OUT BY A DESTROYED READER" : _tooLate ? TooLateReason : objective.Kind switch
            {
                ObjectiveKind.Use or ObjectiveKind.Open => ": IT WAS DESTROYED",
                ObjectiveKind.Rescue or ObjectiveKind.Protect or ObjectiveKind.Capture => WhoIsDead(sim, index),
                ObjectiveKind.Avoid when objective.Rule == AvoidRule.Tanks => ": TANKS COMPROMISED",
                ObjectiveKind.Avoid => calledIn ? ": THE CALL GOT OUT" : ": THE RULE WAS BROKEN",
                _ => ": IT CANNOT BE DONE NOW",
            });
        }
        else if (objective.Radio is not null && RadioUp)
        {
            sim.Messages.Add((Def?.Loudspeaker == true ? SpeakerPrefix : RadioPrefix) + objective.Radio.ToUpperInvariant());
        }
        else if (!IsKept(objective.Kind))
        {
            sim.Messages.Add("DONE: " + objective.Text.ToUpperInvariant());
        }
    }

    /// <summary>Seconds nobody must have seen or been looking for the player before a way out counts as arriving unfollowed. A first guess.</summary>
    public const float UnfollowedSeconds = 12f;

    private double _lastHunted = double.NegativeInfinity;

    /// <summary>The way out: it ends the mission if everything else is done, and otherwise says what is left.</summary>
    private void Leave(GameSim sim)
    {
        int exit = -1;
        bool othersDone = true, hasExit = false, anythingToDo = false;
        for (int i = 0; i < _objectives.Length; i++)
        {
            bool kept = IsKept(_objectives[i].Kind);
            if (_objectives[i].Kind == ObjectiveKind.Escape)
            {
                hasExit = true;
                exit = _states[i] == ObjectiveState.Open ? i : exit;
            }
            else
            {
                anythingToDo |= !kept;
                othersDone &= _states[i] == ObjectiveState.Done || (_states[i] == ObjectiveState.Open && kept);
            }
        }

        // A mission with no way out to reach ends when the last thing is done; one that is nothing but
        // rules has nothing to do, and never ends.
        bool atExit = hasExit ? exit >= 0 && InOneOf(sim, _targets[exit]) : anythingToDo;

        _beganAtExit ??= atExit;

        // "Arrive with nobody following": while anyone has you in sight or is looking for you, being at
        // the way out is not arriving. Lose them and it counts.
        bool followed = false;
        for (int i = 0; i < _objectives.Length && atExit; i++)
        {
            followed |= _objectives[i] is { Kind: ObjectiveKind.Avoid, Rule: AvoidRule.Followed } && _states[i] == ObjectiveState.Open;
        }

        // Followed means hunted now, or within the last few seconds: stepping through the door with a
        // man watching and standing inside until he looks away is not losing him.
        _lastHunted = sim.Guards.Hunting ? sim.Seconds : _lastHunted;
        followed &= sim.Seconds - _lastHunted < UnfollowedSeconds;

        if (atExit && othersDone && followed)
        {
            if (!_wasAtExit)
            {
                sim.Messages.Add("YOU WERE FOLLOWED: LOSE THEM FIRST");
            }
        }
        else if (atExit && othersDone && sim.LeaverToWaitFor() is string waitFor)
        {
            // Someone who is leaving with you has not got here yet (LeaverDef.WaitFor).
            if (!_wasAtExit)
            {
                sim.Messages.Add(waitFor);
            }
        }
        else if (atExit && othersDone && sim.LastWordToCome)
        {
            // Someone is half way through what they have to say, and is to have the last word.
        }
        else if (atExit && othersDone && sim.Jumping && !sim.JumpOver)
        {
            // Still on the way down: over when the jump is.
        }
        else if (atExit && othersDone)
        {
            Complete(sim, exit);
        }
        else if (atExit && hasExit && !_wasAtExit && (!CanBeCompleted || _beganAtExit == false || AnythingDone()))
        {
            // Where the way out is also where you came in (BARRACKS' trees), stepping back to it in the first
            // minute is not trying to leave: there it is said only once something has been done. Anywhere else
            // coming to it is, and silence reads as a fault (the hostile review of STREETS).
            sim.Messages.Add(NotYet() ?? $"NOT YET: {RemainingBeforeLeaving} STILL TO DO");
        }

        _wasAtExit = atExit;
    }

    /// <summary>Whether any of the things there are to do has been done yet.</summary>
    private bool AnythingDone()
    {
        for (int i = 0; i < _objectives.Length; i++)
        {
            if (_states[i] == ObjectiveState.Done && _objectives[i].Kind != ObjectiveKind.Escape && !IsKept(_objectives[i].Kind))
            {
                return true;
            }
        }

        return false;
    }

    private void Complete(GameSim sim, int exit)
    {
        // Rules kept and people protected to the end are settled as done.
        for (int i = 0; i < _objectives.Length; i++)
        {
            if (_states[i] == ObjectiveState.Open && (IsKept(_objectives[i].Kind) || i == exit))
            {
                _states[i] = ObjectiveState.Done;
            }
        }

        Outcome = MissionOutcome.Complete;
        sim.Events.Add(new SimEvent(SimEventKind.MissionComplete, -1, sim.Player.Position));
        sim.Messages.Add(sim.Level.Def.Mission?.EndStamp ?? "MISSION COMPLETE");
    }

    /// <summary>Counts what happened this step, and notes which rules it broke.</summary>
    private void Count(GameSim sim)
    {
        bool alarm = sim.Guards.AlarmOn;
        if (alarm && !_alarmWasOn)
        {
            Stats.Alarms++;
            _ruleAlarm = true;
        }

        _alarmWasOn = alarm;
        _ruleChallenged |= sim.Guards.Challenged;
        NoteMade(sim);
        NoteSightings(sim);
        Stats.HostagesSaved = sim.People.HostagesSafe;
        Stats.HostagesLost = sim.People.HostagesDead;
        if (!Stats.Seen)
        {
            IReadOnlyList<GuardState> guards = sim.Guards.All;
            for (int i = 0; i < guards.Count; i++)
            {
                if (guards[i].HasSpotted && !guards[i].Senseless)
                {
                    Stats.Seen = _ruleSeen = true;
                    break;
                }
            }
        }

        IReadOnlyList<FigureState> figures = sim.Figures.States;
        for (int i = 0; i < figures.Count; i++)
        {
            FigureState figure = figures[i];
            bool byGuard = _guardHitTick[i] == sim.Tick;
            if (_counts[i] && !byGuard)
            {
                bool hurt = figure.Health < _health[i];
                if (hurt && figure.Health <= 0f)
                {
                    // Someone knocked out and then killed was counted as knocked out; now he is a kill.
                    Stats.Kills++;
                    _exceptedKills += _excepted[i] ? 1 : 0;
                    Stats.KnockOuts -= _knockedOut[i] ? 1 : 0;
                    _ruleKill = _ruleTouch = true;
                }
                else if (figure.KnockedOut && !_knockedOut[i] && figure.Health > 0f)
                {
                    Stats.KnockOuts++;
                    _ruleTouch = true;
                }

                // Somebody woken by the player, and put back to sleep before they can fetch anyone, has not been hurt.
                if (_innocent[i] && (hurt || (figure.KnockedOut && !_knockedOut[i] && !sim.Level.Figures[i].Def.MayBeStunned && _stunnedTick[i] != sim.Tick && !sim.People.HasWoken(i))))
                {
                    // People, not hits: one man hit three times is one man.
                    Stats.CiviliansHarmed += _harmed[i] ? 0 : 1;
                    _harmed[i] = true;
                    _ruleHarm |= !_unruled[i];
                }

                if (_innocent[i] && hurt && figure.Health <= 0f)
                {
                    Stats.CiviliansKilled++;
                }
            }

            _health[i] = figure.Health;
            _knockedOut[i] = figure.KnockedOut;
        }
    }

    private int IndexOf(string? id)
    {
        if (id is null)
        {
            return -1;
        }

        for (int i = 0; i < _objectives.Length; i++)
        {
            if (_objectives[i].Id == id)
            {
                return i;
            }
        }

        return -1;
    }
}
