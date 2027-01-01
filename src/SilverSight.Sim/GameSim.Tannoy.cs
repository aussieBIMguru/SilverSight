using SilverSight.Sim.Actors;
using SilverSight.Sim.Missions;
using SilverSight.Sim.World;

namespace SilverSight.Sim;

// A voice on the loudspeakers that is never quiet (TannoyDef; COUNTDOWN). It speaks in lines of the
// story: subtitles, heard wherever the player is. (R31's floor that went with whoever was on it was
// here too; R36 took it out for a staged end, GameSim.Reckoning.cs.)
public sealed partial class GameSim
{
    /// <summary>Seconds after a new set of lines comes into use before its first is said. A first guess.</summary>
    public const float TannoyTurnSeconds = 2.5f;

    /// <summary>
    /// How long the radio or the base's own voice is taken to need for a line: a breath, and its letters
    /// at a pace slower than any of the clips are read (a test holds them to it).
    /// </summary>
    public const float AirLeadSeconds = 1.3f, AirLettersPerSecond = 10.5f;

    private int _tannoyFigure = -2, _tannoySet = -1, _tannoyLine;
    private double _tannoyNext, _airClearAt;

    /// <inheritdoc cref="AirLeadSeconds"/>
    public static float AirSeconds(int letters) => AirLeadSeconds + letters / AirLettersPerSecond;

    /// <summary>How fast a line on the radio is taken to be read by somebody waiting to cut in on it, in letters a second: about what the clips are, so that they start on its last words. A first guess.</summary>
    public const float CutInLettersPerSecond = 13f;

    /// <summary>Seconds after being held at gunpoint before the radio is heard again. A first guess.</summary>
    private const float CaptiveHushSeconds = 3f;

    private Queue<string>? _radioWaiting;
    private string? _cutsIn;
    private double _cutInAt;
    private bool _sceneOnAir;

    /// <summary>Where the radio takes turns (<see cref="MissionDef.RadioTakesTurns"/>), keeps back what this step put on it until the air is clear, and lets the next one go when it is.</summary>
    /// <param name="from">How many messages there were when the step began.</param>
    private void TakeTurnsOnTheAir(int from)
    {
        if (Level.Def.Mission is not { RadioTakesTurns: true })
        {
            return;
        }

        _radioWaiting ??= new Queue<string>();
        if (Standoff is StandoffStage.Stopped or StandoffStage.Counting)
        {
            // A count waits for nobody, and nothing that was waiting is worth saying over it.
            _radioWaiting.Clear();
            return;
        }
        for (int i = from; i < Messages.Count; i++)
        {
            if (Messages[i].StartsWith(Mission.RadioPrefix, StringComparison.Ordinal))
            {
                _radioWaiting.Enqueue(Messages[i]);
                Messages.RemoveAt(i--);
            }
        }

        if (_goesAfter is string before)
        {
            _goesAfter = null;
            MoveUpBehind(before);
        }

        HushForTheScene();
        if (Captive)
        {
            // Whoever has a gun on the player has the floor, and for a breath after: what is still true by then is said then.
            _airClearAt = Math.Max(_airClearAt, Seconds + CaptiveHushSeconds);
            return;
        }

        // What has stopped being true while it waited is not said at all.
        while (_radioWaiting.Count > 0 && NoLongerTrue(_radioWaiting.Peek()))
        {
            _radioWaiting.Dequeue();
        }

        if (_sayWaiting is { Count: > 0 })
        {
            // Whoever is in the room goes first.
            return;
        }

        for (int i = from; i < Messages.Count; i++)
        {
            if (Messages[i].StartsWith(Mission.SpeakerPrefix, StringComparison.Ordinal))
            {
                // The loudspeakers have just begun.
                return;
            }
        }

        // Somebody breaking in doesn't wait for the other to finish, and nor does whatever is ahead of them in the queue.
        if (_radioWaiting.Count > 0 && Seconds >= (_cutsIn is not null && _radioWaiting.Contains(_cutsIn) ? _cutInAt : _airClearAt))
        {
            _sceneOnAir |= DuelScene;
            Messages.Add(_radioWaiting.Dequeue());
        }
    }

    /// <summary>
    /// Whether somebody on the radio is in the middle of something: of a line, or of several that follow on from one another
    /// (<see cref="RadioCueDef.Follows"/>). SURFACE's launch notice cut Hask off half way through the point of the mission.
    /// </summary>
    private bool SomebodyIsSpeaking(RadioCueDef[] cues)
    {
        if (Seconds < _airClearAt)
        {
            return true;
        }

        foreach (string waiting in _radioWaiting ?? [])
        {
            foreach (RadioCueDef cue in cues)
            {
                if (cue.Follows && waiting.AsSpan(Mission.RadioPrefix.Length).Equals(cue.Line, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private string? _goesAfter;

    /// <summary>
    /// Moves the last line waiting up behind the one it follows on from (<see cref="RadioCueDef.Follows"/>), or to the front if that has been
    /// said: SURFACE's word about a fuel dump got in between a launch notice and what Hask had to say to it.
    /// </summary>
    private void MoveUpBehind(string line)
    {
        if (_radioWaiting is not { Count: > 1 } waiting)
        {
            return;
        }

        List<string> all = [.. waiting];
        string last = all[^1];
        all.RemoveAt(all.Count - 1);
        all.Insert(all.FindIndex(one => one.AsSpan(Mission.RadioPrefix.Length).Equals(line, StringComparison.OrdinalIgnoreCase)) + 1, last);
        waiting.Clear();
        all.ForEach(waiting.Enqueue);
    }

    /// <summary>The breath between one who has been let go and the next to speak, in seconds. A first guess.</summary>
    private const float SayLeadSeconds = 0.3f;

    private Queue<SpokenLine>? _sayWaiting;

    /// <summary>
    /// Where a mission says so (<see cref="MissionDef.FreedTakeTurns"/>), the people who are let go take turns as the radio does: each waits for the air, and the radio waits for them. Freed
    /// a second apart, RETREAT's three thanked the player all at once, with Hask on top. Dropped once the player is taken.
    /// </summary>
    /// <param name="from">How many lines there were before the people had their step.</param>
    private void TakeTurnsToSpeak(int from)
    {
        if (Level.Def.Mission is not { RadioTakesTurns: true, FreedTakeTurns: true })
        {
            return;
        }

        for (int i = from; i < Guards.Spoken.Count; i++)
        {
            if (Guards.Spoken[i].Story)
            {
                (_sayWaiting ??= new Queue<SpokenLine>()).Enqueue(Guards.Spoken[i]);
                Guards.Spoken.RemoveAt(i--);
            }
        }

        if (_sayWaiting is not { Count: > 0 })
        {
            return;
        }

        if (TakenBegun)
        {
            _sayWaiting.Clear();
        }
        else if (Seconds >= _airClearAt)
        {
            SpokenLine next = _sayWaiting.Dequeue();
            Guards.Spoken.Add(next);
            _airClearAt = Seconds + SayLeadSeconds + next.Text.Length / CutInLettersPerSecond;
        }
    }

    /// <summary>Whether a duel's scene has a line to begin with that is still waiting for somebody to finish speaking: its clock starts when that is said.</summary>
    private bool SceneWaitsForTheAir() => DuelScene && !_sceneOnAir && _radioWaiting is { Count: > 0 };

    /// <summary>
    /// The air is kept for a duel's scene while it plays: it runs to a clock, and lines still waiting from the rooms before
    /// pushed its own along until the last of them was said in the middle of the fight (UNDERWORKS, first review).
    /// </summary>
    private void HushForTheScene()
    {
        if (!DuelScene || _radioWaiting is null)
        {
            return;
        }

        for (int left = _radioWaiting.Count; left > 0; left--)
        {
            string waiting = _radioWaiting.Dequeue();
            if (OfTheScene(waiting))
            {
                _radioWaiting.Enqueue(waiting);
            }
        }
    }

    /// <summary>Whether a line is one of those said in the room the duel is in.</summary>
    private bool OfTheScene(string waiting)
    {
        string[] rooms = Level.Def.Mission?.Duel?.Rooms ?? [];
        foreach (RadioCueDef cue in Level.Def.Mission?.Cues ?? [])
        {
            if (cue.Rooms.Length > 0 && rooms.AsSpan().Contains(cue.Rooms[0]) && waiting.AsSpan(Mission.RadioPrefix.Length).Equals(cue.Line, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Whether a line waiting its turn is a cue that would no longer be given: what it asks for has been done or taken since.</summary>
    private bool NoLongerWanted(RadioCueDef cue) => cue.UnlessDone is string done && Mission.StateOf(done) is ObjectiveState state && state != ObjectiveState.Open && !(cue.OrNotYetGiven && state == ObjectiveState.Waiting);

    /// <summary>Whether a line waiting for air is a cue whose moment has passed, by any of the things a cue can depend on.</summary>
    private bool NoLongerTrue(string waiting)
    {
        foreach (RadioCueDef cue in Level.Def.Mission?.Cues ?? [])
        {
            if (waiting.AsSpan(Mission.RadioPrefix.Length).Equals(cue.Line, StringComparison.OrdinalIgnoreCase))
            {
                return NoLongerWanted(cue) || (cue.UnlessTaken is string taken && IsTaken(taken))
                    || (cue.UnlessPartyOut is int wave && IsPartyOut(wave))
                    || (cue.WhileHelicopter && !HelicopterWorthARocket)
                    || (cue.WhenHelicopterFights is string fights && HelicopterIndex(fights) is >= 0 and int fighting && HelicopterDoing(fighting) != HelicopterStage.Attacking)
            || (cue.WhenHelicopter is string craft && HelicopterIndex(craft) is >= 0 and int flight && HelicopterDoing(flight) is not (HelicopterStage.Coming or HelicopterStage.Hovering or HelicopterStage.Attacking));
            }
        }

        return false;
    }

    /// <summary>
    /// Notes what this step put on the radio or in the base's own voice, so that the man on the
    /// loudspeakers lets it finish. (Gavin, 26 Dec 2026: the radio and Varrick talked over each other.)
    /// </summary>
    /// <param name="from">How many messages there were when the step began.</param>
    private void NoteTheAir(int from)
    {
        for (int i = from; i < Messages.Count; i++)
        {
            string message = Messages[i];
            int prefix = message.StartsWith(Mission.RadioPrefix, StringComparison.Ordinal) ? Mission.RadioPrefix.Length
                : message.StartsWith(Mission.SpeakerPrefix, StringComparison.Ordinal) ? Mission.SpeakerPrefix.Length : 0;
            if (prefix > 0)
            {
                // A line that has cut another short begins the wait again from itself.
                double clear = Seconds + AirSeconds(message.Length - prefix);
                _airClearAt = message == _cutsIn ? clear : Math.Max(_airClearAt, clear);
                _cutInAt = Seconds + (message.Length - prefix) / CutInLettersPerSecond;
            }
        }
    }

    /// <summary>How many lines the loudspeakers have said so far.</summary>
    public int TannoyLines { get; private set; }

    /// <summary>The last thing the loudspeakers said; empty before the first.</summary>
    public string TannoyLast { get; private set; } = string.Empty;

    private int FigureIndex(string id)
    {
        for (int i = 0; i < Level.Figures.Count; i++)
        {
            if (Level.Figures[i].Def.Id == id)
            {
                return i;
            }
        }

        return -1;
    }

    /// <summary>Says a line of the story in a figure's voice, at the player's ear.</summary>
    private void SayOverSpeakers(int figure, string text)
    {
        Guards.Spoken.Add(new SpokenLine(People.SpeakerOf(figure), text, Player.Eye, Shout: false, Story: true));
        if (Level.Def.Mission is { RadioTakesTurns: true })
        {
            // The radio hears him out (Gavin, 28 Dec 2026: "ideally the radio would wait for lucan's lines").
            _airClearAt = Math.Max(_airClearAt, Seconds + AirSeconds(text.Length));
        }
    }

    /// <summary>Whether an exchange that began with an objective done (<see cref="RadioCueDef.WhenDone"/>) has lines still to come: nobody talks across the middle of it.</summary>
    private bool ExchangeOnTheAir()
    {
        RadioCueDef[] cues = Level.Def.Mission?.Cues ?? [];
        for (int i = 0; i < cues.Length; i++)
        {
            if (cues[i].WhenDone is not string done || Mission.StateOf(done) != ObjectiveState.Done)
            {
                continue;
            }

            if (_cueSaid is null || !_cueSaid[i])
            {
                return true;
            }

            foreach (string waiting in _radioWaiting ?? [])
            {
                if (waiting.AsSpan(Mission.RadioPrefix.Length).Equals(cues[i].Line, StringComparison.OrdinalIgnoreCase))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void StepTannoy()
    {
        if (Level.Def.Mission?.Tannoy is not TannoyDef def || PlayerDead || Mission.Outcome != MissionOutcome.Playing || Standoff == StandoffStage.Lost || TauntHush())
        {
            return;
        }

        _tannoyFigure = _tannoyFigure == -2 ? FigureIndex(def.Who) : _tannoyFigure;
        if (_tannoyFigure < 0 || !Figures.States[_tannoyFigure].IsAlive || Figures.States[_tannoyFigure].Absent
            || (def.Until is string until && Mission.StateOf(until) == ObjectiveState.Done))
        {
            return;
        }

        // The set in use is the last whose objective is done.
        int set = -1;
        for (int i = 0; i < def.Sets.Length; i++)
        {
            set = def.Sets[i].After is not string after || Mission.StateOf(after) == ObjectiveState.Done ? i : set;
        }

        if (set < 0)
        {
            return;
        }

        if (_tannoySet < 0 && def.Clip.Length > 0)
        {
            // How he stands to say it, from his first word on.
            Figures.Play(_tannoyFigure, Bodies.Poses.Find(def.Clip), 0.4f);
        }

        if (set != _tannoySet)
        {
            _tannoyNext = _tannoySet < 0 ? def.FirstSeconds : Math.Min(_tannoyNext, Seconds + TannoyTurnSeconds);
            (_tannoySet, _tannoyLine) = (set, 0);
        }

        TannoySet lines = def.Sets[set];
        if (Seconds < _tannoyNext || Seconds < _airClearAt || lines.Lines.Length == 0 || (_tannoyLine >= lines.Lines.Length && !lines.Loop) || ExchangeOnTheAir())
        {
            return;
        }

        TannoyLast = lines.Lines[_tannoyLine % lines.Lines.Length];
        _tannoyLine++;
        TannoyLines++;
        _tannoyNext = Seconds + def.EverySeconds;
        SayOverSpeakers(_tannoyFigure, TannoyLast);
    }
}
